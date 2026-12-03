# Strategic & Tactical Domain Model

## Context map
Core: Content Authoring (upstream published snapshot) → Learning & Assessment → Knowledge Retention. Supporting: Catalog & Discovery reads publication; Engagement consumes valid learning events; Governance owns reports/review policy; Generic: Identity & Access, Media. Admin/Creator/Learner are actors/workspaces, not bounded contexts. One solution/DB, feature modules inside layers; no direct cross-context table mutation.

| Aggregate root (target) | Entity/VO | Commands / invariants |
|---|---|---|
| Course | CourseId, ownership | CreateVersion, AssignContributor; stable logical identity |
| CourseVersion | Section, Lesson, ContentBlock, Exercise; Title, Level | Add/reorder, Submit, Approve, Return, Publish; no self review/illegal edits |
| Publication | VersionId | Switch, Unpublish; one active version |
| Enrollment | UserId, CourseVersionId | Enroll, Withdraw, Complete; unique relation |
| LearningSession | Submission, Score, Accuracy, Settings | Start, Submit, Pause, Resume, Complete; no terminal mutation, idempotency |
| LearnerVocabulary | ReviewSchedule, RecallRating | RecordReview, Suspend; unique entry per learner |
| ExperienceAccount | XpTransaction, ExperiencePoints | Award, Reverse; ledger/source uniqueness |
| LearningStreak | StudyDay | RecordDay, Reset; timezone policy |
| Role | PermissionCode | Grant/Revoke with delegation invariants; last admin cross aggregate |
| ModerationReport | ReviewNote | Assign, Resolve, Dismiss; reason/audit |

Starter CourseVersion has stable CourseId GUID and Number=1, directly owns text Lesson; no separate Course entity/section/block tables yet. It uses explicit behavior/private setters/backing collection and root concurrency Revision. ReviewSchedule immutable VO/policy, no persistence. Identity framework handles account; future domain/application role rules wrap it. Domain event fact types not yet implemented; add only when consumer exists.

```mermaid
erDiagram
 USER ||--o{ USER_ROLE : has
 ROLE ||--o{ USER_ROLE : grants
 ROLE ||--o{ ROLE_PERMISSION : contains
 USER ||--o{ COURSE : creates
 COURSE ||--o{ COURSE_VERSION : versions
 COURSE_VERSION ||--o{ SECTION : contains
 SECTION ||--o{ LESSON : contains
 LESSON ||--o{ CONTENT_BLOCK : contains
 CONTENT_BLOCK ||--o| EXERCISE : defines
 COURSE_VERSION ||--o{ ENROLLMENT : pins
 USER ||--o{ ENROLLMENT : enrolls
 ENROLLMENT ||--o{ LEARNING_SESSION : starts
 LESSON ||--o{ LEARNING_SESSION : practices
 LEARNING_SESSION ||--o{ ANSWER_SUBMISSION : records
 EXERCISE ||--o{ ANSWER_SUBMISSION : answers
 USER ||--o{ LEARNER_VOCABULARY : owns
 VOCABULARY_ENTRY ||--o{ LEARNER_VOCABULARY : references
 LEARNER_VOCABULARY ||--o{ REVIEW_LOG : records
 USER ||--o{ XP_TRANSACTION : earns
 COURSE_VERSION ||--o{ REVIEW_REQUEST : undergoes
```

## Exercise engine (target)
Registry per type: authoring schema + public prompt projection + answer schema + deterministic evaluator + feedback + completion rule. Instruction block not scored. MCQ uses option IDs, fill-blank accepted answers, typing normalized text, word ordering sequence IDs; matching, writing, speaking, translation later. AI open answer asynchronous assessment state/rubric is future design only, deferred beyond M0–M7 (UC-16/P-12); deterministic grading does not depend on AI. Never expose hidden correct answers in GET learning payload. Score denominator required scored exercises; unscored instruction ignored; max=0 means no assessment (Passed nullable). Hint/reveal recorded and scoring policy versioned. Store content JSON schema version + relational keys, validate before publish; no executable creator scripts. Avoid mega Aggregate; if course large split lesson draft editing and validate publication snapshot atomically.
