# Ghi chú: Thư mục `DATABASE/` (Chưa sử dụng)

Các tệp SQL trong thư mục này (`coursereg.sql`, `coursereg_dl.sql`) là **bản nháp thiết kế CSDL ban đầu dùng để tham khảo**, **chưa được sử dụng** trong ứng dụng backend .NET 10.

Cơ sở dữ liệu thực tế của hệ thống được quản lý tự động theo hướng **Code-First (EF Core Migrations + Fluent API)** với tên bảng/cột hoàn toàn bằng tiếng Anh tại:
- `src/CourseReg.Infrastructure/Persistence/CourseRegDbContext.cs`
- `src/CourseReg.Infrastructure/Persistence/Migrations/`
- `src/CourseReg.Infrastructure/Persistence/DbSeeder.cs`
