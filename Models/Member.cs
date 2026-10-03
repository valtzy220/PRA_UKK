using System;

namespace fitness_gym.Models;

public class Member
{
    public int Id { get; set; }
    public string KodeMember { get; set; } = string.Empty;
    public string Nama { get; set; } = string.Empty;
    public string NoHp { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public bool IsActive { get; set; }
    public DateTime? TanggalExpired { get; set; }
    // Helper property untuk tampilan UI/DataGrid
    public string DisplayText => $"{KodeMember} - {Nama} ({NoHp})";
}