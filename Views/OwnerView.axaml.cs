using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Data.Converters;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using fitness_gym.Data;
using fitness_gym.Models;

// Alias untuk menghindari konflik nama antara QuestPDF dan Avalonia
using QColors = QuestPDF.Helpers.Colors;

namespace fitness_gym.Views;

public partial class OwnerView : UserControl
{
    private readonly User _currentUser;

    private List<Produk> _allProduk = new();
    private List<Transaksi> _allTransaksi = new();
    private List<LogAktivitas> _allLogs = new();

    public ObservableCollection<Produk> DisplayedProdukList { get; set; } = new();
    public ObservableCollection<Transaksi> DisplayedTransaksiList { get; set; } = new();
    public ObservableCollection<DetailTransaksi> ModalDetailItems { get; set; } = new();
    public ObservableCollection<LogAktivitas> DisplayedLogList { get; set; } = new();

    public OwnerView() : this(new User { Id = 0, NamaLengkap = "Owner (Default)", Role = "owner" })
    {
    }

    public OwnerView(User user)
    {
        _currentUser = user ?? new User { Id = 0, NamaLengkap = "Owner", Role = "owner" };

        // Inisialisasi Lisensi QuestPDF
        QuestPDF.Settings.License = LicenseType.Community;

        InitializeComponent();

        UserNameTextBlock.Text = $"Halo, {_currentUser.NamaLengkap}";

        ProdukItemsControl.ItemsSource = DisplayedProdukList;
        TransaksiItemsControl.ItemsSource = DisplayedTransaksiList;
        ModalDetailItemsControl.ItemsSource = ModalDetailItems;
        LogItemsControl.ItemsSource = DisplayedLogList;

        SwitchTab(0);
    }

    #region Tab Navigation
    private void TabProdukButton_Click(object? sender, RoutedEventArgs e) => SwitchTab(0);
    private void TabLaporanButton_Click(object? sender, RoutedEventArgs e) => SwitchTab(1);
    private void TabLogButton_Click(object? sender, RoutedEventArgs e) => SwitchTab(2);

    private void SwitchTab(int tabIndex)
    {
        TabProdukButton.Classes.Remove("activeTab");
        TabLaporanButton.Classes.Remove("activeTab");
        TabLogButton.Classes.Remove("activeTab");

        ProdukPanel.IsVisible = false;
        LaporanPanel.IsVisible = false;
        LogPanel.IsVisible = false;

        if (tabIndex == 0)
        {
            TabProdukButton.Classes.Add("activeTab");
            ProdukPanel.IsVisible = true;
            LoadProdukData();
        }
        else if (tabIndex == 1)
        {
            TabLaporanButton.Classes.Add("activeTab");
            LaporanPanel.IsVisible = true;
            LoadLaporanData();
        }
        else if (tabIndex == 2)
        {
            TabLogButton.Classes.Add("activeTab");
            LogPanel.IsVisible = true;
            LoadLogData();
        }
    }
    #endregion

    #region Tab 1: Pengecekan Data Produk
    private void RefreshOwnerProduk_Click(object? sender, RoutedEventArgs e)
    {
        LoadProdukData();
    }

    private void LoadProdukData()
    {
        try
        {
            _allProduk = DatabaseHelper.GetAllProduk(activeOnly: false);
            ApplyOwnerProdukFilter();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error loading produk: {ex.Message}");
        }
    }

    private void ApplyOwnerProdukFilter()
    {
        DisplayedProdukList.Clear();
        var query = _allProduk.AsEnumerable();

        string search = TxtSearchOwnerProduk?.Text?.Trim() ?? "";
        if (!string.IsNullOrEmpty(search))
        {
            query = query.Where(p => p.Nama.Contains(search, StringComparison.OrdinalIgnoreCase));
        }

        if (CboOwnerFilterKategori?.SelectedItem is ComboBoxItem item && item.Content is string kat && kat != "Semua Kategori")
        {
            query = query.Where(p => string.Equals(p.Kategori, kat, StringComparison.OrdinalIgnoreCase));
        }

        foreach (var p in query)
        {
            DisplayedProdukList.Add(p);
        }
    }

    private void OnOwnerSearchProdukChanged(object? sender, TextChangedEventArgs e)
    {
        ApplyOwnerProdukFilter();
    }

    private void OnOwnerFilterKategoriChanged(object? sender, SelectionChangedEventArgs e)
    {
        ApplyOwnerProdukFilter();
    }
    #endregion

    #region Tab 2: Laporan Transaksi
    private void FilterButton_Click(object? sender, RoutedEventArgs e)
    {
        LoadLaporanData();
    }

    private void ResetButton_Click(object? sender, RoutedEventArgs e)
    {
        FromDatePicker.SelectedDate = null;
        ToDatePicker.SelectedDate = null;
        LoadLaporanData();
    }

    private void LoadLaporanData()
    {
        try
        {
            DisplayedTransaksiList.Clear();

            DateTime? fromDate = FromDatePicker.SelectedDate?.DateTime;
            DateTime? toDate = ToDatePicker.SelectedDate?.DateTime;

            _allTransaksi = DatabaseHelper.GetTransaksi(fromDate, toDate);

            foreach (var trx in _allTransaksi)
            {
                DisplayedTransaksiList.Add(trx);
            }

            CalculateSummary(_allTransaksi);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error loading transaksi: {ex.Message}");
        }
    }

    private void CalculateSummary(List<Transaksi> data)
    {
        int count = data.Count;
        decimal sum = data.Sum(t => t.Total);
        decimal avg = count > 0 ? sum / count : 0;

        TotalTransaksiText.Text = count.ToString("N0");
        TotalPendapatanText.Text = $"Rp {sum:N0}";
        RataRataText.Text = $"Rp {avg:N0}";
    }

    private void OnLihatDetailClick(object? sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.DataContext is Transaksi trx)
        {
            OpenDetailModal(trx);
        }
    }

    private void OpenDetailModal(Transaksi trx)
    {
        ModalDetailKodeText.Text = $"Detail Transaksi: {trx.KodeTransaksi}";
        ModalDetailMetaText.Text = $"Tanggal: {trx.TanggalFormatted} | Kasir: {trx.NamaKasir}";

        ModalDetailItems.Clear();
        var details = DatabaseHelper.GetDetailTransaksi(trx.Id);
        foreach (var item in details)
        {
            ModalDetailItems.Add(item);
        }

        ModalDetailTotalText.Text = trx.TotalFormatted;
        ModalDetailBayarText.Text = trx.BayarFormatted;
        ModalDetailKembalianText.Text = trx.KembalianFormatted;

        DetailModalOverlay.IsVisible = true;
    }

    private void OnCloseDetailModal_Click(object? sender, RoutedEventArgs e)
    {
        DetailModalOverlay.IsVisible = false;
    }

    private void OnCetakUlangStruk_Click(object? sender, RoutedEventArgs e)
    {
        if (sender is Button btn)
        {
            btn.Content = "Struk Dicetak Ulang ✓";
            btn.IsEnabled = false;
        }
    }

    private async void CetakLaporanPdf_Click(object? sender, RoutedEventArgs e)
    {
        var btn = sender as Button;
        object? originalContent = btn?.Content;

        // Tampilkan status di tombol, lalu kembalikan ke isi semula setelah 3 detik
        async Task Status(string msg)
        {
            if (btn == null) return;
            btn.Content = msg;
            await Task.Delay(3000);
            btn.Content = originalContent;
        }

        try
        {
            // 1. Ambil SEMUA data dulu (di luar lambda QuestPDF)
            DateTime? fromDate = FromDatePicker.SelectedDate?.DateTime;
            DateTime? toDate = ToDatePicker.SelectedDate?.DateTime;
            var transaksiList = DatabaseHelper.GetTransaksi(fromDate, toDate);

            if (transaksiList == null || transaksiList.Count == 0)
            {
                await Status("Tidak ada data transaksi");
                return;
            }

            var detailMap = transaksiList.ToDictionary(
                t => t.Id,
                t => DatabaseHelper.GetDetailTransaksi(t.Id)?.ToList() ?? new List<DetailTransaksi>());

            string periode = $"Periode: {(FromDatePicker.SelectedDate?.ToString("dd/MM/yyyy") ?? "Awal")} s/d {(ToDatePicker.SelectedDate?.ToString("dd/MM/yyyy") ?? "Sekarang")}";
            decimal totalPendapatan = transaksiList.Sum(t => t.Total);

            // 2. Buat PDF jadi byte[] (tanpa FontFamily("Arial"))
            byte[] pdfBytes = Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.Margin(2, Unit.Centimetre);
                    page.PageColor(QColors.White);
                    page.DefaultTextStyle(x => x.FontSize(10));

                    page.Header().Column(col =>
                    {
                        col.Item().Text("LAPORAN TRANSAKSI FITNESS GYM").Bold().FontSize(16).FontColor(QColors.Blue.Medium);
                        col.Item().Text(periode).FontSize(11).FontColor(QColors.Grey.Darken1);
                        col.Item().PaddingVertical(5).LineHorizontal(1).LineColor(QColors.Grey.Lighten1);
                    });

                    page.Content().PaddingVertical(10).Column(col =>
                    {
                        foreach (var trx in transaksiList)
                        {
                            var details = detailMap[trx.Id];

                            col.Item().PaddingTop(10).Background(QColors.Grey.Lighten4).Padding(8).Column(trxCol =>
                            {
                                trxCol.Item().Row(row =>
                                {
                                    row.RelativeItem().Text($"Kode: {trx.KodeTransaksi ?? "-"}").Bold();
                                    row.RelativeItem().Text($"Tgl: {trx.TanggalFormatted ?? "-"}");
                                    row.RelativeItem().Text($"Kasir: {trx.NamaKasir ?? "-"}");
                                });

                                trxCol.Item().PaddingVertical(3).LineHorizontal(0.5f).LineColor(QColors.Grey.Medium);

                                trxCol.Item().Table(table =>
                                {
                                    table.ColumnsDefinition(c =>
                                    {
                                        c.RelativeColumn(3);
                                        c.RelativeColumn(1);
                                        c.RelativeColumn(2);
                                        c.RelativeColumn(2);
                                    });

                                    table.Header(h =>
                                    {
                                        h.Cell().Text("Produk").Bold().FontSize(9);
                                        h.Cell().Text("Qty").Bold().FontSize(9);
                                        h.Cell().Text("Harga").Bold().FontSize(9);
                                        h.Cell().Text("Subtotal").Bold().FontSize(9);
                                    });

                                    foreach (var item in details)
                                    {
                                        table.Cell().Text(item.NamaProduk ?? "-").FontSize(9);
                                        table.Cell().Text(item.Qty.ToString()).FontSize(9);
                                        table.Cell().Text($"Rp {item.HargaSatuan:N0}").FontSize(9);
                                        table.Cell().Text($"Rp {item.Subtotal:N0}").FontSize(9);
                                    }
                                });

                                trxCol.Item().AlignRight().PaddingTop(4)
                                    .Text($"Total Transaksi: {trx.TotalFormatted ?? "Rp 0"}").Bold();
                            });
                        }

                        col.Item().PaddingTop(20).Background(QColors.Blue.Lighten5).Padding(10).Column(s =>
                        {
                            s.Item().Text("RINGKASAN LAPORAN").Bold().FontSize(12);
                            s.Item().Text($"Total Seluruh Transaksi: {transaksiList.Count} transaksi");
                            s.Item().Text($"Total Pendapatan: Rp {totalPendapatan:N0}").Bold().FontSize(12).FontColor(QColors.Green.Darken2);
                        });
                    });

                    page.Footer().AlignCenter().Text(x =>
                    {
                        x.Span("Halaman ");
                        x.CurrentPageNumber();
                        x.Span(" dari ");
                        x.TotalPages();
                    });
                });
            }).GeneratePdf();

            // 3. Simpan lewat dialog Save (tidak bergantung folder Desktop)
            var top = TopLevel.GetTopLevel(this);
            if (top == null)
            {
                await Status("Gagal: window tidak ditemukan");
                return;
            }

            var file = await top.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
            {
                Title = "Simpan Laporan PDF",
                SuggestedFileName = $"Laporan_Transaksi_{DateTime.Now:yyyyMMdd_HHmmss}.pdf",
                DefaultExtension = "pdf",
                FileTypeChoices = new[] { FilePickerFileTypes.Pdf }
            });

            if (file == null) return; // user membatalkan dialog

            await using (var stream = await file.OpenWriteAsync())
            {
                await stream.WriteAsync(pdfBytes, 0, pdfBytes.Length);
                await stream.FlushAsync();
            }

            await Status("PDF Tersimpan ✓");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"GAGAL CETAK PDF: {ex}");
            await Status("Gagal: " + ex.Message);
        }
    }
    #endregion

    #region Tab 3: Log Aktivitas
    private void RefreshLogButton_Click(object? sender, RoutedEventArgs e)
    {
        LoadLogData();
    }

    private void LoadLogData()
    {
        try
        {
            _allLogs = DatabaseHelper.GetLogs(100);
            ApplyLogFilter();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error loading logs: {ex.Message}");
        }
    }

    private void ApplyLogFilter()
    {
        DisplayedLogList.Clear();
        var query = _allLogs.AsEnumerable();

        string search = TxtSearchLog?.Text?.Trim() ?? "";
        if (!string.IsNullOrEmpty(search))
        {
            query = query.Where(l => l.NamaUser.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                                     l.Aksi.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                                     l.Keterangan.Contains(search, StringComparison.OrdinalIgnoreCase));
        }

        if (CboRoleLog?.SelectedItem is ComboBoxItem item && item.Content is string role && role != "Semua Role")
        {
            query = query.Where(l => string.Equals(l.Role, role, StringComparison.OrdinalIgnoreCase));
        }

        foreach (var l in query)
        {
            DisplayedLogList.Add(l);
        }
    }

    private void OnSearchLogChanged(object? sender, TextChangedEventArgs e)
    {
        ApplyLogFilter();
    }

    private void OnRoleLogChanged(object? sender, SelectionChangedEventArgs e)
    {
        ApplyLogFilter();
    }
    #endregion

    private void LogoutButton_Click(object? sender, RoutedEventArgs e)
    {
        DatabaseHelper.AddLog(_currentUser.Id, "Logout", "Owner logout dari sistem");
        MainWindow.Instance?.ShowLogin();
    }
}