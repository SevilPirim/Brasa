// File: Domain/Entities/AppSetting.cs
using System.ComponentModel.DataAnnotations;
using Brasa.Domain.Enums;

namespace Brasa.Domain.Entities;

/// <summary>
/// Dynamic key/value configuration entry storing business fees, thresholds, and operational rules.
/// </summary>
public class AppSetting : BaseEntity
{
    /// <summary>Unique configuration key (e.g., DeliveryMinSubtotalUsd, FreeDeliveryThresholdUsd).</summary>
    [Required(ErrorMessage = "Setting key is required.")]
    [MaxLength(80, ErrorMessage = "Setting key cannot exceed 80 characters.")]
    public string Key { get; set; } = string.Empty;

    /// <summary>String-serialized setting value.</summary>
    [Required(ErrorMessage = "Setting value is required.")]
    [MaxLength(500, ErrorMessage = "Setting value cannot exceed 500 characters.")]
    public string Value { get; set; } = string.Empty;

    /// <summary>Optional human-readable explanation in English.</summary>
    [MaxLength(240, ErrorMessage = "English description cannot exceed 240 characters.")]
    public string? DescriptionEn { get; set; }

    /// <summary>Optional human-readable explanation in Azerbaijani.</summary>
    [MaxLength(240, ErrorMessage = "Azerbaijani description cannot exceed 240 characters.")]
    public string? DescriptionAz { get; set; }

    /// <summary>Declared value type hint ("decimal", "int", "bool", or "string").</summary>
    [Required(ErrorMessage = "Value type is required.")]
    [MaxLength(40, ErrorMessage = "Value type cannot exceed 40 characters.")]
    public string ValueType { get; set; } = "string";

    /// <summary>Gets the localized setting description.</summary>
    public string? GetDescription(Language language) => LocalizedText.PickOptional(DescriptionEn, DescriptionAz, language);
}
