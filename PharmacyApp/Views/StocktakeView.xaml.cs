using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using PharmacyApp.Models;
using PharmacyApp.Services;

namespace PharmacyApp.Views;

public partial class StocktakeView : UserControl
{
    private ObservableCollection<StocktakeLine> _lines = new();

    public StocktakeView()
    {
        InitializeComponent();
        Loaded += (_, _) => Initialize();
    }

    private void Initialize()
    {
        ConfirmButton.Visibility = SessionService.IsAdmin ? Visibility.Visible : Visibility.Collapsed;
        StaffHint.Visibility = SessionService.IsAdmin ? Visibility.Collapsed : Visibility.Visible;
        LoadLines();
    }

    private void LoadLines()
    {
        _lines = new ObservableCollection<StocktakeLine>(
            MockDataService.Products.Where(p => p.Active).Select(p => new StocktakeLine
            {
                ProductId = p.Id,
                ProductName = p.Name,
                Unit = p.BaseUnit,
                SystemQuantity = MockDataService.Lots.Where(l => l.ProductId == p.Id && l.Status == LotStatus.AVAILABLE).Sum(l => l.Quantity),
                ActualQuantity = MockDataService.Lots.Where(l => l.ProductId == p.Id && l.Status == LotStatus.AVAILABLE).Sum(l => l.Quantity),
            }));
        StocktakeGrid.ItemsSource = _lines;
    }

    private void StocktakeGrid_CellEditEnding(object sender, DataGridCellEditEndingEventArgs e)
    {
        // Difference recalculates automatically via StocktakeLine property change (bound HasDifference/Difference).
    }

    private void Reload_Click(object sender, RoutedEventArgs e) => LoadLines();

    private void Confirm_Click(object sender, RoutedEventArgs e)
    {
        if (!SessionService.IsAdmin) return;

        var diffLines = _lines.Where(l => l.HasDifference).ToList();
        if (diffLines.Count == 0)
        {
            MessageBox.Show("Không có chênh lệch nào giữa tồn hệ thống và tồn thực tế.", "Kiểm kê", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var result = MessageBox.Show($"Phát hiện {diffLines.Count} sản phẩm có chênh lệch. Xác nhận điều chỉnh tồn kho theo số liệu thực tế?", "Xác nhận kiểm kê", MessageBoxButton.YesNo, MessageBoxImage.Question);
        if (result != MessageBoxResult.Yes) return;

        foreach (var line in diffLines)
        {
            // Apply the difference to the most-recently-received available lot for traceability (simplified demo logic).
            var lot = MockDataService.Lots.Where(l => l.ProductId == line.ProductId && l.Status == LotStatus.AVAILABLE)
                .OrderByDescending(l => l.ReceivedAt).FirstOrDefault();
            if (lot != null)
            {
                lot.Quantity = Math.Max(0, lot.Quantity + line.Difference);
            }
            var product = MockDataService.Products.FirstOrDefault(p => p.Id == line.ProductId);
            if (product != null) product.TotalQuantityBase = Math.Max(0, product.TotalQuantityBase + line.Difference);

            MockDataService.AuditLogs.Insert(0, new AuditLogEntry
            {
                Id = MockDataService.NextId(),
                AccountName = SessionService.CurrentAccount!.FullName,
                Action = "Xác nhận kiểm kê",
                EntityType = "Stocktake",
                EntityId = line.ProductName,
                CreatedAt = DateTime.Now,
                Details = $"Hệ thống: {line.SystemQuantity}, Thực tế: {line.ActualQuantity}, Chênh lệch: {line.Difference}"
            });
        }

        MessageBox.Show("Đã điều chỉnh tồn kho theo kết quả kiểm kê.", "Thành công", MessageBoxButton.OK, MessageBoxImage.Information);
        LoadLines();
    }
}
