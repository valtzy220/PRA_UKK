using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace fitness_gym.Models;

public class Produk : INotifyPropertyChanged
{
    public int Id { get; set; }
    public string Nama { get; set; } = "";
    public string Kategori { get; set; } = "Membership";
    public string Emoji { get; set; } = "";
    public decimal Harga { get; set; }
    public bool IsActive { get; set; } = true;
    public string StatusLabel => IsActive ? "Aktif" : "Non-Aktif";
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public DateTime UpdatedAt { get; set; } = DateTime.Now;
    
    private int _stok;
    public int Stok
    {
        get => _stok;
        set
        {
            if (_stok != value)
            {
                _stok = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(StokText));
                OnPropertyChanged(nameof(IsAvailable));
            }
        }
    }

    // Computed Properties (Read-Only)
    public string HargaFormatted => $"Rp {Harga:N0}";
    public string StokText => $"Stok: {Stok}";
    public bool IsAvailable => Stok > 0 && IsActive;

    public event PropertyChangedEventHandler? PropertyChanged;
    protected void OnPropertyChanged([CallerMemberName] string? name = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}