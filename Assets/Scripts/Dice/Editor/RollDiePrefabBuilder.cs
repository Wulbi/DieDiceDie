using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace DieDiceDie.Dice.Editor
{
    /// <summary>
    /// Turns the visual dice in Assets/Art/Dice/Prefabs into rollable Die prefabs in Assets/Prefab/Roll:
    /// faces come from clustering triangle normals, labels copy the EmptyDice number label.
    /// </summary>
    public static class RollDiePrefabBuilder
    {
        const string ArtFolder = "Assets/Art/Dice/Prefabs/";
        const string OutFolder = "Assets/Prefab/Roll";
        const string LabelSourcePrefab = "Assets/Prefab/EmptyDice.prefab";
        const string LabelSourceChild = "Num1";
        const float NormalClusterDot = 0.99f;
        const float LabelLift = 0.004f;
        // EmptyDice: label scale 0.3 on a face whose inradius is 0.7.
        const float LabelScalePerInradius = 0.3f / 0.7f;
        const float TwoDigitShrink = 0.8f;
        const float D4CornerLabelShrink = 0.62f;
        const float D4CornerPull = 0.52f;
        static readonly Color DarkInk = Color.black;
        static readonly Color LightInk = new(1f, 0.985f, 0.925f, 1f);

        public static readonly DieKind[] Kinds = { DieKind.D4, DieKind.D10, DieKind.D12, DieKind.D20 };

        public static string PrefabPath(DieKind kind) => $"{OutFolder}/{kind}Dice.prefab";

        [MenuItem("DieDiceDie/Dice/Build Roll Prefabs (D4 D10 D12 D20)")]
        static void BuildFromMenu() => Debug.Log(BuildAll());

        public static string BuildAll()
        {
            if (!AssetDatabase.IsValidFolder(OutFolder))
                AssetDatabase.CreateFolder("Assets/Prefab", "Roll");

            var report = new StringBuilder();
            foreach (DieKind kind in Kinds)
                report.AppendLine(Build(kind));
            report.AppendLine(BuildCatalog());
            AssetDatabase.SaveAssets();
            return report.ToString();
        }

        const string CatalogPath = "Assets/Resources/DieKindCatalog.asset";

        /// <summary>D6 and D8 keep their hand-made prefabs; the other kinds use the built Roll prefabs.</summary>
        public static string BuildCatalog()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<DieKindCatalog>(CatalogPath);
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<DieKindCatalog>();
                AssetDatabase.CreateAsset(catalog, CatalogPath);
            }

            var serialized = new SerializedObject(catalog);
            SerializedProperty entries = serialized.FindProperty("entries");
            var kinds = (DieKind[])Enum.GetValues(typeof(DieKind));
            entries.arraySize = kinds.Length;
            var report = new StringBuilder("Catalog:");
            for (int i = 0; i < kinds.Length; i++)
            {
                string path = kinds[i] switch
                {
                    DieKind.D6 => "Assets/Prefab/EmptyDice.prefab",
                    DieKind.D8 => "Assets/Prefab/D8Dice.prefab",
                    _ => PrefabPath(kinds[i]),
                };
                var prefab = AssetDatabase.LoadAssetAtPath<Die>(path);
                if (prefab == null)
                    throw new InvalidOperationException($"{kinds[i]}: no Die prefab at {path}.");
                SerializedProperty entry = entries.GetArrayElementAtIndex(i);
                entry.FindPropertyRelative("kind").intValue = (int)kinds[i];
                entry.FindPropertyRelative("prefab").objectReferenceValue = prefab;
                report.Append($" {kinds[i]}={path}");
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(catalog);
            return report.ToString();
        }

        sealed class Face
        {
            public Vector3 Normal;
            public Vector3 Centroid;
            public float Area;
            public readonly List<Vector3> Corners = new();
            public readonly List<(Vector3 A, Vector3 B)> Edges = new();
            public float Inradius;
        }

        struct SlotPlan
        {
            public Vector3 Normal;
            public List<(Vector3 Position, Quaternion Rotation)> Labels;
        }

        public static string Build(DieKind kind)
        {
            int faceCount = (int)kind;
            string artPath = ArtFolder + kind + ".prefab";
            GameObject labelSource = AssetDatabase.LoadAssetAtPath<GameObject>(LabelSourcePrefab);
            Transform labelTemplate = labelSource != null ? labelSource.transform.Find(LabelSourceChild) : null;
            if (labelTemplate == null)
                throw new InvalidOperationException($"{LabelSourcePrefab}/{LabelSourceChild} not found.");

            // Loaded into an isolated preview scene, so the open scene is never touched.
            GameObject root = PrefabUtility.LoadPrefabContents(artPath);
            try
            {
                Mesh mesh = root.GetComponent<MeshFilter>().sharedMesh;
                List<Face> faces = ClusterFaces(mesh);
                if (faces.Count != faceCount)
                    throw new InvalidOperationException($"{kind}: {faces.Count} face clusters, expected {faceCount}.");

                SlotPlan[] slots = kind == DieKind.D4 ? PlanTetrahedron(faces) : PlanFlatFaces(faces, faceCount);
                float labelScale = LabelScale(kind, faces);
                Color ink = InkFor(root.GetComponent<MeshRenderer>().sharedMaterial);

                root.name = kind + "Dice";
                root.layer = labelSource.layer;
                root.tag = labelSource.tag;
                foreach (Transform child in root.transform.Cast<Transform>().ToArray())
                    UnityEngine.Object.DestroyImmediate(child.gameObject);

                MeshCollider collider = root.GetComponent<MeshCollider>();
                if (collider == null)
                    collider = root.AddComponent<MeshCollider>();
                collider.sharedMesh = mesh;
                collider.convex = true;

                Rigidbody body = root.GetComponent<Rigidbody>();
                if (body == null)
                    body = root.AddComponent<Rigidbody>();
                body.isKinematic = false;
                body.useGravity = true;

                Die die = root.GetComponent<Die>();
                if (die == null)
                    die = root.AddComponent<Die>();

                var serialized = new SerializedObject(die);
                SerializedProperty slotArray = serialized.FindProperty("faceSlots");
                SerializedProperty valueArray = serialized.FindProperty("faceValues");
                slotArray.arraySize = faceCount;
                valueArray.arraySize = faceCount;
                for (int i = 0; i < faceCount; i++)
                {
                    int value = i + 1;
                    var labels = new List<TMP_Text>();
                    for (int l = 0; l < slots[i].Labels.Count; l++)
                    {
                        (Vector3 position, Quaternion rotation) = slots[i].Labels[l];
                        labels.Add(CreateLabel(labelTemplate.gameObject, root.transform,
                            l == 0 ? $"Face {value}" : $"Face {value} ({l + 1})",
                            position, rotation, labelScale, ink, value));
                    }

                    SerializedProperty slot = slotArray.GetArrayElementAtIndex(i);
                    slot.FindPropertyRelative("localNormal").vector3Value = slots[i].Normal;
                    slot.FindPropertyRelative("label").objectReferenceValue = labels[0];
                    SerializedProperty extras = slot.FindPropertyRelative("extraLabels");
                    extras.arraySize = labels.Count - 1;
                    for (int e = 1; e < labels.Count; e++)
                        extras.GetArrayElementAtIndex(e - 1).objectReferenceValue = labels[e];
                    valueArray.GetArrayElementAtIndex(i).intValue = value;
                }

                serialized.FindProperty("isTemplate").boolValue = false;
                serialized.ApplyModifiedPropertiesWithoutUndo();

                string outPath = PrefabPath(kind);
                PrefabUtility.SaveAsPrefabAsset(root, outPath, out bool saved);
                if (!saved)
                    throw new InvalidOperationException($"{kind}: could not save {outPath}.");
                return $"{kind}: {faces.Count} faces, label scale {labelScale:F3}, ink {ink} -> {outPath}";
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        static TMP_Text CreateLabel(GameObject template, Transform parent, string name, Vector3 position,
            Quaternion rotation, float scale, Color ink, int value)
        {
            GameObject label = UnityEngine.Object.Instantiate(template, parent, false);
            label.name = name;
            label.layer = parent.gameObject.layer;
            label.transform.localPosition = position;
            label.transform.localRotation = rotation;
            label.transform.localScale = Vector3.one * scale;
            var text = label.GetComponent<TMP_Text>();
            text.color = ink;
            // Two-digit faces must not wrap into two lines inside the copied D6-sized rect.
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Overflow;
            text.text = value is 6 or 9 ? $"<u>{value}</u>" : value.ToString();
            return text;
        }

        static float LabelScale(DieKind kind, List<Face> faces)
        {
            float inradius = faces.Min(face => face.Inradius);
            float scale = inradius * LabelScalePerInradius;
            if (kind == DieKind.D4)
                return scale * D4CornerLabelShrink;
            return (int)kind >= 10 ? scale * TwoDigitShrink : scale;
        }

        static Color InkFor(Material material)
        {
            Color body = material != null && material.HasProperty("_BaseColor")
                ? material.GetColor("_BaseColor")
                : Color.white;
            float luminance = 0.2126f * body.r + 0.7152f * body.g + 0.0722f * body.b;
            return luminance > 0.55f ? DarkInk : LightInk;
        }

        static List<Face> ClusterFaces(Mesh mesh)
        {
            Vector3[] vertices = mesh.vertices;
            int[] triangles = mesh.triangles;
            var faces = new List<Face>();
            var firstNormals = new List<Vector3>();
            var weightedNormals = new List<Vector3>();
            var weightedCentroids = new List<Vector3>();

            for (int t = 0; t < triangles.Length; t += 3)
            {
                Vector3 a = vertices[triangles[t]];
                Vector3 b = vertices[triangles[t + 1]];
                Vector3 c = vertices[triangles[t + 2]];
                Vector3 cross = Vector3.Cross(b - a, c - a);
                float area = cross.magnitude * 0.5f;
                if (area < 1e-6f)
                    continue;

                Vector3 centroid = (a + b + c) / 3f;
                Vector3 normal = cross.normalized;
                if (Vector3.Dot(normal, centroid) < 0f)
                    normal = -normal; // Convex and centred on the pivot: outward points away from it.

                int index = firstNormals.FindIndex(n => Vector3.Dot(n, normal) >= NormalClusterDot);
                if (index < 0)
                {
                    index = faces.Count;
                    faces.Add(new Face());
                    firstNormals.Add(normal);
                    weightedNormals.Add(Vector3.zero);
                    weightedCentroids.Add(Vector3.zero);
                }

                Face face = faces[index];
                face.Area += area;
                weightedNormals[index] += normal * area;
                weightedCentroids[index] += centroid * area;
                face.Edges.Add((a, b));
                face.Edges.Add((b, c));
                face.Edges.Add((c, a));
            }

            for (int i = 0; i < faces.Count; i++)
            {
                Face face = faces[i];
                face.Normal = weightedNormals[i].normalized;
                face.Centroid = weightedCentroids[i] / face.Area;
                KeepBoundary(face);
                face.Inradius = face.Edges.Min(edge => DistanceToLine(face.Centroid, edge.A, edge.B));
            }

            return faces;
        }

        static void KeepBoundary(Face face)
        {
            // An edge shared by two triangles of the same face is a diagonal, not part of the outline.
            var boundary = new List<(Vector3 A, Vector3 B)>();
            foreach ((Vector3 a, Vector3 b) in face.Edges)
            {
                int uses = face.Edges.Count(e => (Near(e.A, a) && Near(e.B, b)) || (Near(e.A, b) && Near(e.B, a)));
                if (uses == 1)
                    boundary.Add((a, b));
            }

            face.Edges.Clear();
            face.Edges.AddRange(boundary);
            foreach ((Vector3 a, _) in boundary)
            {
                if (!face.Corners.Any(corner => Near(corner, a)))
                    face.Corners.Add(a);
            }
        }

        static bool Near(Vector3 a, Vector3 b) => (a - b).sqrMagnitude < 1e-8f;

        static float DistanceToLine(Vector3 point, Vector3 a, Vector3 b)
        {
            Vector3 direction = (b - a).normalized;
            return Vector3.Cross(point - a, direction).magnitude;
        }

        /// <summary>Faces paired with their opposite so each pair sums to N + 1, like real dice.</summary>
        static SlotPlan[] PlanFlatFaces(List<Face> faces, int faceCount)
        {
            List<Face> ordered = faces.OrderByDescending(face => Math.Round(face.Normal.y, 3))
                .ThenBy(face => Mathf.Atan2(face.Normal.z, face.Normal.x)).ToList();
            var valueOf = new Dictionary<Face, int>();
            int next = 1;
            foreach (Face face in ordered)
            {
                if (valueOf.ContainsKey(face))
                    continue;
                valueOf[face] = next;
                Face opposite = ordered.FirstOrDefault(other => !valueOf.ContainsKey(other)
                    && Vector3.Dot(other.Normal, face.Normal) <= -NormalClusterDot);
                if (opposite != null)
                    valueOf[opposite] = faceCount + 1 - next;
                next++;
            }

            if (valueOf.Values.Distinct().Count() != faceCount || valueOf.Values.Any(v => v < 1 || v > faceCount))
            {
                valueOf.Clear();
                for (int i = 0; i < ordered.Count; i++)
                    valueOf[ordered[i]] = i + 1;
            }

            var slots = new SlotPlan[faceCount];
            foreach (var pair in valueOf)
            {
                Face face = pair.Key;
                Vector3 up = ReadingUp(face);
                slots[pair.Value - 1] = new SlotPlan
                {
                    Normal = face.Normal,
                    Labels = new List<(Vector3, Quaternion)>
                    {
                        (face.Centroid + face.Normal * LabelLift, Quaternion.LookRotation(-face.Normal, up)),
                    },
                };
            }

            return slots;
        }

        /// <summary>Number tops point at the far corner (the pole tip on a D10 kite).</summary>
        static Vector3 ReadingUp(Face face)
        {
            Vector3 reference = Mathf.Abs(face.Normal.y) > 0.9f ? Vector3.forward : Vector3.up;
            reference = Vector3.ProjectOnPlane(reference, face.Normal).normalized;
            float farthest = face.Corners.Max(corner => (corner - face.Centroid).magnitude);
            Vector3 best = face.Corners
                .Where(corner => (corner - face.Centroid).magnitude >= farthest - 1e-3f)
                .OrderByDescending(corner => Vector3.Dot((corner - face.Centroid).normalized, reference))
                .First();
            return Vector3.ProjectOnPlane(best - face.Centroid, face.Normal).normalized;
        }

        /// <summary>
        /// A D4 is read at the corner pointing up: the slot normal points at that corner (the opposite of the
        /// bottom face normal) and its number is printed near that corner on the three faces that meet there.
        /// </summary>
        static SlotPlan[] PlanTetrahedron(List<Face> faces)
        {
            var corners = new List<Vector3>();
            foreach (Face face in faces)
            {
                foreach (Vector3 corner in face.Corners)
                {
                    if (!corners.Any(c => Near(c, corner)))
                        corners.Add(corner);
                }
            }

            if (corners.Count != 4)
                throw new InvalidOperationException($"D4: {corners.Count} corners, expected 4.");

            corners = corners.OrderByDescending(c => Math.Round(c.y, 3))
                .ThenBy(c => Mathf.Atan2(c.z, c.x)).ToList();
            var slots = new SlotPlan[4];
            for (int i = 0; i < 4; i++)
            {
                Vector3 corner = corners[i];
                Face bottom = faces.Single(face => !face.Corners.Any(c => Near(c, corner)));
                var labels = new List<(Vector3, Quaternion)>();
                foreach (Face face in faces)
                {
                    if (face == bottom)
                        continue;
                    Vector3 up = Vector3.ProjectOnPlane(corner - face.Centroid, face.Normal).normalized;
                    Vector3 position = Vector3.Lerp(face.Centroid, corner, D4CornerPull) + face.Normal * LabelLift;
                    labels.Add((position, Quaternion.LookRotation(-face.Normal, up)));
                }

                slots[i] = new SlotPlan { Normal = -bottom.Normal, Labels = labels };
            }

            return slots;
        }
    }
}
