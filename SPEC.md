# SPEC.md — TodoList Fullstack (Vue 3 + ASP.NET Core + Neon PostgreSQL)

## 1. Mục tiêu
Xây dựng ứng dụng TodoList cá nhân hoàn chỉnh có **đăng ký / đăng nhập** để người dùng quản lý công việc riêng biệt, đồng thời thực hành trọn bộ quy trình **đưa code từ local lên server Production miễn phí**.

## 2. Phạm vi V1 (Làm ngay)
### Xác thực (Auth)
- Đăng ký tài khoản bằng `email`, `fullName`, `password` (hash bằng ASP.NET Core `PasswordHasher` / BCrypt, không lưu plaintext).
- Đăng nhập nhận **JWT Access Token** (hết hạn có kiểm soát, ký bằng secret key trong biến môi trường).
- Tự động lấy thông tin user hiện tại (`GET /api/auth/me`) khi mở lại trang.
- Đăng xuất (xóa token phía client & điều hướng về trang đăng nhập).
- **Bảo mật bắt buộc:** Mỗi user chỉ được xem, sửa, xóa **todo của chính mình** (lọc theo `UserId` lấy từ JWT claims, không tin `userId` gửi từ client).

### Quản lý Todo (CRUD)
- Xem danh sách todo của user hiện tại.
- Lọc theo trạng thái (`all`, `active`, `completed`), mức ưu tiên (`low`, `medium`, `high`) và tìm kiếm theo tiêu đề.
- Tạo mới todo (`title`, `description?`, `priority`, `dueDate?`).
- Chỉnh sửa thông tin todo & đánh dấu hoàn thành / chưa hoàn thành.
- Xóa todo (có xác nhận trên UI).
- Đủ trạng thái giao diện: `loading`, `empty`, `error`, `no results`, `success`.

## 3. Để lại V2 (Chưa làm ở V1)
- Quên mật khẩu / gửi email xác thực
- Refresh token rotation & đăng nhập Google (OAuth)
- Chia sẻ danh sách todo / nhóm làm việc
- Thông báo nhắc việc

## 4. Thiết kế Database (PostgreSQL — EF Core + Npgsql)

### Bảng `users`
| Cột | Kiểu | Ghi chú |
|---|---|---|
| `id` | `uuid` (PK) | `gen_random_uuid()` hoặc tạo từ app |
| `email` | `varchar(255)` | UNIQUE, NOT NULL, lowercase |
| `full_name` | `varchar(120)` | NOT NULL |
| `password_hash` | `text` | NOT NULL |
| `created_at` | `timestamptz` | Default UTC now |

### Bảng `todos`
| Cột | Kiểu | Ghi chú |
|---|---|---|
| `id` | `uuid` (PK) | |
| `user_id` | `uuid` (FK → `users.id`) | ON DELETE CASCADE, **INDEX** |
| `title` | `varchar(200)` | NOT NULL |
| `description` | `varchar(2000)` | NULL |
| `is_completed` | `boolean` | Default `false` |
| `priority` | `varchar(16)` | `low` \| `medium` \| `high` (default `medium`) |
| `due_date` | `timestamptz` | NULL |
| `created_at` | `timestamptz` | NOT NULL |
| `updated_at` | `timestamptz` | NOT NULL |

Index gợi ý: `(user_id, is_completed, created_at DESC)`.

## 5. REST API Contract

| Method | Endpoint | Auth | Mô tả |
|---|---|---|---|
| `GET` | `/health` | Public | Kiểm tra server sống (`200 OK`) |
| `POST` | `/api/auth/register` | Public | Tạo tài khoản mới, trả JWT + user info |
| `POST` | `/api/auth/login` | Public | Đăng nhập, trả JWT + user info |
| `GET` | `/api/auth/me` | Bearer | Lấy thông tin user đang đăng nhập |
| `GET` | `/api/todos` | Bearer | Lấy danh sách (`?status=&priority=&search=`) |
| `GET` | `/api/todos/{id}` | Bearer | Lấy chi tiết 1 todo (của user hiện tại) |
| `POST` | `/api/todos` | Bearer | Tạo mới todo |
| `PUT` | `/api/todos/{id}` | Bearer | Cập nhật todo |
| `PATCH` | `/api/todos/{id}/toggle` | Bearer | Đảo trạng thái hoàn thành |
| `DELETE` | `/api/todos/{id}` | Bearer | Xóa todo |

Mã lỗi chuẩn: `ProblemDetails` JSON (`400` validation, `401` chưa đăng nhập/sai mật khẩu, `404` không tìm thấy hoặc không thuộc user, `409` email đã tồn tại).

## 6. Cấu trúc thư mục dự án

```text
todo-app/
├── backend/                     # ASP.NET Core (.NET 10) Web API + EF Core
│   ├── TodoApi/
│   └── TodoApi.Tests/           # xUnit tests cho auth & ownership & CRUD
├── frontend/                    # Vue 3 + Vite + TypeScript + Pinia + Tailwind
├── docker-compose.yml           # Chạy Postgres local + Backend + (tùy chọn) FE
├── .env.example                 # Mẫu biến môi trường (không chứa secret thật)
├── SPEC.md
└── PLAN.md
```

## 7. Môi trường Production (Free Tier)
- **Database:** Neon PostgreSQL (`SSL Mode=Require`).
- **Backend:** Docker multi-stage build → deploy lên **Render** (đọc `PORT`, `ConnectionStrings__DefaultConnection`, `Jwt__Key`, `Cors__AllowedOrigins`).
- **Frontend:** Build static (`npm run build`) → deploy lên **Cloudflare Pages** hoặc **Vercel** (`VITE_API_BASE_URL` + SPA fallback rewrite).
