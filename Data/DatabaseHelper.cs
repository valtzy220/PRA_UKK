using System;
using System.Collections.Generic;
using MySql.Data.MySqlClient;
using fitness_gym.Models;

namespace fitness_gym.Data;

public static class DatabaseHelper
{
    // String koneksi utama ke database 'lontargym'
    public static string ConnectionString = "Server=localhost;Database=lontargym;Uid=root;Pwd=;";

    // String koneksi tanpa menentukan database (digunakan untuk membuat database secara otomatis)
    private static string MasterConnectionString = "Server=localhost;Uid=root;Pwd=;";

    public static MySqlConnection GetConnection()
    {
        var conn = new MySqlConnection(ConnectionString);
        conn.Open();
        return conn;
    }

    public static void Initialize()
    {
        // 1. Buat database 'lontargym' terlebih dahulu jika belum ada
        using (var masterConn = new MySqlConnection(MasterConnectionString))
        {
            masterConn.Open();
            using var createDbCmd = masterConn.CreateCommand();
            createDbCmd.CommandText = "CREATE DATABASE IF NOT EXISTS lontargym;";
            createDbCmd.ExecuteNonQuery();
        }

        // 2. Buka koneksi ke database 'lontargym'
        using var conn = GetConnection();
        using var cmd = conn.CreateCommand();

        // 3. Buat Skema Tabel & View
        cmd.CommandText = @"
            CREATE TABLE IF NOT EXISTS users (
                id INT AUTO_INCREMENT PRIMARY KEY,
                username VARCHAR(100) NOT NULL UNIQUE,
                password VARCHAR(255) NOT NULL,
                nama_lengkap VARCHAR(255) NOT NULL,
                role ENUM('kasir', 'admin', 'owner') NOT NULL,
                is_active TINYINT(1) NOT NULL DEFAULT 1,
                created_at DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP
            ) ENGINE=InnoDB;

            CREATE TABLE IF NOT EXISTS produk (
                id INT AUTO_INCREMENT PRIMARY KEY,
                nama VARCHAR(255) NOT NULL,
                kategori VARCHAR(100) NOT NULL DEFAULT 'Membership',
                emoji VARCHAR(10) NOT NULL DEFAULT '',
                harga DECIMAL(18, 2) NOT NULL,
                stok INT NOT NULL DEFAULT 0,
                is_active TINYINT(1) NOT NULL DEFAULT 1,
                created_at DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
                updated_at DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP
            ) ENGINE=InnoDB;

            CREATE TABLE IF NOT EXISTS transaksi (
                id INT AUTO_INCREMENT PRIMARY KEY,
                kode_transaksi VARCHAR(50) NOT NULL UNIQUE,
                kasir_id INT NOT NULL,
                total DECIMAL(18, 2) NOT NULL,
                bayar DECIMAL(18, 2) NOT NULL,
                kembalian DECIMAL(18, 2) NOT NULL,
                tanggal DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
                FOREIGN KEY (kasir_id) REFERENCES users(id) ON DELETE RESTRICT ON UPDATE CASCADE
            ) ENGINE=InnoDB;

            CREATE TABLE IF NOT EXISTS detail_transaksi (
                id INT AUTO_INCREMENT PRIMARY KEY,
                transaksi_id INT NOT NULL,
                produk_id INT NOT NULL,
                nama_produk VARCHAR(255) NOT NULL,
                harga_satuan DECIMAL(18, 2) NOT NULL,
                qty INT NOT NULL,
                subtotal DECIMAL(18, 2) NOT NULL,
                FOREIGN KEY (transaksi_id) REFERENCES transaksi(id) ON DELETE CASCADE ON UPDATE CASCADE,
                FOREIGN KEY (produk_id) REFERENCES produk(id) ON DELETE RESTRICT ON UPDATE CASCADE
            ) ENGINE=InnoDB;

            CREATE TABLE IF NOT EXISTS log_aktivitas (
                id INT AUTO_INCREMENT PRIMARY KEY,
                user_id INT NOT NULL,
                aksi VARCHAR(100) NOT NULL,
                keterangan TEXT NOT NULL,
                waktu DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
                FOREIGN KEY (user_id) REFERENCES users(id) ON DELETE CASCADE ON UPDATE CASCADE
            ) ENGINE=InnoDB;

            CREATE OR REPLACE VIEW v_transaksi_detail AS
            SELECT t.id, t.kode_transaksi, t.tanggal, u.nama_lengkap AS nama_kasir,
                   t.total, t.bayar, t.kembalian,
                   dt.nama_produk, dt.harga_satuan, dt.qty, dt.subtotal
            FROM transaksi t
            JOIN users u ON t.kasir_id = u.id
            JOIN detail_transaksi dt ON dt.transaksi_id = t.id;

            CREATE OR REPLACE VIEW v_log_aktivitas AS
            SELECT la.id, la.aksi, la.keterangan, la.waktu, u.nama_lengkap AS nama_user, u.role
            FROM log_aktivitas la
            JOIN users u ON la.user_id = u.id
            ORDER BY la.waktu DESC;
        ";
        cmd.ExecuteNonQuery();

        // 3b. Pastikan kolom kategori ada jika tabel produk sudah dibuat sebelumnya
        try
        {
            cmd.CommandText = "ALTER TABLE produk ADD COLUMN kategori VARCHAR(100) NOT NULL DEFAULT 'Membership';";
            cmd.ExecuteNonQuery();
        }
        catch { }

        // 4. Trigger Pengurangan Stok Produk
        cmd.CommandText = @"
            DROP TRIGGER IF EXISTS trg_kurangi_stok;
            CREATE TRIGGER trg_kurangi_stok
            AFTER INSERT ON detail_transaksi
            FOR EACH ROW
            BEGIN
                UPDATE produk SET stok = stok - NEW.qty WHERE id = NEW.produk_id;
            END;
        ";
        cmd.ExecuteNonQuery();

        // 5. Seed Initial Users jika data kosong
        cmd.CommandText = "SELECT COUNT(*) FROM users";
        if (Convert.ToInt32(cmd.ExecuteScalar()) == 0)
        {
            cmd.CommandText = @"
                INSERT INTO users (username, password, nama_lengkap, role) VALUES 
                ('kasir1', 'kasir123', 'Budi Santoso', 'kasir'),
                ('admin1', 'admin123', 'Siti Rahayu', 'admin'),
                ('owner1', 'owner123', 'Pak Lontar', 'owner');
            ";
            cmd.ExecuteNonQuery();
        }

        // 6. Seed Initial Produk jika data kosong
        cmd.CommandText = "SELECT COUNT(*) FROM produk";
        if (Convert.ToInt32(cmd.ExecuteScalar()) == 0)
        {
            cmd.CommandText = @"
                INSERT INTO produk (nama, kategori, emoji, harga, stok) VALUES 
                ('Membership Bulanan', 'Membership', '', 150000, 50),
                ('Membership Harian', 'Membership', '', 25000, 100),
                ('Personal Trainer (1 Sesi)', 'Membership', '', 100000, 20),
                ('Whey Protein Isolate 1kg', 'Suplemen', '', 350000, 15),
                ('Creatine Monohydrate 300g', 'Suplemen', '', 150000, 25),
                ('Air Mineral 600ml', 'Minuman', '', 5000, 80),
                ('Isotonic Sport Drink', 'Minuman', '', 10000, 40),
                ('Handuk Gym Microfiber', 'Aksesoris', '', 35000, 30),
                ('Gym Gloves Leather', 'Aksesoris', '', 75000, 15),
                ('Shaker Gym Bottle', 'Aksesoris', '', 45000, 25);
            ";
            cmd.ExecuteNonQuery();
        }
    }

    public static User? Authenticate(string username, string password)
    {
        using var conn = GetConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT * FROM users WHERE username = @user AND password = @pass AND is_active = 1";
        cmd.Parameters.AddWithValue("@user", username);
        cmd.Parameters.AddWithValue("@pass", password);
        using var reader = cmd.ExecuteReader();
        if (reader.Read())
        {
            return new User
            {
                Id = Convert.ToInt32(reader["id"]),
                Username = reader["username"].ToString() ?? "",
                Password = reader["password"].ToString() ?? "",
                NamaLengkap = reader["nama_lengkap"].ToString() ?? "",
                Role = reader["role"].ToString() ?? "",
                IsActive = Convert.ToBoolean(reader["is_active"]),
                CreatedAt = Convert.ToDateTime(reader["created_at"])
            };
        }
        return null;
    }

    public static List<Produk> GetAllProduk(bool activeOnly = true)
    {
        var list = new List<Produk>();
        using var conn = GetConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT * FROM produk" + (activeOnly ? " WHERE is_active = 1" : "") + " ORDER BY id";
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            string kat = "Membership";
            try
            {
                kat = reader["kategori"]?.ToString() ?? "Membership";
            }
            catch { }

            list.Add(new Produk
            {
                Id = Convert.ToInt32(reader["id"]),
                Nama = reader["nama"].ToString() ?? "",
                Kategori = kat,
                Emoji = reader["emoji"]?.ToString() ?? "",
                Harga = Convert.ToDecimal(reader["harga"]),
                Stok = Convert.ToInt32(reader["stok"]),
                IsActive = Convert.ToBoolean(reader["is_active"]),
                CreatedAt = Convert.ToDateTime(reader["created_at"]),
                UpdatedAt = Convert.ToDateTime(reader["updated_at"])
            });
        }
        return list;
    }

    public static void AddProduk(string nama, string kategori, decimal harga, int stok)
    {
        using var conn = GetConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "INSERT INTO produk (nama, kategori, emoji, harga, stok) VALUES (@nama, @kategori, '', @harga, @stok)";
        cmd.Parameters.AddWithValue("@nama", nama);
        cmd.Parameters.AddWithValue("@kategori", kategori);
        cmd.Parameters.AddWithValue("@harga", harga);
        cmd.Parameters.AddWithValue("@stok", stok);
        cmd.ExecuteNonQuery();
    }

    public static void UpdateProduk(int id, string nama, string kategori, decimal harga, int stok)
    {
        using var conn = GetConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "UPDATE produk SET nama = @nama, kategori = @kategori, harga = @harga, stok = @stok WHERE id = @id";
        cmd.Parameters.AddWithValue("@nama", nama);
        cmd.Parameters.AddWithValue("@kategori", kategori);
        cmd.Parameters.AddWithValue("@harga", harga);
        cmd.Parameters.AddWithValue("@stok", stok);
        cmd.Parameters.AddWithValue("@id", id);
        cmd.ExecuteNonQuery();
    }

    public static bool DeleteProduk(int id)
    {
        using var conn = GetConnection();
        using var cmd = conn.CreateCommand();
        try
        {
            cmd.CommandText = "DELETE FROM produk WHERE id = @id";
            cmd.Parameters.AddWithValue("@id", id);
            cmd.ExecuteNonQuery();
            return true;
        }
        catch
        {
            cmd.Parameters.Clear();
            cmd.CommandText = "UPDATE produk SET is_active = 0 WHERE id = @id";
            cmd.Parameters.AddWithValue("@id", id);
            cmd.ExecuteNonQuery();
            return false;
        }
    }

    public static void SetProdukActive(int id, bool active)
    {
        using var conn = GetConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "UPDATE produk SET is_active = @active WHERE id = @id";
        cmd.Parameters.AddWithValue("@active", active ? 1 : 0);
        cmd.Parameters.AddWithValue("@id", id);
        cmd.ExecuteNonQuery();
    }

    public static List<User> GetAllUsers()
    {
        var list = new List<User>();
        using var conn = GetConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT * FROM users ORDER BY id";
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            list.Add(new User
            {
                Id = Convert.ToInt32(reader["id"]),
                Username = reader["username"].ToString() ?? "",
                Password = reader["password"].ToString() ?? "",
                NamaLengkap = reader["nama_lengkap"].ToString() ?? "",
                Role = reader["role"].ToString() ?? "",
                IsActive = Convert.ToBoolean(reader["is_active"]),
                CreatedAt = Convert.ToDateTime(reader["created_at"])
            });
        }
        return list;
    }

    public static void AddUser(string username, string password, string namaLengkap, string role)
    {
        using var conn = GetConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "INSERT INTO users (username, password, nama_lengkap, role) VALUES (@username, @password, @nama, @role)";
        cmd.Parameters.AddWithValue("@username", username);
        cmd.Parameters.AddWithValue("@password", password);
        cmd.Parameters.AddWithValue("@nama", namaLengkap);
        cmd.Parameters.AddWithValue("@role", role);
        cmd.ExecuteNonQuery();
    }

    public static void UpdateUser(int id, string username, string namaLengkap, string role, string? newPassword = null)
    {
        using var conn = GetConnection();
        using var cmd = conn.CreateCommand();
        if (string.IsNullOrEmpty(newPassword))
        {
            cmd.CommandText = "UPDATE users SET username = @username, nama_lengkap = @nama, role = @role WHERE id = @id";
        }
        else
        {
            cmd.CommandText = "UPDATE users SET username = @username, nama_lengkap = @nama, role = @role, password = @password WHERE id = @id";
            cmd.Parameters.AddWithValue("@password", newPassword);
        }
        cmd.Parameters.AddWithValue("@username", username);
        cmd.Parameters.AddWithValue("@nama", namaLengkap);
        cmd.Parameters.AddWithValue("@role", role);
        cmd.Parameters.AddWithValue("@id", id);
        cmd.ExecuteNonQuery();
    }

    public static void SetUserActive(int id, bool active)
    {
        using var conn = GetConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "UPDATE users SET is_active = @active WHERE id = @id";
        cmd.Parameters.AddWithValue("@active", active ? 1 : 0);
        cmd.Parameters.AddWithValue("@id", id);
        cmd.ExecuteNonQuery();
    }

    public static string CreateTransaksi(int kasirId, decimal total, decimal bayar, decimal kembalian, List<DetailTransaksi> details)
    {
        using var conn = GetConnection();
        using var tx = conn.BeginTransaction();
        try
        {
            string datePrefix = DateTime.Now.ToString("yyyyMMdd");
            using var cmd = conn.CreateCommand();
            cmd.Transaction = tx;

            cmd.CommandText = "SELECT kode_transaksi FROM transaksi WHERE kode_transaksi LIKE @prefix ORDER BY id DESC LIMIT 1";
            cmd.Parameters.AddWithValue("@prefix", $"TRX-{datePrefix}-%");

            var lastCode = cmd.ExecuteScalar() as string;
            int nextNum = 1;
            if (lastCode != null)
            {
                var parts = lastCode.Split('-');
                if (parts.Length == 3 && int.TryParse(parts[2], out int lastNum))
                {
                    nextNum = lastNum + 1;
                }
            }
            string newCode = $"TRX-{datePrefix}-{nextNum:D4}";

            cmd.CommandText = @"
                INSERT INTO transaksi (kode_transaksi, kasir_id, total, bayar, kembalian) 
                VALUES (@kode, @kasir, @total, @bayar, @kembalian); 
                SELECT LAST_INSERT_ID();";

            cmd.Parameters.Clear();
            cmd.Parameters.AddWithValue("@kode", newCode);
            cmd.Parameters.AddWithValue("@kasir", kasirId);
            cmd.Parameters.AddWithValue("@total", total);
            cmd.Parameters.AddWithValue("@bayar", bayar);
            cmd.Parameters.AddWithValue("@kembalian", kembalian);

            long trxId = Convert.ToInt64(cmd.ExecuteScalar());

            cmd.CommandText = "INSERT INTO detail_transaksi (transaksi_id, produk_id, nama_produk, harga_satuan, qty, subtotal) VALUES (@trx_id, @produk_id, @nama, @harga, @qty, @subtotal)";

            cmd.Parameters.Clear();
            var pTrxId = cmd.Parameters.Add("@trx_id", MySqlDbType.Int64);
            var pProdukId = cmd.Parameters.Add("@produk_id", MySqlDbType.Int32);
            var pNama = cmd.Parameters.Add("@nama", MySqlDbType.VarChar);
            var pHarga = cmd.Parameters.Add("@harga", MySqlDbType.Decimal);
            var pQty = cmd.Parameters.Add("@qty", MySqlDbType.Int32);
            var pSubtotal = cmd.Parameters.Add("@subtotal", MySqlDbType.Decimal);

            foreach (var detail in details)
            {
                pTrxId.Value = trxId;
                pProdukId.Value = detail.ProdukId;
                pNama.Value = detail.NamaProduk;
                pHarga.Value = detail.HargaSatuan;
                pQty.Value = detail.Qty;
                pSubtotal.Value = detail.Subtotal;
                cmd.ExecuteNonQuery();
            }

            tx.Commit();
            return newCode;
        }
        catch
        {
            tx.Rollback();
            throw;
        }
    }

    public static List<Transaksi> GetTransaksi(DateTime? from = null, DateTime? to = null)
    {
        var list = new List<Transaksi>();
        using var conn = GetConnection();
        using var cmd = conn.CreateCommand();
        string sql = @"
            SELECT t.*, u.nama_lengkap 
            FROM transaksi t
            JOIN users u ON t.kasir_id = u.id
            WHERE 1=1";

        if (from.HasValue)
        {
            sql += " AND DATE(t.tanggal) >= DATE(@from)";
            cmd.Parameters.AddWithValue("@from", from.Value.ToString("yyyy-MM-dd"));
        }
        if (to.HasValue)
        {
            sql += " AND DATE(t.tanggal) <= DATE(@to)";
            cmd.Parameters.AddWithValue("@to", to.Value.ToString("yyyy-MM-dd"));
        }
        sql += " ORDER BY t.id DESC";

        cmd.CommandText = sql;
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            list.Add(new Transaksi
            {
                Id = Convert.ToInt32(reader["id"]),
                KodeTransaksi = reader["kode_transaksi"].ToString() ?? "",
                KasirId = Convert.ToInt32(reader["kasir_id"]),
                NamaKasir = reader["nama_lengkap"].ToString() ?? "",
                Total = Convert.ToDecimal(reader["total"]),
                Bayar = Convert.ToDecimal(reader["bayar"]),
                Kembalian = Convert.ToDecimal(reader["kembalian"]),
                Tanggal = Convert.ToDateTime(reader["tanggal"])
            });
        }
        return list;
    }

    public static List<DetailTransaksi> GetDetailTransaksi(int transaksiId)
    {
        var list = new List<DetailTransaksi>();
        using var conn = GetConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT * FROM detail_transaksi WHERE transaksi_id = @id ORDER BY id";
        cmd.Parameters.AddWithValue("@id", transaksiId);
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            list.Add(new DetailTransaksi
            {
                Id = Convert.ToInt32(reader["id"]),
                TransaksiId = Convert.ToInt32(reader["transaksi_id"]),
                ProdukId = Convert.ToInt32(reader["produk_id"]),
                NamaProduk = reader["nama_produk"].ToString() ?? "",
                HargaSatuan = Convert.ToDecimal(reader["harga_satuan"]),
                Qty = Convert.ToInt32(reader["qty"]),
                Subtotal = Convert.ToDecimal(reader["subtotal"])
            });
        }
        return list;
    }

    public static void AddLog(int userId, string aksi, string keterangan)
    {
        using var conn = GetConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "INSERT INTO log_aktivitas (user_id, aksi, keterangan) VALUES (@uid, @aksi, @ket)";
        cmd.Parameters.AddWithValue("@uid", userId);
        cmd.Parameters.AddWithValue("@aksi", aksi);
        cmd.Parameters.AddWithValue("@ket", keterangan);
        cmd.ExecuteNonQuery();
    }

    public static List<LogAktivitas> GetLogs(int? limit = 100)
    {
        var list = new List<LogAktivitas>();
        using var conn = GetConnection();
        using var cmd = conn.CreateCommand();

        if (limit.HasValue && limit.Value > 0)
        {
            cmd.CommandText = @"
                SELECT la.*, u.nama_lengkap, u.role
                FROM log_aktivitas la
                JOIN users u ON la.user_id = u.id
                ORDER BY la.waktu DESC
                LIMIT @limit";
            cmd.Parameters.AddWithValue("@limit", limit.Value);
        }
        else
        {
            cmd.CommandText = @"
                SELECT la.*, u.nama_lengkap, u.role
                FROM log_aktivitas la
                JOIN users u ON la.user_id = u.id
                ORDER BY la.waktu DESC";
        }

        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            list.Add(new LogAktivitas
            {
                Id = Convert.ToInt32(reader["id"]),
                UserId = Convert.ToInt32(reader["user_id"]),
                NamaUser = reader["nama_lengkap"].ToString() ?? "",
                Role = reader["role"].ToString() ?? "",
                Aksi = reader["aksi"].ToString() ?? "",
                Keterangan = reader["keterangan"].ToString() ?? "",
                Waktu = Convert.ToDateTime(reader["waktu"])
            });
        }
        return list;
    }
}