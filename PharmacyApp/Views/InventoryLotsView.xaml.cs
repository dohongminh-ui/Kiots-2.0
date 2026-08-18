using System.Windows;
using System.Windows.Controls;
using PharmacyApp.Models;
using PharmacyApp.Services;

namespace PharmacyApp.Views;

public partial class InventoryLotsView : UserControl
{
    public InventoryLotsView()
    {
        InitializeComponent();
        Loaded += (_, _) => Initialize();
    }

    private void Initialize()
    {
        if (!SessionService.IsAdmin)
        {
            LotGrid.Columns.Remove(CostColumn);
            LotGrid.Columns.Remove(ValueColumn);
            ValueCard.Visibility = Visibility.Collapsed;
        }
        LoadData(null);
    }

    private void LoadData(string? filter)
    {
        var lots = MockDataService.Lots.AsEnumerable();
        if (!string.IsNullOrWhiteSpace(filter))
            lots = lots.Where(l => l.ProductName.Contains(filter, StringComparison.OrdinalIgnoreCase) || l.LotCode.Contains(filter, StringComparison.OrdinalIgnoreCase));

        var list = lots.OrderBy(l => l.ExpiryDate).ToList();
        LotGrid.ItemsSource = list;

        var active = MockDataService.Lots.Where(l => l.Status == LotStatus.AVAILABLE).ToList();
        ActiveLotsText.Text = active.Count.ToString();
        TotalQtyText.Text = active.Sum(l => l.Quantity).ToString("#,##0");
        if (SessionService.IsAdmin)
            TotalValueText.Text = active.Sum(l => l.LotValue).ToString("#,##0") + "đ";
    }

    private void SearchBox_TextChanged(object sender, TextChangedEventArgs e) => LoadData(SearchBox.Text);
}
