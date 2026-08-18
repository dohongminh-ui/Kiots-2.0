using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using PharmacyApp.Models;
using PharmacyApp.Services;

namespace PharmacyApp.Views;

public partial class SalesView : UserControl
{
    private readonly ObservableCollection<CartLine> _cart = new();

    public SalesView()
    {
        InitializeComponent();
        CartList.ItemsSource = _cart;
        Loaded += (_, _) => { LoadProducts(); RefreshTodayOrders(); };
        _cart.CollectionChanged += (_, _) => RefreshTotals();
    }

    private void RefreshTodayOrders()
    {
        var today = DateTime.Today;
        TodayOrdersGrid.ItemsSource = MockDataService.SalesOrders
            .Where(o => o.OrderTime.Date == today)
            .OrderByDescending(o => o.OrderTime)
            .ToList();
    }

    private void ViewReceipt_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement fe || fe.Tag is not SalesOrder order) return;
        var receipt = new OrderReceiptWindow(order) { Owner = Window.GetWindow(this) };
        receipt.ShowDialog();
    }

    private void LoadProducts(string? filter = null)
    {
        var products = MockDataService.Products.Where(p => p.Active);
        if (!string.IsNullOrWhiteSpace(filter))
            products = products.Where(p => p.Name.Contains(filter, StringComparison.OrdinalIgnoreCase) || p.Sku.Contains(filter, StringComparison.OrdinalIgnoreCase));
        ProductList.ItemsSource = products.ToList();

        var isStaff = SessionService.CurrentAccount?.Role == Models.AppRole.Staff;
        var shiftOpen = SessionService.CurrentShift?.Status == ShiftStatus.OPEN;
        NoShiftBanner.Visibility = isStaff && !shiftOpen ? Visibility.Visible : Visibility.Collapsed;
    }

    private void SearchBox_TextChanged(object sender, TextChangedEventArgs e) => LoadProducts(SearchBox.Text);

    private void Product_Click(object sender, MouseButtonEventArgs e)
    {
        if (sender is not FrameworkElement fe || fe.Tag is not Product product) return;
        AddToCart(product);
    }

    private void AddToCart(Product product)
    {
        var available = MockDataService.Lots.Where(l => l.ProductId == product.Id && l.Status == LotStatus.AVAILABLE && l.Quantity > 0).Sum(l => l.Quantity);
        var existing = _cart.FirstOrDefault(c => c.ProductId == product.Id);
        var currentQtyBase = existing?.QuantityBase ?? 0;

        if (currentQtyBase + 1 > available)
        {
            ShowStockError($"Không đủ tồn kho khả dụng cho \"{product.Name}\" (còn {available}, không cho phép bán vượt tồn — BR14).");
            return;
        }

        HideStockError();
        if (existing != null)
        {
            existing.Quantity += 1;
        }
        else
        {
            _cart.Add(new CartLine
            {
                ProductId = product.Id,
                ProductName = product.Name,
                Unit = product.BaseUnit,
                UnitConversionFactor = 1,
                UnitPrice = product.SellingPrice,
                Quantity = 1,
                CommissionEligible = product.CommissionEnabled,
                AllocatedLotInfo = DescribeFefoAllocation(product.Id, 1)
            });
        }
        RefreshCartLine(product.Id);
        RefreshTotals();
    }

    private string DescribeFefoAllocation(int productId, int quantityBase)
    {
        var lots = MockDataService.Lots
            .Where(l => l.ProductId == productId && l.Status == LotStatus.AVAILABLE && l.Quantity > 0)
            .OrderBy(l => l.ExpiryDate)
            .ToList();
        if (lots.Count == 0) return "Không còn lô khả dụng";
        var nearest = lots.First();
        return $"FEFO → lô {nearest.LotCode} (HSD {nearest.ExpiryDate:dd/MM/yyyy})" + (lots.Count > 1 ? $" +{lots.Count - 1} lô khác" : "");
    }

    private void RefreshCartLine(int productId)
    {
        var line = _cart.FirstOrDefault(c => c.ProductId == productId);
        if (line != null) line.AllocatedLotInfo = DescribeFefoAllocation(productId, line.QuantityBase);
    }

    private void IncreaseQty_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement fe || fe.Tag is not CartLine line) return;
        var available = MockDataService.Lots.Where(l => l.ProductId == line.ProductId && l.Status == LotStatus.AVAILABLE).Sum(l => l.Quantity);
        if (line.QuantityBase + line.UnitConversionFactor > available)
        {
            ShowStockError($"Không đủ tồn kho khả dụng cho \"{line.ProductName}\" (còn {available}).");
            return;
        }
        HideStockError();
        line.Quantity += 1;
        RefreshCartLine(line.ProductId);
        RefreshTotals();
    }

    private void DecreaseQty_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement fe || fe.Tag is not CartLine line) return;
        if (line.Quantity <= 1) { _cart.Remove(line); }
        else { line.Quantity -= 1; RefreshCartLine(line.ProductId); }
        RefreshTotals();
    }

    private void QuantityBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter) Keyboard.ClearFocus();
    }

    private void QuantityBox_LostFocus(object sender, RoutedEventArgs e)
    {
        if (sender is not TextBox tb || tb.Tag is not CartLine line) return;

        if (!int.TryParse(tb.Text, out var requested) || requested <= 0)
        {
            // Invalid entry — snap back to the last valid quantity instead of silently failing.
            tb.Text = line.Quantity.ToString();
            return;
        }

        var available = MockDataService.Lots.Where(l => l.ProductId == line.ProductId && l.Status == LotStatus.AVAILABLE).Sum(l => l.Quantity);
        var requestedBase = requested * line.UnitConversionFactor;

        if (requestedBase > available)
        {
            ShowStockError($"Không đủ tồn kho khả dụng cho \"{line.ProductName}\" (còn {available}, không cho phép bán vượt tồn — BR14).");
            requested = available / Math.Max(1, line.UnitConversionFactor);
            if (requested <= 0)
            {
                _cart.Remove(line);
                RefreshTotals();
                return;
            }
        }
        else
        {
            HideStockError();
        }

        line.Quantity = requested;
        tb.Text = requested.ToString();
        RefreshCartLine(line.ProductId);
        RefreshTotals();
    }

    private void RemoveLine_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement fe || fe.Tag is not CartLine line) return;
        _cart.Remove(line);
        RefreshTotals();
    }

    private void ClearCart_Click(object sender, RoutedEventArgs e)
    {
        _cart.Clear();
        RefreshTotals();
    }

    private void RefreshTotals()
    {
        var total = _cart.Sum(c => c.LineTotal);
        TotalText.Text = total.ToString("#,##0") + "đ";

        var commissionTotal = _cart.Where(c => c.CommissionEligible)
            .Sum(c => c.LineTotal * (MockDataService.Products.First(p => p.Id == c.ProductId).CommissionRatePercent / 100m));
        CommissionPreviewText.Text = commissionTotal > 0
            ? $"Hoa hồng dự kiến: {commissionTotal:#,##0}đ (chỉ Admin thấy chi tiết)"
            : "";
    }

    private void Checkout_Click(object sender, RoutedEventArgs e)
    {
        if (_cart.Count == 0)
        {
            ShowStockError("Giỏ hàng trống.");
            return;
        }

        var isStaff = SessionService.CurrentAccount?.Role == Models.AppRole.Staff;
        if (isStaff && SessionService.CurrentShift?.Status != ShiftStatus.OPEN)
        {
            ShowStockError("Giao dịch chỉ được ghi nhận khi ca đang MỞ (BR18). Vui lòng mở ca trước.");
            return;
        }

        // Re-validate stock inside "transaction" before commit (FR22, R16)
        foreach (var line in _cart)
        {
            var available = MockDataService.Lots.Where(l => l.ProductId == line.ProductId && l.Status == LotStatus.AVAILABLE).Sum(l => l.Quantity);
            if (line.QuantityBase > available)
            {
                ShowStockError($"Tồn kho \"{line.ProductName}\" đã thay đổi, không đủ để bán. Vui lòng kiểm tra lại.");
                return;
            }
        }

        // Deduct FEFO from lots
        foreach (var line in _cart)
        {
            var remaining = line.QuantityBase;
            var lots = MockDataService.Lots.Where(l => l.ProductId == line.ProductId && l.Status == LotStatus.AVAILABLE && l.Quantity > 0)
                .OrderBy(l => l.ExpiryDate).ToList();
            foreach (var lot in lots)
            {
                if (remaining <= 0) break;
                var take = Math.Min(remaining, lot.Quantity);
                lot.Quantity -= take;
                remaining -= take;
            }
        }

        var account = SessionService.CurrentAccount!;
        var order = new SalesOrder
        {
            Id = MockDataService.NextId(),
            StaffName = account.FullName,
            ShiftLabel = SessionService.CurrentShift != null ? $"{SessionService.CurrentShift.ShiftType} - {SessionService.CurrentShift.ShiftDate:dd/MM}" : "—",
            OrderTime = DateTime.Now,
            Status = SalesOrderStatus.PAID,
            TotalAmount = _cart.Sum(c => c.LineTotal),
            Lines = _cart.ToList()
        };
        MockDataService.SalesOrders.Insert(0, order);

        if (SessionService.CurrentShift != null)
        {
            SessionService.CurrentShift.TotalSales += order.TotalAmount;
            SessionService.CurrentShift.OrderCount += 1;
        }

        foreach (var line in _cart.Where(l => l.CommissionEligible))
        {
            var product = MockDataService.Products.First(p => p.Id == line.ProductId);
            MockDataService.CommissionRecords.Insert(0, new CommissionRecord
            {
                Id = MockDataService.NextId(),
                StaffName = account.FullName,
                ProductName = line.ProductName,
                CreatedAt = DateTime.Now,
                RatePercent = product.CommissionRatePercent,
                CommissionAmount = line.LineTotal * product.CommissionRatePercent / 100m,
                Status = CommissionStatus.EARNED
            });
        }

        MockDataService.AuditLogs.Insert(0, new AuditLogEntry
        {
            Id = MockDataService.NextId(),
            AccountName = account.FullName,
            Action = "Bán hàng",
            EntityType = "SalesOrder",
            EntityId = order.Id.ToString(),
            CreatedAt = DateTime.Now,
            Details = $"Tổng tiền {order.TotalAmount:#,##0}đ, {order.Lines.Count} dòng sản phẩm."
        });

        _cart.Clear();
        RefreshTotals();
        LoadProducts(SearchBox.Text);
        RefreshTodayOrders();

        var receipt = new OrderReceiptWindow(order) { Owner = Window.GetWindow(this) };
        receipt.ShowDialog();
    }

    private void ShowStockError(string message)
    {
        StockErrorText.Text = message;
        StockErrorBanner.Visibility = Visibility.Visible;
    }

    private void HideStockError() => StockErrorBanner.Visibility = Visibility.Collapsed;
}
