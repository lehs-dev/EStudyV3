# Workflows / Event Storming

## Content lifecycle
```mermaid
stateDiagram-v2
 [*] --> Draft
 Draft --> InReview: submit
 InReview --> ChangesRequested: request changes (reason)
 ChangesRequested --> InReview: resubmit
 InReview --> Approved: approve
 Approved --> Published: publish
 Published --> Archived: unpublish/archive
```
Published version không sửa; clone tạo Draft khác. Một active publication cho logical course; switch atomic; enrollment pin version. Starter chưa có archive/version branching hoặc section; trạng thái còn lại có code. Version revision thay đổi sau mutation; client gửi expected revision, DB concurrency token là authoritative. Return ghi reason, submit clear reason hiện tại; target lưu history riêng.

## Learning lifecycle
```mermaid
stateDiagram-v2
 [*] --> Active: start
 Active --> Paused: pause
 Paused --> Active: resume
 Active --> Completed: required done
 Active --> Abandoned: abandon
 Paused --> Abandoned: abandon
```
Completed không đồng nghĩa Passed. Submit sau terminal bị từ chối. Concurrent request cùng idempotency key trả kết quả cũ; unique constraint. Session snapshot cố định type/evaluator/scoring. Learner được học lại bằng session mới.

## Event storming table (target)
| Actor / command | Aggregate | Fact | Reaction/read model |
|---|---|---|---|
| Guest Register | Account | UserRegistered | Learner profile |
| Learner FinishOnboarding | LearningProfile | OnboardingCompleted | Daily plan |
| Creator CreateCourse | Course | CourseCreated | Studio list |
| Creator SubmitForReview | CourseVersion | ContentSubmitted | Admin queue |
| Admin RequestChanges | CourseVersion | ChangesRequested | Creator notice |
| Admin Approve | CourseVersion | ContentApproved | Ready to publish |
| Admin Publish | Publication | CoursePublished | Public catalog |
| Learner Enroll | Enrollment | LearnerEnrolled | Progress init |
| Learner SubmitAnswer | LearningSession | AnswerSubmitted | Feedback/attempt analytics |
| Learner CompleteLesson | LearningSession | LessonCompleted | Progress, XP, vocabulary, goal |
| Learner RateRecall | LearnerVocabulary | VocabularyReviewed | Review queue, due XP |
| Learner AchieveGoal | DailyActivity | DailyGoalReached | XP/streak |
| Admin GrantRole | RoleAssignment | RoleGranted | Audit/invalidate permission |
| Admin ResolveReport | ModerationReport | ReportResolved | Governance log |

## Transaction policy
Single SaveChanges for starter content. Target lesson completion: record session result, unique progress update, XP ledger, vocab upserts and required outbox in one transaction when in same DB; if asynchronous projection, mark pending and reconcile. Domain event facts after valid state transition; no external call inside transaction. Outbox only when durable external work needed; consumers idempotent, retry bounded, dead-letter. Starter uses state changes and direct catalog queries; event dispatcher/outbox not implemented yet. Admin role changes require same transaction audit and last-super-admin check.

## Edge cases
- Return missing reason: reject; no partial state. Self review: reject even with Admin permission. Stale revision: 409 refresh.
- Offline retry: reuse original key; payload mismatch 409. No duplicate XP. DB failure: do not show success.
- Timezone change: new study days only, maintain historical dates. SRS due UTC; rating not accepted from other account.
- Future AI integration only (UC-16 deferred beyond M0–M7): AI unavailable → retryable state, no false incorrect mark; quota charged per P-12 policy to be approved. Deterministic grading remains independent.
