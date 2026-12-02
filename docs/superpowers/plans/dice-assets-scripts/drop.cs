string root = "Assets/Art/Dice/Prefabs/";
var old = GameObject.Find("Prefab_Preview"); if (old) UnityEngine.Object.DestroyImmediate(old);
var preview = new GameObject("Prefab_Preview"); preview.transform.position = new Vector3(18, 0, 0);
var tray = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(root+"DiceTray_Casino.prefab"));
tray.transform.SetParent(preview.transform, false);
var names = new[]{"D4","D6","D8","D10","D12","D20","D100"};
var dice = new GameObject[names.Length];
var rng = new System.Random(7);
for (int i = 0; i < names.Length; i++) {
  var d = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(root+names[i]+".prefab"));
  d.transform.SetParent(preview.transform, false);
  d.transform.localPosition = new Vector3(-4.5f + i * 1.5f, 2.5f + (float)rng.NextDouble(), (float)rng.NextDouble() * 2f - 1f);
  d.transform.localRotation = Quaternion.Euler((float)rng.NextDouble()*360f, (float)rng.NextDouble()*360f, (float)rng.NextDouble()*360f);
  var rb = d.AddComponent<Rigidbody>(); rb.mass = 0.08f;
  rb.linearVelocity = new Vector3((float)rng.NextDouble()*4f-2f, -1f, (float)rng.NextDouble()*4f-2f);
  rb.angularVelocity = new Vector3((float)rng.NextDouble()*20f-10f, (float)rng.NextDouble()*20f-10f, (float)rng.NextDouble()*20f-10f);
  dice[i] = d;
}
var prevMode = Physics.simulationMode;
Physics.simulationMode = SimulationMode.Script;
for (int s = 0; s < 600; s++) Physics.Simulate(Time.fixedDeltaTime);
Physics.simulationMode = prevMode;
var sb = new System.Text.StringBuilder();
for (int i = 0; i < dice.Length; i++) {
  var d = dice[i]; var rb = d.GetComponent<Rigidbody>();
  var m = d.GetComponent<MeshFilter>().sharedMesh; var v = m.vertices; var t = m.triangles;
  float best = -1f;
  if (names[i] == "D6") { foreach (var ax in new[]{Vector3.up,Vector3.down,Vector3.left,Vector3.right,Vector3.forward,Vector3.back}) best = Mathf.Max(best, Vector3.Dot(d.transform.TransformDirection(ax), Vector3.down)); }
  else for (int k = 0; k < t.Length; k += 3) { var n = Vector3.Cross(v[t[k+1]]-v[t[k]], v[t[k+2]]-v[t[k]]).normalized; best = Mathf.Max(best, Vector3.Dot(d.transform.TransformDirection(n), Vector3.down)); }
  var lp = d.transform.localPosition;
  bool inside = Mathf.Abs(lp.x) < 6f && Mathf.Abs(lp.z) < 4f && lp.y > 0f && lp.y < 1.2f;
  sb.AppendLine(names[i]+" sleeping="+rb.IsSleeping()+" speed="+rb.linearVelocity.magnitude.ToString("F3")+" faceDownDot="+best.ToString("F4")+" inside="+inside+" pos="+lp.ToString("F2"));
  UnityEngine.Object.DestroyImmediate(rb);
}
UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(preview.scene);
return sb.ToString();
