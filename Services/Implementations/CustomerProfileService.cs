// File: Services/Implementations/CustomerProfileService.cs
using System;
using System.Collections.Generic;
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
using Microsoft.EntityFrameworkCore;

namespace Brasa.Services.Implementations;

/// <summary>
/// Manages authenticated customer profile settings, avatar URL, and single-default saved addresses.
/// </summary>
public sealed class CustomerProfileService : ICustomerProfileService
{
    private readonly BrasaDbContext _db;
    private readonly IAuditService _auditService;
    private readonly ILocalizationService _localization;

    /// <summary>
    /// Initializes a new <see cref="CustomerProfileService"/>.
    /// </summary>
    public CustomerProfileService(
        BrasaDbContext db,
        IAuditService auditService,
        ILocalizationService localization)
    {
        _db = db;
        _auditService = auditService;
        _localization = localization;
    }

    /// <inheritdoc />
    public async Task<Result<CustomerProfileDto>> GetProfileAsync(
        int userId,
        CancellationToken cancellationToken = default)
    {
        ApplicationUser? user = await LoadUserWithProfileAsync(userId, cancellationToken);
        if (user is null)
        {
            return Result<CustomerProfileDto>.NotFound(
                LocalizedText.Pick(
                    "Customer profile was not found.",
                    "Müştəri profili tapılmadı.",
                    _localization.GetCurrentLanguage()),
                "USER_NOT_FOUND");
        }

        if (user.CustomerProfile is null)
        {
            user.CustomerProfile = new CustomerProfile
            {
                UserId = user.Id,
                DefaultLanguage = user.Language
            };
            _db.CustomerProfiles.Add(user.CustomerProfile);
            await _db.SaveChangesAsync(cancellationToken);
        }

        return Result<CustomerProfileDto>.Success(MapProfile(user));
    }

    /// <inheritdoc />
    public async Task<Result<CustomerProfileDto>> UpdateProfileAsync(
        int userId,
        UpdateCustomerProfileRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        ApplicationUser? user = await LoadUserWithProfileAsync(userId, cancellationToken);
        if (user is null)
        {
            return Result<CustomerProfileDto>.NotFound(
                LocalizedText.Pick(
                    "Customer account was not found.",
                    "Müştəri hesabı tapılmadı.",
                    _localization.GetCurrentLanguage()),
                "USER_NOT_FOUND");
        }

        CustomerProfile profile = EnsureProfileEntity(user);
        user.FullName = request.FullName.Trim();
        user.Language = request.Language;
        profile.Phone = string.IsNullOrWhiteSpace(request.Phone) ? null : request.Phone.Trim();
        profile.DefaultLanguage = request.Language;
        profile.MarketingOptIn = request.MarketingOptIn;
        profile.Notes = string.IsNullOrWhiteSpace(request.Notes) ? null : request.Notes.Trim();

        await _auditService.LogAsync(
            action: "CustomerProfileUpdated",
            entityName: nameof(CustomerProfile),
            entityId: user.Id.ToString(CultureInfo.InvariantCulture),
            details: new { user.FullName, language = user.Language.ToString(), profile.MarketingOptIn },
            saveChanges: false,
            cancellationToken: cancellationToken);

        await _db.SaveChangesAsync(cancellationToken);
        return Result<CustomerProfileDto>.Success(MapProfile(user));
    }

    /// <inheritdoc />
    public async Task<Result<CustomerProfileDto>> UpdateAvatarAsync(
        int userId,
        UpdateAvatarRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        ApplicationUser? user = await LoadUserWithProfileAsync(userId, cancellationToken);
        if (user is null)
        {
            return Result<CustomerProfileDto>.NotFound(
                LocalizedText.Pick(
                    "Customer account was not found.",
                    "Müştəri hesabı tapılmadı.",
                    _localization.GetCurrentLanguage()),
                "USER_NOT_FOUND");
        }

        EnsureProfileEntity(user);

        string? normalized = string.IsNullOrWhiteSpace(request.AvatarUrl) ? null : request.AvatarUrl.Trim();
        if (normalized is not null &&
            (!Uri.TryCreate(normalized, UriKind.Absolute, out Uri? uri) ||
             (uri.Scheme != Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeHttp)))
        {
            return Result<CustomerProfileDto>.ValidationFailure(
                nameof(request.AvatarUrl),
                LocalizedText.Pick(
                    "AvatarUrl must be a valid HTTP/HTTPS URL.",
                    "AvatarUrl etibarlı HTTP/HTTPS ünvanı olmalıdır.",
                    user.Language));
        }

        user.AvatarUrl = normalized;

        await _auditService.LogAsync(
            action: "CustomerAvatarUpdated",
            entityName: nameof(ApplicationUser),
            entityId: user.Id.ToString(CultureInfo.InvariantCulture),
            details: new { hasAvatar = normalized is not null },
            saveChanges: false,
            cancellationToken: cancellationToken);

        await _db.SaveChangesAsync(cancellationToken);
        return Result<CustomerProfileDto>.Success(MapProfile(user));
    }

    /// <inheritdoc />
    public async Task<Result<IReadOnlyList<CustomerAddressDto>>> GetAddressesAsync(
        int userId,
        CancellationToken cancellationToken = default)
    {
        List<CustomerAddress> addresses = await _db.CustomerAddresses
            .AsNoTracking()
            .Where(a => a.CustomerProfile != null && a.CustomerProfile.UserId == userId)
            .OrderByDescending(a => a.IsDefault)
            .ThenBy(a => a.Id)
            .ToListAsync(cancellationToken);

        IReadOnlyList<CustomerAddressDto> dtos = addresses.Select(MapAddress).ToList();
        return Result<IReadOnlyList<CustomerAddressDto>>.Success(dtos);
    }

    /// <inheritdoc />
    public async Task<Result<CustomerAddressDto>> CreateAddressAsync(
        int userId,
        SaveCustomerAddressRequest request,
        Language language,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        ApplicationUser? user = await LoadUserWithProfileAsync(userId, cancellationToken);
        if (user is null)
        {
            return Result<CustomerAddressDto>.NotFound(
                LocalizedText.Pick("Customer account not found.", "Müştəri hesabı tapılmadı.", language),
                "USER_NOT_FOUND");
        }

        CustomerProfile profile = EnsureProfileEntity(user);
        bool makeDefault = request.IsDefault || profile.Addresses.Count == 0;

        if (makeDefault)
        {
            foreach (CustomerAddress existing in profile.Addresses)
            {
                existing.IsDefault = false;
            }
        }

        var address = new CustomerAddress
        {
            Label = request.Label.Trim(),
            Line1 = request.Line1.Trim(),
            Line2 = string.IsNullOrWhiteSpace(request.Line2) ? null : request.Line2.Trim(),
            Instructions = string.IsNullOrWhiteSpace(request.Instructions) ? null : request.Instructions.Trim(),
            Latitude = request.Latitude,
            Longitude = request.Longitude,
            IsDefault = makeDefault
        };

        profile.Addresses.Add(address);
        await _db.SaveChangesAsync(cancellationToken);

        await _auditService.LogAsync(
            action: "CustomerAddressCreated",
            entityName: nameof(CustomerAddress),
            entityId: address.Id.ToString(CultureInfo.InvariantCulture),
            details: new { address.Label, address.IsDefault },
            saveChanges: true,
            cancellationToken: cancellationToken);

        return Result<CustomerAddressDto>.Success(MapAddress(address));
    }

    /// <inheritdoc />
    public async Task<Result<CustomerAddressDto>> UpdateAddressAsync(
        int userId,
        int addressId,
        SaveCustomerAddressRequest request,
        Language language,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        ApplicationUser? user = await LoadUserWithProfileAsync(userId, cancellationToken);
        if (user is null || user.CustomerProfile is null)
        {
            return Result<CustomerAddressDto>.NotFound(
                LocalizedText.Pick("Saved address was not found.", "Saxlanılmış ünvan tapılmadı.", language),
                "ADDRESS_NOT_FOUND");
        }

        CustomerProfile profile = user.CustomerProfile;
        CustomerAddress? target = profile.Addresses.FirstOrDefault(a => a.Id == addressId);
        if (target is null)
        {
            return Result<CustomerAddressDto>.NotFound(
                LocalizedText.Pick("Saved address was not found.", "Saxlanılmış ünvan tapılmadı.", language),
                "ADDRESS_NOT_FOUND");
        }

        target.Label = request.Label.Trim();
        target.Line1 = request.Line1.Trim();
        target.Line2 = string.IsNullOrWhiteSpace(request.Line2) ? null : request.Line2.Trim();
        target.Instructions = string.IsNullOrWhiteSpace(request.Instructions) ? null : request.Instructions.Trim();
        target.Latitude = request.Latitude;
        target.Longitude = request.Longitude;

        if (request.IsDefault)
        {
            foreach (CustomerAddress sibling in profile.Addresses)
            {
                sibling.IsDefault = sibling.Id == target.Id;
            }
        }
        else if (target.IsDefault)
        {
            CustomerAddress? fallback = profile.Addresses.FirstOrDefault(a => a.Id != target.Id);
            if (fallback is not null)
            {
                target.IsDefault = false;
                fallback.IsDefault = true;
            }
        }

        await _auditService.LogAsync(
            action: "CustomerAddressUpdated",
            entityName: nameof(CustomerAddress),
            entityId: target.Id.ToString(CultureInfo.InvariantCulture),
            details: new { target.Label, target.IsDefault },
            saveChanges: false,
            cancellationToken: cancellationToken);

        await _db.SaveChangesAsync(cancellationToken);
        return Result<CustomerAddressDto>.Success(MapAddress(target));
    }

    /// <inheritdoc />
    public async Task<Result> DeleteAddressAsync(
        int userId,
        int addressId,
        Language language,
        CancellationToken cancellationToken = default)
    {
        ApplicationUser? user = await LoadUserWithProfileAsync(userId, cancellationToken);
        if (user is null || user.CustomerProfile is null)
        {
            return Result.NotFound(
                LocalizedText.Pick("Saved address was not found.", "Saxlanılmış ünvan tapılmadı.", language),
                "ADDRESS_NOT_FOUND");
        }

        CustomerProfile profile = user.CustomerProfile;
        CustomerAddress? target = profile.Addresses.FirstOrDefault(a => a.Id == addressId);
        if (target is null)
        {
            return Result.NotFound(
                LocalizedText.Pick("Saved address was not found.", "Saxlanılmış ünvan tapılmadı.", language),
                "ADDRESS_NOT_FOUND");
        }

        bool wasDefault = target.IsDefault;
        _db.CustomerAddresses.Remove(target);
        profile.Addresses.Remove(target);

        if (wasDefault && profile.Addresses.Count > 0)
        {
            profile.Addresses.OrderBy(a => a.Id).First().IsDefault = true;
        }

        await _auditService.LogAsync(
            action: "CustomerAddressDeleted",
            entityName: nameof(CustomerAddress),
            entityId: addressId.ToString(CultureInfo.InvariantCulture),
            details: new { deletedLabel = target.Label },
            saveChanges: false,
            cancellationToken: cancellationToken);

        await _db.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    private Task<ApplicationUser?> LoadUserWithProfileAsync(int userId, CancellationToken cancellationToken) =>
        _db.Users
            .Include(u => u.CustomerProfile!)
                .ThenInclude(p => p.Addresses)
            .FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);

    private CustomerProfile EnsureProfileEntity(ApplicationUser user)
    {
        if (user.CustomerProfile is not null)
        {
            return user.CustomerProfile;
        }

        var profile = new CustomerProfile
        {
            UserId = user.Id,
            DefaultLanguage = user.Language
        };
        user.CustomerProfile = profile;
        _db.CustomerProfiles.Add(profile);
        return profile;
    }

    private static CustomerProfileDto MapProfile(ApplicationUser user)
    {
        CustomerProfile profile = user.CustomerProfile!;
        IReadOnlyList<CustomerAddressDto> addresses = profile.Addresses
            .OrderByDescending(a => a.IsDefault)
            .ThenBy(a => a.Id)
            .Select(MapAddress)
            .ToList();

        return new CustomerProfileDto(
            UserId: user.Id,
            Email: user.Email ?? string.Empty,
            FullName: user.FullName,
            Language: user.Language,
            AvatarUrl: user.AvatarUrl,
            Phone: profile.Phone,
            MarketingOptIn: profile.MarketingOptIn,
            Notes: profile.Notes,
            Addresses: addresses);
    }

    private static CustomerAddressDto MapAddress(CustomerAddress address) =>
        new(
            Id: address.Id,
            Label: address.Label,
            Line1: address.Line1,
            Line2: address.Line2,
            Instructions: address.Instructions,
            Latitude: address.Latitude,
            Longitude: address.Longitude,
            IsDefault: address.IsDefault);
}
