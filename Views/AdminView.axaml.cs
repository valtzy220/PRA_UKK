using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Data.Converters;
using Avalonia.Interactivity;
using Avalonia.Media;
using fitness_gym.Data;
using fitness_gym.Models;

namespace fitness_gym.Views
{
    public class StatusBgConverter : IValueConverter
    {
        public static readonly StatusBgConverter Instance = new();

        public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            bool isActive = value is bool b && b;
            return isActive ? Color.Parse("#DCFCE7") : Color.Parse("#FEE2E2");
        }

        public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
            => throw new NotImplementedException();
    }

    public class StatusFgConverter : IValueConverter
    {
        public static readonly StatusFgConverter Instance = new();

        public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            bool isActive = value is bool b && b;
            return isActive ? Color.Parse("#166534") : Color.Parse("#991B1B");
        }

        public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
            => throw new NotImplementedException();
    }

    public class ProdukViewModel
    {
        public Produk Original { get; set; }
        public int Id => Original.Id;
        public string Nama => Original.Nama;
        public string Kategori => Original.Kategori;
        public string HargaFormatted => Original.HargaFormatted;
        public string StokText => Original.StokText;
        public bool IsActive => Original.IsActive;
        public string StatusText => IsActive ? "Aktif" : "Nonaktif";
        public string ToggleStatusText => IsActive ? "Nonaktifkan" : "Aktifkan";

        public ProdukViewModel(Produk p) { Original = p; }
    }

    public class UserViewModel
    {
        public User Original { get; set; }
        public int Id => Original.Id;
        public string Username => Original.Username;
        public string NamaLengkap => Original.NamaLengkap;
        public string RoleDisplay => Original.RoleDisplay;
        public bool IsActive => Original.IsActive;
        public string StatusDisplay => Original.StatusDisplay;
        public string ToggleStatusText => IsActive ? "Nonaktifkan" : "Aktifkan";
        public bool CanEdit => Original.Role != "owner";

        public UserViewModel(User u) { Original = u; }
    }

    public partial class AdminView : UserControl
    {
        private readonly User _currentUser;
        private int? _editingProdukId = null;
        private int? _editingUserId = null;

        private List<Produk> _cachedProdukList = new();
        private List<User> _cachedUserList = new();

        public AdminView() : this(new User { Id = 0, NamaLengkap = "Administrator", Role = "admin" })
        {
        }

        public AdminView(User user)
        {
            _currentUser = user ?? new User { Id = 0, NamaLengkap = "Administrator", Role = "admin" };
            InitializeComponent();

            // Pindahkan inisialisasi tampilan ke event Loaded
            this.Loaded += OnAdminViewLoaded;
        }

        private void OnAdminViewLoaded(object? sender, RoutedEventArgs e)
        {
            if (UserNameText != null)
            {
                UserNameText.Text = $"Halo, {_currentUser.NamaLengkap}";
            }

            ShowProductsTab(null, null);
        }

        #region Tab Switching
        private void ShowProductsTab(object? sender, RoutedEventArgs? e)
        {
            if (BtnTabProduk == null || BtnTabUser == null || PanelProduk == null || PanelUser == null) return;

            BtnTabProduk.Classes.Add("activeTab");
            BtnTabUser.Classes.Remove("activeTab");

            PanelProduk.IsVisible = true;
            PanelUser.IsVisible = false;

            RefreshProducts(null, null);
        }

        private void ShowUsersTab(object? sender, RoutedEventArgs? e)
        {
            if (BtnTabProduk == null || BtnTabUser == null || PanelProduk == null || PanelUser == null) return;

            BtnTabUser.Classes.Add("activeTab");
            BtnTabProduk.Classes.Remove("activeTab");

            PanelUser.IsVisible = true;
            PanelProduk.IsVisible = false;

            RefreshUsers(null, null);
        }
        #endregion

        #region Produk Management
        public void RefreshProducts(object? sender, RoutedEventArgs? e)
        {
            try
            {
                _cachedProdukList = DatabaseHelper.GetAllProduk(false);
                ApplyProductFilter();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error refresh produk: {ex.Message}");
            }
        }

        private void ApplyProductFilter()
        {
            if (ProductsList == null) return;

            var query = _cachedProdukList.AsEnumerable();

            string search = TxtSearchProduk?.Text?.Trim() ?? "";
            if (!string.IsNullOrEmpty(search))
            {
                query = query.Where(p => p.Nama.Contains(search, StringComparison.OrdinalIgnoreCase));
            }

            if (CboFilterKategori?.SelectedItem is ComboBoxItem item && item.Content is string kat && kat != "Semua Kategori")
            {
                query = query.Where(p => string.Equals(p.Kategori, kat, StringComparison.OrdinalIgnoreCase));
            }

            ProductsList.ItemsSource = query.Select(p => new ProdukViewModel(p)).ToList();
        }

        private void OnSearchProdukChanged(object? sender, TextChangedEventArgs e)
        {
            ApplyProductFilter();
        }

        private void OnFilterKategoriChanged(object? sender, SelectionChangedEventArgs e)
        {
            ApplyProductFilter();
        }

        private void OnAddProdukClick(object? sender, RoutedEventArgs e)
        {
            _editingProdukId = null;
            TitleProdukForm.Text = "Tambah Produk Baru";
            TxtProdukNama.Text = "";
            TxtProdukHarga.Text = "";
            TxtProdukStok.Text = "";
            CboProdukKategori.SelectedIndex = 0;

            ErrorProdukBorder.IsVisible = false;
            OverlayProduk.IsVisible = true;
        }

        private void OnEditProdukClick(object? sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.DataContext is ProdukViewModel p)
            {
                _editingProdukId = p.Id;
                TitleProdukForm.Text = "Edit Data Produk";
                TxtProdukNama.Text = p.Nama;
                TxtProdukHarga.Text = p.Original.Harga.ToString("F0");
                TxtProdukStok.Text = p.Original.Stok.ToString();

                for (int i = 0; i < CboProdukKategori.ItemCount; i++)
                {
                    if (CboProdukKategori.Items[i] is ComboBoxItem item &&
                        string.Equals(item.Content?.ToString(), p.Kategori, StringComparison.OrdinalIgnoreCase))
                    {
                        CboProdukKategori.SelectedIndex = i;
                        break;
                    }
                }

                ErrorProdukBorder.IsVisible = false;
                OverlayProduk.IsVisible = true;
            }
        }

        private void OnToggleProdukStatusClick(object? sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.DataContext is ProdukViewModel p)
            {
                bool newStatus = !p.IsActive;
                DatabaseHelper.SetProdukActive(p.Id, newStatus);
                DatabaseHelper.AddLog(_currentUser.Id, newStatus ? "Aktifkan Produk" : "Nonaktifkan Produk", $"Produk: {p.Nama}");
                RefreshProducts(null, null);
            }
        }

        private void OnHapusProdukClick(object? sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.DataContext is ProdukViewModel p)
            {
                bool hardDeleted = DatabaseHelper.DeleteProduk(p.Id);
                string note = hardDeleted 
                    ? $"Hapus permanen produk {p.Nama}" 
                    : $"Produk {p.Nama} memiliki histori transaksi, dinonaktifkan";

                DatabaseHelper.AddLog(_currentUser.Id, "Hapus Produk", note);
                RefreshProducts(null, null);
            }
        }

        private void OnBatalProdukClick(object? sender, RoutedEventArgs e)
        {
            OverlayProduk.IsVisible = false;
        }

        private void OnSimpanProdukClick(object? sender, RoutedEventArgs e)
        {
            string nama = TxtProdukNama.Text?.Trim() ?? "";
            string hargaStr = TxtProdukHarga.Text?.Trim().Replace(".", "").Replace(",", "") ?? "";
            string stokStr = TxtProdukStok.Text?.Trim() ?? "";

            string kategori = "Membership";
            if (CboProdukKategori.SelectedItem is ComboBoxItem item && item.Content is string kat)
            {
                kategori = kat;
            }

            if (string.IsNullOrEmpty(nama) || string.IsNullOrEmpty(hargaStr) || string.IsNullOrEmpty(stokStr))
            {
                ShowProdukError("Nama, Harga, dan Stok wajib diisi!");
                return;
            }

            if (!decimal.TryParse(hargaStr, out decimal harga) || harga < 0)
            {
                ShowProdukError("Format harga tidak valid!");
                return;
            }

            if (!int.TryParse(stokStr, out int stok) || stok < 0)
            {
                ShowProdukError("Format stok tidak valid!");
                return;
            }

            try
            {
                if (_editingProdukId.HasValue)
                {
                    DatabaseHelper.UpdateProduk(_editingProdukId.Value, nama, kategori, harga, stok);
                    DatabaseHelper.AddLog(_currentUser.Id, "Edit Produk", $"Memperbarui produk: {nama} ({kategori})");
                }
                else
                {
                    DatabaseHelper.AddProduk(nama, kategori, harga, stok);
                    DatabaseHelper.AddLog(_currentUser.Id, "Tambah Produk", $"Menambahkan produk: {nama} ({kategori})");
                }

                OverlayProduk.IsVisible = false;
                RefreshProducts(null, null);
            }
            catch (Exception ex)
            {
                ShowProdukError($"Error database: {ex.Message}");
            }
        }

        private void ShowProdukError(string msg)
        {
            ErrorProduk.Text = msg;
            ErrorProdukBorder.IsVisible = true;
        }
        #endregion

        #region User Management
        public void RefreshUsers(object? sender, RoutedEventArgs? e)
        {
            try
            {
                _cachedUserList = DatabaseHelper.GetAllUsers();
                ApplyUserFilter();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error refresh user: {ex.Message}");
            }
        }

        private void ApplyUserFilter()
        {
            if (UsersList == null) return;

            var query = _cachedUserList.AsEnumerable();

            string search = TxtSearchUser?.Text?.Trim() ?? "";
            if (!string.IsNullOrEmpty(search))
            {
                query = query.Where(u => u.Username.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                                         u.NamaLengkap.Contains(search, StringComparison.OrdinalIgnoreCase));
            }

            UsersList.ItemsSource = query.Select(u => new UserViewModel(u)).ToList();
        }

        private void OnSearchUserChanged(object? sender, TextChangedEventArgs e)
        {
            ApplyUserFilter();
        }

        private void OnAddUserClick(object? sender, RoutedEventArgs e)
        {
            _editingUserId = null;
            TitleUserForm.Text = "Tambah Data User";
            LblUserPassword.Text = "Password *";
            TxtUserUsername.Text = "";
            TxtUserPassword.Text = "";
            TxtUserNama.Text = "";
            CboUserRole.SelectedIndex = 0;

            ErrorUserBorder.IsVisible = false;
            OverlayUser.IsVisible = true;
        }

        private void OnEditUserClick(object? sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.DataContext is UserViewModel u)
            {
                _editingUserId = u.Id;
                TitleUserForm.Text = "Edit Data User";
                LblUserPassword.Text = "Password (Kosongkan jika tidak diubah)";
                TxtUserUsername.Text = u.Username;
                TxtUserPassword.Text = "";
                TxtUserNama.Text = u.NamaLengkap;

                CboUserRole.SelectedIndex = u.Original.Role == "admin" ? 1 : 0;

                ErrorUserBorder.IsVisible = false;
                OverlayUser.IsVisible = true;
            }
        }

        private void OnToggleUserStatusClick(object? sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.DataContext is UserViewModel u)
            {
                bool newStatus = !u.IsActive;
                DatabaseHelper.SetUserActive(u.Id, newStatus);
                DatabaseHelper.AddLog(_currentUser.Id, newStatus ? "Aktifkan User" : "Nonaktifkan User", $"User: {u.Username}");
                RefreshUsers(null, null);
            }
        }

        private void OnBatalUserClick(object? sender, RoutedEventArgs e)
        {
            OverlayUser.IsVisible = false;
        }

        private void OnSimpanUserClick(object? sender, RoutedEventArgs e)
        {
            string username = TxtUserUsername.Text?.Trim() ?? "";
            string password = TxtUserPassword.Text ?? "";
            string nama = TxtUserNama.Text?.Trim() ?? "";

            string role = "kasir";
            if (CboUserRole.SelectedItem is ComboBoxItem item && item.Tag?.ToString() == "admin")
                role = "admin";

            if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(nama))
            {
                ShowUserError("Username dan Nama Lengkap harus diisi!");
                return;
            }

            if (!_editingUserId.HasValue && string.IsNullOrEmpty(password))
            {
                ShowUserError("Password harus diisi untuk user baru!");
                return;
            }

            try
            {
                if (_editingUserId.HasValue)
                {
                    string? newPass = string.IsNullOrEmpty(password) ? null : password;
                    DatabaseHelper.UpdateUser(_editingUserId.Value, username, nama, role, newPass);
                    DatabaseHelper.AddLog(_currentUser.Id, "Edit User", $"Memperbarui data user: {username}");
                }
                else
                {
                    DatabaseHelper.AddUser(username, password, nama, role);
                    DatabaseHelper.AddLog(_currentUser.Id, "Tambah User", $"Menambahkan user baru: {username} ({role})");
                }

                OverlayUser.IsVisible = false;
                RefreshUsers(null, null);
            }
            catch (Exception ex)
            {
                ShowUserError($"Error database: {ex.Message}");
            }
        }

        private void ShowUserError(string msg)
        {
            ErrorUser.Text = msg;
            ErrorUserBorder.IsVisible = true;
        }
        #endregion

        private void OnLogoutClick(object? sender, RoutedEventArgs e)
        {
            DatabaseHelper.AddLog(_currentUser.Id, "Logout", "Admin logout dari sistem");
            MainWindow.Instance?.ShowLogin();
        }
    }
}