# AGENTS.md — Quy tắc chuẩn cho mọi dự án

File này được các AI coding agent (Antigravity, Cursor, Codex, Claude Code, Copilot...) đọc để giữ chất lượng code ổn định khi vibe coding.

## Quy trình làm việc bắt buộc (Workflow)

1. **Hiểu rõ yêu cầu trước khi code**
   - Nếu yêu cầu còn mơ hồ → kích hoạt `interview-me` hoặc `brainstorming`.
   - Với tính năng lớn / dự án mới → viết đặc tả ngắn bằng `spec-driven-development`.
2. **Lên kế hoạch trước khi sửa nhiều file**
   - Dùng `writing-plans` để chia task nhỏ, độc lập, dễ kiểm chứng.
3. **Code từng lát nhỏ (Incremental)**
   - Áp dụng `incremental-implementation` + `test-driven-development` (khi có logic quan trọng / API / bugfix).
   - Giữ code đơn giản, rõ ràng (`clean-code`, `code-simplification`).
4. **Kiểm chứng bằng bằng chứng thật**
   - Trước khi báo hoàn thành → áp dụng `verification-before-completion` (chạy build/test/lint thật).
   - Khi gặp bug → áp dụng `systematic-debugging` (tìm nguyên nhân gốc trước khi vá).
5. **Bảo mật & sẵn sàng Production**
   - Không bao giờ hardcode secrets/API keys/connection strings trong code (`secrets-management`).
   - Luôn có `.env.example` và cập nhật `README.md` khi thêm biến môi trường mới.
   - Trước khi deploy → review bằng `code-review-and-quality`, `security-and-hardening`, `vibe-code-auditor`, và `shipping-and-launch`.

## Quy tắc Git

- Commit nhỏ, rõ ý nghĩa (`git-workflow-and-versioning`).
- Không commit `.env`, `node_modules/`, `bin/`, `obj/`, hay file chứa mật khẩu/token.

## Ghi chú riêng cho dự án này

- **Tên dự án:** `todo-app` (TodoList Fullstack có đăng nhập)
- **Frontend:** Vue 3 + Vite + TypeScript + Pinia + Vue Router + Tailwind CSS (`frontend/`)
- **Backend:** ASP.NET Core (.NET 10) Web API + EF Core (`Npgsql`) + JWT Auth (`backend/`)
- **Database:** PostgreSQL — local qua Docker Compose, production trên **Neon PostgreSQL (Free Tier)**
- **Deploy target:** FE trên Cloudflare Pages / Vercel; BE (Docker) trên Render (hoặc Cloud Run)
- **Lệnh chạy local:** `docker compose up --build` (trọn bộ Docker Desktop), hoặc `docker compose up -d postgres` + `dotnet run --project backend/TodoApi` (BE) / `npm --prefix frontend run dev` (FE)
- **Lệnh build / test:** `dotnet test backend/TodoApp.slnx` (backend), `npm --prefix frontend run build` (frontend)
