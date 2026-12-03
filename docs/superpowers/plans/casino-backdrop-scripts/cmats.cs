string root = "Assets/Art/Casino";
foreach (var f in new[]{root, root+"/Materials", root+"/Textures", root+"/Meshes", root+"/Prefabs"})
  if (!AssetDatabase.IsValidFolder(f)) { var i = f.LastIndexOf('/'); AssetDatabase.CreateFolder(f.Substring(0,i), f.Substring(i+1)); }
// carpet texture: burgundy with gold diamond lattice and small rosettes
int N = 512; var tex = new Texture2D(N, N, TextureFormat.RGB24, true);
var bg = new Color(0.30f,0.035f,0.055f); var line = new Color(0.78f,0.56f,0.22f); var dot = new Color(0.10f,0.02f,0.03f);
for (int y = 0; y < N; y++) for (int x = 0; x < N; x++) {
  float u = x/(float)N, v = y/(float)N;
  float d1 = Mathf.Abs(Mathf.Repeat(u + v, 0.5f) - 0.25f), d2 = Mathf.Abs(Mathf.Repeat(u - v, 0.5f) - 0.25f);
  Color c = bg;
  if (Mathf.Min(d1, d2) > 0.236f) c = line;
  float cx = Mathf.Repeat(u, 0.5f) - 0.25f, cy = Mathf.Repeat(v, 0.5f) - 0.25f; float r = Mathf.Sqrt(cx*cx+cy*cy);
  if (r < 0.05f) c = (r < 0.025f) ? line : dot;
  float n = Mathf.PerlinNoise(x*0.15f, y*0.15f)*0.06f - 0.03f; c = new Color(c.r+n, c.g+n*0.5f, c.b+n*0.5f);
  tex.SetPixel(x, y, c);
}
tex.Apply();
string tpath = root+"/Textures/Casino_Carpet.png";
System.IO.File.WriteAllBytes(tpath, tex.EncodeToPNG());
AssetDatabase.ImportAsset(tpath);
var carpetTex = AssetDatabase.LoadAssetAtPath<Texture2D>(tpath);
var shader = Shader.Find("Universal Render Pipeline/Lit");
System.Func<string, Color, float, float, Material> mk = (n, c, sm, mt) => {
  var p = root+"/Materials/"+n+".mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(p);
  if (m == null) { m = new Material(shader); AssetDatabase.CreateAsset(m, p); }
  m.SetColor("_BaseColor", c); m.SetFloat("_Smoothness", sm); m.SetFloat("_Metallic", mt); EditorUtility.SetDirty(m); return m; };
System.Func<string, Color, Color, Material> emi = (n, c, e) => {
  var m = mk(n, c, 0.5f, 0f); m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", e); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive; EditorUtility.SetDirty(m); return m; };
var carpet = mk("Casino_Carpet", Color.white, 0.05f, 0f); carpet.SetTexture("_BaseMap", carpetTex); carpet.SetTextureScale("_BaseMap", new Vector2(1,1));
mk("Casino_WallDamask", new Color(0.20f,0.025f,0.04f), 0.2f, 0f);
mk("Casino_WoodDark", new Color(0.11f,0.055f,0.03f), 0.55f, 0f);
mk("Casino_Ceiling", new Color(0.045f,0.035f,0.035f), 0.3f, 0f);
mk("Casino_MarbleBlack", new Color(0.035f,0.035f,0.04f), 0.92f, 0f);
mk("Casino_FeltGreen", new Color(0.04f,0.28f,0.14f), 0.06f, 0f);
mk("Casino_Leather", new Color(0.22f,0.09f,0.04f), 0.35f, 0f);
mk("Casino_Paper", new Color(0.92f,0.89f,0.80f), 0.1f, 0f);
mk("Casino_ChipRed", new Color(0.70f,0.06f,0.07f), 0.45f, 0f);
mk("Casino_ChipBlack", new Color(0.04f,0.04f,0.045f), 0.5f, 0f);
mk("Casino_ChipBlue", new Color(0.08f,0.20f,0.62f), 0.45f, 0f);
mk("Casino_ChipWhite", new Color(0.90f,0.90f,0.88f), 0.45f, 0f);
mk("Casino_Velvet", new Color(0.45f,0.02f,0.05f), 0.15f, 0f);
mk("Casino_GlassGreen", new Color(0.08f,0.30f,0.12f), 0.95f, 0f);
mk("Casino_GlassAmber", new Color(0.45f,0.22f,0.05f), 0.95f, 0f);
mk("Casino_Chrome", new Color(0.8f,0.8f,0.82f), 0.9f, 1f);
emi("Casino_BulbWarm", new Color(1f,0.85f,0.6f), new Color(1f,0.75f,0.45f)*4f);
emi("Casino_NeonRed", new Color(1f,0.1f,0.2f), new Color(1f,0.08f,0.18f)*6f);
emi("Casino_NeonGold", new Color(1f,0.75f,0.3f), new Color(1f,0.7f,0.25f)*5f);
emi("Casino_SlotScreenA", new Color(0.1f,0.6f,1f), new Color(0.1f,0.55f,1f)*2.5f);
emi("Casino_SlotScreenB", new Color(1f,0.2f,0.8f), new Color(1f,0.2f,0.75f)*2.5f);
emi("Casino_SlotScreenC", new Color(1f,0.8f,0.1f), new Color(1f,0.75f,0.1f)*2.5f);
AssetDatabase.SaveAssets();
return "ok";
