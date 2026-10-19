# Pooling

A small Unity component pool with a hard total cap, idempotent release, and explicit lifecycle.

## Install

- Add from url `https://github.com/Julianne-Natalie-Stingray/UnityEngine-Custom-Pooling.git`.
- No dependencies.

## Use

### ComponentPool<T>

```csharp
var pool = new ComponentPool<MyComponent>(prefab, root, maxTotal: 30);
MyComponent item = pool.Get(); // null when the cap is reached
pool.Release(item);
```

Optional `onGet` / `onReturn` callbacks let you activate or reset the instance.

### GameObjectPool

```csharp
var pool = new GameObjectPool(prefab, root, maxTotal: 20);
GameObject instance = pool.Get();
pool.Release(instance);
```

## Semantics

- `Get()` reuses an inactive instance or creates one; returns `null` at `MaxTotal`.
- `Release()` is idempotent. Null, destroyed, foreign, or double-released instances log a warning and are ignored.
- `ReleaseAll()` returns every active instance to inactive.
- `Clear(destroyActive: false)` destroys inactive instances; `true` also destroys active ones. Both run `onReturn` first.
- `Dispose()` equals `Clear(true)`.
- `Prewarm(n)` creates inactive instances without `onGet` / `onReturn`; clamped by `MaxTotal`.
- `MaxTotal <= 0` means unbounded.
- Never destroy a pooled instance externally; use `Release`, `Clear`, or `Dispose`.
- Destruction uses `Destroy` in play mode and `DestroyImmediate` in edit mode.

## Tests

EditMode tests in `Tests/` cover the cap, reuse, double/foreign release, clear, release-all, and prewarm.
