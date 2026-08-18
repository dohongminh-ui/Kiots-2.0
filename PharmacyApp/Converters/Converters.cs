using System.Globalization;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;
using PharmacyApp.Models;

namespace PharmacyApp.Converters;

/// <summary>Formats a decimal as VND currency, e.g. 62,000đ.</summary>
public class CurrencyConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is decimal d) return d.ToString("#,##0", CultureInfo.InvariantCulture) + "đ";
        if (value is int i) return i.ToString("#,##0", CultureInfo.InvariantCulture) + "đ";
        return value?.ToString() ?? "";
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => throw new NotSupportedException();
}

/// <summary>bool -> Visibility (supports "Invert" parameter).</summary>
public class BoolToVisibilityConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        var b = value is bool bb && bb;
        if (parameter?.ToString() == "Invert") b = !b;
        return b ? Visibility.Visible : Visibility.Collapsed;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => throw new NotSupportedException();
}

/// <summary>Maps AppRole to Visibility — used to hide Admin-only content from Staff (BR01/BR02/NFR03).</summary>
public class AdminOnlyVisibilityConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        return Services.SessionService.IsAdmin ? Visibility.Visible : Visibility.Collapsed;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => throw new NotSupportedException();
}

/// <summary>Colors an ExpiryBucket for badges in expiry-alert lists (RQ22/RQ23).</summary>
public class ExpiryBucketToBrushConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        var bucket = value is ExpiryBucket b ? b : ExpiryBucket.Ok;
        return bucket switch
        {
            ExpiryBucket.Expired => new SolidColorBrush(Color.FromRgb(0xD6, 0x45, 0x45)),
            ExpiryBucket.OneMonth => new SolidColorBrush(Color.FromRgb(0xD6, 0x45, 0x45)),
            ExpiryBucket.ThreeMonths => new SolidColorBrush(Color.FromRgb(0xE0, 0xA8, 0x00)),
            ExpiryBucket.SixMonths => new SolidColorBrush(Color.FromRgb(0x2E, 0x7C, 0xD6)),
            _ => new SolidColorBrush(Color.FromRgb(0x1E, 0x9E, 0x5A)),
        };
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => throw new NotSupportedException();
}

public class ExpiryBucketToTextConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        var bucket = value is ExpiryBucket b ? b : ExpiryBucket.Ok;
        return bucket switch
        {
            ExpiryBucket.Expired => "Đã hết hạn",
            ExpiryBucket.OneMonth => "Còn ≤ 1 tháng",
            ExpiryBucket.ThreeMonths => "Còn ≤ 3 tháng",
            ExpiryBucket.SixMonths => "Còn ≤ 6 tháng",
            _ => "Bình thường",
        };
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => throw new NotSupportedException();
}

/// <summary>Generic enum status -> colored badge brush for order/lot/shift/return statuses.</summary>
public class StatusToBrushConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        var text = value?.ToString() ?? "";
        return text switch
        {
            "PAID" or "AVAILABLE" or "OPEN" or "APPROVED" or "COMPLETED" or "CONFIRMED" or "EARNED" or "OK" => new SolidColorBrush(Color.FromRgb(0x1E, 0x9E, 0x5A)),
            "PENDING" or "PENDING_COST" or "DRAFT" or "Chưa kiểm tra" => new SolidColorBrush(Color.FromRgb(0xE0, 0xA8, 0x00)),
            "CANCELLED" or "REJECTED" or "EXPIRED" or "REVERSED" or "QUARANTINED" => new SolidColorBrush(Color.FromRgb(0xD6, 0x45, 0x45)),
            "RETURNED" or "CLOSED" => new SolidColorBrush(Color.FromRgb(0x2E, 0x7C, 0xD6)),
            _ => new SolidColorBrush(Color.FromRgb(0x6B, 0x72, 0x80)),
        };
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => throw new NotSupportedException();
}

/// <summary>Vietnamese display text for enum statuses.</summary>
public class StatusToTextConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        return value switch
        {
            SalesOrderStatus.PENDING => "Chờ thanh toán",
            SalesOrderStatus.PAID => "Đã thanh toán",
            SalesOrderStatus.CANCELLED => "Đã hủy",
            SalesOrderStatus.RETURNED => "Đã trả hàng",
            LotStatus.PENDING_COST => "Chờ xác nhận giá",
            LotStatus.AVAILABLE => "Sẵn sàng bán",
            LotStatus.EXPIRED => "Hết hạn",
            LotStatus.QUARANTINED => "Cách ly / hủy",
            ShiftStatus.OPEN => "Đang mở",
            ShiftStatus.CLOSED => "Đã chốt",
            ReturnStatus.PENDING => "Chờ duyệt",
            ReturnStatus.APPROVED => "Đã duyệt",
            ReturnStatus.COMPLETED => "Hoàn tất",
            ReturnStatus.REJECTED => "Từ chối",
            StocktakeStatus.DRAFT => "Nháp",
            StocktakeStatus.CONFIRMED => "Đã xác nhận",
            CommissionStatus.EARNED => "Đã tính",
            CommissionStatus.REVERSED => "Đã hoàn (trả hàng)",
            DisposalStatus.PENDING => "Chờ duyệt",
            DisposalStatus.APPROVED => "Đã duyệt (đã trừ kho)",
            DisposalStatus.REJECTED => "Đã từ chối",
            null => "",
            _ => value.ToString() ?? "",
        };
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => throw new NotSupportedException();
}

/// <summary>value > 0 -> Visibility.Visible (used to flag stocktake differences etc.).</summary>
public class NotZeroToVisibilityConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        var i = value is int ii ? ii : 0;
        return i != 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => throw new NotSupportedException();
}
