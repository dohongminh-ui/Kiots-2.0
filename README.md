# Pharmacy Internal Inventory & Sales Management — WPF Frontend

Rebuild of a KiotViet-style pharmacy management app as a **frontend-only WPF (.NET 8, XAML)
desktop application**, based on the attached SRS v1.2 (`SRS_Phamaceutical_Inventory_Desktop_App_v1_2`).

This is UI + interaction logic only. There is **no database and no backend service** —
all data lives in an in-memory mock store (`Services/Services.cs`) so every screen is
fully interactive and demonstrates the acceptance criteria from the SRS without wiring
to real persistence. Wire it to a real database/API layer later by replacing
`MockDataService` with actual repository/service calls; the views and models are already
shaped after the SRS's table design (section 3.2/3.3), so the swap is mostly mechanical.

## How to open / run

1. Requires **Visual Studio 2022 (17.8+)** or `dotnet` **8 SDK with the WPF/Windows Desktop
   workload**, on **Windows** (WPF does not run/build on macOS or Linux).
2. Open `PharmacyApp.sln`, or run from a terminal:
   ```
   cd PharmacyApp
   dotnet run
   ```
3. Login screen appears first. Demo accounts (any password):
   - `admin` — Quản trị viên (Admin)
   - `quan.pt` or `minh.dh` — Nhân viên (Staff)

   Tick "Mô phỏng đăng nhập từ thiết bị chưa đăng ký" to see the unknown-device rejection
   flow (RQ02/RQ03). 3 failed logins for the same username triggers a temporary lockout
   (FR33), which Admin can clear from **Thiết bị đăng nhập → Mở khóa tài khoản**.

## Project layout

```
PharmacyApp/
  App.xaml(.cs)              Application entry point (StartupUri = LoginView)
  MainWindow.xaml(.cs)        Shell: RBAC-aware sidebar nav + header + content host
  Common/Mvvm.cs              Minimal ObservableObject / RelayCommand (no NuGet deps)
  Models/Models.cs            Account, Product, InventoryLot, SalesOrder, Shift,
                               CommissionRule/Record, ReturnOrder, DisposalOrder,
                               StocktakeLine, AuditLogEntry, Notification,
                               AllowedDevice, BackupRecord — mirrors SRS §3.2/3.3
  Services/Services.cs        SessionService (current user/shift) +
                               MockDataService (seeded in-memory store)
  Converters/Converters.cs    Currency, status badges, expiry buckets, RBAC visibility
  Resources/Theme.xaml        Colors, typography, control styles (KiotViet-inspired)
  Views/                      One UserControl per screen (see traceability below)
```

## Screen ↔ SRS requirement traceability

| View | SRS reference |
|---|---|
| `LoginView` | RQ01–RQ03, FR33, UC-01 — login, lockout after N failed attempts, unknown-device rejection |
| `AdminDashboardView` | RQ24, FR14/FR15 — inventory value, revenue, profit, commission, expiry, recent activity |
| `EmployeeManagementView` | RQ01/FR01 — Admin creates/edits/deactivates/deletes Admin & Staff accounts, sets base salary, locks/unlocks |
| `SalesView` (POS) | RQ08, FR06/FR21/FR22 — FEFO allocation, stock validation, shift attribution, editable quantity, today's order list + itemized receipt |
| `ProductManagementView` | RQ06/RQ07, BR01/BR12 — full CRUD (search, add, edit, soft-deactivate); Admin-only purchase price |
| `PurchaseOrderView` | RQ04/RQ05, FR05, UC-03 — Staff creates PENDING_COST lot, Admin confirms cost or rejects/cancels it |
| `InventoryLotsView` | RQ07, BR15, FR07/FR21 — lot-level stock; cost/value hidden from Staff |
| `ExpiryAlertView` | RQ22/RQ23, FR08, UC-06 — 1/3/6-month expiry buckets |
| `StocktakeView` | RQ13/RQ14, FR13 — actual count entry, auto diff, Admin-only confirm |
| `ReturnView` | RQ09–RQ11, FR11/FR24/FR25, BR16/BR17 — original-order-only returns, stock/commission reversal |
| `DisposalView` | RQ12, FR31, BR23 — request/approve/reject/cancel workflow; stock only deducted on Admin approval |
| `CommissionConfigView` | RQ15, FR09 — per-product commission flag + rate, searchable |
| `PayrollView` | RQ16/RQ17, FR15/FR30, BR11 — monthly salary (editable) + net commission, archive-before-reset |
| `ShiftView` | RQ18/RQ19, FR26/FR34, BR18 — open/close own shift (Staff); full CRUD + status override (Admin) |
| `ReportsView` | RQ24/RQ25, FR14/FR19 — consolidated report + optional Excel export stub |
| `AuditLogView` | RQ20/RQ21, FR16/FR18/FR32 — activity log + notifications |
| `DeviceManagementView` | RQ02/RQ03, FR17, BR19 — allowed devices, account unlock |
| `BackupView` | RQ26, FR27, BR20 — backup history, manual backup, restore (audited) |
| `OrderReceiptWindow` | Supporting popup — itemized receipt shown after checkout and reusable from order history |

## Notable UI/RBAC behaviors implemented

- **Admin-only pricing (BR01/BR12/NFR03/NFR11):** purchase price and stock value columns
  are physically removed from grids for Staff sessions (not just hidden via style), and
  the product edit panel disables cost/commission fields for Staff.
- **No negative stock (BR14) / FEFO (BR13):** the POS screen re-validates available
  quantity before allowing an add-to-cart, quantity edit, or checkout, and shows which
  lot(s) would be consumed first by expiry date.
- **Shift boundary (BR18):** Staff must open a shift before selling; the sidebar shows a
  live shift badge, and closing a shift stops further attribution. Admin can override
  (force open/close) any shift from `ShiftView`, always with an audit entry.
- **Return anti-fraud (BR16):** returns require selecting a real PAID order; quantity is
  bounded by what was actually sold, and an "over policy limit" case routes to
  Admin-approval instead of silently completing.
- **Disposal is a request/decide workflow, not an instant action:** creating a disposal
  request does not touch stock; only Admin approval deducts it, matching BR23's "no
  revenue/commission impact" while adding real accept/reject/cancel controls.
- **Audit trail (NFR05/NFR15):** every mutating action (login, purchase, sale, return,
  disposal decision, stocktake confirm, product/account CRUD, device add/remove,
  backup/restore, commission config, shift override) writes an `AuditLogEntry` visible
  in **Nhật ký hoạt động**.

## Changelog (QA-driven fixes)

- Fixed textboxes visually collapsing/clipping their own text in dense layouts by giving
  the base `TextBox` style a `MinHeight`.
- Fixed the Return screen showing no line items for an order — the seeded demo orders
  never populated `SalesOrder.Lines`; they now do, and the UI also shows an explicit
  "no line items" message instead of a silent blank list if it ever happens again.
- Added `EmployeeManagementView` — full CRUD for Admin/Staff accounts (previously
  missing entirely): create, edit role/salary/active/locked state, delete, search.
- Added search + full CRUD (add / edit / soft-deactivate) to `ProductManagementView`.
- Added a "Hủy phiếu" (cancel) action next to "Xác nhận giá" for lots still pending cost
  confirmation in `PurchaseOrderView`.
- Reworked `DisposalView` into a request/approve/reject/cancel workflow instead of
  "create only."
- Made base salary editable per staff member in `PayrollView`, tied back to the real
  `Account` record.
- Added Admin CRUD (create/edit/status-override/delete) to `ShiftView`, on top of the
  existing Staff open/close-own-shift flow.
- POS: quantity can now be typed directly instead of only +/-, and every checkout opens
  an itemized receipt (`OrderReceiptWindow`); a new "Đơn hàng hôm nay" list lets you
  reopen the receipt for any order from today instead of only seeing aggregated totals.

## Known simplifications (frontend-only, no backend)

- All data resets when the app restarts (in-memory only).
- "Xuất Excel" and "Khôi phục backup" show confirmation dialogs and write audit entries,
  but don't perform real I/O — these are backend-dependent per the SRS's own open items
  (§5.5 "Các điểm cần xác nhận trước UAT").
- Stock restore on return/stocktake adjustment applies to the most-recently-received
  available lot for traceability in the demo; a real implementation should track exact
  lot references per `SalesOrderDetail.lot_id` as specified in the SRS unit/lot model.
