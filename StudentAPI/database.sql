
DROP TABLE IF EXISTS nilai;
DROP TABLE IF EXISTS mata_kuliah;
DROP TABLE IF EXISTS mahasiswa;
DROP TABLE IF EXISTS prodi;
DROP TABLE IF EXISTS fakultas;


-- 1. TABEL FAKULTAS

CREATE TABLE fakultas (
    id          SERIAL PRIMARY KEY,
    kode        VARCHAR(10)  NOT NULL UNIQUE,
    nama        VARCHAR(100) NOT NULL,
    dekan       VARCHAR(100),
    created_at  TIMESTAMP NOT NULL DEFAULT NOW(),
    updated_at  TIMESTAMP NOT NULL DEFAULT NOW(),
    deleted_at  TIMESTAMP NULL
);

CREATE INDEX idx_fakultas_kode ON fakultas(kode);
CREATE INDEX idx_fakultas_deleted_at ON fakultas(deleted_at);


-- 2. TABEL PRODI

CREATE TABLE prodi (
    id          SERIAL PRIMARY KEY,
    fakultas_id INT          NOT NULL REFERENCES fakultas(id),
    kode        VARCHAR(10)  NOT NULL UNIQUE,
    nama        VARCHAR(100) NOT NULL,
    jenjang     VARCHAR(5)   NOT NULL CHECK (jenjang IN ('D3','S1','S2','S3')),
    created_at  TIMESTAMP NOT NULL DEFAULT NOW(),
    updated_at  TIMESTAMP NOT NULL DEFAULT NOW(),
    deleted_at  TIMESTAMP NULL
);

CREATE INDEX idx_prodi_fakultas_id ON prodi(fakultas_id);
CREATE INDEX idx_prodi_kode ON prodi(kode);


-- 3. TABEL MAHASISWA

CREATE TABLE mahasiswa (
    id          SERIAL PRIMARY KEY,
    prodi_id    INT          NOT NULL REFERENCES prodi(id),
    nim         VARCHAR(20)  NOT NULL UNIQUE,
    nama        VARCHAR(100) NOT NULL,
    email       VARCHAR(100) NOT NULL UNIQUE,
    jenis_kelamin VARCHAR(1) NOT NULL CHECK (jenis_kelamin IN ('L','P')),
    tanggal_lahir DATE,
    alamat      TEXT,
    angkatan    SMALLINT     NOT NULL,
    status      VARCHAR(15)  NOT NULL DEFAULT 'Aktif'
                    CHECK (status IN ('Aktif','Cuti','Lulus','DO')),
    created_at  TIMESTAMP NOT NULL DEFAULT NOW(),
    updated_at  TIMESTAMP NOT NULL DEFAULT NOW(),
    deleted_at  TIMESTAMP NULL
);

CREATE INDEX idx_mahasiswa_nim ON mahasiswa(nim);
CREATE INDEX idx_mahasiswa_prodi_id ON mahasiswa(prodi_id);
CREATE INDEX idx_mahasiswa_angkatan ON mahasiswa(angkatan);
CREATE INDEX idx_mahasiswa_deleted_at ON mahasiswa(deleted_at);


-- 4. TABEL MATA_KULIAH

CREATE TABLE mata_kuliah (
    id          SERIAL PRIMARY KEY,
    prodi_id    INT          NOT NULL REFERENCES prodi(id),
    kode        VARCHAR(15)  NOT NULL UNIQUE,
    nama        VARCHAR(150) NOT NULL,
    sks         SMALLINT     NOT NULL CHECK (sks BETWEEN 1 AND 6),
    semester    SMALLINT     NOT NULL CHECK (semester BETWEEN 1 AND 8),
    created_at  TIMESTAMP NOT NULL DEFAULT NOW(),
    updated_at  TIMESTAMP NOT NULL DEFAULT NOW(),
    deleted_at  TIMESTAMP NULL
);

CREATE INDEX idx_matkul_kode ON mata_kuliah(kode);
CREATE INDEX idx_matkul_prodi_id ON mata_kuliah(prodi_id);


-- 5. TABEL NILAI

CREATE TABLE nilai (
    id             SERIAL PRIMARY KEY,
    mahasiswa_id   INT       NOT NULL REFERENCES mahasiswa(id),
    mata_kuliah_id INT       NOT NULL REFERENCES mata_kuliah(id),
    tahun_ajaran   VARCHAR(10) NOT NULL,
    semester_ambil SMALLINT  NOT NULL CHECK (semester_ambil IN (1,2)),
    nilai_angka    DECIMAL(5,2) CHECK (nilai_angka BETWEEN 0 AND 100),
    nilai_huruf    VARCHAR(2) CHECK (nilai_huruf IN ('A','AB','B','BC','C','D','E')),
    created_at     TIMESTAMP NOT NULL DEFAULT NOW(),
    updated_at     TIMESTAMP NOT NULL DEFAULT NOW(),
    UNIQUE (mahasiswa_id, mata_kuliah_id, tahun_ajaran, semester_ambil)
);

CREATE INDEX idx_nilai_mahasiswa_id ON nilai(mahasiswa_id);
CREATE INDEX idx_nilai_matkul_id ON nilai(mata_kuliah_id);


-- 6. TABEL ADMIN (untuk autentikasi JWT)

DROP TABLE IF EXISTS admin;

CREATE TABLE admin (
    id            SERIAL PRIMARY KEY,
    username      VARCHAR(50)  NOT NULL UNIQUE,
    password_hash VARCHAR(255) NOT NULL,
    nama_lengkap  VARCHAR(100) NOT NULL,
    email         VARCHAR(100) NOT NULL UNIQUE,
    role          VARCHAR(20)  NOT NULL DEFAULT 'admin'
                      CHECK (role IN ('superadmin','admin')),
    is_active     BOOLEAN      NOT NULL DEFAULT TRUE,
    created_at    TIMESTAMP    NOT NULL DEFAULT NOW(),
    updated_at    TIMESTAMP    NOT NULL DEFAULT NOW(),
    deleted_at    TIMESTAMP    NULL
);

CREATE INDEX idx_admin_username ON admin(username);
CREATE INDEX idx_admin_email    ON admin(email);



-- SAMPLE DATA


-- Fakultas
INSERT INTO fakultas (kode, nama, dekan) VALUES
('FASILKOM', 'Fakultas Ilmu Komputer',          'Prof. Dr. Budi Santoso, M.Kom.'),
('FEB',    'Fakultas Ekonomi dan Bisnis',       'Prof. Dr. Sari Indah, M.Si.'),
('FT',     'Fakultas Teknik',                   'Prof. Dr. Hendra Wijaya, M.T.'),
('FKIP',   'Fakultas Keguruan dan Ilmu Pendidikan', 'Dr. Ani Rahayu, M.Pd.'),
('FH',     'Fakultas Hukum',                   'Dr. Ahmad Fauzi, S.H., M.H.');

-- Prodi
INSERT INTO prodi (fakultas_id, kode, nama, jenjang) VALUES
(1, 'TI',   'Teknologi Informasi',        'S1'),
(1, 'SI',   'Sistem Informasi',           'S1'),
(1, 'TK',   'Teknik Komputer',            'S1'),
(2, 'AKT',  'Akuntansi',                  'S1'),
(2, 'MNJ',  'Manajemen',                  'S1'),
(3, 'TS',   'Teknik Sipil',               'S1'),
(4, 'PGSD', 'Pendidikan Guru SD',         'S1'),
(1, 'MTI',  'Magister Teknologi Informasi','S2');

-- Mahasiswa
INSERT INTO mahasiswa (prodi_id, nim, nama, email, jenis_kelamin, tanggal_lahir, alamat, angkatan, status) VALUES
(1, '232410101001', 'Budi Prasetyo',       'budi.prasetyo@student.unej.ac.id',    'L', '2005-03-12', 'Jl. Mawar No.10, Jember',          2023, 'Aktif'),
(1, '232410101002', 'Siti Aminah',         'siti.aminah@student.unej.ac.id',      'P', '2005-07-20', 'Jl. Melati No.5, Bondowoso',        2023, 'Aktif'),
(1, '222410101003', 'Andi Kurniawan',      'andi.kurniawan@student.unej.ac.id',   'L', '2004-01-15', 'Jl. Anggrek No.22, Lumajang',       2022, 'Aktif'),
(2, '222410102001', 'Dewi Ratnasari',      'dewi.ratnasari@student.unej.ac.id',   'P', '2004-09-08', 'Jl. Dahlia No.3, Situbondo',        2022, 'Aktif'),
(2, '212410102002', 'Fajar Hidayat',       'fajar.hidayat@student.unej.ac.id',    'L', '2003-05-30', 'Jl. Kenanga No.7, Banyuwangi',      2021, 'Lulus'),
(3, '232410103001', 'Rini Wulandari',      'rini.wulandari@student.unej.ac.id',   'P', '2005-11-25', 'Jl. Cempaka No.18, Jember',         2023, 'Aktif'),
(1, '202410101004', 'Hendra Setiawan',     'hendra.setiawan@student.unej.ac.id',  'L', '2002-08-14', 'Jl. Flamboyan No.9, Probolinggo',   2020, 'Cuti'),
(4, '232410204001', 'Nanda Permata',       'nanda.permata@student.unej.ac.id',    'P', '2005-04-02', 'Jl. Melati No.33, Jember',          2023, 'Aktif');

-- Mata Kuliah
INSERT INTO mata_kuliah (prodi_id, kode, nama, sks, semester) VALUES
(1, 'TIF101', 'Algoritma dan Pemrograman',      3, 1),
(1, 'TIF102', 'Matematika Diskrit',             3, 1),
(1, 'TIF103', 'Basis Data',                     3, 3),
(1, 'TIF201', 'Pemrograman Berorientasi Objek', 3, 3),
(1, 'TIF202', 'Pemrograman Antarmuka Aplikasi', 3, 5),
(1, 'TIF203', 'Jaringan Komputer',              3, 4),
(2, 'SIF101', 'Pengantar Sistem Informasi',     3, 1),
(2, 'SIF201', 'Analisis dan Desain Sistem',     3, 3);

-- Nilai
INSERT INTO nilai (mahasiswa_id, mata_kuliah_id, tahun_ajaran, semester_ambil, nilai_angka, nilai_huruf) VALUES
(1, 1, '2023/2024', 1, 85.00, 'A'),
(1, 2, '2023/2024', 1, 78.50, 'B'),
(2, 1, '2023/2024', 1, 90.00, 'A'),
(2, 2, '2023/2024', 1, 82.00, 'AB'),
(3, 3, '2022/2023', 2, 75.00, 'BC'),
(3, 4, '2022/2023', 2, 88.00, 'A'),
(3, 5, '2023/2024', 1, 92.00, 'A'),
(4, 7, '2022/2023', 1, 70.00, 'B'),
(4, 8, '2022/2023', 2, 65.00, 'BC'),
(6, 1, '2023/2024', 1, 95.00, 'A');


