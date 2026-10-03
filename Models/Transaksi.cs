using System;

namespace fitness_gym.Models;

public class Transaksi
{
    public int Id { get; set; }
    public string KodeTransaksi { get; set; } = "";
    public int KasirId { get; set; }
    public string NamaKasir { get; set; } = "";
    
    // Properti pendukung Member (Nullable karena transaksi bisa tanpa member / non-member)
    public int? MemberId { get; set; }
    public string? NamaMember { get; set; }

    public decimal Total { get; set; }
    public decimal Bayar { get; set; }
    public decimal Kembalian { get; set; }
    public DateTime Tanggal { get; set; } = DateTime.Now;

    // Helper/Formatted Properties untuk UI Binding
    public string TanggalFormatted => Tanggal.ToString("dd/MM/yyyy HH:mm");
    public string TotalFormatted => $"Rp {Total:N0}";
    public string BayarFormatted => $"Rp {Bayar:N0}";
    public string KembalianFormatted => $"Rp {Kembalian:N0}";

    // Properti helper untuk menampilkan status pelanggan di DataGrid/Tabel
    public string NamaMemberDisplay => string.IsNullOrWhiteSpace(NamaMember) ? "Non-Member (Umum)" : NamaMember;
}