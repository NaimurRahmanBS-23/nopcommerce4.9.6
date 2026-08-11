# Architectural Blueprint & Implementation Plan: Next-Gen nopCommerce Booking, Rental & Appointment Engine (Master Specification)

## Executive Overview
This document presents the complete technical architecture, backend configuration workflows, entity relationships, user journeys, and implementation roadmap for building a state-of-the-art **Booking, Rental, Appointment, and Accommodation Plugin for nopCommerce (.NET 7/8 / nopCommerce 4.60+)**.

**Core Value Proposition & Differentiators:**
* **Unified Hybrid Engine:** Rentals, Appointments, Hotel Stays, and Event Tickets.
* **Theme-Agnostic Component Architecture:** Plug-and-play ASP.NET Core ViewComponents without modifying `.cshtml` theme files.
* **Smart Slot Waitlist Engine:** Automatic cancellation notifications & timed reservation links.
* **Mobile QR Code & Photo Inspection Scanner:** Digital pass generation with web-based QR scanning and pre/post rental photo condition uploads.
* **Smart Add-On Extras & Cross-Selling Engine:** Inline upsells (helmets, damage waivers, breakfast, extra services) directly inside the booking widget.
* **WhatsApp & SMS 2-Way Communication:** Twilio/WhatsApp API integration for instant ticket pass delivery and 1-click text rescheduling.
* **Google Local SEO & ReserveAction Schema:** Automatic JSON-LD structured data for Google Maps & Search.
* **Dynamic Surge & Yield Pricing + 2-Way iCal Calendar Sync.**

---

## 1. Backend Configuration Blueprint (Feature by Feature)

Every feature in the backend administration area is designed to be intuitive, modular, and non-destructive to existing nopCommerce catalog management.

```
┌────────────────────────────────────────────────────────────────────────────────────────┐
│                               nopCommerce Admin Panel                                  │
│                                                                                        │
│  [Nop System Menu] ──> [Booking System]                                                │
│                              ├── 1. Global Plugin Configuration                        │
│                              ├── 2. Resource & Staff Management                        │
│                              ├── 3. Product Booking & Add-on Extras Setup              │
│                              ├── 4. Calendar Matrix Dashboard (Gantt View)             │
│                              ├── 5. Yield, Surge & Deposit Pricing Engine              │
│                              ├── 6. Smart Waitlist Queue Management                    │
│                              ├── 7. QR Scanner & Photo Inspection Operations           │
│                              ├── 8. WhatsApp & SMS Messenger Settings                  │
│                              └── 9. iCal & Channel Manager Integration                 │
└────────────────────────────────────────────────────────────────────────────────────────┘
```

### Feature 1: Global Plugin Configuration (`/Admin/BookingSystem/Configure`)
* **Operation Settings:**
  * `EnablePlugin`: Global toggle.
  * `DefaultViewMode`: Grid, Calendar Matrix, or List for Admin.
  * `UnpaidOrderHoldMinutes`: Automatically release held slots if an order is unpaid after X minutes (default: 30 mins).
  * `EnableCustomerSelfReschedule`: Allow customers to change booking dates from their account dashboard.
  * `EnableGoogleReserveSchema`: Inject JSON-LD `ReserveAction` schema into product detail pages.

### Feature 2: Smart Add-On Extras & Cross-Selling (`/Admin/BookingSystem/AddonExtras`)
* **Add-On Product Mapping:** Map optional accessory products or services to booking products.
* **Pricing & Billing Types:**
  * *Per Booking (Flat)* (e.g., Damage Waiver Insurance +$15).
  * *Per Person / Quantity* (e.g., Breakfast Buffet +$20/person).
  * *Per Day / Duration* (e.g., Child Safety Seat +$10/day).
* **Display Controls:** Define checkboxes, dropdowns, or radio button groups inside the booking widget.

### Feature 3: WhatsApp & SMS 2-Way Messenger (`/Admin/BookingSystem/SMSConfig`)
* **Gateway Providers:** Native support for Twilio, Meta WhatsApp Business API, or generic Webhooks.
* **Automated Trigger Templates:**
  * *Instant Pass:* Send WhatsApp message with QR Ticket Link upon order completion.
  * *Pre-Arrival Alert:* Send SMS 24 hours prior to appointment with a 1-click `"RESCHEDULE"` link.
  * *Waitlist Invite:* Send urgent WhatsApp alert when a full slot opens up.

### Feature 4: QR Code & Photo Inspection Scanner (`/Admin/BookingSystem/QRCodeConfig`)
* **QR Scanner & Pass Settings:**
  * `QRCodeSecretKey`: HMAC signing key used to generate tamper-proof encrypted QR codes.
  * `GeneratePassTypes`: Options for PDF Ticket, Web Pass (Mobile Account), and Apple Wallet (.pkpass).
  * `EnablePhotoInspection`: Enable mobile camera photo capture during pickup and return scans to protect merchants against damage disputes.

### Feature 5: Smart Slot Waitlist Engine (`/Admin/BookingSystem/WaitlistConfig`)
* **Waitlist Settings:** Max queue capacity per slot, 15-minute exclusive purchase hold window, auto-invite on cancellation.

### Feature 6: Dynamic Yield & Surge Pricing Engine (`/Admin/BookingSystem/PriceRules`)
* **Rule Types:**
  * *Surge Pricing:* Auto-increase rate by +15% when 80%+ capacity is reached.
  * *Last-Minute Flash Discount:* Apply 15% discount for slots unbooked 24h prior.
  * *Seasonal & Duration Tier:* High/low season rates, 7+ day discounts, and security deposits.

---

## 2. Entity Relationship Model & Database Schema

```mermaid
erDiagram
    Product ||--o| BookingProductConfig : "has 1 config"
    BookingProductConfig ||--o{ BookingAddonExtra : "offers extras"
    BookingProductConfig ||--o{ BookingResourceMapping : "maps to resources"
    BookingResource ||--o{ ResourceSchedule : "has working hours"
    BookingProductConfig ||--o{ BookingPriceRule : "has pricing rules"
    
    BookingProductConfig ||--o{ BookingWaitlistEntry : "collects waitlists"
    Customer ||--o{ BookingWaitlistEntry : "joins queue"
    
    Order ||--o{ OrderItem : "contains"
    OrderItem ||--o| BookingOrderItemDetails : "attaches booking metadata"
    BookingOrderItemDetails ||--o{ SelectedAddonItem : "includes extras"
    BookingOrderItemDetails ||--o| QRCodePass : "generates pass"
    QRCodePass ||--o{ ScanLog : "records scans & photos"
    
    BookingAddonExtra {
        int Id PK
        int BookingProductConfigId FK
        string ExtraName
        decimal Price
        int BillingType "PerBooking, PerDay, PerPerson"
        bool IsRequired
    }

    BookingWaitlistEntry {
        int Id PK
        int BookingProductConfigId FK
        int CustomerId FK
        DateTime RequestedStartDateTime
        string Status "Waiting, Notified, Claimed, Expired"
        DateTime OfferExpiresAt
        string UniqueReservationToken
    }
    
    QRCodePass {
        int Id PK
        int BookingOrderItemDetailsId FK
        string PassGuid
        string EncryptedSignature
        string PassStatus "Active, Used, Expired, Revoked"
    }

    ScanLog {
        int Id PK
        int QRCodePassId FK
        int ScannedByUserId FK
        DateTime ScannedAt
        string ActionPerformed "CheckIn, CheckOut, InspectionPickup, InspectionReturn"
        string CapturedPhotoUrlsJson
    }

    BookingOrderItemDetails {
        int Id PK
        int OrderItemId FK
        int ResourceId FK
        DateTime StartDateTime
        DateTime EndDateTime
        string BookingStatus "Confirmed, PickedUp, Returned, Cancelled"
    }
```

---

## 3. Master User Journeys

### Journey 1: Customer Rental Booking with Add-On Extras & WhatsApp Pass

```
[Product Page: E-Bike / Vehicle Rental]
       │
       ├── 1. Pick Start & End Dates (Live stock verification)
       ├── 2. Select Add-On Extras: [☑ Helmet +$5/day] [☑ Damage Waiver +$15]
       ├── 3. Dynamic Price Calculator updates total instantly
       │
       ▼
[Click 'Book Now'] ──> [Checkout]
                            │
                            ▼
[Instant WhatsApp Notification] ──> "Your E-Bike booking is confirmed! View your QR Pass: https://store.com/pass/xyz"
```

### Journey 2: Store Clerk Pre- & Post-Rental Photo Inspection Scan

```
[CUSTOMER ARRIVES AT DEPOT FOR PICKUP]
       │
       ├── Customer presents WhatsApp / Mobile QR Pass
       │
       ▼
[CLERK OPENS MOBILE WEB SCANNER] (`/Admin/BookingSystem/Scan`)
       │
       ├── Points phone camera at Customer QR Pass ➔ GREEN VALID SCAN ✅
       ├── Tap 'Pre-Rental Inspection' ➔ Camera opens ➔ Clerk snaps 3 photos of bike condition
       └── Tap 'Confirm Pickup' ➔ Status updates to 'PickedUp' in database (Photos attached to Order)
       │
[UPON ITEM RETURN]
       │
       └── Clerk scans QR code again ➔ Tap 'Post-Rental Inspection' ➔ Snap return photos ➔ Mark as 'Returned'
```

### Journey 3: Customer Smart Waitlist Flow

```
[Selected Slot FULL ❌] ──> Click 'Join Waitlist' Modal ──> Position #1 Assigned
                                                                 │
[Cancellation Occurs] <──────────────────────────────────────────┘
       │
       ├── Automated WhatsApp/SMS Alert sent to Position #1 with 15-min locked token link
       └── Customer clicks link ➔ Completes checkout before timer expires
```

---

## 4. MVP Implementation Roadmap & Deliverables

### 🚀 Phase 1: Core Engine & DB Schema
* Solution & Project Scaffold targeting nopCommerce 4.60 / 4.70 (.NET 7/8).
* EF Core Domain Entities: Config, AddonExtras, Resources, Schedules, PriceRules, Waitlist, QR Passes, ScanLogs, SMSLogs.
* Database Migration scripts & dependency injection setup (`INopStartup`).

### 🚀 Phase 2: Backend Management & Mobile Scanner App
* Backend configuration views for Products, Add-on Extras, Resources, Pricing Rules, WhatsApp API.
* **Mobile Web QR Scanner Interface (`/Admin/BookingSystem/Scan`):** Camera scanner with HMAC validation, photo inspection uploader, and status buttons.
* Admin Gantt-Chart Visual Calendar Matrix dashboard.

### 🚀 Phase 3: Frontend ViewComponents & Add-On Booking Widgets
* Theme-agnostic ASP.NET Core `ViewComponent` with Alpine.js frontend logic.
* Live AJAX availability date/time grid picker with inline Add-on Extras selector.
* Waitlist Modal Popup Widget & Customer Account QR Ticket Pass view.
* Google Local SEO `ReserveAction` JSON-LD schema generator.

### 🚀 Phase 4: Integrations & Automated Tasks
* Background `IScheduleTask` for Waitlist token expiration & iCal calendar sync.
* WhatsApp & SMS Gateway integration (Twilio / Meta API).
* Cross-theme validation & end-to-end user workflow testing.
