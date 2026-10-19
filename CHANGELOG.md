# Changelog

## [1.0.0] - 2026-10-19

- Initial package release.
- `ComponentPool<T>`: hard total cap, null at cap, idempotent release, active bookkeeping, `ReleaseAll`, `Clear(bool)`, `Dispose`, `Prewarm`.
- `GameObjectPool`: GameObject adapter over `ComponentPool<Transform>`.
- EditMode tests for cap, reuse, double/foreign release, clear, release-all, prewarm.
