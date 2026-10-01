using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace fitness_gym.Models;

public class CartItem : INotifyPropertyChanged
{
    public int ProdukId { get; set; }
    public string Nama { get; set; } = "";
    public string Emoji { get; set; } = "";
    public decimal HargaSatuan { get; set; }

    private int _qty;
    public int Qty
    {
        get => _qty;
        set { _qty = value; OnPropertyChanged(); OnPropertyChanged(nameof(QtyText)); OnPropertyChanged(nameof(Subtotal)); OnPropertyChanged(nameof(SubtotalFormatted)); }
    }

    public decimal Subtotal => HargaSatuan * Qty;
    public string QtyText => $"×{Qty}";
    public string SubtotalFormatted => $"Rp {Subtotal:N0}";
    public string DisplayName => $"{Emoji} {Nama}";

    public event PropertyChangedEventHandler? PropertyChanged;
    protected void OnPropertyChanged([CallerMemberName] string? name = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
