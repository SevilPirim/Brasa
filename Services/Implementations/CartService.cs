// File: Services/Implementations/CartService.cs
using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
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
/// Implements persistent shopping cart resolution, bilingual validation, server-side repricing,
/// guest cart merging, and single-transaction checkout.
/// </summary>
public sealed class CartService : ICartService
{
    private const int MaxCartItemQuantity = 20;
    private const int MaxOrderCodeRetries = 3;

    private static readonly Dictionary<string, string> AllowedPaymentMethods = new(StringComparer.OrdinalIgnoreCase)
    {
        ["CashOnDelivery"] = "CashOnDelivery",
        ["PayAtPickup"] = "PayAtPickup",
        ["CardOnDelivery"] = "CardOnDelivery"
    };

    private readonly BrasaDbContext _db;
    private readonly AppSettingsReader _settingsReader;
    private readonly IPricingService _pricingService;
    private readonly ICartMergeService _cartMergeService;
    private readonly IAuditService _auditService;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<CartService> _logger;

    /// <summary>
    /// Initializes a new <see cref="CartService"/>.
    /// </summary>
    public CartService(
        BrasaDbContext db,
        AppSettingsReader settingsReader,
        IPricingService pricingService,
        ICartMergeService cartMergeService,
        IAuditService auditService,
        TimeProvider timeProvider,
        ILogger<CartService> logger)
    {
        _db = db;
        _settingsReader = settingsReader;
        _pricingService = pricingService;
        _cartMergeService = cartMergeService;
        _auditService = auditService;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<Result<CartOperationResult>> GetCartAsync(
        int? userId,
        Guid? guestToken,
        Language language,
        CancellationToken cancellationToken = default)
    {
        Cart cart = await ResolveOrCreateActiveCartAsync(userId, guestToken, language, cancellationToken);
        return await BuildCartResultAsync(cart, language, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<Result<CartOperationResult>> AddItemAsync(
        int? userId,
        Guid? guestToken,
        AddCartItemRequest request,
        Language language,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (request.Quantity is < 1 or > MaxCartItemQuantity)
        {
            return Result<CartOperationResult>.ValidationFailure(
                nameof(request.Quantity),
                LocalizedText.Pick(
                    "Quantity must be between 1 and 20.",
                    "Məhsul sayı 1 ilə 20 arasında olmalıdır.",
                    language));
        }

        Cart cart = await ResolveOrCreateActiveCartAsync(userId, guestToken, language, cancellationToken);

        Result<ValidatedDishSelection> validation = await ValidateDishSelectionAsync(
            request.MenuItemId,
            request.DonenessOptionId,
            request.SideOptionId,
            request.AddOnOptionIds,
            language,
            cancellationToken);

        if (validation.IsFailure || validation.Value is null)
        {
            return Result<CartOperationResult>.ValidationFailure(
                validation.ValidationErrors,
                validation.ErrorMessage ?? "Invalid dish selection.");
        }

        ValidatedDishSelection sel = validation.Value;
        string? normalizedNote = NormalizeNote(request.Note);
        string targetKey = BuildDishLineKey(
            request.MenuItemId,
            sel.DonenessOptionId,
            sel.SideOptionId,
            sel.AddOnOptionIds,
            normalizedNote);

        CartItem? existing = cart.Items.FirstOrDefault(i => !i.IsGiftCard && BuildDishLineKey(i) == targetKey);
        if (existing is not null)
        {
            if (existing.Quantity + request.Quantity > MaxCartItemQuantity)
            {
                return Result<CartOperationResult>.ValidationFailure(
                    nameof(request.Quantity),
                    LocalizedText.Pick(
                        $"Maximum quantity per cart line is {MaxCartItemQuantity}.",
                        $"Hər səbət sətri üzrə maksimum say {MaxCartItemQuantity}-dir.",
                        language));
            }

            existing.Quantity += request.Quantity;
        }
        else
        {
            var newItem = new CartItem
            {
                MenuItemId = request.MenuItemId,
                IsGiftCard = false,
                Quantity = request.Quantity,
                Note = normalizedNote,
                DonenessOptionId = sel.DonenessOptionId,
                SideOptionId = sel.SideOptionId
            };

            foreach (int addOnId in sel.AddOnOptionIds)
            {
                newItem.AddOnOptions.Add(new CartItemOption
                {
                    MenuItemOptionId = addOnId
                });
            }

            cart.Items.Add(newItem);
        }

        cart.Language = language;
        cart.UpdatedAtUtc = _timeProvider.GetUtcNow().UtcDateTime;
        await _db.SaveChangesAsync(cancellationToken);

        return await BuildCartResultAsync(cart, language, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<Result<CartOperationResult>> UpdateItemAsync(
        int? userId,
        Guid? guestToken,
        int cartItemId,
        UpdateCartItemRequest request,
        Language language,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (request.Quantity is < 1 or > MaxCartItemQuantity)
        {
            return Result<CartOperationResult>.ValidationFailure(
                nameof(request.Quantity),
                LocalizedText.Pick(
                    "Quantity must be between 1 and 20.",
                    "Məhsul sayı 1 ilə 20 arasında olmalıdır.",
                    language));
        }

        Cart? cart = await FindActiveCartAsync(userId, guestToken, cancellationToken);
        if (cart is null)
        {
            return Result<CartOperationResult>.NotFound(
                LocalizedText.Pick("Active cart was not found.", "Aktiv səbət tapılmadı.", language),
                "CART_NOT_FOUND");
        }

        CartItem? item = cart.Items.FirstOrDefault(i => i.Id == cartItemId);
        if (item is null)
        {
            return Result<CartOperationResult>.NotFound(
                LocalizedText.Pick("Cart item was not found.", "Səbət məhsulu tapılmadı.", language),
                "CART_ITEM_NOT_FOUND");
        }

        if (item.IsGiftCard)
        {
            if (request.DonenessOptionId.HasValue || request.SideOptionId.HasValue || (request.AddOnOptionIds?.Count ?? 0) > 0)
            {
                return Result<CartOperationResult>.ValidationFailure(
                    nameof(request.AddOnOptionIds),
                    LocalizedText.Pick(
                        "Dish options cannot be applied to a gift card line.",
                        "Yemək seçimləri hədiyyə kartı sətrinə tətbiq edilə bilməz.",
                        language));
            }

            item.Quantity = request.Quantity;
            item.Note = NormalizeNote(request.Note);
        }
        else
        {
            if (item.MenuItemId is null)
            {
                return Result<CartOperationResult>.NotFound(
                    LocalizedText.Pick("Menu item reference is missing.", "Menyu məhsulu istinadı mövcud deyil.", language));
            }

            Result<ValidatedDishSelection> validation = await ValidateDishSelectionAsync(
                item.MenuItemId.Value,
                request.DonenessOptionId,
                request.SideOptionId,
                request.AddOnOptionIds,
                language,
                cancellationToken);

            if (validation.IsFailure || validation.Value is null)
            {
                return Result<CartOperationResult>.ValidationFailure(
                    validation.ValidationErrors,
                    validation.ErrorMessage ?? "Invalid dish option selection.");
            }

            ValidatedDishSelection sel = validation.Value;
            item.Quantity = request.Quantity;
            item.Note = NormalizeNote(request.Note);
            item.DonenessOptionId = sel.DonenessOptionId;
            item.SideOptionId = sel.SideOptionId;

            if (item.AddOnOptions.Count > 0)
            {
                _db.CartItemOptions.RemoveRange(item.AddOnOptions);
                item.AddOnOptions.Clear();
            }

            foreach (int addOnId in sel.AddOnOptionIds)
            {
                item.AddOnOptions.Add(new CartItemOption
                {
                    MenuItemOptionId = addOnId
                });
            }
        }

        cart.Language = language;
        cart.UpdatedAtUtc = _timeProvider.GetUtcNow().UtcDateTime;
        await _db.SaveChangesAsync(cancellationToken);

        return await BuildCartResultAsync(cart, language, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<Result<CartOperationResult>> RemoveItemAsync(
        int? userId,
        Guid? guestToken,
        int cartItemId,
        Language language,
        CancellationToken cancellationToken = default)
    {
        Cart? cart = await FindActiveCartAsync(userId, guestToken, cancellationToken);
        if (cart is null)
        {
            return Result<CartOperationResult>.NotFound(
                LocalizedText.Pick("Active cart was not found.", "Aktiv səbət tapılmadı.", language),
                "CART_NOT_FOUND");
        }

        CartItem? item = cart.Items.FirstOrDefault(i => i.Id == cartItemId);
        if (item is null)
        {
            return Result<CartOperationResult>.NotFound(
                LocalizedText.Pick("Cart item was not found.", "Səbət məhsulu tapılmadı.", language),
                "CART_ITEM_NOT_FOUND");
        }

        _db.CartItems.Remove(item);
        cart.Items.Remove(item);
        cart.UpdatedAtUtc = _timeProvider.GetUtcNow().UtcDateTime;
        await _db.SaveChangesAsync(cancellationToken);

        return await BuildCartResultAsync(cart, language, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<Result<CartOperationResult>> ClearAsync(
        int? userId,
        Guid? guestToken,
        Language language,
        CancellationToken cancellationToken = default)
    {
        Cart cart = await ResolveOrCreateActiveCartAsync(userId, guestToken, language, cancellationToken);

        if (cart.Items.Count > 0)
        {
            _db.CartItems.RemoveRange(cart.Items);
            cart.Items.Clear();
            cart.UpdatedAtUtc = _timeProvider.GetUtcNow().UtcDateTime;
            await _db.SaveChangesAsync(cancellationToken);
        }

        return await BuildCartResultAsync(cart, language, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<Result<CartOperationResult>> SetOptionsAsync(
        int? userId,
        Guid? guestToken,
        SetCartOptionsRequest request,
        Language language,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        BrasaOperationalSettings settings = await _settingsReader.GetAsync(cancellationToken);
        if (!Enum.IsDefined(request.OrderType))
        {
            return Result<CartOperationResult>.ValidationFailure(
                nameof(request.OrderType),
                LocalizedText.Pick(
                    "Invalid order type.",
                    "Yanlış sifariş növü.",
                    language));
        }

        if (!settings.TipOptions.Contains(request.TipPercent))
        {
            string allowed = string.Join(", ", settings.TipOptions);
            return Result<CartOperationResult>.ValidationFailure(
                nameof(request.TipPercent),
                LocalizedText.Pick(
                    $"Tip percentage must be one of: {allowed}%.",
                    $"Bəxşiş faizi bunlardan biri olmalıdır: {allowed}%.",
                    language));
        }

        Cart cart = await ResolveOrCreateActiveCartAsync(userId, guestToken, language, cancellationToken);
        cart.OrderType = request.OrderType;
        cart.TipPercent = request.TipPercent;
        cart.Language = language;
        cart.UpdatedAtUtc = _timeProvider.GetUtcNow().UtcDateTime;

        await _db.SaveChangesAsync(cancellationToken);
        return await BuildCartResultAsync(cart, language, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<Result<CartOperationResult>> AddGiftCardAsync(
        int? userId,
        Guid? guestToken,
        AddGiftCardRequest request,
        Language language,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (request.Quantity is < 1 or > MaxCartItemQuantity)
        {
            return Result<CartOperationResult>.ValidationFailure(
                nameof(request.Quantity),
                LocalizedText.Pick(
                    "Quantity must be between 1 and 20.",
                    "Məhsul sayı 1 ilə 20 arasında olmalıdır.",
                    language));
        }

        BrasaOperationalSettings settings = await _settingsReader.GetAsync(cancellationToken);

        decimal amountUsd;
        decimal amountAzn;
        if (request.UseDefaultAmount)
        {
            amountUsd = settings.GiftCardUsd;
            amountAzn = settings.GiftCardAzn;
        }
        else
        {
            if (!request.Amount.HasValue || request.Amount.Value < 10.00m || request.Amount.Value > 5000.00m)
            {
                return Result<CartOperationResult>.ValidationFailure(
                    nameof(request.Amount),
                    LocalizedText.Pick(
                        "Custom gift card amount must be between 10.00 and 5000.00.",
                        "Fərdi hədiyyə kartı məbləği 10.00 ilə 5000.00 arasında olmalıdır.",
                        language));
            }

            decimal ratio = settings.GiftCardUsd > 0m ? settings.GiftCardAzn / settings.GiftCardUsd : 1.70m;
            if (language == Language.Az)
            {
                amountAzn = Math.Round(request.Amount.Value, 2, MidpointRounding.AwayFromZero);
                amountUsd = Math.Max(1.00m, Math.Round(amountAzn / ratio, 2, MidpointRounding.AwayFromZero));
            }
            else
            {
                amountUsd = Math.Round(request.Amount.Value, 2, MidpointRounding.AwayFromZero);
                amountAzn = Math.Max(1.00m, Math.Round(amountUsd * ratio, 2, MidpointRounding.AwayFromZero));
            }
        }

        Cart cart = await ResolveOrCreateActiveCartAsync(userId, guestToken, language, cancellationToken);
        string? normalizedNote = NormalizeNote(request.Note);

        CartItem? existing = cart.Items.FirstOrDefault(i =>
            i.IsGiftCard &&
            i.GiftCardAmountUsd == amountUsd &&
            i.GiftCardAmountAzn == amountAzn &&
            (i.Note ?? string.Empty) == (normalizedNote ?? string.Empty));

        if (existing is not null)
        {
            if (existing.Quantity + request.Quantity > MaxCartItemQuantity)
            {
                return Result<CartOperationResult>.ValidationFailure(
                    nameof(request.Quantity),
                    LocalizedText.Pick(
                        $"Maximum quantity per cart line is {MaxCartItemQuantity}.",
                        $"Hər səbət sətri üzrə maksimum say {MaxCartItemQuantity}-dir.",
                        language));
            }

            existing.Quantity += request.Quantity;
        }
        else
        {
            cart.Items.Add(new CartItem
            {
                MenuItemId = null,
                IsGiftCard = true,
                GiftCardAmountUsd = amountUsd,
                GiftCardAmountAzn = amountAzn,
                Quantity = request.Quantity,
                Note = normalizedNote
            });
        }

        cart.Language = language;
        cart.UpdatedAtUtc = _timeProvider.GetUtcNow().UtcDateTime;
        await _db.SaveChangesAsync(cancellationToken);

        return await BuildCartResultAsync(cart, language, cancellationToken);
    }

    /// <inheritdoc />
    public Task MergeGuestCartIntoUserAsync(
        int customerUserId,
        Guid guestCartToken,
        CancellationToken cancellationToken = default) =>
        _cartMergeService.MergeGuestCartAsync(customerUserId, guestCartToken, cancellationToken);

    /// <inheritdoc />
    public async Task<Result<CheckoutResponse>> CheckoutAsync(
        int? userId,
        Guid? guestToken,
        CheckoutRequest request,
        Language language,
        string? clientIp,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (!AllowedPaymentMethods.TryGetValue(request.PaymentMethod.Trim(), out string? canonicalPaymentMethod))
        {
            return Result<CheckoutResponse>.ValidationFailure(
                nameof(request.PaymentMethod),
                LocalizedText.Pick(
                    "PaymentMethod must be CashOnDelivery, PayAtPickup, or CardOnDelivery.",
                    "Ödəniş üsulu CashOnDelivery, PayAtPickup və ya CardOnDelivery olmalıdır.",
                    language));
        }

        if (userId.HasValue && guestToken.HasValue)
        {
            await _cartMergeService.MergeGuestCartAsync(userId.Value, guestToken.Value, cancellationToken);
        }

        Cart? cart = await FindActiveCartAsync(userId, guestToken, cancellationToken);
        if (cart is null || cart.Items.Count == 0)
        {
            return Result<CheckoutResponse>.ValidationFailure(
                "Cart",
                LocalizedText.Pick(
                    "Your cart is empty. Add items before checking out.",
                    "Səbətiniz boşdur. Sifarişi tamamlamazdan əvvəl məhsul əlavə edin.",
                    language));
        }

        OrderType effectiveOrderType = request.OrderType ?? cart.OrderType;
        if (!Enum.IsDefined(effectiveOrderType))
        {
            return Result<CheckoutResponse>.ValidationFailure(
                nameof(request.OrderType),
                LocalizedText.Pick(
                    "Invalid order type.",
                    "Yanlış sifariş növü.",
                    language));
        }

        int effectiveTipPercent = request.TipPercent ?? cart.TipPercent;

        BrasaOperationalSettings settings = await _settingsReader.GetAsync(cancellationToken);
        if (!settings.TipOptions.Contains(effectiveTipPercent))
        {
            string allowed = string.Join(", ", settings.TipOptions);
            return Result<CheckoutResponse>.ValidationFailure(
                nameof(request.TipPercent),
                LocalizedText.Pick(
                    $"Tip percentage must be one of: {allowed}%.",
                    $"Bəxşiş faizi bunlardan biri olmalıdır: {allowed}%.",
                    language));
        }

        string? resolvedAddress = null;
        string? addressInstructions = null;
        if (request.AddressId.HasValue)
        {
            if (!userId.HasValue)
            {
                return Result<CheckoutResponse>.Unauthorized(
                    LocalizedText.Pick(
                        "Sign in to check out with a saved customer address, or provide an inline delivery address.",
                        "Saxlanılmış ünvanla sifariş vermək üçün daxil olun və ya ünvanı əl ilə daxil edin.",
                        language),
                    "LOGIN_REQUIRED_FOR_SAVED_ADDRESS");
            }

            CustomerAddress? savedAddress = await _db.CustomerAddresses
                .AsNoTracking()
                .Include(a => a.CustomerProfile)
                .FirstOrDefaultAsync(
                    a => a.Id == request.AddressId.Value && a.CustomerProfile != null && a.CustomerProfile.UserId == userId.Value,
                    cancellationToken);

            if (savedAddress is null)
            {
                return Result<CheckoutResponse>.NotFound(
                    LocalizedText.Pick("Saved address was not found.", "Saxlanılmış ünvan tapılmadı.", language),
                    "ADDRESS_NOT_FOUND");
            }

            resolvedAddress = string.IsNullOrWhiteSpace(savedAddress.Line2)
                ? savedAddress.Line1
                : $"{savedAddress.Line1}, {savedAddress.Line2}";
            addressInstructions = savedAddress.Instructions;
        }
        else if (!string.IsNullOrWhiteSpace(request.Address))
        {
            resolvedAddress = request.Address.Trim();
        }

        if (effectiveOrderType == OrderType.Delivery && string.IsNullOrWhiteSpace(resolvedAddress))
        {
            return Result<CheckoutResponse>.ValidationFailure(
                nameof(request.Address),
                LocalizedText.Pick(
                    "Delivery address is required for Delivery orders.",
                    "Çatdırılma sifarişləri üçün ünvan tələb olunur.",
                    language));
        }

        Result<PricedOrderComputation> pricedResult = await _pricingService.ComputeAsync(
            effectiveOrderType,
            effectiveTipPercent,
            MapCartLines(cart),
            settings,
            language,
            requireExplicitRequiredOptions: true,
            allowUnavailableWarnings: false,
            cancellationToken);

        if (pricedResult.IsFailure || pricedResult.Value is null)
        {
            return Result<CheckoutResponse>.ValidationFailure(
                pricedResult.ValidationErrors,
                pricedResult.ErrorMessage ?? LocalizedText.Pick(
                    "Cart contains invalid or unavailable items.",
                    "Səbətdə etibarsız və ya mövcud olmayan məhsullar var.",
                    language));
        }

        PricedOrderComputation priced = pricedResult.Value;
        if (effectiveOrderType == OrderType.Delivery && !priced.Quote.MeetsDeliveryMinimum)
        {
            return Result<CheckoutResponse>.ValidationFailure(
                nameof(OrderType),
                LocalizedText.Pick(
                    $"Delivery requires a minimum subtotal of {priced.Quote.FormattedDeliveryMinimum}.",
                    $"Çatdırılma üçün minimum sifariş məbləği {priced.Quote.FormattedDeliveryMinimum} olmalıdır.",
                    language));
        }

        string? customerEmail = string.IsNullOrWhiteSpace(request.Email) ? null : request.Email.Trim();
        string actorRole = UserRoleNames.Customer;
        string actorName = customerEmail ?? request.CustomerName.Trim();

        if (userId.HasValue)
        {
            ApplicationUser? authUser = await _db.Users
                .AsNoTracking()
                .FirstOrDefaultAsync(u => u.Id == userId.Value, cancellationToken);

            if (authUser is not null)
            {
                customerEmail ??= authUser.Email;
                actorName = authUser.Email ?? authUser.UserName ?? actorName;
            }
        }
        else
        {
            actorRole = "Guest";
        }

        string? combinedNotes = BuildOrderNotes(canonicalPaymentMethod, addressInstructions, request.Notes);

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
                        OrderType = effectiveOrderType,
                        Status = OrderStatus.Received,
                        Language = language,
                        CustomerName = request.CustomerName.Trim(),
                        CustomerPhone = request.Phone.Trim(),
                        CustomerEmail = customerEmail,
                        DeliveryAddress = effectiveOrderType == OrderType.Delivery ? resolvedAddress : null,
                        DeliveryNotes = combinedNotes,
                        TipPercent = effectiveTipPercent,
                        SubtotalUsd = priced.Quote.SubtotalUsd,
                        SubtotalAzn = priced.Quote.SubtotalAzn,
                        DeliveryFeeUsd = priced.Quote.DeliveryFeeUsd,
                        DeliveryFeeAzn = priced.Quote.DeliveryFeeAzn,
                        TipUsd = priced.Quote.TipUsd,
                        TipAzn = priced.Quote.TipAzn,
                        TotalUsd = priced.Quote.TotalUsd,
                        TotalAzn = priced.Quote.TotalAzn,
                        EstimatedMinutes = priced.Quote.EstimatedMinutes,
                        CustomerUserId = userId
                    };

                    var giftCardsToIssue = new List<(OrderItem Item, PricedLine Line)>();

                    foreach (PricedLine line in priced.Lines)
                    {
                        if (line.IsGiftCard)
                        {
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
                        ChangedBy = userId.HasValue ? actorName : "Guest",
                        NoteEn = $"Order received via {canonicalPaymentMethod}.",
                        NoteAz = $"Sifariş {canonicalPaymentMethod} ödəniş üsulu ilə qəbul edildi."
                    });

                    _db.Orders.Add(order);
                    await _db.SaveChangesAsync(cancellationToken);

                    var issuedGiftCardCodes = new List<string>(giftCardsToIssue.Count);
                    if (giftCardsToIssue.Count > 0)
                    {
                        foreach ((OrderItem giftOrderItem, PricedLine lineMeta) in giftCardsToIssue)
                        {
                            string code = CodeGenerator.GenerateGiftCardCode();
                            issuedGiftCardCodes.Add(code);

                            _db.GiftCards.Add(new GiftCard
                            {
                                Code = code,
                                OrderId = order.Id,
                                OrderItemId = giftOrderItem.Id,
                                InitialAmountUsd = lineMeta.UnitPriceUsd,
                                InitialAmountAzn = lineMeta.UnitPriceAzn,
                                RemainingBalanceUsd = lineMeta.UnitPriceUsd,
                                RemainingBalanceAzn = lineMeta.UnitPriceAzn,
                                Status = GiftCardStatus.Active,
                                SenderName = order.CustomerName,
                                RecipientEmail = order.CustomerEmail,
                                PersonalMessage = lineMeta.SpecialInstructions,
                                ExpiresAtUtc = utcNow.AddYears(2)
                            });
                        }
                    }

                    Cart trackedCart = await _db.Carts.FirstAsync(c => c.Id == cart.Id, cancellationToken);
                    trackedCart.Status = CartStatus.CheckedOut;
                    trackedCart.AnonymousToken = null;
                    trackedCart.OrderType = effectiveOrderType;
                    trackedCart.TipPercent = effectiveTipPercent;
                    trackedCart.UpdatedAtUtc = utcNow;

                    await _auditService.LogAsync(
                        userId: userId,
                        userName: actorName,
                        role: actorRole,
                        action: "CartCheckedOut",
                        entityName: nameof(Order),
                        entityId: order.OrderNumber,
                        details: new
                        {
                            cartId = cart.Id,
                            orderType = effectiveOrderType.ToString(),
                            paymentMethod = canonicalPaymentMethod,
                            order.TotalUsd,
                            order.TotalAzn,
                            giftCardCodes = issuedGiftCardCodes
                        },
                        ip: clientIp,
                        saveChanges: false,
                        cancellationToken: cancellationToken);

                    await _db.SaveChangesAsync(cancellationToken);
                    await tx.CommitAsync(cancellationToken);

                    DateTime etaUtc = utcNow.AddMinutes(order.EstimatedMinutes);
                    return Result<CheckoutResponse>.Success(new CheckoutResponse(
                        OrderNumber: order.OrderNumber,
                        EtaUtc: etaUtc,
                        Total: order.GetTotal(language),
                        TotalUsd: order.TotalUsd,
                        TotalAzn: order.TotalAzn,
                        FormattedTotal: order.GetFormattedTotal(language),
                        CurrencySymbol: GetCurrencySymbol(language),
                        Status: order.Status,
                        EstimatedMinutes: order.EstimatedMinutes,
                        PaymentMethod: canonicalPaymentMethod,
                        GiftCardCodes: issuedGiftCardCodes));
                }
                catch (DbUpdateException ex) when (IsUniqueConstraintViolation(ex))
                {
                    await tx.RollbackAsync(cancellationToken);
                    _db.ChangeTracker.Clear();
                    _logger.LogWarning(
                        ex,
                        "Order or gift card code collision during cart checkout (attempt {Attempt}/{Max}).",
                        attempt,
                        MaxOrderCodeRetries);
                }
            }

            return Result<CheckoutResponse>.Conflict(
                LocalizedText.Pick(
                    "Unable to generate a unique order number. Please retry checkout.",
                    "Unikal sifariş nömrəsi yaratmaq mümkün olmadı. Zəhmət olmasa yenidən cəhd edin.",
                    language),
                "ORDER_NUMBER_COLLISION");
        });
    }

    private async Task<Cart?> FindActiveCartAsync(
        int? userId,
        Guid? guestToken,
        CancellationToken cancellationToken)
    {
        if (userId.HasValue)
        {
            if (guestToken.HasValue)
            {
                await _cartMergeService.MergeGuestCartAsync(userId.Value, guestToken.Value, cancellationToken);
            }

            return await _db.Carts
                .Include(c => c.Items)
                    .ThenInclude(i => i.AddOnOptions)
                .FirstOrDefaultAsync(
                    c => c.CustomerUserId == userId.Value && c.Status == CartStatus.Active,
                    cancellationToken);
        }

        if (!guestToken.HasValue || guestToken.Value == Guid.Empty)
        {
            return null;
        }

        return await _db.Carts
            .Include(c => c.Items)
                .ThenInclude(i => i.AddOnOptions)
            .FirstOrDefaultAsync(
                c => c.AnonymousToken == guestToken.Value && c.Status == CartStatus.Active && c.CustomerUserId == null,
                cancellationToken);
    }

    private async Task<Cart> ResolveOrCreateActiveCartAsync(
        int? userId,
        Guid? guestToken,
        Language language,
        CancellationToken cancellationToken)
    {
        Cart? existing = await FindActiveCartAsync(userId, guestToken, cancellationToken);
        if (existing is not null)
        {
            return existing;
        }

        DateTime utcNow = _timeProvider.GetUtcNow().UtcDateTime;
        var created = new Cart
        {
            CustomerUserId = userId,
            AnonymousToken = userId.HasValue
                ? null
                : (guestToken.HasValue && guestToken.Value != Guid.Empty ? guestToken.Value : Guid.NewGuid()),
            Language = language,
            Status = CartStatus.Active,
            OrderType = OrderType.Delivery,
            TipPercent = 0,
            UpdatedAtUtc = utcNow
        };

        _db.Carts.Add(created);
        await _db.SaveChangesAsync(cancellationToken);
        return created;
    }

    private async Task<Result<CartOperationResult>> BuildCartResultAsync(
        Cart cart,
        Language language,
        CancellationToken cancellationToken)
    {
        BrasaOperationalSettings settings = await _settingsReader.GetAsync(cancellationToken);
        Result<PricedOrderComputation> pricedResult = await _pricingService.ComputeAsync(
            cart.OrderType,
            cart.TipPercent,
            MapCartLines(cart),
            settings,
            language,
            requireExplicitRequiredOptions: true,
            allowUnavailableWarnings: true,
            cancellationToken);

        if (pricedResult.IsFailure || pricedResult.Value is null)
        {
            return Result<CartOperationResult>.ValidationFailure(
                pricedResult.ValidationErrors,
                pricedResult.ErrorMessage ?? "Could not price cart.");
        }

        PricedOrderComputation priced = pricedResult.Value;
        OrderQuoteResponseDto q = priced.Quote;

        List<CartItemDto> responseItems = priced.Lines
            .Select(l => new CartItemDto(
                Id: l.SourceLineId ?? 0,
                MenuItemId: l.MenuItemId,
                Name: LocalizedText.Pick(l.NameEn, l.NameAz, language),
                ImageUrl: l.ImageUrl,
                Quantity: l.Quantity,
                UnitPrice: Money.Pick(l.UnitPriceUsd + l.OptionsUnitPriceUsd, l.UnitPriceAzn + l.OptionsUnitPriceAzn, language),
                LineTotal: Money.Pick(l.LineTotalUsd, l.LineTotalAzn, language),
                Options: l.Options
                    .Select(o => new CartItemOptionDto(
                        Id: o.OptionId,
                        OptionType: o.OptionType,
                        Name: LocalizedText.Pick(o.NameEn, o.NameAz, language),
                        ExtraPrice: Money.Pick(o.ExtraPriceUsd, o.ExtraPriceAzn, language),
                        FormattedExtraPrice: Money.Format(o.ExtraPriceUsd, o.ExtraPriceAzn, language)))
                    .ToList(),
                Note: l.SpecialInstructions,
                IsGiftCard: l.IsGiftCard))
            .ToList();

        var cartDto = new CartResponse(
            CartId: cart.Id,
            Items: responseItems,
            ItemCount: responseItems.Sum(i => i.Quantity),
            Subtotal: q.Subtotal,
            DeliveryFee: q.DeliveryFee,
            FreeDeliveryThreshold: q.FreeDeliveryThreshold,
            FreeDeliveryRemaining: q.FreeDeliveryRemaining,
            FreeDeliveryProgressPercent: q.FreeDeliveryProgressPercent,
            TipPercent: q.TipPercent,
            TipAmount: q.Tip,
            Total: q.Total,
            SubtotalUsd: q.SubtotalUsd,
            SubtotalAzn: q.SubtotalAzn,
            DeliveryFeeUsd: q.DeliveryFeeUsd,
            DeliveryFeeAzn: q.DeliveryFeeAzn,
            TipUsd: q.TipUsd,
            TipAzn: q.TipAzn,
            TotalUsd: q.TotalUsd,
            TotalAzn: q.TotalAzn,
            CurrencySymbol: GetCurrencySymbol(language),
            OrderType: q.OrderType,
            MeetsMinimum: q.MeetsDeliveryMinimum,
            MinimumDelivery: q.DeliveryMinimum,
            EtaMinutes: q.EstimatedMinutes,
            Warnings: priced.Warnings,
            Language: language);

        return Result<CartOperationResult>.Success(new CartOperationResult(cartDto, cart.AnonymousToken));
    }

    private async Task<Result<ValidatedDishSelection>> ValidateDishSelectionAsync(
        int menuItemId,
        int? donenessOptionId,
        int? sideOptionId,
        IReadOnlyList<int>? addOnOptionIds,
        Language language,
        CancellationToken cancellationToken)
    {
        MenuItem? menuItem = await _db.MenuItems
            .AsNoTracking()
            .Include(m => m.OptionLinks)
                .ThenInclude(l => l.MenuItemOption)
            .FirstOrDefaultAsync(m => m.Id == menuItemId, cancellationToken);

        if (menuItem is null)
        {
            return Result<ValidatedDishSelection>.ValidationFailure(
                nameof(AddCartItemRequest.MenuItemId),
                LocalizedText.Pick(
                    "Requested menu item does not exist.",
                    "Seçilmiş menyu məhsulu mövcud deyil.",
                    language));
        }

        if (!menuItem.IsAvailable)
        {
            return Result<ValidatedDishSelection>.ValidationFailure(
                nameof(AddCartItemRequest.MenuItemId),
                LocalizedText.Pick(
                    $"{menuItem.NameEn} is currently unavailable.",
                    $"{menuItem.NameAz} hazırda mövcud deyil.",
                    language));
        }

        Dictionary<int, MenuItemOptionLink> availableLinks = menuItem.OptionLinks
            .Where(l => l.MenuItemOption is { IsAvailable: true })
            .ToDictionary(l => l.MenuItemOptionId);

        bool dishHasDoneness = menuItem.ApplicableOptionKind == OptionApplicability.Meat ||
            availableLinks.Values.Any(l => l.MenuItemOption!.OptionType == OptionType.Doneness);

        if (dishHasDoneness)
        {
            if (!donenessOptionId.HasValue)
            {
                return Result<ValidatedDishSelection>.ValidationFailure(
                    nameof(AddCartItemRequest.DonenessOptionId),
                    LocalizedText.Pick(
                        $"Please select a doneness option for {menuItem.NameEn}.",
                        $"{menuItem.NameAz} üçün bişmə dərəcəsi seçin.",
                        language));
            }

            if (!availableLinks.TryGetValue(donenessOptionId.Value, out MenuItemOptionLink? donenessLink) ||
                donenessLink.MenuItemOption!.OptionType != OptionType.Doneness)
            {
                return Result<ValidatedDishSelection>.ValidationFailure(
                    nameof(AddCartItemRequest.DonenessOptionId),
                    LocalizedText.Pick(
                        $"Doneness option #{donenessOptionId.Value} is not applicable for {menuItem.NameEn}.",
                        $"#{donenessOptionId.Value} bişmə dərəcəsi {menuItem.NameAz} üçün uyğun deyil.",
                        language));
            }
        }
        else if (donenessOptionId.HasValue)
        {
            return Result<ValidatedDishSelection>.ValidationFailure(
                nameof(AddCartItemRequest.DonenessOptionId),
                LocalizedText.Pick(
                    $"Doneness selection is not applicable for {menuItem.NameEn}.",
                    $"Bişmə dərəcəsi seçimi {menuItem.NameAz} üçün tətbiq edilmir.",
                    language));
        }

        if (sideOptionId.HasValue)
        {
            if (!availableLinks.TryGetValue(sideOptionId.Value, out MenuItemOptionLink? sideLink) ||
                sideLink.MenuItemOption!.OptionType != OptionType.Side)
            {
                return Result<ValidatedDishSelection>.ValidationFailure(
                    nameof(AddCartItemRequest.SideOptionId),
                    LocalizedText.Pick(
                        $"Side option #{sideOptionId.Value} is not applicable for {menuItem.NameEn}.",
                        $"#{sideOptionId.Value} qarnir seçimi {menuItem.NameAz} üçün uyğun deyil.",
                        language));
            }
        }

        int[] distinctAddOns = (addOnOptionIds ?? Array.Empty<int>())
            .Where(id => id > 0)
            .Distinct()
            .OrderBy(id => id)
            .ToArray();

        foreach (int addOnId in distinctAddOns)
        {
            if (!availableLinks.TryGetValue(addOnId, out MenuItemOptionLink? addOnLink) ||
                addOnLink.MenuItemOption!.OptionType != OptionType.AddOn)
            {
                return Result<ValidatedDishSelection>.ValidationFailure(
                    nameof(AddCartItemRequest.AddOnOptionIds),
                    LocalizedText.Pick(
                        $"Add-on option #{addOnId} is not applicable or unavailable for {menuItem.NameEn}.",
                        $"#{addOnId} əlavəsi {menuItem.NameAz} üçün uyğun və ya aktiv deyil.",
                        language));
            }
        }

        return Result<ValidatedDishSelection>.Success(
            new ValidatedDishSelection(donenessOptionId, sideOptionId, distinctAddOns));
    }

    private static IReadOnlyList<PricingLineInput> MapCartLines(Cart cart)
    {
        var result = new List<PricingLineInput>(cart.Items.Count);
        foreach (CartItem item in cart.Items.OrderBy(i => i.Id))
        {
            var selectedIds = new List<int>();
            if (item.DonenessOptionId.HasValue)
            {
                selectedIds.Add(item.DonenessOptionId.Value);
            }

            if (item.SideOptionId.HasValue)
            {
                selectedIds.Add(item.SideOptionId.Value);
            }

            selectedIds.AddRange(item.AddOnOptions.Select(o => o.MenuItemOptionId));

            result.Add(new PricingLineInput(
                SourceLineId: item.Id,
                MenuItemId: item.MenuItemId,
                IsGiftCard: item.IsGiftCard,
                CustomGiftCardUsd: item.GiftCardAmountUsd,
                CustomGiftCardAzn: item.GiftCardAmountAzn,
                Quantity: item.Quantity,
                SelectedOptionIds: selectedIds,
                SpecialInstructions: item.Note,
                GiftCardRecipientName: null,
                GiftCardRecipientEmail: null,
                GiftCardSenderName: null,
                GiftCardPersonalMessage: null));
        }

        return result;
    }

    private static string BuildDishLineKey(CartItem item) =>
        BuildDishLineKey(
            item.MenuItemId ?? 0,
            item.DonenessOptionId,
            item.SideOptionId,
            item.AddOnOptions.Select(o => o.MenuItemOptionId).OrderBy(id => id).ToArray(),
            NormalizeNote(item.Note));

    private static string BuildDishLineKey(
        int menuItemId,
        int? donenessOptionId,
        int? sideOptionId,
        IReadOnlyList<int> addOnOptionIds,
        string? normalizedNote)
    {
        string addOns = string.Join(",", addOnOptionIds.OrderBy(id => id));
        return $"ITEM|{menuItemId}|{donenessOptionId}|{sideOptionId}|{addOns}|{normalizedNote ?? string.Empty}";
    }

    private static string? NormalizeNote(string? note) =>
        string.IsNullOrWhiteSpace(note) ? null : note.Trim();

    private static string GetCurrencySymbol(Language language) =>
        language == Language.Az ? "₼" : "$";

    private static string? BuildOrderNotes(string paymentMethod, string? addressInstructions, string? userNotes)
    {
        var parts = new List<string> { $"Payment: {paymentMethod}" };
        if (!string.IsNullOrWhiteSpace(addressInstructions))
        {
            parts.Add($"Address notes: {addressInstructions.Trim()}");
        }

        if (!string.IsNullOrWhiteSpace(userNotes))
        {
            parts.Add(userNotes.Trim());
        }

        string joined = string.Join(" | ", parts);
        return joined.Length <= 500 ? joined : joined[..500];
    }

    private static bool IsUniqueConstraintViolation(DbUpdateException ex) =>
        ex.InnerException is SqlException sqlEx && (sqlEx.Number == 2601 || sqlEx.Number == 2627);

    private sealed record ValidatedDishSelection(
        int? DonenessOptionId,
        int? SideOptionId,
        IReadOnlyList<int> AddOnOptionIds);
}
