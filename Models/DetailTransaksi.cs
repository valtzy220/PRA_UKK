namespace fitness_gym.Models;

public class DetailTransaksi
{
    public int Id { get; set; }
    public int TransaksiId { get; set; }
    public int ProdukId { get; set; }
    public string NamaProduk { get; set; } = "";
    public decimal HargaSatuan { get; set; }
    public int Qty { get; set; }
    public decimal Subtotal { get; set; }

    public string HargaFormatted => $"Rp {HargaSatuan:N0}";
    public string SubtotalFormatted => $"Rp {Subtotal:N0}";
}
