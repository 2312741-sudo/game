using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace TramChanh.Editor
{
    /// <summary>
    /// Applies Semi-Realistic Night Street visual polish across Phases 1, 3, and 4:
    /// - Imports UI skins (uncompressed crisp alpha) and seamless PBR micro-detail normal maps
    /// - Wires SH_RealisticPuddle onto MAT_Puddle_Water.mat
    /// - Enables soft shadows on WarmStallBulb and Streetlight_Center, configures RP_Stall real-time reflection
    /// - Smooths split-triangle character mesh normals (68 deg crease angle) with tangents for PBR skin & fabric lighting
    /// - Upgrades hero materials (skin, cotton weave, brushed steel, wood varnish, satin plastic, drinks, bike, sidewalk, asphalt)
    /// while strictly preserving MAT_FX_Steam.mat and MAT_Sign_TramChanh_New.mat branding.
    /// </summary>
    public static class VisualPolishUpgrader
    {
        private const string SkinFolder = "Assets/TramChanh/Resources/UI/Skin/";
        private const string PbrTexFolder = "Assets/TramChanh/Art/Textures/PBR_Pro/";
        private const string MatFolder = "Assets/TramChanh/Art/Materials/";
        private const string PeopleMeshFolder = "Assets/TramChanh/Art/Models/People/";
        private const string StreetExtendedPath = "Assets/TramChanh/Prefabs/Environment/PF_TramChanh_StreetExtended.prefab";
        private const string MainScenePath = "Assets/TramChanh/Scenes/Gameplay/SCN_TramChanh_Main.unity";

        private struct KeyPos : IEquatable<KeyPos>
        {
            public readonly int X;
            public readonly int Y;
            public readonly int Z;

            public KeyPos(Vector3 p)
            {
                X = Mathf.RoundToInt(p.x * 10000f);
                Y = Mathf.RoundToInt(p.y * 10000f);
                Z = Mathf.RoundToInt(p.z * 10000f);
            }

            public bool Equals(KeyPos other) => X == other.X && Y == other.Y && Z == other.Z;
            public override bool Equals(object obj) => obj is KeyPos k && Equals(k);
            public override int GetHashCode() => (X * 73856093) ^ (Y * 19349663) ^ (Z * 83492791);
        }

        [MenuItem("Tram Chanh/Art/Apply Semi-Realistic Visual Polish (Phases 1-4)")]
        public static void ApplyAllMenu()
        {
            Debug.Log(ApplyAll());
        }

        public static string ApplyAll()
        {
            var sb = new StringBuilder();
            ConfigureImports(sb);
            UpgradePuddleMaterial(sb);
            UpgradeCharacterMeshNormals(sb);
            UpgradeMaterialsPBR(sb);
            ConfigureSceneLightingAndProbes(sb);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            return sb.ToString();
        }

        // =====================================================================
        // 1. Texture Imports (UI Skins + Normal Maps)
        // =====================================================================
        private static void ConfigureImports(StringBuilder sb)
        {
            int skinCount = 0;
            if (Directory.Exists(SkinFolder))
            {
                foreach (string file in Directory.GetFiles(SkinFolder, "*.png"))
                {
                    string assetPath = file.Replace('\\', '/');
                    TextureImporter ti = AssetImporter.GetAtPath(assetPath) as TextureImporter;
                    if (ti == null) { continue; }
                    bool dirty = ti.textureType != TextureImporterType.Default
                        || !ti.sRGBTexture
                        || !ti.alphaIsTransparency
                        || ti.mipmapEnabled
                        || ti.wrapMode != TextureWrapMode.Clamp
                        || ti.textureCompression != TextureImporterCompression.Uncompressed;
                    if (dirty)
                    {
                        ti.textureType = TextureImporterType.Default;
                        ti.sRGBTexture = true;
                        ti.alphaIsTransparency = true;
                        ti.mipmapEnabled = false;
                        ti.wrapMode = TextureWrapMode.Clamp;
                        ti.filterMode = FilterMode.Bilinear;
                        ti.textureCompression = TextureImporterCompression.Uncompressed;
                        ti.SaveAndReimport();
                    }
                    skinCount++;
                }
            }

            int pbrCount = 0;
            if (Directory.Exists(PbrTexFolder))
            {
                foreach (string file in Directory.GetFiles(PbrTexFolder, "*.png"))
                {
                    string assetPath = file.Replace('\\', '/');
                    TextureImporter ti = AssetImporter.GetAtPath(assetPath) as TextureImporter;
                    if (ti == null) { continue; }
                    bool dirty = ti.textureType != TextureImporterType.NormalMap
                        || ti.sRGBTexture
                        || !ti.mipmapEnabled
                        || ti.wrapMode != TextureWrapMode.Repeat;
                    if (dirty)
                    {
                        ti.textureType = TextureImporterType.NormalMap;
                        ti.sRGBTexture = false;
                        ti.mipmapEnabled = true;
                        ti.wrapMode = TextureWrapMode.Repeat;
                        ti.filterMode = FilterMode.Trilinear;
                        ti.anisoLevel = 4;
                        ti.SaveAndReimport();
                    }
                    pbrCount++;
                }
            }
            sb.AppendLine($"Imports configured: {skinCount} UI skins, {pbrCount} PBR normal maps.");
        }

        // =====================================================================
        // 2. Realistic URP Night Water Puddle Material
        // =====================================================================
        private static void UpgradePuddleMaterial(StringBuilder sb)
        {
            Shader puddleShader = Shader.Find("TramChanh/RealisticPuddle");
            Material puddleMat = AssetDatabase.LoadAssetAtPath<Material>(MatFolder + "MAT_Puddle_Water.mat");
            if (puddleShader == null || puddleMat == null)
            {
                sb.AppendLine($"WARNING: Puddle upgrade skipped (shader={puddleShader != null}, mat={puddleMat != null}).");
                return;
            }

            puddleMat.shader = puddleShader;
            puddleMat.SetFloat("_WetDarken", 0.34f);
            puddleMat.SetFloat("_WaterDarken", 0.46f);
            puddleMat.SetColor("_WaterTint", new Color(0.03f, 0.055f, 0.085f, 1f));
            puddleMat.SetFloat("_Roughness", 0.052f);
            puddleMat.SetFloat("_GlowRoughness", 0.17f);
            puddleMat.SetFloat("_RippleScale", 3.6f);
            puddleMat.SetFloat("_RippleSpeed", 0.80f);
            puddleMat.SetFloat("_RippleStrength", 0.014f);
            puddleMat.SetFloat("_ReflectionBoost", 0.90f);
            puddleMat.SetFloat("_SpecularBoost", 1.30f);
            puddleMat.SetFloat("_NoiseScale", 1.25f);
            puddleMat.SetFloat("_EdgeWarp", 0.24f);
            puddleMat.renderQueue = 3000;
            EditorUtility.SetDirty(puddleMat);
            sb.AppendLine("Upgraded MAT_Puddle_Water.mat to TramChanh/RealisticPuddle shader.");
        }

        // =====================================================================
        // 3. Crease-Angle Vertex Normal Smoothing on Character Meshes (.asset)
        // =====================================================================
        private static void UpgradeCharacterMeshNormals(StringBuilder sb)
        {
            int smoothed = 0;
            if (!Directory.Exists(PeopleMeshFolder)) { return; }
            foreach (string file in Directory.GetFiles(PeopleMeshFolder, "*.asset"))
            {
                string path = file.Replace('\\', '/');
                Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
                if (mesh == null) { continue; }
                SmoothMeshNormalsByCrease(mesh, 68f);
                EditorUtility.SetDirty(mesh);
                smoothed++;
            }
            sb.AppendLine($"Smoothed normals (68 deg crease + tangents) on {smoothed} character/outfit meshes.");
        }

        private static void SmoothMeshNormalsByCrease(Mesh mesh, float creaseAngleDeg)
        {
            Vector3[] verts = mesh.vertices;
            int vertCount = verts.Length;
            if (vertCount == 0) { return; }

            Vector3[] rawTriNorm = new Vector3[vertCount];
            for (int sm = 0; sm < mesh.subMeshCount; sm++)
            {
                int[] tris = mesh.GetTriangles(sm);
                for (int i = 0; i + 2 < tris.Length; i += 3)
                {
                    int i0 = tris[i], i1 = tris[i + 1], i2 = tris[i + 2];
                    Vector3 faceN = Vector3.Cross(verts[i1] - verts[i0], verts[i2] - verts[i0]);
                    rawTriNorm[i0] += faceN;
                    rawTriNorm[i1] += faceN;
                    rawTriNorm[i2] += faceN;
                }
            }

            var buckets = new Dictionary<KeyPos, List<int>>(vertCount);
            for (int i = 0; i < vertCount; i++)
            {
                KeyPos key = new KeyPos(verts[i]);
                if (!buckets.TryGetValue(key, out List<int> list))
                {
                    list = new List<int>(4);
                    buckets[key] = list;
                }
                list.Add(i);
            }

            float cosThresh = Mathf.Cos(creaseAngleDeg * Mathf.Deg2Rad);
            Vector3[] smoothed = new Vector3[vertCount];
            for (int i = 0; i < vertCount; i++)
            {
                Vector3 baseN = rawTriNorm[i];
                if (baseN.sqrMagnitude < 1e-12f)
                {
                    smoothed[i] = Vector3.up;
                    continue;
                }
                Vector3 baseDir = baseN.normalized;
                List<int> siblings = buckets[new KeyPos(verts[i])];
                Vector3 acc = baseN;
                for (int s = 0; s < siblings.Count; s++)
                {
                    int j = siblings[s];
                    if (j == i) { continue; }
                    Vector3 nb = rawTriNorm[j];
                    if (nb.sqrMagnitude < 1e-12f) { continue; }
                    if (Vector3.Dot(baseDir, nb.normalized) >= cosThresh)
                    {
                        acc += nb;
                    }
                }
                smoothed[i] = acc.sqrMagnitude > 1e-12f ? acc.normalized : baseDir;
            }

            mesh.normals = smoothed;
            mesh.RecalculateTangents();
        }

        // =====================================================================
        // 4. PBR Micro-Detail Material Polish (People, Stall, Food, Street)
        // =====================================================================
        private static void UpgradeMaterialsPBR(StringBuilder sb)
        {
            Texture2D skinN = AssetDatabase.LoadAssetAtPath<Texture2D>(PbrTexFolder + "T_Skin_Micro_Normal.png");
            Texture2D fabricN = AssetDatabase.LoadAssetAtPath<Texture2D>(PbrTexFolder + "T_Fabric_Cotton_Normal.png");
            Texture2D metalN = AssetDatabase.LoadAssetAtPath<Texture2D>(PbrTexFolder + "T_BrushedMetal_Normal.png");
            Texture2D plasticN = AssetDatabase.LoadAssetAtPath<Texture2D>(PbrTexFolder + "T_Plastic_Micro_Normal.png");
            Texture2D woodN = AssetDatabase.LoadAssetAtPath<Texture2D>(PbrTexFolder + "T_Wood_Varnish_Normal.png");
            Texture2D brickN = AssetDatabase.LoadAssetAtPath<Texture2D>(PbrTexFolder + "T_SidewalkBrick_Normal.png");
            Texture2D asphaltN = AssetDatabase.LoadAssetAtPath<Texture2D>(PbrTexFolder + "T_NightAsphalt_Normal.png");

            int updated = 0;
            string[] guids = AssetDatabase.FindAssets("t:Material", new[] { "Assets/TramChanh/Art/Materials" });
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (mat == null || mat.shader == null) { continue; }
                if (!mat.shader.name.Contains("Universal Render Pipeline")) { continue; }

                string n = mat.name;
                // Strictly preserve effects & sign branding
                if (n == "MAT_FX_Steam" || n == "MAT_Sign_TramChanh_New" || n == "MAT_Puddle_Water") { continue; }

                bool changed = false;

                if (n.IndexOf("Skin", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    changed |= SetNormalIfUnset(mat, skinN, 0.20f, new Vector2(4f, 4f));
                    changed |= SetFloatProp(mat, "_Smoothness", 0.36f);
                    changed |= SetFloatProp(mat, "_Metallic", 0f);
                }
                else if (path.Contains("/People/") || path.Contains("/Friends/"))
                {
                    if (n.IndexOf("Hair", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        changed |= SetFloatProp(mat, "_Smoothness", 0.42f);
                        changed |= SetFloatProp(mat, "_Metallic", 0.02f);
                    }
                    else if (n.IndexOf("Shoes", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        changed |= SetFloatProp(mat, "_Smoothness", 0.38f);
                    }
                    else if (n.IndexOf("Eyes", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        changed |= SetFloatProp(mat, "_Smoothness", 0.85f);
                    }
                    else
                    {
                        changed |= SetNormalIfUnset(mat, fabricN, 0.34f, new Vector2(8f, 8f));
                        changed |= SetFloatProp(mat, "_Smoothness", 0.20f);
                    }
                }
                else if (n == "MAT_Steel_Brushed" || n == "MAT_Grill_StainlessAccents")
                {
                    changed |= SetNormalIfUnset(mat, metalN, 0.28f, new Vector2(3f, 3f));
                    changed |= SetFloatProp(mat, "_Metallic", 0.68f);
                    changed |= SetFloatProp(mat, "_Smoothness", 0.54f);
                }
                else if (n == "MAT_Stainless_ServingTray")
                {
                    changed |= SetNormalIfUnset(mat, metalN, 0.28f, new Vector2(3f, 3f));
                    changed |= SetFloatProp(mat, "_Metallic", 0.72f);
                    changed |= SetFloatProp(mat, "_Smoothness", 0.44f);
                }
                else if (n == "MAT_Stall_CorrugatedMetal")
                {
                    changed |= SetNormalIfUnset(mat, metalN, 0.28f, new Vector2(3f, 3f));
                    changed |= SetFloatProp(mat, "_Metallic", 0.84f);
                    changed |= SetFloatProp(mat, "_Smoothness", 0.72f);
                }
                else if (n == "MAT_Stall_WoodCounter")
                {
                    changed |= SetNormalIfUnset(mat, woodN, 0.45f, Vector2.one);
                    changed |= SetFloatProp(mat, "_Smoothness", 0.38f);
                }
                else if (n == "MAT_Plastic_BeigeStool" || n == "MAT_Crate_YellowHDPE" || n == "MAT_PlasticCrate_Street" || n == "MAT_TeaRack_RedPlastic")
                {
                    changed |= SetNormalIfUnset(mat, plasticN, 0.22f, new Vector2(4f, 4f));
                    changed |= SetFloatProp(mat, "_Smoothness", 0.54f);
                }
                else if (n.StartsWith("MAT_TeaLiquid", StringComparison.Ordinal) || n.StartsWith("MAT_Drink_", StringComparison.Ordinal) || n.Contains("Glass") || n.Contains("Ice") || n == "MAT_ToppingStation_Cover")
                {
                    changed |= SetFloatProp(mat, "_Smoothness", 0.90f);
                }
                else if (n == "MAT_Stall_Bulb_Glass")
                {
                    changed |= SetFloatProp(mat, "_Smoothness", 0.92f);
                    if (mat.HasProperty("_EmissionColor"))
                    {
                        mat.EnableKeyword("_EMISSION");
                        mat.SetColor("_EmissionColor", new Color(4.0f, 2.35f, 0.92f, 1f));
                        changed = true;
                    }
                }
                else if (n == "MAT_Street_Motorbike" || n == "MAT_Motorcycle_Cub")
                {
                    changed |= SetFloatProp(mat, "_Metallic", 0.34f);
                    changed |= SetFloatProp(mat, "_Smoothness", 0.78f);
                }
                else if (n == "MAT_Street_Sidewalk" || n == "MAT_Street_SidewalkTiles")
                {
                    changed |= SetNormalIfUnset(mat, brickN, 0.45f, new Vector2(2f, 2f));
                    changed |= SetFloatProp(mat, "_Smoothness", 0.28f);
                }
                else if (n == "MAT_Street_WetAsphalt" || n == "MAT_Street_WetAsphaltNight")
                {
                    changed |= SetNormalIfUnset(mat, asphaltN, 0.42f, new Vector2(3f, 3f));
                    changed |= SetFloatProp(mat, "_Smoothness", 0.46f);
                }

                if (changed)
                {
                    EditorUtility.SetDirty(mat);
                    updated++;
                }
            }
            sb.AppendLine($"Upgraded PBR properties/normals across {updated} materials.");
        }

        private static bool SetNormalIfUnset(Material mat, Texture2D norm, float scale, Vector2 tiling)
        {
            if (norm == null || !mat.HasProperty("_BumpMap")) { return false; }
            if (mat.GetTexture("_BumpMap") != null) { return false; }
            mat.SetTexture("_BumpMap", norm);
            mat.SetTextureScale("_BumpMap", tiling);
            if (mat.HasProperty("_BumpScale")) { mat.SetFloat("_BumpScale", scale); }
            mat.EnableKeyword("_NORMALMAP");
            return true;
        }

        private static bool SetFloatProp(Material mat, string prop, float val)
        {
            if (!mat.HasProperty(prop)) { return false; }
            if (Mathf.Approximately(mat.GetFloat(prop), val)) { return false; }
            mat.SetFloat(prop, val);
            return true;
        }

        // =====================================================================
        // 5. Scene Lights Soft Shadows, Reflection Probes & Verify Puddles Cleared
        // =====================================================================
        private static void ConfigureSceneLightingAndProbes(StringBuilder sb)
        {
            // Enable crisp soft shadows on WarmStallBulb & Streetlight_Center inside PF_TramChanh_StreetExtended
            if (File.Exists(StreetExtendedPath))
            {
                using (var scope = new PrefabUtility.EditPrefabContentsScope(StreetExtendedPath))
                {
                    GameObject root = scope.prefabContentsRoot;
                    int lightsUpdated = 0;
                    foreach (Light l in root.GetComponentsInChildren<Light>(true))
                    {
                        if (l.name == "WarmStallBulb" || l.name == "Streetlight_Center")
                        {
                            l.shadows = LightShadows.Soft;
                            l.shadowStrength = 0.72f;
                            l.shadowBias = 0.04f;
                            l.shadowNormalBias = 0.35f;
                            lightsUpdated++;
                        }
                    }
                    sb.AppendLine($"Enabled Soft Shadows on {lightsUpdated} hero lights in PF_TramChanh_StreetExtended.");
                }
            }

            // Configure Reflection Probes + clear runtime puddle overrides (keep hanging sign/bulb prefabs wired)
            Scene active = SceneManager.GetActiveScene();
            if (active.path == MainScenePath)
            {
                int probes = 0;
                foreach (ReflectionProbe rp in UnityEngine.Object.FindObjectsByType<ReflectionProbe>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                {
                    if (rp.name == "RP_Stall")
                    {
                        // Keep baked Custom HDR cubemap (Realtime OnAwake cubemap capture on OSX/URP produces red/NaN artifacts)
                        rp.mode = ReflectionProbeMode.Custom;
                        rp.refreshMode = ReflectionProbeRefreshMode.ViaScripting;
                        rp.timeSlicingMode = ReflectionProbeTimeSlicingMode.NoTimeSlicing;
                        rp.resolution = 128;
                        rp.hdr = true;
                        rp.boxProjection = true;
                        EditorUtility.SetDirty(rp);
                        probes++;
                    }
                }

                // Clear runtime puddle mesh/material via SerializedObject on live scene while preserving hanging sign/bulb prefabs
                foreach (GameObject rootGo in active.GetRootGameObjects())
                {
                    foreach (MonoBehaviour mb in rootGo.GetComponentsInChildren<MonoBehaviour>(true))
                    {
                        if (mb == null || mb.GetType().Name != "TramChanhMainBootstrap") { continue; }
                        SerializedObject so = new SerializedObject(mb);
                        SerializedProperty puddleMeshProp = so.FindProperty("_puddleMesh");
                        SerializedProperty puddleMatProp = so.FindProperty("_puddleMaterial");
                        if (puddleMeshProp != null) { puddleMeshProp.objectReferenceValue = null; }
                        if (puddleMatProp != null) { puddleMatProp.objectReferenceValue = null; }
                        so.ApplyModifiedPropertiesWithoutUndo();
                        EditorUtility.SetDirty(mb);
                    }
                }

                EditorSceneManager.MarkSceneDirty(active);
                EditorSceneManager.SaveScene(active);
                sb.AppendLine($"Configured {probes} ReflectionProbe (RP_Stall), cleared puddles (preserving hanging sign/bulb prefabs), and saved SCN_TramChanh_Main.unity.");
            }
        }
    }
}
