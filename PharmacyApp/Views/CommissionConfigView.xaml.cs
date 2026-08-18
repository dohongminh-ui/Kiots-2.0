using System.Windows;
using System.Windows.Controls;
using PharmacyApp.Models;
using PharmacyApp.Services;

namespace PharmacyApp.Views;

public partial class CommissionConfigView : UserControl
{
    public CommissionConfigView()
    {
        InitializeComponent();
        Loaded += (_, _) => LoadData(null);
    }

    private void LoadData(string? filter)
    {
        var products = MockDataService.Products.Where(p => p.Active).AsEnumerable();
        if (!string.IsNullOrWhiteSpace(filter))
            products = products.Where(p => p.Name.Contains(filter, StringComparison.OrdinalIgnoreCase));
        CommissionGrid.ItemsSource = products.ToList();
    }

    private void SearchBox_TextChanged(object sender, TextChangedEventArgs e) => LoadData(SearchBox.Text);

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        CommissionGrid.CommitEdit(DataGridEditingUnit.Row, true);

        foreach (var p in MockDataService.Products.Where(p => p.CommissionRatePercent is < 0 or > 100))
            p.CommissionRatePercent = Math.Clamp(p.CommissionRatePercent, 0, 100);

        MockDataService.AuditLogs.Insert(0, new AuditLogEntry
        {
            Id = MockDataService.NextId(),
            AccountName = SessionService.CurrentAccount!.FullName,
            Action = "Cập nhật cấu hình hoa hồng",
            EntityType = "CommissionRule",
            EntityId = null,
            CreatedAt = DateTime.Now,
            Details = $"{MockDataService.Products.Count(p => p.CommissionEnabled)} sản phẩm đang được tính hoa hồng."
        });

        MessageBox.Show("Đã lưu cấu hình hoa hồng.", "Thành công", MessageBoxButton.OK, MessageBoxImage.Information);
    }
}
