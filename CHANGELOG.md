# Changelog

## [3.0.1] - 2026-11-30

Patch release: the 3.0.0 changelog section opens with its summary. No code changes.

### Changed

- The 3.0.0 section of this changelog starts with a one-line summary of that release.
- README install examples point to the patch tags.

## [3.0.0] - 2026-11-30

Breaking release: the namespace becomes `GDF.AddressableAssetLoader`; code that uses the package changes one `using`.

### Changed (breaking)

- Namespaces carry the `GDF.` prefix: `AddressableAssetLoader` → `GDF.AddressableAssetLoader` (with `.Internal`).
  Replace `using AddressableAssetLoader;` with `using GDF.AddressableAssetLoader;`. Assembly names do not change.

## [2.0.0] - 2026-11-29

`Unload` gives back one ownership instead of releasing the asset at once: code that loads an asset several times must
unload it as many times.

### Changed

- Each `LoadAssetAsync` takes one ownership and each `Unload` gives one back; the handle is released with the last.
- Assets are keyed by `AssetReference.RuntimeKey`.
- Loads go through `Addressables.LoadAssetAsync` with the runtime key instead of `AssetReference.LoadAssetAsync`.

### Fixed

- A failed load no longer leaves the `AssetReference` unusable.
- Sub-assets of one file are no longer returned for each other.
- One owner's `Unload` no longer releases an asset another owner still uses.
- `Unload` during a load releases the arriving asset; a load after it gets the asset.
- `LoadAssetAsync` after `Dispose` returns `null` and loads nothing.

## [1.0.2] - 2026-11-02

### Fixed

- Added missing `LICENSE.md.meta` so Unity no longer logs an "immutable folder has no meta" warning when the package is consumed as a UPM git dependency.

## [1.0.1] - 2026-11-01

### Changed

- Added `LICENSE.md` (MIT) to the package root.
- README now includes an `Assembly Definition Notes` section and a `License` footer section matching the sibling GDF packages.
- Removed stale empty `Interfaces/` and `Internal/` directories from the package root; the actual code lives under `Runtime/`.

## [1.0.0] - 2026-05-27

- Initial public release of the package.
- Added public abstract `AddressableAssetLoaderService<TAsset>` for typed Addressables asset loading.
- Added public abstract `AddressablePrefabsLoaderService<TView>` for loading prefab root components.
- Added in-flight request deduplication, cached handle reuse, explicit unload, and dispose cleanup.
- Added EditMode coverage for concurrent requests, caching, unloading, and prefab component resolution.
