// File: Services/Implementations/OrderService.cs
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Brasa.Data;
using Brasa.Domain.Entities;
using Brasa.Domain.Enums;
using Brasa.Services.Common;
using Brasa.Services.DTOs;
using Brasa.Services.Interfaces;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Logging;

namespace Brasa.Services.Implementations;

/// <summary>
/// Implements authoritative server-side order pricing, checkout, gift card issuance, and live status progression.
/// </summary>
public sealed class OrderService : IOrderService
{
    private const int MaxOrderCodeRetries = 3;
    private static readonly OrderStatus[] DeliveryFlow =
    {
        OrderStatus.Received,
        OrderStatus.OnTheFire,
        OrderStatus.OnTheWay,
        OrderStatus.Delivered
    };

    private static readonly OrderStatus[] PickupFlow =
    {
        OrderStatus.Received,
        OrderStatus.OnTheFire,
        OrderStatus.Packed,
        OrderStatus.ReadyForPickup
    };

    private readonly BrasaDbContext _db;
    private readonly AppSettingsReader _settingsReader;
    private readonly IPricingService _pricingService;
    private readonly IRequestValidator<OrderQuoteRequest> _quoteValidator;
    private readonly IRequestValidator<CreateOrderRequest> _createValidator;
    private readonly IAuditService _auditService;
    private readonly ILocalizationService _localization;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<OrderService> _logger;

    /// <summary>
    /// Initializes a new <see cref="OrderService"/>.
    /// </summary>
    public OrderService(
        BrasaDbContext db,
        AppSettingsReader settingsReader,
        IPricingService pricingService,
        IRequestValidator<OrderQuoteRequest> quoteValidator,
        IRequestValidator<CreateOrderRequest> createValidator,
        IAuditService auditService,
        ILocalizationService localization,
        TimeProvider timeProvider,
        ILogger<OrderService> logger)
    {
        _db = db;
        _settingsReader = settingsReader;
        _pricingService = pricingService;
        _quoteValidator = quoteValidator;
        _createValidator = createValidator;
        _auditService = auditService;
        _localization = localization;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<Result<OrderQuoteResponseDto>> CalculateQuoteAsync(
        OrderQuoteRequest request,
        Language language,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        ValidationSummary validation = await _quoteValidator.ValidateAsync(request, language, cancellationToken);
        if (!validation.IsValid)
        {
            return Result<OrderQuoteResponseDto>.ValidationFailure(validation.ToDictionary(), validation.GetSummaryMessage(language));
        }

        BrasaOperationalSettings settings = await _settingsReader.GetAsync(cancellationToken);
        Result<PricedOrderComputation> priced = await _pricingService.ComputeAsync(
            request.OrderType,
            request.TipPercent,
            MapLines(request.Items),
            settings,
            language,
            requireExplicitRequiredOptions: false,
            allowUnavailableWarnings: false,
            cancellationToken);

        if (priced.IsFailure || priced.Value is null)
        {
            return Result<OrderQuoteResponseDto>.ValidationFailure(
                priced.ValidationErrors,
                priced.ErrorMessage ?? "Could not price order.");
        }

        return Result<OrderQuoteResponseDto>.Success(priced.Value.Quote);
    }

    /// <inheritdoc />
    public async Task<Result<OrderDto>> CreateOrderAsync(
        CreateOrderRequest request,
        Language language,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        ValidationSummary validation = await _createValidator.ValidateAsync(request, language, cancellationToken);
        if (!validation.IsValid)
        {
            return Result<OrderDto>.ValidationFailure(validation.ToDictionary(), validation.GetSummaryMessage(language));
        }

        BrasaOperationalSettings settings = await _settingsReader.GetAsync(cancellationToken);
        Result<PricedOrderComputation> pricedResult = await _pricingService.ComputeAsync(
            request.OrderType,
            request.TipPercent,
            MapLines(request.Items),
            settings,
            language,
            requireExplicitRequiredOptions: false,
            allowUnavailableWarnings: false,
            cancellationToken);

        if (pricedResult.IsFailure || pricedResult.Value is null)
        {
            return Result<OrderDto>.ValidationFailure(
                pricedResult.ValidationErrors,
                pricedResult.ErrorMessage ?? "Order validation failed.");
        }

        PricedOrderComputation priced = pricedResult.Value;
        if (request.OrderType == OrderType.Delivery && !priced.Quote.MeetsDeliveryMinimum)
        {
            return Result<OrderDto>.ValidationFailure(
                nameof(request.OrderType),
                LocalizedText.Pick(
                    $"Delivery requires a minimum subtotal of {priced.Quote.FormattedDeliveryMinimum}.",
                    $"Çatdırılma üçün minimum sifariş məbləği {priced.Quote.FormattedDeliveryMinimum} olmalıdır.",
                    language));
        }

        IExecutionStrategy strategy = _db.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(async () =>
        {
            for (int attempt = 1; attempt <= MaxOrderCodeRetries; attempt++)
            {
                await using IDbContextTransaction tx = await _db.Database.BeginTransactionAsync(
                    IsolationLevel.ReadCommitted,
                    cancellationToken);

                try
                {
                    DateTime utcNow = _timeProvider.GetUtcNow().UtcDateTime;

                    var order = new Order
                    {
                        OrderNumber = CodeGenerator.GenerateOrderNumber(),
                        OrderType = request.OrderType,
                        Status = OrderStatus.Received,
                        Language = language,
                        CustomerName = request.CustomerName.Trim(),
                        CustomerPhone = request.CustomerPhone.Trim(),
                        CustomerEmail = string.IsNullOrWhiteSpace(request.CustomerEmail) ? null : request.CustomerEmail.Trim(),
                        DeliveryAddress = request.OrderType == OrderType.Delivery ? request.DeliveryAddress?.Trim() : null,
                        DeliveryNotes = string.IsNullOrWhiteSpace(request.DeliveryNotes) ? null : request.DeliveryNotes.Trim(),
                        TipPercent = request.TipPercent,
                        SubtotalUsd = priced.Quote.SubtotalUsd,
                        SubtotalAzn = priced.Quote.SubtotalAzn,
                        DeliveryFeeUsd = priced.Quote.DeliveryFeeUsd,
                        DeliveryFeeAzn = priced.Quote.DeliveryFeeAzn,
                        TipUsd = priced.Quote.TipUsd,
                        TipAzn = priced.Quote.TipAzn,
                        TotalUsd = priced.Quote.TotalUsd,
                        TotalAzn = priced.Quote.TotalAzn,
                        EstimatedMinutes = priced.Quote.EstimatedMinutes
                    };

                    var giftCardsToIssue = new List<(OrderItem Item, PricedLine Line)>();

                    foreach (PricedLine line in priced.Lines)
                    {
                        if (line.IsGiftCard)
                        {
                            // Split gift card quantity into individual 1-unit lines so each maps 1:1 to a unique GiftCard row.
                            for (int unit = 0; unit < line.Quantity; unit++)
                            {
                                var giftItem = new OrderItem
                                {
                                    MenuItemId = null,
                                    IsGiftCard = true,
                                    ItemNameEn = line.NameEn,
                                    ItemNameAz = line.NameAz,
                                    Quantity = 1,
                                    UnitPriceUsd = line.UnitPriceUsd,
                                    UnitPriceAzn = line.UnitPriceAzn,
                                    OptionsUnitPriceUsd = 0m,
                                    OptionsUnitPriceAzn = 0m,
                                    LineTotalUsd = line.UnitPriceUsd,
                                    LineTotalAzn = line.UnitPriceAzn,
                                    SpecialInstructions = line.SpecialInstructions
                                };
                                order.Items.Add(giftItem);
                                giftCardsToIssue.Add((giftItem, line));
                            }
                        }
                        else
                        {
                            var orderItem = new OrderItem
                            {
                                MenuItemId = line.MenuItemId,
                                IsGiftCard = false,
                                ItemNameEn = line.NameEn,
                                ItemNameAz = line.NameAz,
                                Quantity = line.Quantity,
                                UnitPriceUsd = line.UnitPriceUsd,
                                UnitPriceAzn = line.UnitPriceAzn,
                                OptionsUnitPriceUsd = line.OptionsUnitPriceUsd,
                                OptionsUnitPriceAzn = line.OptionsUnitPriceAzn,
                                LineTotalUsd = line.LineTotalUsd,
                                LineTotalAzn = line.LineTotalAzn,
                                SpecialInstructions = line.SpecialInstructions
                            };

                            foreach (PricedOption opt in line.Options)
                            {
                                orderItem.Options.Add(new OrderItemOption
                                {
                                    MenuItemOptionId = opt.OptionId,
                                    OptionType = opt.OptionType,
                                    OptionNameEn = opt.NameEn,
                                    OptionNameAz = opt.NameAz,
                                    ExtraPriceUsd = opt.ExtraPriceUsd,
                                    ExtraPriceAzn = opt.ExtraPriceAzn
                                });
                            }

                            order.Items.Add(orderItem);
                        }
                    }

                    order.StatusHistory.Add(new OrderStatusHistory
                    {
                        Status = OrderStatus.Received,
                        ChangedAtUtc = utcNow,
                        ChangedBy = "System",
                        NoteEn = "Order received by BRASA hearth.",
                        NoteAz = "Sifariş BRASA mətbəxi tərəfindən qəbul edildi."
                    });

                    _db.Orders.Add(order);
                    await _db.SaveChangesAsync(cancellationToken);

                    if (giftCardsToIssue.Count > 0)
                    {
                        foreach ((OrderItem giftOrderItem, PricedLine lineMeta) in giftCardsToIssue)
                        {
                            _db.GiftCards.Add(new GiftCard
                            {
                                Code = CodeGenerator.GenerateGiftCardCode(),
                                OrderId = order.Id,
                                OrderItemId = giftOrderItem.Id,
                                InitialAmountUsd = lineMeta.UnitPriceUsd,
                                InitialAmountAzn = lineMeta.UnitPriceAzn,
                                RemainingBalanceUsd = lineMeta.UnitPriceUsd,
                                RemainingBalanceAzn = lineMeta.UnitPriceAzn,
                                Status = GiftCardStatus.Active,
                                RecipientName = lineMeta.RecipientName,
                                RecipientEmail = lineMeta.RecipientEmail,
                                SenderName = lineMeta.SenderName ?? order.CustomerName,
                                PersonalMessage = lineMeta.PersonalMessage,
                                ExpiresAtUtc = utcNow.AddYears(2)
                            });
                        }

                        await _db.SaveChangesAsync(cancellationToken);
                    }

                    await _auditService.LogAsync(
                        action: "PublicOrderPlaced",
                        entityName: nameof(Order),
                        entityId: order.OrderNumber,
                        details: new
                        {
                            orderId = order.Id,
                            orderType = order.OrderType.ToString(),
                            totalUsd = order.TotalUsd,
                            totalAzn = order.TotalAzn,
                            giftCardsIssued = order.GiftCards.Count
                        },
                        saveChanges: false,
                        cancellationToken: cancellationToken);

                    await _db.SaveChangesAsync(cancellationToken);
                    await tx.CommitAsync(cancellationToken);

                    OrderDto createdDto = await LoadOrderDtoByIdAsync(order.Id, language, cancellationToken)
                        ?? MapOrder(order, language);
                    return Result<OrderDto>.Success(createdDto);
                }
                catch (DbUpdateException ex) when (IsUniqueConstraintViolation(ex))
                {
                    await tx.RollbackAsync(cancellationToken);
                    _db.ChangeTracker.Clear();
                    _logger.LogWarning(
                        ex,
                        "Unique code collision while creating order on attempt {Attempt}/{MaxAttempts}. Retrying.",
                        attempt,
                        MaxOrderCodeRetries);

                    if (attempt == MaxOrderCodeRetries)
                    {
                        return Result<OrderDto>.Conflict(
                            LocalizedText.Pick(
                                "Could not assign a unique order or gift card code. Please retry.",
                                "Unikal sifariş və ya hədiyyə kartı kodu təyin edilə bilmədi. Zəhmət olmasa yenidən cəhd edin.",
                                language),
                            "ORDER_CODE_CONFLICT");
                    }
                }
            }

            return Result<OrderDto>.Conflict(
                LocalizedText.Pick(
                    "Order creation failed.",
                    "Sifarişin yaradılması uğursuz oldu.",
                    language),
                "ORDER_CONFLICT");
        });
    }

    /// <inheritdoc />
    public async Task<Result<OrderTrackingDto>> GetTrackingByNumberAsync(
        string orderNumber,
        Language language,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(orderNumber))
        {
            return Result<OrderTrackingDto>.NotFound(
                LocalizedText.Pick("Order not found.", "Sifariş tapılmadı.", language),
                "ORDER_NOT_FOUND");
        }

        string normalized = orderNumber.Trim().ToUpperInvariant();
        Order? order = await _db.Orders
            .AsNoTracking()
            .Include(o => o.Items)
                .ThenInclude(i => i.Options)
            .Include(o => o.StatusHistory.OrderBy(h => h.ChangedAtUtc))
            .Include(o => o.GiftCards)
            .FirstOrDefaultAsync(o => o.OrderNumber == normalized, cancellationToken);

        if (order is null)
        {
            return Result<OrderTrackingDto>.NotFound(
                LocalizedText.Pick("Order not found.", "Sifariş tapılmadı.", language),
                "ORDER_NOT_FOUND");
        }

        OrderDto dto = MapOrder(order, language);
        IReadOnlyList<OrderTrackingStepDto> steps = BuildTrackingSteps(order, language);
        return Result<OrderTrackingDto>.Success(new OrderTrackingDto(dto, steps));
    }

    /// <inheritdoc />
    public async Task<Result<OrderDto>> AdvanceStatusAsync(
        string orderNumber,
        string changedBy = "Kitchen",
        CancellationToken cancellationToken = default)
    {
        Language currentLanguage = _localization.GetCurrentLanguage();
        if (string.IsNullOrWhiteSpace(orderNumber))
        {
            return Result<OrderDto>.NotFound(
                LocalizedText.Pick("Order not found.", "Sifariş tapılmadı.", currentLanguage),
                "ORDER_NOT_FOUND");
        }

        string normalized = orderNumber.Trim().ToUpperInvariant();
        Order? order = await _db.Orders
            .Include(o => o.Items)
                .ThenInclude(i => i.Options)
            .Include(o => o.StatusHistory)
            .Include(o => o.GiftCards)
            .FirstOrDefaultAsync(o => o.OrderNumber == normalized, cancellationToken);

        if (order is null)
        {
            return Result<OrderDto>.NotFound(
                LocalizedText.Pick("Order not found.", "Sifariş tapılmadı.", currentLanguage),
                "ORDER_NOT_FOUND");
        }

        OrderStatus previous = order.Status;
        OrderStatus? next = GetNextStatus(order.OrderType, previous);
        if (next is null)
        {
            return Result<OrderDto>.Conflict(
                LocalizedText.Pick(
                    $"Order {order.OrderNumber} is already in terminal status {previous}.",
                    $"Sifariş {order.OrderNumber} artıq yekun {previous} statusundadır.",
                    currentLanguage),
                "ORDER_TERMINAL_STATUS");
        }

        DateTime utcNow = _timeProvider.GetUtcNow().UtcDateTime;
        order.Status = next.Value;
        order.StatusHistory.Add(new OrderStatusHistory
        {
            Status = next.Value,
            ChangedAtUtc = utcNow,
            ChangedBy = changedBy,
            NoteEn = GetStatusNote(next.Value, Language.En),
            NoteAz = GetStatusNote(next.Value, Language.Az)
        });

        await _auditService.LogAsync(
            action: "OrderStatusAdvanced",
            entityName: nameof(Order),
            entityId: order.OrderNumber,
            details: new { orderId = order.Id, from = previous.ToString(), to = next.Value.ToString(), changedBy },
            saveChanges: false,
            cancellationToken: cancellationToken);

        await _db.SaveChangesAsync(cancellationToken);
        return Result<OrderDto>.Success(MapOrder(order, order.Language));
    }

    /// <summary>
    /// Computes the next progression state for an order type, or null if already terminal.
    /// </summary>
    public static OrderStatus? GetNextStatus(OrderType orderType, OrderStatus current)
    {
        OrderStatus[] flow = orderType == OrderType.Delivery ? DeliveryFlow : PickupFlow;
        int index = Array.IndexOf(flow, current);
        if (index < 0 || index + 1 >= flow.Length)
        {
            return null;
        }

        return flow[index + 1];
    }

    /// <summary>
    /// Returns localized human-friendly status note text.
    /// </summary>
    public static string GetStatusNote(OrderStatus status, Language language) => status switch
    {
        OrderStatus.Received => LocalizedText.Pick("Order received by BRASA hearth.", "Sifariş BRASA mətbəxi tərəfindən qəbul edildi.", language),
        OrderStatus.OnTheFire => LocalizedText.Pick("Your dishes are now over live oak embers.", "Təamlarınız hazırda canlı palıd közü üzərində bişirilir.", language),
        OrderStatus.OnTheWay => LocalizedText.Pick("Courier is on the way to your address.", "Kuryer sifarişinizi ünvana çatdırır.", language),
        OrderStatus.Packed => LocalizedText.Pick("Order is sealed and packed warm for pickup.", "Sifarişiniz götürmə üçün isti şəkildə qablaşdırıldı.", language),
        OrderStatus.Delivered => LocalizedText.Pick("Delivered. Enjoy the fire.", "Çatdırıldı. Nuş olsun.", language),
        OrderStatus.ReadyForPickup => LocalizedText.Pick("Ready at the pass for pickup.", "Sifarişiniz mətbəx masasında təhvilə hazırdır.", language),
        OrderStatus.Cancelled => LocalizedText.Pick("Order was cancelled.", "Sifariş ləğv edildi.", language),
        _ => status.ToString()
    };

    private static IReadOnlyList<PricingLineInput> MapLines(IReadOnlyList<OrderQuoteLineRequest> items) =>
        items.Select(l => new PricingLineInput(
                SourceLineId: null,
                MenuItemId: l.MenuItemId,
                IsGiftCard: l.IsGiftCard,
                CustomGiftCardUsd: null,
                CustomGiftCardAzn: null,
                Quantity: l.Quantity,
                SelectedOptionIds: l.SelectedOptionIds,
                SpecialInstructions: l.SpecialInstructions,
                GiftCardRecipientName: l.GiftCardRecipientName,
                GiftCardRecipientEmail: l.GiftCardRecipientEmail,
                GiftCardSenderName: l.GiftCardSenderName,
                GiftCardPersonalMessage: l.GiftCardPersonalMessage))
            .ToList();

    private async Task<OrderDto?> LoadOrderDtoByIdAsync(int orderId, Language language, CancellationToken cancellationToken)
    {
        Order? order = await _db.Orders
            .AsNoTracking()
            .Include(o => o.Items)
                .ThenInclude(i => i.Options)
            .Include(o => o.StatusHistory.OrderBy(h => h.ChangedAtUtc))
            .Include(o => o.GiftCards)
            .FirstOrDefaultAsync(o => o.Id == orderId, cancellationToken);

        return order is null ? null : MapOrder(order, language);
    }

    internal static OrderDto MapOrder(Order order, Language language)
    {
        List<OrderLineDto> items = order.Items
            .Select(i => new OrderLineDto(
                i.Id,
                i.MenuItemId,
                i.IsGiftCard,
                i.GetName(language),
                i.ItemNameEn,
                i.ItemNameAz,
                i.Quantity,
                i.GetUnitPrice(language),
                i.GetFormattedUnitPrice(language),
                i.GetOptionsUnitPrice(language),
                i.GetLineTotal(language),
                i.GetFormattedLineTotal(language),
                i.SpecialInstructions,
                i.Options.Select(o => new OrderLineOptionDto(
                    o.MenuItemOptionId,
                    o.OptionType,
                    o.GetName(language),
                    o.GetExtraPrice(language),
                    o.GetFormattedExtraPrice(language))).ToList()))
            .ToList();

        List<OrderStatusHistoryDto> history = order.StatusHistory
            .OrderBy(h => h.ChangedAtUtc)
            .Select(h => new OrderStatusHistoryDto(
                h.Status,
                h.ChangedAtUtc,
                h.ChangedBy,
                h.GetNote(language)))
            .ToList();

        List<GiftCardDto> cards = order.GiftCards
            .Select(g => new GiftCardDto(
                g.Code,
                g.GetInitialAmount(language),
                g.GetFormattedInitialAmount(language),
                g.GetRemainingBalance(language),
                g.GetFormattedRemainingBalance(language),
                g.Status,
                g.RecipientName,
                g.RecipientEmail,
                g.SenderName,
                g.PersonalMessage))
            .ToList();

        return new OrderDto(
            order.Id,
            order.OrderNumber,
            order.OrderType,
            order.Status,
            order.Language,
            order.CustomerName,
            order.CustomerPhone,
            order.CustomerEmail,
            order.DeliveryAddress,
            order.DeliveryNotes,
            order.TipPercent,
            order.GetSubtotal(language),
            order.GetFormattedSubtotal(language),
            order.GetDeliveryFee(language),
            order.GetFormattedDeliveryFee(language),
            order.GetTip(language),
            order.GetFormattedTip(language),
            order.GetTotal(language),
            order.GetFormattedTotal(language),
            order.EstimatedMinutes,
            order.CreatedAtUtc,
            items,
            history,
            cards);
    }

    internal static IReadOnlyList<OrderTrackingStepDto> BuildTrackingSteps(Order order, Language language)
    {
        if (order.Status == OrderStatus.Cancelled)
        {
            return new[]
            {
                new OrderTrackingStepDto(
                    OrderStatus.Cancelled,
                    GetStatusLabel(OrderStatus.Cancelled, language),
                    true,
                    true,
                    order.StatusHistory.LastOrDefault(h => h.Status == OrderStatus.Cancelled)?.ChangedAtUtc)
            };
        }

        OrderStatus[] flow = order.OrderType == OrderType.Delivery ? DeliveryFlow : PickupFlow;
        int currentIndex = Array.IndexOf(flow, order.Status);

        return flow
            .Select((step, idx) => new OrderTrackingStepDto(
                step,
                GetStatusLabel(step, language),
                IsCompleted: currentIndex >= idx,
                IsCurrent: currentIndex == idx,
                CompletedAtUtc: order.StatusHistory.FirstOrDefault(h => h.Status == step)?.ChangedAtUtc))
            .ToList();
    }

    private static string GetStatusLabel(OrderStatus status, Language language) => status switch
    {
        OrderStatus.Received => LocalizedText.Pick("Received", "Qəbul edildi", language),
        OrderStatus.OnTheFire => LocalizedText.Pick("On the fire", "Ocaqda hazırlanır", language),
        OrderStatus.OnTheWay => LocalizedText.Pick("On the way", "Yoldadır", language),
        OrderStatus.Packed => LocalizedText.Pick("Packed", "Qablaşdırıldı", language),
        OrderStatus.Delivered => LocalizedText.Pick("Delivered", "Çatdırıldı", language),
        OrderStatus.ReadyForPickup => LocalizedText.Pick("Ready for pickup", "Təhvilə hazırdır", language),
        OrderStatus.Cancelled => LocalizedText.Pick("Cancelled", "Ləğv edildi", language),
        _ => status.ToString()
    };

    private static bool IsUniqueConstraintViolation(DbUpdateException ex) =>
        ex.InnerException is SqlException sqlEx && (sqlEx.Number == 2601 || sqlEx.Number == 2627);
}
