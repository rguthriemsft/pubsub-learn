# Orchestration Log: Kane – DevTunnel Scripts Update

**Timestamp:** 2026-03-12T06:02:00Z  
**Agent:** Kane (Infrastructure Engineer)  
**Mode:** background  
**Status:** Spawned  

## Manifest

Update devtunnel-start.sh, devtunnel-subscribe.sh, devtunnel-teardown.sh, and docs/demo-script.md to reflect lessons learned about ephemeral tunnels being more reliable than pre-created tunnels for Azure Event Grid webhook delivery.

## Context

Previous approach used pre-created tunnels, which showed reliability issues in production-like deployments. Ephemeral tunnel creation per-session provides:
- Better tunnel isolation
- Reduced stale connection issues
- More predictable webhook URL delivery
- Simpler cleanup

## Scope

- **Files to Update:**
  - `devtunnel-start.sh` — ephemeral tunnel creation logic
  - `devtunnel-subscribe.sh` — subscription logic with new URL handling
  - `devtunnel-teardown.sh` — cleanup for ephemeral tunnels
  - `docs/demo-script.md` — documentation reflecting new approach

- **Domain:** Infrastructure / DevTunnel management
- **Integration Points:** Demo script, webhook delivery (Event Grid)

## Success Criteria

- [ ] Scripts use ephemeral tunnel creation
- [ ] Documentation reflects new approach
- [ ] Demo script updated with new workflow
- [ ] Changes reviewed before merge
