using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Threading;
using fitness_gym.Models;
using System;
using System.Collections.ObjectModel;
using System.Linq;

namespace fitness_gym.Views;

public partial class KasirView : UserControl
{
    private DispatcherTimer? _clockTimer;
    private decimal _totalHarga = 0;
    private decimal _jumlahBayar = 0;

    public ObservableCollection<Produk> ListProduk { get; set; } = new();
    public ObservableCollection<CartItem> CartItems { get; set; } = new();

    public KasirView()
    {
        InitializeComponent();

        ProdukList.ItemsSource = ListProduk;
        CartList.ItemsSource = CartItems;

        StartClock();
        LoadSampleData();
    }

// Tambahkan constructor ini:
    public KasirView(object? userOrData) : this()
    {
        if (userOrData != null)
        {
            UserNameText.Text = $"Halo, {userOrData}";
        }
    }

    #region Timer & Initialization
    private void StartClock()
    {
        UpdateClock();
        _clockTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromSeconds(1)
        };
        _clockTimer.Tick += (s, e) => UpdateClock();
        _clockTimer.Start();
    }

    private void UpdateClock()
    {
        ClockText.Text = DateTime.Now.ToString("dd MMM yyyy HH:mm:ss");
    }

    private void LoadSampleData()
    {
        ListProduk.Clear();
        ListProduk.Add(new Produk { Id = 1, Nama = "Whey Protein 1kg", Emoji = "🥤", Harga = 350000, Stok = 10 });
        ListProduk.Add(new Produk { Id = 2, Nama = "Creatine Monohydrate", Emoji = "⚡", Harga = 150000, Stok = 15 });
        ListProduk.Add(new Produk { Id = 3, Nama = "Air Mineral 600ml", Emoji = "💧", Harga = 5000, Stok = 50 });
        ListProduk.Add(new Produk { Id = 4, Nama = "Gym Towel / Handuk", Emoji = "🧹", Harga = 45000, Stok = 8 });
        ListProduk.Add(new Produk { Id = 5, Nama = "BCAA Energy Drink", Emoji = "🧃", Harga = 25000, Stok = 0 });
    }
    #endregion

    #region Event Handlers - Keranjang
    private void OnAddProdukClick(object? sender, RoutedEventArgs e)
    {
        if (sender is Button button && button.Tag is int produkId)
        {
            var produk = ListProduk.FirstOrDefault(p => p.Id == produkId);
            if (produk == null || produk.Stok <= 0) return;

            produk.Stok--;

            var cartItem = CartItems.FirstOrDefault(c => c.ProdukId == produkId);
            if (cartItem != null)
            {
                cartItem.Quantity++;
            }
            else
            {
                CartItems.Add(new CartItem
                {
                    ProdukId = produk.Id,
                    NamaProduk = produk.Nama,
                    Harga = produk.Harga,
                    Quantity = 1
                });
            }

            UpdateCartSummary();
        }
    }

    private void OnRemoveCartItemClick(object? sender, RoutedEventArgs e)
    {
        if (sender is Button button && button.Tag is int produkId)
        {
            var cartItem = CartItems.FirstOrDefault(c => c.ProdukId == produkId);
            if (cartItem == null) return;

            var produk = ListProduk.FirstOrDefault(p => p.Id == produkId);
            if (produk != null)
            {
                produk.Stok += cartItem.Quantity;
            }

            CartItems.Remove(cartItem);
            UpdateCartSummary();
        }
    }

    private void OnKosongkanClick(object? sender, RoutedEventArgs e)
    {
        foreach (var item in CartItems)
        {
            var produk = ListProduk.FirstOrDefault(p => p.Id == item.ProdukId);
            if (produk != null)
            {
                produk.Stok += item.Quantity;
            }
        }

        CartItems.Clear();
        UpdateCartSummary();
    }

    private void UpdateCartSummary()
    {
        _totalHarga = CartItems.Sum(x => x.Subtotal);
        TotalText.Text = $"Rp {_totalHarga:N0}";
        CartTitle.Text = $"🛒 Keranjang ({CartItems.Sum(x => x.Quantity)})";
        BayarButton.IsEnabled = CartItems.Count > 0;
    }
    #endregion

    #region Event Handlers - Panel Pembayaran
    private void OnBayarClick(object? sender, RoutedEventArgs e)
    {
        PaymentTotalText.Text = $"Rp {_totalHarga:N0}";
        BayarInput.Text = string.Empty;
        KembalianText.Text = "-";
        ProsesPaymentButton.IsEnabled = false;

        PosPanel.IsVisible = false;
        PaymentPanel.IsVisible = true;
    }

    private void OnBayarTextChanged(object? sender, TextChangedEventArgs e)
    {
        if (decimal.TryParse(BayarInput.Text, out decimal inputBayar))
        {
            _jumlahBayar = inputBayar;
            decimal kembalian = _jumlahBayar - _totalHarga;

            if (kembalian >= 0)
            {
                KembalianText.Text = $"Rp {kembalian:N0}";
                ProsesPaymentButton.IsEnabled = true;
            }
            else
            {
                KembalianText.Text = "Uang kurang";
                ProsesPaymentButton.IsEnabled = false;
            }
        }
        else
        {
            _jumlahBayar = 0;
            KembalianText.Text = "-";
            ProsesPaymentButton.IsEnabled = false;
        }
    }

    private void OnBatalPaymentClick(object? sender, RoutedEventArgs e)
    {
        PaymentPanel.IsVisible = false;
        PosPanel.IsVisible = true;
    }

    private void OnProsesPaymentClick(object? sender, RoutedEventArgs e)
    {
        decimal kembalian = _jumlahBayar - _totalHarga;

        ReceiptKodeText.Text = $"No. Transaksi: TRX-{DateTime.Now:yyyyMMddHHmmss}";
        ReceiptDateText.Text = $"Tanggal: {DateTime.Now:dd MMM yyyy HH:mm}";
        ReceiptKasirText.Text = $"Kasir: {UserNameText.Text?.Replace("Halo, ", "") ?? "Kasir"}";

        ReceiptList.ItemsSource = new ObservableCollection<CartItem>(CartItems);
        ReceiptTotalText.Text = $"Rp {_totalHarga:N0}";
        ReceiptBayarText.Text = $"Rp {_jumlahBayar:N0}";
        ReceiptKembalianText.Text = $"Rp {kembalian:N0}";

        PaymentPanel.IsVisible = false;
        ReceiptPanel.IsVisible = true;
    }

    private void OnTransaksiBaruClick(object? sender, RoutedEventArgs e)
    {
        CartItems.Clear();
        UpdateCartSummary();

        ReceiptPanel.IsVisible = false;
        PosPanel.IsVisible = true;
    }

    private void OnLogoutClick(object? sender, RoutedEventArgs e)
    {
        // Logika logout
    }
    #endregion
}