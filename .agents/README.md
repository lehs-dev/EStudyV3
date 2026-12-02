# EStudy V3 agent kit

This repository preserves the original .NET 10 kit and extends it with project-specific guidance. Root AGENTS.md is authoritative for structure and workflow; docs/README.md indexes domain specifications. Skills are workflow/reference docs, not an executable agent runtime. Load relevant SKILL.md by path if host cannot auto-discover. CLAUDE.md imports root guidance for Claude Code.

Stack: ASP.NET Core 10/C#14, EF Core SQL Server, React/TypeScript/Vite. Review is Admin responsibility; permissions configurable via roles. Existing source is only the initial authoring slice; do not conflate docs target with completed code. See verification report and backlog before tasks.

Example prompt: `Implement UC-20 / FR-14. Read AGENTS.md, docs/business/rules.md, docs/business/use-cases.md, domain model and relevant skills. State acceptance criteria and affected invariants. Implement one type end-to-end with tests. Report actual checks and blockers.`

Maintain frontmatter name matching folder. Do not add libraries simply because a skill mentions them. Update ADRs/docs and tests when decisions change. Original order example remains a generic reusable reference, not EStudy domain policy.
