using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Input;
using Avalonia.Media;
using System;
using System.Linq;
using System.Collections.ObjectModel;
using System.Collections.Generic;
using fitness_gym.Models;
using fitness_gym.Data;

namespace fitness_gym.Views;

public partial class OwnerView : UserControl
{
    private readonly User _currentUser;

    public ObservableCollection<Produk> ProdukList { get; set; } = new();
    public ObservableCollection<Transaksi> TransaksiList { get; set; } = new();
    public ObservableCollection<DetailTransaksi> DetailTransaksiList { get; set; } = new();
    public ObservableCollection<LogAktivitas> LogList { get; set; } = new();

    public OwnerView() 
    {
        InitializeComponent();
        _currentUser = new User { NamaLengkap = "Owner (Designer)" };
    }

    public OwnerView(User user)
    {
        _currentUser = user;
        InitializeComponent();
        
        UserNameTextBlock.Text = $"Halo, {_currentUser.NamaLengkap}";

        ProdukItemsControl.ItemsSource = ProdukList;
        TransaksiItemsControl.ItemsSource = TransaksiList;
        DetailTransaksiItemsControl.ItemsSource = DetailTransaksiList;
        LogItemsControl.ItemsSource = LogList;

        LoadProdukData();
        SwitchTab(0);
    }

    private void LogoutButton_Click(object? sender, RoutedEventArgs e)
    {
        DatabaseHelper.AddLog(_currentUser.Id, "Logout", "Owner berhasil logout");
        MainWindow.Instance?.ShowLogin();
    }

    private void TabProdukButton_Click(object? sender, RoutedEventArgs e) => SwitchTab(0);
    private void TabLaporanButton_Click(object? sender, RoutedEventArgs e) => SwitchTab(1);
    private void TabLogButton_Click(object? sender, RoutedEventArgs e) => SwitchTab(2);

    private void SwitchTab(int tabIndex)
    {
        TabProdukButton.Background = SolidColorBrush.Parse("#162447");
        TabLaporanButton.Background = SolidColorBrush.Parse("#162447");
        TabLogButton.Background = SolidColorBrush.Parse("#162447");

        ProdukPanel.IsVisible = false;
        LaporanPanel.IsVisible = false;
        LogPanel.IsVisible = false;

        if (tabIndex == 0)
        {
            TabProdukButton.Background = SolidColorBrush.Parse("#e94560");
            ProdukPanel.IsVisible = true;
            LoadProdukData();
        }
        else if (tabIndex == 1)
        {
            TabLaporanButton.Background = SolidColorBrush.Parse("#e94560");
            LaporanPanel.IsVisible = true;
            LoadLaporanData();
        }
        else if (tabIndex == 2)
        {
            TabLogButton.Background = SolidColorBrush.Parse("#e94560");
            LogPanel.IsVisible = true;
            LoadLogData();
        }
    }

    private void LoadProdukData()
    {
        ProdukList.Clear();
        var data = DatabaseHelper.GetAllProduk(false);
        foreach (var item in data)
        {
            ProdukList.Add(item);
        }
    }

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
        TransaksiList.Clear();
        DetailTransaksiList.Clear();
        DetailPanel.IsVisible = false;

        var fromDate = FromDatePicker.SelectedDate?.DateTime;
        var toDate = ToDatePicker.SelectedDate?.DateTime;

        var data = DatabaseHelper.GetTransaksi(fromDate, toDate);
        foreach (var item in data)
        {
            TransaksiList.Add(item);
        }

        CalculateSummary(data);
    }

    private void CalculateSummary(List<Transaksi> data)
    {
        int count = data.Count;
        decimal sum = data.Sum(t => t.Total);
        decimal avg = count > 0 ? sum / count : 0;

        TotalTransaksiText.Text = count.ToString();
        TotalPendapatanText.Text = sum.ToString("C0");
        RataRataText.Text = avg.ToString("C0");
    }

    private void TransaksiRow_PointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (sender is Border border && border.DataContext is Transaksi transaksi)
        {
            LoadTransaksiDetail(transaksi);
        }
    }

    private void LoadTransaksiDetail(Transaksi transaksi)
    {
        DetailTransaksiList.Clear();
        var details = DatabaseHelper.GetDetailTransaksi(transaksi.Id);
        foreach (var d in details)
        {
            DetailTransaksiList.Add(d);
        }
        
        SelectedTransaksiText.Text = $"Detail Transaksi: {transaksi.KodeTransaksi}";
        DetailPanel.IsVisible = true;
    }

    private void RefreshLogButton_Click(object? sender, RoutedEventArgs e)
    {
        LoadLogData();
    }

    private void LoadLogData()
    {
        LogList.Clear();
        var data = DatabaseHelper.GetLogs(100);
        foreach (var item in data)
        {
            LogList.Add(item);
        }
    }
}
