# Danh mục Skill đã setup

> Không copy toàn bộ 3.805 skill từ `agentic-awesome-skills` để tránh tràn context và xung đột tên skill. Các skill trùng chức năng (như `test-driven-development`, `systematic-debugging`, `writing-plans`) đã được lọc chỉ giữ 1 bản tốt nhất.

## 1. Skill cốt lõi trong `.agents/skills/` (26 skills)

### Từ `obra/superpowers` (8 skills) — Kỷ luật workflow & kiểm chứng
| Skill | Mục đích |
|---|---|
| `brainstorming` | Phân tích ý tưởng & hướng thiết kế trước khi tạo tính năng mới |
| `writing-plans` | Viết kế hoạch triển khai chi tiết từng bước trước khi chạm vào code |
| `executing-plans` | Thực thi kế hoạch theo trình tự rõ ràng |
| `systematic-debugging` | Debug theo nguyên nhân gốc trước khi đề xuất bản vá |
| `verification-before-completion` | Bắt buộc chạy lệnh kiểm chứng thật trước khi báo "xong" |
| `requesting-code-review` | Chuẩn hóa việc yêu cầu review code trước khi merge |
| `receiving-code-review` | Kiểm chứng kỹ góp ý review thay vì sửa mù quáng |
| `finishing-a-development-branch` | Đóng gói, kiểm tra và quyết định hướng merge/PR cho branch |

### Từ `addyosmani/agent-skills` (11 skills) — Vòng đời kỹ thuật phần mềm
| Skill | Mục đích |
|---|---|
| `interview-me` | Hỏi từng câu để làm rõ yêu cầu khi ý tưởng còn mơ hồ |
| `spec-driven-development` | Viết đặc tả (spec/PRD) trước khi code |
| `incremental-implementation` | Triển khai từng lát nhỏ, dễ test và kiểm chứng |
| `test-driven-development` | Chu trình Red–Green–Refactor (viết test fail trước rồi mới code) |
| `api-and-interface-design` | Thiết kế REST API và contract rõ ràng giữa FE & BE |
| `frontend-ui-engineering` | Xây dựng UI responsive, dễ tiếp cận, chuẩn production |
| `code-review-and-quality` | Review code theo 5 trục chất lượng |
| `code-simplification` | Đơn giản hóa code phức tạp, tránh over-engineering |
| `security-and-hardening` | Bảo mật input, auth, OWASP Top 10, dependency |
| `shipping-and-launch` | Checklist trước khi deploy Production, giám sát & rollback |
| `git-workflow-and-versioning` | Commit nguyên tử, nhánh sạch, changelog/versioning |

### Từ `sickn33/agentic-awesome-skills` (7 skills) — Clean code, audit & hạ tầng
| Skill | Mục đích |
|---|---|
| `clean-code` | Áp dụng nguyên lý Clean Code (tên biến rõ, hàm nhỏ, dễ đọc) |
| `vibe-code-auditor` | Rà soát lỗi cấu trúc, bảo mật và rủi ro prod trong code AI sinh ra |
| `database-design` | Thiết kế schema, index, chọn ORM & database phù hợp |
| `docker-expert` | Multi-stage Dockerfile, tối ưu image & bảo mật container |
| `docker-compose` | Chạy đồng thời FE + BE + DB ở môi trường local |
| `github-actions-templates` | Mẫu CI/CD GitHub Actions (build, test, deploy tự động) |
| `secrets-management` | Quản lý `.env`, API key và connection string an toàn |

---

## 2. Gói Skill mở rộng trong `skill-packs/` (16 skills)

Bật bằng `./scripts/enable-pack.sh <tên-pack>`.

| Pack | Skills bên trong | Khi nào bật |
|---|---|---|
| `dotnet-aspnet` | `dotnet-backend`, `dotnet-backend-patterns`, `dotnet-architect`, `csharp-pro` | Dự án có backend ASP.NET Core / C# |
| `vue-frontend` | `vue3-frontend-patterns` *(custom)*, `frontend-api-integration-patterns`, `ui-states`, `tailwind-patterns` | Dự án có frontend Vue 3 + Vite + Tailwind |
| `db-firebase` | `firebase`, `firebase-app-platform` | Dùng Firebase (Firestore, Auth, Hosting) |
| `db-postgres` | `neon-postgres`, `supabase-postgres-best-practices` | Dùng PostgreSQL (Neon / Supabase) |
| `deploy-prod` | `gcp-cloud-run`, `vibecode-launch-audit`, `auth-implementation-patterns`, `environment-setup-guide` | Khi chuẩn bị auth, env & deploy server Production |

---

## 3. Cách cài thêm skill lẻ sau này từ 3 repo gốc

Nếu về sau bạn làm dự án khác (ví dụ Next.js, Flutter, Python...), có thể cài thêm từng skill bằng CLI:

```bash
# Xem hoặc cài skill từ addyosmani/agent-skills
npx skills add addyosmani/agent-skills --list
npx skills add addyosmani/agent-skills --skill performance-optimization

# Hoặc copy riêng 1 folder từ repo đã clone:
git clone --depth 1 https://github.com/sickn33/agentic-awesome-skills.git /tmp/aas
cp -r /tmp/aas/skills/<ten-skill> .agents/skills/
```
