# UC-10 — Học từ vựng (Draft, chưa nghiệm thu)

Base: `6830f277900c284c5d2427775622402dc45ba171`. [Phối hợp UC-11/12 #28](https://github.com/lehs-dev/EStudyV3/issues/28). Contract đang đề nghị, chưa có xác nhận của các phiên khác.

## Contract và phạm vi
- BR-030/031: `VocabularyEntry.Id` đại diện đúng một sense; natural key (LanguageCode, NormalizedTerm, SenseKey); không dùng spelling làm bank key. Bank unique (UserId, EntryId). Ownership từ Actor, không từ body; expectedAccountId chỉ là precondition chống stale tab. Dùng LearnerOnboarding. Add trùng trả row đã có, không reset due/stage/Rev; SQL unique index quyết định race, không nuốt lỗi khác.
- BR-032–035/P-05: dùng ReviewSchedule(0, server UTC now), lưu stage, due, added, policy version `srs.p05.v1`, revision, suspended, last reviewed. Chưa có ops.PolicyVersions: dùng code có version thay vì FK giả; cần thống nhất UC-11 trước merge. Recall là tự nhớ và hiện nghĩa, không rating, không XP, không đổi lịch; UC-11 sở hữu review/log.
- BR-036: chưa có Complete UC-08; không nối auto-add, không suy ra entry từ text. Sau này chỉ LessonVocabulary đã cấu hình trong snapshot, dedup cùng unique key.
- P-14: chưa có provider/license được duyệt hoặc bằng chứng quyền sử dụng âm thanh. Không import bất kỳ dữ liệu thật, không scrape, không seed. Fixture synthetic chỉ dùng test, không phải dữ liệu production. Source, license code, attribution bắt buộc; audio tùy chọn và yêu cầu source/license/attribution riêng, URL HTTPS; metadata không chứng minh quyền. Chỉ được nạp sau review evidence, asset immutable/ready và provider được duyệt. Chưa có media quarantine/import workflow; không mở endpoint ghi dictionary. Missing/failed audio fallback, không TTS tự phát. Retired entry không hiển thị nội dung trong kho.
- API dự kiến: GET /api/v1/vocabulary/entries?q=&page=, GET /api/v1/vocabulary/entries/{entryId}, GET /api/v1/vocabulary?page=, POST /api/v1/vocabulary/{entryId}/add {expectedAccountId}; same-origin cookie + CSRF, no-store. Page 50, prefix NFC+lowercase, stable ID tie-breaker. Bank DTO không nhận learner ID từ request. 404 missing/retired entry; 409 account changed; 403 onboarding/eligibility. Không thay UC-12 search contract đã duyệt (chưa có).

## Verification gate
- Unit: VocabularyTests và VocabularyUseCaseTests, nhiều senses, missing license/audio, UTC, repeat, race và scope. 
- Migration phải sinh bằng EF Core 10, không chỉnh file generated bằng tay. Kiểm fresh + populated upgrade, SQL unique/FK/check, concurrent HTTP add, browser recall và reload với đúng sense trước Ready.
- `dotnet restore EStudy.slnx`; `dotnet build EStudy.slnx -c Release --no-restore`; `dotnet test EStudy.slnx -c Release --no-build`; `dotnet ef migrations has-pending-model-changes ...` theo verify workflow; `npm ci && npm run build` ở client.
- Không đánh dấu FR-08/UC-10 complete khi chưa có migration, SQL và browser bằng chứng. SDK không có trong sandbox, không clone được GitHub qua shell. CI chưa được xác minh tại thời điểm tạo note. Main đã ghi lỗi UC-19 reorder và fixture cũ UC-03; không nới test để xanh.
