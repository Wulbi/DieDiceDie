// execute_code body: the "Point" button Image in the score-row prefab was saved disabled, so no row could be
// clicked (nothing to raycast). Enable it so the right-hand score cell is the click target.
const string path = "Assets/Resources/UI/Containers/YachtPointContainerOnes.prefab";
var root = UnityEditor.PrefabUtility.LoadPrefabContents(path);
var img = root.transform.Find("Point").GetComponent<UnityEngine.UI.Image>();
img.enabled = true;
UnityEditor.PrefabUtility.SaveAsPrefabAsset(root, path);
UnityEditor.PrefabUtility.UnloadPrefabContents(root);
return "saved";
