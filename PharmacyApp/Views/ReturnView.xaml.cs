using System.Windows;
using System.Windows.Controls;
using PharmacyApp.Models;
using PharmacyApp.Services;

namespace PharmacyApp.Views;

public partial class ReturnView : UserControl
{
    private readonly HashSet<CartLine> _selectedLines = new();

    public ReturnView()
    {
        InitializeComponent();
        Loaded += (_, _) => Initialize();
    }

    private void Initialize()
    {
        RefreshOrderCombo();
        RefreshHistory();
    }

    private void RefreshOrderCombo()
    {
        var paidOrders = MockDataService.SalesOrders
            .Where(o => o.Status == SalesOrderStatus.PAID)
            .OrderByDescending(o => o.OrderTime)
            .Select(o => new { o.Id, Label = $"#{o.Id} — {o.StaffName} — {o.TotalAmount:#,##0}đ — {o.OrderTime:dd/MM HH:mm}" })
            .ToList();
        OrderCombo.ItemsSource = paidOrders;
        OrderCombo.DisplayMemberPath = "Label";
        OrderCombo.SelectedValuePath = "Id";
        LinesList.ItemsSource = null;
        _selectedLines.Clear();
    }

    private void RefreshHistory()
    {
        ReturnHistoryGrid.ItemsSource = MockDataService.ReturnOrders.OrderByDescending(r => r.ReturnTime).ToList();
    }

    private void OrderCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        _selectedLines.Clear();
        if (OrderCombo.SelectedValue is not int orderId)
        {
            LinesList.ItemsSource = null;
            return;
        }
        var order = MockDataService.SalesOrders.FirstOrDefault(o => o.Id == orderId);
        LinesList.ItemsSource = order?.Lines;
        NoLinesHint.Visibility = order != null && order.Lines.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    private void LineCheck_Changed(object sender, RoutedEventArgs e)
    {
        if (sender is not CheckBox cb || cb.Tag is not CartLine line) return;
        if (cb.IsChecked == true) _selectedLines.Add(line);
        else _selectedLines.Remove(line);
    }

    private void ConfirmReturn_Click(object sender, RoutedEventArgs e)
    {
        HideError();

        if (OrderCombo.SelectedValue is not int orderId)
        {
            ShowError("Không tìm thấy đơn gốc → không thể tạo phiếu trả (RQ09).");
            return;
        }
        var order = MockDataService.SalesOrders.FirstOrDefault(o => o.Id == orderId && o.Status == SalesOrderStatus.PAID);
        if (order == null)
        {
            ShowError("Đơn gốc không hợp lệ hoặc chưa thanh toán.");
            return;
        }
        if (_selectedLines.Count == 0)
        {
            ShowError("Vui lòng chọn ít nhất một dòng sản phẩm cần trả.");
            return;
        }
        if (string.IsNullOrWhiteSpace(ReasonBox.Text))
        {
            ShowError("Lý do trả hàng là bắt buộc (BR16).");
            return;
        }
        if (OverLimitCheck.IsChecked == true && !SessionService.IsAdmin)
        {
            ShowError("Đơn đã quá thời hạn trả hàng cấu hình — cần Admin duyệt ngoại lệ trước khi xử lý.");
            return;
        }

        var totalRefund = _selectedLines.Sum(l => l.LineTotal);

        // Restore stock to the original lot pool (simplified: back into the newest AVAILABLE lot for traceability).
        foreach (var line in _selectedLines)
        {
            var lot = MockDataService.Lots.Where(l => l.ProductId == line.ProductId && l.Status == LotStatus.AVAILABLE)
                .OrderByDescending(l => l.ReceivedAt).FirstOrDefault();
            if (lot != null) lot.Quantity += line.QuantityBase;
            var product = MockDataService.Products.FirstOrDefault(p => p.Id == line.ProductId);
            if (product != null) product.TotalQuantityBase += line.QuantityBase;
        }

        // Reverse commission for the returned lines (FR25/BR17).
        foreach (var line in _selectedLines.Where(l => l.CommissionEligible))
        {
            var record = MockDataService.CommissionRecords.FirstOrDefault(c =>
                c.ProductName == line.ProductName && c.StaffName == order.StaffName && c.Status == CommissionStatus.EARNED);
            if (record != null)
            {
                record.Status = CommissionStatus.REVERSED;
                record.ReversedAmount = record.CommissionAmount;
            }
        }

        var returnOrder = new ReturnOrder
        {
            Id = MockDataService.NextId(),
            OrderId = order.Id,
            StaffName = SessionService.CurrentAccount!.FullName,
            ReturnTime = DateTime.Now,
            TotalReturnAmount = totalRefund,
            Status = OverLimitCheck.IsChecked == true ? ReturnStatus.APPROVED : ReturnStatus.COMPLETED,
            Reason = ReasonBox.Text.Trim(),
            RequiresAdminApproval = OverLimitCheck.IsChecked == true,
            ApprovedBy = OverLimitCheck.IsChecked == true ? SessionService.CurrentAccount!.FullName : null
        };
        MockDataService.ReturnOrders.Insert(0, returnOrder);

        order.Status = SalesOrderStatus.RETURNED;
        order.ReturnedAmount += totalRefund;

        MockDataService.AuditLogs.Insert(0, new AuditLogEntry
        {
            Id = MockDataService.NextId(),
            AccountName = SessionService.CurrentAccount!.FullName,
            Action = "Xử lý trả hàng",
            EntityType = "ReturnOrder",
            EntityId = returnOrder.Id.ToString(),
            CreatedAt = DateTime.Now,
            Details = $"Đơn gốc #{order.Id}, hoàn {totalRefund:#,##0}đ, lý do: {returnOrder.Reason}"
        });

        MessageBox.Show($"Đã xử lý trả hàng — hoàn {totalRefund:#,##0}đ, hoàn lại tồn kho và điều chỉnh hoa hồng.", "Thành công", MessageBoxButton.OK, MessageBoxImage.Information);

        ReasonBox.Clear();
        OverLimitCheck.IsChecked = false;
        RefreshOrderCombo();
        RefreshHistory();
    }

    private void ShowError(string message)
    {
        ReturnErrorText.Text = message;
        ReturnError.Visibility = Visibility.Visible;
    }

    private void HideError() => ReturnError.Visibility = Visibility.Collapsed;
}
