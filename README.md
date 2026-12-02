# KodaWallet — Weekly 8

Weekly 8 melanjutkan pengembangan aplikasi e-wallet dari Weekly 7 dengan fokus pada **.NET Best Practices**, peningkatan kualitas aplikasi, keamanan, reliabilitas database, observability, resilience, caching, dan automated testing.

Aplikasi terdiri dari:

- ASP.NET Core Web API
- ASP.NET Core Identity
- JWT Authentication
- Role-Based Access Control
- Entity Framework Core dan SQL Server
- React + Vite
- xUnit untuk Unit Testing dan Integration Testing

## Tujuan Pengembangan

Tujuan Weekly 8 adalah mengevaluasi dan memperbaiki source code Weekly 7, menjaga seluruh fitur existing agar tetap berfungsi, serta meningkatkan kualitas aplikasi pada area berikut:

- Application architecture
- Code quality
- Application security
- Database reliability
- Observability dan monitoring
- Application resilience
- Caching strategy
- Automated testing

## Struktur Project

```text
weekly7/
├── EWallet.slnx
├── docs/
│   └── database/             # Skrip database dan migrasi manual
├── screenshots/              # Dokumentasi tampilan aplikasi
├── src/
│   ├── EWallet.Api/          # Controller, middleware, exception handling
│   ├── EWallet.Application/  # Use case, service, DTO, Result Pattern
│   ├── EWallet.Domain/       # Entity, enum, dan domain exception
│   ├── EWallet.Infrastructure/
│   │   ├── Persistence/      # DbContext dan Unit of Work
│   │   ├── Repositories/     # Implementasi repository EF Core
│   │   ├── Authentication/   # JWT token service
│   │   ├── Migrations/       # Migrasi Entity Framework
│   │   └── Seeding/          # Data awal aplikasi
│   ├── EWallet.UnitTests/    # Unit test Domain dan Application
│   └── EWallet.IntegrationTests/
│       └── Fixtures/         # WebApplicationFactory dan SQL Server container
└── client/
    └── src/
        ├── components/
        ├── context/
        ├── features/
        ├── pages/
        └── services/
```

## Fitur Utama

- Registrasi dan login pengguna
- Autentikasi menggunakan JWT
- Refresh token dan logout
- ASP.NET Core Identity
- Role-Based Access Control untuk Customer dan Admin
- Manajemen pengguna dan wallet
- Top up menggunakan payment method
- Transfer antar-wallet
- Riwayat transaksi dan wallet mutation
- Audit log
- Dashboard admin
- Idempotency pada top up dan transfer
- Protected route dan role-based navigation pada React

## Arsitektur Aplikasi

Aplikasi menggunakan pemisahan lapisan untuk mengurangi ketergantungan dan memudahkan pengujian:

```mermaid
flowchart LR
    React[React Client] --> Api[ASP.NET Core API]
    Api --> App[Application Services]
    App --> Domain[Domain Models]
    App --> UOW[Unit of Work]
    UOW --> Infra[EF Core Repositories]
    Infra --> Db[(SQL Server)]
    Api --> Auth[Identity dan JWT]
```

### Domain Layer

Domain Layer memuat entity, enum, dan aturan inti yang berkaitan dengan transaksi wallet. Logic domain dipisahkan dari controller dan mekanisme penyimpanan database.

### Application Layer

Application Layer mengelola use case seperti authentication, top up, transfer, transaksi, wallet, dan audit log. Service menggunakan abstraction repository dan Unit of Work sehingga logic dapat diuji secara independen menggunakan Moq.

### Infrastructure Layer

Infrastructure Layer mengimplementasikan repository EF Core, Unit of Work, konfigurasi entity, seeding, migrasi database, JWT token service, dan komunikasi persistence.

### API Layer

API Layer memuat controller, JWT authentication pipeline, authorization, CORS, Scalar/OpenAPI, rate limiting untuk endpoint autentikasi, dan global exception handling.

### React Frontend

Frontend memisahkan halaman, komponen reusable, authentication context, protected route, role-based route, serta service untuk integrasi API.

## Database dan Transaction Reliability

### EF Core dan SQL Server

- Query data menggunakan EF Core.
- Relationship dikonfigurasi melalui Fluent API.
- Index diterapkan pada kolom yang sering digunakan untuk pencarian dan foreign key.
- Migrasi database dikelola oleh Entity Framework Core.
- SQL Server digunakan sebagai database utama dan sebagai database khusus pada Integration Testing.

### Unit of Work

Perubahan data yang saling berkaitan dikelola melalui abstraksi `IUnitOfWork`. Operasi top up, transfer, perubahan saldo, dan pencatatan mutasi wallet harus disimpan dalam satu siklus commit agar dapat di-rollback jika salah satu proses gagal.

### Transaction dan Concurrency

- Top up dan transfer perlu dilakukan dalam database transaction.
- Saldo pengirim dan penerima serta riwayat transaksi harus diperbarui secara atomik.
- Gagal commit atau exception pada proses transfer tidak boleh menyisakan perubahan saldo parsial.
- Request bersamaan perlu dilindungi dari race condition menggunakan kontrol data unik, idempotency record, dan mekanisme concurrency database.
- Proses transfer ke wallet sendiri, saldo tidak cukup, nominal tidak valid, dan wallet tidak aktif harus ditolak.

### Analisis Risk

| Risiko | Dampak | Mitigasi |
|---|---|---|
| Dua transfer diterima bersamaan | Saldo berkurang lebih dari seharusnya | Database transaction dan concurrency control |
| Request duplikat | Transaksi ganda | Idempotency Key dan unique constraint |
| Commit parsial | Saldo dan mutasi tidak sinkron | Unit of Work dan atomic commit |
| Request berbeda memakai key yang sama | Penggantian hasil bisnis yang tidak sah | Request hash pada idempotency record |
| Query tidak terindeks | Respons lambat | Review relationship, index, dan LINQ query |

## Error Handling dan Result Pattern

- `Result<T>` digunakan untuk merepresentasikan business failure pada lapisan Application.
- Validasi error dibedakan dari business error dan unexpected exception.
- Global Exception Handler mengubah exception menjadi respons HTTP yang konsisten.
- Informasi internal, stack trace, dan detail teknis tidak boleh ditampilkan kepada pengguna.
- Response kegagalan menggunakan HTTP status yang sesuai, antara lain:

| Kondisi | HTTP Status |
|---|---|
| Data tidak ditemukan | 404 Not Found |
| Payload atau parameter tidak valid | 400 Bad Request |
| Autentikasi gagal | 401 Unauthorized |
| Tidak memiliki akses | 403 Forbidden |
| Konflik bisnis atau idempotency | 409 Conflict |
| Unexpected exception | 500 Internal Server Error |

## Authentication dan Authorization

- ASP.NET Core Identity digunakan untuk akun dan password.
- JWT digunakan sebagai access token.
- Refresh token digunakan untuk memperpanjang sesi.
- Customer hanya dapat mengakses fitur miliknya.
- Admin memiliki akses pada dashboard, daftar pengguna, dan audit log.
- Protected Route dan Role-Based Route diterapkan pada React.
- Session expiration dan refresh failure harus mengarahkan pengguna ke proses login kembali.
- Secret JWT tidak boleh disimpan sebagai nilai plaintext pada source control.

## Idempotency

Top up dan transfer adalah operasi berisiko duplicate request. Kedua proses menggunakan header:

```http
Idempotency-Key: <key-unik-16-sampai-64-karakter>
```

Aturan idempotency:

1. Key yang sama dan payload yang sama mengembalikan hasil operasi yang sama.
2. Key yang sama dengan payload berbeda ditolak sebagai conflict.
3. Request yang sedang diproses tidak boleh dijalankan ulang secara bersamaan.
4. Duplicate key harus tidak membuat transaksi atau mutasi saldo ganda.
5. Idempotency record dan transaksi perlu menyimpan status, request hash, dan waktu kedaluwarsa.

## Observability dan Monitoring

### Structured Logging

Gunakan `ILogger<T>` untuk mencatat proses penting seperti authentication, top up, transfer, kegagalan database, dan perubahan status wallet.

Gunakan log level sesuai tingkat kejadian:

- `Information` untuk proses normal dan lifecycle aplikasi.
- `Warning` untuk request gagal karena validation atau business conflict.
- `Error` untuk exception, kegagalan database, atau dependency yang tidak tersedia.
- `Critical` untuk kegagalan aplikasi yang mengancam operasional.

### Correlation ID

Setiap request sebaiknya memiliki Correlation ID yang digunakan pada log dan audit log. Correlation ID mempermudah pencarian satu alur request dari API hingga transaksi database.

### Audit Log

Audit log digunakan untuk merekam aktivitas bisnis yang sensitif dan dapat diaudit, seperti perubahan status wallet, transfer, top up, dan tindakan admin. Application log digunakan untuk diagnosa teknis, sedangkan audit log digunakan untuk jejak aktivitas bisnis.

### Health Check

Health check wajib mengevaluasi API dan dependency yang digunakan, paling sedikit:

- Ketersediaan SQL Server
- Ketersediaan Redis setelah Redis diaktifkan
- Status instance API

Contoh endpoint yang disarankan:

```text
/health/live
/health/ready
```

## Redis dan Caching Strategy

Redis sebaiknya digunakan untuk data yang dibaca sering dan berubah relatif jarang. Contoh kandidat cache:

- Informasi payment method aktif
- Data wallet yang sering ditampilkan
- Ringkasan dashboard yang dapat kedaluwarsa
- Hasil pembacaan yang aman untuk disimpan sementara

Strategi yang perlu diterapkan:

- Cache-aside untuk data read-heavy.
- TTL singkat untuk data keuangan agar tidak terlalu lama menggunakan snapshot lama.
- Cache key terstruktur, misalnya `ewallet:wallet:{walletId}`.
- Invalidate atau update cache setelah top up, transfer, perubahan wallet, dan perubahan payment method.
- Redis outage tidak boleh menyebabkan request utama gagal; fallback ke database diperlukan.
- Jangan menyimpan access token, password, atau data sensitif yang tidak diperlukan dalam cache.
- Caching tidak boleh mengungkapkan data pengguna lain.

Status README ini membedakan requirement dan implementasi: Redis, distributed cache, health check Redis, dan resilience eksternal adalah backlog yang harus dicapai sebelum submission jika belum tersedia pada workspace.

## Application Resilience

Dependency yang dapat mengalami kegagalan sementara perlu dilindungi dengan pola resilience:

- Timeout untuk pembacaan atau panggilan dependency.
- Retry dengan backoff untuk kegagalan sementara.
- Circuit breaker untuk mencegah terus-menerus mencoba dependency yang sudah gagal.
- Fallback ke SQL Server saat Redis tidak tersedia.
- Tidak melakukan retry pada operasi finansial yang belum aman secara idempotency.
- Tidak membalik atau mengulang perubahan saldo secara sembarang.

## Unit Testing

Project Unit Testing menggunakan:

- xUnit
- Moq
- Arrange, Act, Assert

Prioritas pengujian:

- Pembuatan transaksi
- Validasi nominal top up
- Transfer ke wallet sendiri
- Saldo tidak mencukupi
- Idempotency key valid dan tidak valid
- Payload berbeda dengan key yang sama
- Request duplicate
- Role dan aturan akses pada Application Service
- Hasil success, failure, dan edge case

Unit test harus independen dari database, SQL Server, Redis, dan aplikasi yang sedang berjalan.

```bash
dotnet test src/EWallet.UnitTests/EWallet.UnitTests.csproj
```

## Integration Testing

Project Integration Testing menggunakan:

- xUnit
- `WebApplicationFactory`
- Testcontainers untuk SQL Server
- Database khusus testing

Prioritas pengujian:

- Registrasi dan login
- JWT dan refresh token
- Authorization dan role
- Endpoint top up dan transfer
- Konsistensi saldo
- Wallet mutation dan transaction history
- Global exception handling
- Idempotency duplicate request
- Middleware dan protected API endpoint

Setiap test harus independen, membersihkan atau membuat state database sendiri, dan menghasilkan hasil konsisten.

```bash
dotnet test src/EWallet.IntegrationTests/EWallet.IntegrationTests.csproj
```

## Menjalankan Project

### Prasyarat

- .NET SDK sesuai `TargetFramework` pada solution
- SQL Server
- Node.js dan npm
- Docker untuk Testcontainers atau Redis bila digunakan
- Redis lokal atau container bila caching diaktifkan

### 1. Siapkan Database

Database utama dapat dibuat dan diperbarui melalui EF Core migration:

```bash
dotnet ef database update --project src/EWallet.Infrastructure --startup-project src/EWallet.Api
```

Alternatif, jalankan skrip pada urutan berikut jika diperlukan:

1. `docs/database/01_create_database.sql`
2. `docs/database/02_create_table.sql`
3. `docs/database/03_seed_data.sql`
4. `docs/database/04_migrate_transactions.sql`

### 2. Konfigurasi JWT

Atur secret pada environment variable atau secret manager, bukan pada file yang dikomit ke repository:

```powershell
$env:Jwt__SecretKey="<base64-secret-key>"
$env:Jwt__Issuer="EWallet.Api"
$env:Jwt__Audience="EWallet.Client"
```

Pastikan panjang dan format secret kompatibel dengan JWT signing key.

### 3. Konfigurasi SQL Server

Perbarui `ConnectionStrings:EWalletDb` pada `src/EWallet.Api/appsettings.Development.json` atau environment variable:

```json
{
  "ConnectionStrings": {
    "EWalletDb": "Server=localhost;Database=EWalletDb;Trusted_Connection=True;TrustServerCertificate=True"
  }
}
```

Environment variable SQL Server:

```powershell
$env:ConnectionStrings__EWalletDb="Server=localhost;Database=EWalletDb;Trusted_Connection=True;TrustServerCertificate=True"
```

### 4. Jalankan Backend

```bash
dotnet restore EWallet.slnx
dotnet build EWallet.slnx
dotnet run --project src/EWallet.Api
```

Alamat pengembangan:

- API: `http://localhost:5224`
- Scalar/OpenAPI: `http://localhost:5224/scalar`

Alamat dapat berbeda sesuai `launchSettings.json`.

### 5. Jalankan Frontend

```bash
cd client
npm install
npm run dev
```

Frontend default tersedia pada `http://localhost:5173`.

## Menjalankan Automated Test

```bash
dotnet test EWallet.slnx
```

Perintah ini menjalankan seluruh Unit Test dan Integration Test yang terdaftar pada solution.

Untuk frontend:

```bash
cd client
npm run lint
npm run build
```

## Checklist Weekly 8

### Wajib diperbaiki dan diverifikasi

- [ ] Seluruh fitur Weekly 7 tetap berjalan tanpa regression.
- [ ] Relasi, index, migration, dan query EF Core dievaluasi.
- [ ] Unit of Work digunakan pada seluruh perubahan terkait.
- [ ] Database transaction melindungi saldo, transaksi, dan wallet mutation.
- [ ] Concurrent dan duplicate transfer memiliki protection.
- [ ] Validation, business failure, dan unexpected exception dibedakan.
- [ ] Global exception handling menghasilkan response HTTP konsisten.
- [ ] Structured logging digunakan pada proses kritis.
- [ ] Correlation ID tersedia pada request dan audit log.
- [ ] Health check live dan readiness ditambahkan.
- [ ] Idempotency diuji pada top up dan transfer.
- [ ] Redis/caching terintegrasi jika sesuai desain.
- [ ] Cache TTL dan invalidation diterapkan.
- [ ] Redis outage memiliki fallback yang aman.
- [ ] Timeout, retry, atau circuit breaker diterapkan pada dependency yang sesuai.
- [ ] Unit test xUnit dengan Moq mencakup success, failure, dan edge case.
- [ ] Integration test menggunakan WebApplicationFactory dan database khusus.
- [ ] Authentication, authorization, dan role memiliki integration test.
- [ ] Frontend menangani loading, error, empty state, session expiration, dan feedback transaksi.
- [ ] Frontend tetap dapat berkomunikasi dengan API setelah refactoring.
- [ ] `dotnet test EWallet.slnx` berhasil dijalankan.
- [ ] `npm run lint` dan `npm run build` berhasil dijalankan.

## Skenario Pengujian Utama

### Keamanan dan Akses

- Customer tidak dapat mengakses endpoint admin.
- Admin tidak dapat bypass aturan akun.
- Request tanpa JWT ditolak.
- Refresh token kadaluarsa ditolak.
- Password yang tidak memenuhi policy ditolak.

### Keuangan

- Nominal top up atau transfer harus lebih besar dari nol.
- Wallet tujuan dan wallet pengirim harus valid.
- Transfer ke wallet sendiri ditolak.
- Saldo tidak cukup ditolak.
- Wallet tidak aktif ditolak.
- Commit gagal melakukan rollback seluruh perubahan terkait.

### Concurrency dan Idempotency

- Request yang sama tidak membuat dua transaksi.
- Dua request bersamaan tidak mengubah saldo melebihi batas.
- Key yang sama dengan payload berbeda menghasilkan conflict.
- Proses retry tidak menghasilkan efek samping ganda.

### Frontend

- Loading ditampilkan selama request berjalan.
- Error ditampilkan dengan pesan yang aman dan relevan.
- Empty state ditampilkan saat tidak ada transaksi atau pengguna.
- Transaksi berhasil menampilkan feedback dan pembaruan saldo.
- Session expiration mengembalikan pengguna ke halaman login.
- Navigasi pengguna mengikuti role.

## Aturan Bisnis

- Nominal top up dan transfer harus lebih besar dari nol.
- Pengguna tidak dapat mentransfer ke wallet miliknya sendiri.
- Transfer ditolak jika saldo pengirim tidak mencukupi.
- Perubahan saldo dan pencatatan transaksi dilakukan secara atomik.
- Pembuatan user dan wallet mempertahankan integritas data.
- Idempotency key wajib untuk operasi top up dan transfer.
- Access dan refresh token harus diverifikasi pada setiap request terlindungi.

## Screenshot

Dokumentasi screenshot dapat dilihat pada folder [screenshots](screenshots/).

- Swagger/API testing
- Wallet dashboard
- Top up
- Transfer
- Transaction history

---

Dibuat untuk pembelajaran, pengembangan, pengujian, dan presentasi KodaWallet Weekly 8.
