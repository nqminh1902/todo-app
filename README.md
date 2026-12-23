# TodoFlow — TodoList Fullstack (Vue 3 + ASP.NET Core + Neon PostgreSQL)

Ứng dụng TodoList có **đăng ký / đăng nhập (JWT)** và **phân quyền sở hữu theo từng tài khoản**, được thiết kế sẵn sàng để học cách đưa code từ máy local lên server **Production miễn phí**.

## Cấu trúc dự án

```text
todo-app/
├── backend/
│   ├── TodoApp.slnx
│   ├── TodoApi/                 # ASP.NET Core (.NET 10) Web API + EF Core + JWT
│   │   ├── Controllers/         # AuthController, TodosController
│   │   ├── Data/                # AppDbContext & AppDbContextFactory
│   │   ├── DTOs/                # Request/Response records & validation
│   │   ├── Migrations/          # EF Core InitialCreate migration (PostgreSQL)
│   │   ├── Models/              # User, TodoItem
│   │   ├── Services/            # AuthService, TodoService, JwtTokenService
│   │   └── Dockerfile           # Multi-stage build, chạy bằng non-root user
│   └── TodoApi.Tests/           # xUnit integration tests (Auth, CRUD, Ownership)
├── frontend/                    # Vue 3 + Vite + TypeScript + Pinia + Tailwind v4
│   ├── wrangler.jsonc           # Cấu hình Cloudflare Workers Static Assets (SPA routing)
│   └── vercel.json              # SPA rewrite cho Vercel
├── docker-compose.yml           # Chạy Postgres 16 + Backend container ở local
├── .env.example                 # Mẫu biến môi trường (KHÔNG commit .env thật)
├── SPEC.md
└── PLAN.md
```

---

## 1. Chạy local (máy tính cá nhân)

### Cách A: Dùng Docker Compose cho Postgres + Backend
```bash
# 1. Chạy PostgreSQL + ASP.NET Core API tại http://localhost:5080
docker compose up --build

# 2. Mở terminal khác để chạy Frontend Vue 3 tại http://localhost:5173
cd frontend
npm install
npm run dev
```
> Kiểm tra API sống: mở `http://localhost:5080/health` (trả về `{"status":"ok",...}`).

### Cách B: Chạy Backend trực tiếp bằng `dotnet`
```bash
# Chỉ bật Postgres bằng Docker
docker compose up -d postgres

# Chạy Backend (tự áp dụng migration khi ASPNETCORE_ENVIRONMENT=Development)
cd backend/TodoApi
dotnet run

# Terminal khác: chạy Frontend
cd frontend
npm install && npm run dev
```

---

## 2. Kiểm tra build & tests

```bash
# Backend integration tests (Auth, CRUD, filter, ownership isolation)
dotnet test backend/TodoApp.slnx

# Frontend type-check & production build
cd frontend && npm run build
```

---

## 3. Hướng dẫn đưa lên server Production MIỄN PHÍ (Từng bước)

### Bước 1: Tạo Database trên Neon PostgreSQL (Free)
1. Vào [neon.tech](https://neon.tech) → tạo tài khoản (không cần thẻ tín dụng) → tạo project `todo-app`.
2. Chọn **Connect** → copy thẳng connection string dạng `postgresql://...` (backend đã tự chuyển đổi URI sang chuẩn **Npgsql** qua `ConnectionStringHelper`, bao gồm `sslmode=require` và `channel_binding=require`!):
   ```text
   postgresql://<user>:<password>@<ep-xxxx.neon.tech>/neondb?sslmode=require&channel_binding=require
   ```
   *(Lưu ý: đừng bao giờ commit chuỗi thật có mật khẩu vào Git! Nếu lỡ dán lên chat/code công khai hãy reset mật khẩu trong Neon Console.)*

### Bước 2: Đẩy code lên GitHub
Tạo 1 repository GitHub cho `todo-app` và push toàn bộ code lên nhánh `main`.

### Bước 3: Deploy Backend Docker lên Render (Free)
1. Vào [render.com](https://render.com) → **New +** → **Web Service** → chọn repo `todo-app`.
2. Cấu hình:
   - **Language / Runtime:** `Docker`
   - **Root Directory:** `backend/TodoApi`
   - **Instance Type:** `Free`
   - **Health Check Path:** `/health`
3. Thêm **Environment Variables** trên Render:
   | Key | Value |
   |---|---|
   | `ASPNETCORE_ENVIRONMENT` | `Production` |
   | `ConnectionStrings__DefaultConnection` | *(chuỗi Npgsql lấy ở Bước 1)* |
   | `Jwt__Key` | *(chuỗi ngẫu nhiên >= 32 ký tự, ví dụ chạy `openssl rand -base64 48`)* |
   | `Jwt__Issuer` | `TodoApi` |
   | `Jwt__Audience` | `TodoApp` |
   | `Database__AutoMigrate` | `true` *(tự tạo bảng `users`, `todos` khi khởi động)* |
   | `Cors__AllowedOrigins` | `http://localhost:5173` *(cập nhật lại URL FE thật ở Bước 5)* |
4. Bấm **Create Web Service**. Đợi build xong bạn sẽ có URL kiểu `https://todo-api-xxxx.onrender.com`.
5. Mở `https://todo-api-xxxx.onrender.com/health` để kiểm tra.

### Bước 4: Deploy Frontend Vue 3 lên Vercel hoặc Cloudflare Pages (Free)
1. Kết nối repo `todo-app` trên **Vercel** hoặc **Cloudflare Pages**.
2. Cấu hình build:
   - **Root Directory:** `frontend`
   - **Build Command:** `npm run build`
   - **Output Directory:** `dist`
3. Thêm biến môi trường:
   - `VITE_API_BASE_URL` = `https://todo-api-xxxx.onrender.com` *(không có dấu `/` ở cuối)*
4. Deploy xong bạn sẽ có URL kiểu `https://todoflow-xxxx.vercel.app` (file `wrangler.jsonc` cho Cloudflare Workers và `vercel.json` cho Vercel đã cấu hình sẵn SPA rewrite nên bấm F5 không bị 404).

### Bước 5: Cập nhật CORS trên Render
Quay lại **Render → Environment Variables**, sửa:
- `Cors__AllowedOrigins` = `https://todoflow-xxxx.vercel.app` *(đúng URL FE của bạn)*
→ Render tự restart. Mở app, đăng ký tài khoản mới và trải nghiệm app Production thật!

> **Lưu ý gói Free của Render:** Nếu không có request trong 15 phút, server sẽ ngủ; request đầu tiên khi mở lại app sẽ mất ~30–50 giây để đánh thức.

---

## 4. Điểm bảo mật đã tích hợp sẵn
- Mật khẩu băm bằng **BCrypt** (`workFactor: 11`), không lưu plaintext.
- Email tự động chuẩn hóa chữ thường (`Trim().ToLowerInvariant()`), chặn trùng lặp (`409 Conflict`).
- Todo luôn lọc theo `UserId` lấy từ **JWT Claims** (User A không thể xem/sửa/xóa todo của User B — đã có test tự động kiểm chứng).
- Từ chối khởi động nếu thiếu `Jwt__Key` hoặc key ngắn hơn 32 byte.
- **CORS** theo danh sách domain cho phép (`Cors__AllowedOrigins`), không mở `AllowAnyOrigin()`.
- Docker container chạy bằng **non-root user** (`USER $APP_UID`).
- Không có mật khẩu hay key production nào được lưu trong Git.
