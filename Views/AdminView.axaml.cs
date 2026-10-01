using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using fitness_gym.Models;
using fitness_gym.Data;
using System;
using System.Collections.Generic;
using System.Linq;

namespace fitness_gym.Views
{
    public class ProdukViewModel
    {
        public Produk Original { get; set; }
        public int Id => Original.Id;
        public string Emoji => Original.Emoji;
        public string Nama => Original.Nama;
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
        private User _currentUser;
        private int? _editingProdukId = null;
        private int? _editingUserId = null;

        // Constructor utama (Parameterless untuk XAML previewer & fallback)
        public AdminView() : this(new User { Id = 0, NamaLengkap = "Admin", Role = "admin" })
        {
        }

        public AdminView(User user)
        {
            _currentUser = user ?? new User { Id = 0, NamaLengkap = "Admin", Role = "admin" };
            InitializeComponent();

            var lblUserName = this.FindControl<TextBlock>("UserNameText");
            if (lblUserName != null)
                lblUserName.Text = $"Halo, {_currentUser.NamaLengkap}";

            ShowProductsTab(null, null);
        }

        private void InitializeComponent()
        {
            AvaloniaXamlLoader.Load(this);
        }

        private void ShowProductsTab(object? sender, RoutedEventArgs? e)
        {
            var btnProduk = this.FindControl<Button>("BtnTabProduk");
            var btnUser = this.FindControl<Button>("BtnTabUser");

            if (btnProduk != null && btnUser != null)
            {
                btnProduk.Classes.Add("activeTab");
                btnUser.Classes.Remove("activeTab");
            }

            var panelProduk = this.FindControl<Grid>("PanelProduk");
            var panelUser = this.FindControl<Grid>("PanelUser");

            if (panelProduk != null) panelProduk.IsVisible = true;
            if (panelUser != null) panelUser.IsVisible = false;

            RefreshProducts(null, null);
        }

        private void ShowUsersTab(object? sender, RoutedEventArgs? e)
        {
            var btnProduk = this.FindControl<Button>("BtnTabProduk");
            var btnUser = this.FindControl<Button>("BtnTabUser");

            if (btnProduk != null && btnUser != null)
            {
                btnUser.Classes.Add("activeTab");
                btnProduk.Classes.Remove("activeTab");
            }

            var panelProduk = this.FindControl<Grid>("PanelProduk");
            var panelUser = this.FindControl<Grid>("PanelUser");

            if (panelUser != null) panelUser.IsVisible = true;
            if (panelProduk != null) panelProduk.IsVisible = false;

            RefreshUsers(null, null);
        }

        // --- Produk Methods ---

        private void RefreshProducts(object? sender, RoutedEventArgs? e)
        {
            var data = DatabaseHelper.GetAllProduk(false);
            var vmList = data.Select(p => new ProdukViewModel(p)).ToList();
            var listControl = this.FindControl<ItemsControl>("ProductsList");
            if (listControl != null) listControl.ItemsSource = vmList;
        }

        private void OnAddProdukClick(object? sender, RoutedEventArgs e)
        {
            _editingProdukId = null;
            SetControlText<TextBlock>("TitleProdukForm", "Tambah Produk");
            SetControlText<TextBox>("TxtProdukNama", "");
            SetControlText<TextBox>("TxtProdukEmoji", "📦");
            SetControlText<TextBox>("TxtProdukHarga", "");
            SetControlText<TextBox>("TxtProdukStok", "");
            
            var lblError = this.FindControl<TextBlock>("ErrorProduk");
            if (lblError != null) lblError.IsVisible = false;
            
            SetControlVisibility<Border>("OverlayProduk", true);
        }

        private void OnEditProdukClick(object? sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.DataContext is ProdukViewModel p)
            {
                _editingProdukId = p.Id;
                SetControlText<TextBlock>("TitleProdukForm", "Edit Produk");
                SetControlText<TextBox>("TxtProdukNama", p.Nama);
                SetControlText<TextBox>("TxtProdukEmoji", p.Emoji);
                SetControlText<TextBox>("TxtProdukHarga", p.Original.Harga.ToString());
                SetControlText<TextBox>("TxtProdukStok", p.Original.Stok.ToString());

                var lblError = this.FindControl<TextBlock>("ErrorProduk");
                if (lblError != null) lblError.IsVisible = false;

                SetControlVisibility<Border>("OverlayProduk", true);
            }
        }

        private void OnToggleProdukStatusClick(object? sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.DataContext is ProdukViewModel p)
            {
                DatabaseHelper.SetProdukActive(p.Id, !p.IsActive);
                DatabaseHelper.AddLog(_currentUser.Id, !p.IsActive ? "Aktifkan Produk" : "Nonaktifkan Produk", $"Produk: {p.Nama}");
                RefreshProducts(null, null);
            }
        }

        private void OnBatalProdukClick(object? sender, RoutedEventArgs e)
        {
            SetControlVisibility<Border>("OverlayProduk", false);
        }

        private void OnSimpanProdukClick(object? sender, RoutedEventArgs e)
        {
            var tbNama = this.FindControl<TextBox>("TxtProdukNama");
            var tbEmoji = this.FindControl<TextBox>("TxtProdukEmoji");
            var tbHarga = this.FindControl<TextBox>("TxtProdukHarga");
            var tbStok = this.FindControl<TextBox>("TxtProdukStok");
            var lblError = this.FindControl<TextBlock>("ErrorProduk");

            string nama = tbNama?.Text?.Trim() ?? "";
            string emoji = tbEmoji?.Text?.Trim() ?? "📦";
            string hargaStr = tbHarga?.Text?.Trim() ?? "";
            string stokStr = tbStok?.Text?.Trim() ?? "";

            if (string.IsNullOrEmpty(nama) || string.IsNullOrEmpty(hargaStr) || string.IsNullOrEmpty(stokStr))
            {
                ShowError(lblError, "Nama, Harga, dan Stok harus diisi!");
                return;
            }

            if (!decimal.TryParse(hargaStr, out decimal harga) || harga < 0)
            {
                ShowError(lblError, "Harga tidak valid!");
                return;
            }

            if (!int.TryParse(stokStr, out int stok) || stok < 0)
            {
                ShowError(lblError, "Stok tidak valid!");
                return;
            }

            try
            {
                if (_editingProdukId.HasValue)
                {
                    DatabaseHelper.UpdateProduk(_editingProdukId.Value, nama, emoji, harga, stok);
                    DatabaseHelper.AddLog(_currentUser.Id, "Edit Produk", $"Produk: {nama}");
                }
                else
                {
                    DatabaseHelper.AddProduk(nama, emoji, harga, stok);
                    DatabaseHelper.AddLog(_currentUser.Id, "Tambah Produk", $"Produk: {nama}");
                }

                SetControlVisibility<Border>("OverlayProduk", false);
                RefreshProducts(null, null);
            }
            catch (Exception ex)
            {
                ShowError(lblError, "Error: " + ex.Message);
            }
        }

        // --- User Methods ---

        private void RefreshUsers(object? sender, RoutedEventArgs? e)
        {
            var data = DatabaseHelper.GetAllUsers();
            var vmList = data.Select(u => new UserViewModel(u)).ToList();
            var listControl = this.FindControl<ItemsControl>("UsersList");
            if (listControl != null) listControl.ItemsSource = vmList;
        }

        private void OnAddUserClick(object? sender, RoutedEventArgs e)
        {
            _editingUserId = null;
            SetControlText<TextBlock>("TitleUserForm", "Tambah User");
            SetControlText<TextBox>("TxtUserUsername", "");
            SetControlText<TextBox>("TxtUserPassword", "");
            SetControlText<TextBox>("TxtUserNama", "");
            
            var cbo = this.FindControl<ComboBox>("CboUserRole");
            if (cbo != null) cbo.SelectedIndex = 0;

            var lblError = this.FindControl<TextBlock>("ErrorUser");
            if (lblError != null) lblError.IsVisible = false;
            
            SetControlVisibility<Border>("OverlayUser", true);
        }

        private void OnEditUserClick(object? sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.DataContext is UserViewModel u)
            {
                _editingUserId = u.Id;
                SetControlText<TextBlock>("TitleUserForm", "Edit User");
                SetControlText<TextBox>("TxtUserUsername", u.Username);
                SetControlText<TextBox>("TxtUserPassword", "");
                SetControlText<TextBox>("TxtUserNama", u.NamaLengkap);
                
                var cboRole = this.FindControl<ComboBox>("CboUserRole");
                if (cboRole != null)
                {
                    cboRole.SelectedIndex = u.Original.Role == "admin" ? 1 : 0;
                }

                var lblError = this.FindControl<TextBlock>("ErrorUser");
                if (lblError != null) lblError.IsVisible = false;

                SetControlVisibility<Border>("OverlayUser", true);
            }
        }

        private void OnToggleUserStatusClick(object? sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.DataContext is UserViewModel u)
            {
                DatabaseHelper.SetUserActive(u.Id, !u.IsActive);
                DatabaseHelper.AddLog(_currentUser.Id, !u.IsActive ? "Aktifkan User" : "Nonaktifkan User", $"User: {u.Username}");
                RefreshUsers(null, null);
            }
        }

        private void OnBatalUserClick(object? sender, RoutedEventArgs e)
        {
            SetControlVisibility<Border>("OverlayUser", false);
        }

        private void OnSimpanUserClick(object? sender, RoutedEventArgs e)
        {
            var tbUsername = this.FindControl<TextBox>("TxtUserUsername");
            var tbPassword = this.FindControl<TextBox>("TxtUserPassword");
            var tbNama = this.FindControl<TextBox>("TxtUserNama");
            var cboRole = this.FindControl<ComboBox>("CboUserRole");
            var lblError = this.FindControl<TextBlock>("ErrorUser");

            string username = tbUsername?.Text?.Trim() ?? "";
            string password = tbPassword?.Text ?? "";
            string nama = tbNama?.Text?.Trim() ?? "";
            
            string role = "kasir";
            if (cboRole?.SelectedItem is ComboBoxItem item && item.Tag?.ToString() == "admin")
                role = "admin";

            if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(nama))
            {
                ShowError(lblError, "Username dan Nama Lengkap harus diisi!");
                return;
            }

            if (!_editingUserId.HasValue && string.IsNullOrEmpty(password))
            {
                ShowError(lblError, "Password harus diisi untuk user baru!");
                return;
            }

            try
            {
                if (_editingUserId.HasValue)
                {
                    string? newPass = string.IsNullOrEmpty(password) ? null : password;
                    DatabaseHelper.UpdateUser(_editingUserId.Value, username, nama, role, newPass);
                    DatabaseHelper.AddLog(_currentUser.Id, "Edit User", $"User: {username}");
                }
                else
                {
                    DatabaseHelper.AddUser(username, password, nama, role);
                    DatabaseHelper.AddLog(_currentUser.Id, "Tambah User", $"User: {username}");
                }

                SetControlVisibility<Border>("OverlayUser", false);
                RefreshUsers(null, null);
            }
            catch (Exception ex)
            {
                ShowError(lblError, "Error: " + ex.Message);
            }
        }

        private void OnLogoutClick(object? sender, RoutedEventArgs e)
        {
            DatabaseHelper.AddLog(_currentUser.Id, "Logout", "Admin logout");
            MainWindow.Instance?.ShowLogin();
        }

        // --- Helper Methods ---

        private void ShowError(TextBlock? errorText, string message)
        {
            if (errorText != null)
            {
                errorText.Text = message;
                errorText.IsVisible = true;
            }
        }

        private void SetControlText<T>(string controlName, string text) where T : Control
        {
            var control = this.FindControl<T>(controlName);
            if (control is TextBlock tb) tb.Text = text;
            else if (control is TextBox txt) txt.Text = text;
        }

        private void SetControlVisibility<T>(string controlName, bool isVisible) where T : Control
        {
            var control = this.FindControl<T>(controlName);
            if (control != null) control.IsVisible = isVisible;
        }
    }
}