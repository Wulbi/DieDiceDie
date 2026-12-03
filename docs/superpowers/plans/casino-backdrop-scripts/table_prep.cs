string root = "Assets/Art/Casino/";
var shader = Shader.Find("Universal Render Pipeline/Lit");
var fb = AssetDatabase.LoadAssetAtPath<Material>(root+"Materials/Casino_FeltBlack.mat");
if (fb == null) { fb = new Material(shader); AssetDatabase.CreateAsset(fb, root+"Materials/Casino_FeltBlack.mat"); }
fb.SetColor("_BaseColor", new Color(0.035f,0.03f,0.032f)); fb.SetFloat("_Smoothness", 0.08f); EditorUtility.SetDirty(fb);
// score pad texture: paper, red header, 2-column grid with 14 rows (Yacht categories)
int W = 360, H = 512; var tex = new Texture2D(W, H, TextureFormat.RGB24, true);
var paper = new Color(0.93f,0.90f,0.81f); var ink = new Color(0.25f,0.18f,0.15f); var red = new Color(0.62f,0.06f,0.08f); var gold = new Color(0.75f,0.55f,0.2f);
for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) {
  Color c = paper;
  int top = H - 1 - y;
  if (top < 60) c = red;
  if (top >= 60 && top < 64) c = gold;
  if (top >= 72 && top < H-16 && x > 16 && x < W-16) {
    int row = (top - 72) % 30; if (row == 0 || (top-72)/30 == 6 && row < 3) c = ink;
    if (x == 17 || x == W-17 || x == 220 || x == 221) c = ink;
  }
  if (top >= 20 && top < 40 && x > 40 && x < W-40 && ((x/8)%2==0)) c = new Color(0.95f,0.85f,0.6f); // header "text" dashes
  tex.SetPixel(x, y, c);
}
tex.Apply();
string tp = root+"Textures/Casino_ScorePad.png"; System.IO.File.WriteAllBytes(tp, tex.EncodeToPNG()); AssetDatabase.ImportAsset(tp);
var pm = AssetDatabase.LoadAssetAtPath<Material>(root+"Materials/Casino_ScorePad.mat");
if (pm == null) { pm = new Material(shader); AssetDatabase.CreateAsset(pm, root+"Materials/Casino_ScorePad.mat"); }
pm.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(tp)); pm.SetColor("_BaseColor", Color.white); pm.SetFloat("_Smoothness", 0.1f); EditorUtility.SetDirty(pm);
AssetDatabase.SaveAssets();
return "ok";
