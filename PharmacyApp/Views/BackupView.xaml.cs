using System.Windows;
using System.Windows.Controls;
using PharmacyApp.Models;
using PharmacyApp.Services;

namespace PharmacyApp.Views;

public partial class BackupView : UserControl
{
    public BackupView()
    {
        InitializeComponent();
        Loaded += (_, _) => RefreshGrid();
    }

    private void RefreshGrid() => BackupGrid.ItemsSource = MockDataService.Backups.OrderByDescending(b => b.CreatedAt).ToList();

    private void BackupNow_Click(object sender, RoutedEventArgs e)
    {
        var backup = new BackupRecord
        {
            Id = MockDataService.NextId(),
            CreatedAt = DateTime.Now,
            BackupType = "Thủ công",
            FileReference = $"backup_manual_{DateTime.Now:yyyy_MM_dd_HHmmss}.bak",
            Checksum = Guid.NewGuid().ToString("N")[..8] + "...",
            Status = "OK",
            VerifiedAt = DateTime.Now,
            CreatedBy = SessionService.CurrentAccount!.FullName
        };
        MockDataService.Backups.Insert(0, backup);

        MockDataService.AuditLogs.Insert(0, new AuditLogEntry
        {
            Id = MockDataService.NextId(),
            AccountName = SessionService.CurrentAccount!.FullName,
            Action = "Tạo backup thủ công",
            EntityType = "BackupRecord",
            EntityId = backup.FileReference,
            CreatedAt = DateTime.Now,
            Details = "Backup đã tạo và kiểm tra thành công."
        });

        RefreshGrid();
        MessageBox.Show("Đã tạo bản sao lưu mới.", "Thành công", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private void Restore_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement fe || fe.Tag is not BackupRecord backup) return;

        var result = MessageBox.Show(
            $"Khôi phục dữ liệu từ '{backup.FileReference}'? Thao tác này chỉ dành cho Admin và sẽ được ghi audit (BR20).",
            "Xác nhận khôi phục", MessageBoxButton.YesNo, MessageBoxImage.Warning);
        if (result != MessageBoxResult.Yes) return;

        MockDataService.AuditLogs.Insert(0, new AuditLogEntry
        {
            Id = MockDataService.NextId(),
            AccountName = SessionService.CurrentAccount!.FullName,
            Action = "Khôi phục dữ liệu",
            EntityType = "BackupRecord",
            EntityId = backup.FileReference,
            CreatedAt = DateTime.Now,
            Details = $"Khôi phục từ bản sao lưu {backup.FileReference} ({backup.CreatedAt:dd/MM/yyyy HH:mm})."
        });

        MessageBox.Show("Đã thực hiện khôi phục (mô phỏng) — xem chi tiết ở Nhật ký hoạt động.", "Khôi phục hoàn tất", MessageBoxButton.OK, MessageBoxImage.Information);
    }
}
