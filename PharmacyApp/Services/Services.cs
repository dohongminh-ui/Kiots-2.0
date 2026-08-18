using System.Collections.ObjectModel;
using PharmacyApp.Models;

namespace PharmacyApp.Services;

/// <summary>
/// Holds the current authenticated account for the process (RQ01, FR01/FR02).
/// A real deployment would resolve this via the auth service; here it is a
/// simple in-memory session used to drive RBAC-aware navigation and visibility.
/// </summary>
public static class SessionService
{
    public static Account? CurrentAccount { get; set; }
    public static Shift? CurrentShift { get; set; }
    public static bool IsAdmin => CurrentAccount?.Role == AppRole.Admin;

    public static void SignOut()
    {
        CurrentAccount = null;
        CurrentShift = null;
    }
}

/// <summary>
/// In-memory mock data ("frontend only" — no database / API calls). Seeded once
/// so every screen shares consistent demo data and can mutate it to show
/// interactive flows (nhập hàng, bán hàng, trả/hủy, kiểm kê, ...).
/// </summary>
public static class MockDataService
{
    public static ObservableCollection<Account> Accounts { get; } = new();
    public static ObservableCollection<Product> Products { get; } = new();
    public static ObservableCollection<InventoryLot> Lots { get; } = new();
    public static ObservableCollection<Shift> Shifts { get; } = new();
    public static ObservableCollection<SalesOrder> SalesOrders { get; } = new();
    public static ObservableCollection<ReturnOrder> ReturnOrders { get; } = new();
    public static ObservableCollection<DisposalOrder> DisposalOrders { get; } = new();
    public static ObservableCollection<CommissionRecord> CommissionRecords { get; } = new();
    public static ObservableCollection<AuditLogEntry> AuditLogs { get; } = new();
    public static ObservableCollection<AppNotification> Notifications { get; } = new();
    public static ObservableCollection<AllowedDevice> AllowedDevices { get; } = new();
    public static ObservableCollection<BackupRecord> Backups { get; } = new();

    private static bool _seeded;
    private static int _idSeq = 1000;
    public static int NextId() => _idSeq++;

    public static void EnsureSeeded()
    {
        if (_seeded) return;
        _seeded = true;

        Accounts.Add(new Account { Id = 1, Username = "admin", FullName = "Ngô Minh Quang", Role = AppRole.Admin });
        Accounts.Add(new Account { Id = 2, Username = "quan.pt", FullName = "Trần Thượng Vũ Lâm", Role = AppRole.Staff });
        Accounts.Add(new Account { Id = 3, Username = "minh.dh", FullName = "Đỗ Hồng Minh", Role = AppRole.Staff });

        var today = DateTime.Today;

        Product P(int id, string sku, string name, string cat, decimal cost, decimal price, bool comm, decimal rate, string baseUnit = "viên") 
        {
            var p = new Product
            {
                Id = id, Sku = sku, Name = name, Category = cat, BaseUnit = baseUnit,
                PurchasePrice = cost, SellingPrice = price, CommissionEnabled = comm, CommissionRatePercent = rate,
                Units = new List<ProductUnit>
                {
                    new() { Id = id * 10 + 1, UnitName = baseUnit, ConversionFactor = 1, IsBase = true },
                    new() { Id = id * 10 + 2, UnitName = baseUnit == "viên" ? "vỉ" : "hộp", ConversionFactor = baseUnit == "viên" ? 10 : 5 },
                }
            };
            Products.Add(p);
            return p;
        }

        P(1, "PARA500", "Paracetamol 500mg", "Giảm đau - Hạ sốt", 450, 800, true, 5);
        P(2, "AMOX500", "Amoxicillin 500mg", "Kháng sinh", 900, 1500, true, 7);
        P(3, "VITC1000", "Vitamin C 1000mg (sủi)", "Vitamin - TPCN", 2200, 3800, true, 10, "viên");
        P(4, "OMEP20", "Omeprazole 20mg", "Dạ dày", 700, 1300, false, 0);
        P(5, "CETI10", "Cetirizin 10mg", "Dị ứng", 500, 950, true, 6);
        P(6, "BETADINE", "Betadine sát khuẩn 90ml", "Vật tư y tế", 18000, 29000, false, 0, "chai");
        P(7, "OZ-DUNGDICH", "Oresol bù nước", "Tiêu hóa", 3500, 6000, true, 8, "gói");
        P(8, "PANADOL-EXTRA", "Panadol Extra", "Giảm đau - Hạ sốt", 1200, 2100, true, 5);

        void Lot(int id, int productId, string productName, string lotCode, int qty, int daysToExpire, decimal cost, LotStatus status)
        {
            Lots.Add(new InventoryLot
            {
                Id = id, ProductId = productId, ProductName = productName, LotCode = lotCode,
                Quantity = qty, ExpiryDate = today.AddDays(daysToExpire), ReceivedAt = today.AddDays(-30),
                PurchasePrice = cost, ReceivedQuantityBase = qty, ReceivedBy = "Đỗ Hồng Minh", Status = status
            });
        }

        Lot(1, 1, "Paracetamol 500mg", "LOT-PARA-01", 1200, 400, 450, LotStatus.AVAILABLE);
        Lot(2, 1, "Paracetamol 500mg", "LOT-PARA-02", 300, 25, 460, LotStatus.AVAILABLE);
        Lot(3, 2, "Amoxicillin 500mg", "LOT-AMOX-01", 600, 80, 900, LotStatus.AVAILABLE);
        Lot(4, 3, "Vitamin C 1000mg (sủi)", "LOT-VTC-01", 400, 150, 2200, LotStatus.AVAILABLE);
        Lot(5, 4, "Omeprazole 20mg", "LOT-OME-01", 500, 200, 700, LotStatus.AVAILABLE);
        Lot(6, 5, "Cetirizin 10mg", "LOT-CETI-01", 250, 10, 500, LotStatus.AVAILABLE);
        Lot(7, 6, "Betadine sát khuẩn 90ml", "LOT-BETA-01", 80, 300, 18000, LotStatus.AVAILABLE);
        Lot(8, 7, "Oresol bù nước", "LOT-ORS-01", 900, 60, 3500, LotStatus.AVAILABLE);
        Lot(9, 8, "Panadol Extra", "LOT-PANX-01", 700, 170, 1200, LotStatus.AVAILABLE);
        Lot(10, 2, "Amoxicillin 500mg", "LOT-AMOX-02", 150, -5, 900, LotStatus.EXPIRED);
        Lot(11, 1, "Paracetamol 500mg", "LOT-PARA-03", 500, 0, 455, LotStatus.PENDING_COST);

        foreach (var p in Products)
            p.TotalQuantityBase = Lots.Where(l => l.ProductId == p.Id && l.Status == LotStatus.AVAILABLE).Sum(l => l.Quantity);

        Shifts.Add(new Shift { Id = 1, StaffName = "Trần Thượng Vũ Lâm", ShiftDate = today, ShiftType = "Sáng", StartTime = today.AddHours(7), Status = ShiftStatus.OPEN, TotalSales = 2_450_000, OrderCount = 18 });
        Shifts.Add(new Shift { Id = 2, StaffName = "Đỗ Hồng Minh", ShiftDate = today.AddDays(-1), ShiftType = "Chiều", StartTime = today.AddDays(-1).AddHours(13), EndTime = today.AddDays(-1).AddHours(21), Status = ShiftStatus.CLOSED, TotalSales = 3_120_000, OrderCount = 27 });

        SalesOrders.Add(new SalesOrder
        {
            Id = 5001, StaffName = "Trần Thượng Vũ Lâm", ShiftLabel = "Sáng - " + today.ToShortDateString(), OrderTime = DateTime.Now.AddHours(-2), Status = SalesOrderStatus.PAID, TotalAmount = 62_000,
            Lines = new List<CartLine> { new() { ProductId = 1, ProductName = "Paracetamol 500mg", Unit = "viên", UnitConversionFactor = 1, Quantity = 20, UnitPrice = 800, CommissionEligible = true, AllocatedLotInfo = "FEFO → lô LOT-PARA-02" }, new() { ProductId = 7, ProductName = "Oresol bù nước", Unit = "gói", UnitConversionFactor = 1, Quantity = 8, UnitPrice = 6000, CommissionEligible = true, AllocatedLotInfo = "FEFO → lô LOT-ORS-01" } }
        });
        SalesOrders.Add(new SalesOrder
        {
            Id = 5002, StaffName = "Trần Thượng Vũ Lâm", ShiftLabel = "Sáng - " + today.ToShortDateString(), OrderTime = DateTime.Now.AddHours(-1), Status = SalesOrderStatus.PAID, TotalAmount = 145_000,
            Lines = new List<CartLine> { new() { ProductId = 3, ProductName = "Vitamin C 1000mg (sủi)", Unit = "viên", UnitConversionFactor = 1, Quantity = 20, UnitPrice = 3800, CommissionEligible = true, AllocatedLotInfo = "FEFO → lô LOT-VTC-01" }, new() { ProductId = 8, ProductName = "Panadol Extra", Unit = "viên", UnitConversionFactor = 1, Quantity = 33, UnitPrice = 2100, CommissionEligible = true, AllocatedLotInfo = "FEFO → lô LOT-PANX-01" } }
        });
        SalesOrders.Add(new SalesOrder
        {
            Id = 5003, StaffName = "Đỗ Hồng Minh", ShiftLabel = "Chiều - " + today.AddDays(-1).ToShortDateString(), OrderTime = DateTime.Now.AddDays(-1), Status = SalesOrderStatus.RETURNED, TotalAmount = 38_000, ReturnedAmount = 38_000,
            Lines = new List<CartLine> { new() { ProductId = 5, ProductName = "Cetirizin 10mg", Unit = "viên", UnitConversionFactor = 1, Quantity = 40, UnitPrice = 950, CommissionEligible = true, AllocatedLotInfo = "FEFO → lô LOT-CETI-01" } }
        });

        CommissionRecords.Add(new CommissionRecord { Id = 1, StaffName = "Trần Thượng Vũ Lâm", ProductName = "Paracetamol 500mg", CreatedAt = DateTime.Now.AddHours(-2), RatePercent = 5, CommissionAmount = 4000, Status = CommissionStatus.EARNED });
        CommissionRecords.Add(new CommissionRecord { Id = 2, StaffName = "Đỗ Hồng Minh", ProductName = "Vitamin C 1000mg (sủi)", CreatedAt = DateTime.Now.AddDays(-1), RatePercent = 10, CommissionAmount = 9500, Status = CommissionStatus.REVERSED, ReversedAmount = 9500 });

        AuditLogs.Add(new AuditLogEntry { Id = 1, AccountName = "Đỗ Hồng Minh", Action = "Tạo phiếu nhập", EntityType = "InventoryLot", EntityId = "LOT-PARA-03", CreatedAt = DateTime.Now.AddHours(-5), Details = "Nhập 500 viên, chờ Admin xác nhận giá" });
        AuditLogs.Add(new AuditLogEntry { Id = 2, AccountName = "Trần Thượng Vũ Lâm", Action = "Bán hàng", EntityType = "SalesOrder", EntityId = "5002", CreatedAt = DateTime.Now.AddHours(-1), Details = "Tổng tiền 145,000đ" });
        AuditLogs.Add(new AuditLogEntry { Id = 3, AccountName = "Đỗ Hồng Minh", Action = "Đăng nhập thiết bị lạ", EntityType = "Account", EntityId = "minh.dh", CreatedAt = DateTime.Now.AddDays(-2), Details = "Thiết bị chưa đăng ký — bị từ chối" });

        Notifications.Add(new AppNotification { Id = 1, Type = "Hạn sử dụng", Message = "3 lô hàng sắp hết hạn trong 30 ngày tới.", CreatedAt = DateTime.Now.AddMinutes(-30) });
        Notifications.Add(new AppNotification { Id = 2, Type = "Đăng nhập", Message = "Phát hiện đăng nhập từ thiết bị lạ — tài khoản minh.dh đã bị tạm khóa.", CreatedAt = DateTime.Now.AddHours(-3) });
        Notifications.Add(new AppNotification { Id = 3, Type = "Nhập hàng", Message = "Staff Đỗ Hồng Minh vừa tạo phiếu nhập LOT-PARA-03, chờ xác nhận giá.", CreatedAt = DateTime.Now.AddHours(-5) });

        AllowedDevices.Add(new AllowedDevice { Id = 1, AccountName = "quan.pt", DeviceFingerprint = "PC-QUAY-01", DeviceLabel = "Máy quầy thu ngân 1", RegisteredAt = today.AddMonths(-2) });
        AllowedDevices.Add(new AllowedDevice { Id = 2, AccountName = "minh.dh", DeviceFingerprint = "PC-KHO-02", DeviceLabel = "Máy kho", RegisteredAt = today.AddMonths(-2) });

        Backups.Add(new BackupRecord { Id = 1, CreatedAt = DateTime.Now.AddDays(-1), BackupType = "Tự động (hàng ngày)", FileReference = "backup_2026_08_14.bak", Checksum = "a91f...c02", Status = "OK", VerifiedAt = DateTime.Now.AddDays(-1).AddMinutes(5), CreatedBy = "System Scheduler" });
        Backups.Add(new BackupRecord { Id = 2, CreatedAt = DateTime.Now.AddDays(-2), BackupType = "Tự động (hàng ngày)", FileReference = "backup_2026_08_13.bak", Checksum = "77bd...e14", Status = "OK", VerifiedAt = DateTime.Now.AddDays(-2).AddMinutes(4), CreatedBy = "System Scheduler" });
        Backups.Add(new BackupRecord { Id = 3, CreatedAt = DateTime.Now.AddDays(-3), BackupType = "Thủ công", FileReference = "backup_manual_2026_08_12.bak", Checksum = "1cde...9a0", Status = "Chưa kiểm tra", VerifiedAt = null, CreatedBy = "Ngô Minh Quang" });
    }
}
