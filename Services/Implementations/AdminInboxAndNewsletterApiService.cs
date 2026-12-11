// File: Services/Implementations/AdminInboxAndNewsletterApiService.cs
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
/// Admin contact inbox and newsletter subscriber management service with UTF-8 BOM formula-safe CSV export.
/// </summary>
public sealed class AdminInboxAndNewsletterApiService : IAdminInboxAndNewsletterApiService
{
    private readonly BrasaDbContext _db;
    private readonly IAuditService _auditService;
    private readonly ILocalizationService _localization;
    private readonly TimeProvider _timeProvider;

    /// <summary>
    /// Initializes a new <see cref="AdminInboxAndNewsletterApiService"/>.
    /// </summary>
    public AdminInboxAndNewsletterApiService(
        BrasaDbContext db,
        IAuditService auditService,
        ILocalizationService localization,
        TimeProvider timeProvider)
    {
        _db = db;
        _auditService = auditService;
        _localization = localization;
        _timeProvider = timeProvider;
    }

    /// <inheritdoc />
    public async Task<Result<AdminContactInboxApiResponse>> GetMessagesAsync(
        bool? isRead,
        string? search,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        int unreadCount = await _db.ContactMessages
            .AsNoTracking()
            .CountAsync(m => !m.IsRead, cancellationToken);

        IQueryable<ContactMessage> query = _db.ContactMessages.AsNoTracking();

        if (isRead.HasValue)
        {
            query = query.Where(m => m.IsRead == isRead.Value);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            string term = search.Trim();
            query = query.Where(m =>
                m.Name.Contains(term) ||
                m.Contact.Contains(term) ||
                m.Subject.Contains(term) ||
                m.Message.Contains(term));
        }

        query = query
            .OrderBy(m => m.IsRead)
            .ThenByDescending(m => m.CreatedAtUtc);

        PagedResult<AdminApiContactMessageDto> paged = await query.ToPagedResultAsync(
            page,
            pageSize,
            MapMessage,
            maxPageSize: 100,
            cancellationToken: cancellationToken);

        return Result<AdminContactInboxApiResponse>.Success(
            new AdminContactInboxApiResponse(unreadCount, paged));
    }

    /// <inheritdoc />
    public async Task<Result<AdminApiContactMessageDto>> SetMessageReadAsync(
        int id,
        bool isRead,
        CancellationToken cancellationToken = default)
    {
        ContactMessage? message = await _db.ContactMessages
            .FirstOrDefaultAsync(m => m.Id == id, cancellationToken);

        if (message is null)
        {
            return Result<AdminApiContactMessageDto>.NotFound(
                LocalizedText.Pick($"Contact message #{id} was not found.", $"#{id} nömrəli əlaqə mesajı tapılmadı.", _localization.GetCurrentLanguage()),
                "MESSAGE_NOT_FOUND");
        }

        message.IsRead = isRead;
        message.ReadAtUtc = isRead ? (message.ReadAtUtc ?? _timeProvider.GetUtcNow().UtcDateTime) : null;

        await _auditService.LogAsync(
            isRead ? "AdminContactMarkedRead" : "AdminContactMarkedUnread",
            "ContactMessage",
            message.Id.ToString(),
            new { message.Subject, isRead },
            saveChanges: false,
            cancellationToken);

        await _db.SaveChangesAsync(cancellationToken);
        return Result<AdminApiContactMessageDto>.Success(MapMessage(message));
    }

    /// <inheritdoc />
    public async Task<Result> DeleteMessageAsync(int id, CancellationToken cancellationToken = default)
    {
        ContactMessage? message = await _db.ContactMessages
            .FirstOrDefaultAsync(m => m.Id == id, cancellationToken);

        if (message is null)
        {
            return Result.NotFound(
                LocalizedText.Pick($"Contact message #{id} was not found.", $"#{id} nömrəli əlaqə mesajı tapılmadı.", _localization.GetCurrentLanguage()),
                "MESSAGE_NOT_FOUND");
        }

        string subject = message.Subject;
        _db.ContactMessages.Remove(message);

        await _auditService.LogAsync(
            "AdminContactDeleted",
            "ContactMessage",
            id.ToString(),
            new { subject },
            saveChanges: false,
            cancellationToken);

        await _db.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    /// <inheritdoc />
    public async Task<Result<PagedResult<AdminApiNewsletterDto>>> GetSubscribersAsync(
        string? search,
        Language? language,
        bool? activeOnly,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        IQueryable<NewsletterSubscriber> query = BuildSubscriberQuery(search, language, activeOnly)
            .OrderByDescending(s => s.SubscribedAtUtc);

        PagedResult<AdminApiNewsletterDto> paged = await query.ToPagedResultAsync(
            page,
            pageSize,
            s => new AdminApiNewsletterDto(
                s.Id,
                s.Email,
                s.Language,
                s.HasFirstVisitFreeDessert,
                s.FreeDessertRedeemed,
                s.FreeDessertCode,
                s.IsActive,
                s.SubscribedAtUtc),
            maxPageSize: 100,
            cancellationToken: cancellationToken);

        return Result<PagedResult<AdminApiNewsletterDto>>.Success(paged);
    }

    /// <inheritdoc />
    public async Task<byte[]> ExportSubscribersCsvAsync(
        string? search,
        Language? language,
        bool? activeOnly,
        CancellationToken cancellationToken = default)
    {
        List<NewsletterSubscriber> rows = await BuildSubscriberQuery(search, language, activeOnly)
            .OrderByDescending(s => s.SubscribedAtUtc)
            .ToListAsync(cancellationToken);

        string[] headers =
        {
            "Id",
            "Email",
            "Language",
            "HasFreeDessert",
            "DessertRedeemed",
            "VoucherCode",
            "IsActive",
            "SubscribedAtUtc"
        };

        IEnumerable<IReadOnlyList<string?>> csvRows = rows.Select(row => new string?[]
        {
            row.Id.ToString(CultureInfo.InvariantCulture),
            row.Email,
            row.Language.ToString(),
            row.HasFirstVisitFreeDessert ? "true" : "false",
            row.FreeDessertRedeemed ? "true" : "false",
            row.FreeDessertCode ?? string.Empty,
            row.IsActive ? "true" : "false",
            row.SubscribedAtUtc.ToString("O", CultureInfo.InvariantCulture)
        });

        await _auditService.LogAsync(
            "AdminNewsletterExported",
            "NewsletterSubscriber",
            null,
            new { count = rows.Count, search, language, activeOnly },
            saveChanges: true,
            cancellationToken);

        return CsvExportHelper.BuildUtf8BomCsv(headers, csvRows);
    }

    private IQueryable<NewsletterSubscriber> BuildSubscriberQuery(
        string? search,
        Language? language,
        bool? activeOnly)
    {
        IQueryable<NewsletterSubscriber> query = _db.NewsletterSubscribers.AsNoTracking();

        if (activeOnly.HasValue)
        {
            query = query.Where(s => s.IsActive == activeOnly.Value);
        }

        if (language.HasValue)
        {
            query = query.Where(s => s.Language == language.Value);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            string term = search.Trim();
            query = query.Where(s =>
                s.Email.Contains(term) ||
                (s.FreeDessertCode != null && s.FreeDessertCode.Contains(term)));
        }

        return query;
    }

    private static AdminApiContactMessageDto MapMessage(ContactMessage m) =>
        new(
            m.Id,
            m.Name,
            m.Contact,
            m.Subject,
            m.Message,
            m.Language,
            m.IsRead,
            m.CreatedAtUtc);
}
