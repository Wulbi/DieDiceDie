// Neon sign text -> "Azael’s Blackbox" (U+2019 is in LiberationSans SDF).
// Only touches the sign: NS_Text (UModelerX source) and NeonSign_Text (baked prefab instance).
// Do NOT loop over every TextMeshPro in the scene: the display dice carry TMP face numbers (Num1..Num6).
var sb = new System.Text.StringBuilder();
foreach (var t in Resources.FindObjectsOfTypeAll<TMPro.TextMeshPro>()) {
  if (EditorUtility.IsPersistent(t) || t.gameObject.scene.name != "CasinoBackdrop") continue;
  if (t.name != "NS_Text" && t.name != "NeonSign_Text") continue;
  t.text = "Azael’s Blackbox";
  t.enableAutoSizing = true; t.fontSizeMin = 10; t.fontSizeMax = 600;
  t.ForceMeshUpdate(); EditorUtility.SetDirty(t);
  if (PrefabUtility.IsPartOfPrefabInstance(t)) PrefabUtility.RecordPrefabInstancePropertyModifications(t);
  sb.AppendLine(t.name + " has2019=" + t.font.HasCharacter('’') + " size=" + t.fontSize);
}
UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
return sb.ToString();
