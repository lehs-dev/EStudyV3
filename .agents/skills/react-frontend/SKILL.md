---
name: react-frontend
description: Implement React TypeScript Vite workspaces, API calls, forms, responsive layout and accessibility for EStudy.
---
# React frontend
- Read `docs/design/ux-ui.md`, API contract, relevant UC and AC. Preserve workspace and feature boundaries; move from current state switch to route-based architecture when justified. Do not add packages without decision.
- `client/src/shared/api.ts` is current HTTP adapter; same-origin `/api/v1`, credentials, obtain fresh CSRF token for POST, no token storage. Treat 401, 403, 409, 429 and offline separately; stale revision refreshes data, not blind overwrite.
- Frontend permission checks only hide/disclose controls; backend owns actual authorization. Do not send trusted actor/owner, hidden correct answers, score or XP from client as authority.
- Use typed DTO, accessible native controls, labels, focus, responsive, loading/empty/error/success states, clear destructive confirmations. Do not fake data when API fails. Avoid leaking stale data across logout/role or workspace change; cancel stale fetches as needed.
- Focus Mode retains exit, keyboard and settings; no distracting animation or forced sound. Match original EStudy design direction, no copied AIO assets. Creator/Admin prioritize workflow density.
- Verify `npm install` (first time, commit generated lock), `npm run typecheck`, `npm run build`; use `npm ci` after lock. Add E2E tests when flow exists; no claim browser tested without evidence.
