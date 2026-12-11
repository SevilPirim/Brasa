// File: Services/Validators/OrderValidators.cs
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Brasa.Domain.Entities;
using Brasa.Domain.Enums;
using Brasa.Services.Common;
using Brasa.Services.DTOs;

namespace Brasa.Services.Validators;

/// <summary>
/// Shared order line and tip validation helper used by both quote and checkout validators.
/// </summary>
internal static class OrderValidationRules
{
    private static readonly EmailAddressAttribute EmailValidator = new();

    internal static void ValidateCart(
        ValidationSummary summary,
        OrderType orderType,
        int tipPercent,
        IReadOnlyList<OrderQuoteLineRequest>? items,
        BrasaOperationalSettings settings,
        Language language)
    {
        if (!settings.TipOptions.Contains(tipPercent))
        {
            string allowed = string.Join(", ", settings.TipOptions);
            summary.AddError(nameof(OrderQuoteRequest.TipPercent), LocalizedText.Pick(
                $"Tip percentage must be one of: {allowed}%.",
                $"Bəxşiş faizi bunlardan biri olmalıdır: {allowed}%.",
                language));
        }

        if (items is null || items.Count == 0)
        {
            summary.AddError(nameof(OrderQuoteRequest.Items), LocalizedText.Pick(
                "Your order must contain at least one item.",
                "Sifarişinizdə ən azı bir məhsul olmalıdır.",
                language));
            return;
        }

        for (int i = 0; i < items.Count; i++)
        {
            OrderQuoteLineRequest line = items[i];
            string prefix = $"Items[{i}]";

            if (line.Quantity is < 1 or > 99)
            {
                summary.AddError($"{prefix}.Quantity", LocalizedText.Pick(
                    "Item quantity must be between 1 and 99.",
                    "Məhsul sayı 1 ilə 99 arasında olmalıdır.",
                    language));
            }

            if (!line.IsGiftCard && line.MenuItemId is null or <= 0)
            {
                summary.AddError($"{prefix}.MenuItemId", LocalizedText.Pick(
                    "Each food/drink line must reference a valid menu item.",
                    "Hər yemək və ya içki sətri mövcud menyu məhsuluna istinad etməlidir.",
                    language));
            }

            if (!string.IsNullOrWhiteSpace(line.GiftCardRecipientEmail) &&
                !EmailValidator.IsValid(line.GiftCardRecipientEmail.Trim()))
            {
                summary.AddError($"{prefix}.GiftCardRecipientEmail", LocalizedText.Pick(
                    "Gift card recipient email address is invalid.",
                    "Hədiyyə kartı alıcısının e-poçt ünvanı düzgün deyil.",
                    language));
            }
        }
    }
}

/// <summary>
/// Validates <see cref="OrderQuoteRequest"/>.
/// </summary>
public sealed class OrderQuoteRequestValidator : IRequestValidator<OrderQuoteRequest>
{
    private readonly AppSettingsReader _settingsReader;

    /// <summary>
    /// Initializes a new <see cref="OrderQuoteRequestValidator"/>.
    /// </summary>
    public OrderQuoteRequestValidator(AppSettingsReader settingsReader)
    {
        _settingsReader = settingsReader;
    }

    /// <inheritdoc />
    public async Task<ValidationSummary> ValidateAsync(
        OrderQuoteRequest request,
        Language language,
        CancellationToken cancellationToken = default)
    {
        var summary = new ValidationSummary();
        BrasaOperationalSettings settings = await _settingsReader.GetAsync(cancellationToken);
        OrderValidationRules.ValidateCart(summary, request.OrderType, request.TipPercent, request.Items, settings, language);
        return summary;
    }
}

/// <summary>
/// Validates <see cref="CreateOrderRequest"/> including customer contact and delivery address requirements.
/// </summary>
public sealed class CreateOrderRequestValidator : IRequestValidator<CreateOrderRequest>
{
    private static readonly EmailAddressAttribute EmailValidator = new();
    private readonly AppSettingsReader _settingsReader;

    /// <summary>
    /// Initializes a new <see cref="CreateOrderRequestValidator"/>.
    /// </summary>
    public CreateOrderRequestValidator(AppSettingsReader settingsReader)
    {
        _settingsReader = settingsReader;
    }

    /// <inheritdoc />
    public async Task<ValidationSummary> ValidateAsync(
        CreateOrderRequest request,
        Language language,
        CancellationToken cancellationToken = default)
    {
        var summary = new ValidationSummary();
        BrasaOperationalSettings settings = await _settingsReader.GetAsync(cancellationToken);

        OrderValidationRules.ValidateCart(summary, request.OrderType, request.TipPercent, request.Items, settings, language);

        if (string.IsNullOrWhiteSpace(request.CustomerName) || request.CustomerName.Trim().Length < 2)
        {
            summary.AddError(nameof(request.CustomerName), LocalizedText.Pick(
                "Please enter your full name.",
                "Zəhmət olmasa ad və soyadınızı daxil edin.",
                language));
        }

        if (string.IsNullOrWhiteSpace(request.CustomerPhone) || request.CustomerPhone.Trim().Length < 5)
        {
            summary.AddError(nameof(request.CustomerPhone), LocalizedText.Pick(
                "Please enter a valid contact phone number.",
                "Zəhmət olmasa düzgün əlaqə telefonu daxil edin.",
                language));
        }

        if (!string.IsNullOrWhiteSpace(request.CustomerEmail) &&
            !EmailValidator.IsValid(request.CustomerEmail.Trim()))
        {
            summary.AddError(nameof(request.CustomerEmail), LocalizedText.Pick(
                "Customer email address format is invalid.",
                "E-poçt ünvanının formatı düzgün deyil.",
                language));
        }

        if (request.OrderType == OrderType.Delivery &&
            (string.IsNullOrWhiteSpace(request.DeliveryAddress) || request.DeliveryAddress.Trim().Length < 5))
        {
            summary.AddError(nameof(request.DeliveryAddress), LocalizedText.Pick(
                "A complete delivery address is required for delivery orders.",
                "Çatdırılma sifarişləri üçün tam ünvan daxil edilməlidir.",
                language));
        }

        return summary;
    }
}
