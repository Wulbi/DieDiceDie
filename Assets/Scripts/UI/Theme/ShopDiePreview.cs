using DieDiceDie.Dice;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace DieDiceDie.UI
{
    /// <summary>Live, visual-only catalog die rendered into a shop card's own texture.</summary>
    public sealed class ShopDiePreview : MonoBehaviour
    {
        const int TextureSize = 384;
        const int PreviewLayer = 31;
        static int nextStage;

        DieKind kind;
        bool configured;
        RawImage image;
        RenderTexture texture;
        Camera previewCamera;
        GameObject stage;
        Transform pivot;
        Scene previewScene;

        public static ShopDiePreview Attach(RectTransform host, DieKind kind)
        {
            var preview = host.GetComponent<ShopDiePreview>() ?? host.gameObject.AddComponent<ShopDiePreview>();
            preview.Release();
            preview.kind = kind;
            preview.configured = true;
            if (preview.isActiveAndEnabled)
                preview.Create();
            return preview;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStageIndex() => nextStage = 0;

        void OnEnable()
        {
            if (configured)
                Create();
        }

        void Update()
        {
            if (pivot != null)
                pivot.localRotation = Quaternion.Euler(0f, (Time.unscaledTime * 12f) % 360f, 0f);
        }

        void OnDisable() => Release();
        void OnDestroy() => Release();

        void Create()
        {
            if (!Application.isPlaying || stage != null)
                return;

            var catalog = DieKindCatalog.Load();
            Die source = catalog != null ? catalog.GetPrefab(kind) : null;
            if (source == null)
                return;

            if (image == null)
            {
                var display = new GameObject("Live Die", typeof(RectTransform), typeof(RawImage), typeof(AspectRatioFitter));
                display.transform.SetParent(transform, false);
                var fitter = display.GetComponent<AspectRatioFitter>();
                fitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
                fitter.aspectRatio = 1f;
                image = display.GetComponent<RawImage>();
                image.raycastTarget = false;
            }

            // Camera.scene restricts this camera to its own scene. Remote staging and a dedicated
            // culling layer also keep preview geometry/local lights away from the gameplay table.
            // UnloadSceneAsync may still own the previous scene when this same card is re-enabled.
            // Use a fresh serial for every allocation, including a same-frame close and reopen.
            int stageIndex = nextStage++;
            previewScene = SceneManager.CreateScene("Shop die preview " + GetInstanceID() + " " + stageIndex);
            stage = new GameObject("Shop Die Preview Stage");
            stage.SetActive(false);
            stage.hideFlags = HideFlags.DontSave;
            SceneManager.MoveGameObjectToScene(stage, previewScene);
            stage.transform.position = new Vector3(10000f + (stageIndex % 1024) * 20f, 10000f, 10000f);

            pivot = new GameObject("Die Turntable").transform;
            pivot.SetParent(stage.transform, false);
            CreateVisual(source, pivot);

            texture = new RenderTexture(TextureSize, TextureSize, 24, RenderTextureFormat.ARGB32)
            {
                name = "Shop live " + kind,
                hideFlags = HideFlags.DontSave,
                antiAliasing = 1,
                useMipMap = false,
                filterMode = FilterMode.Bilinear
            };
            texture.Create();
            image.texture = texture;

            var cameraObject = new GameObject("Die Preview Camera", typeof(Camera));
            cameraObject.transform.SetParent(stage.transform, false);
            previewCamera = cameraObject.GetComponent<Camera>();
            previewCamera.scene = previewScene;
            previewCamera.targetTexture = texture;
            previewCamera.cullingMask = 1 << PreviewLayer;
            previewCamera.clearFlags = CameraClearFlags.SolidColor;
            previewCamera.backgroundColor = Color.clear;
            previewCamera.orthographic = true;
            previewCamera.orthographicSize = 1.15f;
            previewCamera.aspect = 1f;
            previewCamera.nearClipPlane = 0.1f;
            previewCamera.farClipPlane = 8f;
            previewCamera.allowHDR = false;
            previewCamera.allowMSAA = false;
            previewCamera.useOcclusionCulling = false;
            cameraObject.transform.localPosition = new Vector3(4f, 3f, -5f).normalized * 4f;
            cameraObject.transform.LookAt(stage.transform.position);

            AddLight("Preview Key", new Vector3(-2f, 3f, -3f), 20f, new Color(1f, 0.92f, 0.82f));
            AddLight("Preview Fill", new Vector3(3f, 1f, 2f), 12f, new Color(0.77f, 0.84f, 1f));
            stage.SetActive(true);

            foreach (TMP_Text label in pivot.GetComponentsInChildren<TMP_Text>(true))
                label.ForceMeshUpdate(true);

            var renderers = pivot.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0)
                return;
            var bounds = new Bounds(pivot.position, Vector3.zero);
            foreach (Renderer renderer in renderers)
            {
                renderer.ResetBounds();
                bounds.Encapsulate(renderer.bounds);
            }
            foreach (Transform child in pivot)
                child.position -= bounds.center - pivot.position;
            pivot.localScale = Vector3.one / Mathf.Max(bounds.extents.magnitude, 0.001f);
        }

        // Keep only the serialized visual hierarchy. Removal is immediate while the clone is
        // inactive: a disabled Die would still receive Awake when activated and start gameplay setup.
        static GameObject CreateVisual(Die source, Transform inactiveParent)
        {
            var visual = Instantiate(source.gameObject, inactiveParent, false);
            visual.name = "Catalog Die Model";
            foreach (MonoBehaviour behaviour in visual.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (!(behaviour is TMP_Text) && !(behaviour is TMP_SubMesh))
                    DestroyImmediate(behaviour);
            }
            foreach (Component component in visual.GetComponentsInChildren<Component>(true))
            {
                if (component == null || component is Transform || component is Renderer
                    || component is MeshFilter || component is TMP_Text || component is TMP_SubMesh)
                    continue;
                DestroyImmediate(component);
            }
            foreach (Transform part in visual.GetComponentsInChildren<Transform>(true))
                part.gameObject.layer = PreviewLayer;
            foreach (Renderer renderer in visual.GetComponentsInChildren<Renderer>(true))
                renderer.enabled = true;
            visual.SetActive(true);
            return visual;
        }

        void AddLight(string name, Vector3 position, float intensity, Color color)
        {
            var lightObject = new GameObject(name, typeof(Light));
            lightObject.transform.SetParent(stage.transform, false);
            lightObject.transform.localPosition = position;
            var light = lightObject.GetComponent<Light>();
            light.type = LightType.Point;
            light.range = 10f;
            light.intensity = intensity;
            light.color = color;
            light.shadows = LightShadows.None;
            light.cullingMask = 1 << PreviewLayer;
        }

        void Release()
        {
            if (image != null)
                image.texture = null;
            if (previewCamera != null)
            {
                previewCamera.enabled = false;
                previewCamera.targetTexture = null;
            }
            previewCamera = null;
            pivot = null;
            if (texture != null)
            {
                texture.Release();
                DestroyOwned(texture);
                texture = null;
            }
            if (stage != null)
            {
                stage.SetActive(false);
                DestroyOwned(stage);
                stage = null;
            }
            if (Application.isPlaying && previewScene.IsValid() && previewScene.isLoaded)
                SceneManager.UnloadSceneAsync(previewScene);
            previewScene = default;
        }

        static void DestroyOwned(Object owned)
        {
            if (Application.isPlaying)
                Destroy(owned);
            else
                DestroyImmediate(owned);
        }
    }
}
