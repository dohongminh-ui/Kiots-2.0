using System.Windows;
using System.Windows.Controls;
using PharmacyApp.Models;
using PharmacyApp.Services;

namespace PharmacyApp.Views;

public partial class DeviceManagementView : UserControl
{
    public DeviceManagementView()
    {
        InitializeComponent();
        Loaded += (_, _) => Initialize();
    }

    private void Initialize()
    {
        AccountCombo.ItemsSource = MockDataService.Accounts.Where(a => a.Role == AppRole.Staff).ToList();
        RefreshDevices();
        RefreshLocked();
    }

    private void RefreshDevices() => DeviceGrid.ItemsSource = MockDataService.AllowedDevices.OrderByDescending(d => d.RegisteredAt).ToList();

    private void RefreshLocked()
    {
        var locked = MockDataService.Accounts.Where(a => a.IsLocked).ToList();
        LockedAccountsList.ItemsSource = locked;
        NoLockedText.Visibility = locked.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    private void AddDevice_Click(object sender, RoutedEventArgs e)
    {
        if (AccountCombo.SelectedItem is not Account account)
        {
            MessageBox.Show("Vui lòng chọn tài khoản nhân viên.", "Thiếu dữ liệu", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        if (string.IsNullOrWhiteSpace(DeviceLabelBox.Text) || string.IsNullOrWhiteSpace(FingerprintBox.Text))
        {
            MessageBox.Show("Vui lòng nhập đầy đủ tên thiết bị và mã định danh.", "Thiếu dữ liệu", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var device = new AllowedDevice
        {
            Id = MockDataService.NextId(),
            AccountName = account.Username,
            DeviceLabel = DeviceLabelBox.Text.Trim(),
            DeviceFingerprint = FingerprintBox.Text.Trim(),
            RegisteredAt = DateTime.Now,
            Active = true
        };
        MockDataService.AllowedDevices.Insert(0, device);

        MockDataService.AuditLogs.Insert(0, new AuditLogEntry
        {
            Id = MockDataService.NextId(),
            AccountName = SessionService.CurrentAccount!.FullName,
            Action = "Cấp thiết bị mới",
            EntityType = "AllowedDevice",
            EntityId = account.Username,
            CreatedAt = DateTime.Now,
            Details = $"Thiết bị '{device.DeviceLabel}' cho tài khoản {account.Username}."
        });

        DeviceLabelBox.Clear();
        FingerprintBox.Clear();
        RefreshDevices();
        MessageBox.Show("Đã cấp thiết bị mới.", "Thành công", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private void RemoveDevice_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement fe || fe.Tag is not AllowedDevice device) return;
        MockDataService.AllowedDevices.Remove(device);

        MockDataService.AuditLogs.Insert(0, new AuditLogEntry
        {
            Id = MockDataService.NextId(),
            AccountName = SessionService.CurrentAccount!.FullName,
            Action = "Gỡ thiết bị",
            EntityType = "AllowedDevice",
            EntityId = device.AccountName,
            CreatedAt = DateTime.Now,
            Details = $"Gỡ thiết bị '{device.DeviceLabel}'."
        });

        RefreshDevices();
    }

    private void Unlock_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement fe || fe.Tag is not Account account) return;
        account.IsLocked = false;

        MockDataService.AuditLogs.Insert(0, new AuditLogEntry
        {
            Id = MockDataService.NextId(),
            AccountName = SessionService.CurrentAccount!.FullName,
            Action = "Mở khóa tài khoản",
            EntityType = "Account",
            EntityId = account.Username,
            CreatedAt = DateTime.Now,
            Details = $"Tài khoản {account.Username} đã được mở khóa."
        });

        RefreshLocked();
    }
}
