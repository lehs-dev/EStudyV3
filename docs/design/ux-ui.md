# UX/UI & assets — EStudy

## Visual direction
Friendly study notebook, soft paper background, restrained pastel module accents, clean and modern typography. Original EStudy brand, not AIO logo or mascot. Creator/Admin prioritize productivity and density over decoration. Initial React uses CSS tokens conceptually; full component library planned.

| Token | Proposed value / use |
|---|---|
| canvas | #F5F3EA warm paper |
| surface | #FFFDF8 card |
| ink | #263730 body |
| primary | #315E50 actions, white text |
| border | #D9D6CA subtle lines |
| typing | #D4E5F1 |
| vocab | #E5DAF3 |
| grammar | #F2D9C9 |
| success / error | #245640 / #902D25 text with light background + icon/text |
| radius | 8 controls / 16 cards / 20 hero |
| spacing | 4, 8, 12, 16, 24, 32, 40 |
| typography | system sans fallback supporting Vietnamese and IPA; headings 24–40, body 16, caption 12–14 |

Contrast verify with real colors, do not rely on color alone. Keyboard focus visible, no autoplay sound without preference, reduced motion, accessible labels, no placeholder-only forms, mobile stacking, text resizing. Focus Mode hides navigation but retains exit, save, progress, settings.

## Information architecture (target routes)
Guest: `/`, `/catalog`, `/courses/:id`, `/login`, `/register`. Learner: `/learn`, `/learn/onboarding`, `/learn/courses`, `/learn/session/:id`, `/learn/vocabulary`, `/learn/review`, `/learn/progress`, `/learn/settings`. Creator: `/studio`, `/studio/courses`, `/studio/courses/:id/editor`, `/studio/preview/:id`, `/studio/analytics`. Admin: `/admin`, `/admin/content/review`, `/admin/users`, `/admin/roles`, `/admin/reports`, `/admin/audit`, `/admin/settings`. Starter uses state-based workspace switch in single page, not full routes.

## Key screen specifications
| Screen | Layout | States / action |
|---|---|---|
| Onboarding | Stepper 6 steps, progress and back/skip where optional | CEFR, goal, accent, daily time, consent, summary |
| Learner dashboard | Sidebar + today plan, continue, due review, progress | New/returning, empty, loading, error, offline |
| Catalog | Search, filters level/topic, cards | Preview, enroll, no results, unpublished removed |
| Focus session | Header progress/exit/settings; center prompt; answer; feedback footer | Active, wrong/correct, hint, paused, completed, connection loss |
| SRS | Card prompt, reveal, rating buttons, due count | No due, rating pending, error, done |
| Studio | Left course tree, center block editor, right properties; sticky save/preview/submit | Draft, invalid fields, dirty state, read-only InReview, stale 409 |
| Admin review | Filter status, list, content preview, review note, approve/return/publish | Permission-gated controls; required reason; conflict refresh |
| Roles | Table, permission checklist, grantable scope, assignment history | Confirm privilege edits; last admin warning; audit |

### Wireframes (text)
Learner: `[sidebar] [today goal / streak] [continue lesson] [due review] [catalog cards]`.
Focus: `[exit | lesson | progress | settings] [prompt / audio] [answer] [feedback / next]`.
Studio: `[tree] [editable ordered blocks] [properties] [preview / submit]`.
Admin: `[nav] [filters / queue] [selected snapshot] [reason / decision]`.

## Assets inventory
Original logo/wordmark/favicon SVG; original mascot and module/topic illustration optional SVG/WebP; icon set consistent license; backgrounds CSS/paper texture; pronunciation audio MP3/Opus per accent and source; video captions WebVTT; gamification icons; sound effects optional/mute. Record license/author/checksum/source per media. No AIO assets copied; starter no external artwork, uses text and CSS. Media uploader target checks MIME/bytes/quarantine; no executable HTML, safe rich text sanitizer.

### UC-01/02 Auth Modal

Đăng nhập/Đăng ký dùng chung native dialog (overlay catalog/workspace), tab switch, X/Escape, focus trap và focus restore, responsive đến 320px, modal scroll khi thiếu chiều cao. Khi mở trong catalog không reset filter/preview; login refresh actor. Forgot Password và Resend Confirmation là mode trong cùng modal. Direct /login, /register, /forgot-password, /resend-confirmation mở modal trên workspace; /confirm-email và /reset-password là standalone route từ email, token đọc từ fragment rồi xóa khỏi URL, không persistent storage. Password visibility, password rule feedback, Remember Me default off, status/error accessible. Không fake Google/Apple/Turnstile/legal links; không copy AIO branding/assets.

UC-02 review: Login pending thuộc Workspace; X/Escape vẫn đóng modal, thông báo pending bên ngoài, mở lại hoặc chuyển tab không cho submit thêm đến khi login và /auth/me hoàn tất. Không coi đóng modal là cancel login. Logout 401 chuyển về Guest như 204; xóa dữ liệu riêng tư cũ và quyền, không cho response GET cũ khôi phục chúng. Lỗi logout khác vẫn giữ session và báo lỗi.

### UC-03 mandatory onboarding

Six steps CEFR, goal, accent, minutes/timezone, privacy, review. Không bỏ qua yêu cầu hoàn tất trước khi ghi danh/học; vẫn được rời wizard để khám phá catalog/preview hoặc logout. CEFR no preselection; “Tôi chưa biết trình độ của mình” explains future Placement Test. Preset/custom goal, 15 min default, browser timezone editable, normalize alias bằng Intl; không ánh xạ duy nhất thì yêu cầu chọn, không tự fallback, no accent preference default, ShowName default + alias. Settings edits same fields. No localStorage; account/revision mismatch prompts reload; clear on logout/401 and ignore late profile responses. Guest và Learner chưa onboarding vẫn xem catalog/preview; click Đăng ký học mở wizard, sau khi lưu phải click ghi danh lại. Options 401 xóa session, lỗi khác cho retry; legacy management preserved.
