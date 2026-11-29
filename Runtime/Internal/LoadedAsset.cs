using UnityEngine.ResourceManagement.AsyncOperations;

namespace GDF.AddressableAssetLoader.Internal
{
    /// <summary>
    /// A cached asset handle and the number of callers that loaded it and have not unloaded it yet.
    /// </summary>
    internal sealed class LoadedAsset<TAsset>
        where TAsset : UnityEngine.Object
    {
        /// <summary>Creates the entry.</summary>
        /// <param name="handle">Handle that keeps the asset loaded.</param>
        /// <param name="owners">Callers that own the asset.</param>
        internal LoadedAsset(AsyncOperationHandle<TAsset> handle, int owners)
        {
            Handle = handle;
            Owners = owners;
        }

        /// <summary>Handle that keeps the asset loaded.</summary>
        internal AsyncOperationHandle<TAsset> Handle { get; }

        /// <summary>Callers that own the asset; the handle is released when it reaches zero.</summary>
        internal int Owners { get; set; }
    }
}
