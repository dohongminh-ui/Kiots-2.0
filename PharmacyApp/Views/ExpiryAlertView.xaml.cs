using System.Windows.Controls;
using PharmacyApp.Models;
using PharmacyApp.Services;

namespace PharmacyApp.Views;

public partial class ExpiryAlertView : UserControl
{
    public ExpiryAlertView()
    {
        InitializeComponent();
        Loaded += (_, _) => LoadData();
    }

    private void Filter_Checked(object sender, System.Windows.RoutedEventArgs e)
    {
        if (!IsLoaded) return; // guards against Checked firing during InitializeComponent, before sibling fields exist
        LoadData();
    }

    private void LoadData()
    {
        if (FilterExpired == null) return; // extra guard in case LoadData is invoked before the template is fully built

        var lots = MockDataService.Lots.Where(l => l.Status == LotStatus.AVAILABLE || l.Status == LotStatus.EXPIRED).AsEnumerable();

        if (FilterExpired.IsChecked == true) lots = lots.Where(l => l.Bucket == ExpiryBucket.Expired);
        else if (Filter1M.IsChecked == true) lots = lots.Where(l => l.Bucket == ExpiryBucket.OneMonth);
        else if (Filter3M.IsChecked == true) lots = lots.Where(l => l.Bucket == ExpiryBucket.ThreeMonths);
        else if (Filter6M.IsChecked == true) lots = lots.Where(l => l.Bucket == ExpiryBucket.SixMonths);
        else lots = lots.Where(l => l.Bucket != ExpiryBucket.Ok);

        AlertGrid.ItemsSource = lots.OrderBy(l => l.DaysToExpiry).ToList();
    }
}
