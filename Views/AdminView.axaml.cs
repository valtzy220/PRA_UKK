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

    public class MemberViewModel
    {
        public Member Original { get; set; }
        public int Id => Original.Id;
        public string KodeMember => Original.KodeMember;
        public string Nama => Original.Nama;
        public string NoHp => Original.NoHp;
        public bool IsActive => Original.IsActive;
        public string StatusText => IsActive ? "Aktif" : "Kedaluwarsa";
        public string ToggleStatusText => IsActive ? "Nonaktifkan" : "Aktifkan";
        public string TanggalExpiredText => Original.TanggalExpired?.ToString("dd MMM yyyy") ?? "-";

        public MemberViewModel(Member m) { Original = m; }
    }

    public partial class AdminView : UserControl
    {
        private readonly User _currentUser;
        private int? _editingProdukId = null;
        private int? _editingUserId = null;
        private int? _editingMemberId = null;

        private List<Produk> _cachedProdukList = new();
        private List<User> _cachedUserList = new();
        private List<Member> _cachedMemberList = new();

        public AdminView() : this(new User { Id = 0, NamaLengkap = "Administrator", Role = "admin" })
        {
        }

        public AdminView(User user)
        {
            _currentUser = user ?? new User { Id = 0, NamaLengkap = "Administrator", Role = "admin" };
            InitializeComponent();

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
            BtnTabMember?.Classes.Remove("activeTab");

            PanelProduk.IsVisible = true;
            PanelUser.IsVisible = false;
            if (PanelMember != null) PanelMember.IsVisible = false;

            RefreshProducts(null, null);
        }

        private void ShowUsersTab(object? sender, RoutedEventArgs? e)
        {
            if (BtnTabProduk == null || BtnTabUser == null || PanelProduk == null || PanelUser == null) return;

            BtnTabUser.Classes.Add("activeTab");
            BtnTabProduk.Classes.Remove("activeTab");
            BtnTabMember?.Classes.Remove("activeTab");

            PanelUser.IsVisible = true;
            PanelProduk.IsVisible = false;
            if (PanelMember != null) PanelMember.IsVisible = false;

            RefreshUsers(null, null);
        }

        private void ShowMembersTab(object? sender, RoutedEventArgs? e)
        {
            if (BtnTabProduk == null || BtnTabUser == null || BtnTabMember == null) return;

            BtnTabMember.Classes.Add("activeTab");
            BtnTabProduk.Classes.Remove("activeTab");
            BtnTabUser.Classes.Remove("activeTab");

            if (PanelMember != null) PanelMember.IsVisible = true;
            if (PanelProduk != null) PanelProduk.IsVisible = false;
            if (PanelUser != null) PanelUser.IsVisible = false;

            RefreshMembers(null, null);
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

        #region Member Management
        public void RefreshMembers(object? sender, RoutedEventArgs? e)
        {
            try
            {
                _cachedMemberList = DatabaseHelper.GetAllMembers();
                ApplyMemberFilter();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error refresh member: {ex.Message}");
            }
        }

        private void ApplyMemberFilter()
        {
            if (MembersList == null) return;

            var query = _cachedMemberList.AsEnumerable();

            string search = TxtSearchMember?.Text?.Trim() ?? "";
            if (!string.IsNullOrEmpty(search))
            {
                query = query.Where(m => m.Nama.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                                         m.KodeMember.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                                         m.NoHp.Contains(search, StringComparison.OrdinalIgnoreCase));
            }

            MembersList.ItemsSource = query.Select(m => new MemberViewModel(m)).ToList();
        }

        private void OnSearchMemberChanged(object? sender, TextChangedEventArgs e)
        {
            ApplyMemberFilter();
        }

        private void OnAddMemberClick(object? sender, RoutedEventArgs e)
        {
            _editingMemberId = null;
            TitleMemberForm.Text = "Registrasi Member Baru";
            
            if (TxtRegMemberNama != null) TxtRegMemberNama.Text = "";
            if (TxtRegMemberNoHp != null) TxtRegMemberNoHp.Text = "";

            if (ErrorMemberBorder != null) ErrorMemberBorder.IsVisible = false;
            if (OverlayMember != null) OverlayMember.IsVisible = true;
        }

        private void OnEditMemberClick(object? sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.DataContext is MemberViewModel m)
            {
                _editingMemberId = m.Id;
                TitleMemberForm.Text = "Edit Data Member";
                
                if (TxtRegMemberNama != null) TxtRegMemberNama.Text = m.Nama;
                if (TxtRegMemberNoHp != null) TxtRegMemberNoHp.Text = m.NoHp;

                if (ErrorMemberBorder != null) ErrorMemberBorder.IsVisible = false;
                if (OverlayMember != null) OverlayMember.IsVisible = true;
            }
        }

        private void OnToggleMemberStatusClick(object? sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.DataContext is MemberViewModel m)
            {
                bool newStatus = !m.IsActive;
                DatabaseHelper.SetMemberActive(m.Id, newStatus);
                DatabaseHelper.AddLog(_currentUser.Id, newStatus ? "Aktifkan Member" : "Nonaktifkan Member", $"Member: {m.Nama}");
                RefreshMembers(null, null);
            }
        }

        private void OnHapusMemberClick(object? sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.DataContext is MemberViewModel m)
            {
                bool hardDeleted = DatabaseHelper.DeleteMember(m.Id);
                string note = hardDeleted 
                    ? $"Hapus permanen member {m.Nama}" 
                    : $"Member {m.Nama} memiliki histori transaksi, dinonaktifkan";

                DatabaseHelper.AddLog(_currentUser.Id, "Hapus Member", note);
                RefreshMembers(null, null);
            }
        }

        private void OnBatalMemberClick(object? sender, RoutedEventArgs e)
        {
            if (OverlayMember != null) OverlayMember.IsVisible = false;
        }

        private void OnSimpanMemberClick(object? sender, RoutedEventArgs e)
        {
            string nama = TxtRegMemberNama?.Text?.Trim() ?? "";
            string noHp = TxtRegMemberNoHp?.Text?.Trim() ?? "";

            if (string.IsNullOrEmpty(nama) || string.IsNullOrEmpty(noHp))
            {
                ShowMemberError("Nama Lengkap dan Nomor HP wajib diisi!");
                return;
            }

            try
            {
                if (_editingMemberId.HasValue)
                {
                    DatabaseHelper.UpdateMember(_editingMemberId.Value, nama, noHp);
                    DatabaseHelper.AddLog(_currentUser.Id, "Edit Member", $"Memperbarui member: {nama}");
                }
                else
                {
                    int memberId = DatabaseHelper.AddMember(nama, noHp);
                    DatabaseHelper.AddLog(_currentUser.Id, "Tambah Member", $"Mendaftarkan member baru: {nama}");
                }

                if (OverlayMember != null) OverlayMember.IsVisible = false;
                RefreshMembers(null, null);
            }
            catch (Exception ex)
            {
                ShowMemberError($"Error database: {ex.Message}");
            }
        }

        private void ShowMemberError(string msg)
        {
            if (ErrorMember != null) ErrorMember.Text = msg;
            if (ErrorMemberBorder != null) ErrorMemberBorder.IsVisible = true;
        }
        #endregion

        private void OnLogoutClick(object? sender, RoutedEventArgs e)
        {
            DatabaseHelper.AddLog(_currentUser.Id, "Logout", "Admin logout dari sistem");
            MainWindow.Instance?.ShowLogin();
        }
    }
}