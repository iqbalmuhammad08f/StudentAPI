namespace StudentAPI.Models;

public class Admin
{
    public int Id { get; set; }
    public string Username { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string NamaLengkap { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Role { get; set; } = "admin";
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public DateTime? DeletedAt { get; set; }
}

public class Fakultas
{
    public int Id { get; set; }
    public string Kode { get; set; } = string.Empty;
    public string Nama { get; set; } = string.Empty;
    public string? Dekan { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public DateTime? DeletedAt { get; set; }
}

public class Prodi
{
    public int Id { get; set; }
    public int FakultasId { get; set; }
    public string Kode { get; set; } = string.Empty;
    public string Nama { get; set; } = string.Empty;
    public string Jenjang { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public DateTime? DeletedAt { get; set; }

    // Navigation
    public string? NamaFakultas { get; set; }
}

public class Mahasiswa
{
    public int Id { get; set; }
    public int ProdiId { get; set; }
    public string Nim { get; set; } = string.Empty;
    public string Nama { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string JenisKelamin { get; set; } = string.Empty;
    public DateOnly? TanggalLahir { get; set; }
    public string? Alamat { get; set; }
    public short Angkatan { get; set; }
    public string Status { get; set; } = "Aktif";
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public DateTime? DeletedAt { get; set; }

    // Navigation
    public string? NamaProdi { get; set; }
    public string? NamaFakultas { get; set; }
}

public class MataKuliah
{
    public int Id { get; set; }
    public int ProdiId { get; set; }
    public string Kode { get; set; } = string.Empty;
    public string Nama { get; set; } = string.Empty;
    public short Sks { get; set; }
    public short Semester { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public DateTime? DeletedAt { get; set; }

    // Navigation
    public string? NamaProdi { get; set; }
}

public class Nilai
{
    public int Id { get; set; }
    public int MahasiswaId { get; set; }
    public int MataKuliahId { get; set; }
    public string TahunAjaran { get; set; } = string.Empty;
    public short SemesterAmbil { get; set; }
    public decimal? NilaiAngka { get; set; }
    public string? NilaiHuruf { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    // Navigation
    public string? NamaMahasiswa { get; set; }
    public string? NimMahasiswa { get; set; }
    public string? NamaMataKuliah { get; set; }
    public string? KodeMataKuliah { get; set; }
}