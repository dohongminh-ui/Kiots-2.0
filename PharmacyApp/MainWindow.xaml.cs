using System.Windows;
using System.Windows.Controls;
using PharmacyApp.Models;
using PharmacyApp.Services;
using PharmacyApp.Views;

namespace PharmacyApp;

public partial class MainWindow : Window
{
    private record NavItem(string Icon, string Label, Func<UserControl> Factory, AppRole? RoleRestriction = null);

    public MainWindow()
    {
        InitializeComponent();
        MockDataService.EnsureSeeded();
        Loaded += (_, _) => Initialize();
    }

    private void Initialize()
    {
        var account = SessionService.CurrentAccount;
        if (account == null) return;

        UserNameText.Text = account.FullName;
        UserRoleText.Text = account.Role == AppRole.Admin ? "Quản trị viên" : "Nhân viên bán hàng";
        AvatarText.Text = account.AvatarInitial;

        UpdateShiftBadge();
        NotifDot.Visibility = account.Role == AppRole.Admin && MockDataService.Notifications.Count > 0
            ? Visibility.Visible : Visibility.Collapsed;

        var items = BuildNavItems(account.Role);
        NavPanel.Children.Clear();
        bool first = true;
        foreach (var item in items)
        {
            var rb = new RadioButton
            {
                Style = (Style)FindResource("NavButton"),
                Content = new TextBlock { Text = item.Icon + "   " + item.Label, TextTrimming = System.Windows.TextTrimming.CharacterEllipsis },
                Tag = item,
            };
            rb.Checked += (_, _) => Navigate(item);
            NavPanel.Children.Add(rb);
            if (first) { rb.IsChecked = true; first = false; }
        }
    }

    private void UpdateShiftBadge()
    {
        if (SessionService.CurrentAccount?.Role != AppRole.Staff)
        {
            ShiftBadge.Visibility = Visibility.Collapsed;
            return;
        }
        ShiftBadge.Visibility = Visibility.Visible;
        var shift = SessionService.CurrentShift;
        ShiftBadgeText.Text = shift is { Status: ShiftStatus.OPEN }
            ? $"Ca {shift.ShiftType} — đang mở"
            : "Chưa mở ca";
    }

    private List<NavItem> BuildNavItems(AppRole role)
    {
        var admin = new List<NavItem>
        {
            new("🏠", "Tổng quan", () => new AdminDashboardView()),
            new("🧑‍💼", "Quản lý nhân viên", () => new EmployeeManagementView()),
            new("🧾", "Bán hàng (POS)", () => new SalesView()),
            new("💊", "Sản phẩm & Giá", () => new ProductManagementView()),
            new("📥", "Nhập hàng", () => new PurchaseOrderView()),
            new("📦", "Tồn kho & Lô hàng", () => new InventoryLotsView()),
            new("⏰", "Cảnh báo hạn sử dụng", () => new ExpiryAlertView()),
            new("🔍", "Kiểm kê", () => new StocktakeView()),
            new("↩️", "Trả hàng", () => new ReturnView()),
            new("🗑️", "Hủy hàng", () => new DisposalView()),
            new("🏅", "Cấu hình hoa hồng", () => new CommissionConfigView()),
            new("💰", "Bảng lương & Hoa hồng", () => new PayrollView()),
            new("⏱️", "Ca làm việc", () => new ShiftView()),
            new("📊", "Báo cáo tổng hợp", () => new ReportsView()),
            new("📜", "Nhật ký hoạt động", () => new AuditLogView()),
            new("💻", "Thiết bị đăng nhập", () => new DeviceManagementView()),
            new("🛡️", "Sao lưu & Khôi phục", () => new BackupView()),
        };

        var staff = new List<NavItem>
        {
            new("🧾", "Bán hàng (POS)", () => new SalesView()),
            new("⏱️", "Ca làm việc", () => new ShiftView()),
            new("📥", "Nhập hàng", () => new PurchaseOrderView()),
            new("📦", "Tồn kho", () => new InventoryLotsView()),
            new("🔍", "Kiểm kê", () => new StocktakeView()),
            new("↩️", "Trả hàng", () => new ReturnView()),
            new("🗑️", "Hủy hàng", () => new DisposalView()),
        };

        return role == AppRole.Admin ? admin : staff;
    }

    private void Navigate(NavItem item)
    {
        PageHeaderText.Text = item.Label;
        ContentHost.Content = item.Factory();
        UpdateShiftBadge();
    }

    private void Notifications_Click(object sender, RoutedEventArgs e)
    {
        if (!SessionService.IsAdmin)
        {
            MessageBox.Show("Chỉ Admin mới xem được thông báo hệ thống.", "Không đủ quyền", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }
        ContentHost.Content = new AuditLogView();
        PageHeaderText.Text = "Nhật ký & Thông báo";
        NotifDot.Visibility = Visibility.Collapsed;
        foreach (var n in MockDataService.Notifications) n.IsRead = true;
    }

    private void Logout_Click(object sender, RoutedEventArgs e)
    {
        var result = MessageBox.Show("Bạn có chắc muốn đăng xuất?", "Đăng xuất", MessageBoxButton.YesNo, MessageBoxImage.Question);
        if (result != MessageBoxResult.Yes) return;
        SessionService.SignOut();
        var login = new LoginView();
        login.Show();
        Close();
    }
}
