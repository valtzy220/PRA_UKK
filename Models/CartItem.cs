using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace fitness_gym.Models;

public class CartItem : INotifyPropertyChanged
{
    private int _produkId;
    public int ProdukId
    {
        get => _produkId;
        set { _produkId = value; OnPropertyChanged(); }
    }

    private string _namaProduk = "";
    public string NamaProduk
    {
        get => _namaProduk;
        set
        {
            _namaProduk = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(Nama));
            OnPropertyChanged(nameof(DisplayName));
        }
    }

    // Alias properti untuk backward compatibility binding
    public string Nama => NamaProduk;

    private decimal _harga;
    public decimal Harga
    {
        get => _harga;
        set
        {
            _harga = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(Subtotal));
            OnPropertyChanged(nameof(SubtotalFormatted));
        }
    }

    private int _quantity;
    public int Quantity
    {
        get => _quantity;
        set
        {
            _quantity = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(Subtotal));
            OnPropertyChanged(nameof(QtyText));
            OnPropertyChanged(nameof(SubtotalFormatted));
            OnPropertyChanged(nameof(DisplayName));
        }
    }

    // Computed Properties (Read-Only)
    public decimal Subtotal => Quantity * Harga;
    public string QtyText => $"Qty: {Quantity}";
    public string SubtotalFormatted => $"Rp {Subtotal:N0}";
    public string DisplayName => $"{NamaProduk} x{Quantity}";

    public event PropertyChangedEventHandler? PropertyChanged;
    protected void OnPropertyChanged([CallerMemberName] string? name = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}