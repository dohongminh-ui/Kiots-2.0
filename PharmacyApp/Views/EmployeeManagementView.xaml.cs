using System.Windows;
using System.Windows.Controls;
using PharmacyApp.Models;
using PharmacyApp.Services;

namespace PharmacyApp.Views;

public partial class EmployeeManagementView : UserControl
{
    private Account? _selected;
    private bool _isNew;

    public EmployeeManagementView()
    {
        InitializeComponent();
        Loaded += (_, _) => LoadData(null);
    }

    private void LoadData(string? filter)
    {
        var accounts = MockDataService.Accounts.AsEnumerable();
        if (!string.IsNullOrWhiteSpace(filter))
            accounts = accounts.Where(a => a.FullName.Contains(filter, StringComparison.OrdinalIgnoreCase) || a.Username.Contains(filter, StringComparison.OrdinalIgnoreCase));
        AccountGrid.ItemsSource = accounts.ToList();
    }

    private void SearchBox_TextChanged(object sender, TextChangedEventArgs e) => LoadData(SearchBox.Text);

    private void AccountGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        _selected = AccountGrid.SelectedItem as Account;
        if (_selected == null) return;
        _isNew = false;
        ShowForm(_selected);
    }

    private void AddNew_Click(object sender, RoutedEventArgs e)
    {
        _selected = null;
        _isNew = true;
        AccountGrid.SelectedItem = null;
        ShowForm(null);
    }

    private void ShowForm(Account? account)
    {
        DetailPanel.Visibility = Visibility.Visible;
        EmptyHint.Visibility = Visibility.Collapsed;
        FormError.Visibility = Visibility.Collapsed;
        PasswordBox.Password = "";

        if (account == null)
        {
            FormTitle.Text = "Thêm nhân viên mới";
            UsernameBox.Text = "";
            FullNameBox.Text = "";
            RoleCombo.SelectedIndex = 0;
            SalaryBox.Text = "6000000";
            ActiveCheck.IsChecked = true;
            LockedCheck.IsChecked = false;
            DeleteButton.Visibility = Visibility.Collapsed;
            UsernameBox.IsReadOnly = false;
        }
        else
        {
            FormTitle.Text = "Chi tiết nhân viên";
            UsernameBox.Text = account.Username;
            FullNameBox.Text = account.FullName;
            RoleCombo.SelectedIndex = account.Role == AppRole.Admin ? 1 : 0;
            SalaryBox.Text = account.BaseSalary.ToString("0");
            ActiveCheck.IsChecked = account.Active;
            LockedCheck.IsChecked = account.IsLocked;
            DeleteButton.Visibility = Visibility.Visible;
            UsernameBox.IsReadOnly = true; // username is the login key; keep it immutable once created
        }
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        var username = UsernameBox.Text.Trim();
        var fullName = FullNameBox.Text.Trim();

        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(fullName))
        {
            ShowError("Vui lòng nhập tên đăng nhập và họ tên.");
            return;
        }
        if (!decimal.TryParse(SalaryBox.Text, out var salary) || salary < 0)
        {
            ShowError("Lương cứng không hợp lệ.");
            return;
        }
        var role = RoleCombo.SelectedIndex == 1 ? AppRole.Admin : AppRole.Staff;

        if (_isNew)
        {
            if (MockDataService.Accounts.Any(a => a.Username.Equals(username, StringComparison.OrdinalIgnoreCase)))
            {
                ShowError("Tên đăng nhập đã tồn tại.");
                return;
            }

            var account = new Account
            {
                Id = MockDataService.NextId(),
                Username = username,
                FullName = fullName,
                Role = role,
                BaseSalary = salary,
                Active = ActiveCheck.IsChecked == true,
                IsLocked = LockedCheck.IsChecked == true
            };
            MockDataService.Accounts.Add(account);

            MockDataService.AuditLogs.Insert(0, new AuditLogEntry
            {
                Id = MockDataService.NextId(),
                AccountName = SessionService.CurrentAccount!.FullName,
                Action = "Tạo tài khoản nhân viên",
                EntityType = "Account",
                EntityId = username,
                CreatedAt = DateTime.Now,
                Details = $"Tạo tài khoản {username} ({role}) cho {fullName}."
            });

            _selected = account;
            _isNew = false;
        }
        else if (_selected != null)
        {
            _selected.FullName = fullName;
            _selected.Role = role;
            _selected.BaseSalary = salary;
            _selected.Active = ActiveCheck.IsChecked == true;
            _selected.IsLocked = LockedCheck.IsChecked == true;

            MockDataService.AuditLogs.Insert(0, new AuditLogEntry
            {
                Id = MockDataService.NextId(),
                AccountName = SessionService.CurrentAccount!.FullName,
                Action = "Cập nhật tài khoản nhân viên",
                EntityType = "Account",
                EntityId = _selected.Username,
                CreatedAt = DateTime.Now,
                Details = $"Cập nhật {_selected.Username}: vai trò {role}, hoạt động {_selected.Active}, khóa {_selected.IsLocked}."
            });
        }

        LoadData(SearchBox.Text);
        MessageBox.Show("Đã lưu thông tin nhân viên.", "Thành công", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private void Delete_Click(object sender, RoutedEventArgs e)
    {
        if (_selected == null) return;

        if (_selected.Username == SessionService.CurrentAccount?.Username)
        {
            ShowError("Không thể xóa tài khoản đang đăng nhập.");
            return;
        }

        var result = MessageBox.Show($"Xóa tài khoản '{_selected.Username}'? Thao tác này không thể hoàn tác.", "Xác nhận xóa", MessageBoxButton.YesNo, MessageBoxImage.Warning);
        if (result != MessageBoxResult.Yes) return;

        MockDataService.AuditLogs.Insert(0, new AuditLogEntry
        {
            Id = MockDataService.NextId(),
            AccountName = SessionService.CurrentAccount!.FullName,
            Action = "Xóa tài khoản nhân viên",
            EntityType = "Account",
            EntityId = _selected.Username,
            CreatedAt = DateTime.Now,
            Details = $"Xóa tài khoản {_selected.Username} ({_selected.FullName})."
        });

        MockDataService.Accounts.Remove(_selected);
        _selected = null;
        DetailPanel.Visibility = Visibility.Collapsed;
        EmptyHint.Visibility = Visibility.Visible;
        LoadData(SearchBox.Text);
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        _selected = null;
        _isNew = false;
        AccountGrid.SelectedItem = null;
        DetailPanel.Visibility = Visibility.Collapsed;
        EmptyHint.Visibility = Visibility.Visible;
    }

    private void ShowError(string message)
    {
        FormErrorText.Text = message;
        FormError.Visibility = Visibility.Visible;
    }
}
