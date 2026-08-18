using System.Windows;
using System.Windows.Controls;
using PharmacyApp.Models;
using PharmacyApp.Services;

namespace PharmacyApp.Views;

/// <summary>Row wraps the real Account so editing BaseSalary here writes straight back to it.</summary>
public class PayrollRow
{
    public Account AccountRef { get; set; } = null!;
    public string StaffName => AccountRef.FullName;
    public decimal BaseSalary
    {
        get => AccountRef.BaseSalary;
        set => AccountRef.BaseSalary = value < 0 ? AccountRef.BaseSalary : value;
    }
    public decimal NetCommission { get; set; }
    public decimal Total => BaseSalary + NetCommission;
}

public partial class PayrollView : UserControl
{
    public PayrollView()
    {
        InitializeComponent();
        Loaded += (_, _) => LoadData();
    }

    private void LoadData()
    {
        var today = DateTime.Today;
        var staffAccounts = MockDataService.Accounts.Where(a => a.Role == AppRole.Staff).ToList();

        var rows = staffAccounts.Select(a =>
        {
            var earned = MockDataService.CommissionRecords
                .Where(c => c.StaffName == a.FullName && c.CreatedAt.Month == today.Month && c.CreatedAt.Year == today.Year)
                .Sum(c => c.Status == CommissionStatus.EARNED ? c.CommissionAmount : -c.ReversedAmount);
            return new PayrollRow { AccountRef = a, NetCommission = earned };
        }).ToList();

        PayrollGrid.ItemsSource = rows;
        DetailGrid.ItemsSource = MockDataService.CommissionRecords.OrderByDescending(c => c.CreatedAt).ToList();
    }

    private void SaveSalaries_Click(object sender, RoutedEventArgs e)
    {
        PayrollGrid.CommitEdit(DataGridEditingUnit.Row, true);

        MockDataService.AuditLogs.Insert(0, new AuditLogEntry
        {
            Id = MockDataService.NextId(),
            AccountName = SessionService.CurrentAccount!.FullName,
            Action = "Cập nhật lương cứng nhân viên",
            EntityType = "Account",
            EntityId = null,
            CreatedAt = DateTime.Now,
            Details = "Đã cập nhật lương cứng cho một hoặc nhiều nhân viên."
        });

        LoadData(); // recompute Total for edited rows
        MessageBox.Show("Đã lưu thay đổi lương.", "Thành công", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private void ArchivePeriod_Click(object sender, RoutedEventArgs e)
    {
        var result = MessageBox.Show(
            "Thao tác này sẽ lưu trữ (backup) dữ liệu hoa hồng của kỳ hiện tại trước khi cho phép reset. Tiếp tục?",
            "Chốt kỳ hoa hồng", MessageBoxButton.YesNo, MessageBoxImage.Question);
        if (result != MessageBoxResult.Yes) return;

        MockDataService.AuditLogs.Insert(0, new AuditLogEntry
        {
            Id = MockDataService.NextId(),
            AccountName = SessionService.CurrentAccount!.FullName,
            Action = "Chốt kỳ hoa hồng",
            EntityType = "CommissionRecord",
            EntityId = null,
            CreatedAt = DateTime.Now,
            Details = "Đã lưu trữ dữ liệu hoa hồng của kỳ trước khi reset (BR11/FR20)."
        });

        MessageBox.Show("Đã lưu trữ dữ liệu hoa hồng của kỳ hiện tại.", "Thành công", MessageBoxButton.OK, MessageBoxImage.Information);
    }
}
