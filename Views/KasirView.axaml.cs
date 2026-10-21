using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Threading;
using fitness_gym.Data;
using fitness_gym.Models;

namespace fitness_gym.Views;

public partial class KasirView : UserControl
{
    private readonly User _currentUser;
    private DispatcherTimer? _clockTimer;
    private decimal _totalHarga = 0;
    private decimal _diskonMember = 0;
    private decimal _jumlahBayar = 0;
    private string _selectedCategory = "Semua";
    private string _searchQuery = "";
    
    private Member? _selectedMember; 
    private string _namaCustomer = ""; 

    private List<Produk> _allProduk = new();
    public ObservableCollection<Produk> DisplayedProdukList { get; set; } = new();
    public ObservableCollection<CartItem> CartItems { get; set; } = new();

    public KasirView() : this(new User { Id = 1, NamaLengkap = "Kasir (Default)", Role = "kasir" })
    {
    }

    public KasirView(User? user)
    {
        InitializeComponent();
        _currentUser = user ?? new User { Id = 1, NamaLengkap = "Kasir", Role = "kasir" };

        UserNameText.Text = $"Kasir: {_currentUser.NamaLengkap}";

        ProdukItemsControl.ItemsSource = DisplayedProdukList;
        CartItemsControl.ItemsSource = CartItems;

        StartClock();
        LoadProductsFromDatabase();
    }

    public KasirView(object? userOrData) : this(userOrData as User)
    {
    }

    #region Clock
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
    #endregion

    #region Data Loading & Filtering
    private void LoadProductsFromDatabase()
    {
        try
        {
            _allProduk = DatabaseHelper.GetAllProduk(activeOnly: true);
            ApplyFilter();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error loading products: {ex.Message}");
        }
    }

    private void ApplyFilter()
    {
        DisplayedProdukList.Clear();
        var query = _allProduk.AsEnumerable();

        if (!string.IsNullOrWhiteSpace(_selectedCategory) && _selectedCategory != "Semua")
        {
            query = query.Where(p => string.Equals(p.Kategori, _selectedCategory, StringComparison.OrdinalIgnoreCase));
        }

        if (!string.IsNullOrWhiteSpace(_searchQuery))
        {
            query = query.Where(p => p.Nama.Contains(_searchQuery, StringComparison.OrdinalIgnoreCase));
        }

        foreach (var p in query)
        {
            DisplayedProdukList.Add(p);
        }
    }

    private void OnSearchTextChanged(object? sender, TextChangedEventArgs e)
    {
        _searchQuery = TxtSearchProduk.Text?.Trim() ?? "";
        ApplyFilter();
    }

    private void OnCategoryClick(object? sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is string category)
        {
            _selectedCategory = category;

            // Reset semua tombol kategori ke warna default
            BtnCatAll.Background = SolidColorBrush.Parse("#F1F5F9");
            BtnCatAll.Foreground = SolidColorBrush.Parse("#475569");
            BtnCatMember.Background = SolidColorBrush.Parse("#F1F5F9");
            BtnCatMember.Foreground = SolidColorBrush.Parse("#475569");
            BtnCatSuplemen.Background = SolidColorBrush.Parse("#F1F5F9");
            BtnCatSuplemen.Foreground = SolidColorBrush.Parse("#475569");
            BtnCatMinuman.Background = SolidColorBrush.Parse("#F1F5F9");
            BtnCatMinuman.Foreground = SolidColorBrush.Parse("#475569");
            BtnCatAksesoris.Background = SolidColorBrush.Parse("#F1F5F9");
            BtnCatAksesoris.Foreground = SolidColorBrush.Parse("#475569");
            
            if (this.FindControl<Button>("BtnCatLayanan") is Button btnLayanan)
            {
                btnLayanan.Background = SolidColorBrush.Parse("#F1F5F9");
                btnLayanan.Foreground = SolidColorBrush.Parse("#475569");
            }

            // Aktifkan tombol yang diklik
            btn.Background = SolidColorBrush.Parse("#111827");
            btn.Foreground = SolidColorBrush.Parse("#FFFFFF");

            ApplyFilter();
        }
    }
    #endregion

    #region Cart Operations
    private void OnAddProdukClick(object? sender, RoutedEventArgs e)
    {
        if (sender is Button button && button.Tag is int produkId)
        {
            var produk = _allProduk.FirstOrDefault(p => p.Id == produkId);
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

    private void OnIncreaseCartItemClick(object? sender, RoutedEventArgs e)
    {
        if (sender is Button button && button.Tag is int produkId)
        {
            var produk = _allProduk.FirstOrDefault(p => p.Id == produkId);
            if (produk == null || produk.Stok <= 0) return;

            produk.Stok--;
            var cartItem = CartItems.FirstOrDefault(c => c.ProdukId == produkId);
            if (cartItem != null)
            {
                cartItem.Quantity++;
            }

            UpdateCartSummary();
        }
    }

    private void OnDecreaseCartItemClick(object? sender, RoutedEventArgs e)
    {
        if (sender is Button button && button.Tag is int produkId)
        {
            var cartItem = CartItems.FirstOrDefault(c => c.ProdukId == produkId);
            if (cartItem == null) return;

            var produk = _allProduk.FirstOrDefault(p => p.Id == produkId);
            if (produk != null)
            {
                produk.Stok++;
            }

            if (cartItem.Quantity > 1)
            {
                cartItem.Quantity--;
            }
            else
            {
                CartItems.Remove(cartItem);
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

            var produk = _allProduk.FirstOrDefault(p => p.Id == produkId);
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
            var produk = _allProduk.FirstOrDefault(p => p.Id == item.ProdukId);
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
        decimal subtotal = 0;

        foreach (var item in CartItems)
        {
            var produk = _allProduk.FirstOrDefault(p => p.Id == item.ProdukId);
            decimal hargaSatuan = item.Harga;

            // Jika member aktif, harga Gym Harian otomatis menjadi 0 (gratis)
            if (_selectedMember != null && produk != null && 
                string.Equals(produk.Nama, "Gym Harian", StringComparison.OrdinalIgnoreCase))
            {
                hargaSatuan = 0; 
            }

            subtotal += hargaSatuan * item.Quantity;
        }

        _diskonMember = 0; // Sesuaikan jika ada logika diskon khusus member
        _totalHarga = subtotal - _diskonMember;

        TotalText.Text = $"Rp {_totalHarga:N0}";
        int totalQty = CartItems.Sum(x => x.Quantity);
        CartTitle.Text = $"Keranjang ({totalQty})";
        BayarButton.IsEnabled = CartItems.Count > 0;
    }
    #endregion

    #region Member & Customer Operations
    private void OnCekMemberClick(object? sender, RoutedEventArgs e)
    {
        string keyword = TxtMemberSearch.Text?.Trim() ?? "";

        if (string.IsNullOrEmpty(keyword))
        {
            ResetMemberSelection();
            return;
        }

        var member = DatabaseHelper.GetMemberByIdOrPhone(keyword);

        if (member != null && member.IsActive)
        {
            _selectedMember = member;
            
            _namaCustomer = member.Nama;
            TxtCustomerNama.Text = _namaCustomer;
            TxtCustomerNama.IsEnabled = false;

            TxtMemberNama.Text = member.Nama;
            TxtMemberStatus.Text = $"Member Aktif s/d {member.TanggalExpired:dd MMM yyyy} (Gym Harian Gratis)";
            MemberStatusCard.IsVisible = true;
        }
        else
        {
            ResetMemberSelection();
            TxtMemberSearch.Watermark = "Member tidak ditemukan / Tidak aktif!";
        }

        UpdateCartSummary();
    }

    private void OnHapusMemberClick(object? sender, RoutedEventArgs e)
    {
        ResetMemberSelection();
        UpdateCartSummary();
    }

    private void ResetMemberSelection()
    {
        _selectedMember = null;
        _namaCustomer = "";
        
        TxtMemberSearch.Text = string.Empty;
        TxtMemberSearch.Watermark = "Masukkan Kode / No. HP Member";
        MemberStatusCard.IsVisible = false;

        TxtCustomerNama.Text = string.Empty;
        TxtCustomerNama.IsEnabled = true;
    }

    private void OnCustomerNamaChanged(object? sender, TextChangedEventArgs e)
    {
        if (_selectedMember == null)
        {
            _namaCustomer = TxtCustomerNama.Text?.Trim() ?? "";
        }
    }

    private void OnTambahMemberClick(object? sender, RoutedEventArgs e)
    {
        TxtRegNama.Text = string.Empty;
        TxtRegNoHp.Text = string.Empty;
        TxtRegError.IsVisible = false;
        RegisterMemberOverlay.IsVisible = true;
    }

    private void OnBatalRegisterMemberClick(object? sender, RoutedEventArgs e)
    {
        RegisterMemberOverlay.IsVisible = false;
    }

    private void OnSimpanMemberClick(object? sender, RoutedEventArgs e)
    {
        string nama = TxtRegNama.Text?.Trim() ?? "";
        string noHp = TxtRegNoHp.Text?.Trim() ?? "";

        if (string.IsNullOrEmpty(nama) || string.IsNullOrEmpty(noHp))
        {
            TxtRegError.Text = "Nama dan No. HP wajib diisi!";
            TxtRegError.IsVisible = true;
            return;
        }

        try
        {
            int newMemberId = DatabaseHelper.AddMember(nama, noHp);
            DatabaseHelper.AddLog(_currentUser.Id, "Registrasi Member", $"Mendaftarkan member baru: {nama} ({noHp})");

            RegisterMemberOverlay.IsVisible = false;

            TxtMemberSearch.Text = noHp;
            OnCekMemberClick(null, new RoutedEventArgs());
        }
        catch (Exception ex)
        {
            TxtRegError.Text = $"Gagal menyimpan: {ex.Message}";
            TxtRegError.IsVisible = true;
        }
    }
    #endregion

    #region Payment Operations
    private void OnBayarClick(object? sender, RoutedEventArgs e)
    {
        if (CartItems.Count == 0) return;

        bool adaProdukMembership = CartItems.Any(item =>
        {
            var prod = _allProduk.FirstOrDefault(p => p.Id == item.ProdukId);
            return prod != null && string.Equals(prod.Kategori, "Membership", StringComparison.OrdinalIgnoreCase);
        });

        if (adaProdukMembership && _selectedMember == null)
        {
            TxtRegNama.Text = string.Empty;
            TxtRegNoHp.Text = string.Empty;
            TxtRegError.Text = "Produk kategori 'Membership' wajib mendaftarkan/memilih Member!";
            TxtRegError.IsVisible = true;
            RegisterMemberOverlay.IsVisible = true;
            return;
        }

        _namaCustomer = TxtCustomerNama.Text?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(_namaCustomer))
        {
            TxtCustomerNama.Watermark = "WAJIB ISI NAMA CUSTOMER!";
            TxtCustomerNama.Focus();
            return;
        }

        PaymentTotalText.Text = $"Rp {_totalHarga:N0}";
        BayarInput.Text = string.Empty;
        KembalianText.Text = "Rp 0";
        KembalianBorder.IsVisible = true;
        KurangBorder.IsVisible = false;
        ProsesPaymentButton.IsEnabled = false;

        PaymentOverlay.IsVisible = true;
    }

    private void OnQuickCashClick(object? sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is string tag)
        {
            if (tag == "PAS")
            {
                BayarInput.Text = _totalHarga.ToString("F0");
            }
            else if (decimal.TryParse(tag, out decimal quickVal))
            {
                BayarInput.Text = quickVal.ToString("F0");
            }
        }
    }

    private void OnBayarTextChanged(object? sender, TextChangedEventArgs e)
    {
        string raw = BayarInput.Text?.Trim().Replace(".", "").Replace(",", "") ?? "";
        if (decimal.TryParse(raw, out decimal inputBayar))
        {
            _jumlahBayar = inputBayar;
            decimal selisih = _jumlahBayar - _totalHarga;

            if (selisih >= 0)
            {
                KembalianText.Text = $"Rp {selisih:N0}";
                KembalianBorder.IsVisible = true;
                KurangBorder.IsVisible = false;
                ProsesPaymentButton.IsEnabled = true;
            }
            else
            {
                KurangText.Text = $"Uang kurang Rp {Math.Abs(selisih):N0}";
                KembalianBorder.IsVisible = false;
                KurangBorder.IsVisible = true;
                ProsesPaymentButton.IsEnabled = false;
            }
        }
        else
        {
            _jumlahBayar = 0;
            KembalianText.Text = "Rp 0";
            KembalianBorder.IsVisible = true;
            KurangBorder.IsVisible = false;
            ProsesPaymentButton.IsEnabled = false;
        }
    }

    private void OnBatalPaymentClick(object? sender, RoutedEventArgs e)
    {
        PaymentOverlay.IsVisible = false;
    }

    private void OnProsesPaymentClick(object? sender, RoutedEventArgs e)
    {
        if (CartItems.Count == 0 || _jumlahBayar < _totalHarga) return;

        decimal kembalian = _jumlahBayar - _totalHarga;

        try
        {
            var details = CartItems.Select(item => new DetailTransaksi
            {
                ProdukId = item.ProdukId,
                NamaProduk = item.NamaProduk,
                HargaSatuan = (_selectedMember != null && string.Equals(item.NamaProduk, "Gym Harian", StringComparison.OrdinalIgnoreCase)) ? 0 : item.Harga,
                Qty = item.Quantity,
                Subtotal = (_selectedMember != null && string.Equals(item.NamaProduk, "Gym Harian", StringComparison.OrdinalIgnoreCase)) ? 0 : item.Subtotal
            }).ToList();

            int? memberId = _selectedMember?.Id;
            string kodeTrx = DatabaseHelper.CreateTransaksi(_currentUser.Id, _totalHarga, _jumlahBayar, kembalian, details, memberId);

            DatabaseHelper.AddLog(_currentUser.Id, "Transaksi Baru", $"Membuat transaksi {kodeTrx} a.n {_namaCustomer} senilai Rp {_totalHarga:N0}");

            ReceiptKodeText.Text = kodeTrx;
            ReceiptDateText.Text = DateTime.Now.ToString("dd MMM yyyy HH:mm");
            
            string statusMemberText = _selectedMember != null ? $"Member: {_selectedMember.Nama}" : $"Pelanggan: {_namaCustomer}";

            ReceiptKasirText.Text = $"{_currentUser.NamaLengkap} | {statusMemberText}";

            ReceiptItemsControl.ItemsSource = new ObservableCollection<CartItem>(CartItems.Select(c => new CartItem
            {
                NamaProduk = c.NamaProduk,
                Quantity = c.Quantity,
                Harga = (_selectedMember != null && string.Equals(c.NamaProduk, "Gym Harian", StringComparison.OrdinalIgnoreCase)) ? 0 : c.Harga
            }));

            ReceiptTotalText.Text = $"Rp {_totalHarga:N0}";
            ReceiptBayarText.Text = $"Rp {_jumlahBayar:N0}";
            ReceiptKembalianText.Text = $"Rp {kembalian:N0}";

            PaymentOverlay.IsVisible = false;
            ReceiptOverlay.IsVisible = true;
        }
        catch (Exception ex)
        {
            KurangText.Text = $"Gagal memproses transaksi: {ex.Message}";
            KurangBorder.IsVisible = true;
        }
    }
    #endregion

    #region Receipt Operations
    private void OnCetakStrukClick(object? sender, RoutedEventArgs e)
    {
        if (sender is Button btn)
        {
            btn.Content = "Struk Dicetak ✓";
            btn.IsEnabled = false;
        }
    }

    private void OnTransaksiBaruClick(object? sender, RoutedEventArgs e)
    {
        CartItems.Clear();
        ResetMemberSelection();
        UpdateCartSummary();

        ReceiptOverlay.IsVisible = false;
        LoadProductsFromDatabase();
    }
    #endregion

    private void OnLogoutClick(object? sender, RoutedEventArgs e)
    {
        DatabaseHelper.AddLog(_currentUser.Id, "Logout", "Kasir logout dari sistem");
        MainWindow.Instance?.ShowLogin();
    }
}