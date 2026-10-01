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

        public AdminView(User user)
        {
            _currentUser = user;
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
            this.FindControl<Button>("BtnTabProduk")!.Classes.Add("activeTab");
            this.FindControl<Button>("BtnTabUser")!.Classes.Remove("activeTab");

            this.FindControl<Grid>("PanelProduk")!.IsVisible = true;
            this.FindControl<Grid>("PanelUser")!.IsVisible = false;

            RefreshProducts(null, null);
        }

        private void ShowUsersTab(object? sender, RoutedEventArgs? e)
        {
            this.FindControl<Button>("BtnTabUser")!.Classes.Add("activeTab");
            this.FindControl<Button>("BtnTabProduk")!.Classes.Remove("activeTab");

            this.FindControl<Grid>("PanelUser")!.IsVisible = true;
            this.FindControl<Grid>("PanelProduk")!.IsVisible = false;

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
            this.FindControl<TextBlock>("TitleProdukForm")!.Text = "Tambah Produk";
            this.FindControl<TextBox>("TxtProdukNama")!.Text = "";
            this.FindControl<TextBox>("TxtProdukEmoji")!.Text = "📦";
            this.FindControl<TextBox>("TxtProdukHarga")!.Text = "";
            this.FindControl<TextBox>("TxtProdukStok")!.Text = "";
            this.FindControl<TextBlock>("ErrorProduk")!.IsVisible = false;
            
            this.FindControl<Border>("OverlayProduk")!.IsVisible = true;
        }

        private void OnEditProdukClick(object? sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.DataContext is ProdukViewModel p)
            {
                _editingProdukId = p.Id;
                this.FindControl<TextBlock>("TitleProdukForm")!.Text = "Edit Produk";
                this.FindControl<TextBox>("TxtProdukNama")!.Text = p.Nama;
                this.FindControl<TextBox>("TxtProdukEmoji")!.Text = p.Emoji;
                this.FindControl<TextBox>("TxtProdukHarga")!.Text = p.Original.Harga.ToString();
                this.FindControl<TextBox>("TxtProdukStok")!.Text = p.Original.Stok.ToString();
                this.FindControl<TextBlock>("ErrorProduk")!.IsVisible = false;

                this.FindControl<Border>("OverlayProduk")!.IsVisible = true;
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
            this.FindControl<Border>("OverlayProduk")!.IsVisible = false;
        }

        private void OnSimpanProdukClick(object? sender, RoutedEventArgs e)
        {
            var tbNama = this.FindControl<TextBox>("TxtProdukNama")!;
            var tbEmoji = this.FindControl<TextBox>("TxtProdukEmoji")!;
            var tbHarga = this.FindControl<TextBox>("TxtProdukHarga")!;
            var tbStok = this.FindControl<TextBox>("TxtProdukStok")!;
            var lblError = this.FindControl<TextBlock>("ErrorProduk")!;

            string nama = tbNama.Text?.Trim() ?? "";
            string emoji = tbEmoji.Text?.Trim() ?? "📦";
            string hargaStr = tbHarga.Text?.Trim() ?? "";
            string stokStr = tbStok.Text?.Trim() ?? "";

            if (string.IsNullOrEmpty(nama) || string.IsNullOrEmpty(hargaStr) || string.IsNullOrEmpty(stokStr))
            {
                lblError.Text = "Nama, Harga, dan Stok harus diisi!";
                lblError.IsVisible = true;
                return;
            }

            if (!decimal.TryParse(hargaStr, out decimal harga) || harga < 0)
            {
                lblError.Text = "Harga tidak valid!";
                lblError.IsVisible = true;
                return;
            }

            if (!int.TryParse(stokStr, out int stok) || stok < 0)
            {
                lblError.Text = "Stok tidak valid!";
                lblError.IsVisible = true;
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

                this.FindControl<Border>("OverlayProduk")!.IsVisible = false;
                RefreshProducts(null, null);
            }
            catch (Exception ex)
            {
                lblError.Text = "Error: " + ex.Message;
                lblError.IsVisible = true;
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
            this.FindControl<TextBlock>("TitleUserForm")!.Text = "Tambah User";
            this.FindControl<TextBox>("TxtUserUsername")!.Text = "";
            this.FindControl<TextBox>("TxtUserPassword")!.Text = "";
            this.FindControl<TextBox>("TxtUserNama")!.Text = "";
            this.FindControl<ComboBox>("CboUserRole")!.SelectedIndex = 0;
            this.FindControl<TextBlock>("ErrorUser")!.IsVisible = false;
            
            this.FindControl<Border>("OverlayUser")!.IsVisible = true;
        }

        private void OnEditUserClick(object? sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.DataContext is UserViewModel u)
            {
                _editingUserId = u.Id;
                this.FindControl<TextBlock>("TitleUserForm")!.Text = "Edit User";
                this.FindControl<TextBox>("TxtUserUsername")!.Text = u.Username;
                this.FindControl<TextBox>("TxtUserPassword")!.Text = "";
                this.FindControl<TextBox>("TxtUserNama")!.Text = u.NamaLengkap;
                
                var cboRole = this.FindControl<ComboBox>("CboUserRole")!;
                if (u.Original.Role == "admin") cboRole.SelectedIndex = 1;
                else cboRole.SelectedIndex = 0;

                this.FindControl<TextBlock>("ErrorUser")!.IsVisible = false;

                this.FindControl<Border>("OverlayUser")!.IsVisible = true;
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
            this.FindControl<Border>("OverlayUser")!.IsVisible = false;
        }

        private void OnSimpanUserClick(object? sender, RoutedEventArgs e)
        {
            var tbUsername = this.FindControl<TextBox>("TxtUserUsername")!;
            var tbPassword = this.FindControl<TextBox>("TxtUserPassword")!;
            var tbNama = this.FindControl<TextBox>("TxtUserNama")!;
            var cboRole = this.FindControl<ComboBox>("CboUserRole")!;
            var lblError = this.FindControl<TextBlock>("ErrorUser")!;

            string username = tbUsername.Text?.Trim() ?? "";
            string password = tbPassword.Text ?? "";
            string nama = tbNama.Text?.Trim() ?? "";
            
            string role = "kasir";
            if (cboRole.SelectedItem is ComboBoxItem item && item.Tag?.ToString() == "admin")
                role = "admin";

            if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(nama))
            {
                lblError.Text = "Username dan Nama Lengkap harus diisi!";
                lblError.IsVisible = true;
                return;
            }

            if (!_editingUserId.HasValue && string.IsNullOrEmpty(password))
            {
                lblError.Text = "Password harus diisi untuk user baru!";
                lblError.IsVisible = true;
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

                this.FindControl<Border>("OverlayUser")!.IsVisible = false;
                RefreshUsers(null, null);
            }
            catch (Exception ex)
            {
                lblError.Text = "Error: " + ex.Message;
                lblError.IsVisible = true;
            }
        }

        private void OnLogoutClick(object? sender, RoutedEventArgs e)
        {
            DatabaseHelper.AddLog(_currentUser.Id, "Logout", "Admin logout");
            MainWindow.Instance?.ShowLogin();
        }
    }
}
