---
updated_at: 2026-03-11T00:00:00Z
focus_area: Post-retro — implementing process improvements and smoke testing infrastructure
active_issues: []
---

# What We're Focused On

**6 implementation waves completed. Post-demo retro decisions now in effect:**
- Integration validation gated: smoke tests required before demo-ready
- Kane now owns Aspire configuration, database migrations, CI test pipeline, observability
- SQL scripts locked in for schema management (revisit if changes exceed 2/week)
- Demo script synchronization enforced (Parker validates)
- Smoke test (`scripts/smoke-test.sh`) is hard gate for all demos
