// execute_code body (MCP for Unity). Idempotent.
// Builds Casino_YachtTable_Play.asset: a copy of Casino_YachtTable with the gold rectangular
// frame on the felt top removed from submesh 2 (Tray_Gold). The frame is a 0.61 x 0.59 (local)
// outline at x 0.015..0.625, z -0.295..0.295, y 0.780..0.782 (48 triangles: 4 strips x 12).
// The side rail strips at |x| = 0.69 (y 0.815+) are NOT part of it and stay.
// Assigns the new mesh to PlayArea/PlayTable only, then saves the scene.
const string src = "Assets/Art/Casino/Meshes/Props/Casino_YachtTable.asset";
const string dst = "Assets/Art/Casino/Meshes/Props/Casino_YachtTable_Play.asset";
var orig = AssetDatabase.LoadAssetAtPath<Mesh>(src);
var copy = UnityEngine.Object.Instantiate(orig);
copy.name = "Casino_YachtTable_Play";
var v = orig.vertices;
var idx = orig.GetIndices(2);
var kept = new System.Collections.Generic.List<int>();
int removed = 0;
for (int t = 0; t < idx.Length / 3; t++)
{
    bool frame = true;
    for (int k = 0; k < 3; k++)
    {
        var p = v[idx[t * 3 + k]];
        if (!(p.x >= 0.010f && p.x <= 0.630f && Mathf.Abs(p.z) <= 0.300f && p.y >= 0.775f && p.y <= 0.790f)) { frame = false; break; }
    }
    if (frame) { removed++; continue; }
    kept.Add(idx[t * 3]); kept.Add(idx[t * 3 + 1]); kept.Add(idx[t * 3 + 2]);
}
if (removed != 48) return "unexpected removed triangle count: " + removed + " (expected 48) — source mesh changed?";
var area = GameObject.Find("PlayArea");
var tableT = area == null ? null : area.transform.Find("PlayTable");
if (tableT == null) return "PlayArea/PlayTable not found — run build_play_area.cs first";
copy.SetTriangles(kept, 2);
copy.RecalculateBounds();
var existing = AssetDatabase.LoadAssetAtPath<Mesh>(dst);
Mesh result;
if (existing == null) { AssetDatabase.CreateAsset(copy, dst); result = copy; }
else { EditorUtility.CopySerialized(copy, existing); EditorUtility.SetDirty(existing); result = existing; UnityEngine.Object.DestroyImmediate(copy); }
AssetDatabase.SaveAssets();
var table = tableT.GetComponent<MeshFilter>();
table.sharedMesh = result;
EditorUtility.SetDirty(table);
var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
return "removed=" + removed + " sub2 " + (idx.Length / 3) + "->" + (kept.Count / 3) + " subs=" + result.subMeshCount + " bounds=" + result.bounds + " PlayTable=" + table.sharedMesh.name;
