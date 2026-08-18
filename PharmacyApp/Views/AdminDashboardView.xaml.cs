using System.Windows.Controls;
using PharmacyApp.Models;
using PharmacyApp.Services;

namespace PharmacyApp.Views;

public partial class AdminDashboardView : UserControl
{
    public AdminDashboardView()
    {
        InitializeComponent();
        Loaded += (_, _) => LoadData();
    }

    private void LoadData()
    {
        var availableLots = MockDataService.Lots.Where(l => l.Status == LotStatus.AVAILABLE).ToList();
        var inventoryValue = availableLots.Sum(l => l.Quantity * l.PurchasePrice);
        InventoryValueText.Text = inventoryValue.ToString("#,##0") + "đ";
        InventoryQtyText.Text = $"{MockDataService.Products.Count} sản phẩm • {availableLots.Sum(l => l.Quantity):#,##0} đơn vị cơ sở";

        var today = DateTime.Today;
        var todaysOrders = MockDataService.SalesOrders.Where(o => o.OrderTime.Date == today && o.Status == SalesOrderStatus.PAID).ToList();
        var revenue = todaysOrders.Sum(o => o.TotalAmount);
        RevenueTodayText.Text = revenue.ToString("#,##0") + "đ";
        OrderCountText.Text = $"{todaysOrders.Count} đơn";

        // Rough profit estimate: revenue - average cost ratio (illustrative only, no COGS ledger on the front end).
        var estimatedProfit = revenue * 0.42m;
        ProfitText.Text = estimatedProfit.ToString("#,##0") + "đ";

        var monthCommission = MockDataService.CommissionRecords
            .Where(c => c.CreatedAt.Month == today.Month && c.Status == CommissionStatus.EARNED)
            .Sum(c => c.CommissionAmount);
        CommissionText.Text = monthCommission.ToString("#,##0") + "đ";

        ExpiryGrid.ItemsSource = MockDataService.Lots
            .Where(l => l.Status == LotStatus.AVAILABLE && l.Bucket != ExpiryBucket.Ok)
            .OrderBy(l => l.DaysToExpiry)
            .ToList();

        ActivityList.ItemsSource = MockDataService.AuditLogs.OrderByDescending(a => a.CreatedAt).Take(8).ToList();
    }
}
