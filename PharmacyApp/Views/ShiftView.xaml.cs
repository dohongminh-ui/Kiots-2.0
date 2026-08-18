using System.Windows;
using System.Windows.Controls;
using PharmacyApp.Models;
using PharmacyApp.Services;

namespace PharmacyApp.Views;

public partial class ShiftView : UserControl
{
    private Shift? _editingShift;

    public ShiftView()
    {
        InitializeComponent();
        Loaded += (_, _) => Initialize();
    }

    private void Initialize()
    {
        StaffShiftCard.Visibility = SessionService.CurrentAccount?.Role == AppRole.Staff ? Visibility.Visible : Visibility.Collapsed;
        AdminShiftCard.Visibility = SessionService.IsAdmin ? Visibility.Visible : Visibility.Collapsed;
        if (!SessionService.IsAdmin) ShiftGrid.Columns.Remove(ShiftActionColumn);

        if (SessionService.IsAdmin)
        {
            AdminStaffCombo.ItemsSource = MockDataService.Accounts.Where(a => a.Role == AppRole.Staff).ToList();
            AdminDatePicker.SelectedDate = DateTime.Today;
        }

        RefreshMyShift();
        RefreshGrid();
    }

    private void RefreshMyShift()
    {
        var shift = SessionService.CurrentShift;
        if (shift is { Status: ShiftStatus.OPEN })
        {
            MyShiftStatusText.Text = $"Ca {shift.ShiftType} — Đang mở";
            MyShiftDetailText.Text = $"Bắt đầu {shift.StartTime:HH:mm} • {shift.OrderCount} đơn • {shift.TotalSales:#,##0}đ";
            OpenShiftButton.IsEnabled = false;
            CloseShiftButton.IsEnabled = true;
            ShiftTypeCombo.IsEnabled = false;
        }
        else
        {
            MyShiftStatusText.Text = "Chưa mở ca";
            MyShiftDetailText.Text = "Mở ca trước khi bắt đầu bán hàng.";
            OpenShiftButton.IsEnabled = true;
            CloseShiftButton.IsEnabled = false;
            ShiftTypeCombo.IsEnabled = true;
        }
    }

    private void RefreshGrid()
    {
        ShiftGrid.ItemsSource = MockDataService.Shifts.OrderByDescending(s => s.StartTime).ToList();
    }

    private void OpenShift_Click(object sender, RoutedEventArgs e)
    {
        var type = (ShiftTypeCombo.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Sáng";
        var account = SessionService.CurrentAccount!;
        var shift = new Shift
        {
            Id = MockDataService.NextId(),
            StaffName = account.FullName,
            ShiftDate = DateTime.Today,
            ShiftType = type,
            StartTime = DateTime.Now,
            Status = ShiftStatus.OPEN
        };
        MockDataService.Shifts.Insert(0, shift);
        SessionService.CurrentShift = shift;

        MockDataService.AuditLogs.Insert(0, new AuditLogEntry
        {
            Id = MockDataService.NextId(),
            AccountName = account.FullName,
            Action = "Mở ca",
            EntityType = "Shift",
            EntityId = shift.Id.ToString(),
            CreatedAt = DateTime.Now,
            Details = $"Ca {type} bắt đầu lúc {shift.StartTime:HH:mm}."
        });

        RefreshMyShift();
        RefreshGrid();
    }

    private void CloseShift_Click(object sender, RoutedEventArgs e)
    {
        var shift = SessionService.CurrentShift;
        if (shift == null) return;

        var result = MessageBox.Show($"Chốt ca {shift.ShiftType}? Sau khi chốt, giao dịch mới sẽ không được ghi nhận trừ khi Admin override (BR18).", "Chốt ca", MessageBoxButton.YesNo, MessageBoxImage.Question);
        if (result != MessageBoxResult.Yes) return;

        shift.EndTime = DateTime.Now;
        shift.Status = ShiftStatus.CLOSED;

        MockDataService.AuditLogs.Insert(0, new AuditLogEntry
        {
            Id = MockDataService.NextId(),
            AccountName = SessionService.CurrentAccount!.FullName,
            Action = "Chốt ca",
            EntityType = "Shift",
            EntityId = shift.Id.ToString(),
            CreatedAt = DateTime.Now,
            Details = $"Ca {shift.ShiftType}: {shift.OrderCount} đơn, doanh số {shift.TotalSales:#,##0}đ."
        });

        SessionService.CurrentShift = null;
        RefreshMyShift();
        RefreshGrid();
    }

    // ---- Admin CRUD ----

    private void AdminSaveShift_Click(object sender, RoutedEventArgs e)
    {
        if (AdminStaffCombo.SelectedItem is not Account staff)
        {
            MessageBox.Show("Vui lòng chọn nhân viên.", "Thiếu dữ liệu", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        if (AdminDatePicker.SelectedDate is null)
        {
            MessageBox.Show("Vui lòng chọn ngày.", "Thiếu dữ liệu", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        var type = (AdminShiftTypeCombo.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Sáng";
        var date = AdminDatePicker.SelectedDate.Value;

        if (_editingShift != null)
        {
            _editingShift.StaffName = staff.FullName;
            _editingShift.ShiftDate = date;
            _editingShift.ShiftType = type;

            MockDataService.AuditLogs.Insert(0, new AuditLogEntry
            {
                Id = MockDataService.NextId(),
                AccountName = SessionService.CurrentAccount!.FullName,
                Action = "Admin sửa ca làm việc",
                EntityType = "Shift",
                EntityId = _editingShift.Id.ToString(),
                CreatedAt = DateTime.Now,
                Details = $"Cập nhật ca {type} ngày {date:dd/MM/yyyy} cho {staff.FullName}."
            });

            _editingShift = null;
            AdminFormTitle.Text = "Thêm ca làm việc";
            AdminSaveShiftButton.Content = "Thêm ca";
            AdminCancelEditButton.Visibility = Visibility.Collapsed;
        }
        else
        {
            var shift = new Shift
            {
                Id = MockDataService.NextId(),
                StaffName = staff.FullName,
                ShiftDate = date,
                ShiftType = type,
                StartTime = date.Date.AddHours(type == "Sáng" ? 7 : 13),
                Status = ShiftStatus.OPEN
            };
            MockDataService.Shifts.Insert(0, shift);

            MockDataService.AuditLogs.Insert(0, new AuditLogEntry
            {
                Id = MockDataService.NextId(),
                AccountName = SessionService.CurrentAccount!.FullName,
                Action = "Admin thêm ca làm việc",
                EntityType = "Shift",
                EntityId = shift.Id.ToString(),
                CreatedAt = DateTime.Now,
                Details = $"Thêm ca {type} ngày {date:dd/MM/yyyy} cho {staff.FullName}."
            });
        }

        RefreshGrid();
    }

    private void ToggleStatus_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement fe || fe.Tag is not Shift shift) return;

        if (shift.Status == ShiftStatus.OPEN)
        {
            shift.Status = ShiftStatus.CLOSED;
            shift.EndTime = DateTime.Now;
        }
        else
        {
            shift.Status = ShiftStatus.OPEN;
            shift.EndTime = null;
        }

        MockDataService.AuditLogs.Insert(0, new AuditLogEntry
        {
            Id = MockDataService.NextId(),
            AccountName = SessionService.CurrentAccount!.FullName,
            Action = "Admin đổi trạng thái ca (override)",
            EntityType = "Shift",
            EntityId = shift.Id.ToString(),
            CreatedAt = DateTime.Now,
            Details = $"Ca {shift.ShiftType} của {shift.StaffName} chuyển sang {shift.Status} (BR18 override)."
        });

        RefreshGrid();
    }

    private void DeleteShift_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement fe || fe.Tag is not Shift shift) return;

        var result = MessageBox.Show($"Xóa ca {shift.ShiftType} của {shift.StaffName} ngày {shift.ShiftDate:dd/MM/yyyy}?", "Xác nhận xóa", MessageBoxButton.YesNo, MessageBoxImage.Warning);
        if (result != MessageBoxResult.Yes) return;

        MockDataService.Shifts.Remove(shift);
        if (SessionService.CurrentShift == shift) SessionService.CurrentShift = null;

        MockDataService.AuditLogs.Insert(0, new AuditLogEntry
        {
            Id = MockDataService.NextId(),
            AccountName = SessionService.CurrentAccount!.FullName,
            Action = "Admin xóa ca làm việc",
            EntityType = "Shift",
            EntityId = shift.Id.ToString(),
            CreatedAt = DateTime.Now,
            Details = $"Xóa ca {shift.ShiftType} của {shift.StaffName} ngày {shift.ShiftDate:dd/MM/yyyy}."
        });

        RefreshMyShift();
        RefreshGrid();
    }

    private void AdminCancelEdit_Click(object sender, RoutedEventArgs e)
    {
        _editingShift = null;
        AdminFormTitle.Text = "Thêm ca làm việc";
        AdminSaveShiftButton.Content = "Thêm ca";
        AdminCancelEditButton.Visibility = Visibility.Collapsed;
    }
}
