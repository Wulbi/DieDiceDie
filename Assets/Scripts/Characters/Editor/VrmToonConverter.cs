using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace DieDiceDie.Characters.Editor
{
    public struct ToonValues
    {
        public Texture BaseMap;
        public Color BaseColor;
        public Color ShadeColor;
        public bool AlphaClip;
        public bool DoubleSided;
        public float Cutoff;
    }

    /// <summary>
    /// Converts VRM (MToon10) / Standard / URP Lit materials into DieDiceDie/Toon copies
    /// so an imported avatar matches the casino look (2 px outline, casino shade depth).
    /// </summary>
    public static class VrmToonConverter
    {
        const string ToonShaderName = "DieDiceDie/Toon";
        const float DefaultCutoff = 0.5f;
        const int AlphaTestQueue = 2450;
        const float OutlineWidthPx = 2f;
        static readonly Color OutlineTint = new Color(0.22f, 0.18f, 0.2f, 1f);

        /// <summary>
        /// The casino's DieDiceDie/Toon shade tint: 29 of the 37 casino/dice toon materials use (0.52, 0.40, 0.50);
        /// the tinted exceptions (Tray_Gold (0.58, 0.40, 0.26), Casino_Chrome (0.45, 0.42, 0.52)) change the hue but
        /// keep the same luminance (~0.433). Emissive neon/screen materials (0.8, 0.75, 0.75) are not a reference.
        /// </summary>
        public static readonly Color CasinoShadeTint = new Color(0.52f, 0.40f, 0.50f, 1f);

        public static ToonValues Map(Material src)
        {
            var v = new ToonValues { Cutoff = DefaultCutoff };
            if (src == null) return v;

            if (src.HasProperty("_AlphaMode") && src.HasProperty("_ShadeColor"))
            {
                // MToon10: _AlphaMode 0 Opaque, 1 Cutout, 2 Transparent
                v.BaseMap = src.GetTexture("_MainTex");
                v.BaseColor = src.GetColor("_Color");
                v.ShadeColor = CasinoShade(v.BaseColor, src.GetColor("_ShadeColor"));
                int mode = src.GetInt("_AlphaMode");
                v.AlphaClip = mode == 1 || mode == 2;
                v.DoubleSided = src.HasProperty("_DoubleSided") && src.GetInt("_DoubleSided") != 0;
                if (mode == 1 && src.HasProperty("_Cutoff")) v.Cutoff = src.GetFloat("_Cutoff");
                return v;
            }

            // Standard / URP Lit
            v.BaseMap = src.HasProperty("_BaseMap") ? src.GetTexture("_BaseMap")
                : src.HasProperty("_MainTex") ? src.GetTexture("_MainTex") : null;
            v.BaseColor = src.HasProperty("_BaseColor") ? src.GetColor("_BaseColor")
                : src.HasProperty("_Color") ? src.GetColor("_Color") : Color.white;
            // No shade colour on Standard/Lit. The shader already multiplies the albedo (incl. _BaseColor) by
            // _ShadeColor, so the tint is the casino's as is (a BaseColor factor would square coloured bases).
            v.ShadeColor = CasinoShadeTint;

            bool cutoutOrBlend = false;
            if (src.HasProperty("_Mode")) // Standard: 1 Cutout, 2 Fade, 3 Transparent
                cutoutOrBlend = Mathf.RoundToInt(src.GetFloat("_Mode")) >= 1;
            else if (src.HasProperty("_AlphaClip") && src.GetFloat("_AlphaClip") > 0.5f) // URP Lit
                cutoutOrBlend = true;
            else if (src.HasProperty("_Surface") && src.GetFloat("_Surface") > 0.5f) // URP Lit transparent
                cutoutOrBlend = true;
            v.AlphaClip = cutoutOrBlend;
            // URP Lit has _Cull (0 = Off); Standard has no cull property (single-sided)
            v.DoubleSided = src.HasProperty("_Cull") && Mathf.RoundToInt(src.GetFloat("_Cull")) == 0;
            if (cutoutOrBlend && src.HasProperty("_Cutoff")) v.Cutoff = src.GetFloat("_Cutoff");
            return v;
        }

        /// <summary>
        /// Shade tint for DieDiceDie/Toon from an MToon pair. MToon's shade colour is absolute (shadow = shade x
        /// texture) while DieDiceDie/Toon tints the albedo (base x texture) by _ShadeColor, so the MToon equivalent
        /// is shade/base. Its hue is kept (a deliberately warm VRoid skin shade stays warm), its depth is the
        /// casino's: CasinoShadeTint re-hued by shade/base, rescaled to CasinoShadeTint's luminance. A neutral
        /// (shade == base, i.e. no band in MToon) or black ratio gives CasinoShadeTint.
        /// </summary>
        public static Color CasinoShade(Color baseColor, Color shadeColor)
        {
            var ratio = new Vector3(ShadeRatio(shadeColor.r, baseColor.r), ShadeRatio(shadeColor.g, baseColor.g),
                ShadeRatio(shadeColor.b, baseColor.b));
            float l = Luma(ratio);
            if (l < 1e-4f) return CasinoShadeTint;
            var casino = new Vector3(CasinoShadeTint.r, CasinoShadeTint.g, CasinoShadeTint.b);
            Vector3 t = Vector3.Scale(casino, ratio / l);
            t *= Luma(casino) / Luma(t);
            return new Color(Mathf.Clamp01(t.x), Mathf.Clamp01(t.y), Mathf.Clamp01(t.z), 1f);
        }

        static float ShadeRatio(float shade, float baseValue)
        {
            return Mathf.Clamp(shade / Mathf.Max(baseValue, 1e-4f), 0f, 4f);
        }

        // Rec. 709 luminance.
        static float Luma(Vector3 c)
        {
            return 0.2126f * c.x + 0.7152f * c.y + 0.0722f * c.z;
        }

        /// <summary>
        /// Creates DieDiceDie/Toon material assets in outFolder (one per source material, named after it)
        /// and assigns them to every renderer under modelRoot. Returns the number of slots replaced.
        /// </summary>
        public static int ConvertAll(GameObject modelRoot, string outFolder)
        {
            var shader = Shader.Find(ToonShaderName);
            if (shader == null) throw new System.InvalidOperationException(ToonShaderName + " shader not found");
            EnsureFolder(outFolder);

            var converted = new Dictionary<Material, Material>();
            var usedPaths = new HashSet<string>();
            int count = 0;
            foreach (var r in modelRoot.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    var src = mats[i];
                    if (src == null) continue;
                    if (src.shader == shader) continue; // already toon (e.g. re-run on a converted instance)
                    if (!converted.TryGetValue(src, out var dst))
                    {
                        dst = CreateToon(src, shader, outFolder, usedPaths);
                        converted[src] = dst;
                    }
                    mats[i] = dst;
                    changed = true;
                    count++;
                }
                if (changed) r.sharedMaterials = mats;
            }
            AssetDatabase.SaveAssets();
            return count;
        }

        static Material CreateToon(Material src, Shader shader, string outFolder, HashSet<string> usedPaths)
        {
            var v = Map(src);
            string baseName = SanitizeName(src.name);
            string dir = outFolder.TrimEnd('/');
            string path = null;
            Material dst = null;
            for (int n = 1; ; n++)
            {
                string candidate = dir + "/" + (n == 1 ? baseName : baseName + "_" + n) + ".mat";
                if (usedPaths.Contains(candidate)) continue;
                var existing = AssetDatabase.LoadAssetAtPath<Material>(candidate);
                // never reuse the source itself or any sub-asset of an imported model
                if (existing != null && (existing == src || !AssetDatabase.IsMainAsset(existing))) continue;
                path = candidate;
                dst = existing;
                break;
            }
            usedPaths.Add(path);
            // A new material is fully configured before CreateAsset: when a path was deleted and recreated
            // (e.g. test TearDown), Unity can reload the just-created file and drop later in-memory edits.
            bool isNew = dst == null;
            if (isNew) dst = new Material(shader);
            dst.shader = shader;

            dst.SetTexture("_BaseMap", v.BaseMap);
            dst.SetColor("_BaseColor", v.BaseColor);
            dst.SetColor("_ShadeColor", v.ShadeColor);
            dst.SetFloat("_Cull", v.DoubleSided ? 0f : 2f);
            dst.SetFloat("_OutlineWidth", OutlineWidthPx);
            dst.SetColor("_OutlineColor", new Color(v.BaseColor.r * OutlineTint.r, v.BaseColor.g * OutlineTint.g,
                v.BaseColor.b * OutlineTint.b, 1f));

            if (src.HasProperty("_EmissionColor"))
            {
                dst.SetColor("_EmissionColor", src.GetColor("_EmissionColor"));
            }

            if (v.AlphaClip)
            {
                dst.EnableKeyword("_ALPHATEST_ON");
                dst.SetFloat("_Cutoff", v.Cutoff);
                dst.renderQueue = AlphaTestQueue;
            }
            else
            {
                dst.DisableKeyword("_ALPHATEST_ON");
                dst.renderQueue = -1;
            }
            if (isNew) AssetDatabase.CreateAsset(dst, path);
            else EditorUtility.SetDirty(dst);
            return dst;
        }

        static string SanitizeName(string n)
        {
            foreach (char c in System.IO.Path.GetInvalidFileNameChars()) n = n.Replace(c, '_');
            return n;
        }

        static void EnsureFolder(string folder)
        {
            folder = folder.TrimEnd('/');
            if (AssetDatabase.IsValidFolder(folder)) return;
            string parent = System.IO.Path.GetDirectoryName(folder).Replace('\\', '/');
            if (!string.IsNullOrEmpty(parent)) EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(folder));
        }
    }
}
