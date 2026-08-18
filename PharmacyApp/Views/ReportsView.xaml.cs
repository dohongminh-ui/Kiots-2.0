using System.Windows;
using System.Windows.Controls;
using PharmacyApp.Models;
using PharmacyApp.Services;

namespace PharmacyApp.Views;

public class ProductReportRow
{
    public string ProductName { get; set; } = "";
    public int QtySold { get; set; }
    public decimal Revenue { get; set; }
    public decimal Profit { get; set; }
}

public partial class ReportsView : UserControl
{
    public ReportsView()
    {
        InitializeComponent();
        Loaded += (_, _) => LoadData();
    }

    private void LoadData()
    {
        var availableLots = MockDataService.Lots.Where(l => l.Status == LotStatus.AVAILABLE).ToList();
        StockQtyText.Text = availableLots.Sum(l => l.Quantity).ToString("#,##0");
        StockValueText.Text = availableLots.Sum(l => l.LotValue).ToString("#,##0") + "đ";

        var since = DateTime.Now.AddDays(-30);
        var recentOrders = MockDataService.SalesOrders.Where(o => o.OrderTime >= since && o.Status == SalesOrderStatus.PAID).ToList();
        var revenue = recentOrders.Sum(o => o.TotalAmount);
        RevenueText.Text = revenue.ToString("#,##0") + "đ";

        var byProduct = recentOrders.SelectMany(o => o.Lines)
            .GroupBy(l => l.ProductName)
            .Select(g =>
            {
                var product = MockDataService.Products.FirstOrDefault(p => p.Name == g.Key);
                var qty = g.Sum(l => l.Quantity);
                var rev = g.Sum(l => l.LineTotal);
                var cost = product != null ? product.PurchasePrice * g.Sum(l => l.QuantityBase) : 0;
                return new ProductReportRow { ProductName = g.Key, QtySold = qty, Revenue = rev, Profit = rev - cost };
            })
            .OrderByDescending(r => r.Revenue)
            .ToList();

        ProductReportGrid.ItemsSource = byProduct;
        ProfitText.Text = byProduct.Sum(r => r.Profit).ToString("#,##0") + "đ";

        var stocktakeLines = MockDataService.Products.Where(p => p.Active).Select(p => new StocktakeLine
        {
            ProductId = p.Id,
            ProductName = p.Name,
            SystemQuantity = MockDataService.Lots.Where(l => l.ProductId == p.Id && l.Status == LotStatus.AVAILABLE).Sum(l => l.Quantity),
            ActualQuantity = MockDataService.Lots.Where(l => l.ProductId == p.Id && l.Status == LotStatus.AVAILABLE).Sum(l => l.Quantity),
        }).ToList();
        StocktakeReportGrid.ItemsSource = stocktakeLines;
    }

    private void Export_Click(object sender, RoutedEventArgs e)
    {
        MessageBox.Show(
            "Xuất báo cáo ra Excel là chức năng tùy chọn (FR19) — cần xác nhận phạm vi trước khi triển khai đầy đủ ở backend.\n\nMàn hình frontend đã sẵn sàng nút thao tác cho luồng này.",
            "Xuất Excel", MessageBoxButton.OK, MessageBoxImage.Information);

        MockDataService.AuditLogs.Insert(0, new AuditLogEntry
        {
            Id = MockDataService.NextId(),
            AccountName = SessionService.CurrentAccount!.FullName,
            Action = "Yêu cầu xuất báo cáo Excel",
            EntityType = "Report",
            EntityId = null,
            CreatedAt = DateTime.Now,
            Details = "Yêu cầu xuất báo cáo tổng hợp ra Excel."
        });
    }
}
