// Convert the gameplay dice materials in Assets/Prefab (EmptyDice / BlackEmptyDice / D8Dice) to DieDiceDie/Toon.
// Same look as the Dice_* materials: spec 0.22, warm rim, 2px outline. No Undo (Undo.RecordObject lost the change last time).
var toon = Shader.Find("DieDiceDie/Toon");
if (toon == null) return "toon shader missing";
var sb = new System.Text.StringBuilder();
foreach (var n in new string[]{"WhiteMaterial", "BlackMaterial", "D8Indigo"}) {
  string p = "Assets/Prefab/" + n + ".mat";
  var m = AssetDatabase.LoadAssetAtPath<Material>(p);
  if (m == null) { sb.AppendLine("missing " + p); continue; }
  Color baseCol = m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") : Color.white;
  Texture baseTex = m.HasProperty("_BaseMap") ? m.GetTexture("_BaseMap") : null;
  m.shader = toon;
  m.SetColor("_BaseColor", baseCol); if (baseTex != null) m.SetTexture("_BaseMap", baseTex);
  m.SetColor("_EmissionColor", Color.black);
  bool black = n == "BlackMaterial";
  m.SetColor("_ShadeColor", n == "WhiteMaterial" ? new Color(0.66f, 0.58f, 0.64f, 1f) : new Color(0.52f, 0.40f, 0.50f, 1f));
  m.SetFloat("_ShadeThreshold", 0.05f); m.SetFloat("_ShadeSoftness", 0.04f); m.SetFloat("_AmbientStrength", 1f);
  m.SetFloat("_SpecSize", black ? 0.3f : 0.22f); m.SetColor("_SpecColor", black ? new Color(0.9f, 0.75f, 0.8f, 1f) : Color.white); m.SetFloat("_SpecSoftness", 0.02f);
  m.SetColor("_RimColor", black ? new Color(0.8f, 0.45f, 0.55f, 0.3f) : new Color(1f, 0.9f, 0.8f, 0.25f)); m.SetFloat("_RimThreshold", 0.72f);
  float lum = baseCol.r * 0.3f + baseCol.g * 0.59f + baseCol.b * 0.11f;
  m.SetColor("_OutlineColor", lum < 0.08f ? new Color(0.01f, 0.005f, 0.008f, 1f) : new Color(baseCol.r * 0.22f, baseCol.g * 0.18f, baseCol.b * 0.2f, 1f));
  m.SetFloat("_OutlineWidth", 2.0f);
  EditorUtility.SetDirty(m);
  sb.AppendLine(n + " base=" + baseCol + " tex=" + (baseTex != null ? baseTex.name : "none"));
}
AssetDatabase.SaveAssets();
return sb.ToString();
