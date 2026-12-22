# Quy trình Vibe Coding chuẩn (từ Ý tưởng → Production)

Thay vì bảo AI "viết hết app todo cho tôi" trong 1 câu (rất dễ sinh code rối, thiếu bảo mật, khó deploy), hãy đi theo 5 bước ngắn dưới đây với các skill đã cài sẵn:

## Bước 1: Chốt yêu cầu & Spec
Prompt mẫu:
> "Dùng skill `interview-me` và `spec-driven-development` để hỏi tôi những câu cần thiết và viết `SPEC.md` cho app TodoList (FE: Vue 3 + Vite + TS, BE: ASP.NET Core 8+, DB: Neon PostgreSQL)."

*Kết quả:* Có file `SPEC.md` rõ ràng về tính năng V1 (CRUD todo, filter, priority, deadline, auth nếu cần) và những gì để V2.

## Bước 2: Thiết kế API, DB & Lập kế hoạch
Prompt mẫu:
> "Dựa vào `SPEC.md`, dùng `database-design`, `api-and-interface-design` và `writing-plans` để thiết kế schema bảng, danh sách REST endpoints và kế hoạch từng task nhỏ."

*Kết quả:* Có file `PLAN.md` chia nhỏ theo từng lát: tạo BE skeleton → kết nối DB & migration → CRUD API → tạo FE skeleton → nối API → Docker → Deploy.

## Bước 3: Code từng phần nhỏ (Incremental + TDD)
Prompt mẫu:
> "Thực hiện Task 1–2 trong `PLAN.md` theo `incremental-implementation`, `dotnet-backend`, và `test-driven-development`. Chạy build/test thật để chứng minh trước khi báo xong."

Khi làm Frontend:
> "Thực hiện UI TodoList theo `vue3-frontend-patterns`, `frontend-ui-engineering`, `frontend-api-integration-patterns` và `ui-states` (đủ trạng thái loading, empty, error)."

## Bước 4: Rà soát chất lượng & bảo mật
Khi chạy ngon ở local, trước khi deploy:
> "Audit toàn bộ project bằng `vibe-code-auditor`, `security-and-hardening` và `code-simplification`. Kiểm tra secrets, CORS, validation, và lỗi tiềm ẩn khi lên production."

## Bước 5: Docker hóa & Đưa lên Production
Prompt mẫu:
> "Dùng `docker-expert`, `docker-compose` và `shipping-and-launch` để tạo Dockerfile multi-stage cho ASP.NET Core, file `docker-compose.yml` chạy local, `.env.example`, và checklist deploy FE lên Cloudflare Pages/Firebase Hosting + BE lên Render/Cloud Run."

Nếu gặp lỗi khi chạy hoặc deploy:
> "Dùng `systematic-debugging` để tìm nguyên nhân gốc của lỗi này trước khi sửa: `<dán log lỗi>`."
