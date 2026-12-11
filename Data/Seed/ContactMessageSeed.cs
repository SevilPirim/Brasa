// File: Data/Seed/ContactMessageSeed.cs
using System;
using Brasa.Domain.Entities;
using Brasa.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Brasa.Data.Seed;

/// <summary>
/// Seeds two sample contact inquiries (one read, one unread) for Admin inbox verification.
/// </summary>
public static class ContactMessageSeed
{
    /// <summary>
    /// Applies fixed <see cref="ContactMessage"/> seed rows to the EF Core model builder.
    /// </summary>
    public static void Seed(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ContactMessage>().HasData(
            new ContactMessage
            {
                Id = 1,
                Name = "Orkhan Aliyev",
                Contact = "orkhan.aliyev@example.com",
                Subject = "Private dinner menu inquiry for 10 guests",
                Message = "Hello BRASA team, we are planning a milestone dinner for 10 people next Friday evening and would love to discuss sharing cuts and dietary accommodations.",
                IsRead = true,
                ReadAtUtc = new DateTime(2026, 2, 12, 14, 30, 0, DateTimeKind.Utc),
                Language = Language.En,
                CreatedAtUtc = new DateTime(2026, 2, 12, 11, 15, 0, DateTimeKind.Utc)
            },
            new ContactMessage
            {
                Id = 2,
                Name = "Səbinə Quliyeva",
                Contact = "+00 000 123 45 67",
                Subject = "Qlutensiz menyu seçimləri barədə sual",
                Message = "Salam, axşam saat 20:00 rezervasiyamız üçün qlutensiz başlanğıc və əsas yemək tövsiyələrinizi öyrənmək istərdik.",
                IsRead = false,
                ReadAtUtc = null,
                Language = Language.Az,
                CreatedAtUtc = new DateTime(2026, 3, 2, 16, 40, 0, DateTimeKind.Utc)
            });
    }
}
