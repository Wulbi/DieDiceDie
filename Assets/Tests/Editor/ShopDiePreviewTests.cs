using System.Reflection;
using DieDiceDie.Dice;
using DieDiceDie.UI;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DieDiceDie.Tests
{
    public sealed class ShopDiePreviewTests
    {
        const BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;

        [TestCase(DieKind.D4)]
        [TestCase(DieKind.D6)]
        [TestCase(DieKind.D8)]
        [TestCase(DieKind.D10)]
        [TestCase(DieKind.D12)]
        [TestCase(DieKind.D20)]
        public void PreviewCopiesCatalogVisualsWithoutGameplayComponents(DieKind kind)
        {
            Die source = DieKindCatalog.Load().GetPrefab(kind);
            var holder = new GameObject("Inactive Preview Test Holder");
            holder.SetActive(false);
            try
            {
                var method = typeof(ShopDiePreview).GetMethod("CreateVisual", BindingFlags.Static | BindingFlags.NonPublic);
                var visual = (GameObject)method.Invoke(null, new object[] { source, holder.transform });

                Assert.That(visual.activeInHierarchy, Is.False, "The clone must remain inactive until scripts are stripped.");
                Assert.That(visual.GetComponentsInChildren<Die>(true), Is.Empty);
                Assert.That(visual.GetComponentsInChildren<Rigidbody>(true), Is.Empty);
                Assert.That(visual.GetComponentsInChildren<Collider>(true), Is.Empty);
                Assert.That(visual.GetComponentsInChildren<TMP_Text>(true).Length,
                    Is.EqualTo(source.GetComponentsInChildren<TMP_Text>(true).Length));

                Renderer[] originals = source.GetComponentsInChildren<Renderer>(true);
                Renderer[] copies = visual.GetComponentsInChildren<Renderer>(true);
                Assert.That(copies.Length, Is.EqualTo(originals.Length));
                Assert.That(copies.Length, Is.GreaterThan(0));
                for (int i = 0; i < copies.Length; i++)
                {
                    Assert.That(copies[i].sharedMaterials, Is.EqualTo(originals[i].sharedMaterials));
                    Assert.That(copies[i].enabled, Is.True);
                }
                foreach (MonoBehaviour behaviour in visual.GetComponentsInChildren<MonoBehaviour>(true))
                    Assert.That(behaviour is TMP_Text || behaviour is TMP_SubMesh, Is.True, behaviour.GetType().Name);

                Assert.That(source.GetComponent<Die>(), Is.Not.Null, "The catalog prefab must be untouched.");
                Assert.That(source.GetComponent<Rigidbody>(), Is.Not.Null);
                Assert.That(source.GetComponent<Collider>(), Is.Not.Null);
            }
            finally
            {
                Object.DestroyImmediate(holder);
            }
        }

        [Test]
        public void DisablingPreviewClearsTextureReferencesAndDestroysOwnedResources()
        {
            var host = new GameObject("Preview Resource Test", typeof(RectTransform));
            host.SetActive(false);
            var stage = new GameObject("Test Preview Stage");
            stage.SetActive(false);
            var texture = new RenderTexture(16, 16, 16, RenderTextureFormat.ARGB32);
            texture.Create();
            try
            {
                var preview = ShopDiePreview.Attach((RectTransform)host.transform, DieKind.D6);
                var image = host.AddComponent<RawImage>();
                image.texture = texture;
                var camera = stage.AddComponent<Camera>();
                camera.targetTexture = texture;
                SetField(preview, "image", image);
                SetField(preview, "texture", texture);
                SetField(preview, "previewCamera", camera);
                SetField(preview, "stage", stage);

                var onDisable = typeof(ShopDiePreview).GetMethod("OnDisable", PrivateInstance);
                onDisable.Invoke(preview, null);

                Assert.That(image.texture, Is.Null);
                Assert.That(texture == null, Is.True, "The owned native RenderTexture must be destroyed.");
                Assert.That(stage == null, Is.True);
                onDisable.Invoke(preview, null); // Disable then destroy must remain safe.
            }
            finally
            {
                Object.DestroyImmediate(host);
                if (texture != null) Object.DestroyImmediate(texture);
                if (stage != null) Object.DestroyImmediate(stage);
            }
        }

        [UnityEngine.TestTools.UnityTest]
        public System.Collections.IEnumerator SameFrameReactivationDoesNotReuseAnUnloadingScene()
        {
            yield return new UnityEngine.TestTools.EnterPlayMode();
            var host = new GameObject("Preview Reactivation Test", typeof(RectTransform));
            try
            {
                var preview = ShopDiePreview.Attach((RectTransform)host.transform, DieKind.D6);
                SceneNamesMustDiffer(preview, host);
            }
            finally
            {
                host.SetActive(false);
                Object.Destroy(host);
            }
            yield return null;
            yield return null;
            foreach (Camera camera in Object.FindObjectsByType<Camera>(FindObjectsSortMode.None))
                Assert.That(camera.name, Is.Not.EqualTo("Die Preview Camera"), "No preview camera may survive its host.");
        }

        static void SceneNamesMustDiffer(ShopDiePreview preview, GameObject host)
        {
            string previous = ((UnityEngine.SceneManagement.Scene)typeof(ShopDiePreview)
                .GetField("previewScene", PrivateInstance).GetValue(preview)).name;
            for (int i = 0; i < 3; i++)
            {
                host.SetActive(false);
                host.SetActive(true);
                var scene = (UnityEngine.SceneManagement.Scene)typeof(ShopDiePreview)
                    .GetField("previewScene", PrivateInstance).GetValue(preview);
                Assert.That(scene.IsValid() && scene.isLoaded, Is.True);
                Assert.That(scene.name, Is.Not.EqualTo(previous));
                previous = scene.name;
            }
        }

        [UnityEngine.TestTools.UnityTearDown]
        public System.Collections.IEnumerator ReturnToEditMode()
        {
            if (Application.isPlaying)
                yield return new UnityEngine.TestTools.ExitPlayMode();
        }

        static void SetField(ShopDiePreview preview, string name, object value)
        {
            typeof(ShopDiePreview).GetField(name, PrivateInstance).SetValue(preview, value);
        }
    }
}
