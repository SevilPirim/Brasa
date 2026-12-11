# BRASA Public Web API Reference

Base URL: `/api`
Swagger UI (Development): `/swagger`

## Localization & Currency Convention

Every endpoint accepts an optional `?lang=` query parameter (`en` or `az`). Resolution precedence:

1. `?lang=en|az` query parameter
2. `brasa_lang` cookie
3. `Accept-Language` request header
4. Default: `en`

When resolved to `az`, text fields return natural Azerbaijani copy and formatted prices return AZN (`"27.00 ₼"`). In `en`, prices return USD (`"$16.00"`).

---

## 1. Menu (`MenuController`)

### `GET /api/menu`
Query params: `category`, `veg` (`bool`), `spicy` (`bool`), `gf` (`bool`), `search`, `lang`

**Example (`GET /api/menu?category=starters&veg=true&lang=az`):**
```json
{
  "language": "Az",
  "categories": [
    {
      "id": 1,
      "slug": "starters",
      "name": "Başlanğıclar",
      "nameEn": "Starters",
      "nameAz": "Başlanğıclar",
      "description": "Ocaq təamlarından öncə damağı oyadan soyuq və közdə bişmiş zərif qəlyanaltılar.",
      "iconKey": "flame-spark",
      "sortOrder": 1,
      "itemCount": 6
    }
  ],
  "items": [
    {
      "id": 1,
      "categoryId": 1,
      "categorySlug": "starters",
      "categoryName": "Başlanğıclar",
      "slug": "burrata",
      "name": "Burrata və közdə pomidor",
      "nameEn": "Burrata & charred tomato",
      "nameAz": "Burrata və közdə pomidor",
      "description": "Közdə qızardılmış şirin pomidorlar, təzə reyhan yağı və dəniz duzu ilə təqdim olunan qaymaqlı burrata pendiri. Xırtıldayan ocaq çörəyi qırıntıları ilə tamamlanır.",
      "imageUnsplashId": "1555072930-714bba1d24e2",
      "imageUrl": "https://images.unsplash.com/photo-1555072930-714bba1d24e2?w=900&q=80&auto=format&fit=crop",
      "prepMinutes": 12,
      "dietTags": "Vegetarian",
      "isVegetarian": true,
      "isSpicy": false,
      "isGlutenFree": false,
      "price": 27.0,
      "formattedPrice": "27.00 ₼",
      "priceUsd": 16.0,
      "priceAzn": 27.0,
      "isAvailable": true,
      "isFeatured": true,
      "sortOrder": 1,
      "applicableOptionKind": null,
      "hasOptions": false
    }
  ]
}
```

### `GET /api/menu/{id}` and `GET /api/menu/slug/{slug}`
Returns full dish details plus all linked `options` (`Doneness`, `Side`, `AddOn`).

**Example (`GET /api/menu/7`):**
```json
{
  "id": 7,
  "categoryId": 2,
  "categorySlug": "from-the-fire",
  "categoryName": "From the fire",
  "slug": "ribeye",
  "name": "Dry-aged ribeye 400 g",
  "price": 48.0,
  "formattedPrice": "$48.00",
  "applicableOptionKind": "Meat",
  "options": [
    {
      "id": 2,
      "code": "doneness-medium-rare",
      "name": "Medium rare",
      "optionType": "Doneness",
      "applicability": "Meat",
      "extraPrice": 0.0,
      "formattedExtraPrice": "$0.00",
      "isRequired": true,
      "isDefault": true,
      "sortOrder": 2
    },
    {
      "id": 8,
      "code": "addon-bone-marrow-butter",
      "name": "Bone-marrow butter",
      "optionType": "AddOn",
      "applicability": "Meat",
      "extraPrice": 4.0,
      "formattedExtraPrice": "$4.00",
      "isRequired": false,
      "isDefault": false,
      "sortOrder": 8
    }
  ]
}
```

---

## 2. Floor-Plan Availability (`AvailabilityController`)

### `GET /api/availability`
Query params: `date` (`YYYY-MM-DD`), `time` (`HH:mm`), `guests` (`1..12`), `area` (`Counter|MainHall|Terrace`), `lang`

**Example (`GET /api/availability?date=2026-12-10&time=19:00&guests=2`):**
```json
{
  "date": "2026-12-10",
  "timeSlot": "19:00",
  "formattedTimeSlot": "19:00",
  "guests": 2,
  "isPrivateDining": false,
  "counterPricePerGuest": 85.0,
  "formattedCounterPricePerGuest": "$85.00",
  "counterTotalPrice": 170.0,
  "formattedCounterTotalPrice": "$170.00",
  "availableTimeSlots": ["12:30", "13:00", "13:30", "14:00", "18:00", "18:30", "19:00", "19:30", "20:00", "20:30", "21:00", "21:30"],
  "suggestedTableId": 4,
  "suggestedTableCode": "T1",
  "tables": [
    {
      "tableId": 1,
      "code": "C1",
      "name": "Counter 1",
      "area": "Counter",
      "capacity": 4,
      "floorPlanX": 110,
      "floorPlanY": 150,
      "floorPlanWidth": 150,
      "floorPlanHeight": 58,
      "shape": "counter",
      "availabilityStatus": "Free",
      "isSelectable": true
    },
    {
      "tableId": 13,
      "code": "T10",
      "name": "Table 10",
      "area": "MainHall",
      "capacity": 8,
      "floorPlanX": 555,
      "floorPlanY": 280,
      "floorPlanWidth": 105,
      "floorPlanHeight": 190,
      "shape": "rect",
      "availabilityStatus": "TooBig",
      "isSelectable": false
    }
  ]
}
```

---

## 3. Reservations (`ReservationsController`)

### `POST /api/reservations`
Rate-limited (`PublicPostPolicy`). Omit `tableId` to auto-assign best-fit table; `guests >= 9` creates a `PrivateDining` request.

**Request:**
```json
{
  "date": "2026-12-10",
  "timeSlot": "19:00",
  "guests": 2,
  "area": "Counter",
  "tableId": 1,
  "isCounterTasting": true,
  "guestName": "Leyla Mammadova",
  "contact": "leyla@example.com",
  "occasion": "Anniversary",
  "requests": "Corner counter seats if possible"
}
```

**Response (`201 Created`):**
```json
{
  "id": 1,
  "code": "BR-7K9Q",
  "date": "2026-12-10",
  "timeSlot": "19:00",
  "formattedTimeSlot": "19:00",
  "guests": 2,
  "area": "Counter",
  "tableId": 1,
  "tableCode": "C1",
  "tableName": "Counter 1",
  "isPrivateDining": false,
  "isCounterTasting": true,
  "tastingPrice": 170.0,
  "formattedTastingPrice": "$170.00",
  "tastingPriceUsd": 170.0,
  "tastingPriceAzn": 290.0,
  "guestName": "Leyla Mammadova",
  "contact": "leyla@example.com",
  "occasion": "Anniversary",
  "requests": "Corner counter seats if possible",
  "status": "Confirmed",
  "language": "En",
  "createdAtUtc": "2026-12-05T10:15:00Z",
  "notice": "Chef's Counter 7-course tasting experience confirmed."
}
```

### `GET /api/reservations/{code}`
Returns the `ReservationDto` above (`404` if not found).

### `POST /api/reservations/cancel`
```json
{
  "code": "BR-7K9Q",
  "contact": "leyla@example.com"
}
```

### `GET /api/reservations/{code}/ics`
Returns `Content-Type: text/calendar; charset=utf-8` attachment (`brasa-BR-7K9Q.ics`).

---

## 4. Orders & Tracking (`OrdersController`)

### `POST /api/orders/quote`
Computes server-side line totals, delivery fee, free-delivery progress, and tip.

**Request:**
```json
{
  "orderType": "Delivery",
  "tipPercent": 10,
  "items": [
    {
      "menuItemId": 7,
      "isGiftCard": false,
      "quantity": 1,
      "selectedOptionIds": [2, 5, 8],
      "specialInstructions": "Warm resting butter on the side"
    }
  ]
}
```

**Response (`200 OK`):**
```json
{
  "language": "En",
  "orderType": "Delivery",
  "meetsDeliveryMinimum": true,
  "deliveryMinimum": 20.0,
  "formattedDeliveryMinimum": "$20.00",
  "qualifiesForFreeDelivery": false,
  "freeDeliveryThreshold": 60.0,
  "formattedFreeDeliveryThreshold": "$60.00",
  "freeDeliveryRemaining": 8.0,
  "formattedFreeDeliveryRemaining": "$8.00",
  "freeDeliveryProgressPercent": 87,
  "tipPercent": 10,
  "subtotal": 52.0,
  "formattedSubtotal": "$52.00",
  "deliveryFee": 4.0,
  "formattedDeliveryFee": "$4.00",
  "tip": 5.2,
  "formattedTip": "$5.20",
  "total": 61.2,
  "formattedTotal": "$61.20",
  "estimatedMinutes": 65,
  "lines": [
    {
      "id": 0,
      "menuItemId": 7,
      "isGiftCard": false,
      "name": "Dry-aged ribeye 400 g",
      "quantity": 1,
      "unitPrice": 48.0,
      "formattedUnitPrice": "$48.00",
      "optionsUnitPrice": 4.0,
      "lineTotal": 52.0,
      "formattedLineTotal": "$52.00"
    }
  ]
}
```

### `POST /api/orders`
Creates the order, snapshots EN+AZ prices, and generates `GC-XXXX-XXXX` codes for gift card lines.

**Request:**
```json
{
  "orderType": "Delivery",
  "customerName": "Daniel K.",
  "customerPhone": "+00 000 111 22 33",
  "customerEmail": "daniel@example.com",
  "deliveryAddress": "Harbor Timber District, Block 12, Apt 4",
  "deliveryNotes": "Call upon arrival",
  "tipPercent": 15,
  "items": [
    {
      "menuItemId": 7,
      "isGiftCard": false,
      "quantity": 1,
      "selectedOptionIds": [2, 5, 8]
    },
    {
      "isGiftCard": true,
      "quantity": 1,
      "giftCardRecipientName": "Nigar R.",
      "giftCardRecipientEmail": "nigar@example.com",
      "giftCardPersonalMessage": "Enjoy dinner by the fire."
    }
  ]
}
```

**Response (`201 Created`):**
Returns `OrderDto` with `orderNumber: "BR-482910"` and `giftCards: [{ "code": "GC-9M4P-7X2K", "initialAmount": 50.0, "formattedInitialAmount": "$50.00", "status": "Active" }]`.

### `GET /api/orders/{orderNumber}/track`
Returns `OrderTrackingDto` with `order` and localized `steps` (`Received`, `OnTheFire`, `OnTheWay`/`Packed`, `Delivered`/`ReadyForPickup`).

---

## 5. Reviews (`ReviewsController`)

### `GET /api/reviews?rating=&page=1&pageSize=20&lang=en`
```json
{
  "summary": {
    "averageRating": 4.8,
    "totalCount": 8,
    "distribution": [
      { "stars": 5, "count": 7, "percentage": 88 },
      { "stars": 4, "count": 0, "percentage": 0 },
      { "stars": 3, "count": 1, "percentage": 13 },
      { "stars": 2, "count": 0, "percentage": 0 },
      { "stars": 1, "count": 0, "percentage": 0 }
    ]
  },
  "page": 1,
  "pageSize": 20,
  "filteredCount": 8,
  "items": [
    {
      "id": 1,
      "authorName": "Leyla M.",
      "rating": 5,
      "comment": "The 7-course counter tasting felt like watching theater—every dish arrived kissed by oak smoke.",
      "visitDate": "2026-01-18",
      "language": "Az",
      "isFeatured": true
    }
  ]
}
```

### `GET /api/reviews/summary`
Returns the `summary` object above.

### `POST /api/reviews`
Rate-limited (`FormSubmitPolicy`). Creates review in `Pending` status.
```json
{
  "authorName": "Kamran H.",
  "rating": 5,
  "comment": "Exceptional wood-fired lamb and warm counter service.",
  "visitDate": "2026-12-01"
}
```

---

## 6. Contact (`ContactController`)

### `GET /api/contact/info?lang=az`
```json
{
  "brandName": "BRASA",
  "address": "Sənətkarlar Ağac Qalereyası, Pavilyon 04 · Açıq Ocaq Restoranı",
  "phone": "+00 000 000 00 00",
  "email": "reservations@brasa-hearth.example",
  "workingHours": "Hər gün 12:00-00:00 (Mətbəx 23:00-da bağlanır)",
  "openingTime": "12:00",
  "kitchenClosingTime": "23:00",
  "closingTime": "23:59",
  "latitude": 40.37767,
  "longitude": 49.89201,
  "mapZoom": 15,
  "isOpenNow": true,
  "isKitchenOpenNow": true,
  "openStatusLabel": "İndi açıqdır"
}
```

### `POST /api/contact`
Rate-limited (`FormSubmitPolicy` + per-IP sliding window). Leave `website` (honeypot) empty.
```json
{
  "name": "Orkhan A.",
  "contact": "orkhan@example.com",
  "subject": "Private dinner booking",
  "message": "We would like to reserve a private evening for 10 guests next Saturday.",
  "website": ""
}
```

---

## 7. Newsletter (`NewsletterController`)

### `POST /api/newsletter/subscribe`
Rate-limited (`FormSubmitPolicy`). Idempotent on duplicate email.

**Request:**
```json
{
  "email": "guest@example.com"
}
```

**Response (`200 OK`):**
```json
{
  "email": "guest@example.com",
  "alreadySubscribed": false,
  "hasFirstVisitFreeDessert": true,
  "freeDessertCode": "BRASA-8K4M",
  "language": "En",
  "subscribedAtUtc": "2026-12-05T10:30:00Z",
  "message": "Welcome to BRASA. Present your code on your first visit for a complimentary smoked dessert."
}
```

---

## 8. About CMS (`AboutController`)

### `GET /api/about?lang=en`
Returns localized `title`, `subtitle`, `storyParagraph1..3`, `philosophy`, `chefName`, `chefRole`, `chefQuote`, `primaryImageUrl`, `secondaryImageUrl`, `chefImageUrl`, and `stats`.

---

## 9. Gift Cards (`GiftCardsController`)

### `GET /api/giftcards/options?lang=az`
```json
{
  "language": "Az",
  "amount": 85.0,
  "formattedAmount": "85.00 ₼",
  "amountUsd": 50.0,
  "amountAzn": 85.0,
  "title": "BRASA Rəqəmsal Hədiyyə Kartı",
  "description": "Açıq ocaq təamları, aşpaz tezgahı dadım menyusu və şam yeməkləri üçün keçərlidir."
}
```

### `GET /api/giftcards/{code}`
Returns `GiftCardLookupDto` (`code`, `initialAmount`, `remainingBalance`, `status`, `recipientName`, `expiresAtUtc`).

---

## Error Envelope (`ProblemDetails`)

All validation, conflict, not-found, rate-limit, and unhandled errors return RFC 7807 JSON:

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "Validation failed",
  "status": 400,
  "detail": "Delivery requires a minimum subtotal of $20.00.",
  "instance": "/api/orders",
  "errors": {
    "orderType": ["Delivery requires a minimum subtotal of $20.00."]
  },
  "errorCode": "VALIDATION_ERROR",
  "traceId": "00-7d8f..."
}
```
