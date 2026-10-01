using System;

namespace fitness_gym.Models;

public class User
{
    public int Id { get; set; }
    public string Username { get; set; } = "";
    public string Password { get; set; } = "";
    public string NamaLengkap { get; set; } = "";
    public string Role { get; set; } = "";
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.Now;

    public string RoleDisplay => Role switch
    {
        "kasir" => "Kasir",
        "admin" => "Admin",
        "owner" => "Owner",
        _ => Role
    };
    public string StatusDisplay => IsActive ? "Aktif" : "Nonaktif";
}
