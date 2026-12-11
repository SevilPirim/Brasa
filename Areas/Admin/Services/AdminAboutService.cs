// File: Areas/Admin/Services/AdminAboutService.cs
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Brasa.Areas.Admin.Models;
using Brasa.Data;
using Brasa.Domain.Entities;
using Brasa.Services.Common;
using Microsoft.EntityFrameworkCore;

namespace Brasa.Areas.Admin.Services;

/// <summary>
/// Manages bilingual About CMS copy and ordered statistic cards.
/// </summary>
public sealed class AdminAboutService : IAdminAboutService
{
    private readonly BrasaDbContext _db;

    /// <summary>
    /// Initializes a new <see cref="AdminAboutService"/>.
    /// </summary>
    public AdminAboutService(BrasaDbContext db)
    {
        _db = db;
    }

    /// <inheritdoc />
    public async Task<Result<AboutSectionEditViewModel>> GetAboutForEditAsync(CancellationToken cancellationToken = default)
    {
        AboutSection? section = await _db.AboutSections
            .AsNoTracking()
            .Include(a => a.Stats.OrderBy(s => s.SortOrder))
            .OrderBy(a => a.Id)
            .FirstOrDefaultAsync(cancellationToken);

        if (section is null)
        {
            return Result<AboutSectionEditViewModel>.Success(new AboutSectionEditViewModel());
        }

        return Result<AboutSectionEditViewModel>.Success(new AboutSectionEditViewModel
        {
            Id = section.Id,
            TitleEn = section.TitleEn,
            TitleAz = section.TitleAz,
            SubtitleEn = section.SubtitleEn,
            SubtitleAz = section.SubtitleAz,
            StoryParagraph1En = section.StoryParagraph1En,
            StoryParagraph1Az = section.StoryParagraph1Az,
            StoryParagraph2En = section.StoryParagraph2En,
            StoryParagraph2Az = section.StoryParagraph2Az,
            StoryParagraph3En = section.StoryParagraph3En,
            StoryParagraph3Az = section.StoryParagraph3Az,
            PhilosophyEn = section.PhilosophyEn,
            PhilosophyAz = section.PhilosophyAz,
            ChefName = section.ChefName,
            ChefRoleEn = section.ChefRoleEn,
            ChefRoleAz = section.ChefRoleAz,
            ChefQuoteEn = section.ChefQuoteEn,
            ChefQuoteAz = section.ChefQuoteAz,
            PrimaryImageUrl = section.PrimaryImageUrl,
            SecondaryImageUrl = section.SecondaryImageUrl,
            ChefImageUrl = section.ChefImageUrl,
            Stats = section.Stats
                .OrderBy(s => s.SortOrder)
                .Select(s => new AboutStatEditModel
                {
                    Id = s.Id,
                    Value = s.Value,
                    LabelEn = s.LabelEn,
                    LabelAz = s.LabelAz,
                    UnitEn = s.UnitEn,
                    UnitAz = s.UnitAz,
                    SortOrder = s.SortOrder
                })
                .ToList()
        });
    }

    /// <inheritdoc />
    public async Task<Result> SaveAboutAsync(AboutSectionEditViewModel model, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(model);

        AboutSection? section = await _db.AboutSections
            .Include(a => a.Stats)
            .OrderBy(a => a.Id)
            .FirstOrDefaultAsync(cancellationToken);

        if (section is null)
        {
            section = new AboutSection();
            _db.AboutSections.Add(section);
        }

        section.TitleEn = model.TitleEn.Trim();
        section.TitleAz = model.TitleAz.Trim();
        section.SubtitleEn = string.IsNullOrWhiteSpace(model.SubtitleEn) ? null : model.SubtitleEn.Trim();
        section.SubtitleAz = string.IsNullOrWhiteSpace(model.SubtitleAz) ? null : model.SubtitleAz.Trim();
        section.StoryParagraph1En = model.StoryParagraph1En.Trim();
        section.StoryParagraph1Az = model.StoryParagraph1Az.Trim();
        section.StoryParagraph2En = model.StoryParagraph2En.Trim();
        section.StoryParagraph2Az = model.StoryParagraph2Az.Trim();
        section.StoryParagraph3En = model.StoryParagraph3En.Trim();
        section.StoryParagraph3Az = model.StoryParagraph3Az.Trim();
        section.PhilosophyEn = model.PhilosophyEn.Trim();
        section.PhilosophyAz = model.PhilosophyAz.Trim();
        section.ChefName = model.ChefName.Trim();
        section.ChefRoleEn = model.ChefRoleEn.Trim();
        section.ChefRoleAz = model.ChefRoleAz.Trim();
        section.ChefQuoteEn = model.ChefQuoteEn.Trim();
        section.ChefQuoteAz = model.ChefQuoteAz.Trim();
        section.PrimaryImageUrl = model.PrimaryImageUrl.Trim();
        section.SecondaryImageUrl = string.IsNullOrWhiteSpace(model.SecondaryImageUrl) ? null : model.SecondaryImageUrl.Trim();
        section.ChefImageUrl = string.IsNullOrWhiteSpace(model.ChefImageUrl) ? null : model.ChefImageUrl.Trim();

        List<AboutStatEditModel> submittedStats = (model.Stats ?? new List<AboutStatEditModel>())
            .Where(s => !string.IsNullOrWhiteSpace(s.Value) &&
                        !string.IsNullOrWhiteSpace(s.LabelEn) &&
                        !string.IsNullOrWhiteSpace(s.LabelAz))
            .OrderBy(s => s.SortOrder)
            .ToList();

        HashSet<int> keptIds = submittedStats.Where(s => s.Id > 0).Select(s => s.Id).ToHashSet();
        List<AboutStat> removedStats = section.Stats.Where(s => !keptIds.Contains(s.Id)).ToList();
        foreach (AboutStat removed in removedStats)
        {
            section.Stats.Remove(removed);
            _db.AboutStats.Remove(removed);
        }

        for (int index = 0; index < submittedStats.Count; index++)
        {
            AboutStatEditModel row = submittedStats[index];
            int normalizedSort = index + 1;

            AboutStat? target = row.Id > 0
                ? section.Stats.FirstOrDefault(s => s.Id == row.Id)
                : null;

            if (target is null)
            {
                target = new AboutStat();
                section.Stats.Add(target);
            }

            target.Value = row.Value.Trim();
            target.LabelEn = row.LabelEn.Trim();
            target.LabelAz = row.LabelAz.Trim();
            target.UnitEn = string.IsNullOrWhiteSpace(row.UnitEn) ? null : row.UnitEn.Trim();
            target.UnitAz = string.IsNullOrWhiteSpace(row.UnitAz) ? null : row.UnitAz.Trim();
            target.SortOrder = normalizedSort;
        }

        await _db.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
