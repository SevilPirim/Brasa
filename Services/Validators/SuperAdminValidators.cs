// File: Services/Validators/SuperAdminValidators.cs
using System;
using System.Net.Mail;
using System.Threading;
using System.Threading.Tasks;
using Brasa.Domain.Entities;
using Brasa.Domain.Enums;
using Brasa.Services.Common;
using Brasa.Services.DTOs;

namespace Brasa.Services.Validators;

/// <summary>
/// Manual validator for <see cref="CreateAdminUserRequest"/> without FluentValidation.
/// </summary>
public sealed class CreateAdminUserRequestValidator : IRequestValidator<CreateAdminUserRequest>
{
    /// <inheritdoc />
    public Task<ValidationSummary> ValidateAsync(
        CreateAdminUserRequest request,
        Language language,
        CancellationToken cancellationToken = default)
    {
        var summary = new ValidationSummary();

        string email = request.Email?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(email) || !MailAddress.TryCreate(email, out _))
        {
            summary.AddError(nameof(request.Email), LocalizedText.Pick(
                "A valid staff email address is required.",
                "Etibarlı əməkdaş e-poçt ünvanı tələb olunur.",
                language));
        }

        if (string.IsNullOrWhiteSpace(request.FullName) || request.FullName.Trim().Length < 2)
        {
            summary.AddError(nameof(request.FullName), LocalizedText.Pick(
                "Full name must be at least 2 characters.",
                "Tam ad ən azı 2 simvol olmalıdır.",
                language));
        }

        ValidatePassword(summary, nameof(request.TemporaryPassword), request.TemporaryPassword, language);

        Result<string> roleCheck = SuperAdminRoleSafetyRules.ValidateCreateAdminRole(request.Role, language);
        if (!roleCheck.IsSuccess)
        {
            summary.AddError(nameof(request.Role), roleCheck.ErrorMessage ?? "Invalid admin role.");
        }

        return Task.FromResult(summary);
    }

    internal static void ValidatePassword(
        ValidationSummary summary,
        string fieldName,
        string? password,
        Language language)
    {
        if (string.IsNullOrWhiteSpace(password) || password.Length < 8)
        {
            summary.AddError(fieldName, LocalizedText.Pick(
                "Password must be at least 8 characters long.",
                "Şifrə ən azı 8 simvoldan ibarət olmalıdır.",
                language));
            return;
        }

        bool hasUpper = false;
        bool hasLower = false;
        bool hasDigit = false;
        foreach (char ch in password)
        {
            if (char.IsUpper(ch)) hasUpper = true;
            else if (char.IsLower(ch)) hasLower = true;
            else if (char.IsDigit(ch)) hasDigit = true;
        }

        if (!hasUpper || !hasLower || !hasDigit)
        {
            summary.AddError(fieldName, LocalizedText.Pick(
                "Password must include uppercase letters, lowercase letters, and at least one digit.",
                "Şifrədə böyük hərf, kiçik hərf və ən azı bir rəqəm olmalıdır.",
                language));
        }
    }
}

/// <summary>
/// Manual validator for <see cref="ResetAdminPasswordRequest"/>.
/// </summary>
public sealed class ResetAdminPasswordRequestValidator : IRequestValidator<ResetAdminPasswordRequest>
{
    /// <inheritdoc />
    public Task<ValidationSummary> ValidateAsync(
        ResetAdminPasswordRequest request,
        Language language,
        CancellationToken cancellationToken = default)
    {
        var summary = new ValidationSummary();
        CreateAdminUserRequestValidator.ValidatePassword(
            summary,
            nameof(request.NewTemporaryPassword),
            request.NewTemporaryPassword,
            language);

        return Task.FromResult(summary);
    }
}
