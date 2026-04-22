using Dapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StudentAPI.Data;
using StudentAPI.DTOs;
using StudentAPI.Models;

namespace StudentAPI.Controllers;

[ApiController]
[Route("api/mata-kuliah")]
public class MataKuliahController : ControllerBase
{
    private readonly DatabaseContext _db;

    public MataKuliahController(DatabaseContext db)
    {
        _db = db;
    }

    // GET /api/mata-kuliah?prodiId=1&semester=3
    [Authorize]
    [HttpGet]
    public async Task<IActionResult> GetAll(
        [FromQuery] int page = 1,
        [FromQuery] int perPage = 10,
        [FromQuery] int? prodiId = null,
        [FromQuery] short? semester = null)
    {
        if (page < 1) page = 1;
        if (perPage < 1) perPage = 10;

        using var conn = _db.CreateConnection();

        var where = "WHERE mk.deleted_at IS NULL";
        var parameters = new DynamicParameters();

        if (prodiId.HasValue)
        {
            where += " AND mk.prodi_id = @ProdiId";
            parameters.Add("ProdiId", prodiId);
        }
        if (semester.HasValue)
        {
            where += " AND mk.semester = @Semester";
            parameters.Add("Semester", semester);
        }

        var countSql = $"SELECT COUNT(*) FROM mata_kuliah mk {where}";
        var total = await conn.ExecuteScalarAsync<int>(countSql, parameters);

        parameters.Add("Limit", perPage);
        parameters.Add("Offset", (page - 1) * perPage);

        var sql = $@"
            SELECT mk.*, p.nama as nama_prodi
            FROM mata_kuliah mk
            JOIN prodi p ON mk.prodi_id = p.id
            {where}
            ORDER BY mk.semester, mk.kode
            LIMIT @Limit OFFSET @Offset";

        var data = await conn.QueryAsync<MataKuliah>(sql, parameters);

        return Ok(new ApiResponse<IEnumerable<MataKuliah>>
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

    // GET /api/mata-kuliah/{id}
    [Authorize]
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        using var conn = _db.CreateConnection();

        var sql = @"
            SELECT mk.*, p.nama as nama_prodi
            FROM mata_kuliah mk
            JOIN prodi p ON mk.prodi_id = p.id
            WHERE mk.id = @Id AND mk.deleted_at IS NULL";

        var mk = await conn.QueryFirstOrDefaultAsync<MataKuliah>(sql, new { Id = id });

        if (mk is null)
            return NotFound(new ApiResponseError { Message = $"Mata kuliah dengan ID {id} tidak ditemukan." });

        return Ok(new ApiResponse<MataKuliah> { Data = mk });
    }

    // POST /api/mata-kuliah


    [Authorize]


    [HttpPost]
    public async Task<IActionResult> Create([FromBody] MataKuliahCreateDto dto)
    {
        if (dto.Sks < 1 || dto.Sks > 6)
            return BadRequest(new ApiResponseError { Message = "SKS harus antara 1 sampai 6." });

        if (dto.Semester < 1 || dto.Semester > 8)
            return BadRequest(new ApiResponseError { Message = "Semester harus antara 1 sampai 8." });

        using var conn = _db.CreateConnection();

        var prodiExists = await conn.ExecuteScalarAsync<bool>(
            "SELECT EXISTS(SELECT 1 FROM prodi WHERE id = @Id AND deleted_at IS NULL)",
            new { Id = dto.ProdiId });
        if (!prodiExists)
            return BadRequest(new ApiResponseError { Message = $"Prodi dengan ID {dto.ProdiId} tidak ditemukan." });

        var kodeExists = await conn.ExecuteScalarAsync<bool>(
            "SELECT EXISTS(SELECT 1 FROM mata_kuliah WHERE kode = @Kode AND deleted_at IS NULL)",
            new { Kode = dto.Kode });
        if (kodeExists)
            return Conflict(new ApiResponseError { Message = $"Kode mata kuliah {dto.Kode} sudah digunakan." });

        var sql = @"
            INSERT INTO mata_kuliah (prodi_id, kode, nama, sks, semester, created_at, updated_at)
            VALUES (@ProdiId, @Kode, @Nama, @Sks, @Semester, NOW(), NOW())
            RETURNING id";

        var newId = await conn.ExecuteScalarAsync<int>(sql, dto);

        var created = await conn.QueryFirstAsync<MataKuliah>(
            @"SELECT mk.*, p.nama as nama_prodi
              FROM mata_kuliah mk
              JOIN prodi p ON mk.prodi_id = p.id
              WHERE mk.id = @Id", new { Id = newId });

        return CreatedAtAction(nameof(GetById), new { id = newId },
            new ApiResponse<MataKuliah> { Data = created });
    }

    // PUT /api/mata-kuliah/{id}


    [Authorize]


    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, [FromBody] MataKuliahUpdateDto dto)
    {
        using var conn = _db.CreateConnection();

        var existing = await conn.QueryFirstOrDefaultAsync<MataKuliah>(
            "SELECT * FROM mata_kuliah WHERE id = @Id AND deleted_at IS NULL", new { Id = id });

        if (existing is null)
            return NotFound(new ApiResponseError { Message = $"Mata kuliah dengan ID {id} tidak ditemukan." });

        if (dto.Sks.HasValue && (dto.Sks < 1 || dto.Sks > 6))
            return BadRequest(new ApiResponseError { Message = "SKS harus antara 1 sampai 6." });

        if (dto.Semester.HasValue && (dto.Semester < 1 || dto.Semester > 8))
            return BadRequest(new ApiResponseError { Message = "Semester harus antara 1 sampai 8." });

        await conn.ExecuteAsync(
            @"UPDATE mata_kuliah SET
                nama       = @Nama,
                sks        = @Sks,
                semester   = @Semester,
                updated_at = NOW()
              WHERE id = @Id AND deleted_at IS NULL",
            new
            {
                Id = id,
                Nama = dto.Nama ?? existing.Nama,
                Sks = dto.Sks ?? existing.Sks,
                Semester = dto.Semester ?? existing.Semester
            });

        var updated = await conn.QueryFirstAsync<MataKuliah>(
            @"SELECT mk.*, p.nama as nama_prodi
              FROM mata_kuliah mk
              JOIN prodi p ON mk.prodi_id = p.id
              WHERE mk.id = @Id", new { Id = id });

        return Ok(new ApiResponse<MataKuliah> { Data = updated });
    }

    // DELETE /api/mata-kuliah/{id}  (soft delete)


    [Authorize]


    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        using var conn = _db.CreateConnection();

        var exists = await conn.ExecuteScalarAsync<bool>(
            "SELECT EXISTS(SELECT 1 FROM mata_kuliah WHERE id = @Id AND deleted_at IS NULL)",
            new { Id = id });

        if (!exists)
            return NotFound(new ApiResponseError { Message = $"Mata kuliah dengan ID {id} tidak ditemukan." });

        await conn.ExecuteAsync(
            "UPDATE mata_kuliah SET deleted_at = NOW(), updated_at = NOW() WHERE id = @Id",
            new { Id = id });

        return Ok(new ApiResponse<object>
        {
            Data = new { message = $"Mata kuliah dengan ID {id} berhasil dihapus." }
        });
    }
}