using Dapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StudentAPI.Data;
using StudentAPI.DTOs;
using StudentAPI.Helpers;
using StudentAPI.Models;

namespace StudentAPI.Controllers;

[ApiController]
[Route("api/mahasiswa")]
public class MahasiswaController : ControllerBase
{
    private readonly DatabaseContext _db;

    public MahasiswaController(DatabaseContext db)
    {
        _db = db;
    }

    // GET /api/mahasiswa?page=1&perPage=10&angkatan=2023&status=Aktif&search=budi
    [Authorize]
    [HttpGet]
    public async Task<IActionResult> GetAll(
        [FromQuery] int page = 1,
        [FromQuery] int perPage = 10,
        [FromQuery] short? angkatan = null,
        [FromQuery] string? status = null,
        [FromQuery] string? search = null)
    {
        if (page < 1) page = 1;
        if (perPage < 1) perPage = 10;

        using var conn = _db.CreateConnection();

        var where = "WHERE m.deleted_at IS NULL";
        var parameters = new DynamicParameters();

        if (angkatan.HasValue)
        {
            where += " AND m.angkatan = @Angkatan";
            parameters.Add("Angkatan", angkatan);
        }
        if (!string.IsNullOrWhiteSpace(status))
        {
            where += " AND m.status = @Status";
            parameters.Add("Status", status);
        }
        if (!string.IsNullOrWhiteSpace(search))
        {
            where += " AND (m.nama ILIKE @Search OR m.nim ILIKE @Search OR m.email ILIKE @Search)";
            parameters.Add("Search", $"%{search}%");
        }

        var countSql = $"SELECT COUNT(*) FROM mahasiswa m {where}";
        var total = await conn.ExecuteScalarAsync<int>(countSql, parameters);

        parameters.Add("Limit", perPage);
        parameters.Add("Offset", (page - 1) * perPage);

        var sql = $@"
            SELECT m.*, p.nama as nama_prodi, f.nama as nama_fakultas
            FROM mahasiswa m
            JOIN prodi p ON m.prodi_id = p.id
            JOIN fakultas f ON p.fakultas_id = f.id
            {where}
            ORDER BY m.id DESC
            LIMIT @Limit OFFSET @Offset";

        var data = await conn.QueryAsync<Mahasiswa>(sql, parameters);

        return Ok(new ApiResponse<IEnumerable<Mahasiswa>>
        {
            Status = "success",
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

    // GET /api/mahasiswa/{id}
    [Authorize]
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        using var conn = _db.CreateConnection();

        var sql = @"
            SELECT m.*, p.nama as nama_prodi, f.nama as nama_fakultas
            FROM mahasiswa m
            JOIN prodi p ON m.prodi_id = p.id
            JOIN fakultas f ON p.fakultas_id = f.id
            WHERE m.id = @Id AND m.deleted_at IS NULL";

        var mahasiswa = await conn.QueryFirstOrDefaultAsync<Mahasiswa>(sql, new { Id = id });

        if (mahasiswa is null)
            return NotFound(new ApiResponseError { Message = $"Mahasiswa dengan ID {id} tidak ditemukan." });

        return Ok(new ApiResponse<Mahasiswa> { Data = mahasiswa });
    }

    // GET /api/mahasiswa/nim/{nim}
    [Authorize]
    [HttpGet("nim/{nim}")]
    public async Task<IActionResult> GetByNim(string nim)
    {
        using var conn = _db.CreateConnection();

        var sql = @"
            SELECT m.*, p.nama as nama_prodi, f.nama as nama_fakultas
            FROM mahasiswa m
            JOIN prodi p ON m.prodi_id = p.id
            JOIN fakultas f ON p.fakultas_id = f.id
            WHERE m.nim = @Nim AND m.deleted_at IS NULL";

        var mahasiswa = await conn.QueryFirstOrDefaultAsync<Mahasiswa>(sql, new { Nim = nim });

        if (mahasiswa is null)
            return NotFound(new ApiResponseError { Message = $"Mahasiswa dengan NIM {nim} tidak ditemukan." });

        return Ok(new ApiResponse<Mahasiswa> { Data = mahasiswa });
    }

    // POST /api/mahasiswa


    [Authorize]


    [HttpPost]
    public async Task<IActionResult> Create([FromBody] MahasiswaCreateDto dto)
    {
        if (!ModelState.IsValid)
            return BadRequest(new ApiResponseError { Message = "Data tidak valid." });

        // Validasi JenisKelamin
        if (dto.JenisKelamin != "L" && dto.JenisKelamin != "P")
            return BadRequest(new ApiResponseError { Message = "Jenis kelamin harus 'L' atau 'P'." });

        // Validasi Status
        var validStatus = new[] { "Aktif", "Cuti", "Lulus", "DO" };
        if (!validStatus.Contains(dto.Status))
            return BadRequest(new ApiResponseError { Message = "Status tidak valid. Pilihan: Aktif, Cuti, Lulus, DO." });

        using var conn = _db.CreateConnection();

        // Cek prodi exist
        var prodiExists = await conn.ExecuteScalarAsync<bool>(
            "SELECT EXISTS(SELECT 1 FROM prodi WHERE id = @Id AND deleted_at IS NULL)",
            new { Id = dto.ProdiId });
        if (!prodiExists)
            return BadRequest(new ApiResponseError { Message = $"Prodi dengan ID {dto.ProdiId} tidak ditemukan." });

        // Cek NIM dan email unik
        var nimExists = await conn.ExecuteScalarAsync<bool>(
            "SELECT EXISTS(SELECT 1 FROM mahasiswa WHERE nim = @Nim AND deleted_at IS NULL)",
            new { Nim = dto.Nim });
        if (nimExists)
            return Conflict(new ApiResponseError { Message = $"NIM {dto.Nim} sudah terdaftar." });

        var emailExists = await conn.ExecuteScalarAsync<bool>(
            "SELECT EXISTS(SELECT 1 FROM mahasiswa WHERE email = @Email AND deleted_at IS NULL)",
            new { Email = dto.Email });
        if (emailExists)
            return Conflict(new ApiResponseError { Message = $"Email {dto.Email} sudah terdaftar." });

        var sql = @"
            INSERT INTO mahasiswa (prodi_id, nim, nama, email, jenis_kelamin, tanggal_lahir, alamat, angkatan, status, created_at, updated_at)
            VALUES (@ProdiId, @Nim, @Nama, @Email, @JenisKelamin, @TanggalLahir, @Alamat, @Angkatan, @Status, NOW(), NOW())
            RETURNING id";

        var newId = await conn.ExecuteScalarAsync<int>(sql, dto);

        var created = await conn.QueryFirstAsync<Mahasiswa>(
            @"SELECT m.*, p.nama as nama_prodi, f.nama as nama_fakultas
              FROM mahasiswa m
              JOIN prodi p ON m.prodi_id = p.id
              JOIN fakultas f ON p.fakultas_id = f.id
              WHERE m.id = @Id", new { Id = newId });

        return CreatedAtAction(nameof(GetById), new { id = newId },
            new ApiResponse<Mahasiswa> { Data = created });
    }

    // PUT /api/mahasiswa/{id}


    [Authorize]


    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, [FromBody] MahasiswaUpdateDto dto)
    {
        using var conn = _db.CreateConnection();

        var existing = await conn.QueryFirstOrDefaultAsync<Mahasiswa>(
            "SELECT * FROM mahasiswa WHERE id = @Id AND deleted_at IS NULL", new { Id = id });

        if (existing is null)
            return NotFound(new ApiResponseError { Message = $"Mahasiswa dengan ID {id} tidak ditemukan." });

        if (dto.JenisKelamin != null && dto.JenisKelamin != "L" && dto.JenisKelamin != "P")
            return BadRequest(new ApiResponseError { Message = "Jenis kelamin harus 'L' atau 'P'." });

        var validStatus = new[] { "Aktif", "Cuti", "Lulus", "DO" };
        if (dto.Status != null && !validStatus.Contains(dto.Status))
            return BadRequest(new ApiResponseError { Message = "Status tidak valid." });

        if (dto.Email != null)
        {
            var emailExists = await conn.ExecuteScalarAsync<bool>(
                "SELECT EXISTS(SELECT 1 FROM mahasiswa WHERE email = @Email AND id != @Id AND deleted_at IS NULL)",
                new { Email = dto.Email, Id = id });
            if (emailExists)
                return Conflict(new ApiResponseError { Message = $"Email {dto.Email} sudah digunakan." });
        }

        var sql = @"
            UPDATE mahasiswa SET
                prodi_id       = @ProdiId,
                nama           = @Nama,
                email          = @Email,
                jenis_kelamin  = @JenisKelamin,
                tanggal_lahir  = @TanggalLahir,
                alamat         = @Alamat,
                angkatan       = @Angkatan,
                status         = @Status,
                updated_at     = NOW()
            WHERE id = @Id AND deleted_at IS NULL";

        await conn.ExecuteAsync(sql, new
        {
            Id = id,
            ProdiId = dto.ProdiId ?? existing.ProdiId,
            Nama = dto.Nama ?? existing.Nama,
            Email = dto.Email ?? existing.Email,
            JenisKelamin = dto.JenisKelamin ?? existing.JenisKelamin,
            TanggalLahir = dto.TanggalLahir ?? existing.TanggalLahir,
            Alamat = dto.Alamat ?? existing.Alamat,
            Angkatan = dto.Angkatan ?? existing.Angkatan,
            Status = dto.Status ?? existing.Status
        });

        var updated = await conn.QueryFirstAsync<Mahasiswa>(
            @"SELECT m.*, p.nama as nama_prodi, f.nama as nama_fakultas
              FROM mahasiswa m
              JOIN prodi p ON m.prodi_id = p.id
              JOIN fakultas f ON p.fakultas_id = f.id
              WHERE m.id = @Id", new { Id = id });

        return Ok(new ApiResponse<Mahasiswa> { Data = updated });
    }

    // DELETE /api/mahasiswa/{id}  (soft delete)


    [Authorize]


    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        using var conn = _db.CreateConnection();

        var exists = await conn.ExecuteScalarAsync<bool>(
            "SELECT EXISTS(SELECT 1 FROM mahasiswa WHERE id = @Id AND deleted_at IS NULL)",
            new { Id = id });

        if (!exists)
            return NotFound(new ApiResponseError { Message = $"Mahasiswa dengan ID {id} tidak ditemukan." });

        await conn.ExecuteAsync(
            "UPDATE mahasiswa SET deleted_at = NOW(), updated_at = NOW() WHERE id = @Id",
            new { Id = id });

        return Ok(new ApiResponse<object>
        {
            Data = new { message = $"Mahasiswa dengan ID {id} berhasil dihapus." }
        });
    }

    // GET /api/mahasiswa/{id}/transkrip
    [HttpGet("{id:int}/transkrip")]
    public async Task<IActionResult> GetTranskrip(int id)
    {
        using var conn = _db.CreateConnection();

        var mahasiswa = await conn.QueryFirstOrDefaultAsync<Mahasiswa>(
            @"SELECT m.*, p.nama as nama_prodi, f.nama as nama_fakultas
              FROM mahasiswa m
              JOIN prodi p ON m.prodi_id = p.id
              JOIN fakultas f ON p.fakultas_id = f.id
              WHERE m.id = @Id AND m.deleted_at IS NULL", new { Id = id });

        if (mahasiswa is null)
            return NotFound(new ApiResponseError { Message = $"Mahasiswa dengan ID {id} tidak ditemukan." });

        var nilaiList = await conn.QueryAsync<Nilai>(
            @"SELECT n.*, mk.nama as nama_mata_kuliah, mk.kode as kode_mata_kuliah,
                     m.nama as nama_mahasiswa, m.nim as nim_mahasiswa
              FROM nilai n
              JOIN mata_kuliah mk ON n.mata_kuliah_id = mk.id
              JOIN mahasiswa m ON n.mahasiswa_id = m.id
              WHERE n.mahasiswa_id = @Id
              ORDER BY n.tahun_ajaran, n.semester_ambil", new { Id = id });

        decimal totalBobot = 0;
        int totalSks = 0;
        foreach (var n in nilaiList)
        {
            var mk = await conn.QueryFirstOrDefaultAsync<MataKuliah>(
                "SELECT sks FROM mata_kuliah WHERE id = @Id", new { Id = n.MataKuliahId });
            if (mk != null && n.NilaiAngka.HasValue)
            {
                totalBobot += n.NilaiAngka.Value * mk.Sks;
                totalSks += mk.Sks;
            }
        }

        var ipk = totalSks > 0 ? Math.Round((totalBobot / totalSks) / 25, 2) : 0;

        return Ok(new ApiResponse<object>
        {
            Data = new
            {
                mahasiswa,
                nilai = nilaiList,
                ringkasan = new
                {
                    total_mata_kuliah = nilaiList.Count(),
                    total_sks = totalSks,
                    ipk
                }
            }
        });
    }
}