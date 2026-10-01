using Avalonia.Controls;
using Avalonia.Interactivity;
using fitness_gym.Data;
using fitness_gym.Models;

namespace fitness_gym.Views
{
    public partial class LoginView : UserControl
    {
        public LoginView()
        {
            InitializeComponent();
        }

        private void OnLoginClick(object? sender, RoutedEventArgs e)
        {
            string username = UsernameInput.Text?.Trim() ?? string.Empty;
            string password = PasswordInput.Text?.Trim() ?? string.Empty;

            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
            {
                ShowError("Username dan password wajib diisi!");
                return;
            }

            try
            {
                // 1. Verifikasi akun ke MySQL melalui DatabaseHelper
                User? user = DatabaseHelper.Authenticate(username, password);

                if (user != null)
                {
                    ErrorText.IsVisible = false;

                    // 2. Catat log aktivitas login
                    DatabaseHelper.AddLog(user.Id, "Login", $"User {user.Username} berhasil login.");

                    // 3. Pindah tampilan via MainWindow Instance
                    if (MainWindow.Instance != null)
                    {
                        MainWindow.Instance.ShowDashboard(user);
                    }
                    else
                    {
                        ShowError("Gagal membuka Dashboard: Main Window tidak ditemukan.");
                    }
                }
                else
                {
                    ShowError("Username atau password Anda salah!");
                }
            }
            catch (System.Exception ex)
            {
                ShowError($"Gagal terhubung ke Database: {ex.Message}");
            }
        }

        private void OnInputKeyDown(object? sender, Avalonia.Input.KeyEventArgs e)
        {
            if (e.Key == Avalonia.Input.Key.Enter)
            {
                OnLoginClick(sender, new RoutedEventArgs());
            }
        }

        private void ShowError(string message)
        {
            ErrorText.Text = message;
            ErrorBorder.IsVisible = true;
        }
    }
}