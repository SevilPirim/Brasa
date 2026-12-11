using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Brasa.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AboutSections",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TitleEn = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    TitleAz = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    SubtitleEn = table.Column<string>(type: "nvarchar(240)", maxLength: 240, nullable: true),
                    SubtitleAz = table.Column<string>(type: "nvarchar(240)", maxLength: 240, nullable: true),
                    StoryParagraph1En = table.Column<string>(type: "nvarchar(1500)", maxLength: 1500, nullable: false),
                    StoryParagraph1Az = table.Column<string>(type: "nvarchar(1500)", maxLength: 1500, nullable: false),
                    StoryParagraph2En = table.Column<string>(type: "nvarchar(1500)", maxLength: 1500, nullable: false),
                    StoryParagraph2Az = table.Column<string>(type: "nvarchar(1500)", maxLength: 1500, nullable: false),
                    StoryParagraph3En = table.Column<string>(type: "nvarchar(1500)", maxLength: 1500, nullable: false),
                    StoryParagraph3Az = table.Column<string>(type: "nvarchar(1500)", maxLength: 1500, nullable: false),
                    PhilosophyEn = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    PhilosophyAz = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    ChefName = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    ChefRoleEn = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    ChefRoleAz = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    ChefQuoteEn = table.Column<string>(type: "nvarchar(600)", maxLength: 600, nullable: false),
                    ChefQuoteAz = table.Column<string>(type: "nvarchar(600)", maxLength: 600, nullable: false),
                    PrimaryImageUrl = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    SecondaryImageUrl = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    ChefImageUrl = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AboutSections", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AdminUsers",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Username = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    DisplayName = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    PasswordHash = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    PasswordSalt = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    Role = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    LastLoginUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AdminUsers", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AppSettings",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Key = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    Value = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    DescriptionEn = table.Column<string>(type: "nvarchar(240)", maxLength: 240, nullable: true),
                    DescriptionAz = table.Column<string>(type: "nvarchar(240)", maxLength: 240, nullable: true),
                    ValueType = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AppSettings", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ContactMessages",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    Contact = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    Subject = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    Message = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    IsRead = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    ReadAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Language = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ContactMessages", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "MenuCategories",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Slug = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    NameEn = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    NameAz = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    DescriptionEn = table.Column<string>(type: "nvarchar(400)", maxLength: 400, nullable: true),
                    DescriptionAz = table.Column<string>(type: "nvarchar(400)", maxLength: 400, nullable: true),
                    SortOrder = table.Column<int>(type: "int", nullable: false),
                    IconKey = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MenuCategories", x => x.Id);
                    table.CheckConstraint("CK_MenuCategories_SortOrder_NonNegative", "[SortOrder] >= 0");
                });

            migrationBuilder.CreateTable(
                name: "MenuItemOptions",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Code = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    NameEn = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    NameAz = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    OptionType = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Applicability = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    ExtraPriceUsd = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    ExtraPriceAzn = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    IsRequired = table.Column<bool>(type: "bit", nullable: false),
                    IsAvailable = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    SortOrder = table.Column<int>(type: "int", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MenuItemOptions", x => x.Id);
                    table.CheckConstraint("CK_MenuItemOptions_ExtraPrices_NonNegative", "[ExtraPriceUsd] >= 0 AND [ExtraPriceAzn] >= 0");
                });

            migrationBuilder.CreateTable(
                name: "NewsletterSubscribers",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Email = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false, collation: "SQL_Latin1_General_CP1_CI_AS"),
                    HasFirstVisitFreeDessert = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    FreeDessertRedeemed = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    FreeDessertCode = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    Language = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: false),
                    SubscribedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NewsletterSubscribers", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Orders",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    OrderNumber = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    OrderType = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: false),
                    Language = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: false),
                    CustomerName = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    CustomerPhone = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    CustomerEmail = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: true),
                    DeliveryAddress = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    DeliveryNotes = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    TipPercent = table.Column<int>(type: "int", nullable: false),
                    SubtotalUsd = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    SubtotalAzn = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    DeliveryFeeUsd = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    DeliveryFeeAzn = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    TipUsd = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    TipAzn = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    TotalUsd = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    TotalAzn = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    EstimatedMinutes = table.Column<int>(type: "int", nullable: false),
                    CancelReason = table.Column<string>(type: "nvarchar(400)", maxLength: 400, nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Orders", x => x.Id);
                    table.CheckConstraint("CK_Orders_Amounts_NonNegative", "[SubtotalUsd] >= 0 AND [SubtotalAzn] >= 0 AND [DeliveryFeeUsd] >= 0 AND [DeliveryFeeAzn] >= 0 AND [TipUsd] >= 0 AND [TipAzn] >= 0 AND [TotalUsd] >= 0 AND [TotalAzn] >= 0");
                    table.CheckConstraint("CK_Orders_TipPercent_Allowed", "[TipPercent] IN (0, 10, 15)");
                });

            migrationBuilder.CreateTable(
                name: "RestaurantInfos",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    BrandName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    AddressEn = table.Column<string>(type: "nvarchar(240)", maxLength: 240, nullable: false),
                    AddressAz = table.Column<string>(type: "nvarchar(240)", maxLength: 240, nullable: false),
                    Phone = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    Email = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    WorkingHoursEn = table.Column<string>(type: "nvarchar(240)", maxLength: 240, nullable: false),
                    WorkingHoursAz = table.Column<string>(type: "nvarchar(240)", maxLength: 240, nullable: false),
                    OpeningTime = table.Column<TimeSpan>(type: "time", nullable: false),
                    KitchenClosingTime = table.Column<TimeSpan>(type: "time", nullable: false),
                    ClosingTime = table.Column<TimeSpan>(type: "time", nullable: false),
                    Latitude = table.Column<decimal>(type: "decimal(9,6)", precision: 9, scale: 6, nullable: false),
                    Longitude = table.Column<decimal>(type: "decimal(9,6)", precision: 9, scale: 6, nullable: false),
                    MapZoom = table.Column<int>(type: "int", nullable: false),
                    InstagramUrl = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    TaglineEn = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    TaglineAz = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RestaurantInfos", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "RestaurantTables",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Code = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    NameEn = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    NameAz = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    Area = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Capacity = table.Column<int>(type: "int", nullable: false),
                    FloorPlanX = table.Column<int>(type: "int", nullable: false),
                    FloorPlanY = table.Column<int>(type: "int", nullable: false),
                    FloorPlanWidth = table.Column<int>(type: "int", nullable: false),
                    FloorPlanHeight = table.Column<int>(type: "int", nullable: false),
                    Shape = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    SortOrder = table.Column<int>(type: "int", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RestaurantTables", x => x.Id);
                    table.CheckConstraint("CK_RestaurantTables_Capacity_Range", "[Capacity] BETWEEN 1 AND 20");
                });

            migrationBuilder.CreateTable(
                name: "Reviews",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    AuthorName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Rating = table.Column<int>(type: "int", nullable: false),
                    Comment = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    CommentEn = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    CommentAz = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    VisitDate = table.Column<DateOnly>(type: "date", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Language = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: false),
                    IsFeatured = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    ModerationNote = table.Column<string>(type: "nvarchar(400)", maxLength: 400, nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    DeletedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Reviews", x => x.Id);
                    table.CheckConstraint("CK_Reviews_Rating_Range", "[Rating] BETWEEN 1 AND 5");
                });

            migrationBuilder.CreateTable(
                name: "AboutStats",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    AboutSectionId = table.Column<int>(type: "int", nullable: false),
                    Value = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    LabelEn = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    LabelAz = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    UnitEn = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: true),
                    UnitAz = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: true),
                    SortOrder = table.Column<int>(type: "int", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AboutStats", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AboutStats_AboutSections_AboutSectionId",
                        column: x => x.AboutSectionId,
                        principalTable: "AboutSections",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "MenuItems",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CategoryId = table.Column<int>(type: "int", nullable: false),
                    Slug = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    NameEn = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    NameAz = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    DescriptionEn = table.Column<string>(type: "nvarchar(600)", maxLength: 600, nullable: false),
                    DescriptionAz = table.Column<string>(type: "nvarchar(600)", maxLength: 600, nullable: false),
                    ImageUnsplashId = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    PrepMinutes = table.Column<int>(type: "int", nullable: false),
                    DietTags = table.Column<int>(type: "int", nullable: false),
                    PriceUsd = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    PriceAzn = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    IsAvailable = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    IsFeatured = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    SortOrder = table.Column<int>(type: "int", nullable: false),
                    ApplicableOptionKind = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    DeletedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MenuItems", x => x.Id);
                    table.CheckConstraint("CK_MenuItems_PrepMinutes_Positive", "[PrepMinutes] >= 1");
                    table.CheckConstraint("CK_MenuItems_Prices_NonNegative", "[PriceUsd] >= 0 AND [PriceAzn] >= 0");
                    table.ForeignKey(
                        name: "FK_MenuItems_MenuCategories_CategoryId",
                        column: x => x.CategoryId,
                        principalTable: "MenuCategories",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "OrderStatusHistories",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    OrderId = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: false),
                    ChangedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ChangedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    NoteEn = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    NoteAz = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OrderStatusHistories", x => x.Id);
                    table.ForeignKey(
                        name: "FK_OrderStatusHistories_Orders_OrderId",
                        column: x => x.OrderId,
                        principalTable: "Orders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Reservations",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Code = table.Column<string>(type: "nvarchar(12)", maxLength: 12, nullable: false),
                    TableId = table.Column<int>(type: "int", nullable: true),
                    Date = table.Column<DateOnly>(type: "date", nullable: false),
                    TimeSlot = table.Column<TimeSpan>(type: "time", nullable: false),
                    Guests = table.Column<int>(type: "int", nullable: false),
                    Area = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    IsPrivateDining = table.Column<bool>(type: "bit", nullable: false),
                    IsCounterTasting = table.Column<bool>(type: "bit", nullable: false),
                    TastingPriceUsd = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    TastingPriceAzn = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    GuestName = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    Contact = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    Occasion = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: true),
                    Requests = table.Column<string>(type: "nvarchar(600)", maxLength: 600, nullable: true),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Language = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: false),
                    StaffNotes = table.Column<string>(type: "nvarchar(400)", maxLength: 400, nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Reservations", x => x.Id);
                    table.CheckConstraint("CK_Reservations_Guests_Range", "[Guests] BETWEEN 1 AND 12");
                    table.CheckConstraint("CK_Reservations_TastingPrice_NonNegative", "[TastingPriceUsd] >= 0 AND [TastingPriceAzn] >= 0");
                    table.ForeignKey(
                        name: "FK_Reservations_RestaurantTables_TableId",
                        column: x => x.TableId,
                        principalTable: "RestaurantTables",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "MenuItemOptionLinks",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MenuItemId = table.Column<int>(type: "int", nullable: false),
                    MenuItemOptionId = table.Column<int>(type: "int", nullable: false),
                    SortOrder = table.Column<int>(type: "int", nullable: false),
                    IsDefault = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MenuItemOptionLinks", x => x.Id);
                    table.ForeignKey(
                        name: "FK_MenuItemOptionLinks_MenuItemOptions_MenuItemOptionId",
                        column: x => x.MenuItemOptionId,
                        principalTable: "MenuItemOptions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MenuItemOptionLinks_MenuItems_MenuItemId",
                        column: x => x.MenuItemId,
                        principalTable: "MenuItems",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "OrderItems",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    OrderId = table.Column<int>(type: "int", nullable: false),
                    MenuItemId = table.Column<int>(type: "int", nullable: true),
                    IsGiftCard = table.Column<bool>(type: "bit", nullable: false),
                    ItemNameEn = table.Column<string>(type: "nvarchar(140)", maxLength: 140, nullable: false),
                    ItemNameAz = table.Column<string>(type: "nvarchar(140)", maxLength: 140, nullable: false),
                    Quantity = table.Column<int>(type: "int", nullable: false),
                    UnitPriceUsd = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    UnitPriceAzn = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    OptionsUnitPriceUsd = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    OptionsUnitPriceAzn = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    LineTotalUsd = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    LineTotalAzn = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    SpecialInstructions = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OrderItems", x => x.Id);
                    table.CheckConstraint("CK_OrderItems_Amounts_NonNegative", "[UnitPriceUsd] >= 0 AND [UnitPriceAzn] >= 0 AND [OptionsUnitPriceUsd] >= 0 AND [OptionsUnitPriceAzn] >= 0 AND [LineTotalUsd] >= 0 AND [LineTotalAzn] >= 0");
                    table.CheckConstraint("CK_OrderItems_Quantity_Positive", "[Quantity] >= 1");
                    table.ForeignKey(
                        name: "FK_OrderItems_MenuItems_MenuItemId",
                        column: x => x.MenuItemId,
                        principalTable: "MenuItems",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_OrderItems_Orders_OrderId",
                        column: x => x.OrderId,
                        principalTable: "Orders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "GiftCards",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Code = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    OrderId = table.Column<int>(type: "int", nullable: true),
                    OrderItemId = table.Column<int>(type: "int", nullable: true),
                    InitialAmountUsd = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    InitialAmountAzn = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    RemainingBalanceUsd = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    RemainingBalanceAzn = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    RecipientName = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: true),
                    RecipientEmail = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: true),
                    SenderName = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: true),
                    PersonalMessage = table.Column<string>(type: "nvarchar(400)", maxLength: 400, nullable: true),
                    RedeemedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ExpiresAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GiftCards", x => x.Id);
                    table.CheckConstraint("CK_GiftCards_Amounts_NonNegative", "[InitialAmountUsd] >= 0 AND [InitialAmountAzn] >= 0 AND [RemainingBalanceUsd] >= 0 AND [RemainingBalanceAzn] >= 0");
                    table.ForeignKey(
                        name: "FK_GiftCards_OrderItems_OrderItemId",
                        column: x => x.OrderItemId,
                        principalTable: "OrderItems",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_GiftCards_Orders_OrderId",
                        column: x => x.OrderId,
                        principalTable: "Orders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "OrderItemOptions",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    OrderItemId = table.Column<int>(type: "int", nullable: false),
                    MenuItemOptionId = table.Column<int>(type: "int", nullable: true),
                    OptionType = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    OptionNameEn = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    OptionNameAz = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    ExtraPriceUsd = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    ExtraPriceAzn = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OrderItemOptions", x => x.Id);
                    table.CheckConstraint("CK_OrderItemOptions_Prices_NonNegative", "[ExtraPriceUsd] >= 0 AND [ExtraPriceAzn] >= 0");
                    table.ForeignKey(
                        name: "FK_OrderItemOptions_MenuItemOptions_MenuItemOptionId",
                        column: x => x.MenuItemOptionId,
                        principalTable: "MenuItemOptions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_OrderItemOptions_OrderItems_OrderItemId",
                        column: x => x.OrderItemId,
                        principalTable: "OrderItems",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                table: "AboutSections",
                columns: new[] { "Id", "ChefImageUrl", "ChefName", "ChefQuoteAz", "ChefQuoteEn", "ChefRoleAz", "ChefRoleEn", "CreatedAtUtc", "PhilosophyAz", "PhilosophyEn", "PrimaryImageUrl", "SecondaryImageUrl", "StoryParagraph1Az", "StoryParagraph1En", "StoryParagraph2Az", "StoryParagraph2En", "StoryParagraph3Az", "StoryParagraph3En", "SubtitleAz", "SubtitleEn", "TitleAz", "TitleEn", "UpdatedAtUtc" },
                values: new object[] { 1, "https://images.unsplash.com/photo-1535980156496-87fc2cfcb832?w=900&q=80&auto=format&fit=crop", "Mateo Valero", "Alov təkcə dərəcə deyil — o, ritm, doğru ağac seçimi və işi közün tamamlamasına imkan vermək bacarığıdır.", "Fire is never just temperature—it is rhythm, timber, and knowing when to step back and let the embers finish the work.", "Baş Ocaq Aşpazı", "Executive Hearth Chef", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), "Ocağımızdan çıxan hər boşqabı üç prinsip yönləndirir: səbirli yetişdirmə, canlı sərt ağac alovu və doğru anda vurulan dəniz duzu.", "Three elements guide every plate that leaves our pass: dry-aged patience, live hardwood fire, and salt harvested at the right moment.", "https://images.unsplash.com/photo-1546964124-0cce460f38ef?w=900&q=80&auto=format&fit=crop", "https://images.unsplash.com/photo-1558030006-450675393462?w=900&q=80&auto=format&fit=crop", "BRASA tək bir kərpic ocaq, quru ağ palıd odunları və alovun heç bir bəzəyə ehtiyacı olmadığına olan inamla başladı. Hər səhər günortadan öncə odunlar alovlandırılır və təmiz, ətirli köz yatağına çevrilənə qədər səbrlə gözlənilir.", "BRASA began with a single brick hearth, a stack of seasoned white oak, and the conviction that fire needs no disguise. Every morning begins before noon as logs are lit and tended down to glowing beds of clean, aromatic coal.", "Mətbəximiz məhsulları ağır sousların arxasında gizlətmək əvəzinə istiliyi közün rəngi və əl hissi ilə oxuyur: quru yetişdirilmiş ətlər qızmar kömürün üzərində möhürlənir, təzə dəniz məhsulları isə sidr tüstüsündə zərif bişirilir.", "Rather than hiding ingredients behind heavy reductions, our kitchen reads heat by color and hand-feel—searing dry-aged cuts inches from white-hot coals while resting wild seafood gently over cedar smoke.", "Açıq manqalla üz-üzə yerləşən on iki yerlik aşpaz tezgahından fənərlərlə işıqlandırılmış terasa qədər hər masa söhbət, paylaşılan təamlar və odun tüstüsünün unudulmaz istiliyi üçün qurulub.", "From the twelve-seat chef's counter facing the open grill to the lantern-lit terrace, every table is paced for conversation, shared plates, and the unmistakable warmth of woodsmoke.", "On iki illik açıq ocaq səbri, mövsümi sənətkarlıq və səmimi qonaqpərvərlik.", "Twelve years of open-fire patience, seasonal craft, and unhurried hospitality.", "Canlı palıd közünün ətrafında doğulan dad", "Born around live oak embers", null });

            migrationBuilder.InsertData(
                table: "AdminUsers",
                columns: new[] { "Id", "CreatedAtUtc", "DisplayName", "IsActive", "LastLoginUtc", "PasswordHash", "PasswordSalt", "Role", "UpdatedAtUtc", "Username" },
                values: new object[] { 1, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), "BRASA Hearth Director", true, null, "ePL8q3uJktaYHySn4Ym7bklGdP9VAZtVRALrAWpuzGw=", "QlJBU0EtU0FMVC0yMDI2IQ==", "Admin", null, "admin" });

            migrationBuilder.InsertData(
                table: "AppSettings",
                columns: new[] { "Id", "CreatedAtUtc", "DescriptionAz", "DescriptionEn", "Key", "UpdatedAtUtc", "Value", "ValueType" },
                values: new object[,]
                {
                    { 1, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), "Çatdırılma üçün minimum sifariş məbləği (USD).", "Minimum delivery order subtotal in USD.", "DeliveryMinUsd", null, "20", "decimal" },
                    { 2, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), "Çatdırılma üçün minimum sifariş məbləği (AZN).", "Minimum delivery order subtotal in AZN.", "DeliveryMinAzn", null, "35", "decimal" },
                    { 3, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), "Pulsuz çatdırılma üçün minimum sifariş məbləği (USD).", "Order subtotal threshold for free delivery in USD.", "FreeDeliveryUsd", null, "60", "decimal" },
                    { 4, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), "Pulsuz çatdırılma üçün minimum sifariş məbləği (AZN).", "Order subtotal threshold for free delivery in AZN.", "FreeDeliveryAzn", null, "100", "decimal" },
                    { 5, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), "Standart çatdırılma haqqı (USD).", "Standard delivery fee in USD.", "DeliveryFeeUsd", null, "4", "decimal" },
                    { 6, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), "Standart çatdırılma haqqı (AZN).", "Standard delivery fee in AZN.", "DeliveryFeeAzn", null, "7", "decimal" },
                    { 7, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), "Ödəniş zamanı seçilə bilən bəxşiş faizləri.", "Supported checkout tip percentage presets.", "TipOptions", null, "0,10,15", "string" },
                    { 8, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), "Aşpaz tezgahında 7 mərhələli dadım menyusunun qonaq başı qiyməti (USD).", "Chef's counter 7-course tasting price per guest in USD.", "CounterPriceUsd", null, "85", "decimal" },
                    { 9, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), "Aşpaz tezgahında 7 mərhələli dadım menyusunun qonaq başı qiyməti (AZN).", "Chef's counter 7-course tasting price per guest in AZN.", "CounterPriceAzn", null, "145", "decimal" },
                    { 10, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), "Standart rəqəmsal hədiyyə kartı məbləği (USD).", "Standard digital gift card denomination in USD.", "GiftCardUsd", null, "50", "decimal" },
                    { 11, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), "Standart rəqəmsal hədiyyə kartı məbləği (AZN).", "Standard digital gift card denomination in AZN.", "GiftCardAzn", null, "85", "decimal" },
                    { 12, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), "Masaların öncədən rezervasiya edilə biləcəyi maksimum gün sayı.", "Maximum days in advance guests can book a table.", "BookingDaysAhead", null, "14", "int" },
                    { 13, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), "Rezervasiya saat aralıqlarının dəqiqə addımı.", "Reservation time-slot interval in minutes.", "SlotStep", null, "30", "int" },
                    { 14, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), "Fərdi zal təsdiqi tələb edən minimum qonaq sayı.", "Minimum party size triggering private dining confirmation.", "PrivateDiningMinGuests", null, "9", "int" },
                    { 15, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), "Təxmini çatdırılma müddəti (dəqiqə).", "Baseline estimated delivery duration in minutes.", "DeliveryEtaMinutes", null, "40", "int" }
                });

            migrationBuilder.InsertData(
                table: "ContactMessages",
                columns: new[] { "Id", "Contact", "CreatedAtUtc", "IsRead", "Language", "Message", "Name", "ReadAtUtc", "Subject", "UpdatedAtUtc" },
                values: new object[] { 1, "orkhan.aliyev@example.com", new DateTime(2026, 2, 12, 11, 15, 0, 0, DateTimeKind.Utc), true, "En", "Hello BRASA team, we are planning a milestone dinner for 10 people next Friday evening and would love to discuss sharing cuts and dietary accommodations.", "Orkhan Aliyev", new DateTime(2026, 2, 12, 14, 30, 0, 0, DateTimeKind.Utc), "Private dinner menu inquiry for 10 guests", null });

            migrationBuilder.InsertData(
                table: "ContactMessages",
                columns: new[] { "Id", "Contact", "CreatedAtUtc", "Language", "Message", "Name", "ReadAtUtc", "Subject", "UpdatedAtUtc" },
                values: new object[] { 2, "+00 000 123 45 67", new DateTime(2026, 3, 2, 16, 40, 0, 0, DateTimeKind.Utc), "Az", "Salam, axşam saat 20:00 rezervasiyamız üçün qlutensiz başlanğıc və əsas yemək tövsiyələrinizi öyrənmək istərdik.", "Səbinə Quliyeva", null, "Qlutensiz menyu seçimləri barədə sual", null });

            migrationBuilder.InsertData(
                table: "MenuCategories",
                columns: new[] { "Id", "CreatedAtUtc", "DescriptionAz", "DescriptionEn", "IconKey", "IsActive", "NameAz", "NameEn", "Slug", "SortOrder", "UpdatedAtUtc" },
                values: new object[,]
                {
                    { 1, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), "Ocaq təamlarından öncə damağı oyadan soyuq və közdə bişmiş zərif qəlyanaltılar.", "Cold and ember-kissed small plates crafted to awaken the palate before the hearth.", "flame-spark", true, "Başlanğıclar", "Starters", "starters", 1, null },
                    { 2, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), "Canlı palıd kömürü üzərində bişirilmiş xüsusi ət kəsimləri, yavaş bişmiş təamlar və odun sobası çörəkləri.", "Dry-aged cuts, slow-braised meats, and blistered wood-fired breads straight from live oak coals.", "hearth-fire", true, "Odun atəşindən", "From the fire", "from-the-fire", 2, null },
                    { 3, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), "Tüstülənən sidr taxtası və köz üzərində bişirilmiş təzə balıq və dəniz məhsulları.", "Line-caught fish and shellfish finished over smoking cedar planks and glowing hardwood embers.", "sea-wave", true, "Dənizdən", "Sea", "sea", 3, null },
                    { 4, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), "Tüstülənmiş şokolad, közdə karamelləşdirilmiş meyvələr və isti ocaq desertləri.", "Smoked chocolate, caramelized orchard fruit, and warm hearth-finished desserts.", "ember-sweet", true, "Şirniyyatlar", "Desserts", "desserts", 4, null },
                    { 5, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), "Palıd tüstüsü ilə hazırlanmış kokteyllər, kömürdə qızardılmış sitrus içkiləri və təravətli alkoqolsuz qarışımlar.", "Oak-smoked cocktails, charred citrus pours, and vibrant zero-proof botanical coolers.", "smoked-glass", true, "İçkilər", "Drinks", "drinks", 5, null }
                });

            migrationBuilder.InsertData(
                table: "MenuItemOptions",
                columns: new[] { "Id", "Applicability", "Code", "CreatedAtUtc", "ExtraPriceAzn", "ExtraPriceUsd", "IsAvailable", "IsRequired", "NameAz", "NameEn", "OptionType", "SortOrder", "UpdatedAtUtc" },
                values: new object[,]
                {
                    { 1, "Meat", "doneness-rare", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), 0.00m, 0.00m, true, true, "Az bişmiş (Rare)", "Rare", "Doneness", 1, null },
                    { 2, "Meat", "doneness-medium-rare", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), 0.00m, 0.00m, true, true, "Orta-az bişmiş (Medium rare)", "Medium rare", "Doneness", 2, null },
                    { 3, "Meat", "doneness-medium", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), 0.00m, 0.00m, true, true, "Orta bişmiş (Medium)", "Medium", "Doneness", 3, null },
                    { 4, "Meat", "doneness-medium-well", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), 0.00m, 0.00m, true, true, "Orta-yaxşı bişmiş (Medium well)", "Medium well", "Doneness", 4, null },
                    { 5, "Side", "side-herb-fries", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), 0.00m, 0.00m, true, true, "Ədviyyatlı kartof fri", "Herb fries", "Side", 1, null },
                    { 6, "Side", "side-charred-greens", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), 0.00m, 0.00m, true, true, "Közdə qızardılmış göyərtilər", "Charred greens", "Side", 2, null },
                    { 7, "Side", "side-smoked-mash", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), 0.00m, 0.00m, true, true, "Tüstülü kartof püresi", "Smoked mash", "Side", 3, null },
                    { 8, "Meat", "addon-bone-marrow-butter", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), 7.00m, 4.00m, true, false, "Sümük iliyi yağı", "Bone-marrow butter", "AddOn", 1, null },
                    { 9, "Pizza", "addon-extra-burrata", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), 8.00m, 5.00m, true, false, "Əlavə burrata pendiri", "Extra burrata", "AddOn", 2, null },
                    { 10, "Meat", "addon-extra-chimichurri", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), 3.00m, 2.00m, true, false, "Əlavə çimiçurri sousu", "Extra chimichurri", "AddOn", 3, null }
                });

            migrationBuilder.InsertData(
                table: "NewsletterSubscribers",
                columns: new[] { "Id", "CreatedAtUtc", "Email", "FreeDessertCode", "HasFirstVisitFreeDessert", "IsActive", "Language", "SubscribedAtUtc", "UpdatedAtUtc" },
                values: new object[,]
                {
                    { 1, new DateTime(2026, 1, 15, 18, 0, 0, 0, DateTimeKind.Utc), "guest.fire@example.com", "BRASA-SW01", true, true, "En", new DateTime(2026, 1, 15, 18, 0, 0, 0, DateTimeKind.Utc), null },
                    { 2, new DateTime(2026, 2, 1, 19, 20, 0, 0, DateTimeKind.Utc), "qonaq.ocag@example.com", "BRASA-SW02", true, true, "Az", new DateTime(2026, 2, 1, 19, 20, 0, 0, DateTimeKind.Utc), null }
                });

            migrationBuilder.InsertData(
                table: "RestaurantInfos",
                columns: new[] { "Id", "AddressAz", "AddressEn", "BrandName", "ClosingTime", "CreatedAtUtc", "Email", "InstagramUrl", "KitchenClosingTime", "Latitude", "Longitude", "MapZoom", "OpeningTime", "Phone", "TaglineAz", "TaglineEn", "UpdatedAtUtc", "WorkingHoursAz", "WorkingHoursEn" },
                values: new object[] { 1, "Sənətkarlar Ağac Qalereyası, Pavilyon 04 · Açıq Ocaq Restoranı", "Foundry Timber Arcade, Pavilion 04 · Open-Fire Dining", "BRASA", new TimeSpan(0, 23, 59, 0, 0), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), "reservations@brasa-hearth.example", "https://instagram.com/brasa.hearth", new TimeSpan(0, 23, 0, 0, 0), 40.377670m, 49.892010m, 15, new TimeSpan(0, 12, 0, 0, 0), "+00 000 000 00 00", "Palıd közü, seçmə kəsimlər və tələsməyən axşamlar.", "Oak embers, honest cuts, unhurried nights.", null, "Hər gün 12:00-00:00 (Mətbəx 23:00-da bağlanır)", "Open daily 12:00-00:00 (Kitchen closes 23:00)" });

            migrationBuilder.InsertData(
                table: "RestaurantTables",
                columns: new[] { "Id", "Area", "Capacity", "Code", "CreatedAtUtc", "FloorPlanHeight", "FloorPlanWidth", "FloorPlanX", "FloorPlanY", "IsActive", "NameAz", "NameEn", "Shape", "SortOrder", "UpdatedAtUtc" },
                values: new object[,]
                {
                    { 1, "Counter", 4, "C1", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), 58, 150, 110, 150, true, "Tezgah 1", "Counter 1", "counter", 1, null },
                    { 2, "Counter", 4, "C2", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), 58, 150, 285, 150, true, "Tezgah 2", "Counter 2", "counter", 2, null },
                    { 3, "Counter", 4, "C3", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), 58, 150, 460, 150, true, "Tezgah 3", "Counter 3", "counter", 3, null },
                    { 4, "MainHall", 2, "T1", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), 75, 90, 80, 270, true, "Masa 1", "Table 1", "round", 4, null },
                    { 5, "MainHall", 2, "T2", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), 75, 90, 80, 385, true, "Masa 2", "Table 2", "round", 5, null },
                    { 6, "MainHall", 2, "T3", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), 75, 90, 80, 500, true, "Masa 3", "Table 3", "round", 6, null },
                    { 7, "MainHall", 4, "T4", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), 85, 125, 230, 270, true, "Masa 4", "Table 4", "rect", 7, null },
                    { 8, "MainHall", 4, "T5", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), 85, 125, 230, 390, true, "Masa 5", "Table 5", "rect", 8, null },
                    { 9, "MainHall", 4, "T6", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), 85, 125, 405, 270, true, "Masa 6", "Table 6", "rect", 9, null },
                    { 10, "MainHall", 4, "T7", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), 85, 125, 405, 390, true, "Masa 7", "Table 7", "rect", 10, null },
                    { 11, "MainHall", 6, "T8", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), 95, 160, 230, 525, true, "Masa 8", "Table 8", "rect", 11, null },
                    { 12, "MainHall", 6, "T9", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), 95, 160, 425, 525, true, "Masa 9", "Table 9", "rect", 12, null },
                    { 13, "MainHall", 8, "T10", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), 190, 105, 555, 280, true, "Masa 10", "Table 10", "rect", 13, null },
                    { 14, "Terrace", 2, "P1", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), 80, 105, 730, 150, true, "Terras 1", "Terrace 1", "round", 14, null },
                    { 15, "Terrace", 2, "P2", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), 80, 105, 855, 150, true, "Terras 2", "Terrace 2", "round", 15, null },
                    { 16, "Terrace", 4, "P3", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), 105, 195, 745, 290, true, "Terras 3", "Terrace 3", "rect", 16, null },
                    { 17, "Terrace", 4, "P4", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), 105, 195, 745, 455, true, "Terras 4", "Terrace 4", "rect", 17, null }
                });

            migrationBuilder.InsertData(
                table: "Reviews",
                columns: new[] { "Id", "AuthorName", "Comment", "CommentAz", "CommentEn", "CreatedAtUtc", "DeletedAtUtc", "IsFeatured", "Language", "ModerationNote", "Rating", "Status", "UpdatedAtUtc", "VisitDate" },
                values: new object[,]
                {
                    { 1, "Leyla M.", "7 mərhələli tezgah dadımı sanki canlı tamaşa idi — hər təam palıd tüstüsünün ətri ilə gəlirdi.", "7 mərhələli tezgah dadımı sanki canlı tamaşa idi — hər təam palıd tüstüsünün ətri ilə gəlirdi.", "The 7-course counter tasting felt like watching theater—every dish arrived kissed by oak smoke.", new DateTime(2026, 1, 19, 0, 0, 0, 0, DateTimeKind.Utc), null, true, "Az", null, 5, "Approved", null, new DateOnly(2026, 1, 18) },
                    { 2, "Daniel K.", "Dry-aged ribeye had an extraordinary crust and the bone-marrow butter melted right into it.", "Quru yetişdirilmiş ribay steykinin qızarmış qabığı möhtəşəm idi, sümük iliyi yağı isə içində əridi.", "Dry-aged ribeye had an extraordinary crust and the bone-marrow butter melted right into it.", new DateTime(2026, 1, 25, 0, 0, 0, 0, DateTimeKind.Utc), null, true, "En", null, 5, "Approved", null, new DateOnly(2026, 1, 24) },
                    { 3, "Nigar R.", "Tüstülənmiş omar və közdə səkkizayaq unudulmaz idi. Tələsməyən, sakit və səmimi ab-havası var.", "Tüstülənmiş omar və közdə səkkizayaq unudulmaz idi. Tələsməyən, sakit və səmimi ab-havası var.", "Smoked lobster and the charred octopus starter were unforgettable. Calm, warm atmosphere without rushing.", new DateTime(2026, 2, 3, 0, 0, 0, 0, DateTimeKind.Utc), null, true, "Az", null, 5, "Approved", null, new DateOnly(2026, 2, 2) }
                });

            migrationBuilder.InsertData(
                table: "Reviews",
                columns: new[] { "Id", "AuthorName", "Comment", "CommentAz", "CommentEn", "CreatedAtUtc", "DeletedAtUtc", "Language", "ModerationNote", "Rating", "Status", "UpdatedAtUtc", "VisitDate" },
                values: new object[,]
                {
                    { 4, "Henrik S.", "Sitting at Counter 2 watching the chefs manage live coals by hand was the highlight of our week.", "2 nömrəli tezgahda aşpazların canlı közü əl ilə idarə etməsini izləmək həftəmizin ən gözəl anı oldu.", "Sitting at Counter 2 watching the chefs manage live coals by hand was the highlight of our week.", new DateTime(2026, 2, 9, 0, 0, 0, 0, DateTimeKind.Utc), null, "En", null, 5, "Approved", null, new DateOnly(2026, 2, 8) },
                    { 5, "Aysel T.", "Közdə pomidor üzərində burrata və tüstülənmiş şokoladlı tort sakit şam yeməyimizi bayrama çevirdi.", "Közdə pomidor üzərində burrata və tüstülənmiş şokoladlı tort sakit şam yeməyimizi bayrama çevirdi.", "Burrata over blistered tomatoes and the smoked chocolate cake turned a quiet dinner into a celebration.", new DateTime(2026, 2, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, "Az", null, 5, "Approved", null, new DateOnly(2026, 2, 14) },
                    { 6, "Marco V.", "Incredible wood-fired lamb and warm service, though the terrace felt a little brisk late in the evening.", "Odun atəşində bişmiş quzu və xidmət əla idi, sadəcə gec saatda terras bir qədər sərin idi.", "Incredible wood-fired lamb and warm service, though the terrace felt a little brisk late in the evening.", new DateTime(2026, 2, 20, 0, 0, 0, 0, DateTimeKind.Utc), null, "En", null, 3, "Approved", null, new DateOnly(2026, 2, 19) },
                    { 7, "Kamran H.", "Ailəvi şam üçün çatdırılma sifariş etdik — 12 saat bişmiş qabırğa isti və təravətli tüstü ətri ilə çatdı.", "Ailəvi şam üçün çatdırılma sifariş etdik — 12 saat bişmiş qabırğa isti və təravətli tüstü ətri ilə çatdı.", "Ordered delivery for family dinner—the 12-hour short rib arrived piping hot with intact smoky aroma.", new DateTime(2026, 2, 26, 0, 0, 0, 0, DateTimeKind.Utc), null, "Az", null, 5, "Approved", null, new DateOnly(2026, 2, 25) },
                    { 8, "Claire B.", "Cedar-plank salmon and the zero-proof hibiscus cooler were bright, balanced, and deeply comforting.", "Sidr taxtasında qızılbalıq və alkoqolsuz hibiskus içkisi çox təravətli və balanslı dad təqdim etdi.", "Cedar-plank salmon and the zero-proof hibiscus cooler were bright, balanced, and deeply comforting.", new DateTime(2026, 3, 2, 0, 0, 0, 0, DateTimeKind.Utc), null, "En", null, 5, "Approved", null, new DateOnly(2026, 3, 1) },
                    { 9, "Rauf E.", "Pikanya kəsimi və komandanın diqqəti çox yaxşı idi; növbəti gəlişimizdə aşpaz tezgahını sınayacağıq.", "Pikanya kəsimi və komandanın diqqəti çox yaxşı idi; növbəti gəlişimizdə aşpaz tezgahını sınayacağıq.", "Great picanha slicing and attentive team; excited to try the chef's counter tasting on our next visit.", new DateTime(2026, 3, 5, 0, 0, 0, 0, DateTimeKind.Utc), null, "Az", null, 4, "Pending", null, new DateOnly(2026, 3, 4) },
                    { 10, "Elena P.", "Wood-fired sourdough pizza with extra burrata had the cleanest blistered char we have tasted.", "Əlavə burrata ilə odun sobası pizzası indiyə qədər daddığımız ən təmiz kömür qabığına malik idi.", "Wood-fired sourdough pizza with extra burrata had the cleanest blistered char we have tasted.", new DateTime(2026, 3, 7, 0, 0, 0, 0, DateTimeKind.Utc), null, "En", null, 5, "Pending", null, new DateOnly(2026, 3, 6) }
                });

            migrationBuilder.InsertData(
                table: "AboutStats",
                columns: new[] { "Id", "AboutSectionId", "CreatedAtUtc", "LabelAz", "LabelEn", "SortOrder", "UnitAz", "UnitEn", "UpdatedAtUtc", "Value" },
                values: new object[,]
                {
                    { 1, 1, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), "Ocaq başında təcrübə", "Years tending the hearth", 1, "il", "years", null, "12" },
                    { 2, 1, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), "Tezgah, zal və terras yerləri", "Counter, hall & terrace seats", 2, "yer", "seats", null, "66" },
                    { 3, 1, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), "Saatlıq palıd kömürü yanışı", "Hours of seasoned oak burn", 3, "saat", "hours", null, "14,000" },
                    { 4, 1, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), "Maksimum köz temperaturu", "Peak hardwood coal bed", 4, "palıd və alma ağacı", "oak & applewood", null, "450°C" }
                });

            migrationBuilder.InsertData(
                table: "MenuItems",
                columns: new[] { "Id", "ApplicableOptionKind", "CategoryId", "CreatedAtUtc", "DeletedAtUtc", "DescriptionAz", "DescriptionEn", "DietTags", "ImageUnsplashId", "IsAvailable", "IsFeatured", "NameAz", "NameEn", "PrepMinutes", "PriceAzn", "PriceUsd", "Slug", "SortOrder", "UpdatedAtUtc" },
                values: new object[,]
                {
                    { 1, null, 1, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "Közdə qızardılmış şirin pomidorlar, təzə reyhan yağı və dəniz duzu ilə təqdim olunan qaymaqlı burrata pendiri. Xırtıldayan ocaq çörəyi qırıntıları ilə tamamlanır.", "Creamy artisan burrata served over blistered hearth tomatoes, basil oil, and flaky sea salt. Finished with toasted sourdough crumbs for gentle crunch.", 1, "1555072930-714bba1d24e2", true, true, "Burrata və közdə pomidor", "Burrata & charred tomato", 12, 27.00m, 16.00m, "burrata", 1, null },
                    { 2, null, 1, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "Tüstülənmiş paprika yağı ilə şirələnmiş və közdə qızardılmış zərif səkkizayaq əzilmiş körpə kartof üzərində təqdim olunur. Limon qabığı və yüngül acı bibər notları ilə zənginləşdirilib.", "Char-grilled octopus tentacle glazed with smoked paprika oil over crushed fingerling potatoes. Brightened with preserved lemon and a touch of chili heat.", 6, "1535980156496-87fc2cfcb832", true, true, "Közdə qızardılmış səkkizayaq", "Grilled octopus", 15, 37.00m, 22.00m, "octopus", 2, null }
                });

            migrationBuilder.InsertData(
                table: "MenuItems",
                columns: new[] { "Id", "ApplicableOptionKind", "CategoryId", "CreatedAtUtc", "DeletedAtUtc", "DescriptionAz", "DescriptionEn", "DietTags", "ImageUnsplashId", "IsAvailable", "NameAz", "NameEn", "PrepMinutes", "PriceAzn", "PriceUsd", "Slug", "SortOrder", "UpdatedAtUtc" },
                values: new object[,]
                {
                    { 3, null, 1, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "Ağ palıd közündə özəyinə qədər yumşaldılmış bütöv ənginar. Sarımsaqlı göyərti aioli sousu və kömürdə qızarmış limonla servis edilir.", "Whole globe artichoke roasted directly in white oak embers until tender at the heart. Paired with garlic-herb aioli and charred lemon.", 5, "1519077336050-4ca5cac9d64f", true, "Közləmə ənginar", "Ember-roasted artichoke", 14, 24.00m, 14.00m, "artichoke", 3, null },
                    { 4, null, 1, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "Odun atəşində qızardılmış toyuq filesi xırtıldayan kahı yarpaqları, şüyüd kökü və qovrulmuş balqabaq tumları ilə birləşir. Tüstülü xardal-şalot sousu ilə hazırlanır.", "Hearth-seared chicken breast sliced warm over crisp little gem lettuce, shaved fennel, and toasted pumpkin seeds. Tossed in a smoky mustard-shallot dressing.", 4, "1761315600943-d8a5bb0c499f", true, "Közdə toyuq salatı", "Ember chicken salad", 12, 29.00m, 17.00m, "salad", 4, null },
                    { 5, null, 1, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "Günəşdə yetişmiş ətirli pomidorlar soyuq sıxma zeytun yağı, tüstülənmiş dəniz suyu və dağ kəklikotu ilə təqdim edilir. Zərif odun tüstüsü ətri ilə balanslaşdırılıb.", "Sun-ripened heirloom tomatoes dressed in cold-pressed olive oil, smoked sea water reduction, and wild oregano. Clean, bright, and balanced by subtle woodsmoke.", 5, "1769458313937-b5ad8f84942e", true, "Yerli pomidor salatı", "Heirloom tomato salad", 8, 22.00m, 13.00m, "tomato", 5, null },
                    { 6, null, 1, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "Qızmar kömür üzərində çuqun tavada qızılı qabıq bağlayana qədər qızardılmış hallumi dilimləri. Kəklikotu balı və xırdalanmış püstə ilə tamamlanır.", "Thick slices of halloumi seared on cast iron over glowing coals until golden and crisp-edged. Finished with thyme blossom honey and crushed pistachios.", 5, "1669472546359-418a98630699", true, "Közdə hallumi pendiri", "Grilled halloumi", 10, 25.00m, 15.00m, "halloumi", 6, null }
                });

            migrationBuilder.InsertData(
                table: "MenuItems",
                columns: new[] { "Id", "ApplicableOptionKind", "CategoryId", "CreatedAtUtc", "DeletedAtUtc", "DescriptionAz", "DescriptionEn", "DietTags", "ImageUnsplashId", "IsAvailable", "IsFeatured", "NameAz", "NameEn", "PrepMinutes", "PriceAzn", "PriceUsd", "Slug", "SortOrder", "UpdatedAtUtc" },
                values: new object[] { 7, "Meat", 2, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "35 gün quru yetişdirilmiş seçmə ribay steyki ağ palıd kömürü üzərində karamelləşmiş qabıq və şirəli içlik alınana qədər bişirilir. Tüstülü dəniz duzu və közdə rozmarinlə dincəldilir.", "35-day dry-aged prime ribeye seared over white-hot oak coals for a deep caramelized crust and marbled center. Rested with smoked sea salt and charred rosemary.", 4, "1546964124-0cce460f38ef", true, true, "Quru yetişdirilmiş ribay steyki (400 q)", "Dry-aged ribeye 400 g", 25, 82.00m, 48.00m, "ribeye", 1, null });

            migrationBuilder.InsertData(
                table: "MenuItems",
                columns: new[] { "Id", "ApplicableOptionKind", "CategoryId", "CreatedAtUtc", "DeletedAtUtc", "DescriptionAz", "DescriptionEn", "DietTags", "ImageUnsplashId", "IsAvailable", "NameAz", "NameEn", "PrepMinutes", "PriceAzn", "PriceUsd", "Slug", "SortOrder", "UpdatedAtUtc" },
                values: new object[,]
                {
                    { 8, "Meat", 2, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "Xırtıldayan yağ qatını qoruyaraq açıq odun atəşində bişirilmiş klassik pikanya kəsimi nazik dilimlənir. Təravətli ev sayağı çimiçurri sousu ilə servis olunur.", "Classic South American rump cap grilled over open flame with its crisp fat cap intact, then carved into tender ribbons. Served with bright house chimichurri.", 4, "1558030006-450675393462", true, "Dilimlənmiş pikanya steyki", "Picanha, sliced", 22, 58.00m, 34.00m, "picanha", 2, null },
                    { 9, "Side", 2, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "12 saat meyvə ağacı tüstüsündə yavaş-yavaş bişirilmiş mal qabırğası sonda közdə tünd qəhvə şirəsi ilə qlazurlanır. Çəngəllə dağılan yumşaqlığa və dərin tüstü dadına malikdir.", "Beef short rib smoked low and slow over fruitwood for twelve hours, then glazed over the embers in dark espresso jus. Fork-tender with rich, deep smoke.", 4, "1766589152485-9aafd9812a19", true, "12 saat bişmiş mal qabırğası", "12-hour short rib", 18, 65.00m, 38.00m, "shortrib", 3, null },
                    { 10, "Meat", 2, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "Ədviyyatlı otlarla örtülmüş quzu qabırğası qızmar kömür üzərində çəhrayı və şirəli qalacaq şəkildə bişirilir. Közlənmiş sarımsaq sousu və nanəli qremolata ilə təqdim edilir.", "Herb-crusted rack of lamb roasted over glowing hardwood coals for a rosy center and smoky char. Accompanied by roasted garlic jus and mint gremolata.", 4, "1766589152137-c38daeca5e50", true, "Quzu qabırğası", "Rack of lamb", 24, 72.00m, 42.00m, "lamb", 4, null },
                    { 11, "Side", 2, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "Sitrus və tüstülü paprika şorabasında saxlanılmış kənd cücəsi odun atəşində xırtıldayan qabıqlı olana qədər bişirilir. Közdə qızardılmış şalot yağı ilə servis olunur.", "Half free-range chicken brined in citrus and smoked paprika, then flame-kissed over oak embers for lacquered crisp skin. Served with charred shallot butter.", 0, "1627858034922-72a657d6b3c2", true, "Odun atəşində cücə", "Flame-grilled chicken", 20, 44.00m, 26.00m, "chicken", 5, null },
                    { 12, "Pizza", 2, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "72 saat mayalandırılmış xəmirdən odun sobasında bişirilmiş, əzilmiş pomidor souslu və fior di latte pendirli pizza. Təzə reyhan və zeytun yağı ilə tamamlanır.", "72-hour fermented sourdough crust blistered in our wood oven with crushed San Marzano tomatoes and fior di latte. Finished with fresh basil and cold-pressed olive oil.", 0, "1592229005296-735b0f6c0722", true, "Odun sobası pizzası", "Wood-fired pizza", 12, 32.00m, 19.00m, "pizza", 6, null },
                    { 13, null, 2, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "Daş sobada bişirilmiş nazik xəmir üzərində ədviyyatlı quzu qiyməsi, közdə şirin bibər, sumaxlı soğan və çırpılmış qatıq sousu. Ocaqdan çıxan kimi isti servis edilir.", "Hearth-baked flatbread topped with spiced minced lamb, charred sweet peppers, sumac onions, and whipped tahini yogurt. Folded hot from the stone deck.", 2, "1777994505601-fe18ab41f8f0", true, "Quzu ətli odun pidesi", "Lamb flatbread", 15, 41.00m, 24.00m, "flatbread", 7, null }
                });

            migrationBuilder.InsertData(
                table: "MenuItems",
                columns: new[] { "Id", "ApplicableOptionKind", "CategoryId", "CreatedAtUtc", "DeletedAtUtc", "DescriptionAz", "DescriptionEn", "DietTags", "ImageUnsplashId", "IsAvailable", "IsFeatured", "NameAz", "NameEn", "PrepMinutes", "PriceAzn", "PriceUsd", "Slug", "SortOrder", "UpdatedAtUtc" },
                values: new object[] { 14, null, 3, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "Alma ağacı közündə yüngülcə tüstülənmiş omar vəhşi quzuqarnı göbələkli qızılı kərə yağı ilə şirələnir. Zərif dəniz dadı meşə göbələyi və odun tüstüsü ilə harmoniyada təqdim olunur.", "Split Atlantic lobster gently smoked over applewood embers and basted with wild morel brown butter. Delicate, sweet shellfish balanced by earthy woodland smoke.", 4, "1593854989775-ae5e4d9e49e9", true, true, "Tüstülənmiş omar və quzuqarnı göbələyi", "Smoked lobster & morels", 20, 92.00m, 54.00m, "lobster", 1, null });

            migrationBuilder.InsertData(
                table: "MenuItems",
                columns: new[] { "Id", "ApplicableOptionKind", "CategoryId", "CreatedAtUtc", "DeletedAtUtc", "DescriptionAz", "DescriptionEn", "DietTags", "ImageUnsplashId", "IsAvailable", "NameAz", "NameEn", "PrepMinutes", "PriceAzn", "PriceUsd", "Slug", "SortOrder", "UpdatedAtUtc" },
                values: new object[,]
                {
                    { 15, null, 3, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "Canlı ocaq alovunun yanında ətirli sidr taxtası üzərində yavaş bişirilmiş qızılbalıq filesi. Közdə portağal, şüyüd və qovrulmuş razyana toxumu qlazuru ilə hazırlanır.", "Wild salmon fillet roasted slowly atop aromatic soaked cedar planks beside live hearth flames. Glazed with charred orange, dill, and toasted fennel seed.", 4, "1689672235501-6dc1e56d454c", true, "Sidr taxtasında qızılbalıq", "Cedar-plank salmon", 18, 53.00m, 31.00m, "salmon", 2, null },
                    { 16, "Side", 3, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "Limon, kəklikotu və şüyüdlə doldurulmuş bütöv dəniz levreyi ağ köz üzərində dəmir tor içində qızardılır. Xırtıldayan dərisi və yumşaq, şirəli əti ilə seçilir.", "Whole line-caught sea bass stuffed with lemon, thyme, and fennel fronds, grilled in an iron basket over white coals. Crispy skin with moist, flaky flesh.", 4, "1533143708019-ea5cfa80213e", true, "Közdə bütöv dəniz levreyi", "Whole sea bass", 22, 61.00m, 36.00m, "seabass", 3, null },
                    { 17, null, 4, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "Ağcaqayın tüstüsü ətri hopdurulmuş isti tünd şokoladlı qanaş tortu tüstülü dəniz duzlu karamel ilə örtülür. Sərin vanilli krem ilə təqdim edilir.", "Warm dark chocolate ganache torte infused with subtle birch smoke and crowned with smoked sea salt caramel. Served alongside cool vanilla bean cream.", 1, "1763208384514-9b8531d62ee6", true, "Tüstülənmiş şokoladlı tort", "Smoked chocolate cake", 10, 19.00m, 11.00m, "choco", 1, null },
                    { 18, null, 4, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "Tünd qovrulmuş espresso qəhvəsində isladılmış savoyardi peçenyeləri zərif maskarpone kremi ilə qat-qat düzülür. Üzəri acı kakao tozu ilə səpilir.", "Classic savoiardi biscuits soaked in dark-roast espresso and aged rum, layered with whipped mascarpone cream. Dusted generously with bitter dark cocoa.", 1, "1782503708390-4e5fff098d57", true, "Tiramisu", "Tiramisu", 8, 17.00m, 10.00m, "tiramisu", 2, null },
                    { 19, null, 4, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "Sönməkdə olan palıd közündə karamelləşənə qədər bişirilmiş mövsüm meyvələri və əncir. Hil şərbəti və çırpılmış qaymaqla təqdim olunur.", "Seasonal stone fruit and figs blistered directly over dying oak coals until jammy and caramelized. Finished with cardamom syrup and whipped labneh.", 5, "1780181612148-20a394ff0dff", true, "Közdə bişmiş meyvələr", "Ember-roasted fruit", 12, 20.00m, 12.00m, "fruit", 3, null },
                    { 20, null, 5, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "Böyük buz parçası üzərində burbon, qəhvəyi şəkər şərbəti və ətirli bitterlərlə qarışdırılaraq kömürdə yanmış palıd tüstüsü altında təqdim olunur.", "Small-batch bourbon stirred over hand-carved ice with demerara syrup and aromatic bitters, then smoked under charred oak. Silky, warming, and resinous.", 0, "1500217052183-bc01eee1a74e", true, "Tüstülü Old Fashioned", "Smoked old fashioned", 5, 25.00m, 15.00m, "oldf", 1, null },
                    { 21, null, 5, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "Odun alovunda karamelləşdirilmiş qırmızı portağal və qreypfrut şərbəti quru köpüklü şərab və aperitivlə birləşir. Təravətli və yüngül tüstülü dada malikdir.", "Flame-caramelized blood orange and grapefruit cordial topped with crisp dry sparkling wine and bitter aperitivo. Bright, effervescent, and lightly smoky.", 0, "1514362545857-3bc16c4c7d1b", true, "Közdə sitrus şpritsi", "Charred citrus spritz", 4, 22.00m, 13.00m, "spritz", 2, null },
                    { 22, null, 5, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "İkiqat espresso qəhvəsi, taxıl arağı, qəhvə likörü və qovrulmuş kakao dənələri ilə buzla çalxalanır. Məxməri köpük və zərif kakao sonluğu verir.", "Double-shot hearth-roasted espresso shaken cold with grain vodka, coffee liqueur, and roasted cacao nibs. Velvety crema with a crisp cocoa finish.", 0, "1636144924623-b3aea3c5f16c", true, "Espresso Martini", "Espresso martini", 5, 24.00m, 14.00m, "martini", 3, null },
                    { 23, null, 5, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "Soyuq dəmlənmiş hibiskus ləçəkləri közdə laym qabığı, narşərab və qazlı bitki suyu ilə qarışdırılır. Alkoqolsuz, təravətli və zəngin yaqut rəngli içkidir.", "Cold-brewed hibiscus petals infused with charred lime peel, pomegranate molasses, and sparkling botanical water. Vibrant crimson refreshment with zero alcohol.", 5, "1589378938275-947b7adf8665", true, "Hibiskus sərinləşdiricisi · 0%", "Hibiscus cooler · 0%", 4, 14.00m, 8.00m, "cooler", 4, null }
                });

            migrationBuilder.InsertData(
                table: "MenuItemOptionLinks",
                columns: new[] { "Id", "CreatedAtUtc", "MenuItemId", "MenuItemOptionId", "SortOrder", "UpdatedAtUtc" },
                values: new object[] { 1, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), 7, 1, 1, null });

            migrationBuilder.InsertData(
                table: "MenuItemOptionLinks",
                columns: new[] { "Id", "CreatedAtUtc", "IsDefault", "MenuItemId", "MenuItemOptionId", "SortOrder", "UpdatedAtUtc" },
                values: new object[] { 2, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), true, 7, 2, 2, null });

            migrationBuilder.InsertData(
                table: "MenuItemOptionLinks",
                columns: new[] { "Id", "CreatedAtUtc", "MenuItemId", "MenuItemOptionId", "SortOrder", "UpdatedAtUtc" },
                values: new object[,]
                {
                    { 3, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), 7, 3, 3, null },
                    { 4, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), 7, 4, 4, null }
                });

            migrationBuilder.InsertData(
                table: "MenuItemOptionLinks",
                columns: new[] { "Id", "CreatedAtUtc", "IsDefault", "MenuItemId", "MenuItemOptionId", "SortOrder", "UpdatedAtUtc" },
                values: new object[] { 5, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), true, 7, 5, 5, null });

            migrationBuilder.InsertData(
                table: "MenuItemOptionLinks",
                columns: new[] { "Id", "CreatedAtUtc", "MenuItemId", "MenuItemOptionId", "SortOrder", "UpdatedAtUtc" },
                values: new object[,]
                {
                    { 6, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), 7, 6, 6, null },
                    { 7, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), 7, 7, 7, null },
                    { 8, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), 7, 8, 8, null },
                    { 9, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), 7, 10, 9, null },
                    { 10, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), 8, 1, 1, null }
                });

            migrationBuilder.InsertData(
                table: "MenuItemOptionLinks",
                columns: new[] { "Id", "CreatedAtUtc", "IsDefault", "MenuItemId", "MenuItemOptionId", "SortOrder", "UpdatedAtUtc" },
                values: new object[] { 11, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), true, 8, 2, 2, null });

            migrationBuilder.InsertData(
                table: "MenuItemOptionLinks",
                columns: new[] { "Id", "CreatedAtUtc", "MenuItemId", "MenuItemOptionId", "SortOrder", "UpdatedAtUtc" },
                values: new object[,]
                {
                    { 12, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), 8, 3, 3, null },
                    { 13, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), 8, 4, 4, null }
                });

            migrationBuilder.InsertData(
                table: "MenuItemOptionLinks",
                columns: new[] { "Id", "CreatedAtUtc", "IsDefault", "MenuItemId", "MenuItemOptionId", "SortOrder", "UpdatedAtUtc" },
                values: new object[] { 14, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), true, 8, 5, 5, null });

            migrationBuilder.InsertData(
                table: "MenuItemOptionLinks",
                columns: new[] { "Id", "CreatedAtUtc", "MenuItemId", "MenuItemOptionId", "SortOrder", "UpdatedAtUtc" },
                values: new object[,]
                {
                    { 15, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), 8, 6, 6, null },
                    { 16, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), 8, 7, 7, null },
                    { 17, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), 8, 8, 8, null },
                    { 18, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), 8, 10, 9, null },
                    { 19, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), 10, 1, 1, null }
                });

            migrationBuilder.InsertData(
                table: "MenuItemOptionLinks",
                columns: new[] { "Id", "CreatedAtUtc", "IsDefault", "MenuItemId", "MenuItemOptionId", "SortOrder", "UpdatedAtUtc" },
                values: new object[] { 20, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), true, 10, 2, 2, null });

            migrationBuilder.InsertData(
                table: "MenuItemOptionLinks",
                columns: new[] { "Id", "CreatedAtUtc", "MenuItemId", "MenuItemOptionId", "SortOrder", "UpdatedAtUtc" },
                values: new object[,]
                {
                    { 21, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), 10, 3, 3, null },
                    { 22, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), 10, 4, 4, null }
                });

            migrationBuilder.InsertData(
                table: "MenuItemOptionLinks",
                columns: new[] { "Id", "CreatedAtUtc", "IsDefault", "MenuItemId", "MenuItemOptionId", "SortOrder", "UpdatedAtUtc" },
                values: new object[] { 23, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), true, 10, 5, 5, null });

            migrationBuilder.InsertData(
                table: "MenuItemOptionLinks",
                columns: new[] { "Id", "CreatedAtUtc", "MenuItemId", "MenuItemOptionId", "SortOrder", "UpdatedAtUtc" },
                values: new object[,]
                {
                    { 24, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), 10, 6, 6, null },
                    { 25, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), 10, 7, 7, null },
                    { 26, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), 10, 8, 8, null },
                    { 27, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), 10, 10, 9, null },
                    { 28, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), 9, 5, 1, null },
                    { 29, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), 9, 6, 2, null }
                });

            migrationBuilder.InsertData(
                table: "MenuItemOptionLinks",
                columns: new[] { "Id", "CreatedAtUtc", "IsDefault", "MenuItemId", "MenuItemOptionId", "SortOrder", "UpdatedAtUtc" },
                values: new object[,]
                {
                    { 30, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), true, 9, 7, 3, null },
                    { 31, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), true, 11, 5, 1, null }
                });

            migrationBuilder.InsertData(
                table: "MenuItemOptionLinks",
                columns: new[] { "Id", "CreatedAtUtc", "MenuItemId", "MenuItemOptionId", "SortOrder", "UpdatedAtUtc" },
                values: new object[,]
                {
                    { 32, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), 11, 6, 2, null },
                    { 33, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), 11, 7, 3, null },
                    { 34, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), 16, 5, 1, null }
                });

            migrationBuilder.InsertData(
                table: "MenuItemOptionLinks",
                columns: new[] { "Id", "CreatedAtUtc", "IsDefault", "MenuItemId", "MenuItemOptionId", "SortOrder", "UpdatedAtUtc" },
                values: new object[] { 35, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), true, 16, 6, 2, null });

            migrationBuilder.InsertData(
                table: "MenuItemOptionLinks",
                columns: new[] { "Id", "CreatedAtUtc", "MenuItemId", "MenuItemOptionId", "SortOrder", "UpdatedAtUtc" },
                values: new object[,]
                {
                    { 36, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), 16, 7, 3, null },
                    { 37, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), 12, 9, 1, null }
                });

            migrationBuilder.CreateIndex(
                name: "IX_AboutStats_AboutSectionId_SortOrder",
                table: "AboutStats",
                columns: new[] { "AboutSectionId", "SortOrder" });

            migrationBuilder.CreateIndex(
                name: "IX_AdminUsers_Username",
                table: "AdminUsers",
                column: "Username",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AppSettings_Key",
                table: "AppSettings",
                column: "Key",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ContactMessages_IsRead_CreatedAtUtc",
                table: "ContactMessages",
                columns: new[] { "IsRead", "CreatedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_GiftCards_Code",
                table: "GiftCards",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_GiftCards_OrderId",
                table: "GiftCards",
                column: "OrderId");

            migrationBuilder.CreateIndex(
                name: "IX_GiftCards_OrderItemId",
                table: "GiftCards",
                column: "OrderItemId",
                unique: true,
                filter: "[OrderItemId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_MenuCategories_IsActive_SortOrder",
                table: "MenuCategories",
                columns: new[] { "IsActive", "SortOrder" });

            migrationBuilder.CreateIndex(
                name: "IX_MenuCategories_Slug",
                table: "MenuCategories",
                column: "Slug",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MenuItemOptionLinks_Item_Option",
                table: "MenuItemOptionLinks",
                columns: new[] { "MenuItemId", "MenuItemOptionId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MenuItemOptionLinks_MenuItemOptionId",
                table: "MenuItemOptionLinks",
                column: "MenuItemOptionId");

            migrationBuilder.CreateIndex(
                name: "IX_MenuItemOptions_Code",
                table: "MenuItemOptions",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MenuItemOptions_Type_Applicability_Sort",
                table: "MenuItemOptions",
                columns: new[] { "OptionType", "Applicability", "SortOrder" });

            migrationBuilder.CreateIndex(
                name: "IX_MenuItems_Category_Available_Sort",
                table: "MenuItems",
                columns: new[] { "CategoryId", "IsAvailable", "SortOrder" });

            migrationBuilder.CreateIndex(
                name: "IX_MenuItems_Slug_Active",
                table: "MenuItems",
                column: "Slug",
                unique: true,
                filter: "[IsDeleted] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_NewsletterSubscribers_Email",
                table: "NewsletterSubscribers",
                column: "Email",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_NewsletterSubscribers_FreeDessertCode",
                table: "NewsletterSubscribers",
                column: "FreeDessertCode",
                unique: true,
                filter: "[FreeDessertCode] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_OrderItemOptions_MenuItemOptionId",
                table: "OrderItemOptions",
                column: "MenuItemOptionId");

            migrationBuilder.CreateIndex(
                name: "IX_OrderItemOptions_OrderItemId",
                table: "OrderItemOptions",
                column: "OrderItemId");

            migrationBuilder.CreateIndex(
                name: "IX_OrderItems_MenuItemId",
                table: "OrderItems",
                column: "MenuItemId");

            migrationBuilder.CreateIndex(
                name: "IX_OrderItems_OrderId",
                table: "OrderItems",
                column: "OrderId");

            migrationBuilder.CreateIndex(
                name: "IX_Orders_OrderNumber",
                table: "Orders",
                column: "OrderNumber",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Orders_Status_CreatedAtUtc",
                table: "Orders",
                columns: new[] { "Status", "CreatedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_OrderStatusHistories_OrderId_ChangedAtUtc",
                table: "OrderStatusHistories",
                columns: new[] { "OrderId", "ChangedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_Reservations_Code",
                table: "Reservations",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Reservations_Date_TimeSlot_Status",
                table: "Reservations",
                columns: new[] { "Date", "TimeSlot", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_Reservations_Table_Date_TimeSlot_Active",
                table: "Reservations",
                columns: new[] { "TableId", "Date", "TimeSlot" },
                unique: true,
                filter: "[TableId] IS NOT NULL AND [Status] <> N'Cancelled'");

            migrationBuilder.CreateIndex(
                name: "IX_RestaurantTables_Area_IsActive_Sort",
                table: "RestaurantTables",
                columns: new[] { "Area", "IsActive", "SortOrder" });

            migrationBuilder.CreateIndex(
                name: "IX_RestaurantTables_Code",
                table: "RestaurantTables",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Reviews_Status_CreatedAtUtc",
                table: "Reviews",
                columns: new[] { "Status", "CreatedAtUtc" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AboutStats");

            migrationBuilder.DropTable(
                name: "AdminUsers");

            migrationBuilder.DropTable(
                name: "AppSettings");

            migrationBuilder.DropTable(
                name: "ContactMessages");

            migrationBuilder.DropTable(
                name: "GiftCards");

            migrationBuilder.DropTable(
                name: "MenuItemOptionLinks");

            migrationBuilder.DropTable(
                name: "NewsletterSubscribers");

            migrationBuilder.DropTable(
                name: "OrderItemOptions");

            migrationBuilder.DropTable(
                name: "OrderStatusHistories");

            migrationBuilder.DropTable(
                name: "Reservations");

            migrationBuilder.DropTable(
                name: "RestaurantInfos");

            migrationBuilder.DropTable(
                name: "Reviews");

            migrationBuilder.DropTable(
                name: "AboutSections");

            migrationBuilder.DropTable(
                name: "MenuItemOptions");

            migrationBuilder.DropTable(
                name: "OrderItems");

            migrationBuilder.DropTable(
                name: "RestaurantTables");

            migrationBuilder.DropTable(
                name: "MenuItems");

            migrationBuilder.DropTable(
                name: "Orders");

            migrationBuilder.DropTable(
                name: "MenuCategories");
        }
    }
}
