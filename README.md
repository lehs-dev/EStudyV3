# EStudy — V6.2 Academic Demo Edition

Owner-approved target: V6.2 UI + simplified V3 .NET/SQL Server backend. Local synthetic-data course project, no production release. **Preparation only; runtime integration and reference import are pending.**

Start: [Agent instructions](AGENTS.md) · [Demo policy](docs/integration/DEMO-FIRST.md) · [Integration plan](docs/integration/INTEGRATION-PLAN.md) · [Codex prompt](docs/integration/CODEX-MASTER-PROMPT.md) · [Checklist](docs/integration/DEMO-CHECKLIST.md) · [Reference import status](docs/estudy-demo-v6.2/REFERENCE-STATUS.md).

## Existing V3 startup baseline (adapt during integration)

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

Mở http://localhost:5173 (API http://localhost:5080/health/live, Mailpit http://localhost:8025). Chỉ reset database demo local đã xác minh và được chỉ định; không commit credentials thật, không mở service ra Internet. Runbook cũ mô tả runtime V3, các gate production không còn bắt buộc cho demo.

The old V3 runtime and documentation are retained as implementation references. See [docs index](docs/README.md). Baseline after PR #56: 3ae2f6e90ab3baf494187f91826ed2bad2d2b6bb. No claim that V6.2 is integrated or current builds pass.
