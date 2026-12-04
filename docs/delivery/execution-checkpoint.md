# Checkpoint tích hợp EStudy V3

## Candidate ngày 04/12/2026

- Mục tiêu đang thực hiện — tích hợp và kiểm chứng core demo G1–G11 trên cùng candidate.
- Nhánh `integration/consolidated-demo-20261204`, worktree `/home/lehsdev/Projects/EStudyV3-integration-demo`. `origin/main` tại `6830f277900c284c5d2427775622402dc45ba171`. Kiểm HEAD bằng `git rev-parse HEAD`.
- Reference giữ ở `/home/lehsdev/Projects/EStudyV3/docs/Phantichweb`, được exclude bằng Git local. Worktree chính giữ nguyên.
- Learning source `cfbe2de5704ed4fdedb01e33349a1bc047be327f` chứa #45/#39/#27/#51/#36/#40/#32 và Wave 0 với #26/#43/#53. Ancestry giữ đủ các source này, không cần pick lại.
- **Verified** — `d501627b68a2ffc23f9537a95d79f6355a7e58a9` sửa fixture UC-07 restart, thêm luồng xác thực qua Mailpit trên UI. GitHub 5/5 workflow, verify 9/9 jobs. [Evidence theo SHA](verification.md#consolidated-learning--04122026)
- **Verified** — `236f0f3c7018dfd0e6fd5475da7f232369778572` thêm B01 Hint/Reveal từ authoring tới Learner, 280 xUnit, TypeScript/Vite, SQL Server/HTTP và Chromium. GitHub đạt 5/5 workflow. [Contract và lệnh](uc07-submit.md#b01-hint-và-reveal-trên-learning-candidate)
- Migration `20261203195407_AddSessionAssistance` đã qua fresh, delta idempotent chạy 2 lần trên DB có attempts/results, và guard rollback. Không EF drift ở learning. Script idempotent toàn lịch sử báo `Invalid column name 'Instruction'` trên DB đã migrate. `dotnet format --verify-no-changes` ở baseline còn lỗi whitespace.
- **Integrated** — #52 tại `2cabf2b3bac8441bc7087887451f194e46c95722`. P-12 bao phủ phạm vi AI architecture-only của #34. Đã giữ policy trực tiếp của chủ dự án về Teacher activation/reissue/recovery còn chờ duyệt.
- **Pending** — threshold override cần quyền scoring và UC-30. Emergency block cần content lifecycle. RBAC mutation/suspend cần catalogue và MFA proof, activation/reissue/recovery chờ quyết định riêng.
- **Verified local** — role inventory #20 tại `394ef18`. 287 xUnit, HTTP/SQL và Chromium 390/1280 px. [UC-28](uc28-role-inventory.md)
- **Verified** — candidate `42f0759` đạt 7/7 workflow sau sửa nhầm artifact. [Verify](https://github.com/lehs-dev/EStudyV3/actions/runs/47193102597)

## Resume local

Compose project `estudy-demo-20261204` dùng SQL Server/Mailpit riêng. Mỗi suite dùng DB riêng bắt đầu bằng `EStudyM0`. Chạy workflow tương ứng từ worktree, cấp connection string từ secret local. Dev ports API 5080 và Vite 5173 chỉ dùng cho một suite tại một thời điểm. Log và ảnh cục bộ ở `/tmp/estudy-v3-consolidated-20261204`. Không công bố dữ liệu fixture xác thực.

## Review slice

Đã ghép `35f40379be36c6c5f11d0a4baadec5bc21bbc3e5` vào cùng candidate. Resolve `App.tsx`, DI, fixture Session và docs; giữ Preview, role inventory và Hint/Reveal. [Kiểm chứng review baseline](verification.md#review-rounds-và-admin-queue-hợp-nhất)

UC-23 fresh/populated historical, Studio smoke và UC-26 đã qua SQL Server/HTTP/Chromium. Nâng cấp chéo learning/review và lặp script idempotent giữ dữ liệu cả hai chiều. UC-26 hiện đọc đúng round/revision, legacy cần evidence. 305 xUnit và build Release/TypeScript đạt. Tiếp theo triển khai C03 independent publish và kiểm tích hợp retention #48/#50/#33; publication switch, takedown và quyền Teacher liên quan còn mở.

**Verified local UC-27** — Approve, Return và Publish xác nhận vòng/revision và ghi audit cùng transaction. 312 xUnit, SQL/HTTP rollback/race, Admin Chromium 1280 px và learning/Studio regression đạt. `AddGovernanceAuditLogs` qua fresh, delta upgrade và downgrade guard. C03 còn linked identities và contributor của editor được giao; publication switch, clone và takedown chưa mở. Tiếp tục độc lập với retention `9903bc1` trên cùng candidate khi CI chạy. [Kiểm chứng](verification.md#uc-27-quyết-định-và-xuất-bản-có-audit)

## Retention

Tích hợp `9903bc1afab325600a1a135475dcd9553e66d17a` (#48/#50/#33). Giữ thứ tự `VocabularyBank` → `ReviewLogs`, EF CLI tạo lại snapshot hợp nhất. Release và frontend build, 362 xUnit, EF drift, UC-10 populated upgrade, UC-10/11 fresh SQL/HTTP/Chromium đều đạt local. Script delta chạy lặp giữ 27 bảng dữ liệu cũ. Tiếp theo tích hợp seed bằng nội dung gốc EStudy và Dictionary SQL nối cùng kho từ đã kiểm. [Kiểm chứng](verification.md#retention-source)

**Verified** — `4fd04b6` đạt 8/8 workflow, gồm retention. Demo lexicon 12 nghĩa tự biên soạn đã qua SQL/HTTP trên database Development riêng. [Retention CI](https://github.com/lehs-dev/EStudyV3/actions/runs/47195854719) · [Lệnh seed và kiểm thử](demo-vocabulary.md)

**Verified local UC-12** — #41 `6fcddfe` dùng SQL catalogue chung và lexicon EStudy, actual SQL/HTTP/Chromium 390/1280 px, 380 xUnit, frontend build và EF drift đạt. Tiếp theo C02 active publication theo logical CourseId, chuyển bản phát hành nguyên tử và quyền mở lại lesson cũ qua Enrollment. Clone API mở sau invariant publication. Collection/group/recognition còn trong backlog core. [UC-12](uc12-dictionary.md)

## Phiên bản công khai

**Verified local UC-24/P-07** — 381 xUnit, Release, TypeScript/Vite và EF không drift. SQL Server/HTTP kiểm chuyển publication, race hai successor, rollback lỗi audit, provenance trên DB có dữ liệu và từ chối downgrade khi có bản bị thay. Chromium 390 px phân biệt Catalog đang hiển thị v2 với khóa đã ghi danh v1, rồi mở đúng lesson đã ghim từ Tiến độ. UC-03/04/06/09/27 và M0 smoke đạt local. Clone có lineage từ Studio là lát tiếp theo. [Contract và lệnh kiểm chứng](uc24-versioning.md)

**Verified** — `0b6e4c7` đạt 8/8 workflow. Job `publication-switch` chạy actual SQL Server, HTTP và Chromium. [UC23 SQL Server](https://github.com/lehs-dev/EStudyV3/actions/runs/47293947932)

**Verified local UC-24 clone** — 389 xUnit, Release, TypeScript/Vite và EF không drift. Tạo v2 ở Studio 390 px, hai draft cạnh tranh qua HTTP thật, lineage SQL và lịch sử v1 đều đạt. Fixture supersession dùng clone thật. Tiếp theo nối Vocabulary Collection và chế độ học với cùng Bank/SRS. [Contract và lệnh kiểm chứng](uc24-versioning.md)

**Verified** — `b805e35` đạt 8/8 workflow trên đúng SHA. [UC-24 SQL/Chromium](https://github.com/lehs-dev/EStudyV3/actions/runs/47295472246) · [Issue #49](https://github.com/lehs-dev/EStudyV3/issues/49#issuecomment-7405716488)

**Verified local UC-X04/E2E-19** — 402 xUnit, Release, frontend và EF không drift. Hai bộ EStudy dùng cùng 12 canonical senses. SQL/HTTP và Chromium 390/1280 px kiểm Flashcard/Recall/Recognition, cùng Bank item khi lưu từ nhiều nhóm hoặc Dictionary, duy trì lịch sau ôn. Ranged migration chạy hai lần và seed giữ nguyên bank/review log trên DB có dữ liệu. Demo tiếp tục với Grammar D07 và thiết kế triển khai Curriculum D03. [Contract và lệnh kiểm chứng](ucx04-vocabulary-collections.md)

**Verified** — `5734aba` đạt 8/8 workflow, gồm E2E-19 SQL/HTTP/Chromium. [Retention CI](https://github.com/lehs-dev/EStudyV3/actions/runs/47296775354)

**Verified local D07/E2E-20** — 404 xUnit, Release, frontend, EF không drift, SQL Server/HTTP và Chromium 390/1280 px. Hai khóa A1/A2 tự biên soạn, shared Session/ACK/quiz, bốn trạng thái Progress và v1 pin sau supersession. Tiếp theo triển khai API và UI Curriculum D03, nối cùng Enrollment/Session và Vocabulary Group. [D07](e2e20-basic-grammar.md)

**Verified** — `8782f9d` sửa thứ tự sort trong truy vấn Enrollment của Grammar để EF dịch được trên SQL Server. UC-03 và UC-07 rerun local đạt. 8/8 workflow xanh trên đúng SHA, gồm E2E-20. [Verify](https://github.com/lehs-dev/EStudyV3/actions/runs/47358336517) · [SQL/Chromium](https://github.com/lehs-dev/EStudyV3/actions/runs/47358336857)

**Verified local D03/E2E-17** — 415 xUnit, Release, frontend và EF không drift. SQL Server/HTTP/Chromium 390/1280 px kiểm ghim phiên bản, chọn và đổi lộ trình, shared Enrollment/Session/Progress, nguồn từ vựng và seed Development. Delta populated giữ dữ liệu cũ, downgrade guard giữ selection. Tiếp theo đưa dữ liệu thật lên Learner Home. Daily Plan còn review duration rule, fallback và fact completion. [UC-X01](ucx01-curriculum.md)

**Verified** — `b7f8bd2` đạt 8/8 workflow trên đúng SHA. [Curriculum CI](https://github.com/lehs-dev/EStudyV3/actions/runs/47360235706) · [Issue #49](https://github.com/lehs-dev/EStudyV3/issues/49#issuecomment-7415372080)

**Verified local Learner Home** — SQL Server/HTTP và Chromium 390/1280 px xác nhận vào Home từ onboarding, mở lại đúng phiên, từ đến hạn, tiến độ cập nhật sau complete và isolation giữa hai account. UC-03 mock ở 320/768/1280 px, E2E-17, UC-07, 415 xUnit, build và EF không drift đạt. `dotnet format --verify-no-changes` còn lỗi định dạng trên baseline. [Trang chủ Learner](learner-home.md)

**Verified** — `fc1a7b1` đạt 8/8 workflow. [Home từ onboarding](https://github.com/lehs-dev/EStudyV3/actions/runs/47361510039) · [Curriculum và Home](https://github.com/lehs-dev/EStudyV3/actions/runs/47361510099)

**Verified local E01/UC-15** — 420 xUnit, Release, frontend, EF không drift. XP từ first lesson, first perfect và due SRS ghi cùng committed fact. Real SQL/HTTP xác nhận rollback, replay, clone và concurrent completion liên phiên bản. Chromium 390/1280 px đọc tổng XP ở Home. Delta populated giữ bốn bảng và ledger guard chặn downgrade. Tiếp tục phần Identity/Governance được duyệt và engagement theo study day. [XP ledger](uc15-xp-ledger.md)

**Verified** — `85495de` đạt 8/8 workflow trên đúng SHA, gồm toàn bộ E01 và tài liệu Daily Plan review. [XP và learning](https://github.com/lehs-dev/EStudyV3/actions/runs/47363001312) · [Retention](https://github.com/lehs-dev/EStudyV3/actions/runs/47363001242)

**Verified local E02/UC-14/15** — 429 xUnit, Release, TypeScript/Vite và EF không drift. SQL/HTTP kiểm Profile ghim qua đổi giờ, hai phiên chồng thời gian, một khoản +15 XP, rollback và replay. Chromium 390/1280 px đọc active time, goal và streak trên Home. Delta chạy hai lần giữ năm bảng và downgrade guard giữ award. Tiếp tục governance trong phạm vi đã duyệt. [Contract, test và giả định đổi timezone](uc14-study-day.md)

**Verified** — `6867e85` đạt 8/8 workflow trên đúng SHA. [E02 SQL/HTTP/Chromium](https://github.com/lehs-dev/EStudyV3/actions/runs/47365512529) · [Retention/UC-11 và Curriculum](https://github.com/lehs-dev/EStudyV3/actions/runs/47365512531) · [Issue #49](https://github.com/lehs-dev/EStudyV3/issues/49#issuecomment-7416142369)

**Verified local C02/UC-24 emergency** — 431 xUnit, Release, TypeScript/Vite và EF không drift. SQL/HTTP chứng minh Complete đã qua kiểm tra ban đầu vẫn rollback khi takedown commit trước, forced audit failure giữ bản công khai, replay một block, thu hồi grant có hiệu lực cùng cookie. Chromium 390 px thực hiện trong Admin và Learner 1280 px không mở được deep link đã gỡ. E2E-17 giữ path selection và kết quả trên cả hai version sau block, từ chối link launch. Delta chạy hai lần giữ tám bảng, downgrade giữ block/audit. Media entitlement và resolution còn gate riêng. [UC-24](uc24-versioning.md#emergency-takedown)

**C02 CI** — `53a1a12` đạt 7/8 workflow. Suite emergency SQL/HTTP/Chromium và E2E-17 xanh. UC-09 browser báo lỗi vì 404 của phiên không thuộc Learner đã bị đổi thông báo. Candidate tiếp theo giữ lại thông báo gốc và đã qua UC-09 local cùng dedicated takedown. [Case UC-09](https://github.com/lehs-dev/EStudyV3/actions/runs/47367784790) · [UC-24 CI](https://github.com/lehs-dev/EStudyV3/actions/runs/47367785093)

**Verified local E03/UC-15** — 445 xUnit, Release, TypeScript/Vite và EF không drift. SQL/HTTP kiểm boundary, 22 hàng đồng hạng qua trang, actor eligibility, alias đổi theo kỳ, privacy cập nhật và alias giữ sau restart. Chromium 390/1280 px kiểm deep link, các kỳ, phân trang và Back. Signed reversal, fraud exclusion, Daily Plan, MFA/RBAC nâng cao, Teacher Partnership và guided learning vẫn mở. [Contract và test](uc15-leaderboard.md)

## Bàn giao candidate PR — 04/12/2026

- Candidate sạch trên `integration/consolidated-demo-20261204`, HEAD `75583163a4bc909119de6c7c9f2bb65dad2b6e4c`; `origin/main` là `6830f277900c284c5d2427775622402dc45ba171` (124 commit ahead, 0 behind). Đây là một consolidated candidate; không checkout từng feature branch để chạy demo.
- **Verified exact SHA** — `7558316` đạt 8/8 workflow GitHub, gồm UC-06, UC-07, UC-09, UC-22, UC-23, UC-26, retention và verify. [Run UC-09](https://github.com/lehs-dev/EStudyV3/actions/runs/47369154379) · [Run UC-07](https://github.com/lehs-dev/EStudyV3/actions/runs/47369154357) · [Run verify](https://github.com/lehs-dev/EStudyV3/actions/runs/47369154359).
- **Verified local E03** — 445 xUnit, Release, TypeScript/Vite, EF no-drift; SQL Server/HTTP và Chromium 390/1280 px. E02, takedown C02, curriculum, Home, Grammar, retention và publication evidence nằm ở các mục phía trên cùng các trang UC được liên kết.
- Working tree hiện có prototype Admin MFA chưa commit: `src/EStudy.Api/Program.cs`, `src/EStudy.Application/Identity/AdminMfaUseCases.cs`, `src/EStudy.Domain/Identity/`, `src/EStudy.Infrastructure/Identity/AdminMfaFactors.cs`, `src/EStudy.Infrastructure/Identity/AuthenticatorCode.cs`, `src/EStudy.Infrastructure/Persistence/AdminMfaMapping.cs`, `AdminMfaStore.cs`, `GovernanceAuditLog.cs`, `StudyDbContext.cs`, `DependencyInjection.cs` và hai unit-test file MFA. Local Release build đạt; hai unit test mới đạt 8/8. Prototype **không nằm trong candidate SHA/PR**; chưa có migration, MFA UI, SQL/HTTP/browser acceptance hay end-to-end security verification. Agent tiếp theo cần tiếp tục từ worktree `/home/lehsdev/Projects/EStudyV3-integration-demo` và giữ các thay đổi này.
- Candidate là Draft handoff, không tuyên bố G1–G11 hoàn tất hay public-release-ready. Daily Plan, Teacher Partnership/separate Teacher workspace, MFA hoàn chỉnh, các Admin workflows còn lại và một lượt final demo/QA tích hợp vẫn còn mở. `docs/delivery/verification.md` và test scripts/UC docs là nguồn lệnh và bằng chứng theo slice.

## Tiếp quản qua GitHub — migration verification

- Base main `6830f277900c284c5d2427775622402dc45ba171`; last verified PR #54 head `bf1e1e05819d3c1dcc8d53b3b933a4362856f828`: 9/9 pull_request workflows success ([verify](https://github.com/lehs-dev/EStudyV3/actions/runs/47372250909)). Không coi CI baseline là full release acceptance.
- Không thấy WIP branch cho prototype Admin MFA local trong danh sách branches; #22 vẫn tại `638866637e65381e495a0f8f0e8568aee79fc960`. Giữ nguyên prototype local, không tạo implementation cạnh tranh.
- Migration debt: `20261202232314_AddContentBlocksAndExercises` backfill từ `content.Lessons.Instruction`, sau đó drop cột. Đây là nguyên nhân phù hợp với lỗi compile full-history idempotent script đã ghi nhận; không sửa historical migration. README làm rõ đường nâng cấp Development bằng EF CLI. `tests/uc03_upgrade.py` bổ sung kiểm tra exact migration history và lặp EF update trên populated database, giữ assertions cũ trước/sau. Existing verify/sql-http (upgrade) sẽ thực thi trên SQL Server thật.
- Trạng thái thay đổi mới: **Pending CI**; chưa tuyên bố fix full-history script, production deployment hoặc DB-T16 hoàn tất. Tiếp theo đọc exact-head CI/job upgrade, kiểm tra giải pháp script triển khai nếu cần, rồi reconcile governance/security. Không merge hoặc close PR/Issue khi gate chưa đủ.

- TP-01: Reconcile #21 source head `26e769298840f7f4fdbef613675412688a853447` (domain, unit tests, docs) vào candidate. Enforce 5 trường bắt buộc, giới hạn 160/2.000 và reject reason theo approved Teacher Partnership contract; giữ snapshot/terminal/reapply/revision/self-decision tests. Thêm boundary và negative cases. **Pending exact-head CI**. Không mở API/DB/provisioning hoặc activation/recovery; linked identities, current grants, single pending, unique link, replay và atomic provisioning/audit vẫn là TP-02/03 gates. Source #21 chưa close.

## TP-02 application submission / read / reapply

- Base `ae9184a2d16f3b44dabf4e20c2e33f4bc8c8132d` (owner reports 9/9 workflows, 463 xUnit, EF no drift, populated upgrade/repeat pass). Added SQL persistence, application/use cases, HTTP and Settings UI, dedicated Admin pending queue/detail. Migration `20261204164652_AddTeacherApplications` generated with EF CLI on [scaffold run](https://github.com/lehs-dev/EStudyV3/actions/runs/47379685537); scaffold build and EF drift pass; no hand-edited snapshot/designer. Added guarded Down. Temporary scaffold branch retained; no extra PR.
- Test fixture and actual API Chromium in existing verify matrix tp02. Exact integrated CI pending. Admin review read grant explicit Development-only; no new grants by registration or ordinary local seed, no runtime decisions due to MFA/linked identities; synthetic rejected fixture checks reapply only. Next: inspect integrated CI, then governance/MFA and atomic provisioning, or independent Daily Plan. Do not merge/close until required gates.

- TP-02 first integrated `9588a870fe6ffe1f4911d02dd8f9661c26cc9b11`: [verify push run](https://github.com/lehs-dev/EStudyV3/actions/runs/47381079524) backend 463 xUnit, Release 0 warnings/errors, EF no drift, frontend and fresh/populated repeated upgrade pass. [TP02 job](https://github.com/lehs-dev/EStudyV3/actions/runs/47381079524/job/145209051272) SQL/HTTP acceptance pass (concurrent replay, isolation, authorization, immutable reapply, audit rollback); Chromium failed on exact label of prefilled bio textarea after rejection fixture. Correct UI with separate explicit label/id association, preserve assertion. Reduce EF command verbosity in TP02 test harness only; no skip. Rerun exact head; no decision runtime opened.

- TP-02 verified exact head `5bf24c13077d946ca516570c4d2f4faf8833c1b6`: 9/9 PR workflows pass ([verify](https://github.com/lehs-dev/EStudyV3/actions/runs/47381615349)), 463 xUnit, build 0 errors/warnings, EF no drift, fresh/populated repeated upgrade; [TP02 SQL/HTTP and actual API Chromium 390/1280](https://github.com/lehs-dev/EStudyV3/actions/runs/47381603517/job/145210902705) pass after UI label fix. Runtime submission/read/reapply and scoped Admin read complete for this slice; decisions and provisioning remain blocked.

## UC-15 explicit check-in

- Independent approved fact on pinned StudyDay, no XP, time, daily goal or streak qualification from check-in. Learner Home button and POST with current actor, CSRF, expected account/date, per-Learner transaction lock; read-only GET remains non-mutating. EF CLI generated `20261204170136_AddStudyDayCheckIn` ([scaffold](https://github.com/lehs-dev/EStudyV3/actions/runs/47382329732)); guarded Down. Existing retention E2E-20 now tests SQL/HTTP rollback, concurrent replay, ownership, stale date, CSRF, pinned settings and actual Chromium 390/1280. Exact integrated CI pending. Daily Plan still needs approved estimates and fallback rules; no fake tasks or estimates.

- Regression on `b4384716733b29078a027c7fd711358bffd65a7e`: [UC07 PR log](https://github.com/lehs-dev/EStudyV3/actions/runs/47383354741/job/145217053579) shows all check-in acceptance passes, then the 13th registration in the same Grammar API process fails with HTTP 429 (12/IP/minute). Move unchanged check-in assertions into isolated `tests/uc15_check_in.py` (four real registrations) and separate database/API lifetime in UC07; original Grammar uses nine registrations. No production rate-limit change or sleeps. Exact-head CI pending.

## DP01–DP04 Daily Plan

- Owner approvals recorded in ADR-0005. Runtime candidate: pinned study-day plan and request receipts, v1 estimator, ordered source projections (Teacher assignment source absent pending TG-05), budget/skip and regeneration, scoped read-only GET and task launch, committed session/review/new-bank-item facts. PreviousRevision stored on new review logs; legacy provenance remains NULL, guarded Down. No planner XP or estimated active time. EF CLI migration generated in isolated scaffold and integrated. UI Home supports plan, regeneration, opaque task deep link, explicit start/enrollment, exact cycle review, vocabulary add and discovery. 
- Check-in regression fix on `b9fbd14e0fdbdbf1347b890d56fd74223a31130c`: 9/9 PR workflows passed; [UC07](https://github.com/lehs-dev/EStudyV3/actions/runs/47386051815). Daily Plan exact-head CI pending; E2E-16 SQL/HTTP and actual Chromium suite added, no production rate-limit changes. Authored duration metadata currently not present in content schemas; v1 rule used. No Teacher decision/provisioning gates opened.

- Daily Plan fixture correction: use `EStudyM0DemoDailyPlanCI` consistently with Development demo seed database guard, no runtime guard change. Seed diagnostics allowlist only; exact-head acceptance pending. Prior head `e192309ffae1ea63e0afc32f0e8d62ec1a727606`: verify 11/11, 470 xUnit, EF no drift; UC07 fails before Daily Plan assertions ([log](https://github.com/lehs-dev/EStudyV3/actions/runs/47388491529/job/145235183024)).

- Daily Plan review: split E2E-16 into its own matrix job within UC07 (no extra PR or shared registration process). Receipt replay returns the current read-through projection of the original plan ID without re-running mutation, even after regeneration. Batched pinned-target projections (128 tasks/chunk), due source bounded to maximum budget plus one overflow; other candidate sources still need bounded streaming/paging. Added E2E cases for replay after regeneration, empty state, partial resume, SRS next cycle, selection change and historical launch denial. No authored duration schema changes or fake assignment. Exact-head CI pending.

- Verified fixture correction `12b66adb48997da973c3f40c09ddfa71cdcb56b9`: [E2E-16 SQL/HTTP and Chromium 390/1280](https://github.com/lehs-dev/EStudyV3/actions/runs/47390658425/job/145242795892) pass. Batched projection and expanded invariants `f7315a28e3f9619edc613be16123d54d3c379037`: [Daily Plan matrix job](https://github.com/lehs-dev/EStudyV3/actions/runs/47391178774/job/145244662787) pass, verify push 11/11. Further bounded candidate paging and incremental selection, target-only deep-link projection, SQL unsupported schema fixture, equal due tie-break and coherent historical fixture added; rerun exact integrated head. No arbitrary source cut-off; stop only when remaining duration/1 budget cannot fit a later task. Authored duration metadata absent; assignment adapter remains absent pending TG-05.

- Daily Plan verified on `ce330a74c300ceadac0dc8323f6b0f4b380c4de1`: 9/9 PR workflows, [verify](https://github.com/lehs-dev/EStudyV3/actions/runs/47392022509), [expanded E2E-16 SQL/HTTP and actual Chromium 390/1280](https://github.com/lehs-dev/EStudyV3/actions/runs/47392012364/job/145247576457). Candidate paging, batched facts, unknown estimate and equal due tie-break covered. Receipt semantics: current projection of original pinned plan; old key cannot repeat mutation.

## E01/E03 Engagement

- First stable logical section grant +50 staged in existing completion transaction, all current lessons required; no Passed requirement, no retroactive grant. Same logical section across published versions must have identical logical membership and trusted provenance; ambiguous composition/legacy identity fails closed. Existing lesson/perfect grants preserved, update exact expectations only for newly approved section award. No auto reversal on takedown/suspension.
- Signed reversal uses a negative row in existing ledger, composite FK binds original owner/amount/earning period, unique original ID and actor/request key; audit and transaction. Leaderboard exclusion/reinstatement separate append-only state chain, filter before rank/paging; privacy unchanged. No permission or MFA bypass: internal store requires authority adapter inside transaction, no production adapter registration or route until governance gates. Test-only isolated SQL host exercises contract with fixture authority, not proof of production permission/MFA. Migration generated via EF CLI [scaffold](https://github.com/lehs-dev/EStudyV3/actions/runs/47393324247) and guarded Down. New SQL/HTTP/Chromium suite and domain assertions; integrated head CI pending.

- Section composition eligibility now holds the existing shared course-publication transaction lock before reading published membership; completion already uses that same lock for access checks. Lock order remains learner then publication. No new lock namespace. Exact-head regression required.

## Governance — catalogue isolation (Task 1, candidate)

- Baseline `894d7b16507cafb28a9b24926e88a652ea1ac6e0`: owner verified 476 xUnit, EF no drift, E2E-16, engagement and section XP; GitHub reports 9/9 completed successful PR workflows. Freeze Self-learning expansion.
- Application catalogue now separates known capability identifiers from the unchanged starter runtime allowlist. Role inventory displays catalogue metadata but role item claims and current actor grants still use the exact ordinal runtime allowlist. No seed, role, membership, schema, grantable scope or privileged mutation changes. New codes cannot activate dormant DB claims. New names not explicitly specified by the policy are candidate technical identifiers, not authorization decisions.
- SQL/HTTP UC-28 adds dormant catalogue claims to a test role and asserts they are visible only in catalogue, not the actor/role grants. Unit coverage adds exact membership, no runtime expansion and read-only inventory distinction. New-head CI pending; no local SDK or SQL/Chromium execution available in this session.
- Next: reconcile explicit grantable scope and capability names; implement shared governance transaction/lock, retaining existing learner → publication order and placing governance before either wherever current privileged authority is required. Do not acquire governance inside an existing learner/publication lock. No runtime write gate opened. MFA prototype not found in GitHub PR/branch search; #22 contains policy and baseline, not prototype.

- Governance lock foundation: `GovernanceSecurityTransaction` starts the sole outer SQL Server transaction with exclusive transaction-owned applock `EStudy:Governance:Security`. Engagement moderation now acquires governance before the existing learner lock, then invokes authority inside both. Learner-only `BeginAsync` keeps its existing resource and conflict handling. SQL acceptance adds cross-connection lock probe, rollback release, nested transaction denial and actual lock mode check at every fixture authority call. No production adapter/route is registered. Current publication/review and password/security mutation paths are not yet all enrolled in this boundary; current authority/epoch still pending. New-head CI pending.

- Current identity grant projection: `IdentityAccess.GetActorAsync` now reads user and account state without EF tracking and uses a single exact role-membership/claim projection from DB instead of tracked role lookups. Cookie validation reads account state without tracking. Legacy starter eligibility and runtime allowlist unchanged; active role-state filter and authorization epoch still pending. Isolated SQL fixture exercises rollback-only role membership, dormant claim and a deleted grant retained in the change tracker. New-head CI pending. No production mutation or Teacher login opened.

## GV01–GV08 — Governance owner decisions

- Baseline `5b62bd07175507fe0f49ccc895ffbc54583fa285`: GitHub 9/9 PR workflows successful; owner verified 500 xUnit, 11/11 verify jobs, EF no drift, governance lock/current grant projection and UC28 SQL/HTTP/Chromium. [verify](https://github.com/lehs-dev/EStudyV3/actions/runs/47399633356). No repeated Self-learning implementation.
- Owner approved GV01–GV08 05/12/2026; canonical authorization and rollout decision register reconciled. Catalogue 29 codes, existing runtime allowlist unchanged. Added exact protected capability policy, structural eligibility, explicit account scope, delegation policy and AccountState transitions with unit coverage. Registration, password reset and local bootstrap acquire shared governance transaction before security mutations; existing behavior/guard preserved. Role lifecycle/epoch persistence, current privileged content mutation boundary and MFA remain pending. No new runtime mutations; no schema change in this slice. New-head CI pending.
