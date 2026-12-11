// File: Services/Implementations/ContactService.cs
using System;
using System.Threading;
using System.Threading.Tasks;
using Brasa.Data;
using Brasa.Domain.Entities;
using Brasa.Domain.Enums;
using Brasa.Services.Common;
using Brasa.Services.DTOs;
using Brasa.Services.Interfaces;
using Microsoft.Extensions.Caching.Memory;

namespace Brasa.Services.Implementations;

/// <summary>
/// Persists public contact inquiries with honeypot validation and per-key sliding-window rate limiting.
/// </summary>
public sealed class ContactService : IContactService
{
    private const int MaxSubmissionsPerWindow = 3;
    private static readonly TimeSpan RateLimitWindow = TimeSpan.FromMinutes(10);

    private readonly BrasaDbContext _db;
    private readonly IRequestValidator<SubmitContactRequest> _validator;
    private readonly IMemoryCache _cache;
    private readonly IAuditService _auditService;
    private readonly TimeProvider _timeProvider;

    /// <summary>
    /// Initializes a new <see cref="ContactService"/>.
    /// </summary>
    public ContactService(
        BrasaDbContext db,
        IRequestValidator<SubmitContactRequest> validator,
        IMemoryCache cache,
        IAuditService auditService,
        TimeProvider timeProvider)
    {
        _db = db;
        _validator = validator;
        _cache = cache;
        _auditService = auditService;
        _timeProvider = timeProvider;
    }

    /// <inheritdoc />
    public async Task<Result<ContactSubmissionDto>> SubmitMessageAsync(
        SubmitContactRequest request,
        string? rateLimitKey,
        Language language,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        ValidationSummary validation = await _validator.ValidateAsync(request, language, cancellationToken);
        if (!validation.IsValid)
        {
            return Result<ContactSubmissionDto>.ValidationFailure(
                validation.ToDictionary(),
                validation.GetSummaryMessage(language));
        }

        if (!TryConsumeRateLimitSlot(rateLimitKey))
        {
            return Result<ContactSubmissionDto>.Conflict(
                LocalizedText.Pick(
                    "Too many inquiries sent recently. Please wait a few minutes and try again.",
                    "Qısa müddətdə çox sayda mesaj göndərildi. Zəhmət olmasa bir neçə dəqiqə gözləyin.",
                    language),
                "CONTACT_RATE_LIMITED");
        }

        var message = new ContactMessage
        {
            Name = request.Name.Trim(),
            Contact = request.Contact.Trim(),
            Subject = request.Subject.Trim(),
            Message = request.Message.Trim(),
            IsRead = false,
            ReadAtUtc = null,
            Language = language
        };

        _db.ContactMessages.Add(message);
        await _db.SaveChangesAsync(cancellationToken);

        await _auditService.LogAsync(
            action: "PublicContactSubmitted",
            entityName: nameof(ContactMessage),
            entityId: message.Id.ToString(),
            details: new { message.Name, message.Subject, language = language.ToString() },
            saveChanges: true,
            cancellationToken: cancellationToken);

        string confirmation = LocalizedText.Pick(
            "Thank you. Our team has received your inquiry and will reply shortly.",
            "Təşəkkür edirik. Müraciətiniz komandamıza çatdı, tezliklə sizinlə əlaqə saxlayacağıq.",
            language);

        return Result<ContactSubmissionDto>.Success(new ContactSubmissionDto(
            message.Id,
            message.CreatedAtUtc,
            confirmation));
    }

    private bool TryConsumeRateLimitSlot(string? rawKey)
    {
        string normalizedKey = string.IsNullOrWhiteSpace(rawKey)
            ? "anonymous"
            : rawKey.Trim().ToLowerInvariant();

        string cacheKey = $"brasa:contact-rl:{normalizedKey}";
        DateTimeOffset now = _timeProvider.GetUtcNow();

        RateBucket bucket = _cache.GetOrCreate(cacheKey, entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = RateLimitWindow;
            return new RateBucket(now);
        })!;

        lock (bucket)
        {
            if (now - bucket.WindowStartUtc >= RateLimitWindow)
            {
                bucket.WindowStartUtc = now;
                bucket.Count = 1;
                return true;
            }

            if (bucket.Count >= MaxSubmissionsPerWindow)
            {
                return false;
            }

            bucket.Count++;
            return true;
        }
    }

    private sealed class RateBucket
    {
        public RateBucket(DateTimeOffset windowStartUtc)
        {
            WindowStartUtc = windowStartUtc;
        }

        public DateTimeOffset WindowStartUtc { get; set; }
        public int Count { get; set; }
    }
}
