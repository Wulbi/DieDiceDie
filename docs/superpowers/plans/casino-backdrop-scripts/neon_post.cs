System.Func<float,float,float,Vector3> W = (x,y,z) => new Vector3(10.1f+28f*x, -22.01f+28f*y, 28f*z);
var sb = new System.Text.StringBuilder();
// neon text
var old = GameObject.Find("NS_Text"); if (old) UnityEngine.Object.DestroyImmediate(old);
var parent = GameObject.Find("NeonSign");
var go = new GameObject("NS_Text"); go.transform.SetParent(parent.transform, true);
go.transform.position = W(0, 2.98f, 9.9f); go.transform.rotation = Quaternion.identity; go.transform.localScale = Vector3.one * (1f/28f) * 28f / 28f;
var tmp = go.AddComponent<TMPro.TextMeshPro>();
tmp.text = "DIE  DICE  DIE"; tmp.fontSize = 34f; tmp.alignment = TMPro.TextAlignmentOptions.Center; tmp.characterSpacing = 8f; tmp.fontStyle = TMPro.FontStyles.Bold;
tmp.rectTransform.sizeDelta = new Vector2(4.0f*28f/ go.transform.lossyScale.x, 1.0f*28f/ go.transform.lossyScale.x);
// emissive-looking material copy
var baseMat = tmp.fontSharedMaterial;
string mp = "Assets/Art/Casino/Materials/Casino_NeonText.mat";
var nm = AssetDatabase.LoadAssetAtPath<Material>(mp);
if (nm == null) { nm = new Material(baseMat); AssetDatabase.CreateAsset(nm, mp); }
nm.SetColor("_FaceColor", new Color(4f,0.5f,0.9f,1f));
if (nm.HasProperty("_OutlineColor")) { nm.SetColor("_OutlineColor", new Color(1f,0.2f,0.4f,1f)); nm.SetFloat("_OutlineWidth", 0.12f); }
EditorUtility.SetDirty(nm);
tmp.fontSharedMaterial = nm;
sb.AppendLine("text lossy="+go.transform.lossyScale+" bounds="+tmp.bounds.size);
// post processing volume
string vp = "Assets/Art/Casino/Casino_PostFX.asset";
var prof = AssetDatabase.LoadAssetAtPath<UnityEngine.Rendering.VolumeProfile>(vp);
if (prof == null) { prof = ScriptableObject.CreateInstance<UnityEngine.Rendering.VolumeProfile>(); AssetDatabase.CreateAsset(prof, vp); }
UnityEngine.Rendering.Universal.Bloom bloom; if (!prof.TryGet(out bloom)) bloom = prof.Add<UnityEngine.Rendering.Universal.Bloom>(true);
bloom.active = true; bloom.threshold.Override(1.0f); bloom.intensity.Override(0.9f); bloom.scatter.Override(0.65f);
UnityEngine.Rendering.Universal.Tonemapping tm; if (!prof.TryGet(out tm)) tm = prof.Add<UnityEngine.Rendering.Universal.Tonemapping>(true);
tm.mode.Override(UnityEngine.Rendering.Universal.TonemappingMode.ACES);
UnityEngine.Rendering.Universal.Vignette vg; if (!prof.TryGet(out vg)) vg = prof.Add<UnityEngine.Rendering.Universal.Vignette>(true);
vg.intensity.Override(0.32f); vg.smoothness.Override(0.5f);
UnityEngine.Rendering.Universal.ColorAdjustments ca; if (!prof.TryGet(out ca)) ca = prof.Add<UnityEngine.Rendering.Universal.ColorAdjustments>(true);
ca.postExposure.Override(0.6f); ca.saturation.Override(8f); ca.contrast.Override(8f);
foreach (var c in prof.components) { EditorUtility.SetDirty(c); if (!AssetDatabase.IsSubAsset(c)) AssetDatabase.AddObjectToAsset(c, prof); }
EditorUtility.SetDirty(prof); AssetDatabase.SaveAssets();
var vOld = GameObject.Find("Casino_PostFX"); if (vOld) UnityEngine.Object.DestroyImmediate(vOld);
var vgo = new GameObject("Casino_PostFX"); var vol = vgo.AddComponent<UnityEngine.Rendering.Volume>(); vol.isGlobal = true; vol.sharedProfile = prof;
var cam = GameObject.Find("Presentation Camera").GetComponent<Camera>();
var acd = cam.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>(); if (acd == null) acd = cam.gameObject.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
acd.renderPostProcessing = true; cam.allowHDR = true;
UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(vgo.scene);
return sb.ToString();
