using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using fitness_gym.Data;
using fitness_gym.Models;

namespace fitness_gym.Views;

public partial class LoginView : UserControl
{
    public LoginView()
    {
        InitializeComponent();
    }

    private void Input_KeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            PerformLogin();
        }
    }

    private void LoginButton_Click(object? sender, RoutedEventArgs e)
    {
        PerformLogin();
    }

    private void PerformLogin()
    {
        var username = UsernameInput.Text?.Trim() ?? string.Empty;
        var password = PasswordInput.Text ?? string.Empty;

        if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(password))
        {
            ShowError("Harap isi username dan password!");
            return;
        }

        var user = DatabaseHelper.Authenticate(username, password);
        
        if (user != null)
        {
            DatabaseHelper.AddLog(user.Id, "Login", "User login");
            MainWindow.Instance?.ShowDashboard(user);
        }
        else
        {
            ShowError("Username atau password salah!");
        }
    }

    private void ShowError(string message)
    {
        ErrorText.Text = message;
        ErrorText.IsVisible = true;
    }
}
