using System.Windows;
using System.Windows.Controls;
using PharmacyApp.Models;
using PharmacyApp.Services;

namespace PharmacyApp.Views;

public partial class PurchaseOrderView : UserControl
{
    private InventoryLot? _lotPendingConfirmation;

    public PurchaseOrderView()
    {
        InitializeComponent();
        Loaded += (_, _) => Initialize();
    }

    private void Initialize()
    {
        ProductCombo.ItemsSource = MockDataService.Products;
        AdminCostPanel.Visibility = SessionService.IsAdmin ? Visibility.Visible : Visibility.Collapsed;
        if (!SessionService.IsAdmin) PendingGrid.Columns.Remove(ConfirmActionColumn);
        RefreshGrids();
    }

    private void RefreshGrids()
    {
        PendingGrid.ItemsSource = MockDataService.Lots.Where(l => l.Status == LotStatus.PENDING_COST).OrderByDescending(l => l.ReceivedAt).ToList();
        HistoryGrid.ItemsSource = MockDataService.Lots.OrderByDescending(l => l.ReceivedAt).Take(15).ToList();
    }

    private void SavePurchase_Click(object sender, RoutedEventArgs e)
    {
        HideError();
        if (ProductCombo.SelectedItem is not Product product)
        {
            ShowError("Vui lòng chọn sản phẩm.");
            return;
        }
        if (!int.TryParse(QuantityBox.Text, out var qty) || qty <= 0)
        {
            ShowError("Số lượng phải là số nguyên dương (không được lưu phiếu nếu số lượng <= 0).");
            return;
        }
        if (ExpiryPicker.SelectedDate is null)
        {
            ShowError("Hạn sử dụng là bắt buộc — không cho lưu phiếu nếu thiếu HSD (RQ04).");
            return;
        }

        decimal? adminCost = null;
        if (SessionService.IsAdmin && !string.IsNullOrWhiteSpace(AdminCostBox.Text))
        {
            if (!decimal.TryParse(AdminCostBox.Text, out var cost) || cost < 0)
            {
                ShowError("Giá nhập không hợp lệ.");
                return;
            }
            adminCost = cost;
        }

        var lot = new InventoryLot
        {
            Id = MockDataService.NextId(),
            ProductId = product.Id,
            ProductName = product.Name,
            LotCode = string.IsNullOrWhiteSpace(LotCodeBox.Text) ? $"LOT-{product.Sku}-{DateTime.Now:HHmmss}" : LotCodeBox.Text.Trim(),
            Quantity = qty,
            ExpiryDate = ExpiryPicker.SelectedDate.Value,
            ReceivedAt = DateTime.Now,
            ReceivedQuantityBase = qty,
            ReceivedBy = SessionService.CurrentAccount!.FullName,
            PurchasePrice = adminCost ?? 0,
            Status = adminCost.HasValue ? LotStatus.AVAILABLE : LotStatus.PENDING_COST
        };
        MockDataService.Lots.Insert(0, lot);
        if (lot.Status == LotStatus.AVAILABLE)
        {
            product.TotalQuantityBase += qty;
        }

        MockDataService.AuditLogs.Insert(0, new AuditLogEntry
        {
            Id = MockDataService.NextId(),
            AccountName = SessionService.CurrentAccount!.FullName,
            Action = "Tạo phiếu nhập",
            EntityType = "InventoryLot",
            EntityId = lot.LotCode,
            CreatedAt = DateTime.Now,
            Details = $"{product.Name} — SL {qty}, HSD {lot.ExpiryDate:dd/MM/yyyy}" + (adminCost.HasValue ? $", giá nhập {adminCost:#,##0}đ (đã xác nhận)" : ", chờ Admin xác nhận giá")
        });

        if (!SessionService.IsAdmin)
        {
            MockDataService.Notifications.Insert(0, new AppNotification
            {
                Id = MockDataService.NextId(),
                Type = "Nhập hàng",
                Message = $"Staff {SessionService.CurrentAccount!.FullName} tạo phiếu nhập {lot.LotCode}, chờ xác nhận giá.",
                CreatedAt = DateTime.Now
            });
        }

        QuantityBox.Clear();
        LotCodeBox.Clear();
        ExpiryPicker.SelectedDate = null;
        AdminCostBox.Clear();
        RefreshGrids();
        MessageBox.Show(lot.Status == LotStatus.AVAILABLE
            ? "Đã tạo và xác nhận phiếu nhập — tồn kho đã tăng."
            : "Đã tạo phiếu nhập — đang chờ Admin xác nhận giá.", "Thành công", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private void SelectLotForConfirm_Click(object sender, RoutedEventArgs e)
    {
        if (!SessionService.IsAdmin)
        {
            MessageBox.Show("Chỉ Admin mới có quyền xác nhận giá nhập (BR01/BR12).", "Không đủ quyền", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }
        if (sender is not FrameworkElement fe || fe.Tag is not InventoryLot lot) return;

        _lotPendingConfirmation = lot;
        ConfirmLotLabel.Text = $"{lot.ProductName} — Lô {lot.LotCode} — Số lượng {lot.Quantity} — HSD {lot.ExpiryDate:dd/MM/yyyy}";
        ConfirmCostBox.Text = "";
        ConfirmCostPlaceholder.Visibility = Visibility.Visible;
        ConfirmError.Visibility = Visibility.Collapsed;
        ConfirmPanel.Visibility = Visibility.Visible;
        ConfirmCostBox.Focus();
    }

    private void ConfirmCostBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        ConfirmCostPlaceholder.Visibility = string.IsNullOrEmpty(ConfirmCostBox.Text) ? Visibility.Visible : Visibility.Collapsed;
    }

    private void RejectLot_Click(object sender, RoutedEventArgs e)
    {
        if (!SessionService.IsAdmin)
        {
            MessageBox.Show("Chỉ Admin mới có quyền hủy phiếu nhập chờ xác nhận.", "Không đủ quyền", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }
        if (sender is not FrameworkElement fe || fe.Tag is not InventoryLot lot) return;

        var result = MessageBox.Show($"Hủy phiếu nhập '{lot.LotCode}' ({lot.ProductName})? Phiếu chưa được tính vào tồn kho nên có thể hủy an toàn.", "Xác nhận hủy phiếu", MessageBoxButton.YesNo, MessageBoxImage.Warning);
        if (result != MessageBoxResult.Yes) return;

        MockDataService.Lots.Remove(lot);

        MockDataService.AuditLogs.Insert(0, new AuditLogEntry
        {
            Id = MockDataService.NextId(),
            AccountName = SessionService.CurrentAccount!.FullName,
            Action = "Hủy phiếu nhập chờ xác nhận",
            EntityType = "InventoryLot",
            EntityId = lot.LotCode,
            CreatedAt = DateTime.Now,
            Details = $"{lot.ProductName} — SL {lot.Quantity} — phiếu bị hủy trước khi xác nhận giá."
        });

        if (_lotPendingConfirmation == lot)
        {
            _lotPendingConfirmation = null;
            ConfirmPanel.Visibility = Visibility.Collapsed;
        }

        RefreshGrids();
    }

    private void ConfirmCostSave_Click(object sender, RoutedEventArgs e)
    {
        if (_lotPendingConfirmation == null) return;

        if (!decimal.TryParse(ConfirmCostBox.Text, out var cost) || cost <= 0)
        {
            ConfirmError.Text = "Vui lòng nhập giá nhập hợp lệ (số dương) trước khi xác nhận.";
            ConfirmError.Visibility = Visibility.Visible;
            return;
        }

        var lot = _lotPendingConfirmation;
        lot.PurchasePrice = cost;
        lot.Status = LotStatus.AVAILABLE;
        var product = MockDataService.Products.FirstOrDefault(p => p.Id == lot.ProductId);
        if (product != null) product.TotalQuantityBase += lot.Quantity;

        MockDataService.AuditLogs.Insert(0, new AuditLogEntry
        {
            Id = MockDataService.NextId(),
            AccountName = SessionService.CurrentAccount!.FullName,
            Action = "Xác nhận giá nhập",
            EntityType = "InventoryLot",
            EntityId = lot.LotCode,
            CreatedAt = DateTime.Now,
            Details = $"Giá nhập {cost:#,##0}đ — lô chuyển sang AVAILABLE."
        });

        _lotPendingConfirmation = null;
        ConfirmPanel.Visibility = Visibility.Collapsed;
        RefreshGrids();
    }

    private void ConfirmCostCancel_Click(object sender, RoutedEventArgs e)
    {
        _lotPendingConfirmation = null;
        ConfirmPanel.Visibility = Visibility.Collapsed;
    }

    private void ShowError(string message)
    {
        FormErrorText.Text = message;
        FormError.Visibility = Visibility.Visible;
    }

    private void HideError() => FormError.Visibility = Visibility.Collapsed;
}
