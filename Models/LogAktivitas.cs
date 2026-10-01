using System;

namespace fitness_gym.Models;

public class LogAktivitas
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public string NamaUser { get; set; } = "";
    public string Role { get; set; } = "";
    public string Aksi { get; set; } = "";
    public string Keterangan { get; set; } = "";
    public DateTime Waktu { get; set; } = DateTime.Now;

    public string WaktuFormatted => Waktu.ToString("dd/MM/yyyy HH:mm:ss");
}
