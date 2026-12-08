# Zyara — API / Endpoints Documentation

> **Read this first.** Zyara is a **server-rendered ASP.NET Core MVC** application (Razor views), not a REST/JSON API.
> Almost every endpoint returns an HTML page or a redirect. The only machine-oriented endpoints are
> `GET /Notifications/Summary` (JSON), `POST /Session/Refresh` (204), and the payment gateway
> `POST /CardPayment/Webhook`. Everything else is documented here as an **MVC endpoint**: its route,
> who may call it, its inputs, and what it does.

---

## 1. Conventions

| Topic | Rule |
|---|---|
| Base URL (dev) | `http://localhost:5178` (profile `http`) |
| Routing | Conventional: `/{controller}/{action}/{id?}`; areas: `/{area}/{controller}/{action}/{id?}` |
| Special routes | `/` → `Landing/Index` · `/home` → `Home/Index` · `/Admin` → `Admin/AdminUsers/Index` · `/Provider` → `Provider/Dashboard/Index` |
| Authentication | ASP.NET Core Identity, **cookie** `.Zyara.Auth` (HttpOnly, SameSite=Lax). Sliding 30 min; "Remember me" = 14 days |
| Login / denied paths | `/Account/Login` · `/Account/AccessDenied` · AJAX requests get **401** instead of a redirect |
| CSRF | Every `POST` (except the webhook) requires the anti-forgery token (`__RequestVerificationToken`) |
| Content type | `POST` forms are `application/x-www-form-urlencoded` (file uploads: `multipart/form-data`) |
| Validation errors | Page is re-rendered with `ModelState` errors (HTTP 200); service errors are shown with `TempData["Error"]` after a redirect |
| Ownership | Booking, credential, note and profile resources are also checked **per owner**. A resource that is not yours returns **404** (nothing is leaked) |
| Time zone | Slot dates/times are **Egypt local time**; stored timestamps (`CreatedAt`, `CancelledAt`, …) are UTC |
| Pagination | `page` (default 1). `PageSize` is clamped (search: 1–50, default 12; lists: max 50) |

### Authorization levels

| Label | Meaning |
|---|---|
| **Public** | Anonymous |
| **Auth** | Any signed-in user |
| **Patient** | Policy `PatientOnly` (role `Patient`) |
| **Provider** | Policy `ProviderOnly` (role `Doctor` or `Nurse`); applied automatically to every controller in the `Provider` area |
| **Admin** | Policy `AdminOnly` (role `Admin`); applied automatically to every controller in the `Admin` area |

Typical status codes: `200` page · `302` redirect (after successful POST) · `400` bad request · `401` AJAX unauthenticated ·
`403/AccessDenied` wrong role · `404` not found / not yours · `413` webhook body too large.

---

## 2. Enumerations

| Enum | Values |
|---|---|
| `UserRole` | `Patient`(1), `Doctor`(2), `Nurse`(3), `Admin`(4) |
| `Gender` | `Male`(1), `Female`(2) |
| `VerificationStatus` | `Pending`, `Verified`, `Rejected` |
| `ServiceType` | `DoctorHomeVisit`, `NurseHomeVisit`, `RemoteConsultation` |
| `TimeSlotStatus` | `Available`, `Locked`, `Booked` |
| `BookingStatus` | `PendingProviderApproval`, `Confirmed`, `ConfirmedCollectionPending`, `Started`, `Completed`, `Cancelled`, `Rejected`, `Expired`, `NoShow` |
| `PaymentMethod` | `CashOnArrival`, `OnlinePayment` |
| `PaymentStatus` | `Pending`, `Authorized`, `Captured`, `Collected`, `Released`, `Refunded`, `PartiallyRefunded` |
| `CancelledBy` | `Patient`, `Provider`, `Admin` |
| `WalletTransactionType` | `OnlineEarning`, `CashCommission`, `Withdrawal`, `CancellationFee`, `CancellationFine` |
| `NotificationType` | `General`, `BookingRequested`, `BookingAccepted`, `BookingRejected`, `BookingCancelled`, `BookingExpired`, `VisitStarted`, `VisitCompleted`, `BookingNoShow` |
| `AppealStatus` | `Pending`, `Approved`, `Rejected` |
| `Relationship` | `Self`, `Spouse`, `Parent`, `Child`, `Sibling`, `Other` |
| `BloodType` | `Unknown`, `APositive`, `ANegative`, `BPositive`, `BNegative`, `ABPositive`, `ABNegative`, `OPositive`, `ONegative` |

---

## 3. Public pages and search

| Method | Route | Auth | Parameters | Description |
|---|---|---|---|---|
| GET | `/` | Public | – | Landing page (choose Doctors / Nursing) |
| GET | `/home` or `/Home/Index` | Public | **query:** `service` (`doctors`\|`nursing`, required, otherwise redirects to `/`), `SearchTerm`, `Specialty`, `City`, `Gender`, `MinExperience`, `MinRating`, `MinPrice`, `MaxPrice`, `AvailableOnly`, `SortBy` (`distance` allowed), `Lat`, `Lng`, `RadiusKm`, `PageNumber`, `PageSize` | Paged search of **publicly visible** providers (verified, active, not banned). With `Lat`/`Lng` it filters by bounding box then exact Haversine distance |
| GET | `/Home/Privacy` | Public | – | Privacy page |
| GET | `/Providers/Details/{id}` | Public | `id` (provider), `reviewsPage` = 1 | Provider public profile, services, upcoming slots, reviews |

---

## 4. Identity and accounts

### 4.1 Registration — `RegisterController` (Public)

| Method | Route | Parameters | Description |
|---|---|---|---|
| GET | `/Register` | – | Choose account type |
| GET | `/Register/Patient` | – | Patient registration form |
| POST | `/Register/Patient` | `FullName` (3–100), `Email`, `Phone` (`^01[0125]\d{8}$`), `Password` (8–100, upper+lower+digit), `ConfirmPassword`, `Gender`, `DateOfBirth` | Creates a Patient and sends a confirmation email |
| GET | `/Register/Provider?type=Doctor\|Nurse` | `type` | Provider registration form |
| POST | `/Register/Provider` | all fields above **minus** `DateOfBirth`, plus `ProviderType` (`Doctor`/`Nurse`), `Specialty`, `ExperienceYears` (0–60), `BaseCity`, `LicenseNumber` (**required for doctors**) | Creates a provider with status `Pending`. Role is decided by the server, never posted (over-posting protection) |

### 4.2 Login and session

| Method | Route | Auth | Parameters | Description |
|---|---|---|---|---|
| GET | `/Account/Login` | Public | `returnUrl` | Login page |
| POST | `/Account/Login` | Public | `Email`, `Password`, `RememberMe`, `ReturnUrl` (local URLs only) | Outcomes: success → role home (Patient → `/Patient`, Provider → `/Provider`, Admin → `/Admin`) or `returnUrl`; `LockedOut` → `/Account/Lockout`; `RequiresTwoFactor` → `/TwoFactor/Verify`; `EmailNotConfirmed`/invalid → page with generic error |
| POST | `/Account/Logout` | Public | – | Signs out |
| GET | `/Account/AccessDenied` · `/Account/Lockout` | Public | – | Info pages (lockout: 5 failed attempts → 10 min) |
| POST | `/Session/Refresh` | Auth | – | Keep-alive ping, returns **204 No Content** |

### 4.3 Email confirmation — `EmailConfirmationController` (Public)

| Method | Route | Parameters | Description |
|---|---|---|---|
| GET | `/EmailConfirmation/Sent` | – | "Check your inbox" page |
| GET | `/EmailConfirmation/Confirm` | `userId`, `code` | Confirms the email (token valid 30 min) |
| GET | `/EmailConfirmation/Resend` | `email` | Resend form |
| POST | `/EmailConfirmation/Resend` | `Email` | Sends a new confirmation link |

### 4.4 Password recovery — `PasswordController` (Public)

| Method | Route | Parameters | Description |
|---|---|---|---|
| GET/POST | `/Password/Forgot` | `Email` | Sends a reset link (same answer whether or not the email exists) |
| GET | `/Password/ForgotConfirmation` | – | Confirmation page |
| GET | `/Password/Reset` | `userId`, `code` | Reset form |
| POST | `/Password/Reset` | `UserId`, `Code`, `Password`, `ConfirmPassword` | Sets the new password |
| GET | `/Password/ResetConfirmation` | – | Confirmation page |

### 4.5 Google login — `ExternalLoginController` (Public)

Only active when `Authentication:Google:ClientId/ClientSecret` are configured.

| Method | Route | Parameters | Description |
|---|---|---|---|
| POST | `/ExternalLogin/Challenge` | `provider` = `Google`, `returnUrl` | Redirects to Google |
| GET | `/ExternalLogin/Callback` | `returnUrl`, `remoteError` | Google callback. Existing user → signed in; new user → `Complete` page |
| POST | `/ExternalLogin/Complete` | `FullName`, `PhoneNumber`, `Gender`, `DateOfBirth`, `ReturnUrl` | Finishes creating a **Patient** account. The email always comes from Google, never from the form |

### 4.6 Two-factor authentication — `TwoFactorController`

| Method | Route | Auth | Parameters | Description |
|---|---|---|---|---|
| GET/POST | `/TwoFactor/Verify` | Public | `Code` (6 digits), `RememberMachine`, `RememberMe`, `ReturnUrl` | Login step 2 |
| GET/POST | `/TwoFactor/UseRecoveryCode` | Public | `RecoveryCode` (6–32), `ReturnUrl` | Login step 2 with a one-time recovery code |
| GET | `/TwoFactor/Manage` | Auth | – | 2FA status (enabled, recovery codes left) |
| GET | `/TwoFactor/Setup` | Auth | – | Shows the shared key + QR code (Base64 PNG) |
| POST | `/TwoFactor/Setup` | Auth | `Code` | Enables 2FA and shows **10 recovery codes once** |
| POST | `/TwoFactor/Disable` | Auth | `Password` (when the account has one) | Disables 2FA |

---

## 5. Patient endpoints

All routes below require **Patient**. The patient id is always taken from the signed-in user, never from the form.

### 5.1 Dashboard, bookings, profile — `PatientController`

| Method | Route | Parameters | Description |
|---|---|---|---|
| GET | `/Patient` | – | Dashboard: upcoming and past bookings |
| POST | `/Patient/Cancel` | `bookingId` | Cancels a booking. Free if the provider has not accepted yet or if more than 1 hour remains; otherwise a **cancellation fee = booking commission** applies (card: taken from held money; cash: added to the patient's next booking) |
| GET | `/Patient/Reschedule?bookingId=` | `bookingId` | Shows other free slots of the same provider |
| POST | `/Patient/Reschedule` | `bookingId`, `newTimeSlotId` | Moves the booking. Locked within 1 hour of the visit |
| GET | `/Patient/Profile` · `/Patient/Settings` | – | Profile, addresses, care recipients, 2FA state |
| POST | `/Patient/UpdateProfile` | `FullName`, `PhoneNumber`, `DateOfBirth`, `Gender` | Updates the profile |
| POST | `/Patient/AddAddress` | `Label`, `City`, `District`, `StreetAndBuilding` | Adds a saved address (**max 5**) |
| POST | `/Patient/DeleteAddress` | `id` | Deletes an address (existing bookings keep their snapshot) |
| POST | `/Patient/ChangePassword` | `CurrentPassword`, `NewPassword`, `ConfirmNewPassword` | Changes the password |
| POST | `/Patient/AddCareRecipient` | `IsAccountOwner`, `Relationship`, `FullName`, `PhoneNumber`, `DateOfBirth`, `Gender`, `BloodType`, `ChronicConditions`, `Allergies`, `CurrentMedications`, `Notes` | Adds a person the visit can be for (**max 3 active**, only one `Self`). Medical fields are required (enter "None") |
| POST | `/Patient/UpdateCareRecipient` | `Id` + same fields | Updates a care recipient |
| POST | `/Patient/DeleteCareRecipient` | `id` | Soft delete (`IsArchived = true`) |

### 5.2 Booking — `BookingController`

| Method | Route | Parameters | Description |
|---|---|---|---|
| GET | `/Booking/Book` | `providerId`, `slotId?`, `serviceId?` | Booking form (slots, services, addresses, care recipients, outstanding penalty) |
| POST | `/Booking/Book` | `ProviderId`, `SelectedTimeSlotId`, `SelectedProviderServiceId`, `SelectedCareRecipientId`, `SelectedAddressId` **or** `CustomAddress` (home visits), `Notes` (≤500), `PaymentMethod` (`Cash`\|`Card`), and for `Card`: `CardHolderName`, `CardNumber`, `CardExpiry` (`MM/YY`), `CardCvv` | Creates the booking as `PendingProviderApproval` and marks the slot `Booked` in one save. **Price comes from the database** (`ProviderService.Fee` + patient's unpaid penalty). Cash → `/Booking/Confirmation`; Card → hosted payment page |
| GET | `/Booking/Confirmation?id=` | `id` | Confirmation page: status, total, **OTP** (home visits) |

Possible failures: provider not bookable, slot in the past or taken ("slot was just taken" is enforced by a unique index), service not offered/inactive, no address for a home visit, care recipient not yours.

### 5.3 Payments

| Method | Route | Parameters | Description |
|---|---|---|---|
| GET | `/Payment/Create?bookingId=` | `bookingId` | Cash-on-arrival summary |
| POST | `/Payment/Create` | `bookingId` | Creates the `CashOnArrival` payment (`Pending`) and generates a 4-digit OTP for home visits |
| POST | `/CardPayment/Checkout` | `bookingId` | Creates a gateway checkout and redirects to it |
| GET | `/CardPayment/HostedPage?reference=` | `reference` | **Demo** hosted page (only with `Payment:Provider = Fake`) |
| POST | `/CardPayment/HostedPage` | `reference`, `cardNumber` | Simulates the charge. Only `4242 4242 4242 4242` succeeds |
| POST | `/CardPayment/Webhook` | Header `X-Signature` (hex HMAC-SHA256 of the raw body); body `{"reference","succeeded","cardBrand","cardLast4"}` | **Public, CSRF-exempt.** Moves the payment `Pending → Authorized`. Idempotent. Responses: `200` (applied / duplicate / failed / unknown reference), `400` invalid signature, `413` body > 16 KB |
| GET | `/CardPayment/Return?bookingId=` | `bookingId` | Result page (read from the database, never from the URL) |

Card data is never stored or logged: only brand and last 4 digits are kept.

### 5.4 Reviews and medical records

| Method | Route | Parameters | Description |
|---|---|---|---|
| GET | `/Reviews` | – | Visits waiting for a review + reviews already written |
| GET | `/Reviews/Create?bookingId=` | `bookingId` | Rating form for a **completed** visit |
| POST | `/Reviews/Create` | `BookingId`, `Stars` (1–5), `Comment` (≤1000) | One review per booking; updates the provider's average rating |
| GET | `/MedicalRecords/Details?bookingId=` | `bookingId` | Read-only prescription and provider note of your own visit |

---

## 6. Provider endpoints

Area `Provider`, role **Doctor** or **Nurse**.

### 6.1 Profile, verification, credentials (root controllers)

| Method | Route | Parameters | Description |
|---|---|---|---|
| GET | `/Providers/showprofile` · `/Providers/Settings` | – | Own profile / settings |
| GET | `/Providers/EditProfile` | – | Edit form |
| POST | `/Providers/EditProfile` | `Id`, `FullName`, `Phone`, `Gender`, `Specialty`, `ExperienceYears`, `BaseCity`, `Email`, `Bio` (≤2000), `BaseLatitude` (−90..90), `BaseLongitude` (−180..180), `PhotoFile` | Updates the profile and optional photo |
| GET | `/ProviderVerification/Status` | – | Verification status (`Pending` / `Verified` / `Rejected` + reason) |
| GET | `/ProviderCredentials` | – | Own uploaded documents |
| POST | `/ProviderCredentials/Upload` | `DocumentType` (≤100), `File` (`multipart/form-data`; **PDF/JPG/PNG, ≤ 5 MB**) | Uploads a credential to `App_Data/PrivateUploads` (outside `wwwroot`) |
| GET | `/ProviderCredentials/Download/{id}` | `id` | **Auth.** Streams the file only if the caller owns it or is an admin (otherwise 404) |

### 6.2 Dashboard — `/Provider`

| Method | Route | Description |
|---|---|---|
| GET | `/Provider` · `/Provider/Dashboard` | Statistics, upcoming visits |

### 6.3 Bookings — `/Provider/Bookings`

| Method | Route | Parameters | Description |
|---|---|---|---|
| GET | `/Provider/Bookings` | – | Pending requests + active (`Confirmed`, `Started`) bookings. Stale pending requests are expired first |
| GET | `/Provider/Bookings/History` | `status?`, `page` | Paged history (10/page) |
| POST | `/Provider/Bookings/Accept` | `id` | `PendingProviderApproval → Confirmed`; notifies the patient |
| POST | `/Provider/Bookings/Reject` | `id` | `→ Rejected`; a held card payment is released |
| POST | `/Provider/Bookings/Cancel` | `id` | Provider cancellation. On the **appointment day** the provider is **fined the booking commission**; 2 same-day cancellations in one week (Sat–Fri) → **7-day ban** |
| POST | `/Provider/Bookings/Start` | `id`, `otp` | `→ Started`. Only on the appointment day; home visits require the patient's OTP |
| POST | `/Provider/Bookings/Complete` | `id` | `Started → Completed`; settles payment and wallet in **one transaction** |

Privacy: until a booking is accepted the provider sees "Patient (pending)" with no phone and no address.

### 6.3b Medical records — `/Provider/MedicalRecords`

| Method | Route | Parameters | Description |
|---|---|---|---|
| GET | `/Provider/MedicalRecords/Edit?bookingId=` | `bookingId` | Visit record editor (`CanPrescribe` only for doctors) |
| POST | `/Provider/MedicalRecords/SavePrescription` | `BookingId`, `Items[]` (`MedicationName`, `Dosage`, `Frequency`, `Duration`, `Instructions`) | Doctors only. Blank rows ignored |
| POST | `/Provider/MedicalRecords/SaveNote` | `BookingId`, `Content` (≤2000) | Saves the service note |

### 6.4 Services and prices — `/Provider/Services`

| Method | Route | Parameters | Description |
|---|---|---|---|
| GET | `/Provider/Services` | – | Offered services + addable catalog services |
| POST | `/Provider/Services/Add` | `ServiceId`, `Fee` (0.01–100000) | Offers a service at your own price |
| POST | `/Provider/Services/UpdateFee` | `Id` (ProviderService), `Fee` | Changes the price (existing bookings keep their snapshot) |
| POST | `/Provider/Services/Remove` | `id` | Stops offering a service |

### 6.5 Schedule — `/Provider/Schedule`

| Method | Route | Parameters | Description |
|---|---|---|---|
| GET | `/Provider/Schedule` | `showPast=false` | Time slots + weekly templates |
| POST | `/Provider/Schedule/CreateTimeSlot` | `NewTimeSlot.Date`, `NewTimeSlot.StartTime` | Creates one slot. End time is computed (120 min) |
| POST | `/Provider/Schedule/DeleteTimeSlot` | `id` | Deletes a free slot |
| POST | `/Provider/Schedule/AddWeekly` | `NewWeeklySlot.DayOfWeek`, `NewWeeklySlot.StartTime` | Fixed weekly time; slots for the next 4 weeks are created, more are added automatically |
| POST | `/Provider/Schedule/AddWeeklyShift` | `days[]`, `startTime`, `endTime` | Adds a shift across several days |
| POST | `/Provider/Schedule/ClearDay` | `date` | Removes the free slots of one day |
| POST | `/Provider/Schedule/RemoveWeekly` | `id` | Removes a weekly template |

### 6.6 Wallet — `/Provider/Wallet`

| Method | Route | Parameters | Description |
|---|---|---|---|
| GET | `/Provider/Wallet` | `page` | Balance, totals, paginated ledger |
| POST | `/Provider/Wallet/Withdraw` | `Amount` (≥ 1 EGP) | Atomic withdrawal; fails if the balance is not enough |

### 6.7 Ban — `/Provider/Ban`

| Method | Route | Parameters | Description |
|---|---|---|---|
| GET | `/Provider/Ban` | – | Ban status and appeals |
| POST | `/Provider/Ban/Appeal` | `Message` (10–1000) | Sends an excuse to the admin |

---

## 7. Shared authenticated endpoints — `NotificationsController` (Auth)

| Method | Route | Parameters | Description |
|---|---|---|---|
| GET | `/Notifications` | `page` | Paged notifications |
| POST | `/Notifications/Open` | `id` | Marks it read and redirects to its local link (or the role home) |
| GET | `/Notifications/Summary` | – | **JSON** used by the navbar bell |
| POST | `/Notifications/MarkAllRead` | – | Marks all as read |

`GET /Notifications/Summary` response:

```json
{
  "unreadCount": 2,
  "items": [
    {
      "id": 41,
      "title": "Booking accepted",
      "message": "Your booking #17 was accepted by the provider.",
      "type": "BookingAccepted",
      "isRead": false,
      "createdAt": "08 Dec, 10:15 AM"
    }
  ]
}
```

---

## 8. Admin endpoints

Area `Admin`, role **Admin** (`/Admin` opens Users).

| Method | Route | Parameters | Description |
|---|---|---|---|
| GET | `/Admin/AdminUsers` | `role?`, `search`, `page` | Users list |
| POST | `/Admin/AdminUsers/Toggle` | `id`, `role?`, `search`, `page` | Activates / deactivates an account (takes effect within ~1 min via security stamp) |
| GET | `/Admin/AdminProviders` | `status=Pending`, `all=false` | Providers waiting for review |
| POST | `/Admin/AdminProviders/Review` | `Id`, `Approve`, `Reason` (**required when rejecting**, ≤500), `returnStatus`, `all` | Verifies or rejects a provider and notifies them |
| GET | `/Admin/AdminServices` | – | Service catalog |
| POST | `/Admin/AdminServices/Create` | `Name` (2–100), `Description` (≤500), `Type` | Adds a catalog service |
| POST | `/Admin/AdminServices/Update` | `id`, `Name`, `Description`, `Type` | Edits a service |
| POST | `/Admin/AdminServices/Toggle` | `id` | Enables / disables a service |
| GET | `/Admin/AdminFees` | – | Platform commission settings |
| POST | `/Admin/AdminFees/Update` | `CommissionPercentage` (0–100) | Updates the commission used for **new** bookings |
| GET | `/Admin/AdminBookings` | `status?`, `search`, `page` | All bookings |
| POST | `/Admin/AdminBookings/Cancel` | `id`, `status?`, `search`, `page` | Cancels a booking as admin |
| GET | `/Admin/AdminAppeals` | – | Ban appeals |
| POST | `/Admin/AdminAppeals/Review` | `Id`, `Approve`, `Note` (≤500) | Approves (lifts the ban) or rejects an appeal |

---

## 9. Background jobs (no HTTP)

| Job | Interval | What it does |
|---|---|---|
| `BookingMaintenanceWorker` | every 1 min (15 s start delay) | Pending requests whose slot has started → `Expired` (held card payment released); confirmed bookings not started 30 min after the slot → `NoShow`; notifies both sides |
| `WeeklySlotGeneratorJob` | every 6 h (15 s start delay) | Keeps the next 4 weeks of `TimeSlot` rows generated from each provider's `WeeklySlotTemplate` (never recreates a slot the provider deleted) |

---

## 10. Business rules enforced by the endpoints

| Rule | Value (from code) |
|---|---|
| Commission | `PlatformSettings.CommissionPercentage` (default **15 %**), snapshotted on the booking, deducted from the provider's share |
| Patient pays | Provider's fee + any unpaid cancellation penalty |
| Slot length | 120 minutes (default) |
| Late-cancel window | **1 hour** before the visit (patient fee / reschedule lock) |
| Provider ban | 2 same-day cancellations in one Saturday–Friday week → banned **7 days** (hidden from search; existing bookings continue) |
| No-show | 30 minutes after slot start |
| Care recipients | max 3 active per account, one `Self` |
| Saved addresses | max 5 |
| Credential upload | PDF/JPG/PNG, max 5 MB |
| Withdrawal | minimum 1 EGP |
| Lockout | 5 failed logins → 10 minutes |
| Email confirmation | required to sign in (`RequireConfirmedEmail = true`) |
