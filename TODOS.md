# MiniWMS — TODOS (Deferred / Future)

Items here are explicitly out of scope for the current build but worth picking up later.

---

## PWA + Offline Support
The backend is already idempotency-safe via `OperationId` — offline scans can be queued and replayed safely.
- Service worker + Workbox for scan page offline cache
- IndexedDB queue for offline scan operations
- Sync queue flush on reconnect
- Estimated: 2-3 additional days of work

## Supabase Row-Level Security (RLS)
Currently Phase 1 uses role-level guards (Next.js middleware + .NET JWT validation only).
Before any real production use:
- Enable RLS on all Supabase tables
- Workers should only receive Realtime events for their assigned warehouse/operations
- Define assignment model: worker↔warehouse, or worker↔pick_ticket

## Push Notifications
- Browser Push API for inventory alerts when the app is closed
- Requires service worker (dependency: PWA task above)

## Print-Optimized Picking Sheets
- PDF generation from pick tickets (react-pdf or WeasyPrint via .NET API)
- ZPL barcode label printing (Zebra printer integration)

## Sentry / Error Tracking
- Sentry for JavaScript error tracking (source maps + Vercel integration)
- LogRocket or FullStory for session replay

## Multi-Warehouse Tenant Switcher
- Currently single-warehouse UI
- Phase 5+: add `tenant_id` FK to all entities, add warehouse switcher in sidebar

## Email Notifications
- Low-stock alerts via email
- Requires Supabase Edge Functions + Resend/SendGrid

## i18n / Localization
- Spanish for warehouse worker app (common in US warehouse operations)

## User Management UI
- Currently: users created manually in Supabase dashboard
- Future: invite by email, assign role, deactivate from manager UI
