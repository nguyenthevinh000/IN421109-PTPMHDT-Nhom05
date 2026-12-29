# CourseReg — Hệ thống Đăng ký Học phần (ĐT11)

[![CI](https://github.com/nguyenthevinh000/IN421109-PTPMHDT-Nhom05/actions/workflows/ci.yml/badge.svg)](https://github.com/nguyenthevinh000/IN421109-PTPMHDT-Nhom05/actions/workflows/ci.yml)

Bài tập lớn học phần **IN4211 — Phát triển phần mềm hướng đối tượng** (HK1, năm học 2026–2027), lớp **IN421109-PTPMHĐT**, Trường Đại học Đồng Tháp.  
Giảng viên hướng dẫn: **ThS. Nguyễn Tuấn Kiệt**.

## Thành viên Nhóm 05
| STT | MSSV | Họ và tên | Vai trò | GitHub |
|---:|---|---|---|---|
| 1 | 0024417794 | Nguyễn Thế Vinh | Nhóm trưởng | [@nguyenthevinh000](https://github.com/nguyenthevinh000) |
| 2 | 0024417865 | Nguyễn Thị Ngọc Thanh | Thành viên | [@nguyenthingocthanh2612006-boop](https://github.com/nguyenthingocthanh2612006-boop) |
| 3 | 0024417924 | Trần Hữu Lợi | Thành viên | [@loi0907772523-design](https://github.com/loi0907772523-design) |

Chi tiết phân công theo mẫu Bảng 2 xem tại [docs/phan-cong.md](docs/phan-cong.md).

## Kiến trúc hệ thống
Hệ thống xây dựng theo **Clean Architecture (4 lớp)** trên **.NET 10** và **PostgreSQL 16**:
- `src/CourseReg.Domain`: Các thực thể (`Course`, `CoursePrerequisite`, `RegistrationPeriod`, `CourseSection`, `ScheduleSlot`, `Enrollment`, `CompletedCourse`) và `DomainException`. Không phụ thuộc vào EF Core hay ASP.NET.
- `src/CourseReg.Application`: Các Use Case (Command/Query handlers), DTO và interface dịch vụ.
- `src/CourseReg.Infrastructure`: EF Core + Npgsql (`CourseRegDbContext`), Fluent API, Migrations, ASP.NET Core Identity (`AppUser`), Argon2id, JWT, QR token.
- `src/CourseReg.API`: REST Controllers, `GlobalExceptionHandler` (RFC 9457 ProblemDetails), Swagger UI, `/healthz`.
- `tests/CourseReg.Tests`: Unit test (xUnit + Moq + FluentAssertions) và Integration test (`WebApplicationFactory`).
- `DATABASE/` *(chưa sử dụng)*: Bản nháp SQL ban đầu lưu lại để tham khảo; CSDL thực tế của ứng dụng được tạo và nạp dữ liệu tự động qua EF Core Migrations và `DbSeeder.cs`.

## Chạy bằng Docker (khuyên dùng)
Chỉ cần một lệnh (không cần thao tác thủ công, API tự đợi PostgreSQL sẵn sàng và tự chạy migration):
```bash
docker compose up --build
```
- Swagger UI: `http://localhost:8080/swagger`
- Health check: `http://localhost:8080/healthz`

Tuỳ chọn cấu hình biến môi trường riêng: sao chép `.env.example` thành `.env` (không commit `.env`).

## Chạy trực tiếp trên máy (không cần PostgreSQL)
Khi `ConnectionStrings:DefaultConnection` để trống, API tự dùng EF Core InMemory để phát triển và chạy test nhanh:
```bash
dotnet run --project src/CourseReg.API
```
- Swagger UI: `http://localhost:5080/swagger`

## Chạy kiểm thử và đo độ bao phủ (Coverage)
```bash
dotnet test CourseReg.sln --settings coverage.runsettings --collect:"XPlat Code Coverage" --results-directory ./coverage
```

## Tài khoản mẫu (tự động seed khi khởi động)
| Vai trò | Email | Mật khẩu | Ghi chú |
|---|---|---|---|
| **Admin** | `admin@dthu.edu.vn` | `Admin@12345` | Toàn quyền (Phòng Đào tạo) |
| **Student** | `0024417794@student.dthu.edu.vn` | `Student@123` | Nguyễn Thế Vinh (và 9 sinh viên mẫu khác cùng mật khẩu `Student@123`) |

## Quy trình làm việc nhóm
Xem hướng dẫn chi tiết tại [CONTRIBUTING.md](CONTRIBUTING.md).
