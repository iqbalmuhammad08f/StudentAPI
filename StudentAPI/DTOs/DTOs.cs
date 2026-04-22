namespace StudentAPI.DTOs;

// ==================== AUTH REQUEST DTOs ====================
public class RegisterDto
{
    public string Username { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string NamaLengkap { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Role { get; set; } = "admin";
}

public class LoginDto
{
    public string Username { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
}

// ==================== AUTH RESPONSE DTOs ====================
public class LoginResponseDto
{
    public string AccessToken { get; set; } = string.Empty;
    public string TokenType { get; set; } = "Bearer";
    public int ExpiresIn { get; set; }   // dalam detik
    public AdminProfileDto Admin { get; set; } = new();
}

public class AdminProfileDto
{
    public int Id { get; set; }
    public string Username { get; set; } = string.Empty;
    public string NamaLengkap { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
}

// ==================== API RESPONSE WRAPPER ====================
public class ApiResponse<T>
{
    public string Status { get; set; } = "success";
    public T? Data { get; set; }
    public Meta? Meta { get; set; }
}

public class ApiResponseError
{
    public string Status { get; set; } = "error";
    public string Message { get; set; } = string.Empty;
}

public class Meta
{
    public int Total { get; set; }
    public int Page { get; set; }
    public int PerPage { get; set; }
    public int TotalPage { get; set; }
}

// ==================== MAHASISWA DTOs ====================
public class MahasiswaCreateDto
{
    public int ProdiId { get; set; }
    public string Nim { get; set; } = string.Empty;
    public string Nama { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string JenisKelamin { get; set; } = string.Empty;
    public DateOnly? TanggalLahir { get; set; }
    public string? Alamat { get; set; }
    public short Angkatan { get; set; }
    public string Status { get; set; } = "Aktif";
}

public class MahasiswaUpdateDto
{
    public int? ProdiId { get; set; }
    public string? Nama { get; set; }
    public string? Email { get; set; }
    public string? JenisKelamin { get; set; }
    public DateOnly? TanggalLahir { get; set; }
    public string? Alamat { get; set; }
    public short? Angkatan { get; set; }
    public string? Status { get; set; }
}

// ==================== MATA KULIAH DTOs ====================
public class MataKuliahCreateDto
{
    public int ProdiId { get; set; }
    public string Kode { get; set; } = string.Empty;
    public string Nama { get; set; } = string.Empty;
    public short Sks { get; set; }
    public short Semester { get; set; }
}

public class MataKuliahUpdateDto
{
    public string? Nama { get; set; }
    public short? Sks { get; set; }
    public short? Semester { get; set; }
}

// ==================== NILAI DTOs ====================
public class NilaiCreateDto
{
    public int MahasiswaId { get; set; }
    public int MataKuliahId { get; set; }
    public string TahunAjaran { get; set; } = string.Empty;
    public short SemesterAmbil { get; set; }
    public decimal? NilaiAngka { get; set; }
}

public class NilaiUpdateDto
{
    public decimal? NilaiAngka { get; set; }
}

// ==================== PRODI DTOs ====================
public class ProdiCreateDto
{
    public int FakultasId { get; set; }
    public string Kode { get; set; } = string.Empty;
    public string Nama { get; set; } = string.Empty;
    public string Jenjang { get; set; } = string.Empty;
}

public class ProdiUpdateDto
{
    public string? Nama { get; set; }
    public string? Jenjang { get; set; }
}
// ==================== FAKULTAS DTOs ====================
public class FakultasCreateDto
{
    public string Kode { get; set; } = string.Empty;
    public string Nama { get; set; } = string.Empty;
    public string? Dekan { get; set; }
}

public class FakultasUpdateDto
{
    public string Kode { get; set; } = string.Empty;
    public string Nama { get; set; } = string.Empty;
    public string? Dekan { get; set; }
}