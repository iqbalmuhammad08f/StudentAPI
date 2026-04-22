using Dapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StudentAPI.Data;
using StudentAPI.DTOs;
using StudentAPI.Helpers;
using StudentAPI.Models;

namespace StudentAPI.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly DatabaseContext _db;
    private readonly JwtHelper _jwt;

    public AuthController(DatabaseContext db, JwtHelper jwt)
    {
        _db = db;
        _jwt = jwt;
    }

    // POST /api/auth/register
    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] RegisterDto dto)
    {
        // Validasi field wajib
        if (string.IsNullOrWhiteSpace(dto.Username) ||
            string.IsNullOrWhiteSpace(dto.Password) ||
            string.IsNullOrWhiteSpace(dto.NamaLengkap) ||
            string.IsNullOrWhiteSpace(dto.Email))
        {
            return BadRequest(new ApiResponseError
            {
                Message = "Username, password, nama lengkap, dan email wajib diisi."
            });
        }

        // Validasi panjang password minimal 8 karakter
        if (dto.Password.Length < 8)
            return BadRequest(new ApiResponseError
            {
                Message = "Password minimal 8 karakter."
            });

        // Validasi role
        var validRoles = new[] { "superadmin", "admin" };
        if (!validRoles.Contains(dto.Role))
            return BadRequest(new ApiResponseError
            {
                Message = "Role tidak valid. Pilihan: superadmin, admin."
            });

        using var conn = _db.CreateConnection();

        // Cek username sudah ada
        var usernameExists = await conn.ExecuteScalarAsync<bool>(
            "SELECT EXISTS(SELECT 1 FROM admin WHERE username = @Username AND deleted_at IS NULL)",
            new { dto.Username });

        if (usernameExists)
            return Conflict(new ApiResponseError
            {
                Message = $"Username '{dto.Username}' sudah digunakan."
            });

        // Cek email sudah ada
        var emailExists = await conn.ExecuteScalarAsync<bool>(
            "SELECT EXISTS(SELECT 1 FROM admin WHERE email = @Email AND deleted_at IS NULL)",
            new { dto.Email });

        if (emailExists)
            return Conflict(new ApiResponseError
            {
                Message = $"Email '{dto.Email}' sudah terdaftar."
            });

        // Hash password menggunakan BCrypt
        var passwordHash = BCrypt.Net.BCrypt.HashPassword(dto.Password, workFactor: 11);

        var sql = @"
            INSERT INTO admin (username, password_hash, nama_lengkap, email, role, created_at, updated_at)
            VALUES (@Username, @PasswordHash, @NamaLengkap, @Email, @Role, NOW(), NOW())
            RETURNING id";

        var newId = await conn.ExecuteScalarAsync<int>(sql, new
        {
            dto.Username,
            PasswordHash = passwordHash,
            dto.NamaLengkap,
            dto.Email,
            dto.Role
        });

        var created = await conn.QueryFirstAsync<Admin>(
            "SELECT * FROM admin WHERE id = @Id", new { Id = newId });

        return StatusCode(201, new ApiResponse<AdminProfileDto>
        {
            Data = new AdminProfileDto
            {
                Id = created.Id,
                Username = created.Username,
                NamaLengkap = created.NamaLengkap,
                Email = created.Email,
                Role = created.Role
            }
        });
    }

    // POST /api/auth/login
    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Username) || string.IsNullOrWhiteSpace(dto.Password))
            return BadRequest(new ApiResponseError
            {
                Message = "Username dan password wajib diisi."
            });

        using var conn = _db.CreateConnection();

        var admin = await conn.QueryFirstOrDefaultAsync<Admin>(
            "SELECT * FROM admin WHERE username = @Username AND deleted_at IS NULL",
            new { dto.Username });

        if (admin is null || !BCrypt.Net.BCrypt.Verify(dto.Password, admin.PasswordHash))
            return Unauthorized(new ApiResponseError
            {
                Message = "Username atau password salah."
            });

        if (!admin.IsActive)
            return Unauthorized(new ApiResponseError
            {
                Message = "Akun Anda tidak aktif. Hubungi superadmin."
            });

        var token = _jwt.GenerateToken(admin);

        return Ok(new ApiResponse<LoginResponseDto>
        {
            Data = new LoginResponseDto
            {
                AccessToken = token,
                TokenType = "Bearer",
                ExpiresIn = _jwt.GetExpireSeconds(),
                Admin = new AdminProfileDto
                {
                    Id = admin.Id,
                    Username = admin.Username,
                    NamaLengkap = admin.NamaLengkap,
                    Email = admin.Email,
                    Role = admin.Role
                }
            }
        });
    }

    // GET /api/auth/me  —  ambil profil admin yang sedang login
    [HttpGet("me")]
    [Authorize]
    public async Task<IActionResult> Me()
    {
        // Sub claim berisi id admin (di-set saat generate token)
        var adminIdClaim = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)
                        ?? User.FindFirst("sub");

        if (adminIdClaim is null || !int.TryParse(adminIdClaim.Value, out var adminId))
            return Unauthorized(new ApiResponseError { Message = "Token tidak valid." });

        using var conn = _db.CreateConnection();

        var admin = await conn.QueryFirstOrDefaultAsync<Admin>(
            "SELECT * FROM admin WHERE id = @Id AND deleted_at IS NULL AND is_active = TRUE",
            new { Id = adminId });

        if (admin is null)
            return Unauthorized(new ApiResponseError { Message = "Akun tidak ditemukan atau tidak aktif." });

        return Ok(new ApiResponse<AdminProfileDto>
        {
            Data = new AdminProfileDto
            {
                Id = admin.Id,
                Username = admin.Username,
                NamaLengkap = admin.NamaLengkap,
                Email = admin.Email,
                Role = admin.Role
            }
        });
    }
}