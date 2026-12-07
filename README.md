# EStudy — V6.2 Academic Demo Edition

Đồ án local, dữ liệu giả, chấm xong archive. Source V6.2 đã import đủ trực tiếp dưới [docs/estudy-demo-v6.2/](docs/estudy-demo-v6.2/REFERENCE-STATUS.md), chuẩn giao diện; app chính sẽ tích hợp ở client/. Backend V3 là nền tái sử dụng. Chưa tuyên bố runtime V6.2 tích hợp xong.

Bắt đầu: [AGENTS](AGENTS.md) · [Prompt Codex tiếng Việt](docs/integration/CODEX-MASTER-PROMPT.md) · [Rào RAM 16 GB](docs/integration/RESOURCE-LIMITS-16GB.md) · [Kế hoạch](docs/integration/INTEGRATION-PLAN.md) · [Checklist](docs/integration/DEMO-CHECKLIST.md).

## Baseline V3 chạy local (cần thích ứng khi tích hợp)
.NET 10, Node 22.12+ (xem package), SQL Server local, Docker Compose nếu cần. Một workload nặng, không chạy full solution test. Copy .env.example thành .env, thay secret local không commit. Nếu dùng Docker demo riêng:
```sh
docker compose -f compose.yaml -f compose.demo.yaml config --quiet
docker compose -f compose.yaml -f compose.demo.yaml up -d sqlserver
dotnet tool restore
dotnet restore src/EStudy.Api/EStudy.Api.csproj --disable-parallel
dotnet build src/EStudy.Api/EStudy.Api.csproj -c Release --no-restore -m:1 -p:UseSharedCompilation=false -nr:false
```
Cấu hình connection string đúng DB demo theo [runbook V3 lịch sử](docs/delivery/local-product-runbook.md) (không áp dụng gate production). Migration/seed đúng target, chạy API --no-build; client npm ci và npm run build tuần tự, npm run dev khi smoke. API 5080, Vite 5173 theo config hiện tại. SQL override 3 GiB/2 CPU, focused test với tests/demo-light.runsettings. Không reset DB chung, không public deployment. Xem rào RAM để biết lệnh cụ thể. Codex phải hoàn thiện runbook mới cho app đã tích hợp. [Docs index](docs/README.md).
