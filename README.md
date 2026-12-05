# EStudy V3 — Interactive English Learning Platform

EStudy là nền tảng học tiếng Anh với bốn actor Guest, Learner, Teacher và Admin. Core learning, governance, teacher partnership/guidance, UC25, UC30 và P01 đã được hợp nhất; mốc main được kiểm chứng gần nhất là [fb2a778](https://github.com/lehs-dev/EStudyV3/commit/fb2a778203cf4d56dc81f30393ab72a91fe448e9), [Verify 17/17](https://github.com/lehs-dev/EStudyV3/actions/runs/47471128958). Đây là **Development/demo**, chưa phải bản public release hoặc chứng nhận final product QA.

## Chạy ứng dụng

Xem [runbook local product](docs/delivery/local-product-runbook.md) để cài SQL Server/Mailpit, migrate DB mới hoặc nâng cấp DB có dữ liệu an toàn, bootstrap Super Admin có MFA, cấp quyền theo policy, kích hoạt Teacher, xuất bản nội dung gốc và seed vocabulary/curriculum. Không dùng legacy Creator/Admin seed để nghiệm thu product.

Cần .NET 10, Node 22.12+ / npm, Docker Compose (SQL Server 2022 Developer và Mailpit), Git. Dùng connection string riêng local. Sau khi cấu hình DB theo runbook:

```sh
dotnet tool restore
dotnet restore EStudy.slnx
dotnet build EStudy.slnx -c Release --no-restore
dotnet ef database update --project src/EStudy.Infrastructure --startup-project src/EStudy.Api --context StudyDbContext --configuration Release --no-build
dotnet run --project src/EStudy.Api -c Release --no-build --launch-profile http
```

Terminal frontend:

```sh
cd client
npm ci
npm run typecheck
npm run dev
```

Mở http://localhost:5173 (API http://localhost:5080/health/live, Mailpit http://localhost:8025). Không reset DB có dữ liệu, không commit credentials, không mở local service ra Internet.

## Phạm vi và kiểm chứng

- Guest catalog; Learner onboarding, bài học, phiên pinned, grading, progression, vocabulary/SRS, curriculum, daily plan, leaderboard.
- Teacher account độc lập qua partnership, profile, Studio/versioning, offering, directed enrollment, scoped relationship/progress, assignments, course analytics.
- Admin governance, dynamic permissions, MFA, audit, content lifecycle và moderation, analytics đọc và versioned scoring policy.
- Media/Video có gate kỹ thuật riêng #24/#47; quyền nguồn bên ngoài theo P14/#30 không được tự phê duyệt. Các extension, UX parity và combined QA còn được theo dõi trong #49. Xem checkpoint hiện hành; không coi mọi parity row là đã đạt.

`src/EStudy.Domain` → business behavior; `Application` → use cases/ports; `Infrastructure` → SQL/Identity; `Api` → HTTP/composition; `client` → React/TypeScript; `tests` → unit/architecture/SQL/HTTP/Chromium; `docs` → contracts và evidence.

[Checkpoint](docs/delivery/execution-checkpoint.md) · [Roadmap reconciliation](docs/delivery/final-roadmap-reconciliation.md) · [Verification history](docs/delivery/verification.md) · [Policies](docs/architecture/database/policies-rollout.md) · [Docs index](docs/README.md)
