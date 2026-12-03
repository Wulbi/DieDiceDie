System.Func<float,float,float,Vector3> W = (x,y,z) => new Vector3(10.1f+28f*x, -22.01f+28f*y, 28f*z);
var old = GameObject.Find("Casino_Lighting"); if (old) UnityEngine.Object.DestroyImmediate(old);
var root = new GameObject("Casino_Lighting");
var sun = new GameObject("Fill_Directional"); sun.transform.SetParent(root.transform, false);
var dl = sun.AddComponent<Light>(); dl.type = LightType.Directional; dl.color = new Color(1f,0.85f,0.7f); dl.intensity = 0.35f; dl.shadows = LightShadows.Soft;
sun.transform.rotation = Quaternion.Euler(55, 20, 0);
var chand = new Vector3[]{ new Vector3(-3.2f,3.1f,4.6f), new Vector3(3.2f,3.1f,4.6f), new Vector3(0,3.1f,8.0f) };
for (int i = 0; i < chand.Length; i++) {
  var go = new GameObject("Chandelier_Light_"+i); go.transform.SetParent(root.transform, false); go.transform.position = W(chand[i].x, chand[i].y, chand[i].z);
  var l = go.AddComponent<Light>(); l.type = LightType.Point; l.color = new Color(1f,0.76f,0.5f); l.range = 7f*28f; l.intensity = 2.2f*784f; l.shadows = LightShadows.None;
}
RenderSettings.skybox = null;
RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
RenderSettings.ambientSkyColor = new Color(0.10f,0.07f,0.07f);
RenderSettings.ambientEquatorColor = new Color(0.08f,0.045f,0.04f);
RenderSettings.ambientGroundColor = new Color(0.05f,0.02f,0.02f);
RenderSettings.sun = dl;
// cameras
var camOld = GameObject.Find("Presentation Camera"); if (camOld) UnityEngine.Object.DestroyImmediate(camOld);
var camGo = new GameObject("Presentation Camera"); camGo.tag = "MainCamera";
var cam = camGo.AddComponent<Camera>(); cam.fieldOfView = 50; cam.nearClipPlane = 0.3f; cam.farClipPlane = 3000f; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.02f,0.01f,0.01f);
camGo.transform.position = W(-6.5f, 2.6f, -3.5f); camGo.transform.LookAt(W(2f, 1.2f, 6f));
UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(root.scene);
return "ok "+camGo.transform.position;
