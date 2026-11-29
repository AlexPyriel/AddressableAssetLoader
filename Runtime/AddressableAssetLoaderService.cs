using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace GDF.AddressableAssetLoader
{
    /// <summary>
    /// Shared base service for loading Addressables assets of a specific Unity object type.
    /// </summary>
    /// <remarks>
    /// Each <see cref="LoadAssetAsync"/> call takes one ownership of the asset and each <see cref="Unload"/> gives one
    /// back; the Addressables handle is released when the last owner unloads. Assets are keyed by
    /// <see cref="AssetReference.RuntimeKey"/>, so sub-assets of one file (sprites of an atlas) are separate entries.
    /// Call from the main thread.
    /// </remarks>
    public abstract class AddressableAssetLoaderService<TAsset> : IDisposable
        where TAsset : UnityEngine.Object
    {
        private readonly Dictionary<string, Internal.LoadedAsset<TAsset>> _loadedAssets = new();
        private readonly Dictionary<string, Internal.InFlightLoad<TAsset>> _loadTasks = new();
        private bool _disposed;

        /// <summary>
        /// Loads the asset referenced by the provided addressable reference.
        /// </summary>
        /// <param name="reference">Addressable reference that points to the requested asset.</param>
        /// <returns>The loaded asset instance, or <see langword="null"/> when loading cannot start or fails.</returns>
        public async UniTask<TAsset> LoadAssetAsync(AssetReference reference)
        {
            if (_disposed)
                return null;

            if (!TryGetReferenceKey(reference, out string key))
            {
                Debug.LogError($"[{GetType().Name}] Invalid {nameof(AssetReference)} supplied for {typeof(TAsset).Name}.");
                return null;
            }

            if (_loadedAssets.TryGetValue(key, out Internal.LoadedAsset<TAsset> loaded))
            {
                if (loaded.Handle.IsValid() && loaded.Handle.Status == AsyncOperationStatus.Succeeded)
                {
                    loaded.Owners++;
                    return loaded.Handle.Result;
                }

                _loadedAssets.Remove(key);
                ReleaseHandle(loaded.Handle);
            }

            if (_loadTasks.TryGetValue(key, out Internal.InFlightLoad<TAsset> inFlightLoad))
            {
                inFlightLoad.Owners++;
                return await inFlightLoad.CompletionSource.Task;
            }

            // Count the owner before starting: a load that completes synchronously checks the owners at once.
            inFlightLoad = new Internal.InFlightLoad<TAsset> { Owners = 1 };
            _loadTasks[key] = inFlightLoad;
            LoadAssetInternalAsync(reference, key, inFlightLoad).Forget();
            return await inFlightLoad.CompletionSource.Task;
        }

        /// <summary>
        /// Gives back one ownership of the asset for the provided reference. The asset is released when the last
        /// owner unloads it, including while it is still loading.
        /// </summary>
        /// <param name="reference">Addressable reference used as the cache key.</param>
        public void Unload(AssetReference reference)
        {
            if (!TryGetReferenceKey(reference, out string key))
                return;

            if (_loadedAssets.TryGetValue(key, out Internal.LoadedAsset<TAsset> loaded))
            {
                loaded.Owners--;
                if (loaded.Owners > 0)
                    return;

                _loadedAssets.Remove(key);
                ReleaseHandle(loaded.Handle);
                return;
            }

            if (_loadTasks.TryGetValue(key, out Internal.InFlightLoad<TAsset> inFlightLoad) && inFlightLoad.Owners > 0)
                inFlightLoad.Owners--;
        }

        /// <summary>
        /// Releases all cached handles; loads still in flight release their handle when they finish.
        /// </summary>
        public void Dispose()
        {
            if (_disposed)
                return;

            _disposed = true;
            foreach (Internal.LoadedAsset<TAsset> loaded in _loadedAssets.Values)
                ReleaseHandle(loaded.Handle);

            foreach (Internal.InFlightLoad<TAsset> inFlightLoad in _loadTasks.Values)
                inFlightLoad.Owners = 0;

            _loadedAssets.Clear();
        }

        /// <summary>
        /// Performs the low-level Addressables load operation for the requested reference.
        /// </summary>
        /// <param name="reference">Reference to load.</param>
        /// <returns>The finished handle; a failed handle is returned, not thrown.</returns>
        protected virtual async UniTask<AsyncOperationHandle<TAsset>> LoadAssetHandleAsync(AssetReference reference)
        {
            // Loading through the key, not the AssetReference itself: an AssetReference allows one operation at a
            // time and stays unusable after a failed or abandoned load.
            AsyncOperationHandle<TAsset> handle = Addressables.LoadAssetAsync<TAsset>(reference.RuntimeKey);
            await handle.ToUniTask().SuppressCancellationThrow();
            return handle;
        }

        /// <summary>
        /// Releases a previously loaded Addressables handle.
        /// </summary>
        /// <param name="handle">Handle to release.</param>
        protected virtual void ReleaseHandle(AsyncOperationHandle<TAsset> handle)
        {
            if (handle.IsValid())
                Addressables.Release(handle);
        }

        private async UniTaskVoid LoadAssetInternalAsync(
            AssetReference reference,
            string key,
            Internal.InFlightLoad<TAsset> inFlightLoad)
        {
            AsyncOperationHandle<TAsset> handle = default;
            TAsset result = null;
            try
            {
                handle = await LoadAssetHandleAsync(reference);
            }
            catch (Exception exception)
            {
                Debug.LogError($"[{GetType().Name}] Exception while loading {typeof(TAsset).Name} for reference '{key}':\n{exception}");
            }

            // Leave the in-flight table before completing: a caller that retries from the continuation must start anew.
            _loadTasks.Remove(key);

            if (!handle.IsValid() || handle.Status != AsyncOperationStatus.Succeeded)
            {
                Debug.LogError($"[{GetType().Name}] Failed to load {typeof(TAsset).Name} for reference '{key}'.");
                ReleaseHandle(handle);
            }
            else if (_disposed || inFlightLoad.Owners <= 0)
            {
                ReleaseHandle(handle);
            }
            else
            {
                _loadedAssets[key] = new Internal.LoadedAsset<TAsset>(handle, inFlightLoad.Owners);
                result = handle.Result;
            }

            inFlightLoad.CompletionSource.TrySetResult(result);
        }

        private static bool TryGetReferenceKey(AssetReference reference, out string key)
        {
            key = null;
            if (reference == null || string.IsNullOrWhiteSpace(reference.AssetGUID))
                return false;

            // RuntimeKey is "guid[subObject]" for sub-assets, so two sprites of one atlas stay apart.
            key = reference.RuntimeKey.ToString();
            return true;
        }
    }
}
