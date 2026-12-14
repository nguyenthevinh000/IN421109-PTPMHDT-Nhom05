# Quy trình làm việc nhóm (Contributing Guide)

Tài liệu này giúp cả nhóm tuân thủ đúng tiêu chí chấm điểm về **Git, Pull Request và Agile** của học phần IN4211.

## 1. Nguyên tắc bắt buộc
- **Không push trực tiếp lên nhánh `main`**. Mọi thay đổi đều đi qua nhánh riêng và **Pull Request (PR)**.
- **Mỗi thành viên phải dùng đúng tài khoản GitHub của mình** để commit và mở PR. Lịch sử commit là căn cứ chấm điểm cá nhân.
- **Đặt tên mã nguồn bằng tiếng Anh** (tên lớp, phương thức, biến, bảng, cột CSDL, ca kiểm thử).
- **Không commit secret** (`.env`, mật khẩu thật, khóa JWT).

## 2. Quy trình cho mỗi Issue
1. Chọn Issue được giao trên GitHub Issues, chuyển trạng thái sang *In Progress* (nếu dùng Project).
2. Cập nhật nhánh `main` mới nhất:
   ```bash
   git checkout main
   git pull origin main
   ```
3. Tạo nhánh tính năng theo định dạng `feat/<mo-ta-ngan>` hoặc `fix/<mo-ta-ngan>`:
   ```bash
   git checkout -b feat/auth-jwt-argon2
   ```
4. Viết code kèm unit test / integration test, kiểm tra local:
   ```bash
   dotnet test CourseReg.sln
   ```
5. Commit theo chuẩn **Conventional Commits** (`type(scope): subject`):
   - `feat(auth): hash password with Argon2id`
   - `feat(courses): add CRUD endpoints and prerequisite management`
   - `feat(enrollments): enforce schedule conflict and capacity rules`
   - `test(enrollments): add integration tests for QR verification`
   - `fix(sections): validate overlapping time slots`
   - `docs(readme): add sample accounts and coverage results`
6. Push nhánh và tạo **Pull Request** vào `main`:
   ```bash
   git push -u origin feat/auth-jwt-argon2
   ```
7. Điền đầy đủ 3 mục trong mẫu PR: **What**, **Why**, **How to test** (kèm `Closes #<số-issue>`).
8. Đợi CI chạy xanh và có ít nhất 1 thành viên khác review rồi mới **Merge**.
