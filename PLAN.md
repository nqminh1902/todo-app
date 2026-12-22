# PLAN.md — Kế hoạch triển khai theo từng lát nhỏ

Mỗi bước đều có tiêu chí kiểm chứng thật trước khi chuyển sang bước tiếp theo (`verification-before-completion`).

- [ ] **Task 1: Khởi tạo Backend ASP.NET Core (.NET 10)**
  - Tạo solution `backend/` với `TodoApi` và `TodoApi.Tests`.
  - Cài package: `Npgsql.EntityFrameworkCore.PostgreSQL`, `Microsoft.EntityFrameworkCore.Design`, `Microsoft.AspNetCore.Authentication.JwtBearer`, `BCrypt.Net-Next`, Swagger/OpenAPI.
  - Thêm endpoint `GET /health`.
  - *Kiểm chứng:* `dotnet build` & `GET /health` trả `200 OK`.

- [ ] **Task 2: Database Models, EF Core DbContext & Migrations**
  - Tạo entity `User`, `TodoItem`, cấu hình Fluent API (index, unique email, FK cascade).
  - Tạo `docker-compose.yml` có PostgreSQL local để test migration thật.
  - Sinh EF Core migration đầu tiên (`InitialCreate`).
  - *Kiểm chứng:* Apply migration thành công lên Postgres local.

- [ ] **Task 3: Authentication (Register / Login / Me)**
  - Viết `AuthService`, JWT token generator, validation DTO, xử lý lỗi `409` email trùng và `401` sai thông tin.
  - Đọc `Jwt:Key` từ environment/configuration (không hardcode secret trên production).
  - Viết unit/integration test cho đăng ký, đăng nhập, trùng email, token sai.
  - *Kiểm chứng:* `dotnet test` pass.

- [ ] **Task 4: Todo CRUD API + Kiểm soát quyền sở hữu (Ownership)**
  - Viết endpoints `/api/todos` bảo vệ bằng `[Authorize]`.
  - Luôn filter theo `UserId` từ claim `NameIdentifier`/`sub`.
  - Hỗ trợ query `status`, `priority`, `search`.
  - Viết test chứng minh User A **không thể** đọc/sửa/xóa todo của User B.
  - *Kiểm chứng:* `dotnet test` pass.

- [ ] **Task 5: Khởi tạo Frontend Vue 3 + Vite + TypeScript**
  - Tạo `frontend/` với Vue 3, TypeScript, Vue Router, Pinia, Tailwind CSS.
  - Cấu hình `vite.config.ts` proxy `/api` → backend local + `.env.example`.
  - Tạo `src/api/client.ts` tự gắn JWT Bearer & xử lý `401` tự động logout.
  - *Kiểm chứng:* `npm run type-check && npm run build` pass.

- [ ] **Task 6: Màn hình Đăng ký / Đăng nhập & Route Guard**
  - Pinia `authStore` (login, register, fetchMe, logout).
  - Route guard chuyển hướng `/login` nếu chưa đăng nhập.
  - Hiển thị lỗi validation rõ ràng.
  - *Kiểm chứng:* Build sạch & luồng đăng ký → login → reload trang vẫn giữ phiên.

- [ ] **Task 7: Giao diện quản lý TodoList**
  - Danh sách todo, thêm mới, sửa inline/modal, toggle hoàn thành, xóa có xác nhận.
  - Bộ lọc trạng thái, mức ưu tiên, ô tìm kiếm.
  - Đủ trạng thái: loading skeleton, empty state, error state + nút thử lại.
  - *Kiểm chứng:* Test tay trên trình duyệt + `npm run build` pass.

- [ ] **Task 8: Audit bảo mật & Đóng gói Production**
  - Rà soát bằng `vibe-code-auditor` & `security-and-hardening` (CORS chặt, không lộ secret, input validation).
  - Tạo multi-stage `backend/Dockerfile` (non-root user, lắng nghe `PORT`), `frontend/vercel.json` & `_redirects` cho SPA rewrite.
  - Viết `README.md` hướng dẫn từng bước: tạo DB **Neon PostgreSQL** → chạy migration → deploy BE lên **Render** → deploy FE lên **Cloudflare Pages / Vercel**.
  - *Kiểm chứng:* Build Docker image thành công & kiểm tra checklist `shipping-and-launch`.
