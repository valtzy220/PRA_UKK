using System;

namespace fitness_gym.Models;

public class Membership
{
    public int Id { get; set; }
    public int MemberId { get; set; }
    public int ProdukId { get; set; }
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public string Status { get; set; } = "active"; // active, expired, frozen
    public DateTime CreatedAt { get; set; }

    // Navigation/Joined Properties (Opsional, untuk mempermudah binding ke View)
    public string NamaMember { get; set; } = string.Empty;
    public string NamaProduk { get; set; } = string.Empty;

    // Helper property untuk mengecek status keaktifan
    public bool IsActive => Status.Equals("active", StringComparison.OrdinalIgnoreCase) && EndDate >= DateTime.Today;
}