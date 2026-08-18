using System.Windows;
using System.Windows.Input;
using PharmacyApp.Models;
using PharmacyApp.Services;

namespace PharmacyApp.Views;

/// <summary>
/// RQ01: login with own credentials; N failed attempts -> temporary lock (FR33).
/// RQ02/RQ03/FR17: unrecognized device is rejected + audited, account is NOT locked by the device
/// mismatch itself (per SRS clarification: "Staff dùng máy chưa được cấp chỉ bị từ chối truy cập;
/// tài khoản vẫn hoạt động để đăng nhập lại trên máy hợp lệ").
/// </summary>
public partial class LoginView : Window
{
    private const int MaxFailedAttempts = 3;
    private static readonly Dictionary<string, int> FailedAttempts = new();
    private static readonly HashSet<string> LockedAccounts = new();

    public LoginView()
    {
        InitializeComponent();
        MockDataService.EnsureSeeded();
        UpdatePasswordPlaceholder();
    }

    private void PasswordBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter) TryLogin();
    }

    private void PasswordBox_PasswordChanged(object sender, RoutedEventArgs e) => UpdatePasswordPlaceholder();

    private void PasswordBox_FocusChanged(object sender, RoutedEventArgs e) => UpdatePasswordPlaceholder();

    private void UpdatePasswordPlaceholder()
    {
        PasswordPlaceholder.Visibility = string.IsNullOrEmpty(PasswordBox.Password) && !PasswordBox.IsFocused
            ? Visibility.Visible
            : Visibility.Collapsed;
    }

    private void Login_Click(object sender, RoutedEventArgs e) => TryLogin();

    private void TryLogin()
    {
        HideError();
        var username = UsernameBox.Text.Trim();

        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(PasswordBox.Password))
        {
            ShowError("Vui lòng nhập tài khoản và mật khẩu.");
            return;
        }

        if (LockedAccounts.Contains(username))
        {
            ShowError($"Tài khoản \"{username}\" đang bị khóa tạm thời do đăng nhập sai quá {MaxFailedAttempts} lần. Vui lòng liên hệ Admin để mở khóa.");
            return;
        }

        var account = MockDataService.Accounts.FirstOrDefault(a => a.Username.Equals(username, StringComparison.OrdinalIgnoreCase));
        if (account == null || !account.Active)
        {
            RegisterFailedAttempt(username);
            ShowError("Sai tài khoản hoặc mật khẩu.");
            return;
        }

        // Device check simulation (RQ02/RQ03/UC-01)
        if (UnknownDeviceCheck.IsChecked == true)
        {
            MockDataService.AuditLogs.Insert(0, new AuditLogEntry
            {
                Id = MockDataService.NextId(),
                AccountName = account.FullName,
                Action = "Từ chối đăng nhập — thiết bị lạ",
                EntityType = "Account",
                EntityId = account.Username,
                CreatedAt = DateTime.Now,
                Details = "Thiết bị không có trong danh sách AllowedDevice. Đã tạo audit/notification cho Admin."
            });
            MockDataService.Notifications.Insert(0, new AppNotification
            {
                Id = MockDataService.NextId(),
                Type = "Đăng nhập",
                Message = $"Phát hiện đăng nhập từ thiết bị lạ cho tài khoản {account.Username}.",
                CreatedAt = DateTime.Now
            });
            ShowError("Thiết bị này chưa được đăng ký cho tài khoản. Truy cập bị từ chối — Admin đã được cảnh báo. Bạn vẫn có thể đăng nhập lại trên máy hợp lệ.");
            return;
        }

        // Successful login
        FailedAttempts.Remove(username);
        SessionService.CurrentAccount = account;
        MockDataService.AuditLogs.Insert(0, new AuditLogEntry
        {
            Id = MockDataService.NextId(),
            AccountName = account.FullName,
            Action = "Đăng nhập thành công",
            EntityType = "Account",
            EntityId = account.Username,
            CreatedAt = DateTime.Now,
            Details = "Ghi nhận thiết bị + thời gian đăng nhập."
        });

        var main = new MainWindow();
        main.Show();
        Close();
    }

    private void RegisterFailedAttempt(string username)
    {
        FailedAttempts.TryGetValue(username, out var count);
        count++;
        FailedAttempts[username] = count;
        if (count >= MaxFailedAttempts)
        {
            LockedAccounts.Add(username);
        }
    }

    private void ShowError(string message)
    {
        ErrorText.Text = message;
        ErrorBanner.Visibility = Visibility.Visible;
    }

    private void HideError() => ErrorBanner.Visibility = Visibility.Collapsed;
}
