using Avalonia.Controls;
using fitness_gym.Data;
using fitness_gym.Models;
using fitness_gym.Views;

namespace fitness_gym;

public partial class MainWindow : Window
{
    public static MainWindow? Instance { get; private set; }
    public User? CurrentUser { get; set; }

    public MainWindow()
    {
        Instance = this;
        InitializeComponent();
        DatabaseHelper.Initialize();
        ShowLogin();
    }

    public void NavigateTo(Control view)
    {
        MainContent.Content = view;
    }

    public void ShowLogin()
    {
        CurrentUser = null;
        Title = "Lontar Gym — Login";
        Width = 500;
        Height = 450;
        MinWidth = 400;
        MinHeight = 400;
        NavigateTo(new LoginView());
    }

    public void ShowDashboard(User user)
    {
        CurrentUser = user;
        Title = $"Lontar Gym — {user.RoleDisplay} ({user.NamaLengkap})";
        Width = 1100;
        Height = 700;
        MinWidth = 900;
        MinHeight = 600;
        
        string role = user.Role?.ToLower() ?? string.Empty;
        
        System.Diagnostics.Debug.WriteLine($"---> ROLE USER ASLI: '{user.Role}' | HASIL TRIM/LOWER: '{role}'");
        
        Control view = role switch
        {
            "kasir" => new KasirView(user),
            "admin" => new AdminView(user),
            "owner" => new OwnerView(user),
            _ => new LoginView()
        };
        NavigateTo(view);
    }
}