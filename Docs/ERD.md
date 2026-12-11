# BRASA Database Entity-Relationship Diagram

This document captures the relational schema, cardinalities, indexes, and constraints configured in `BrasaDbContext`.

## Entity-Relationship Diagram

```mermaid
erDiagram
    MenuCategories ||--o{ MenuItems : "CategoryId (Restrict)"
    MenuItems ||--o{ MenuItemOptionLinks : "MenuItemId (Cascade)"
    MenuItemOptions ||--o{ MenuItemOptionLinks : "MenuItemOptionId (Restrict)"
    MenuItems |o--o{ OrderItems : "MenuItemId (SetNull)"

    Orders ||--o{ OrderItems : "OrderId (Cascade)"
    Orders ||--o{ OrderStatusHistories : "OrderId (Cascade)"
    Orders |o--o{ GiftCards : "OrderId (Restrict)"

    OrderItems ||--o{ OrderItemOptions : "OrderItemId (Cascade)"
    MenuItemOptions |o--o{ OrderItemOptions : "MenuItemOptionId (SetNull)"
    OrderItems |o--o| GiftCards : "OrderItemId (Restrict)"

    RestaurantTables |o--o{ Reservations : "TableId (Restrict)"
    AboutSections ||--o{ AboutStats : "AboutSectionId (Cascade)"

    MenuCategories {
        int Id PK
        string Slug UK
        string NameEn
        string NameAz
        string DescriptionEn
        string DescriptionAz
        int SortOrder
        string IconKey
        bool IsActive
        datetime2 CreatedAtUtc
        datetime2 UpdatedAtUtc
        rowversion RowVersion
    }

    MenuItems {
        int Id PK
        int CategoryId FK
        string Slug UK_Active
        string NameEn
        string NameAz
        string DescriptionEn
        string DescriptionAz
        string ImageUnsplashId
        int PrepMinutes
        int DietTags
        decimal PriceUsd
        decimal PriceAzn
        bool IsAvailable
        bool IsFeatured
        int SortOrder
        string ApplicableOptionKind
        bool IsDeleted
        datetime2 DeletedAtUtc
    }

    MenuItemOptions {
        int Id PK
        string Code UK
        string NameEn
        string NameAz
        string OptionType
        string Applicability
        decimal ExtraPriceUsd
        decimal ExtraPriceAzn
        bool IsRequired
        bool IsAvailable
        int SortOrder
    }

    MenuItemOptionLinks {
        int Id PK
        int MenuItemId FK
        int MenuItemOptionId FK
        int SortOrder
        bool IsDefault
    }

    RestaurantTables {
        int Id PK
        string Code UK
        string NameEn
        string NameAz
        string Area
        int Capacity
        int FloorPlanX
        int FloorPlanY
        int FloorPlanWidth
        int FloorPlanHeight
        string Shape
        bool IsActive
        int SortOrder
    }

    Reservations {
        int Id PK
        string Code UK
        int TableId FK
        date Date
        time TimeSlot
        int Guests
        string Area
        bool IsPrivateDining
        bool IsCounterTasting
        decimal TastingPriceUsd
        decimal TastingPriceAzn
        string GuestName
        string Contact
        string Occasion
        string Requests
        string Status
        string Language
        string StaffNotes
    }

    Orders {
        int Id PK
        string OrderNumber UK
        string OrderType
        string Status
        string Language
        string CustomerName
        string CustomerPhone
        string CustomerEmail
        string DeliveryAddress
        string DeliveryNotes
        int TipPercent
        decimal SubtotalUsd
        decimal SubtotalAzn
        decimal DeliveryFeeUsd
        decimal DeliveryFeeAzn
        decimal TipUsd
        decimal TipAzn
        decimal TotalUsd
        decimal TotalAzn
        int EstimatedMinutes
        string CancelReason
    }

    OrderItems {
        int Id PK
        int OrderId FK
        int MenuItemId FK
        bool IsGiftCard
        string ItemNameEn
        string ItemNameAz
        int Quantity
        decimal UnitPriceUsd
        decimal UnitPriceAzn
        decimal OptionsUnitPriceUsd
        decimal OptionsUnitPriceAzn
        decimal LineTotalUsd
        decimal LineTotalAzn
        string SpecialInstructions
    }

    OrderItemOptions {
        int Id PK
        int OrderItemId FK
        int MenuItemOptionId FK
        string OptionType
        string OptionNameEn
        string OptionNameAz
        decimal ExtraPriceUsd
        decimal ExtraPriceAzn
    }

    OrderStatusHistories {
        int Id PK
        int OrderId FK
        string Status
        datetime2 ChangedAtUtc
        string ChangedBy
        string NoteEn
        string NoteAz
    }

    GiftCards {
        int Id PK
        string Code UK
        int OrderId FK
        int OrderItemId FK
        decimal InitialAmountUsd
        decimal InitialAmountAzn
        decimal RemainingBalanceUsd
        decimal RemainingBalanceAzn
        string Status
        string RecipientName
        string RecipientEmail
        string SenderName
        string PersonalMessage
        datetime2 RedeemedAtUtc
        datetime2 ExpiresAtUtc
    }

    NewsletterSubscribers {
        int Id PK
        string Email UK_CI
        bool HasFirstVisitFreeDessert
        bool FreeDessertRedeemed
        string FreeDessertCode UK_Filtered
        string Language
        datetime2 SubscribedAtUtc
        bool IsActive
    }

    AboutSections {
        int Id PK
        string TitleEn
        string TitleAz
        string SubtitleEn
        string SubtitleAz
        string StoryParagraph1En
        string StoryParagraph1Az
        string StoryParagraph2En
        string StoryParagraph2Az
        string StoryParagraph3En
        string StoryParagraph3Az
        string PhilosophyEn
        string PhilosophyAz
        string ChefName
        string ChefRoleEn
        string ChefRoleAz
        string ChefQuoteEn
        string ChefQuoteAz
        string PrimaryImageUrl
        string SecondaryImageUrl
        string ChefImageUrl
    }

    AboutStats {
        int Id PK
        int AboutSectionId FK
        string Value
        string LabelEn
        string LabelAz
        string UnitEn
        string UnitAz
        int SortOrder
    }

    Reviews {
        int Id PK
        string AuthorName
        int Rating
        string Comment
        string CommentEn
        string CommentAz
        date VisitDate
        string Status
        string Language
        bool IsFeatured
        string ModerationNote
        bool IsDeleted
        datetime2 DeletedAtUtc
    }

    ContactMessages {
        int Id PK
        string Name
        string Contact
        string Subject
        string Message
        bool IsRead
        datetime2 ReadAtUtc
        string Language
    }

    RestaurantInfos {
        int Id PK
        string BrandName
        string AddressEn
        string AddressAz
        string Phone
        string Email
        string WorkingHoursEn
        string WorkingHoursAz
        time OpeningTime
        time KitchenClosingTime
        time ClosingTime
        decimal Latitude
        decimal Longitude
        int MapZoom
        string InstagramUrl
        string TaglineEn
        string TaglineAz
    }

    AppSettings {
        int Id PK
        string Key UK
        string Value
        string DescriptionEn
        string DescriptionAz
        string ValueType
    }

    AdminUsers {
        int Id PK
        string Username UK
        string DisplayName
        string PasswordHash
        string PasswordSalt
        string Role
        bool IsActive
        datetime2 LastLoginUtc
    }
```

## Standalone Tables

The following tables intentionally have no foreign-key dependencies on other domain entities:

- `NewsletterSubscribers` (case-insensitive unique `Email` with `SQL_Latin1_General_CP1_CI_AS`)
- `Reviews` (global query filter `!IsDeleted`, `CK_Reviews_Rating_Range`)
- `ContactMessages` (indexed on `(IsRead, CreatedAtUtc)`)
- `RestaurantInfos` (venue contact details, hours, coordinates)
- `AppSettings` (unique `Key` for fees, thresholds, and reservation rules)
- `AdminUsers` (unique `Username`, PBKDF2-HMAC-SHA256 credentials)
