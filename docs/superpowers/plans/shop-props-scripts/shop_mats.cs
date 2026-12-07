// Shop materials: Shop_Eraser / Shop_PencilWood / Shop_PencilBlue / Shop_PencilRed / Shop_PencilGreen
// (copies of Casino_ChipRed with a new _BaseColor, toon values kept)
// and Shop_DomeGlass (URP Lit, transparent). Existing assets only get their values refreshed.
// No Undo here (SetDirty + SaveAssets only).
var sb = new System.Text.StringBuilder();
foreach (var f in new string[] { "Assets/Art/Shops", "Assets/Art/Shops/Materials" })
  if (!AssetDatabase.IsValidFolder(f)) { var i = f.LastIndexOf('/'); AssetDatabase.CreateFolder(f.Substring(0, i), f.Substring(i + 1)); }
var src = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Casino/Materials/Casino_ChipRed.mat");
if (src == null) return "missing Casino_ChipRed";

ToonCopy("Shop_Eraser", src, new Color(0xE0 / 255f, 0x7A / 255f, 0x8A / 255f, 1f), sb);
ToonCopy("Shop_PencilWood", src, new Color(0xE8 / 255f, 0xC7 / 255f, 0x9A / 255f, 1f), sb);
// Pencil shaft colours (Task 10 of shop-machines): number = blue, special = red, face = green.
ToonCopy("Shop_PencilBlue", src, new Color(0x3C / 255f, 0x78 / 255f, 0xD8 / 255f, 1f), sb);
ToonCopy("Shop_PencilRed", src, new Color(0xD8 / 255f, 0x48 / 255f, 0x3C / 255f, 1f), sb);
ToonCopy("Shop_PencilGreen", src, new Color(0x3F / 255f, 0xA6 / 255f, 0x5A / 255f, 1f), sb);

string gp = "Assets/Art/Shops/Materials/Shop_DomeGlass.mat";
var glass = AssetDatabase.LoadAssetAtPath<Material>(gp);
if (glass == null) { glass = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(glass, gp); }
glass.SetFloat("_Surface", 1f); glass.SetFloat("_Blend", 0f);
glass.SetOverrideTag("RenderType", "Transparent");
glass.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
// URP-validated state: with _BlendModePreserveSpecular = 1 the saved asset uses premultiplied blending (SrcBlend One + _ALPHAPREMULTIPLY_ON).
bool preserveSpec = glass.HasProperty("_BlendModePreserveSpecular") && glass.GetFloat("_BlendModePreserveSpecular") > 0.5f;
glass.SetFloat("_SrcBlend", (float)(preserveSpec ? UnityEngine.Rendering.BlendMode.One : UnityEngine.Rendering.BlendMode.SrcAlpha));
if (preserveSpec) glass.EnableKeyword("_ALPHAPREMULTIPLY_ON"); else glass.DisableKeyword("_ALPHAPREMULTIPLY_ON");
glass.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
glass.SetFloat("_ZWrite", 0f);
glass.SetShaderPassEnabled("ShadowCaster", false);
glass.renderQueue = 3000;
var gc = new Color(1f, 0.95f, 0.9f, 0.22f);
glass.SetColor("_BaseColor", gc); glass.SetColor("_Color", gc);
glass.SetFloat("_Smoothness", 0.9f);
EditorUtility.SetDirty(glass);
sb.AppendLine(gp + "  " + glass.shader.name);
AssetDatabase.SaveAssets();
return sb.ToString();
}

static void ToonCopy(string name, Material src, Color baseCol, System.Text.StringBuilder sb) {
  string p = "Assets/Art/Shops/Materials/" + name + ".mat";
  var m = AssetDatabase.LoadAssetAtPath<Material>(p);
  if (m == null) { m = new Material(src); AssetDatabase.CreateAsset(m, p); }
  m.SetColor("_BaseColor", baseCol); if (m.HasProperty("_Color")) m.SetColor("_Color", baseCol);
  // outline tint follows the casino convention (~0.22 x base) so the pink/wood rims are not dark red
  if (m.HasProperty("_OutlineColor")) m.SetColor("_OutlineColor", new Color(baseCol.r * 0.22f, baseCol.g * 0.22f, baseCol.b * 0.22f, 1f));
  EditorUtility.SetDirty(m);
  sb.AppendLine(p + "  " + m.shader.name);
