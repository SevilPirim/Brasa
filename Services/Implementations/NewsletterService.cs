// File: Services/Implementations/NewsletterService.cs
using System;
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

namespace Brasa.Services.Implementations;

/// <summary>
/// Implements duplicate-safe newsletter subscription with first-visit complimentary dessert voucher tracking.
/// </summary>
public sealed class NewsletterService : INewsletterService
{
    private readonly BrasaDbContext _db;
    private readonly IRequestValidator<SubscribeNewsletterRequest> _validator;
    private readonly IAuditService _auditService;
    private readonly TimeProvider _timeProvider;

    /// <summary>
    /// Initializes a new <see cref="NewsletterService"/>.
    /// </summary>
    public NewsletterService(
        BrasaDbContext db,
        IRequestValidator<SubscribeNewsletterRequest> validator,
        IAuditService auditService,
        TimeProvider timeProvider)
    {
        _db = db;
        _validator = validator;
        _auditService = auditService;
        _timeProvider = timeProvider;
    }

    /// <inheritdoc />
    public async Task<Result<NewsletterSubscriptionDto>> SubscribeAsync(
        SubscribeNewsletterRequest request,
        Language language,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        ValidationSummary validation = await _validator.ValidateAsync(request, language, cancellationToken);
        if (!validation.IsValid)
        {
            return Result<NewsletterSubscriptionDto>.ValidationFailure(
                validation.ToDictionary(),
                validation.GetSummaryMessage(language));
        }

        string normalizedEmail = request.Email.Trim().ToLowerInvariant();
        NewsletterSubscriber? existing = await _db.NewsletterSubscribers
            .FirstOrDefaultAsync(s => s.Email == normalizedEmail, cancellationToken);

        if (existing is not null)
        {
            bool wasInactive = !existing.IsActive;
            if (!existing.IsActive || existing.Language != language)
            {
                existing.IsActive = true;
                existing.Language = language;
                await _db.SaveChangesAsync(cancellationToken);

                if (wasInactive)
                {
                    await _auditService.LogAsync(
                        action: "PublicNewsletterReactivated",
                        entityName: nameof(NewsletterSubscriber),
                        entityId: existing.Id.ToString(),
                        details: new { existing.Email, existing.FreeDessertCode, language = language.ToString() },
                        saveChanges: true,
                        cancellationToken: cancellationToken);
                }
            }

            return Result<NewsletterSubscriptionDto>.Success(BuildDto(existing, alreadySubscribed: true, language));
        }

        var subscriber = new NewsletterSubscriber
        {
            Email = normalizedEmail,
            HasFirstVisitFreeDessert = true,
            FreeDessertRedeemed = false,
            FreeDessertCode = CodeGenerator.GenerateFreeDessertCode(),
            Language = language,
            SubscribedAtUtc = _timeProvider.GetUtcNow().UtcDateTime,
            IsActive = true
        };

        try
        {
            _db.NewsletterSubscribers.Add(subscriber);
            await _db.SaveChangesAsync(cancellationToken);

            await _auditService.LogAsync(
                action: "PublicNewsletterSubscribed",
                entityName: nameof(NewsletterSubscriber),
                entityId: subscriber.Id.ToString(),
                details: new { subscriber.Email, subscriber.FreeDessertCode, language = language.ToString() },
                saveChanges: true,
                cancellationToken: cancellationToken);

            return Result<NewsletterSubscriptionDto>.Success(BuildDto(subscriber, alreadySubscribed: false, language));
        }
        catch (DbUpdateException ex) when (IsUniqueConstraintViolation(ex))
        {
            _db.ChangeTracker.Clear();
            NewsletterSubscriber? concurrent = await _db.NewsletterSubscribers
                .AsNoTracking()
                .FirstOrDefaultAsync(s => s.Email == normalizedEmail, cancellationToken);

            if (concurrent is not null)
            {
                return Result<NewsletterSubscriptionDto>.Success(BuildDto(concurrent, alreadySubscribed: true, language));
            }

            throw;
        }
    }

    private static NewsletterSubscriptionDto BuildDto(
        NewsletterSubscriber subscriber,
        bool alreadySubscribed,
        Language language)
    {
        string message = alreadySubscribed
            ? LocalizedText.Pick(
                "You are already on our hearth dispatch list.",
                "Siz artıq ocaq xəbər bülletenimizə abunəsiniz.",
                language)
            : LocalizedText.Pick(
                "Welcome to BRASA. Present your code on your first visit for a complimentary smoked dessert.",
                "BRASA-ya xoş gəldiniz. İlk gəlişinizdə kodu təqdim edərək pulsuz tüstülənmiş desert əldə edin.",
                language);

        return new NewsletterSubscriptionDto(
            subscriber.Email,
            alreadySubscribed,
            subscriber.HasFirstVisitFreeDessert,
            subscriber.FreeDessertCode,
            subscriber.Language,
            subscriber.SubscribedAtUtc,
            message);
    }

    private static bool IsUniqueConstraintViolation(DbUpdateException ex) =>
        ex.InnerException is SqlException sqlEx && (sqlEx.Number == 2601 || sqlEx.Number == 2627);
}
