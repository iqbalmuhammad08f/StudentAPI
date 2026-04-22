using Dapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StudentAPI.Data;
using StudentAPI.DTOs;
using StudentAPI.Models;

namespace StudentAPI.Controllers;

[ApiController]
[Route("api/fakultas")]
public class FakultasController : ControllerBase
{
    private readonly DatabaseContext _db;

    public FakultasController(DatabaseContext db)
    {
        _db = db;
    }

    // GET /api/fakultas
    [Authorize]
    [HttpGet]
    public async Task<IActionResult> GetAll(
        [FromQuery] int page = 1,
        [FromQuery] int perPage = 10)
    {
        if (page < 1) page = 1;
        if (perPage < 1) perPage = 10;

        using var conn = _db.CreateConnection();

        var total = await conn.ExecuteScalarAsync<int>(
            "SELECT COUNT(*) FROM fakultas WHERE deleted_at IS NULL");

        var data = await conn.QueryAsync<Fakultas>(
            @"SELECT * FROM fakultas WHERE deleted_at IS NULL
              ORDER BY id LIMIT @Limit OFFSET @Offset",
            new { Limit = perPage, Offset = (page - 1) * perPage });

        return Ok(new ApiResponse<IEnumerable<Fakultas>>
        {
            Data = data,
            Meta = new Meta
            {
                Total = total,
                Page = page,
                PerPage = perPage,
                TotalPage = (int)Math.Ceiling((double)total / perPage)
            }
        });
    }

    // GET /api/fakultas/{id}
    [Authorize]
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        using var conn = _db.CreateConnection();

        var fakultas = await conn.QueryFirstOrDefaultAsync<Fakultas>(
            "SELECT * FROM fakultas WHERE id = @Id AND deleted_at IS NULL", new { Id = id });

        if (fakultas is null)
            return NotFound(new ApiResponseError { Message = $"Fakultas dengan ID {id} tidak ditemukan." });

        var prodiList = await conn.QueryAsync<Prodi>(
            "SELECT * FROM prodi WHERE fakultas_id = @Id AND deleted_at IS NULL", new { Id = id });

        return Ok(new ApiResponse<object>
        {
            Data = new { fakultas, prodi = prodiList }
        });
    }

    // POST /api/fakultas
    [Authorize]
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] FakultasCreateDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Kode) || string.IsNullOrWhiteSpace(dto.Nama))
            return BadRequest(new ApiResponseError { Message = "Kode dan Nama wajib diisi." });

        using var conn = _db.CreateConnection();

        var exists = await conn.ExecuteScalarAsync<bool>(
            "SELECT EXISTS(SELECT 1 FROM fakultas WHERE kode = @Kode AND deleted_at IS NULL)",
            new { dto.Kode });
        if (exists)
            return Conflict(new ApiResponseError { Message = $"Kode fakultas '{dto.Kode}' sudah ada." });

        var newId = await conn.ExecuteScalarAsync<int>(
            @"INSERT INTO fakultas (kode, nama, dekan, created_at, updated_at)
              VALUES (@Kode, @Nama, @Dekan, NOW(), NOW()) RETURNING id",
            new { dto.Kode, dto.Nama, dto.Dekan });

        var created = await conn.QueryFirstAsync<Fakultas>(
            "SELECT * FROM fakultas WHERE id = @Id", new { Id = newId });

        return CreatedAtAction(nameof(GetById), new { id = newId },
            new ApiResponse<Fakultas> { Data = created });
    }

    // PUT /api/fakultas/{id}
    [Authorize]
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, [FromBody] FakultasUpdateDto dto)
    {
        using var conn = _db.CreateConnection();

        var existing = await conn.QueryFirstOrDefaultAsync<Fakultas>(
            "SELECT * FROM fakultas WHERE id = @Id AND deleted_at IS NULL", new { Id = id });

        if (existing is null)
            return NotFound(new ApiResponseError { Message = $"Fakultas dengan ID {id} tidak ditemukan." });

        await conn.ExecuteAsync(
            "UPDATE fakultas SET kode = @Kode, nama = @Nama, dekan = @Dekan, updated_at = NOW() WHERE id = @Id",
            new
            {
                Id = id,
                Kode = dto.Kode ?? existing.Kode,
                Nama = dto.Nama ?? existing.Nama,
                Dekan = dto.Dekan ?? existing.Dekan
            });

        var updated = await conn.QueryFirstAsync<Fakultas>(
            "SELECT * FROM fakultas WHERE id = @Id", new { Id = id });

        return Ok(new ApiResponse<Fakultas> { Data = updated });
    }

    // DELETE /api/fakultas/{id}
    [Authorize]
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        using var conn = _db.CreateConnection();

        var exists = await conn.ExecuteScalarAsync<bool>(
            "SELECT EXISTS(SELECT 1 FROM fakultas WHERE id = @Id AND deleted_at IS NULL)",
            new { Id = id });

        if (!exists)
            return NotFound(new ApiResponseError { Message = $"Fakultas dengan ID {id} tidak ditemukan." });

        var hasProdi = await conn.ExecuteScalarAsync<bool>(
            "SELECT EXISTS(SELECT 1 FROM prodi WHERE fakultas_id = @Id AND deleted_at IS NULL)",
            new { Id = id });
        if (hasProdi)
            return UnprocessableEntity(new ApiResponseError
            {
                Message = "Fakultas tidak dapat dihapus karena masih memiliki prodi terdaftar."
            });

        await conn.ExecuteAsync(
            "UPDATE fakultas SET deleted_at = NOW(), updated_at = NOW() WHERE id = @Id",
            new { Id = id });

        return Ok(new ApiResponse<object>
        {
            Data = new { message = $"Fakultas dengan ID {id} berhasil dihapus." }
        });
    }
}