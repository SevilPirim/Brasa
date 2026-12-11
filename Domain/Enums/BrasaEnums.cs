// File: Domain/Enums/BrasaEnums.cs
using System;

namespace Brasa.Domain.Enums;

/// <summary>
/// Dietary suitability and flavor flags for menu items.
/// </summary>
[Flags]
public enum DietTags
{
    /// <summary>No special dietary tags.</summary>
    None = 0,

    /// <summary>Suitable for vegetarians.</summary>
    Vegetarian = 1,

    /// <summary>Contains spicy ingredients or chili heat.</summary>
    Spicy = 2,

    /// <summary>Prepared without gluten-containing ingredients.</summary>
    GlutenFree = 4
}

/// <summary>
/// Categories of customization options available for menu items.
/// </summary>
public enum OptionType
{
    /// <summary>Steak or meat cooking temperature preference.</summary>
    Doneness = 0,

    /// <summary>Included or selectable side dish.</summary>
    Side = 1,

    /// <summary>Optional paid add-on accompaniment.</summary>
    AddOn = 2
}

/// <summary>
/// Dish groups to which a menu item option or option rule applies.
/// </summary>
public enum OptionApplicability
{
    /// <summary>Applies to grilled meat cuts.</summary>
    Meat = 0,

    /// <summary>Applies to wood-fired pizzas.</summary>
    Pizza = 1,

    /// <summary>Applies to main dishes served with a side choice.</summary>
    Side = 2,

    /// <summary>Applies across all customizable items.</summary>
    All = 3
}

/// <summary>
/// Seating zones inside the restaurant.
/// </summary>
public enum DiningArea
{
    /// <summary>Open-fire chef's counter seating.</summary>
    Counter = 0,

    /// <summary>Indoor main dining hall.</summary>
    MainHall = 1,

    /// <summary>Outdoor terrace seating.</summary>
    Terrace = 2
}

/// <summary>
/// Lifecycle status of a table or chef's counter reservation.
/// </summary>
public enum ReservationStatus
{
    /// <summary>Reservation is confirmed.</summary>
    Confirmed = 0,

    /// <summary>Guests have arrived and been seated.</summary>
    Seated = 1,

    /// <summary>Dining service has concluded.</summary>
    Completed = 2,

    /// <summary>Reservation was cancelled and table slot released.</summary>
    Cancelled = 3,

    /// <summary>Guests did not arrive for the scheduled slot.</summary>
    NoShow = 4
}

/// <summary>
/// Fulfillment method for an online order.
/// </summary>
public enum OrderType
{
    /// <summary>Courier delivery to the customer's address.</summary>
    Delivery = 0,

    /// <summary>Customer self-pickup at the restaurant.</summary>
    Pickup = 1
}

/// <summary>
/// Kitchen and fulfillment progression states for an order.
/// </summary>
public enum OrderStatus
{
    /// <summary>Order has been received and queued.</summary>
    Received = 0,

    /// <summary>Dishes are actively being cooked over the hearth.</summary>
    OnTheFire = 1,

    /// <summary>Delivery order is en route to the guest.</summary>
    OnTheWay = 2,

    /// <summary>Pickup order has been packed and sealed.</summary>
    Packed = 3,

    /// <summary>Delivery order has been handed to the guest.</summary>
    Delivered = 4,

    /// <summary>Pickup order is ready at the pass.</summary>
    ReadyForPickup = 5,

    /// <summary>Order was cancelled prior to fulfillment.</summary>
    Cancelled = 6
}

/// <summary>
/// Moderation status of a public guest review.
/// </summary>
public enum ReviewStatus
{
    /// <summary>Submitted by a guest and awaiting staff moderation.</summary>
    Pending = 0,

    /// <summary>Approved for public display.</summary>
    Approved = 1,

    /// <summary>Rejected and hidden from public display.</summary>
    Rejected = 2
}

/// <summary>
/// Supported UI and content languages.
/// </summary>
public enum Language
{
    /// <summary>English (prices displayed in USD).</summary>
    En = 0,

    /// <summary>Azerbaijani (prices displayed in AZN).</summary>
    Az = 1
}

/// <summary>
/// Redemption lifecycle state of a digital gift card.
/// </summary>
public enum GiftCardStatus
{
    /// <summary>Gift card is active and holds redeemable balance.</summary>
    Active = 0,

    /// <summary>Gift card balance has been fully redeemed.</summary>
    Redeemed = 1,

    /// <summary>Gift card validity period has expired.</summary>
    Expired = 2
}

/// <summary>
/// Lifecycle state of a customer or anonymous shopping cart.
/// </summary>
public enum CartStatus
{
    /// <summary>Cart is currently active and accepting item changes.</summary>
    Active = 0,

    /// <summary>Cart has been converted into a placed order.</summary>
    CheckedOut = 1,

    /// <summary>Cart was superseded or expired without checkout.</summary>
    Abandoned = 2
}

/// <summary>
/// Canonical ASP.NET Core Identity role names used across BRASA authorization policies.
/// </summary>
public static class UserRoleNames
{
    /// <summary>Full-control administrator role capable of managing admins and system data.</summary>
    public const string SuperAdmin = "SuperAdmin";

    /// <summary>Operations administrator role for reservations, orders, reviews, and menu management.</summary>
    public const string Admin = "Admin";

    /// <summary>Registered dining guest role with profile, orders, reservations, and review access.</summary>
    public const string Customer = "Customer";
}
