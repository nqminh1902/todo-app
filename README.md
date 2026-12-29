# TodoFlow — TodoList Fullstack (Vue 3 + ASP.NET Core + Neon PostgreSQL)

Ứng dụng TodoList có **đăng ký / đăng nhập (JWT)** và **phân quyền sở hữu theo từng tài khoản**, được thiết kế sẵn sàng để học cách đưa code từ máy local lên server **Production miễn phí**.

## Cấu trúc dự án

```text
todo-app/
├── backend/
│   ├── TodoApp.slnx
│   ├── TodoApi/                 # ASP.NET Core (.NET 10) Web API + EF Core + JWT
│   │   ├── Configuration/       # DotEnvLoader (đọc .env local khi Development)
│   │   ├── Controllers/         # AuthController, TodosController
│   │   ├── Data/                # AppDbContext & AppDbContextFactory
│   │   ├── DTOs/                # Request/Response records & validation
│   │   ├── Migrations/          # EF Core InitialCreate migration (PostgreSQL)
│   │   ├── Models/              # User, TodoItem
│   │   ├── Services/            # AuthService, TodoService, JwtTokenService
│   │   ├── .env.example         # Mẫu biến môi trường chạy riêng Backend
│   │   └── Dockerfile           # Multi-stage build, chạy bằng non-root user
│   └── TodoApi.Tests/           # xUnit integration tests (Auth, CRUD, Ownership)
├── frontend/                    # Vue 3 + Vite + TypeScript + Pinia + Tailwind v4
│   ├── .env.development         # Cấu hình localhost mặc định (đã commit an toàn)
│   ├── .env.example             # Mẫu biến môi trường FE (local & production)
│   ├── Dockerfile               # Build SPA + Nginx reverse proxy /api cho Docker Desktop
│   ├── nginx.conf               # SPA fallback + proxy /api sang backend
│   ├── wrangler.jsonc           # Cấu hình Cloudflare Workers Static Assets (SPA routing)
│   └── vercel.json              # SPA rewrite cho Vercel
├── docker-compose.yml           # Chạy trọn bộ Postgres 16 + Backend + Frontend trên Docker Desktop
├── .env.example                 # Mẫu biến môi trường (KHÔNG commit .env thật)
├── SPEC.md
└── PLAN.md
```

---

## 1. Chạy local (máy tính cá nhân)

Các file cấu hình localhost mặc định đã được commit sẵn (không chứa mật khẩu thật), nên sau khi `git clone` bạn có thể chọn **1 trong 3 cách** dưới đây để chạy ngay:

### Cách 1: Chạy trọn bộ trên Docker Desktop *(nhanh nhất, không cần cài .NET hay Node)*
Mở **Docker Desktop**, rồi chạy ở thư mục gốc `todo-app/`:
```bash
docker compose up --build
```
- **Frontend:** `http://localhost:5173` *(Nginx tự proxy `/api` sang backend container)*
- **Backend API:** `http://localhost:5080/health` và `http://localhost:5080/health/ready`
- **PostgreSQL:** `localhost:5432` (DB `todoapp`, user/pass `postgres`/`postgres`)
- Muốn tắt: nhấn `Ctrl + C` hoặc chạy `docker compose down`.
- Muốn đổi port (nếu máy bị trùng port `5432`, `5080`, `5173`): copy `.env.example` thành `.env` rồi sửa `POSTGRES_PORT`, `BACKEND_PORT`, `FRONTEND_PORT`.

### Cách 2: Chạy riêng Backend (`dotnet run`)
Backend tự đọc cấu hình localhost trong `backend/TodoApi/appsettings.Development.json` (chạy cổng `5080`, tự chạy migration vào PostgreSQL local):
```bash
# 1. Bật riêng PostgreSQL bằng Docker Desktop (hoặc dùng Postgres cài sẵn trên máy)
docker compose up -d postgres

# 2. Chạy ASP.NET Core Web API tại http://localhost:5080
cd backend/TodoApi
dotnet run
```
> Nếu muốn ghi đè biến môi trường riêng trên máy (ví dụ đổi connection string) mà không sửa file Git: copy `backend/TodoApi/.env.example` → `backend/TodoApi/.env` (đã có sẵn trong `.gitignore`).

### Cách 3: Chạy riêng Frontend (`npm run dev`)
Frontend tự đọc `frontend/.env.development` (mặc định dùng Vite proxy chuyển `/api` sang `http://localhost:5080`, không gặp lỗi CORS):
```bash
cd frontend
npm install
npm run dev
```
Mở `http://localhost:5173`.
- **Chỉ chạy FE local + gọi Backend đang chạy Docker:** chạy `docker compose up -d postgres backend` rồi chạy `npm run dev`.
- **Chỉ chạy FE local + gọi Backend đã deploy online:** tạo file `frontend/.env.development.local` (không bị commit lên Git) với nội dung:
  ```dotenv
  VITE_API_BASE_URL=https://todoapi.nqminhvibecode.click
  ```
  *(Lưu ý: Backend phải cho phép `http://localhost:5173` trong `Cors__AllowedOrigins`, hoặc dùng proxy bằng cách để trống `VITE_API_BASE_URL=` và đặt `VITE_PROXY_TARGET=https://todoapi.nqminhvibecode.click`.)*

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
   | `Database__AutoMigrate` | `true` *(tự tạo/cập nhật bảng `users`, `todos`, `todo_reminders`, `push_subscriptions`, `notification_logs`)* |
   | `Cors__AllowedOrigins` | `http://localhost:5173` *(cập nhật lại URL FE thật ở Bước 5)* |
   | `WebPush__Subject` | `mailto:your-email@example.com` *(hoặc URL HTTPS của app; không có dấu `<>` hay khoảng trắng)* |
   | `WebPush__PublicKey` | *(VAPID Public Key sinh từ `npx web-push generate-vapid-keys`)* |
   | `WebPush__PrivateKey` | *(VAPID Private Key sinh từ `npx web-push generate-vapid-keys` — giữ bí mật)* |
   | `Notifications__CronSecret` | *(chuỗi bí mật ngẫu nhiên, vd `openssl rand -hex 32`)* |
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

### Bước 6: Kích hoạt Web Push & Cron nhắc việc (cho gói Render Free)
1. **Sinh cặp khóa VAPID (1 lần duy nhất):**
   ```bash
   npx web-push generate-vapid-keys
   ```
   Điền `Public Key`, `Private Key` và `Subject` (`mailto:you@example.com`) vào biến môi trường của Backend (local: `backend/TodoApi/.env` hoặc `.env`; Production: Render Environment Variables).
2. **Thiết lập Cron miễn phí để không bỏ lỡ thông báo khi Render Free ngủ:**
   Tạo 1 Cron Job miễn phí trên [cron-job.org](https://cron-job.org) (hoặc Cloudflare Workers Cron Trigger) chạy mỗi **1–5 phút**:
   - **Method:** `POST`
   - **URL:** `https://todo-api-xxxx.onrender.com/api/internal/notifications/dispatch`
   - **Header:** `X-Cron-Secret: <giá-trị-Notifications__CronSecret>`
3. **Bật trên trình duyệt:** Đăng nhập ứng dụng → bấm biểu tượng **Chuông** ở góc trên bên phải → bấm **Bật thông báo đẩy** → bấm **Gửi thử** để xác nhận OS hiện thông báo. *(Trên iOS Safari cần chọn **Thêm vào màn hình chính / Add to Home Screen** trước khi bật Web Push.)*

> **Lưu ý gói Free của Render:** Nếu không có request trong 15 phút, server sẽ ngủ; khi có Cron Job gọi `/api/internal/notifications/dispatch` định kỳ, lịch nhắc sẽ tự động được đánh thức và bắn Web Push đúng hạn.

---

## 4. Điểm bảo mật đã tích hợp sẵn
- Mật khẩu băm bằng **BCrypt** (`workFactor: 10`, tự chuyển hash cũ khi đăng nhập), không lưu plaintext.
- Email tự động chuẩn hóa chữ thường (`Trim().ToLowerInvariant()`), chặn trùng lặp (`409 Conflict`).
- Todo, lịch nhắc và thông báo luôn lọc theo `UserId` lấy từ **JWT Claims** (User A không thể xem/sửa/xóa dữ liệu của User B — đã có test tự động kiểm chứng).
- Endpoint Cron `/api/internal/notifications/dispatch` bảo vệ bằng header `X-Cron-Secret` so sánh hằng thời gian (`CryptographicOperations.FixedTimeEquals`), tự trả `503` nếu chưa cấu hình secret.
- Từ chối khởi động nếu thiếu `Jwt__Key` hoặc key ngắn hơn 32 byte.
- **CORS** theo danh sách domain cho phép (`Cors__AllowedOrigins`), không mở `AllowAnyOrigin()`.
- Docker container chạy bằng **non-root user** (`USER $APP_UID`).
- Không có mật khẩu, VAPID private key hay secret production nào được lưu trong Git.
