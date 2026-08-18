using System.Windows;
using System.Windows.Controls;
using PharmacyApp.Models;
using PharmacyApp.Services;

namespace PharmacyApp.Views;

public partial class ProductManagementView : UserControl
{
    private Product? _selected;
    private bool _isNew;

    public ProductManagementView()
    {
        InitializeComponent();
        Loaded += (_, _) => Initialize();
    }

    private void Initialize()
    {
        var isAdmin = SessionService.IsAdmin;
        if (!isAdmin)
        {
            // RQ07/BR01: Staff must never see purchase price, not even as a hidden-but-bound column.
            ProductGrid.Columns.Remove(CostColumn);
            AddButton.Visibility = Visibility.Collapsed;
        }
        AdminOnlyPanel.Visibility = isAdmin ? Visibility.Visible : Visibility.Collapsed;
        StaffHintText.Visibility = isAdmin ? Visibility.Collapsed : Visibility.Visible;
        SaveButton.Visibility = isAdmin ? Visibility.Visible : Visibility.Collapsed;
        DeleteButton.Visibility = isAdmin ? Visibility.Visible : Visibility.Collapsed;

        NameBox.IsReadOnly = !isAdmin;
        SkuBox.IsReadOnly = !isAdmin;
        CategoryBox.IsReadOnly = !isAdmin;
        BaseUnitBox.IsReadOnly = !isAdmin;
        SellingPriceBox.IsReadOnly = !isAdmin;
        ActiveBox.IsEnabled = isAdmin;

        LoadData(null);
    }

    private void LoadData(string? filter)
    {
        var products = MockDataService.Products.AsEnumerable();
        if (ShowInactiveCheck.IsChecked != true)
            products = products.Where(p => p.Active);
        if (!string.IsNullOrWhiteSpace(filter))
            products = products.Where(p => p.Name.Contains(filter, StringComparison.OrdinalIgnoreCase) || p.Sku.Contains(filter, StringComparison.OrdinalIgnoreCase));
        ProductGrid.ItemsSource = products.ToList();
    }

    private void SearchBox_TextChanged(object sender, TextChangedEventArgs e) => LoadData(SearchBox.Text);

    private void ShowInactive_Changed(object sender, RoutedEventArgs e) => LoadData(SearchBox.Text);

    private void ProductGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        _selected = ProductGrid.SelectedItem as Product;
        if (_selected == null) return;
        _isNew = false;
        ShowForm(_selected);
    }

    private void AddNew_Click(object sender, RoutedEventArgs e)
    {
        _selected = null;
        _isNew = true;
        ProductGrid.SelectedItem = null;
        ShowForm(null);
    }

    private void ShowForm(Product? product)
    {
        DetailPanel.Visibility = Visibility.Visible;
        EmptyHint.Visibility = Visibility.Collapsed;
        FormError.Visibility = Visibility.Collapsed;

        if (product == null)
        {
            FormTitle.Text = "Thêm sản phẩm mới";
            SkuBox.Text = "";
            NameBox.Text = "";
            CategoryBox.Text = "";
            BaseUnitBox.Text = "viên";
            SellingPriceBox.Text = "";
            if (SessionService.IsAdmin)
            {
                PurchasePriceBox.Text = "";
                CommissionEnabledBox.IsChecked = false;
                CommissionRateBox.Text = "0";
            }
            ActiveBox.IsChecked = true;
            SkuBox.IsReadOnly = !SessionService.IsAdmin;
            DeleteButton.Visibility = Visibility.Collapsed;
        }
        else
        {
            FormTitle.Text = "Chi tiết sản phẩm";
            SkuBox.Text = product.Sku;
            NameBox.Text = product.Name;
            CategoryBox.Text = product.Category;
            BaseUnitBox.Text = product.BaseUnit;
            SellingPriceBox.Text = product.SellingPrice.ToString("0");
            if (SessionService.IsAdmin)
            {
                PurchasePriceBox.Text = product.PurchasePrice.ToString("0");
                CommissionEnabledBox.IsChecked = product.CommissionEnabled;
                CommissionRateBox.Text = product.CommissionRatePercent.ToString("0.##");
            }
            ActiveBox.IsChecked = product.Active;
            SkuBox.IsReadOnly = true; // SKU is the stable key once a product exists (lots/orders reference it)
            DeleteButton.Visibility = SessionService.IsAdmin ? Visibility.Visible : Visibility.Collapsed;
        }
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        if (!SessionService.IsAdmin) return;

        var sku = SkuBox.Text.Trim();
        var name = NameBox.Text.Trim();

        if (string.IsNullOrWhiteSpace(sku) || string.IsNullOrWhiteSpace(name))
        {
            ShowError("Vui lòng nhập mã SKU và tên sản phẩm.");
            return;
        }
        if (!decimal.TryParse(SellingPriceBox.Text, out var sellingPrice) || sellingPrice <= 0)
        {
            ShowError("Giá bán phải là số dương.");
            return;
        }
        if (!decimal.TryParse(PurchasePriceBox.Text, out var purchasePrice) || purchasePrice < 0)
        {
            ShowError("Giá nhập không hợp lệ.");
            return;
        }
        if (!decimal.TryParse(CommissionRateBox.Text, out var rate) || rate < 0 || rate > 100)
        {
            ShowError("Tỷ lệ hoa hồng phải trong khoảng 0-100.");
            return;
        }

        if (_isNew)
        {
            if (MockDataService.Products.Any(p => p.Sku.Equals(sku, StringComparison.OrdinalIgnoreCase)))
            {
                ShowError("Mã SKU đã tồn tại.");
                return;
            }

            var product = new Product
            {
                Id = MockDataService.NextId(),
                Sku = sku,
                Name = name,
                Category = CategoryBox.Text.Trim(),
                BaseUnit = string.IsNullOrWhiteSpace(BaseUnitBox.Text) ? "viên" : BaseUnitBox.Text.Trim(),
                SellingPrice = sellingPrice,
                PurchasePrice = purchasePrice,
                CommissionEnabled = CommissionEnabledBox.IsChecked == true,
                CommissionRatePercent = rate,
                Active = ActiveBox.IsChecked == true,
                Units = new List<ProductUnit>
                {
                    new() { Id = MockDataService.NextId(), UnitName = BaseUnitBox.Text.Trim(), ConversionFactor = 1, IsBase = true }
                }
            };
            MockDataService.Products.Add(product);

            MockDataService.AuditLogs.Insert(0, new AuditLogEntry
            {
                Id = MockDataService.NextId(),
                AccountName = SessionService.CurrentAccount!.FullName,
                Action = "Thêm sản phẩm mới",
                EntityType = "Product",
                EntityId = sku,
                CreatedAt = DateTime.Now,
                Details = $"{name}, giá bán {sellingPrice:#,##0}đ, giá nhập {purchasePrice:#,##0}đ."
            });

            _selected = product;
            _isNew = false;
            ProductGrid.SelectedItem = null;
        }
        else if (_selected != null)
        {
            _selected.Name = name;
            _selected.Category = CategoryBox.Text.Trim();
            _selected.BaseUnit = BaseUnitBox.Text.Trim();
            _selected.SellingPrice = sellingPrice;
            _selected.PurchasePrice = purchasePrice;
            _selected.CommissionEnabled = CommissionEnabledBox.IsChecked == true;
            _selected.CommissionRatePercent = rate;
            _selected.Active = ActiveBox.IsChecked == true;

            MockDataService.AuditLogs.Insert(0, new AuditLogEntry
            {
                Id = MockDataService.NextId(),
                AccountName = SessionService.CurrentAccount!.FullName,
                Action = "Cập nhật sản phẩm",
                EntityType = "Product",
                EntityId = _selected.Sku,
                CreatedAt = DateTime.Now,
                Details = $"Giá bán: {sellingPrice:#,##0}đ, Giá nhập: {purchasePrice:#,##0}đ, Hoa hồng: {(CommissionEnabledBox.IsChecked == true ? rate + "%" : "Không")}, Trạng thái: {(_selected.Active ? "Đang bán" : "Ngừng bán")}"
            });
        }

        LoadData(SearchBox.Text);
        MessageBox.Show("Đã lưu thay đổi sản phẩm.", "Thành công", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private void Delete_Click(object sender, RoutedEventArgs e)
    {
        if (_selected == null || !SessionService.IsAdmin) return;

        // Soft-delete: products stay referenced by existing lots/orders, so we deactivate rather
        // than physically remove them (keeps history and inventory traceability intact).
        var result = MessageBox.Show($"Ngừng bán '{_selected.Name}'? Sản phẩm sẽ bị ẩn khỏi danh sách bán hàng nhưng lịch sử giao dịch vẫn được giữ lại.", "Xác nhận ngừng bán", MessageBoxButton.YesNo, MessageBoxImage.Warning);
        if (result != MessageBoxResult.Yes) return;

        _selected.Active = false;

        MockDataService.AuditLogs.Insert(0, new AuditLogEntry
        {
            Id = MockDataService.NextId(),
            AccountName = SessionService.CurrentAccount!.FullName,
            Action = "Ngừng bán sản phẩm",
            EntityType = "Product",
            EntityId = _selected.Sku,
            CreatedAt = DateTime.Now,
            Details = $"{_selected.Name} đã được đánh dấu ngừng bán."
        });

        _selected = null;
        DetailPanel.Visibility = Visibility.Collapsed;
        EmptyHint.Visibility = Visibility.Visible;
        LoadData(SearchBox.Text);
    }

    private void CancelForm_Click(object sender, RoutedEventArgs e)
    {
        _selected = null;
        _isNew = false;
        ProductGrid.SelectedItem = null;
        DetailPanel.Visibility = Visibility.Collapsed;
        EmptyHint.Visibility = Visibility.Visible;
    }

    private void ShowError(string message)
    {
        FormErrorText.Text = message;
        FormError.Visibility = Visibility.Visible;
    }
}
