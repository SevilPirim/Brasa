// File: Services/Validators/PublicFormValidators.cs
using System;
using System.ComponentModel.DataAnnotations;
using System.Threading;
using System.Threading.Tasks;
using Brasa.Domain.Entities;
using Brasa.Domain.Enums;
using Brasa.Services.Common;
using Brasa.Services.DTOs;

namespace Brasa.Services.Validators;

/// <summary>
/// Validates <see cref="SubmitReviewRequest"/>.
/// </summary>
public sealed class SubmitReviewRequestValidator : IRequestValidator<SubmitReviewRequest>
{
    private readonly TimeProvider _timeProvider;

    /// <summary>
    /// Initializes a new <see cref="SubmitReviewRequestValidator"/>.
    /// </summary>
    public SubmitReviewRequestValidator(TimeProvider timeProvider)
    {
        _timeProvider = timeProvider;
    }

    /// <inheritdoc />
    public Task<ValidationSummary> ValidateAsync(
        SubmitReviewRequest request,
        Language language,
        CancellationToken cancellationToken = default)
    {
        var summary = new ValidationSummary();

        if (string.IsNullOrWhiteSpace(request.AuthorName) || request.AuthorName.Trim().Length < 2)
        {
            summary.AddError(nameof(request.AuthorName), LocalizedText.Pick(
                "Please enter your name (at least 2 characters).",
                "Zəhmət olmasa adınızı daxil edin (ən azı 2 simvol).",
                language));
        }

        if (request.Rating is < 1 or > 5)
        {
            summary.AddError(nameof(request.Rating), LocalizedText.Pick(
                "Rating must be between 1 and 5 stars.",
                "Qiymətləndirmə 1 ilə 5 ulduz arasında olmalıdır.",
                language));
        }

        string comment = request.Comment?.Trim() ?? string.Empty;
        if (comment.Length < 5)
        {
            summary.AddError(nameof(request.Comment), LocalizedText.Pick(
                "Please write at least 5 characters in your review.",
                "Zəhmət olmasa rəyinizdə ən azı 5 simvol yazın.",
                language));
        }

        if (request.VisitDate.HasValue)
        {
            DateOnly today = DateOnly.FromDateTime(_timeProvider.GetLocalNow().DateTime);
            if (request.VisitDate.Value > today)
            {
                summary.AddError(nameof(request.VisitDate), LocalizedText.Pick(
                    "Visit date cannot be in the future.",
                    "Ziyarət tarixi gələcəkdə ola bilməz.",
                    language));
            }
        }

        return Task.FromResult(summary);
    }
}

/// <summary>
/// Validates <see cref="SubmitContactRequest"/> including honeypot verification.
/// </summary>
public sealed class SubmitContactRequestValidator : IRequestValidator<SubmitContactRequest>
{
    /// <inheritdoc />
    public Task<ValidationSummary> ValidateAsync(
        SubmitContactRequest request,
        Language language,
        CancellationToken cancellationToken = default)
    {
        var summary = new ValidationSummary();

        if (!string.IsNullOrWhiteSpace(request.Website))
        {
            summary.AddError(nameof(request.Website), LocalizedText.Pick(
                "Automated spam submission detected.",
                "Avtomatlaşdırılmış spam göndərişi aşkarlandı.",
                language));
            return Task.FromResult(summary);
        }

        if (string.IsNullOrWhiteSpace(request.Name) || request.Name.Trim().Length < 2)
        {
            summary.AddError(nameof(request.Name), LocalizedText.Pick(
                "Please enter your name.",
                "Zəhmət olmasa adınızı daxil edin.",
                language));
        }

        if (string.IsNullOrWhiteSpace(request.Contact) || request.Contact.Trim().Length < 5)
        {
            summary.AddError(nameof(request.Contact), LocalizedText.Pick(
                "Please enter a valid email address or phone number.",
                "Zəhmət olmasa düzgün e-poçt və ya telefon nömrəsi daxil edin.",
                language));
        }

        if (string.IsNullOrWhiteSpace(request.Subject) || request.Subject.Trim().Length < 3)
        {
            summary.AddError(nameof(request.Subject), LocalizedText.Pick(
                "Please enter a subject for your message.",
                "Zəhmət olmasa mesajınız üçün mövzu daxil edin.",
                language));
        }

        if (string.IsNullOrWhiteSpace(request.Message) || request.Message.Trim().Length < 10)
        {
            summary.AddError(nameof(request.Message), LocalizedText.Pick(
                "Message must be at least 10 characters long.",
                "Mesaj ən azı 10 simvol uzunluğunda olmalıdır.",
                language));
        }

        return Task.FromResult(summary);
    }
}

/// <summary>
/// Validates <see cref="SubscribeNewsletterRequest"/>.
/// </summary>
public sealed class SubscribeNewsletterRequestValidator : IRequestValidator<SubscribeNewsletterRequest>
{
    private static readonly EmailAddressAttribute EmailValidator = new();

    /// <inheritdoc />
    public Task<ValidationSummary> ValidateAsync(
        SubscribeNewsletterRequest request,
        Language language,
        CancellationToken cancellationToken = default)
    {
        var summary = new ValidationSummary();

        string email = request.Email?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(email) || !EmailValidator.IsValid(email))
        {
            summary.AddError(nameof(request.Email), LocalizedText.Pick(
                "Please provide a valid email address.",
                "Zəhmət olmasa düzgün e-poçt ünvanı daxil edin.",
                language));
        }

        return Task.FromResult(summary);
    }
}
