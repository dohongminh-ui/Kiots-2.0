using PharmacyApp.Common;

namespace PharmacyApp.Models;

public enum AppRole { Admin, Staff }

public enum LotStatus { PENDING_COST, AVAILABLE, EXPIRED, QUARANTINED }
public enum SalesOrderStatus { PENDING, PAID, CANCELLED, RETURNED }
public enum ShiftStatus { OPEN, CLOSED }
public enum ReturnStatus { PENDING, APPROVED, COMPLETED, REJECTED }
public enum StocktakeStatus { DRAFT, CONFIRMED }
public enum CommissionStatus { EARNED, REVERSED }
public enum ExpiryBucket { Ok, SixMonths, ThreeMonths, OneMonth, Expired }
public enum DisposalStatus { PENDING, APPROVED, REJECTED }

/// <summary>Bảng Account — RQ01/RQ02/RQ03, FR01/FR02/FR17.</summary>
public class Account : ObservableObject
{
    public int Id { get; set; }
    public string Username { get; set; } = "";
    public string FullName { get; set; } = "";
    public AppRole Role { get; set; }
    private bool _isLocked;
    public bool IsLocked { get => _isLocked; set => SetField(ref _isLocked, value); }
    private bool _active = true;
    public bool Active { get => _active; set => SetField(ref _active, value); }
    private decimal _baseSalary = 6_000_000m;
    public decimal BaseSalary { get => _baseSalary; set => SetField(ref _baseSalary, value); }
    public string AvatarInitial => string.IsNullOrWhiteSpace(FullName) ? "?" : FullName.Trim()[0].ToString().ToUpper();
}

/// <summary>Bảng ProductUnit — FR23, BR21.</summary>
public class ProductUnit
{
    public int Id { get; set; }
    public string UnitName { get; set; } = "";
    public int ConversionFactor { get; set; } = 1; // số đơn vị cơ sở / 1 đơn vị này
    public bool IsBase { get; set; }
}

/// <summary>Bảng Product — FR03/FR23; purchase_price chỉ hiển thị cho Admin (BR01).</summary>
public class Product : ObservableObject
{
    public int Id { get; set; }
    public string Sku { get; set; } = "";
    public string Name { get; set; } = "";
    public string Category { get; set; } = "";
    public string BaseUnit { get; set; } = "viên";
    public decimal PurchasePrice { get; set; }   // Admin-only (BR01)
    public decimal SellingPrice { get; set; }
    public bool Active { get; set; } = true;
    public bool CommissionEnabled { get; set; }
    public decimal CommissionRatePercent { get; set; }
    public List<ProductUnit> Units { get; set; } = new();
    public int TotalQuantityBase { get; set; } // tổng tồn quy đổi (tính từ các lot)
}

/// <summary>Bảng InventoryLot — FR07/FR21, BR13/BR14. purchase_price Admin-only.</summary>
public class InventoryLot : ObservableObject
{
    public int Id { get; set; }
    public int ProductId { get; set; }
    public string ProductName { get; set; } = "";
    public string LotCode { get; set; } = "";
    public int Quantity { get; set; }
    public DateTime ExpiryDate { get; set; }
    public DateTime ReceivedAt { get; set; }
    public decimal PurchasePrice { get; set; } // Admin-only
    public int ReceivedQuantityBase { get; set; }
    public string ReceivedBy { get; set; } = "";
    private LotStatus _status;
    public LotStatus Status { get => _status; set => SetField(ref _status, value); }

    public int DaysToExpiry => (ExpiryDate.Date - DateTime.Today).Days;
    public decimal LotValue => Quantity * PurchasePrice;

    public ExpiryBucket Bucket
    {
        get
        {
            var d = DaysToExpiry;
            if (d < 0) return ExpiryBucket.Expired;
            if (d <= 30) return ExpiryBucket.OneMonth;
            if (d <= 90) return ExpiryBucket.ThreeMonths;
            if (d <= 180) return ExpiryBucket.SixMonths;
            return ExpiryBucket.Ok;
        }
    }
}

/// <summary>Bảng Shift — FR26/FR34.</summary>
public class Shift : ObservableObject
{
    public int Id { get; set; }
    public string StaffName { get; set; } = "";
    public DateTime ShiftDate { get; set; }
    public string ShiftType { get; set; } = "Sáng"; // Sáng/Chiều
    public DateTime StartTime { get; set; }
    public DateTime? EndTime { get; set; }
    private ShiftStatus _status = ShiftStatus.OPEN;
    public ShiftStatus Status { get => _status; set => SetField(ref _status, value); }
    public decimal TotalSales { get; set; }
    public int OrderCount { get; set; }
}

/// <summary>Giỏ hàng dòng bán (view-model cho màn hình bán hàng, chưa post).</summary>
public class CartLine : ObservableObject
{
    public int ProductId { get; set; }
    public string ProductName { get; set; } = "";
    public string Unit { get; set; } = "";
    public int UnitConversionFactor { get; set; } = 1;
    private int _quantity = 1;
    public int Quantity { get => _quantity; set { SetField(ref _quantity, value); OnPropertyChanged(nameof(LineTotal)); OnPropertyChanged(nameof(QuantityBase)); } }
    public decimal UnitPrice { get; set; }
    public int QuantityBase => Quantity * UnitConversionFactor;
    public decimal LineTotal => Quantity * UnitPrice;
    private string _allocatedLotInfo = "";
    public string AllocatedLotInfo { get => _allocatedLotInfo; set => SetField(ref _allocatedLotInfo, value); } // hiển thị lot được chọn theo FEFO
    public bool CommissionEligible { get; set; }
}

/// <summary>Bảng SalesOrder + SalesOrderDetail gộp cho hiển thị lịch sử bán.</summary>
public class SalesOrder : ObservableObject
{
    public int Id { get; set; }
    public string StaffName { get; set; } = "";
    public string ShiftLabel { get; set; } = "";
    public DateTime OrderTime { get; set; }
    private SalesOrderStatus _status;
    public SalesOrderStatus Status { get => _status; set => SetField(ref _status, value); }
    public decimal TotalAmount { get; set; }
    public List<CartLine> Lines { get; set; } = new();
    public decimal ReturnedAmount { get; set; }
}

/// <summary>Bảng ReturnOrder — FR11/FR24/FR25.</summary>
public class ReturnOrder : ObservableObject
{
    public int Id { get; set; }
    public int OrderId { get; set; }
    public string StaffName { get; set; } = "";
    public DateTime ReturnTime { get; set; }
    public decimal TotalReturnAmount { get; set; }
    public ReturnStatus Status { get; set; }
    public string Reason { get; set; } = "";
    public bool RequiresAdminApproval { get; set; }
    public string? ApprovedBy { get; set; }
}

/// <summary>Phiếu hủy hàng — FR31, BR23.</summary>
public class DisposalOrder : ObservableObject
{
    public int Id { get; set; }
    public int LotId { get; set; }
    public string ProductName { get; set; } = "";
    public string LotCode { get; set; } = "";
    public int Quantity { get; set; }
    public string Reason { get; set; } = "";
    public string CreatedBy { get; set; } = "";
    public DateTime CreatedAt { get; set; }
    private DisposalStatus _status = DisposalStatus.PENDING;
    public DisposalStatus Status { get => _status; set { SetField(ref _status, value); OnPropertyChanged(nameof(IsPending)); } }
    public bool IsPending => Status == DisposalStatus.PENDING;
    public string? DecidedBy { get; set; }
    public DateTime? DecidedAt { get; set; }
}

/// <summary>Bảng Stocktake / StocktakeDetail — FR13, RQ13/RQ14.</summary>
public class StocktakeLine : ObservableObject
{
    public int ProductId { get; set; }
    public string ProductName { get; set; } = "";
    public string Unit { get; set; } = "";
    public int SystemQuantity { get; set; }
    private int _actualQuantity;
    public int ActualQuantity
    {
        get => _actualQuantity;
        set { SetField(ref _actualQuantity, value); OnPropertyChanged(nameof(Difference)); OnPropertyChanged(nameof(HasDifference)); }
    }
    public int Difference => ActualQuantity - SystemQuantity;
    public bool HasDifference => Difference != 0;
}

/// <summary>Bảng CommissionRecord — FR10/FR25.</summary>
public class CommissionRecord
{
    public int Id { get; set; }
    public string StaffName { get; set; } = "";
    public string ProductName { get; set; } = "";
    public DateTime CreatedAt { get; set; }
    public decimal RatePercent { get; set; }
    public decimal CommissionAmount { get; set; }
    public CommissionStatus Status { get; set; }
    public decimal ReversedAmount { get; set; }
}

/// <summary>Bảng AuditLog — FR16, NFR05/NFR15.</summary>
public class AuditLogEntry
{
    public int Id { get; set; }
    public string AccountName { get; set; } = "";
    public string Action { get; set; } = "";
    public string EntityType { get; set; } = "";
    public string? EntityId { get; set; }
    public DateTime CreatedAt { get; set; }
    public string Details { get; set; } = "";
}

/// <summary>Bảng Notification — FR18/FR32.</summary>
public class AppNotification : ObservableObject
{
    public int Id { get; set; }
    public string Type { get; set; } = "";
    public string Message { get; set; } = "";
    public DateTime CreatedAt { get; set; }
    private bool _isRead;
    public bool IsRead { get => _isRead; set => SetField(ref _isRead, value); }
}

/// <summary>Bảng AllowedDevice — RQ02/RQ03, FR17, BR19.</summary>
public class AllowedDevice : ObservableObject
{
    public int Id { get; set; }
    public string AccountName { get; set; } = "";
    public string DeviceFingerprint { get; set; } = "";
    public string DeviceLabel { get; set; } = "";
    private bool _active = true;
    public bool Active { get => _active; set => SetField(ref _active, value); }
    public DateTime RegisteredAt { get; set; }
}

/// <summary>Bảng BackupRecord — FR27, BR20.</summary>
public class BackupRecord
{
    public int Id { get; set; }
    public DateTime CreatedAt { get; set; }
    public string BackupType { get; set; } = "";
    public string FileReference { get; set; } = "";
    public string Checksum { get; set; } = "";
    public string Status { get; set; } = "";
    public DateTime? VerifiedAt { get; set; }
    public string CreatedBy { get; set; } = "";
}
