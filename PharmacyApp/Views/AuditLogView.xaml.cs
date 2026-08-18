using System.Windows.Controls;
using PharmacyApp.Services;

namespace PharmacyApp.Views;

public partial class AuditLogView : UserControl
{
    public AuditLogView()
    {
        InitializeComponent();
        Loaded += (_, _) => LoadData();
    }

    private void LoadData(string? filter = null)
    {
        var logs = MockDataService.AuditLogs.AsEnumerable();
        if (!string.IsNullOrWhiteSpace(filter))
            logs = logs.Where(l => l.AccountName.Contains(filter, StringComparison.OrdinalIgnoreCase) || l.Action.Contains(filter, StringComparison.OrdinalIgnoreCase));
        LogGrid.ItemsSource = logs.OrderByDescending(l => l.CreatedAt).ToList();

        NotificationList.ItemsSource = MockDataService.Notifications.OrderByDescending(n => n.CreatedAt).ToList();
    }

    private void SearchBox_TextChanged(object sender, TextChangedEventArgs e) => LoadData(SearchBox.Text);
}
