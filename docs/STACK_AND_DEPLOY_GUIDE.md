# Tư vấn Database Free & Lộ trình Deploy Production (Vue.js + ASP.NET Core)

Tài liệu này dành riêng cho dự án đầu tiên của bạn: **TodoList App** với **FE: Vue.js**, **BE: ASP.NET Core Web API**, mục tiêu **chi phí 0đ** và **học được cách đưa code lên server môi trường Production thật**.

---

## 1. Nên chọn Database Free nào cho ASP.NET Core?

### So sánh nhanh

| Tiêu chí | **Neon PostgreSQL** *(Khuyên dùng)* | **Supabase PostgreSQL** | **Firebase Firestore** |
|---|---|---|---|
| Loại DB | SQL (PostgreSQL) | SQL (PostgreSQL) | NoSQL (Document) |
| Độ hợp với ASP.NET Core | **Rất cao** — dùng chuẩn `EF Core` + `Npgsql` + Migration | **Rất cao** — dùng `EF Core` + `Npgsql` | Trung bình — phải dùng `Google.Cloud.Firestore` SDK, không có EF Core migration chuẩn |
| Gói Free | 0.5 GB storage, serverless, không bắt nhập thẻ | 500 MB storage, có sẵn Auth/Storage/Studio UI *(project free bị pause nếu 7 ngày không truy cập)* | 1 GiB storage, 50k đọc / 20k ghi mỗi ngày, realtime cực mạnh |
| Học kỹ năng Production | **Tốt nhất** — học SQL, schema, migration, connection string, pooling | Tốt — có Dashboard quản lý bảng & Auth rất trực quan | Tốt nếu học BaaS/NoSQL/Security Rules |
| Rủi ro bị bất ngờ | Cần bật connection pooler / SSL mode đúng (`SslMode=Require`) | Nhớ wake project nếu nghỉ hơn 7 ngày | Dễ sai `firestore.rules` nếu gọi thẳng từ FE |

### Khuyến nghị thực tế

1. **Khuyên dùng số 1 (để học làm Backend ASP.NET Core chuẩn Production): Neon PostgreSQL (hoặc Supabase PostgreSQL)**
   - Với ASP.NET Core, `Entity Framework Core (Npgsql)` + PostgreSQL là combo phổ biến nhất ngoài thực tế công việc.
   - Bạn sẽ học được trọn bộ quy trình production: thiết kế bảng → EF Core Migration → biến môi trường `ConnectionStrings__DefaultConnection` → chạy migration an toàn trên server.
2. **Khi nào nên chọn Firebase?**
   - Nếu bạn muốn **tập trung học Firebase Auth + Firestore** hoặc làm tính năng đồng bộ realtime trực tiếp từ Vue.js lên Firestore (không cần CRUD qua ASP.NET nhiều).
   - **Combo lai rất hay:** Dùng **Firebase Auth** (miễn phí, đăng nhập Google/Email siêu nhanh) + **ASP.NET Core xác thực JWT Firebase** + **PostgreSQL (Neon)** lưu dữ liệu TodoList!

---

## 2. Kiến trúc Deploy Production Free (Dễ học nhất)

Bạn nên tách **FE** và **BE** rõ ràng giống môi trường công ty:

```text
[Trình duyệt người dùng]
        │
        ├──> Frontend (Vue.js 3 + Vite build ra static HTML/JS/CSS)
        │    Host free: Cloudflare Pages / Vercel / Firebase Hosting
        │    (Tự động build & deploy khi git push lên GitHub)
        │
        └──> Backend (ASP.NET Core Web API đóng gói bằng Dockerfile)
             Host free: Render (Web Service Docker) / Google Cloud Run (free tier)
             Biến môi trường: ConnectionStrings, Cors__AllowedOrigins, ASPNETCORE_ENVIRONMENT=Production
                    │
                    └──> Database (Free Tier)
                         Neon PostgreSQL / Supabase / Firebase Firestore
```

### Lộ trình 5 bước để đưa lên Production (và học được nhiều nhất)

1. **Local dev với Docker Compose**
   - Viết `Dockerfile` multi-stage cho ASP.NET Core (giảm dung lượng image & chạy bằng non-root user).
   - Dùng `docker-compose.yml` chạy Postgres local + ASP.NET Core API để chắc chắn app chạy tốt trong container trước khi lên cloud.
2. **Cấu hình môi trường Production đúng chuẩn**
   - `CORS`: Chỉ cho phép domain frontend thật (không để `AllowAnyOrigin` trên production).
   - `Health Check`: Thêm endpoint `/health` để server cloud biết container đang sống.
   - `Port`: ASP.NET Core trong container đọc biến môi trường `PORT` (hoặc cố định `ASPNETCORE_URLS=http://+:8080`).
   - `Secrets`: Mật khẩu DB / JWT key **chỉ** đặt trên Dashboard của Render / Cloud Run, tuyệt đối không commit vào Git.
3. **Đưa Database lên Cloud**
   - Tạo project trên **Neon** (lấy connection string PostgreSQL dạng `Host=...;Database=...;Username=...;Password=...;SSL Mode=Require;Trust Server Certificate=true` cho Npgsql) — hoặc tạo project **Firebase** nếu chọn Firestore.
4. **Deploy Backend ASP.NET Core**
   - Đẩy code lên GitHub.
   - Kết nối repo với **Render** (chọn Docker, free tier không cần thẻ — lưu ý free tier ngủ sau 15 phút không request, request đầu mất ~30-50s để wake up) hoặc **Google Cloud Run** (ổn định, nhanh, free tier rộng nhưng cần tài khoản billing GCP).
5. **Deploy Frontend Vue.js + CI/CD**
   - Đẩy `frontend/` lên **Cloudflare Pages**, **Vercel**, hoặc **Firebase Hosting**.
   - Set biến môi trường `VITE_API_BASE_URL=https://<your-backend-url>`.
   - Thêm file rewrite SPA (`/* /index.html 200` trên Cloudflare Pages/Netlify hoặc `rewrites` trong `vercel.json` / `firebase.json`) để reload trang con không bị lỗi 404.
   - Bước nâng cao: dùng skill `github-actions-templates` để tự động chạy test + build mỗi lần tạo Pull Request.

---

## 3. Checklist trước khi bấm Deploy

- [ ] Build FE (`npm run build`) và BE (`dotnet publish -c Release`) không lỗi
- [ ] Không còn secret / password nào nằm trong Git (`git log` / `.env` đã gitignore)
- [ ] API trả đúng CORS header cho domain FE production
- [ ] Đã chạy migration database trên DB cloud
- [ ] Endpoint `/health` trả về `200 OK`
- [ ] Reload trực tiếp ở route con của Vue (ví dụ `/todos/123`) không bị 404
- [ ] Đã chạy review bằng skill `vibe-code-auditor` & `shipping-and-launch`
