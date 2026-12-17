# Electrical Maintenance Management System (EMMS)

Backend Web API built with ASP.NET Core, Entity Framework Core (Code First), SQL Server, and ASP.NET Core Identity with JWT for ElectroCare Services.

## Billing Formula & Worked Example

- **Line item total:** `Quantity * UnitPrice`
- **Material total:** Sum of all invoice item totals (`MaterialTotal`)
- **Tax amount:** Calculated on the server using the tax rate configured in `appsettings.json` (never sent by the client)
- **Total amount:** `MaterialTotal + LabourCharge + TaxAmount`

**Worked Example (10% tax rate):**
- Item 1: `MCB Switch`, Quantity `2`, UnitPrice `250` -> `500`
- Item 2: `Copper Wire Roll`, Quantity `1`, UnitPrice `1200` -> `1200`
- `MaterialTotal` = `500 + 1200` = `1700`
- `LabourCharge` = `400`
- Subtotal before tax = `1700 + 400` = `2100`
- `TaxAmount` (10%) = `210`
- `TotalAmount` = `2100 + 210` = `2310`

## Scheduling & Assignment Rules

- **Time clash window:** Two visits for the same electrician clash if their scheduled visit times fall within a **1-hour** window of each other (so the API rejects overlapping/back-to-back assignments inside that 1-hour slot).
- **Concurrent assignments:** If two admins try to assign the same electrician at the same time, database checks/constraints and service-layer validation ensure only one valid assignment succeeds while the conflicting one is rejected.
- **Specialization mismatch:** A mismatched specialization will be rejected (or clearly flagged/handled consistently in the service layer—keep this aligned with your code).

## Database & Enum Decisions

- **Enum storage:** Store enums as strings in the database (`HasConversion<string>()`) so values like `Pending`, `InProgress`, or `Emergency` are readable in SQL Server and API responses.
- **Delete & data retention:** Use soft flags (`IsActive`) where records should be deactivated rather than wiped (such as electricians and maintenance schedules), and prevent invalid deletion/duplicate creation via EF Core rules and service checks.
- **Secrets & configuration:** Connection strings, JWT settings, and tax percentages live in configuration; no real passwords, keys, or secrets are committed to Git.