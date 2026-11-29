using Cysharp.Threading.Tasks;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace GDF.AddressableAssetLoader.Tests.PlayMode
{
    /// <summary>Real Addressables loading with counters on the two calls that touch the Addressables runtime.</summary>
    internal sealed class CountingAssetLoader : AddressableAssetLoaderService<UnityEngine.Object>
    {
        internal int LoadCount { get; private set; }

        internal int ReleaseCount { get; private set; }

        protected override UniTask<AsyncOperationHandle<UnityEngine.Object>> LoadAssetHandleAsync(AssetReference reference)
        {
            LoadCount++;
            return base.LoadAssetHandleAsync(reference);
        }

        protected override void ReleaseHandle(AsyncOperationHandle<UnityEngine.Object> handle)
        {
            if (handle.IsValid())
                ReleaseCount++;

            base.ReleaseHandle(handle);
        }
    }
}
