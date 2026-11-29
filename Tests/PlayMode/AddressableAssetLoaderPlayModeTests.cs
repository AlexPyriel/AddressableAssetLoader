using System;
using System.Collections;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.TestTools;

namespace GDF.AddressableAssetLoader.Tests.PlayMode
{
    /// <summary>
    /// Loading on the real Addressables runtime. Runs only in the package test host, which provides the asset
    /// <c>GdfTestPayload</c> with sub-assets <c>SubA</c> and <c>SubB</c>.
    /// </summary>
    public sealed class AddressableAssetLoaderPlayModeTests
    {
        private const string MISSING_GUID = "0123456789abcdef0123456789abcdef";

        private CountingAssetLoader _loader;

        [SetUp]
        public void SetUp()
        {
            _loader = new CountingAssetLoader();
        }

        [TearDown]
        public void TearDown() => _loader.Dispose();

        [UnityTest]
        public IEnumerator FailedLoad_ReturnsNullAndDoesNotPoisonReference() => UniTask.ToCoroutine(async () =>
        {
            LogAssert.ignoreFailingMessages = true;
            AssetReference missing = new(MISSING_GUID);

            UnityEngine.Object first = null;
            Assert.DoesNotThrowAsync(async () => first = await _loader.LoadAssetAsync(missing), "The contract is null, not an exception.");
            Assert.IsNull(first);

            UnityEngine.Object second = null;
            Assert.DoesNotThrowAsync(async () => second = await _loader.LoadAssetAsync(missing));
            Assert.IsNull(second);
            Assert.AreEqual(2, _loader.LoadCount, "A failed load must allow a real retry.");
        });

        [UnityTest]
        public IEnumerator FailedLoad_RetryFromItsContinuation_StartsANewLoad() => UniTask.ToCoroutine(async () =>
        {
            LogAssert.ignoreFailingMessages = true;
            AssetReference missing = new(MISSING_GUID);
            for (int attempt = 0; attempt < 3; attempt++)
            {
                try
                {
                    await _loader.LoadAssetAsync(missing);
                }
                catch (Exception)
                {
                    // Counted below: every attempt must reach Addressables.
                }
            }

            Assert.AreEqual(3, _loader.LoadCount);
        });

        [UnityTest]
        public IEnumerator UnloadDuringLoad_ThenLoadAgain_ReturnsAsset() => UniTask.ToCoroutine(async () =>
        {
            LogAssert.ignoreFailingMessages = true;
            AssetReference payload = Payload(null);

            UniTask<UnityEngine.Object> first = _loader.LoadAssetAsync(payload);
            _loader.Unload(payload);
            UnityEngine.Object second = await _loader.LoadAssetAsync(payload);
            await first;

            Assert.IsNotNull(second);
        });

        [UnityTest]
        public IEnumerator SubAssetsOfOneAsset_AreDifferentObjects() => UniTask.ToCoroutine(async () =>
        {
            LogAssert.ignoreFailingMessages = true;
            UnityEngine.Object a = await _loader.LoadAssetAsync(Payload("SubA"));
            UnityEngine.Object b = await _loader.LoadAssetAsync(Payload("SubB"));

            Assert.AreEqual("SubA", a.name);
            Assert.AreEqual("SubB", b.name);
        });

        [UnityTest]
        public IEnumerator TwoOwners_OneUnload_KeepsAssetLoaded() => UniTask.ToCoroutine(async () =>
        {
            LogAssert.ignoreFailingMessages = true;
            AssetReference payload = Payload(null);
            await _loader.LoadAssetAsync(payload);
            await _loader.LoadAssetAsync(payload);

            _loader.Unload(payload);

            Assert.AreEqual(0, _loader.ReleaseCount, "The second owner still uses the asset.");
            _loader.Unload(payload);
            Assert.AreEqual(1, _loader.ReleaseCount);
        });

        [UnityTest]
        public IEnumerator AfterDispose_LoadDoesNothing() => UniTask.ToCoroutine(async () =>
        {
            LogAssert.ignoreFailingMessages = true;
            _loader.Dispose();

            UnityEngine.Object loaded = await _loader.LoadAssetAsync(Payload(null));

            Assert.IsNull(loaded);
            Assert.AreEqual(0, _loader.LoadCount, "A disposed loader must not start loads it can never release.");
        });

        private static AssetReference Payload(string subObject)
        {
#if UNITY_EDITOR
            string guid = UnityEditor.AssetDatabase.AssetPathToGUID("Assets/HostAssets/GdfTestPayload.asset");
            Assert.IsNotEmpty(guid, "Test host asset GdfTestPayload is missing.");
            AssetReference reference = new(guid);
            if (subObject != null)
                reference.SubObjectName = subObject;
            return reference;
#else
            throw new InvalidOperationException("These tests need the editor's AssetDatabase.");
#endif
        }
    }
}
