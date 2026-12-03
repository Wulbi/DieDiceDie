var casino = GameObject.Find("Casino"); casino.name = "Casino (UModelerX source)"; casino.SetActive(false);
UnityEngine.Object.DestroyImmediate(GameObject.Find("Casino_Lighting"));
UnityEngine.Object.DestroyImmediate(GameObject.Find("Casino_PostFX"));
var inst = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Casino/Prefabs/Casino_Environment.prefab"));
inst.transform.SetAsFirstSibling();
var comps = new System.Text.StringBuilder();
foreach (var c in inst.GetComponentsInChildren<Component>(true)) { var n = c.GetType().FullName; if (n.Contains("UMX") || n.Contains("UModeler")) comps.Append(n+" "); }
UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(inst.scene);
return "umxComponentsInPrefab=[" + comps + "] children=" + inst.transform.childCount;
