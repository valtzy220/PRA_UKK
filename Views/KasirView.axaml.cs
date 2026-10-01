using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Threading;
using fitness_gym.Models;
using fitness_gym.Data;

namespace fitness_gym.Views
{
    public partial class KasirView : UserControl
    {
        private User? _currentUser;
        private ObservableCollection<CartItem> _cart;
        private List<Produk> _produkList;
        private decimal _total;
        private DispatcherTimer _clockTimer;

        // Parameterless constructor for XAML designer
        public KasirView()
        {
            InitializeComponent();
            _cart = new ObservableCollection<CartItem>();
            _produkList = new List<Produk>();
            _clockTimer = new DispatcherTimer();
        }

        public KasirView(User user)
        {
            InitializeComponent();
            _currentUser = user;
            _cart = new ObservableCollection<CartItem>();
            _produkList = new List<Produk>();

            SetupUI();
            LoadProduk();
            StartClock();
        }

        private void SetupUI()
        {
            var userNameText = this.FindControl<TextBlock>("UserNameText");
            var userRoleText = this.FindControl<TextBlock>("UserRoleText");
            var cartList = this.FindControl<ItemsControl>("CartList");

            if (userNameText != null && _currentUser != null)
                userNameText.Text = $"Halo, {_currentUser.NamaLengkap}";

            if (userRoleText != null && _currentUser != null)
                userRoleText.Text = _currentUser.RoleDisplay;

            if (cartList != null)
                cartList.ItemsSource = _cart;

            ShowPanel("PosPanel");
        }

        private void LoadProduk()
        {
            _produkList = DatabaseHelper.GetAllProduk(activeOnly: true);
            var produkListControl = this.FindControl<ItemsControl>("ProdukList");
            if (produkListControl != null)
            {
                produkListControl.ItemsSource = _produkList;
            }
        }

        private void StartClock()
        {
            _clockTimer = new DispatcherTimer
            {
                Interval = TimeSpan.FromSeconds(30)
            };
            _clockTimer.Tick += (s, e) => UpdateClock();
            _clockTimer.Start();
            UpdateClock();
        }

        private void UpdateClock()
        {
            var clockText = this.FindControl<TextBlock>("ClockText");
            if (clockText != null)
            {
                clockText.Text = DateTime.Now.ToString("dd MMM yyyy HH:mm");
            }
        }

        private void OnAddProdukClick(object? sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is int produkId)
            {
                var produk = _produkList.FirstOrDefault(p => p.Id == produkId);
                if (produk != null && produk.Stok > 0)
                {
                    // Decrement stock
                    produk.Stok--;
                    produk.StokText = $"Sisa: {produk.Stok}";
                    produk.IsAvailable = produk.Stok > 0;

                    // Add to cart or increment qty
                    var cartItem = _cart.FirstOrDefault(c => c.ProdukId == produkId);
                    if (cartItem != null)
                    {
                        cartItem.Qty++;
                        cartItem.Subtotal = cartItem.Qty * cartItem.HargaSatuan;
                        cartItem.QtyText = $"{cartItem.Qty}x";
                        cartItem.SubtotalFormatted = $"Rp {cartItem.Subtotal:N0}";
                    }
                    else
                    {
                        _cart.Add(new CartItem
                        {
                            ProdukId = produk.Id,
                            Nama = produk.Nama,
                            Emoji = produk.Emoji,
                            HargaSatuan = produk.Harga,
                            Qty = 1,
                            Subtotal = produk.Harga,
                            QtyText = "1x",
                            SubtotalFormatted = $"Rp {produk.Harga:N0}",
                            DisplayName = $"{produk.Emoji} {produk.Nama}"
                        });
                    }

                    UpdateTotal();
                }
            }
        }

        private void OnRemoveCartItemClick(object? sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is int produkId)
            {
                var cartItem = _cart.FirstOrDefault(c => c.ProdukId == produkId);
                if (cartItem != null)
                {
                    // Restore stock
                    var produk = _produkList.FirstOrDefault(p => p.Id == produkId);
                    if (produk != null)
                    {
                        produk.Stok += cartItem.Qty;
                        produk.StokText = $"Sisa: {produk.Stok}";
                        produk.IsAvailable = produk.Stok > 0;
                    }

                    _cart.Remove(cartItem);
                    UpdateTotal();
                }
            }
        }

        private void OnKosongkanClick(object? sender, RoutedEventArgs e)
        {
            foreach (var item in _cart)
            {
                var produk = _produkList.FirstOrDefault(p => p.Id == item.ProdukId);
                if (produk != null)
                {
                    produk.Stok += item.Qty;
                    produk.StokText = $"Sisa: {produk.Stok}";
                    produk.IsAvailable = produk.Stok > 0;
                }
            }

            _cart.Clear();
            UpdateTotal();
        }

        private void UpdateTotal()
        {
            _total = _cart.Sum(c => c.Subtotal);
            
            var totalText = this.FindControl<TextBlock>("TotalText");
            var paymentTotalText = this.FindControl<TextBlock>("PaymentTotalText");
            var cartTitle = this.FindControl<TextBlock>("CartTitle");
            var bayarButton = this.FindControl<Button>("BayarButton");

            if (totalText != null) totalText.Text = $"Rp {_total:N0}";
            if (paymentTotalText != null) paymentTotalText.Text = $"Rp {_total:N0}";
            if (cartTitle != null) cartTitle.Text = $"🛒 Keranjang ({_cart.Sum(c => c.Qty)})";
            if (bayarButton != null) bayarButton.IsEnabled = _total > 0;
        }

        private void OnBayarClick(object? sender, RoutedEventArgs e)
        {
            if (_total > 0)
            {
                ShowPanel("PaymentPanel");
                var bayarInput = this.FindControl<TextBox>("BayarInput");
                if (bayarInput != null)
                {
                    bayarInput.Text = "";
                    bayarInput.Focus();
                }
            }
        }

        private void OnBatalPaymentClick(object? sender, RoutedEventArgs e)
        {
            ShowPanel("PosPanel");
        }

        private void OnBayarTextChanged(object? sender, TextChangedEventArgs e)
        {
            var bayarInput = this.FindControl<TextBox>("BayarInput");
            var kembalianText = this.FindControl<TextBlock>("KembalianText");
            var prosesPaymentButton = this.FindControl<Button>("ProsesPaymentButton");

            if (bayarInput != null && kembalianText != null && prosesPaymentButton != null)
            {
                if (decimal.TryParse(bayarInput.Text, out decimal bayar))
                {
                    decimal kembalian = bayar - _total;
                    if (kembalian >= 0)
                    {
                        kembalianText.Text = $"Rp {kembalian:N0}";
                        kembalianText.Foreground = Avalonia.Media.Brushes.LightGreen;
                        prosesPaymentButton.IsEnabled = true;
                    }
                    else
                    {
                        kembalianText.Text = "Uang tidak cukup";
                        kembalianText.Foreground = Avalonia.Media.Brushes.Red;
                        prosesPaymentButton.IsEnabled = false;
                    }
                }
                else
                {
                    kembalianText.Text = "-";
                    kembalianText.Foreground = Avalonia.Media.Brushes.White;
                    prosesPaymentButton.IsEnabled = false;
                }
            }
        }

        private void OnProsesPaymentClick(object? sender, RoutedEventArgs e)
        {
            var bayarInput = this.FindControl<TextBox>("BayarInput");
            if (bayarInput != null && decimal.TryParse(bayarInput.Text, out decimal bayar) && bayar >= _total)
            {
                decimal kembalian = bayar - _total;
                
                // Prepare Transaction Details
                var details = _cart.Select(c => new DetailTransaksi
                {
                    ProdukId = c.ProdukId,
                    NamaProduk = c.Nama,
                    HargaSatuan = c.HargaSatuan,
                    Qty = c.Qty,
                    Subtotal = c.Subtotal
                }).ToList();

                // Save to Database
                string kodeTransaksi = DatabaseHelper.CreateTransaksi(_currentUser!.Id, _total, bayar, kembalian, details);
                DatabaseHelper.AddLog(_currentUser.Id, "Transaksi", $"Transaksi {kodeTransaksi} - Total: Rp {_total:N0}");

                // Setup Receipt Panel
                this.FindControl<TextBlock>("ReceiptKodeText")!.Text = $"No. Transaksi: {kodeTransaksi}";
                this.FindControl<TextBlock>("ReceiptDateText")!.Text = DateTime.Now.ToString("dd MMM yyyy HH:mm");
                this.FindControl<TextBlock>("ReceiptKasirText")!.Text = $"Kasir: {_currentUser.NamaLengkap}";

                var receiptList = this.FindControl<ItemsControl>("ReceiptList");
                if (receiptList != null)
                {
                    receiptList.ItemsSource = null;
                    receiptList.ItemsSource = _cart.ToList();
                }

                this.FindControl<TextBlock>("ReceiptTotalText")!.Text = $"Rp {_total:N0}";
                this.FindControl<TextBlock>("ReceiptBayarText")!.Text = $"Rp {bayar:N0}";
                this.FindControl<TextBlock>("ReceiptKembalianText")!.Text = $"Rp {kembalian:N0}";

                ShowPanel("ReceiptPanel");
                
                // Clear active cart
                _cart.Clear();
                UpdateTotal();
            }
        }

        private void OnTransaksiBaruClick(object? sender, RoutedEventArgs e)
        {
            ShowPanel("PosPanel");
        }

        private void OnLogoutClick(object? sender, RoutedEventArgs e)
        {
            if (_currentUser != null)
            {
                DatabaseHelper.AddLog(_currentUser.Id, "Logout", "User logout");
            }
            _clockTimer?.Stop();
            MainWindow.Instance?.ShowLogin();
        }

        private void ShowPanel(string panelName)
        {
            var posPanel = this.FindControl<Grid>("PosPanel");
            var paymentPanel = this.FindControl<Grid>("PaymentPanel");
            var receiptPanel = this.FindControl<Grid>("ReceiptPanel");

            if (posPanel != null) posPanel.IsVisible = panelName == "PosPanel";
            if (paymentPanel != null) paymentPanel.IsVisible = panelName == "PaymentPanel";
            if (receiptPanel != null) receiptPanel.IsVisible = panelName == "ReceiptPanel";
        }
    }
}
