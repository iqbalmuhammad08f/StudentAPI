# Student API — Sistem Informasi Akademik Mahasiswa

REST API untuk mengelola data akademik mahasiswa, mencakup data fakultas, program studi, mahasiswa, mata kuliah, dan nilai.

---

## Deskripsi Project

Domain yang dipilih adalah **Sistem Informasi Akademik Mahasiswa**. API ini memungkinkan pengelolaan data mahasiswa secara lengkap mulai dari pendaftaran mahasiswa, pengelolaan mata kuliah, hingga pencatatan nilai dan pembuatan transkrip.

---

## Teknologi yang Digunakan

| Komponen    | Detail                          |
|-------------|---------------------------------|
| Bahasa      | C# (.NET 8)                     |
| Framework   | ASP.NET Core Web API            |
| Database    | PostgreSQL 15+                  |
| ORM/Query   | Dapper (micro-ORM)              |
| Driver DB   | Npgsql                          |
| Auth        | JWT Bearer (BCrypt password)    |
| Docs        | Swagger / OpenAPI               |
| IDE         | Visual Studio 2022              |

---

## Instalasi & Cara Menjalankan

### 1. Prasyarat

Pastikan sudah terinstal:
- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- [PostgreSQL 15+](https://www.postgresql.org/download/)
- [Visual Studio 2022](https://visualstudio.microsoft.com/) atau VS Code

### 2. Clone Repository

```bash
git clone https://github.com/username/StudentAPI.git
```
Setelah clone, 
di Visual Studio: double click file **`StudentAPI.sln`** yang ada di dalam folder `StudentAPI/StudentAPI/`.

### 3. Import Database

**Via Terminal:**
```bash
# Buat database baru di PostgreSQL
psql -U postgres -c "CREATE DATABASE student_api;"

# Import schema dan sample data
psql -U postgres -d student_api -f database.sql
```

**Via pgAdmin:**
1. Buka pgAdmin → klik kanan **Databases** → **Create** → **Database** → nama: `student_api`
2. Klik kanan database `student_api` → **Query Tool**
3. Buka file `database.sql` → klik **Run** (F5)


### 4. Konfigurasi Connection String

Edit file `appsettings.json`:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Host=localhost;Port=5432;Database=student_api;Username=postgres;Password=YOUR_PASSWORD"
  },
  "Jwt": {
    "Key": "GANTI_DENGAN_STRING_ACAK_MINIMAL_32_KARAKTER",
    "Issuer": "StudentAPI",
    "Audience": "StudentAPIClient",
    "ExpireHours": 24
  }
}
```

### 5. Restore Dependencies & Jalankan

```bash
dotnet restore
```



## Struktur Folder

```
StudentAPI/
├── Controllers/
│   ├── AuthController.cs         # Register, Login, Me
│   ├── FakultasController.cs     # CRUD Fakultas
│   ├── ProdiController.cs        # CRUD Program Studi
│   ├── MahasiswaController.cs    # CRUD Mahasiswa + Transkrip
│   ├── MataKuliahController.cs   # CRUD Mata Kuliah
│   └── NilaiController.cs        # CRUD Nilai
├── Models/
│   ├── Models.cs                 # Entity models (Mahasiswa, Prodi, dll)
│   └── Admin.cs                  # Entity model Admin
├── DTOs/
│   ├── DTOs.cs                   # Request/Response DTOs
│   └── AuthDTOs.cs               # DTO khusus autentikasi
├── Data/
│   └── DatabaseContext.cs        # Koneksi database (Npgsql)
├── Helpers/
│   ├── NilaiHelper.cs            # Konversi nilai angka → huruf
│   └── JwtHelper.cs              # Generate & validasi JWT token
├── database.sql                  # DDL + Sample data (siap dijalankan)
├── appsettings.json              # Konfigurasi aplikasi
├── Program.cs                    # Entry point & middleware pipeline
└── StudentAPI.csproj             # Project file & dependencies
```

---

## Desain Database

### Tabel

| Tabel        | Keterangan                      |
|--------------|---------------------------------|
| `fakultas`   | Data fakultas                   |
| `prodi`      | Program studi (FK: fakultas)    |
| `mahasiswa`  | Data mahasiswa (FK: prodi)      |
| `mata_kuliah`| Daftar mata kuliah (FK: prodi)  |
| `nilai`      | Nilai mahasiswa per matkul      |
| `admin`      | Akun admin untuk autentikasi    |

---

## Daftar Endpoint

### Autentikasi
 
| Method | URL                | Keterangan                        |
|--------|--------------------|-----------------------------------|
| POST   | `/api/auth/register` | Daftar akun admin baru          |
| POST   | `/api/auth/login`    | Login dan dapatkan JWT token    |
| GET    | `/api/auth/me`       | Lihat profil admin yang login   |

### Fakultas

| Method | URL                    | Keterangan               |
|--------|------------------------|--------------------------|
| GET    | `/api/fakultas`        | Ambil semua fakultas     |
| GET    | `/api/fakultas/{id}`   | Detail fakultas + prodi  |
| POST   | `/api/fakultas`        | Tambah fakultas baru     |
| PUT    | `/api/fakultas/{id}`   | Update data fakultas     |
| DELETE | `/api/fakultas/{id}`   | Hapus fakultas (soft)    |

### Program Studi

| Method | URL              | Keterangan                            |
|--------|------------------|---------------------------------------|
| GET    | `/api/prodi`     | Ambil semua prodi (`?fakultasId=1`)   |
| GET    | `/api/prodi/{id}`| Detail prodi                          |
| POST   | `/api/prodi`     | Tambah prodi baru                     |
| PUT    | `/api/prodi/{id}`| Update data prodi                     |
| DELETE | `/api/prodi/{id}`| Hapus prodi (soft delete)             |

### Mahasiswa

| Method | URL                           | Keterangan                                       |
|--------|-------------------------------|--------------------------------------------------|
| GET    | `/api/mahasiswa`              | List mahasiswa (`?page&perPage&angkatan&status&search`) |
| GET    | `/api/mahasiswa/{id}`         | Detail mahasiswa by ID                           |
| GET    | `/api/mahasiswa/nim/{nim}`    | Detail mahasiswa by NIM                          |
| GET    | `/api/mahasiswa/{id}/transkrip`| Transkrip nilai + IPK                           |
| POST   | `/api/mahasiswa`              | Tambah mahasiswa baru                            |
| PUT    | `/api/mahasiswa/{id}`         | Update data mahasiswa                            |
| DELETE | `/api/mahasiswa/{id}`         | Hapus mahasiswa (soft delete)                    |

### Mata Kuliah

| Method | URL                    | Keterangan                                |
|--------|------------------------|-------------------------------------------|
| GET    | `/api/mata-kuliah`     | List matkul (`?prodiId=1&semester=3`)     |
| GET    | `/api/mata-kuliah/{id}`| Detail mata kuliah                        |
| POST   | `/api/mata-kuliah`     | Tambah mata kuliah baru                   |
| PUT    | `/api/mata-kuliah/{id}`| Update mata kuliah                        |
| DELETE | `/api/mata-kuliah/{id}`| Hapus mata kuliah (soft delete)           |

### Nilai

| Method | URL            | Keterangan                                             |
|--------|----------------|--------------------------------------------------------|
| GET    | `/api/nilai`   | List nilai (`?mahasiswaId=1&mataKuliahId=1&tahunAjaran=2023/2024`) |
| GET    | `/api/nilai/{id}` | Detail nilai                                        |
| POST   | `/api/nilai`   | Input nilai baru (nilai huruf otomatis dihitung)       |
| PUT    | `/api/nilai/{id}` | Update nilai                                        |
| DELETE | `/api/nilai/{id}` | Hapus nilai (hard delete)                           |

---

## Video Presentasi

> Link video: https://youtu.be/GRxkQqSp8-8
