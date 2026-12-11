<!-- File: Docs/SwaggerWalkthrough.md -->
# BRASA API — Step-by-Step Swagger UI Walkthrough & Security Setup

Open **Swagger UI** at `/swagger` (default Development group selector in the top-right bar lets you switch between `Public`, `Auth`, `Customer`, `Admin`, `SuperAdmin`, and `All Endpoints (v1)`).

> [!IMPORTANT]
> **Replace Development JWT Placeholder via User Secrets** before deploying or sharing:
> ```powershell
> dotnet user-secrets init
> dotnet user-secrets set "Jwt:SigningKey" "your-production-random-64-char-secret-signing-key-here-2026"
> dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=(localdb)\mssqllocaldb;Database=BrasaDb;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True"
> ```
> Check health anytime at `GET /health` (`200 Healthy`).

---

## Demo Accounts (Seeded in Development)

| Role | Email | Password |
| :--- | :--- | :--- |
| **SuperAdmin** | `superadmin@brasa.test` | `SuperAdmin#2025` |
| **Admin** | `admin@brasa.test` | `Admin#2025` |
| **Customer** | `aysel@brasa.test` | `Customer#2025` |
| **Customer** | `murad@brasa.test` | `Customer#2025` |

---

## Ordered Verification Scenario

### Step (a) — Register a New Customer & Authorize in Swagger UI

1. Switch Swagger group to **`Auth`**.
2. Execute `POST /api/auth/register`:
   ```json
   {
     "email": "walkthrough.guest@example.com",
     "password": "BrasaGuest#2026",
     "fullName": "Leyla Əliyeva",
     "phone": "+994503214567",
     "language": "En"
   }
   ```
   - Expect **200 OK** with `accessToken`, `refreshToken`, and `user.role = "Customer"`.
3. Click the **Authorize** button (top-right, `#ff6a1f` border), paste the returned `accessToken`, and click **Authorize**. (`persistAuthorization` preserves your token across page reloads.)

---

### Step (b) — Browse Azerbaijani Menu, Build Cart, Checkout & Inspect My Orders

1. Switch Swagger group to **`Public`**. Execute `GET /api/menu` with `lang = az`.
   - Confirm localized Azerbaijani titles (`Köz üzərində`, `Qabırğa / Antrekot` etc.) and AZN prices (`82.00 ₼` on Ribeye `id: 7`).
2. Switch group to **`Customer`** (or `All Endpoints (v1)`).
3. Add **Dry-aged ribeye (`id: 7`)** with **Medium rare (`donenessOptionId: 2`)**, **Herb fries (`sideOptionId: 5`)**, and **Bone-marrow butter (`addOnOptionIds: [8]`)** via `POST /api/cart/items`:
   ```json
   {
     "menuItemId": 7,
     "quantity": 1,
     "note": "Az duzlu, yaxşı qızarmış qabıq",
     "donenessOptionId": 2,
     "sideOptionId": 5,
     "addOnOptionIds": [8]
   }
   ```
   - Expect **200 OK** (`unitPrice = $52.00` / `48 + 4`).
4. Add a default **Digital Gift Card** (`$50.00 / 85.00 ₼`) via `POST /api/cart/gift-card`:
   ```json
   {
     "useDefaultAmount": true,
     "quantity": 1,
     "note": "Ad günün mübarək!"
   }
   ```
5. Set fulfillment & gratuity via `PUT /api/cart/options`:
   ```json
   {
     "orderType": "Delivery",
     "tipPercent": 10
   }
   ```
6. Inspect recalculated totals via `GET /api/cart`.
   - Verify `subtotal` (`$102.00`), free delivery triggered (`deliveryFee: 0` since `> $60` threshold), `tipAmount`, and `meetsMinimum: true`.
7. Complete checkout via `POST /api/cart/checkout`:
   ```json
   {
     "orderType": "Delivery",
     "tipPercent": 10,
     "customerName": "Leyla Əliyeva",
     "phone": "+994503214567",
     "address": "44 Neftçilər prospekti, Bakı",
     "notes": "Qapıda zəng edin",
     "paymentMethod": "CardOnDelivery"
   }
   ```
   - Expect **200 OK** with generated `orderNumber` (`BR-XXXXXX`) and `giftCardCodes` (`["GC-XXXX-XXXX"]`).
8. Verify customer history via `GET /api/me/orders` -> **200 OK**, showing your newly created order.

---

### Step (c) — Check Availability, Book 4 Guests, Cancel & See in Admin Live Feed

1. In **`Public`**, run `GET /api/availability` with `date` = `<3 days from today YYYY-MM-DD>`, `time = 19:30`, `guests = 4`.
2. In **`Customer`**, create a reservation via `POST /api/me/reservations`:
   ```json
   {
     "date": "2026-12-10",
     "timeSlot": "19:30",
     "guests": 4,
     "area": "MainHall",
     "isCounterTasting": false,
     "occasion": "Anniversary",
     "requests": "Table near the open fire"
   }
   ```
   - Expect **201 Created**. Save `reservation.code` (`BR-XXXX`).
3. List bookings via `GET /api/me/reservations?filter=upcoming` -> **200 OK**.
4. Cancel the reservation via `POST /api/me/reservations/{code}/cancel`:
   ```json
   {
     "reason": "Plans changed for this weekend."
   }
   ```
   - Expect **200 OK** (`status: "Cancelled"`).
5. Later in step (e), `GET /api/admin/dashboard/live` will surface **both** reservation creation and cancellation audit events.

---

### Step (d) — Customer Review, Admin Official Reply, Guest Reply & Ownership Deletion

1. Still authorized as your Customer, post a review via `POST /api/me/reviews`:
   ```json
   {
     "rating": 5,
     "comment": "The 40-day dry-aged ribeye with bone-marrow butter and smoky crust was unforgettable.",
     "visitDate": "2026-12-05"
   }
   ```
   - Expect **201 Created** (`status: "Pending"`). Note `id` as `{reviewId}`.
2. Sign in as **Admin** (`POST /api/auth/login` with `admin@brasa.test` / `Admin#2025`), click **Authorize** with the Admin `accessToken`.
3. Switch Swagger group to **`Admin`**:
   - Approve the review: `PUT /api/admin/reviews/{reviewId}/approve` (empty body `{}` or optional `{ "note": "Verified visit" }`) -> **200 OK**.
   - Post an official restaurant reply: `POST /api/admin/reviews/{reviewId}/official-reply`:
     ```json
     {
       "body": "Təşəkkür edirik! Sizi yenidən BRASA-da görməkdən məmnun olarıq."
     }
     ```
     -> **201 Created** (`isOfficial: true`, `status: "Approved"`). Note reply `id` as `{officialReplyId}`.
4. Switch Swagger **Authorize** to a **second customer** (`murad@brasa.test` / `Customer#2025`) -> post a guest reply on `{reviewId}` via `POST /api/reviews/{reviewId}/replies`:
   ```json
   {
     "body": "Totally agree — the bone-marrow butter pairing is incredible!"
   }
   ```
   -> **201 Created** (note reply `id` as `{muradReplyId}`).
   - Delete Murad's **own** reply via `DELETE /api/reviews/replies/{muradReplyId}` -> **200 OK**.
5. Re-post Murad's reply (`POST /api/reviews/{reviewId}/replies` -> `{muradReplyId2}`), then re-Authorize as the **original review owner** (`walkthrough.guest@example.com`):
   - Call `DELETE /api/reviews/replies/{muradReplyId2}` -> **200 OK** (the parent review owner is authorized to remove replies beneath their own review).

---

### Step (e) — Admin Operations & Live Feed

1. Re-login & **Authorize** as **Admin** (`admin@brasa.test` / `Admin#2025`).
2. Switch group to **`Admin`**:
   - `GET /api/admin/dashboard/summary` -> **200 OK** (live today KPIs).
   - `GET /api/admin/dashboard/live` -> **200 OK** (verify reservation created & cancelled events from step (c) appear).
   - `GET /api/admin/orders` -> pick your `{orderId}` from step (b), then call `POST /api/admin/orders/{orderId}/advance` -> advances `Received` -> `OnTheFire` (**200 OK**).
   - `GET /api/admin/reservations` -> **200 OK**.

---

### Step (f) — SuperAdmin Management, Audit Logs & Global Stats

1. Login & **Authorize** as **SuperAdmin** (`superadmin@brasa.test` / `SuperAdmin#2025`).
2. Switch group to **`SuperAdmin`**:
   - Provision staff admin via `POST /api/superadmin/admins`:
     ```json
     {
       "email": "walkthrough.manager@brasa.test",
       "fullName": "Kamran Əliyev",
       "temporaryPassword": "TempManager#2026",
       "role": "Admin",
       "language": "En"
     }
     ```
     -> **201 Created** (note `{newAdminId}`).
   - Transition role `Admin` -> `Customer` via `PUT /api/superadmin/admins/{newAdminId}/role`:
     ```json
     {
       "role": "Customer"
     }
     ```
     -> **200 OK**.
   - Query audit trail: `GET /api/superadmin/audit-logs?action=SuperAdmin&page=1&pageSize=20` -> **200 OK**.
   - Check lifetime stats: `GET /api/superadmin/stats/overview` -> **200 OK**.

---

### Step (g) — Expected Failure Cases (`ProblemDetails` Envelope)

| Case | Endpoint & Input | Expected Status & ErrorCode |
| :--- | :--- | :--- |
| **Cancel too late** | As Customer, book 9 guests for tomorrow `19:00` (`POST /api/me/reservations`, private dining requires 24h notice), then `POST /api/me/reservations/{code}/cancel` | **400 BadRequest** (`ValidationProblemDetails`, `CANCEL_WINDOW_EXPIRED`) |
| **Below delivery min** | Clear cart (`DELETE /api/cart`), add 1x Chocolate cake (`menuItemId: 17`, `$11.00`), set `Delivery`, then `POST /api/cart/checkout` | **400 BadRequest** (`ValidationProblemDetails`, `$20.00` min not met) |
| **Double booking same table/slot** | Two `POST /api/admin/reservations` or `POST /api/reservations` with identical `date`, `timeSlot`, and `tableId: 7` | **409 Conflict** (`TABLE_CONFLICT` / conflict message) |
| **Wrong role** | Authorize with **Customer** or **Admin** token and call `GET /api/superadmin/stats/overview` | **403 Forbidden** (`FORBIDDEN`) |
| **Expired / invalid token** | Call `GET /api/me/profile` with malformed or expired Bearer JWT | **401 Unauthorized** (`UNAUTHORIZED`) |
| **Invalid rating 6** | Authorize as Customer and `POST /api/me/reviews` with `{ "rating": 6, "comment": "Testing out of bounds rating validation" }` | **400 BadRequest** (`MODEL_VALIDATION_ERROR`) |
