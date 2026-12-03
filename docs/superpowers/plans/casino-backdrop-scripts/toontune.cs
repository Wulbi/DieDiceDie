var sb = new System.Text.StringBuilder();
foreach (var g in AssetDatabase.FindAssets("t:Material", new string[]{"Assets/Art/Casino/Materials", "Assets/Art/Dice/Materials"})) {
  var m = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(g));
  if (m.shader.name != "DieDiceDie/Toon") continue;
  string n = m.name; bool ch = true;
  if (n == "Tray_Gold") { m.SetFloat("_SpecSize", 0.22f); m.SetColor("_RimColor", new Color(1f, 0.8f, 0.35f, 0.28f)); m.SetColor("_BaseColor", new Color(0.85f, 0.6f, 0.22f, 1f)); }
  else if (n == "Casino_Chrome") { m.SetFloat("_SpecSize", 0.3f); m.SetColor("_RimColor", new Color(0.9f, 0.9f, 1f, 0.3f)); }
  else if (n.Contains("Velvet") || n.Contains("Felt")) { var c = m.GetColor("_RimColor"); c.a = 0.18f; m.SetColor("_RimColor", c); }
  else ch = false;
  if (ch) { EditorUtility.SetDirty(m); sb.Append(n + " "); }
}
AssetDatabase.SaveAssets();
return sb.ToString();
