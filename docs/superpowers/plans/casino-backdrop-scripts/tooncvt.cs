var toon = Shader.Find("DieDiceDie/Toon");
if (toon == null) return "toon shader missing";
var sb = new System.Text.StringBuilder();
var paths = new System.Collections.Generic.List<string>();
foreach (var g in AssetDatabase.FindAssets("t:Material", new string[]{"Assets/Art/Casino/Materials", "Assets/Art/Dice/Materials"})) paths.Add(AssetDatabase.GUIDToAssetPath(g));
foreach (var p in paths) {
  var m = AssetDatabase.LoadAssetAtPath<Material>(p);
  if (m == null || m.name == "Casino_NeonText") continue;
  if (m.shader != toon && !m.shader.name.StartsWith("Universal Render Pipeline/Lit")) { sb.AppendLine("skip " + m.name + " (" + m.shader.name + ")"); continue; }
  bool wasLit = m.shader != toon;
  Color baseCol = m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") : Color.white;
  Color emis = Color.black;
  if (wasLit) { if (m.IsKeywordEnabled("_EMISSION") && m.HasProperty("_EmissionColor")) emis = m.GetColor("_EmissionColor"); }
  else emis = m.GetColor("_EmissionColor");

  m.shader = toon;
  m.SetColor("_BaseColor", baseCol);
  m.SetColor("_EmissionColor", emis);
  string n = m.name;
  Color shade = new Color(0.52f, 0.40f, 0.50f, 1f);
  float spec = 0f; Color specCol = new Color(1f, 0.95f, 0.85f, 1f);
  Color rim = new Color(1f, 0.8f, 0.6f, 0.15f);
  float outline = 1.4f;
  if (n == "Tray_Gold") { spec = 0.45f; specCol = new Color(1f, 0.95f, 0.7f, 1f); rim = new Color(1f, 0.85f, 0.4f, 0.5f); shade = new Color(0.58f, 0.40f, 0.26f, 1f); }
  else if (n == "Casino_Chrome") { spec = 0.5f; specCol = Color.white; rim = new Color(0.9f, 0.9f, 1f, 0.5f); shade = new Color(0.45f, 0.42f, 0.52f, 1f); }
  else if (n == "Tray_BlackLacquer" || n == "Casino_MarbleBlack" || n == "Dice_D100_Onyx" || n == "Casino_ChipBlack") { spec = 0.3f; specCol = new Color(0.9f, 0.75f, 0.8f, 1f); rim = new Color(0.8f, 0.45f, 0.55f, 0.3f); }
  else if (n.Contains("Velvet") || n.Contains("Felt")) { rim = new Color(1f, 0.6f, 0.6f, 0.35f); }
  else if (n.StartsWith("Casino_Glass")) { spec = 0.5f; specCol = Color.white; rim = new Color(1f, 1f, 1f, 0.45f); }
  else if (n.StartsWith("Dice_")) { spec = 0.22f; specCol = Color.white; rim = new Color(1f, 0.9f, 0.8f, 0.25f); }
  else if (n.StartsWith("Casino_Chip")) { spec = 0.15f; specCol = Color.white; }
  else if (n == "Casino_WoodDark" || n == "Casino_Leather") { spec = 0.12f; specCol = new Color(1f, 0.85f, 0.7f, 1f); }
  bool emissive = n == "Casino_BulbWarm" || n.StartsWith("Casino_Neon") || n.StartsWith("Casino_SlotScreen");
  if (emissive || n == "Casino_Carpet" || n == "Casino_Ceiling" || n == "Casino_WallDamask") outline = 0f;
  if (emissive) { rim.a = 0f; shade = new Color(0.8f, 0.75f, 0.75f, 1f); }
  m.SetColor("_ShadeColor", shade);
  m.SetFloat("_ShadeThreshold", 0.05f); m.SetFloat("_ShadeSoftness", 0.04f); m.SetFloat("_AmbientStrength", 1f);
  m.SetFloat("_SpecSize", spec); m.SetColor("_SpecColor", specCol); m.SetFloat("_SpecSoftness", 0.02f);
  m.SetColor("_RimColor", rim); m.SetFloat("_RimThreshold", 0.72f);
  float lum = baseCol.r * 0.3f + baseCol.g * 0.59f + baseCol.b * 0.11f;
  Color oc = new Color(baseCol.r * 0.22f, baseCol.g * 0.18f, baseCol.b * 0.2f, 1f);
  if (lum < 0.08f) oc = new Color(0.01f, 0.005f, 0.008f, 1f);
  m.SetColor("_OutlineColor", oc); m.SetFloat("_OutlineWidth", outline);
  EditorUtility.SetDirty(m);
  sb.AppendLine(n + " base=" + baseCol + " emis=" + emis + " spec=" + spec + " outline=" + outline);
}
AssetDatabase.SaveAssets();
return sb.ToString();
