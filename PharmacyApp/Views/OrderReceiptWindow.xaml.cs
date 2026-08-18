using System.Windows;
using PharmacyApp.Models;

namespace PharmacyApp.Views;

public partial class OrderReceiptWindow : Window
{
    public OrderReceiptWindow(SalesOrder order)
    {
        InitializeComponent();
        Load(order);
    }

    private void Load(SalesOrder order)
    {
        OrderIdText.Text = $"Đơn #{order.Id}";
        OrderTimeText.Text = order.OrderTime.ToString("dd/MM/yyyy HH:mm");
        StaffText.Text = $"NV: {order.StaffName}";
        LinesList.ItemsSource = order.Lines;
        GrandTotalText.Text = order.TotalAmount.ToString("#,##0") + "đ";

        (StatusText.Text, var brushKey) = order.Status switch
        {
            SalesOrderStatus.PAID => ("Đã thanh toán", "SuccessBrush"),
            SalesOrderStatus.RETURNED => ("Đã trả hàng", "InfoBrush"),
            SalesOrderStatus.CANCELLED => ("Đã hủy", "DangerBrush"),
            _ => ("Chờ thanh toán", "WarningBrush"),
        };
        StatusBadge.Background = (System.Windows.Media.Brush)FindResource(brushKey);

        if (order.ReturnedAmount > 0)
        {
            ReturnedText.Text = $"Đã hoàn {order.ReturnedAmount:#,##0}đ do trả hàng.";
            ReturnedText.Visibility = Visibility.Visible;
        }
    }

    private void Close_Click(object sender, RoutedEventArgs e) => Close();
}
