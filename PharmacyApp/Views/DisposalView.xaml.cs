using System.Windows;
using System.Windows.Controls;
using PharmacyApp.Models;
using PharmacyApp.Services;

namespace PharmacyApp.Views;

/// <summary>
/// Disposal now follows a request/decide workflow: creating a request does NOT touch stock;
/// only an Admin "Duyệt" (approve) deducts the lot quantity. "Từ chối" and "Hủy phiếu" both
/// leave stock untouched — the difference is only that a rejection keeps the historical record
/// (decided, visible) while cancelling removes the request entirely. This directly answers the
/// feedback that disposal previously only supported "create" with no accept/cancel actions.
/// </summary>
public partial class DisposalView : UserControl
{
    public DisposalView()
    {
        InitializeComponent();
        Loaded += (_, _) => Initialize();
    }

    private void Initialize()
    {
        if (!SessionService.IsAdmin) DisposalGrid.Columns.Remove(DisposalActionColumn);
        RefreshLotCombo();
        RefreshGrid();
    }

    private void RefreshLotCombo()
    {
        LotCombo.ItemsSource = MockDataService.Lots.Where(l => l.Status == LotStatus.AVAILABLE || l.Status == LotStatus.EXPIRED).OrderBy(l => l.ExpiryDate).ToList();
    }

    private void RefreshGrid()
    {
        DisposalGrid.ItemsSource = MockDataService.DisposalOrders.OrderByDescending(d => d.CreatedAt).ToList();
    }

    private void CreateDisposal_Click(object sender, RoutedEventArgs e)
    {
        HideError();
        if (LotCombo.SelectedItem is not InventoryLot lot)
        {
            ShowError("Vui lòng chọn lô hàng cần hủy.");
            return;
        }
        if (!int.TryParse(QuantityBox.Text, out var qty) || qty <= 0)
        {
            ShowError("Số lượng hủy phải là số nguyên dương.");
            return;
        }
        if (qty > lot.Quantity)
        {
            ShowError($"Số lượng hủy ({qty}) vượt quá số lượng còn lại trong lô ({lot.Quantity}).");
            return;
        }
        if (string.IsNullOrWhiteSpace(ReasonBox.Text))
        {
            ShowError("Lý do hủy hàng là bắt buộc.");
            return;
        }

        // Stock is NOT deducted yet — only on Admin approval (see Approve_Click).
        var disposal = new DisposalOrder
        {
            Id = MockDataService.NextId(),
            LotId = lot.Id,
            ProductName = lot.ProductName,
            LotCode = lot.LotCode,
            Quantity = qty,
            Reason = ReasonBox.Text.Trim(),
            CreatedBy = SessionService.CurrentAccount!.FullName,
            CreatedAt = DateTime.Now,
            Status = DisposalStatus.PENDING
        };
        MockDataService.DisposalOrders.Insert(0, disposal);

        MockDataService.AuditLogs.Insert(0, new AuditLogEntry
        {
            Id = MockDataService.NextId(),
            AccountName = SessionService.CurrentAccount!.FullName,
            Action = "Tạo phiếu hủy hàng",
            EntityType = "DisposalOrder",
            EntityId = lot.LotCode,
            CreatedAt = DateTime.Now,
            Details = $"{lot.ProductName} — SL {qty}, lý do: {disposal.Reason}. Đang chờ Admin duyệt."
        });

        if (!SessionService.IsAdmin)
        {
            MockDataService.Notifications.Insert(0, new AppNotification
            {
                Id = MockDataService.NextId(),
                Type = "Hủy hàng",
                Message = $"Staff {SessionService.CurrentAccount!.FullName} tạo phiếu hủy {lot.LotCode}, chờ duyệt.",
                CreatedAt = DateTime.Now
            });
        }

        QuantityBox.Clear();
        ReasonBox.Clear();
        RefreshGrid();
        MessageBox.Show("Đã tạo phiếu hủy hàng — đang chờ Admin duyệt.", "Thành công", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private void Approve_Click(object sender, RoutedEventArgs e)
    {
        if (!SessionService.IsAdmin) return;
        if (sender is not FrameworkElement fe || fe.Tag is not DisposalOrder disposal) return;

        var lot = MockDataService.Lots.FirstOrDefault(l => l.Id == disposal.LotId);
        if (lot == null || lot.Quantity < disposal.Quantity)
        {
            MessageBox.Show("Không thể duyệt: lô hàng không còn đủ số lượng (có thể đã thay đổi từ khi tạo phiếu).", "Không thể duyệt", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        lot.Quantity -= disposal.Quantity;
        if (lot.Quantity == 0) lot.Status = LotStatus.QUARANTINED;
        var product = MockDataService.Products.FirstOrDefault(p => p.Id == lot.ProductId);
        if (product != null) product.TotalQuantityBase = Math.Max(0, product.TotalQuantityBase - disposal.Quantity);

        disposal.Status = DisposalStatus.APPROVED;
        disposal.DecidedBy = SessionService.CurrentAccount!.FullName;
        disposal.DecidedAt = DateTime.Now;

        MockDataService.AuditLogs.Insert(0, new AuditLogEntry
        {
            Id = MockDataService.NextId(),
            AccountName = SessionService.CurrentAccount!.FullName,
            Action = "Duyệt phiếu hủy hàng",
            EntityType = "DisposalOrder",
            EntityId = disposal.LotCode,
            CreatedAt = DateTime.Now,
            Details = $"{disposal.ProductName} — SL {disposal.Quantity} đã được trừ khỏi tồn kho. Không ảnh hưởng doanh thu/hoa hồng (BR23)."
        });

        RefreshGrid();
        RefreshLotCombo();
    }

    private void Reject_Click(object sender, RoutedEventArgs e)
    {
        if (!SessionService.IsAdmin) return;
        if (sender is not FrameworkElement fe || fe.Tag is not DisposalOrder disposal) return;

        disposal.Status = DisposalStatus.REJECTED;
        disposal.DecidedBy = SessionService.CurrentAccount!.FullName;
        disposal.DecidedAt = DateTime.Now;

        MockDataService.AuditLogs.Insert(0, new AuditLogEntry
        {
            Id = MockDataService.NextId(),
            AccountName = SessionService.CurrentAccount!.FullName,
            Action = "Từ chối phiếu hủy hàng",
            EntityType = "DisposalOrder",
            EntityId = disposal.LotCode,
            CreatedAt = DateTime.Now,
            Details = $"{disposal.ProductName} — SL {disposal.Quantity} — phiếu bị từ chối, tồn kho không đổi."
        });

        RefreshGrid();
    }

    private void CancelRequest_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement fe || fe.Tag is not DisposalOrder disposal) return;

        var result = MessageBox.Show($"Hủy phiếu hủy hàng cho '{disposal.ProductName}'? Phiếu sẽ bị xóa khỏi danh sách.", "Xác nhận hủy phiếu", MessageBoxButton.YesNo, MessageBoxImage.Warning);
        if (result != MessageBoxResult.Yes) return;

        MockDataService.DisposalOrders.Remove(disposal);

        MockDataService.AuditLogs.Insert(0, new AuditLogEntry
        {
            Id = MockDataService.NextId(),
            AccountName = SessionService.CurrentAccount!.FullName,
            Action = "Hủy phiếu hủy hàng (rút yêu cầu)",
            EntityType = "DisposalOrder",
            EntityId = disposal.LotCode,
            CreatedAt = DateTime.Now,
            Details = $"{disposal.ProductName} — SL {disposal.Quantity} — yêu cầu hủy hàng bị rút lại trước khi duyệt."
        });

        RefreshGrid();
    }

    private void ShowError(string message)
    {
        DisposalErrorText.Text = message;
        DisposalError.Visibility = Visibility.Visible;
    }

    private void HideError() => DisposalError.Visibility = Visibility.Collapsed;
}
