using Dapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StudentAPI.Data;
using StudentAPI.DTOs;
using StudentAPI.Helpers;
using StudentAPI.Models;

namespace StudentAPI.Controllers;

[ApiController]
[Route("api/nilai")]
public class NilaiController : ControllerBase
{
    private readonly DatabaseContext _db;

    public NilaiController(DatabaseContext db)
    {
        _db = db;
    }

    // GET /api/nilai?mahasiswaId=1&tahunAjaran=2023/2024
    [HttpGet]
    public async Task<IActionResult> GetAll(
        [FromQuery] int page = 1,
        [FromQuery] int perPage = 10,
        [FromQuery] int? mahasiswaId = null,
        [FromQuery] int? mataKuliahId = null,
        [FromQuery] string? tahunAjaran = null)
    {
        if (page < 1) page = 1;
        if (perPage < 1) perPage = 10;

        using var conn = _db.CreateConnection();

        var where = "WHERE 1=1";
        var parameters = new DynamicParameters();

        if (mahasiswaId.HasValue)
        {
            where += " AND n.mahasiswa_id = @MahasiswaId";
            parameters.Add("MahasiswaId", mahasiswaId);
        }
        if (mataKuliahId.HasValue)
        {
            where += " AND n.mata_kuliah_id = @MataKuliahId";
            parameters.Add("MataKuliahId", mataKuliahId);
        }
        if (!string.IsNullOrWhiteSpace(tahunAjaran))
        {
            where += " AND n.tahun_ajaran = @TahunAjaran";
            parameters.Add("TahunAjaran", tahunAjaran);
        }

        var countSql = $"SELECT COUNT(*) FROM nilai n {where}";
        var total = await conn.ExecuteScalarAsync<int>(countSql, parameters);

        parameters.Add("Limit", perPage);
        parameters.Add("Offset", (page - 1) * perPage);

        var sql = $@"
            SELECT n.*,
                   m.nama as nama_mahasiswa, m.nim as nim_mahasiswa,
                   mk.nama as nama_mata_kuliah, mk.kode as kode_mata_kuliah
            FROM nilai n
            JOIN mahasiswa m ON n.mahasiswa_id = m.id
            JOIN mata_kuliah mk ON n.mata_kuliah_id = mk.id
            {where}
            ORDER BY n.tahun_ajaran DESC, n.semester_ambil DESC
            LIMIT @Limit OFFSET @Offset";

        var data = await conn.QueryAsync<Nilai>(sql, parameters);

        return Ok(new ApiResponse<IEnumerable<Nilai>>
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

    // GET /api/nilai/{id}
    [Authorize]
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        using var conn = _db.CreateConnection();

        var sql = @"
            SELECT n.*,
                   m.nama as nama_mahasiswa, m.nim as nim_mahasiswa,
                   mk.nama as nama_mata_kuliah, mk.kode as kode_mata_kuliah
            FROM nilai n
            JOIN mahasiswa m ON n.mahasiswa_id = m.id
            JOIN mata_kuliah mk ON n.mata_kuliah_id = mk.id
            WHERE n.id = @Id";

        var nilai = await conn.QueryFirstOrDefaultAsync<Nilai>(sql, new { Id = id });

        if (nilai is null)
            return NotFound(new ApiResponseError { Message = $"Nilai dengan ID {id} tidak ditemukan." });

        return Ok(new ApiResponse<Nilai> { Data = nilai });
    }

    // POST /api/nilai


    [Authorize]


    [HttpPost]
    public async Task<IActionResult> Create([FromBody] NilaiCreateDto dto)
    {
        if (dto.SemesterAmbil != 1 && dto.SemesterAmbil != 2)
            return BadRequest(new ApiResponseError { Message = "Semester harus 1 atau 2." });

        if (dto.NilaiAngka.HasValue && (dto.NilaiAngka < 0 || dto.NilaiAngka > 100))
            return BadRequest(new ApiResponseError { Message = "Nilai angka harus antara 0 dan 100." });

        using var conn = _db.CreateConnection();

        var mhsExists = await conn.ExecuteScalarAsync<bool>(
            "SELECT EXISTS(SELECT 1 FROM mahasiswa WHERE id = @Id AND deleted_at IS NULL)",
            new { Id = dto.MahasiswaId });
        if (!mhsExists)
            return BadRequest(new ApiResponseError { Message = $"Mahasiswa dengan ID {dto.MahasiswaId} tidak ditemukan." });

        var mkExists = await conn.ExecuteScalarAsync<bool>(
            "SELECT EXISTS(SELECT 1 FROM mata_kuliah WHERE id = @Id AND deleted_at IS NULL)",
            new { Id = dto.MataKuliahId });
        if (!mkExists)
            return BadRequest(new ApiResponseError { Message = $"Mata kuliah dengan ID {dto.MataKuliahId} tidak ditemukan." });

        var duplikat = await conn.ExecuteScalarAsync<bool>(
            @"SELECT EXISTS(SELECT 1 FROM nilai
              WHERE mahasiswa_id = @MahasiswaId AND mata_kuliah_id = @MataKuliahId
              AND tahun_ajaran = @TahunAjaran AND semester_ambil = @SemesterAmbil)",
            new { dto.MahasiswaId, dto.MataKuliahId, dto.TahunAjaran, dto.SemesterAmbil });
        if (duplikat)
            return Conflict(new ApiResponseError
            {
                Message = "Nilai untuk mahasiswa, mata kuliah, tahun ajaran, dan semester yang sama sudah ada."
            });

        var nilaiHuruf = NilaiHelper.HitungNilaiHuruf(dto.NilaiAngka);

        var sql = @"
            INSERT INTO nilai (mahasiswa_id, mata_kuliah_id, tahun_ajaran, semester_ambil, nilai_angka, nilai_huruf, created_at, updated_at)
            VALUES (@MahasiswaId, @MataKuliahId, @TahunAjaran, @SemesterAmbil, @NilaiAngka, @NilaiHuruf, NOW(), NOW())
            RETURNING id";

        var newId = await conn.ExecuteScalarAsync<int>(sql, new
        {
            dto.MahasiswaId,
            dto.MataKuliahId,
            dto.TahunAjaran,
            dto.SemesterAmbil,
            dto.NilaiAngka,
            NilaiHuruf = nilaiHuruf
        });

        var created = await conn.QueryFirstAsync<Nilai>(
            @"SELECT n.*, m.nama as nama_mahasiswa, m.nim as nim_mahasiswa,
                     mk.nama as nama_mata_kuliah, mk.kode as kode_mata_kuliah
              FROM nilai n
              JOIN mahasiswa m ON n.mahasiswa_id = m.id
              JOIN mata_kuliah mk ON n.mata_kuliah_id = mk.id
              WHERE n.id = @Id", new { Id = newId });

        return CreatedAtAction(nameof(GetById), new { id = newId },
            new ApiResponse<Nilai> { Data = created });
    }

    // PUT /api/nilai/{id}


    [Authorize]


    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, [FromBody] NilaiUpdateDto dto)
    {
        if (dto.NilaiAngka.HasValue && (dto.NilaiAngka < 0 || dto.NilaiAngka > 100))
            return BadRequest(new ApiResponseError { Message = "Nilai angka harus antara 0 dan 100." });

        using var conn = _db.CreateConnection();

        var existing = await conn.QueryFirstOrDefaultAsync<Nilai>(
            "SELECT * FROM nilai WHERE id = @Id", new { Id = id });

        if (existing is null)
            return NotFound(new ApiResponseError { Message = $"Nilai dengan ID {id} tidak ditemukan." });

        var nilaiAngka = dto.NilaiAngka ?? existing.NilaiAngka;
        var nilaiHuruf = NilaiHelper.HitungNilaiHuruf(nilaiAngka);

        await conn.ExecuteAsync(
            @"UPDATE nilai SET nilai_angka = @NilaiAngka, nilai_huruf = @NilaiHuruf, updated_at = NOW()
              WHERE id = @Id",
            new { Id = id, NilaiAngka = nilaiAngka, NilaiHuruf = nilaiHuruf });

        var updated = await conn.QueryFirstAsync<Nilai>(
            @"SELECT n.*, m.nama as nama_mahasiswa, m.nim as nim_mahasiswa,
                     mk.nama as nama_mata_kuliah, mk.kode as kode_mata_kuliah
              FROM nilai n
              JOIN mahasiswa m ON n.mahasiswa_id = m.id
              JOIN mata_kuliah mk ON n.mata_kuliah_id = mk.id
              WHERE n.id = @Id", new { Id = id });

        return Ok(new ApiResponse<Nilai> { Data = updated });
    }

    // DELETE /api/nilai/{id}


    [Authorize]


    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        using var conn = _db.CreateConnection();

        var exists = await conn.ExecuteScalarAsync<bool>(
            "SELECT EXISTS(SELECT 1 FROM nilai WHERE id = @Id)", new { Id = id });

        if (!exists)
            return NotFound(new ApiResponseError { Message = $"Nilai dengan ID {id} tidak ditemukan." });

        await conn.ExecuteAsync("DELETE FROM nilai WHERE id = @Id", new { Id = id });

        return Ok(new ApiResponse<object>
        {
            Data = new { message = $"Nilai dengan ID {id} berhasil dihapus." }
        });
    }
}