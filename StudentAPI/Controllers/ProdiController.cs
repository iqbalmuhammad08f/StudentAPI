using Dapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StudentAPI.Data;
using StudentAPI.DTOs;
using StudentAPI.Models;

namespace StudentAPI.Controllers;

[ApiController]
[Route("api/prodi")]
public class ProdiController : ControllerBase
{
    private readonly DatabaseContext _db;

    public ProdiController(DatabaseContext db)
    {
        _db = db;
    }

    // GET /api/prodi
    [Authorize]
    [HttpGet]
    public async Task<IActionResult> GetAll(
        [FromQuery] int page = 1,
        [FromQuery] int perPage = 10,
        [FromQuery] int? fakultasId = null)
    {
        if (page < 1) page = 1;
        if (perPage < 1) perPage = 10;

        using var conn = _db.CreateConnection();

        var where = "WHERE p.deleted_at IS NULL";
        var parameters = new DynamicParameters();

        if (fakultasId.HasValue)
        {
            where += " AND p.fakultas_id = @FakultasId";
            parameters.Add("FakultasId", fakultasId);
        }

        var total = await conn.ExecuteScalarAsync<int>(
            $"SELECT COUNT(*) FROM prodi p {where}", parameters);

        parameters.Add("Limit", perPage);
        parameters.Add("Offset", (page - 1) * perPage);

        var sql = $@"
            SELECT p.*, f.nama as nama_fakultas
            FROM prodi p
            JOIN fakultas f ON p.fakultas_id = f.id
            {where}
            ORDER BY p.id
            LIMIT @Limit OFFSET @Offset";

        var data = await conn.QueryAsync<Prodi>(sql, parameters);

        return Ok(new ApiResponse<IEnumerable<Prodi>>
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

    // GET /api/prodi/{id}
    [Authorize]
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        using var conn = _db.CreateConnection();

        var prodi = await conn.QueryFirstOrDefaultAsync<Prodi>(
            @"SELECT p.*, f.nama as nama_fakultas FROM prodi p
              JOIN fakultas f ON p.fakultas_id = f.id
              WHERE p.id = @Id AND p.deleted_at IS NULL", new { Id = id });

        if (prodi is null)
            return NotFound(new ApiResponseError { Message = $"Prodi dengan ID {id} tidak ditemukan." });

        return Ok(new ApiResponse<Prodi> { Data = prodi });
    }

    // POST /api/prodi


    [Authorize]


    [HttpPost]
    public async Task<IActionResult> Create([FromBody] ProdiCreateDto dto)
    {
        var validJenjang = new[] { "D3", "S1", "S2", "S3" };
        if (!validJenjang.Contains(dto.Jenjang))
            return BadRequest(new ApiResponseError { Message = "Jenjang tidak valid. Pilihan: D3, S1, S2, S3." });

        using var conn = _db.CreateConnection();

        var fExists = await conn.ExecuteScalarAsync<bool>(
            "SELECT EXISTS(SELECT 1 FROM fakultas WHERE id = @Id AND deleted_at IS NULL)",
            new { Id = dto.FakultasId });
        if (!fExists)
            return BadRequest(new ApiResponseError { Message = $"Fakultas dengan ID {dto.FakultasId} tidak ditemukan." });

        var kodeExists = await conn.ExecuteScalarAsync<bool>(
            "SELECT EXISTS(SELECT 1 FROM prodi WHERE kode = @Kode AND deleted_at IS NULL)",
            new { Kode = dto.Kode });
        if (kodeExists)
            return Conflict(new ApiResponseError { Message = $"Kode prodi {dto.Kode} sudah ada." });

        var newId = await conn.ExecuteScalarAsync<int>(
            @"INSERT INTO prodi (fakultas_id, kode, nama, jenjang, created_at, updated_at)
              VALUES (@FakultasId, @Kode, @Nama, @Jenjang, NOW(), NOW()) RETURNING id", dto);

        var created = await conn.QueryFirstAsync<Prodi>(
            @"SELECT p.*, f.nama as nama_fakultas FROM prodi p
              JOIN fakultas f ON p.fakultas_id = f.id WHERE p.id = @Id", new { Id = newId });

        return CreatedAtAction(nameof(GetById), new { id = newId },
            new ApiResponse<Prodi> { Data = created });
    }

    // PUT /api/prodi/{id}


    [Authorize]


    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, [FromBody] ProdiUpdateDto dto)
    {
        var validJenjang = new[] { "D3", "S1", "S2", "S3" };
        if (dto.Jenjang != null && !validJenjang.Contains(dto.Jenjang))
            return BadRequest(new ApiResponseError { Message = "Jenjang tidak valid. Pilihan: D3, S1, S2, S3." });

        using var conn = _db.CreateConnection();

        var existing = await conn.QueryFirstOrDefaultAsync<Prodi>(
            "SELECT * FROM prodi WHERE id = @Id AND deleted_at IS NULL", new { Id = id });

        if (existing is null)
            return NotFound(new ApiResponseError { Message = $"Prodi dengan ID {id} tidak ditemukan." });

        await conn.ExecuteAsync(
            @"UPDATE prodi SET nama = @Nama, jenjang = @Jenjang, updated_at = NOW() WHERE id = @Id",
            new
            {
                Id = id,
                Nama = dto.Nama ?? existing.Nama,
                Jenjang = dto.Jenjang ?? existing.Jenjang
            });

        var updated = await conn.QueryFirstAsync<Prodi>(
            @"SELECT p.*, f.nama as nama_fakultas FROM prodi p
              JOIN fakultas f ON p.fakultas_id = f.id WHERE p.id = @Id", new { Id = id });

        return Ok(new ApiResponse<Prodi> { Data = updated });
    }

    // DELETE /api/prodi/{id}


    [Authorize]


    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        using var conn = _db.CreateConnection();

        var exists = await conn.ExecuteScalarAsync<bool>(
            "SELECT EXISTS(SELECT 1 FROM prodi WHERE id = @Id AND deleted_at IS NULL)",
            new { Id = id });

        if (!exists)
            return NotFound(new ApiResponseError { Message = $"Prodi dengan ID {id} tidak ditemukan." });

        // Cek apakah ada mahasiswa aktif
        var hasMhs = await conn.ExecuteScalarAsync<bool>(
            "SELECT EXISTS(SELECT 1 FROM mahasiswa WHERE prodi_id = @Id AND deleted_at IS NULL)",
            new { Id = id });
        if (hasMhs)
            return UnprocessableEntity(new ApiResponseError
            {
                Message = "Prodi tidak dapat dihapus karena masih memiliki mahasiswa terdaftar."
            });

        await conn.ExecuteAsync(
            "UPDATE prodi SET deleted_at = NOW(), updated_at = NOW() WHERE id = @Id",
            new { Id = id });

        return Ok(new ApiResponse<object>
        {
            Data = new { message = $"Prodi dengan ID {id} berhasil dihapus." }
        });
    }
}