# GDF Addressable Asset Loader

Reusable Addressables-backed base services for typed asset and prefab loading in Unity.

Package name: `com.gdf.addressable-asset-loader`
Assembly name: `GDF.AddressableAssetLoader`

## Features

- Public abstract `AddressableAssetLoaderService<TAsset>` base service for any `UnityEngine.Object` asset type.
- Public abstract `AddressablePrefabsLoaderService<TView>` base service for prefab-root component loading.
- Deduplicates parallel requests for the same addressable reference.
- Caches successful load handles for repeated lookups.
- Counts owners: each `LoadAssetAsync` takes one, each `Unload(...)` gives one back, and the handle is released when
  the last owner unloads, also while the asset is still loading.
- Keys assets by `AssetReference.RuntimeKey`, so sub-assets of one file (sprites of an atlas) stay apart.
- A failed load returns `null`, releases its handle and leaves the reference usable; the next call loads again.
- Releases all cached handles on `Dispose()`; later loads return `null`.

## Requirements

- Unity `6000.0+`
- `com.unity.addressables` `2.8.1+`
- `com.cysharp.unitask`

## Installation (UPM via Git)

Add the package and its git-hosted dependencies to `Packages/manifest.json`. Package Manager reads only version
numbers from a package's own `dependencies`, so it cannot fetch git-hosted ones by itself; skip lines the project
already has:

```json
"com.gdf.addressable-asset-loader": "https://github.com/AlexPyriel/AddressableAssetLoader.git#v3.0.0",
"com.cysharp.unitask": "https://github.com/Cysharp/UniTask.git?path=src/UniTask/Assets/Plugins/UniTask#2.5.11"
```

For development tracking (not recommended for production), use `#main` instead of a tag.

You can also install it from Unity Package Manager:

- `Window -> Package Manager -> + -> Add package from git URL...`
- `https://github.com/AlexPyriel/AddressableAssetLoader.git#v3.0.0`

## Usage

Create thin concrete loaders for the asset types your project needs.

```csharp
using GDF.AddressableAssetLoader;
using UnityEngine;

public sealed class AddressableAudioClipLoaderService : AddressableAssetLoaderService<AudioClip>
{
}

public sealed class AddressableGunLoaderService : AddressablePrefabsLoaderService<GunView>
{
}
```

These concrete services can be registered directly in your DI container.

```csharp
builder.Register<AddressableAudioClipLoaderService>(Lifetime.Singleton);
builder.Register<AddressableGunLoaderService>(Lifetime.Singleton);
```

`AddressableAssetLoaderService<TAsset>` is intended for raw addressable assets such as `AudioClip`, `Sprite`, `Material`, `ScriptableObject`, or `GameObject`.

`AddressablePrefabsLoaderService<TView>` is intended for addressable prefabs where callers want a required root component instead of the raw `GameObject`.

Pair every load with one unload. Two features that load the same asset each call `Unload` when done; the asset stays
loaded until both have. Call the services from the main thread.

## Assembly Definition Notes

`GDF.AddressableAssetLoader` is a dedicated runtime assembly. Concrete loader subclasses live in
the consuming project; the package exposes only the abstract bases so the DI graph stays strict
about which asset types are available.

## Tests

EditMode tests cover concurrent request deduplication, cached handle reuse, explicit unload, prefab component resolution, and invalid prefab cleanup.
Play Mode tests load real Addressables content (failed loads, atlas sub-assets, shared owners, unload during load,
loads after `Dispose`) and compile only with the `GDF_PACKAGE_TEST_HOST` scripting define, in a dedicated test project
that provides that content.

## License

MIT. See `LICENSE.md`.
