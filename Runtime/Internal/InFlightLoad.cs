using Cysharp.Threading.Tasks;

namespace GDF.AddressableAssetLoader.Internal
{
    /// <summary>
    /// Stores the shared completion state for a single in-flight asset load.
    /// </summary>
    internal sealed class InFlightLoad<TAsset>
        where TAsset : UnityEngine.Object
    {
        /// <summary>
        /// Gets the completion source shared by all callers awaiting the same in-flight load.
        /// </summary>
        internal UniTaskCompletionSource<TAsset> CompletionSource { get; } = new();

        /// <summary>
        /// Gets or sets how many callers own the asset once it arrives. An unload during the load lowers it;
        /// at zero the arriving handle is released instead of cached.
        /// </summary>
        internal int Owners { get; set; }
    }
}
