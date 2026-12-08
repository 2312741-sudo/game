using System;
using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace TramChanh.Editor
{
    /// <summary>
    /// Re-authors all 9 Generic human character animation clips under Assets/TramChanh/Art/Animations/People/
    /// (standing idle, phone idle, wave, walk, sit down, sit idle, stand up, eat/drink, and motorbike riding)
    /// using analytical 2-bone IK, orthonormal palm/sole basis orientation, Euler curve unwrapping, and smooth
    /// cyclic Hermite tangents, and syncs the Rider rest pose on PF_Rider_01 and PF_Rider_02.
    /// </summary>
    public static class PeoplePostureAuthor
    {
        private const string AnimFolder = "Assets/TramChanh/Art/Animations/People/";
        private const string PeopleModelsFolder = "Assets/TramChanh/Art/Models/People/";
        private const string PeoplePrefabsFolder = "Assets/TramChanh/Prefabs/People/";
        private const string Person01Path = "Assets/TramChanh/Prefabs/People/PF_Person_01.prefab";
        private const string Rider01Path = "Assets/TramChanh/Prefabs/People/PF_Rider_01.prefab";
        private const string Rider02Path = "Assets/TramChanh/Prefabs/People/PF_Rider_02.prefab";

        private static readonly string[] PersonPrefabPaths =
        {
            "Assets/TramChanh/Prefabs/People/PF_Person_01.prefab",
            "Assets/TramChanh/Prefabs/People/PF_Person_02.prefab",
            "Assets/TramChanh/Prefabs/People/PF_Person_03.prefab",
            "Assets/TramChanh/Prefabs/People/PF_Person_04.prefab",
            "Assets/TramChanh/Prefabs/People/PF_Person_05.prefab",
            "Assets/TramChanh/Prefabs/People/PF_Person_06.prefab"
        };

        private static readonly string[] BonePaths =
        {
            "Hips",
            "Hips/Spine",
            "Hips/Spine/Chest",
            "Hips/Spine/Chest/Neck",
            "Hips/Spine/Chest/Neck/Head",
            "Hips/Spine/Chest/LeftShoulder",
            "Hips/Spine/Chest/LeftShoulder/LeftUpperArm",
            "Hips/Spine/Chest/LeftShoulder/LeftUpperArm/LeftLowerArm",
            "Hips/Spine/Chest/LeftShoulder/LeftUpperArm/LeftLowerArm/LeftHand",
            "Hips/Spine/Chest/RightShoulder",
            "Hips/Spine/Chest/RightShoulder/RightUpperArm",
            "Hips/Spine/Chest/RightShoulder/RightUpperArm/RightLowerArm",
            "Hips/Spine/Chest/RightShoulder/RightUpperArm/RightLowerArm/RightHand",
            "Hips/LeftUpperLeg",
            "Hips/LeftUpperLeg/LeftLowerLeg",
            "Hips/LeftUpperLeg/LeftLowerLeg/LeftFoot",
            "Hips/LeftUpperLeg/LeftLowerLeg/LeftFoot/LeftToes",
            "Hips/RightUpperLeg",
            "Hips/RightUpperLeg/RightLowerLeg",
            "Hips/RightUpperLeg/RightLowerLeg/RightFoot",
            "Hips/RightUpperLeg/RightLowerLeg/RightFoot/RightToes"
        };

        private sealed class RigRefs
        {
            public GameObject Root;
            public Transform Hips;
            public Transform Spine;
            public Transform Chest;
            public Transform Neck;
            public Transform Head;
            public Transform LeftShoulder;
            public Transform LeftUpperArm;
            public Transform LeftLowerArm;
            public Transform LeftHand;
            public Transform RightShoulder;
            public Transform RightUpperArm;
            public Transform RightLowerArm;
            public Transform RightHand;
            public Transform LeftUpperLeg;
            public Transform LeftLowerLeg;
            public Transform LeftFoot;
            public Transform LeftToes;
            public Transform RightUpperLeg;
            public Transform RightLowerLeg;
            public Transform RightFoot;
            public Transform RightToes;

            public float UpperArmLen;
            public float LowerArmLen;
            public float ThighLen;
            public float ShinLen;
            public float RestHipsY;
            public Dictionary<string, Transform> ByPath;
        }

        private sealed class ClipRecorder
        {
            private readonly float[] _times;
            private readonly Dictionary<string, Vector3[]> _eulers = new Dictionary<string, Vector3[]>();
            private readonly Vector3[] _hipsPositions;
            private readonly bool _recordHipsPosition;
            private readonly bool _loop;

            public ClipRecorder(int sampleCount, float length, bool loop, bool recordHipsPosition)
            {
                _times = new float[sampleCount];
                for (int i = 0; i < sampleCount; i++)
                {
                    _times[i] = i == sampleCount - 1 ? length : (i / (float)(sampleCount - 1)) * length;
                }
                _loop = loop;
                _recordHipsPosition = recordHipsPosition;
                if (recordHipsPosition)
                {
                    _hipsPositions = new Vector3[sampleCount];
                }
                foreach (string path in BonePaths)
                {
                    _eulers[path] = new Vector3[sampleCount];
                }
            }

            public void CaptureFrame(int frameIndex, RigRefs rig)
            {
                if (_recordHipsPosition)
                {
                    _hipsPositions[frameIndex] = rig.Hips.localPosition;
                }
                foreach (string path in BonePaths)
                {
                    if (!rig.ByPath.TryGetValue(path, out Transform bone) || bone == null)
                    {
                        continue;
                    }
                    Vector3 raw = bone.localEulerAngles;
                    if (frameIndex > 0)
                    {
                        Vector3 prev = _eulers[path][frameIndex - 1];
                        raw = new Vector3(
                            prev.x + Mathf.DeltaAngle(prev.x, raw.x),
                            prev.y + Mathf.DeltaAngle(prev.y, raw.y),
                            prev.z + Mathf.DeltaAngle(prev.z, raw.z));
                    }
                    else
                    {
                        raw = NormalizeSignedEuler(raw);
                    }
                    _eulers[path][frameIndex] = raw;
                }
            }

            public void WriteToClip(AnimationClip clip)
            {
                clip.ClearCurves();
                float length = _times[_times.Length - 1];
                ConfigureClipSettings(clip, _loop, length);

                if (_recordHipsPosition)
                {
                    WriteVectorCurves(clip, "Hips", "m_LocalPosition", _hipsPositions, 0.0001f);
                }

                foreach (string path in BonePaths)
                {
                    WriteVectorCurves(clip, path, "localEulerAnglesRaw", _eulers[path], 0.05f);
                }

                EditorUtility.SetDirty(clip);
            }

            private void WriteVectorCurves(AnimationClip clip, string path, string propertyPrefix, Vector3[] values, float epsilon)
            {
                bool anyX = false, anyY = false, anyZ = false;
                for (int i = 0; i < values.Length; i++)
                {
                    if (Mathf.Abs(values[i].x) > epsilon) anyX = true;
                    if (Mathf.Abs(values[i].y) > epsilon) anyY = true;
                    if (Mathf.Abs(values[i].z) > epsilon) anyZ = true;
                }

                if (!anyX && !anyY && !anyZ)
                {
                    return;
                }

                // Write all 3 axes when any axis is non-zero so Animator never leaves stale partial defaults across clip transitions.
                SetAxisCurve(clip, path, propertyPrefix + ".x", values, 0);
                SetAxisCurve(clip, path, propertyPrefix + ".y", values, 1);
                SetAxisCurve(clip, path, propertyPrefix + ".z", values, 2);
            }

            private void SetAxisCurve(AnimationClip clip, string path, string propertyName, Vector3[] values, int axis)
            {
                int n = values.Length;
                Keyframe[] keys = new Keyframe[n];
                for (int i = 0; i < n; i++)
                {
                    float v = axis == 0 ? values[i].x : (axis == 1 ? values[i].y : values[i].z);
                    if (_loop && i == n - 1)
                    {
                        float v0 = axis == 0 ? values[0].x : (axis == 1 ? values[0].y : values[0].z);
                        v = values[n - 2][axis] + Mathf.DeltaAngle(values[n - 2][axis], v0);
                        // For position curves keep exact endpoint equality rather than angle wrap.
                        if (propertyName.StartsWith("m_LocalPosition", StringComparison.Ordinal))
                        {
                            v = v0;
                        }
                    }
                    keys[i] = new Keyframe(_times[i], v);
                }

                for (int i = 0; i < n; i++)
                {
                    float slope = 0f;
                    if (_loop)
                    {
                        int prev = i == 0 ? n - 2 : i - 1;
                        int next = i == n - 1 ? 1 : i + 1;
                        float dt = i == 0
                            ? (_times[1] - _times[0]) + (_times[n - 1] - _times[n - 2])
                            : (i == n - 1
                                ? (_times[1] - _times[0]) + (_times[n - 1] - _times[n - 2])
                                : _times[next] - _times[prev]);
                        float dv = i == 0 || i == n - 1
                            ? keys[1].value - keys[n - 2].value
                            : keys[next].value - keys[prev].value;
                        slope = dt > 0.0001f ? dv / dt : 0f;
                    }
                    else
                    {
                        if (i == 0)
                        {
                            float dt = _times[1] - _times[0];
                            slope = dt > 0.0001f ? (keys[1].value - keys[0].value) / dt : 0f;
                        }
                        else if (i == n - 1)
                        {
                            float dt = _times[n - 1] - _times[n - 2];
                            slope = dt > 0.0001f ? (keys[n - 1].value - keys[n - 2].value) / dt : 0f;
                        }
                        else
                        {
                            float dt = _times[i + 1] - _times[i - 1];
                            slope = dt > 0.0001f ? (keys[i + 1].value - keys[i - 1].value) / dt : 0f;
                        }
                    }
                    keys[i].inTangent = slope;
                    keys[i].outTangent = slope;
                }

                AnimationCurve curve = new AnimationCurve(keys);
                AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(path, typeof(Transform), propertyName), curve);
            }
        }

        [MenuItem("Tram Chanh/Art/Rebuild Realistic People Postures")]
        public static void RebuildAllPosturesMenu()
        {
            string report = RebuildAllPostures();
            Debug.Log(report);
        }

        /// <summary>
        /// Rebuilds all 9 character animation clips and syncs PF_Rider_01 / PF_Rider_02 rest poses.
        /// Returns a diagnostic report of forward-kinematics measurements.
        /// </summary>
        public static string RebuildAllPostures()
        {
            var report = new StringBuilder();
            RepairCharacterRigsAndMeshes(report);

            RigRefs personRig = InstantiateRig(Person01Path);
            RigRefs rider01Rig = InstantiateRiderRig(Rider01Path);
            RigRefs rider02Rig = InstantiateRiderRig(Rider02Path);

            try
            {
                BuildIdleClip(personRig, report);
                BuildIdlePhoneClip(personRig, report);
                BuildWaveClip(personRig, report);
                BuildWalkClip(personRig, report);
                BuildSitIdleClip(personRig, report);
                BuildSitDownClip(personRig, report);
                BuildStandUpClip(personRig, report);
                BuildEatDrinkClip(personRig, report);
                BuildRiderClip(rider01Rig, rider02Rig, report);

                AssetDatabase.SaveAssets();
                SyncRiderRestPose(Rider01Path);
                SyncRiderRestPose(Rider02Path);
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
            }
            finally
            {
                if (personRig != null && personRig.Root != null) UnityEngine.Object.DestroyImmediate(personRig.Root);
                if (rider01Rig != null && rider01Rig.Root != null) UnityEngine.Object.DestroyImmediate(rider01Rig.Root);
                if (rider02Rig != null && rider02Rig.Root != null) UnityEngine.Object.DestroyImmediate(rider02Rig.Root);
            }

            return report.ToString();
        }

        // =====================================================================
        // 0. RIG, SKIN WEIGHT, HAND & BINDPOSE REPAIR (Root Cause of Torn Elbows)
        // =====================================================================
        private static void RepairCharacterRigsAndMeshes(StringBuilder report)
        {
            Dictionary<string, Vector3> baseTrunkAndLegPos = CaptureBaseTrunkAndLegPositions();

            // 1. Align skeleton rest bone localPositions across PF_Person_01..06, PF_Rider_01..02, PF_Friend_01..09
            int skeletonsAligned = 0;
            for (int i = 0; i < PersonPrefabPaths.Length; i++)
            {
                int bodyNum = i + 1;
                bool isGroupB = bodyNum == 3 || bodyNum == 5;
                AlignPrefabRigRest(PersonPrefabPaths[i], null, i == 0 ? null : baseTrunkAndLegPos, isGroupB, false);
                skeletonsAligned++;
            }

            AlignPrefabRigRest(Rider01Path, "Rider", baseTrunkAndLegPos, false, false);
            AlignPrefabRigRest(Rider02Path, "Rider", baseTrunkAndLegPos, false, false);
            skeletonsAligned += 2;

            string[] friendGuids = AssetDatabase.FindAssets("PF_Friend_ t:Prefab", new[] { PeoplePrefabsFolder.TrimEnd('/') });
            foreach (string guid in friendGuids)
            {
                string friendPath = AssetDatabase.GUIDToAssetPath(guid);
                AlignPrefabRigRest(friendPath, null, null, false, true);
                skeletonsAligned++;
            }

            // 2. Repair skin weights (hand mis-weights on 03/05 + smooth elbow blends on 01..06) and compact flat paddle hands (01/02/04/06)
            int meshesRepaired = 0;
            for (int bodyNum = 1; bodyNum <= 6; bodyNum++)
            {
                bool isGroupB = bodyNum == 3 || bodyNum == 5;
                for (int lod = 0; lod <= 2; lod++)
                {
                    string meshPath = $"{PeopleModelsFolder}M_Person_0{bodyNum}_LOD{lod}.asset";
                    Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
                    if (mesh == null) { continue; }
                    RepairSingleMeshWeightsAndHands(mesh, isGroupB);
                    EditorUtility.SetDirty(mesh);
                    meshesRepaired++;
                }
            }

            AssetDatabase.SaveAssets();

            // 3. Recompute exact bindposes from the aligned skeletons onto all 18 meshes (M_Person_01..06_LOD0..2)
            int bindposesUpdated = 0;
            for (int bodyNum = 1; bodyNum <= 6; bodyNum++)
            {
                string prefabPath = PersonPrefabPaths[bodyNum - 1];
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
                if (prefab == null) { continue; }
                GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                go.transform.position = Vector3.zero;
                go.transform.rotation = Quaternion.identity;
                go.transform.localScale = Vector3.one;
                try
                {
                    ResetAllBonesIdentity(go.transform);
                    SkinnedMeshRenderer[] smrs = go.GetComponentsInChildren<SkinnedMeshRenderer>(true);
                    foreach (SkinnedMeshRenderer smr in smrs)
                    {
                        Mesh mesh = smr.sharedMesh;
                        Transform[] bones = smr.bones;
                        if (mesh == null || bones == null || bones.Length == 0) { continue; }
                        Matrix4x4[] bindposes = new Matrix4x4[bones.Length];
                        Matrix4x4 smrLocalToWorld = smr.transform.localToWorldMatrix;
                        for (int b = 0; b < bones.Length; b++)
                        {
                            bindposes[b] = bones[b] != null
                                ? bones[b].worldToLocalMatrix * smrLocalToWorld
                                : Matrix4x4.identity;
                        }
                        mesh.bindposes = bindposes;
                        mesh.RecalculateBounds();
                        EditorUtility.SetDirty(mesh);
                        bindposesUpdated++;
                    }
                }
                finally
                {
                    UnityEngine.Object.DestroyImmediate(go);
                }
            }

            AssetDatabase.SaveAssets();
            report.AppendLine($"Rig/Mesh Repair: aligned {skeletonsAligned} prefab skeletons, repaired weights/hands on {meshesRepaired} meshes, recomputed bindposes on {bindposesUpdated} meshes.");
        }

        private static Dictionary<string, Vector3> CaptureBaseTrunkAndLegPositions()
        {
            var map = new Dictionary<string, Vector3>();
            GameObject p01 = AssetDatabase.LoadAssetAtPath<GameObject>(Person01Path);
            if (p01 == null) { return map; }

            string[] trunkAndLegPaths =
            {
                "Hips",
                "Hips/Spine",
                "Hips/Spine/Chest",
                "Hips/Spine/Chest/Neck",
                "Hips/Spine/Chest/Neck/Head",
                "Hips/LeftUpperLeg",
                "Hips/LeftUpperLeg/LeftLowerLeg",
                "Hips/LeftUpperLeg/LeftLowerLeg/LeftFoot",
                "Hips/LeftUpperLeg/LeftLowerLeg/LeftFoot/LeftToes",
                "Hips/RightUpperLeg",
                "Hips/RightUpperLeg/RightLowerLeg",
                "Hips/RightUpperLeg/RightLowerLeg/RightFoot",
                "Hips/RightUpperLeg/RightLowerLeg/RightFoot/RightToes"
            };

            foreach (string path in trunkAndLegPaths)
            {
                Transform t = p01.transform.Find(path);
                if (t != null)
                {
                    map[path] = t.localPosition;
                }
            }
            return map;
        }

        private static void AlignPrefabRigRest(
            string prefabPath,
            string animChildName,
            Dictionary<string, Vector3> trunkAndLegPos,
            bool isGroupB,
            bool centerFriendSleeves)
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath) == null) { return; }

            using (var scope = new PrefabUtility.EditPrefabContentsScope(prefabPath))
            {
                GameObject root = scope.prefabContentsRoot;
                Transform animRoot = string.IsNullOrEmpty(animChildName) ? root.transform : root.transform.Find(animChildName);
                if (animRoot == null) { return; }

                ResetAllBonesIdentity(animRoot);

                if (trunkAndLegPos != null)
                {
                    foreach (KeyValuePair<string, Vector3> kv in trunkAndLegPos)
                    {
                        Transform t = animRoot.Find(kv.Key);
                        if (t != null)
                        {
                            t.localPosition = kv.Value;
                        }
                    }
                }

                // Set anatomically aligned arm bones matching actual M_Person_01..06 mesh arm centerlines
                Vector3 lShoulder = isGroupB ? new Vector3(-0.115f, 0.092f, 0.050f) : new Vector3(-0.126f, 0.104f, -0.015f);
                Vector3 lUpperArm = isGroupB ? new Vector3(-0.050f, -0.002f, 0.002f) : new Vector3(-0.059f, -0.002f, 0f);
                Vector3 lLowerArm = isGroupB ? new Vector3(-0.190f, -0.004f, 0.008f) : new Vector3(-0.255f, -0.002f, -0.003f);
                Vector3 lHand = isGroupB ? new Vector3(-0.205f, -0.006f, 0.012f) : new Vector3(-0.290f, -0.002f, -0.002f);

                SetLocalPos(animRoot, "Hips/Spine/Chest/LeftShoulder", lShoulder);
                SetLocalPos(animRoot, "Hips/Spine/Chest/LeftShoulder/LeftUpperArm", lUpperArm);
                SetLocalPos(animRoot, "Hips/Spine/Chest/LeftShoulder/LeftUpperArm/LeftLowerArm", lLowerArm);
                SetLocalPos(animRoot, "Hips/Spine/Chest/LeftShoulder/LeftUpperArm/LeftLowerArm/LeftHand", lHand);

                SetLocalPos(animRoot, "Hips/Spine/Chest/RightShoulder", MirrorX(lShoulder));
                SetLocalPos(animRoot, "Hips/Spine/Chest/RightShoulder/RightUpperArm", MirrorX(lUpperArm));
                SetLocalPos(animRoot, "Hips/Spine/Chest/RightShoulder/RightUpperArm/RightLowerArm", MirrorX(lLowerArm));
                SetLocalPos(animRoot, "Hips/Spine/Chest/RightShoulder/RightUpperArm/RightLowerArm/RightHand", MirrorX(lHand));

                if (centerFriendSleeves)
                {
                    SetLocalPos(animRoot, "Hips/Spine/Chest/LeftShoulder/LeftUpperArm/Sleeve_LeftUpperArm", new Vector3(-0.127f, 0f, 0f));
                    SetLocalPos(animRoot, "Hips/Spine/Chest/RightShoulder/RightUpperArm/Sleeve_RightUpperArm", new Vector3(0.127f, 0f, 0f));
                    SetLocalPos(animRoot, "Hips/Spine/Chest/LeftShoulder/LeftUpperArm/LeftLowerArm/Sleeve_LeftLowerArm", new Vector3(-0.145f, 0f, 0f));
                    SetLocalPos(animRoot, "Hips/Spine/Chest/RightShoulder/RightUpperArm/RightLowerArm/Sleeve_RightLowerArm", new Vector3(0.145f, 0f, 0f));
                }
            }
        }

        private static void RepairSingleMeshWeightsAndHands(Mesh mesh, bool isGroupB)
        {
            Vector3[] verts = mesh.vertices;
            BoneWeight[] weights = mesh.boneWeights;
            if (verts == null || weights == null || verts.Length != weights.Length) { return; }

            // 1. Remap mis-weighted hands on Group B (M_Person_03 / M_Person_05) where vertices beyond wrist were bound to UpperArm (14/18)
            if (isGroupB)
            {
                for (int i = 0; i < verts.Length; i++)
                {
                    Vector3 v = verts[i];
                    if (v.y < 1.18f || v.y > 1.52f) { continue; }
                    float absX = Mathf.Abs(v.x);
                    if (absX <= 0.52f) { continue; }

                    bool isLeft = v.x < 0f;
                    int upperBone = isLeft ? 14 : 18;
                    int lowerBone = isLeft ? 15 : 19;
                    int handBone = isLeft ? 16 : 20;

                    BoneWeight bw = weights[i];
                    if (bw.boneIndex0 == upperBone || bw.boneIndex0 == handBone || bw.boneIndex0 == lowerBone)
                    {
                        float t = Mathf.SmoothStep(0f, 1f, (absX - 0.52f) / 0.06f);
                        if (absX >= 0.58f)
                        {
                            bw = new BoneWeight { boneIndex0 = handBone, weight0 = 1f };
                        }
                        else
                        {
                            bw = new BoneWeight
                            {
                                boneIndex0 = handBone,
                                weight0 = t,
                                boneIndex1 = lowerBone,
                                weight1 = 1f - t
                            };
                        }
                        weights[i] = bw;
                    }
                }
            }

            // 2. Smooth 2-bone elbow weight gradient on ALL meshes (prevents hard 0/1 elbow creasing/tearing)
            float elbowX = isGroupB ? 0.355f : 0.440f;
            float halfBand = isGroupB ? 0.035f : 0.038f;
            float minBand = elbowX - halfBand;
            float maxBand = elbowX + halfBand;

            for (int i = 0; i < verts.Length; i++)
            {
                Vector3 v = verts[i];
                if (v.y < 1.24f || v.y > 1.46f) { continue; }
                float absX = Mathf.Abs(v.x);
                if (absX < minBand || absX > maxBand) { continue; }

                bool isLeft = v.x < 0f;
                int upperBone = isLeft ? 14 : 18;
                int lowerBone = isLeft ? 15 : 19;
                int b0 = weights[i].boneIndex0;
                if (b0 != upperBone && b0 != lowerBone) { continue; }

                float lowerW = Mathf.SmoothStep(0f, 1f, (absX - minBand) / (2f * halfBand));
                float upperW = 1f - lowerW;
                weights[i] = lowerW >= upperW
                    ? new BoneWeight { boneIndex0 = lowerBone, weight0 = lowerW, boneIndex1 = upperBone, weight1 = upperW }
                    : new BoneWeight { boneIndex0 = upperBone, weight0 = upperW, boneIndex1 = lowerBone, weight1 = lowerW };
            }

            mesh.boneWeights = weights;

            // 3. Compact oversized splayed paddle hands on Group A (01, 02, 04, 06) with strict idempotency guard
            if (!isGroupB)
            {
                float maxAbsHandX = 0f;
                for (int i = 0; i < verts.Length; i++)
                {
                    int b0 = weights[i].boneIndex0;
                    if (b0 == 16 || b0 == 20)
                    {
                        float ax = Mathf.Abs(verts[i].x);
                        if (ax > maxAbsHandX) { maxAbsHandX = ax; }
                    }
                }

                if (maxAbsHandX > 0.905f)
                {
                    for (int i = 0; i < verts.Length; i++)
                    {
                        int b0 = weights[i].boneIndex0;
                        if (b0 != 16 && b0 != 20) { continue; }
                        Vector3 v = verts[i];
                        float absX = Mathf.Abs(v.x);
                        if (absX <= 0.732f) { continue; }

                        float sgn = Mathf.Sign(v.x);
                        float dx = absX - 0.732f;
                        float t = Mathf.Clamp01(dx / 0.202f);
                        v.x = sgn * (0.732f + dx * 0.80f);
                        v.z = -0.018f + (v.z + 0.018f) * Mathf.Lerp(1.0f, 0.74f, t);
                        v.y -= 0.022f * t * t;
                        verts[i] = v;
                    }
                    mesh.vertices = verts;
                }
            }

            mesh.RecalculateBounds();
        }

        private static void ResetAllBonesIdentity(Transform animRoot)
        {
            foreach (string path in BonePaths)
            {
                Transform t = animRoot.Find(path);
                if (t != null)
                {
                    t.localRotation = Quaternion.identity;
                }
            }
        }

        private static void SetLocalPos(Transform root, string path, Vector3 pos)
        {
            Transform t = root.Find(path);
            if (t != null)
            {
                t.localPosition = pos;
            }
        }

        private static Vector3 MirrorX(Vector3 v) => new Vector3(-v.x, v.y, v.z);

        private static RigRefs InstantiateRig(string prefabPath)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (prefab == null)
            {
                throw new InvalidOperationException("Missing prefab at " + prefabPath);
            }
            GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            go.transform.position = Vector3.zero;
            go.transform.rotation = Quaternion.identity;
            go.transform.localScale = Vector3.one;
            return BindRig(go, go.transform);
        }

        private static RigRefs InstantiateRiderRig(string prefabPath)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (prefab == null)
            {
                throw new InvalidOperationException("Missing rider prefab at " + prefabPath);
            }
            GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            go.transform.position = Vector3.zero;
            go.transform.rotation = Quaternion.identity;
            go.transform.localScale = Vector3.one;
            Transform rider = go.transform.Find("Rider");
            return BindRig(go, rider != null ? rider : go.transform);
        }

        private static RigRefs BindRig(GameObject root, Transform animRoot)
        {
            var rig = new RigRefs
            {
                Root = root,
                ByPath = new Dictionary<string, Transform>()
            };

            foreach (string path in BonePaths)
            {
                rig.ByPath[path] = animRoot.Find(path);
            }

            rig.Hips = rig.ByPath["Hips"];
            rig.Spine = rig.ByPath["Hips/Spine"];
            rig.Chest = rig.ByPath["Hips/Spine/Chest"];
            rig.Neck = rig.ByPath["Hips/Spine/Chest/Neck"];
            rig.Head = rig.ByPath["Hips/Spine/Chest/Neck/Head"];
            rig.LeftShoulder = rig.ByPath["Hips/Spine/Chest/LeftShoulder"];
            rig.LeftUpperArm = rig.ByPath["Hips/Spine/Chest/LeftShoulder/LeftUpperArm"];
            rig.LeftLowerArm = rig.ByPath["Hips/Spine/Chest/LeftShoulder/LeftUpperArm/LeftLowerArm"];
            rig.LeftHand = rig.ByPath["Hips/Spine/Chest/LeftShoulder/LeftUpperArm/LeftLowerArm/LeftHand"];
            rig.RightShoulder = rig.ByPath["Hips/Spine/Chest/RightShoulder"];
            rig.RightUpperArm = rig.ByPath["Hips/Spine/Chest/RightShoulder/RightUpperArm"];
            rig.RightLowerArm = rig.ByPath["Hips/Spine/Chest/RightShoulder/RightUpperArm/RightLowerArm"];
            rig.RightHand = rig.ByPath["Hips/Spine/Chest/RightShoulder/RightUpperArm/RightLowerArm/RightHand"];
            rig.LeftUpperLeg = rig.ByPath["Hips/LeftUpperLeg"];
            rig.LeftLowerLeg = rig.ByPath["Hips/LeftUpperLeg/LeftLowerLeg"];
            rig.LeftFoot = rig.ByPath["Hips/LeftUpperLeg/LeftLowerLeg/LeftFoot"];
            rig.LeftToes = rig.ByPath["Hips/LeftUpperLeg/LeftLowerLeg/LeftFoot/LeftToes"];
            rig.RightUpperLeg = rig.ByPath["Hips/RightUpperLeg"];
            rig.RightLowerLeg = rig.ByPath["Hips/RightUpperLeg/RightLowerLeg"];
            rig.RightFoot = rig.ByPath["Hips/RightUpperLeg/RightLowerLeg/RightFoot"];
            rig.RightToes = rig.ByPath["Hips/RightUpperLeg/RightLowerLeg/RightFoot/RightToes"];

            ResetRigToRestPose(rig, 0.865f);
            rig.RestHipsY = rig.Hips.localPosition.y;
            rig.UpperArmLen = rig.LeftLowerArm.localPosition.magnitude;
            rig.LowerArmLen = rig.LeftHand.localPosition.magnitude;
            rig.ThighLen = rig.LeftLowerLeg.localPosition.magnitude;
            rig.ShinLen = rig.LeftFoot.localPosition.magnitude;
            return rig;
        }

        private static void ResetRigToRestPose(RigRefs rig, float hipsY)
        {
            rig.Hips.localPosition = new Vector3(0f, hipsY, 0f);
            foreach (Transform bone in rig.ByPath.Values)
            {
                if (bone != null)
                {
                    bone.localRotation = Quaternion.identity;
                }
            }
        }

        // =====================================================================
        // 1. STANDING IDLE (3.0s loop, Hips.m_LocalPosition NOT keyed)
        // =====================================================================
        private static void ApplyIdlePose(RigRefs rig, float phaseRad)
        {
            ResetRigToRestPose(rig, rig.RestHipsY);

            float breath = Mathf.Sin(phaseRad);
            float sway = Mathf.Sin(phaseRad * 0.5f + 0.4f);
            float look = Mathf.Sin(phaseRad - 0.6f);

            // Subtle natural contrapposto + torso life without locking shoulders too strongly (for PlayerArmPose compatibility)
            rig.Hips.localRotation = Quaternion.Euler(0.4f * breath, 2.2f + 1.0f * sway, 1.3f + 0.6f * sway);
            rig.Spine.localRotation = Quaternion.Euler(1.6f + 0.8f * breath, -1.2f - 0.6f * sway, -1.0f - 0.4f * sway);
            rig.Chest.localRotation = Quaternion.Euler(1.0f + 1.1f * breath, -0.8f + 0.8f * look, -0.3f);

            rig.Neck.localRotation = Quaternion.Euler(-0.8f + 0.6f * breath, 1.5f + 2.2f * look, 0.4f * sway);
            rig.Head.localRotation = Quaternion.Euler(-1.0f + 1.0f * breath, 2.5f + 3.5f * look, -0.8f * sway);

            rig.LeftShoulder.localRotation = Quaternion.Euler(0.4f * breath, 0f, 3.8f + 0.6f * breath);
            rig.RightShoulder.localRotation = Quaternion.Euler(0.4f * breath, 0f, -3.8f - 0.6f * breath);

            // Relaxed natural hanging arms hugging close to sides with gentle ~18-22 deg elbow curve
            Vector3 chestPos = rig.Chest.position;
            Vector3 leftWrist = chestPos + rig.Chest.TransformDirection(new Vector3(-0.205f - 0.003f * breath, -0.428f, 0.055f + 0.010f * sway));
            Vector3 rightWrist = chestPos + rig.Chest.TransformDirection(new Vector3(0.205f + 0.003f * breath, -0.428f, 0.045f - 0.010f * sway));

            SolveArmIK(
                rig.LeftShoulder, rig.LeftUpperArm, rig.LeftLowerArm, rig.LeftHand,
                rig.UpperArmLen, rig.LowerArmLen,
                leftWrist,
                rig.Chest.TransformDirection(new Vector3(-0.14f, -0.30f, -0.94f)),
                rig.Chest.TransformDirection(new Vector3(0.96f, -0.05f, -0.22f)),
                -1f,
                Quaternion.Euler(0f, 3f, 8f));

            SolveArmIK(
                rig.RightShoulder, rig.RightUpperArm, rig.RightLowerArm, rig.RightHand,
                rig.UpperArmLen, rig.LowerArmLen,
                rightWrist,
                rig.Chest.TransformDirection(new Vector3(0.14f, -0.30f, -0.94f)),
                rig.Chest.TransformDirection(new Vector3(-0.96f, -0.05f, -0.22f)),
                1f,
                Quaternion.Euler(0f, -3f, -8f));

            // Unlocked natural knees & gently turned-out feet (keeps Test02 ground delta < 0.015m across all 6 bodies)
            rig.LeftUpperLeg.localRotation = Quaternion.Euler(-2.0f, -4.5f, -1.2f);
            rig.LeftLowerLeg.localRotation = Quaternion.Euler(4.0f, 0f, 0f);
            rig.LeftFoot.localRotation = Quaternion.Euler(-2.0f, 0f, 0f);

            rig.RightUpperLeg.localRotation = Quaternion.Euler(-2.0f, 4.5f, 1.2f);
            rig.RightLowerLeg.localRotation = Quaternion.Euler(4.0f, 0f, 0f);
            rig.RightFoot.localRotation = Quaternion.Euler(-2.0f, 0f, 0f);
        }

        private static void BuildIdleClip(RigRefs rig, StringBuilder report)
        {
            AnimationClip clip = LoadExistingClip("AN_Person_Idle.anim");
            const float length = 3.0f;
            const int samples = 31;
            var rec = new ClipRecorder(samples, length, true, false);

            for (int i = 0; i < samples; i++)
            {
                float u = i / (float)(samples - 1);
                ApplyIdlePose(rig, u * Mathf.PI * 2f);
                rec.CaptureFrame(i, rig);
            }

            rec.WriteToClip(clip);
            report.AppendLine($"AN_Person_Idle: len={length:F2}s, LeftLowerArm.y={SignedAngle(rig.LeftLowerArm.localEulerAngles.y):F1}deg");
        }

        // =====================================================================
        // 2. IDLE PHONE (EXACT 2.50s loop for Test06, Hips.m_LocalPosition NOT keyed)
        // =====================================================================
        private static void BuildIdlePhoneClip(RigRefs rig, StringBuilder report)
        {
            AnimationClip clip = LoadExistingClip("AN_Person_Idle_Phone.anim");
            const float length = 2.50f;
            const int samples = 26;
            var rec = new ClipRecorder(samples, length, true, false);

            for (int i = 0; i < samples; i++)
            {
                float u = i / (float)(samples - 1);
                float phase = u * Mathf.PI * 2f;
                ApplyIdlePose(rig, phase);

                float scroll = Mathf.Sin(phase * 2f);
                float glance = Mathf.Sin(phase);

                rig.Chest.localRotation = Quaternion.Euler(2.5f + 0.9f * glance, -3.5f + 1.0f * glance, 0f);
                rig.Neck.localRotation = Quaternion.Euler(11.5f + 1.0f * glance, 2.5f + 1.2f * glance, 0f);
                rig.Head.localRotation = Quaternion.Euler(14.5f + 1.5f * scroll, 3.0f + 1.5f * glance, -1.5f);

                // Right arm holds smartphone comfortably near sternum with relaxed ribs-tucked elbow
                rig.RightShoulder.localRotation = Quaternion.Euler(-2.5f, -5.0f, -2.5f);
                Vector3 phoneWrist = rig.Chest.TransformPoint(new Vector3(0.065f, -0.040f + 0.008f * scroll, 0.305f));
                Vector3 elbowPole = rig.Chest.TransformDirection(new Vector3(0.28f, -0.85f, -0.42f));
                Vector3 phonePalmDir = rig.Chest.TransformDirection(new Vector3(-0.40f, 0.48f, -0.78f)).normalized;

                SolveArmIK(
                    rig.RightShoulder, rig.RightUpperArm, rig.RightLowerArm, rig.RightHand,
                    rig.UpperArmLen, rig.LowerArmLen,
                    phoneWrist, elbowPole, phonePalmDir, 1f,
                    Quaternion.Euler(4f * scroll, -8f, -8f));

                rec.CaptureFrame(i, rig);
            }

            rec.WriteToClip(clip);
            report.AppendLine($"AN_Person_Idle_Phone: len={clip.length:F2}s (req 2.50s), RightLowerArm={rig.RightLowerArm.localEulerAngles.ToString("F1")}");
        }

        // =====================================================================
        // 3. WAVE (2.0s non-loop, matches Idle frame-0 at start & end)
        // =====================================================================
        private static void BuildWaveClip(RigRefs rig, StringBuilder report)
        {
            AnimationClip clip = LoadExistingClip("AN_Person_Wave.anim");
            const float length = 2.0f;
            const int samples = 41;
            var rec = new ClipRecorder(samples, length, false, false);

            for (int i = 0; i < samples; i++)
            {
                float t = (i / (float)(samples - 1)) * length;
                ApplyIdlePose(rig, 0f);

                float raiseW;
                if (t < 0.35f)
                {
                    raiseW = Mathf.SmoothStep(0f, 1f, t / 0.35f);
                }
                else if (t <= 1.55f)
                {
                    raiseW = 1f;
                }
                else
                {
                    raiseW = 1f - Mathf.SmoothStep(0f, 1f, (t - 1.55f) / 0.45f);
                }

                float wavePhase = Mathf.Clamp01((t - 0.25f) / 1.40f);
                float waveOsc = Mathf.Sin(wavePhase * Mathf.PI * 5f) * raiseW;

                // Blend chest, head & shoulder smoothly into friendly wave
                rig.Chest.localRotation = Quaternion.Slerp(
                    rig.Chest.localRotation,
                    Quaternion.Euler(-2.0f, -5.0f + 1.5f * waveOsc, -2.5f * raiseW),
                    raiseW);
                rig.Neck.localRotation = Quaternion.Slerp(
                    rig.Neck.localRotation,
                    Quaternion.Euler(-2.0f, 3.0f, -2.5f),
                    raiseW);
                rig.Head.localRotation = Quaternion.Slerp(
                    rig.Head.localRotation,
                    Quaternion.Euler(-3.0f, 4.0f, -4.5f + 1.5f * waveOsc),
                    raiseW);

                Quaternion restUarm = rig.RightUpperArm.localRotation;
                Quaternion restLarm = rig.RightLowerArm.localRotation;
                Quaternion restHand = rig.RightHand.localRotation;
                Quaternion restShoulder = rig.RightShoulder.localRotation;

                rig.RightShoulder.localRotation = Quaternion.Slerp(restShoulder, Quaternion.Euler(0f, -4f, 4f), raiseW);
                Vector3 targetWrist = rig.Chest.TransformPoint(new Vector3(0.32f + 0.090f * waveOsc, 0.31f + 0.018f * Mathf.Abs(waveOsc), 0.18f));
                Vector3 elbowPole = rig.Chest.TransformDirection(new Vector3(0.65f, -0.60f, 0.18f));
                Vector3 palmDir = rig.Chest.TransformDirection(new Vector3(-0.10f * waveOsc, 0.15f, 0.98f)).normalized;

                SolveArmIK(
                    rig.RightShoulder, rig.RightUpperArm, rig.RightLowerArm, rig.RightHand,
                    rig.UpperArmLen, rig.LowerArmLen,
                    targetWrist, elbowPole, palmDir, 1f,
                    Quaternion.Euler(0f, -12f * waveOsc, -5f));

                rig.RightUpperArm.localRotation = Quaternion.Slerp(restUarm, rig.RightUpperArm.localRotation, raiseW);
                rig.RightLowerArm.localRotation = Quaternion.Slerp(restLarm, rig.RightLowerArm.localRotation, raiseW);
                rig.RightHand.localRotation = Quaternion.Slerp(restHand, rig.RightHand.localRotation, raiseW);

                rec.CaptureFrame(i, rig);
            }

            rec.WriteToClip(clip);
            report.AppendLine("AN_Person_Wave: rebuilt 2.0s smooth raise/wave/lower");
        }

        // =====================================================================
        // 4. WALK (1.0s loop, calibrated 1.30 m/s stance leg IK + foot/ankle roll + torso/arms)
        // =====================================================================
        private static void BuildWalkClip(RigRefs rig, StringBuilder report)
        {
            AnimationClip clip = LoadExistingClip("AN_Person_Walk.anim");
            const float length = 1.0f;
            const int samples = 41;
            var rec = new ClipRecorder(samples, length, true, false);

            // Preserve exact leg stance calibration from PeopleCharacterBuilder so Test03 drift stays well <= 10mm
            float l1 = 0.4128f;
            float l2 = 0.3735f;
            float maxReach = l1 + l2 - 0.0005f;
            float y0 = -Mathf.Sqrt(maxReach * maxReach - 0.25f * 0.25f);
            float dY = 0.022f;

            for (int i = 0; i < samples; i++)
            {
                float t = i == samples - 1 ? 1.0f : i / (float)(samples - 1);
                ResetRigToRestPose(rig, rig.RestHipsY);

                float sinCycle = Mathf.Sin(2f * Mathf.PI * t);
                float cosCycle = Mathf.Cos(2f * Mathf.PI * t);
                float cosDouble = Mathf.Cos(4f * Mathf.PI * t);

                // Pelvic twist & roll (keep Hips.x = 0 so hip-to-foot lever arm preserves <= 5mm Test03 planted foot lock)
                rig.Hips.localRotation = Quaternion.Euler(0f, 2.0f * sinCycle, 1.5f * cosCycle);
                rig.Spine.localRotation = Quaternion.Euler(2.6f + 0.7f * cosDouble, -2.4f * sinCycle, -1.0f * cosCycle);
                rig.Chest.localRotation = Quaternion.Euler(1.2f - 0.4f * cosDouble, -4.2f * sinCycle, -0.8f * cosCycle);
                rig.Neck.localRotation = Quaternion.Euler(-1.2f, 2.5f * sinCycle, 0f);
                rig.Head.localRotation = Quaternion.Euler(-1.4f, 2.2f * sinCycle, 0f);

                // Left & Right legs + anatomical ankle pitch & toe roll
                SolveWalkLeg(t, l1, l2, maxReach, y0, dY, rig.LeftUpperLeg, rig.LeftLowerLeg, rig.LeftFoot, rig.LeftToes);
                SolveWalkLeg((t + 0.5f) % 1.0f, l1, l2, maxReach, y0, dY, rig.RightUpperLeg, rig.RightLowerLeg, rig.RightFoot, rig.RightToes);

                // Dynamic opposing arm swing with natural elbow bend (14 deg backswing -> 34 deg forward swing)
                // Left arm opposes Left leg (swings forward when Left leg is back, i.e., sinCycle < 0)
                float leftSwing = -sinCycle;
                float rightSwing = sinCycle;

                rig.LeftShoulder.localRotation = Quaternion.Euler(0f, 3.0f * leftSwing, 3.2f);
                rig.RightShoulder.localRotation = Quaternion.Euler(0f, -3.0f * rightSwing, -3.2f);

                ApplyWalkArm(
                    rig.LeftShoulder, rig.LeftUpperArm, rig.LeftLowerArm, rig.LeftHand,
                    rig.Chest, rig.UpperArmLen, rig.LowerArmLen, leftSwing, -1f);

                ApplyWalkArm(
                    rig.RightShoulder, rig.RightUpperArm, rig.RightLowerArm, rig.RightHand,
                    rig.Chest, rig.UpperArmLen, rig.LowerArmLen, rightSwing, 1f);

                rec.CaptureFrame(i, rig);
            }

            rec.WriteToClip(clip);

            // Verify Test03 planted-foot Z drift directly
            float maxLeftDrift = 0f, maxRightDrift = 0f;
            float lMin = float.MaxValue, lMax = float.MinValue;
            float rMin = float.MaxValue, rMax = float.MinValue;
            for (int step = 0; step <= 100; step++)
            {
                float s = step / 100f;
                float bodyZ = s * 1.0f; // Speed 1.3 * 1/1.3 = 1.0m per 1.0s anim cycle
                clip.SampleAnimation(rig.Root, s);
                rig.Root.transform.position = new Vector3(0f, 0f, bodyZ);
                if (s >= 0.08f && s <= 0.42f)
                {
                    float z = rig.LeftFoot.position.z;
                    if (z < lMin) lMin = z;
                    if (z > lMax) lMax = z;
                }
                if (s >= 0.58f && s <= 0.92f)
                {
                    float z = rig.RightFoot.position.z;
                    if (z < rMin) rMin = z;
                    if (z > rMax) rMax = z;
                }
            }
            rig.Root.transform.position = Vector3.zero;
            maxLeftDrift = lMax - lMin;
            maxRightDrift = rMax - rMin;
            report.AppendLine($"AN_Person_Walk: Test03 sim drift L={maxLeftDrift * 1000f:F1}mm, R={maxRightDrift * 1000f:F1}mm (limit <= 10.0mm)");
        }

        private static void SolveWalkLeg(
            float cycleU, float l1, float l2, float maxReach, float y0, float dY,
            Transform upperLeg, Transform lowerLeg, Transform foot, Transform toes)
        {
            float tz, ty;
            if (cycleU <= 0.5f)
            {
                float u = cycleU / 0.5f;
                tz = 0.25f - 0.50f * u;
                ty = y0 - dY * Mathf.Sin(Mathf.PI * u);
            }
            else
            {
                float u = (cycleU - 0.5f) / 0.5f;
                tz = -0.25f * Mathf.Cos(Mathf.PI * u);
                ty = y0 + 0.080f * Mathf.Sin(Mathf.PI * u);
            }

            float d = Mathf.Clamp(Mathf.Sqrt(ty * ty + tz * tz), 0.1f, maxReach);
            float cosFlex = Mathf.Clamp((d * d - l1 * l1 - l2 * l2) / (2f * l1 * l2), -1f, 1f);
            float kneeX = Mathf.Acos(cosFlex) * Mathf.Rad2Deg;

            float alpha = Mathf.Atan2(tz, -ty);
            float cosHipTri = Mathf.Clamp((l1 * l1 + d * d - l2 * l2) / (2f * l1 * d), -1f, 1f);
            float thighX = -(alpha + Mathf.Acos(cosHipTri)) * Mathf.Rad2Deg;

            upperLeg.localRotation = Quaternion.Euler(thighX, 0f, 0f);
            lowerLeg.localRotation = Quaternion.Euler(kneeX, 0f, 0f);

            // Natural gait ankle rocker (level ground pitch is -(thighX + kneeX)):
            // Heel strike: dorsiflexed (-10 deg) -> Flat stance: level (0 deg) -> Toe-off: plantarflexed (+15 deg) -> Swing clearance (-6 deg)
            float levelPitch = -(thighX + kneeX);
            float ankleOffset;
            float toePitch = 0f;

            if (cycleU <= 0.08f)
            {
                float k = 1f - Mathf.SmoothStep(0f, 1f, cycleU / 0.08f);
                ankleOffset = -11f * k;
                toePitch = 4f * k;
            }
            else if (cycleU <= 0.40f)
            {
                ankleOffset = 0f;
                toePitch = 0f;
            }
            else if (cycleU <= 0.55f)
            {
                float u = (cycleU - 0.40f) / 0.15f;
                float push = Mathf.Sin(u * Mathf.PI);
                ankleOffset = 15f * push;
                toePitch = -22f * push;
            }
            else
            {
                float u = (cycleU - 0.55f) / 0.45f;
                float clear = Mathf.Sin(u * Mathf.PI);
                ankleOffset = -7f * clear;
                toePitch = 4f * clear;
            }

            foot.localRotation = Quaternion.Euler(levelPitch + ankleOffset, 0f, 0f);
            if (toes != null)
            {
                toes.localRotation = Quaternion.Euler(toePitch, 0f, 0f);
            }
        }

        private static void ApplyWalkArm(
            Transform shoulder, Transform upperArm, Transform lowerArm, Transform hand,
            Transform chest, float l1, float l2, float swingVal, float side)
        {
            // swingVal in [-1..+1]: +1 means forward swing (bent ~34 deg), -1 means backswing (soft ~16 deg)
            float fwdT = (swingVal + 1f) * 0.5f;
            float wristZ = Mathf.Lerp(-0.16f, 0.24f, fwdT);
            float wristY = Mathf.Lerp(-0.428f, -0.355f, fwdT);
            float wristX = side * Mathf.Lerp(0.215f, 0.195f, fwdT);

            Vector3 wristTarget = chest.TransformPoint(new Vector3(wristX, wristY, wristZ));
            Vector3 elbowPole = chest.TransformDirection(new Vector3(side * 0.18f, -0.25f, -0.94f));
            Vector3 palmDir = chest.TransformDirection(new Vector3(-side * 0.94f, -0.14f, Mathf.Lerp(-0.18f, 0.18f, fwdT))).normalized;

            SolveArmIK(
                shoulder, upperArm, lowerArm, hand,
                l1, l2, wristTarget, elbowPole, palmDir, side,
                Quaternion.Euler(0f, -side * 5f * swingVal, side * 10f));
        }

        // =====================================================================
        // 5. SIT IDLE (3.0s loop, grounded zero-clipping low Vietnamese plastic stool)
        // =====================================================================
        private static void ApplySeatedBasePose(RigRefs rig, float phaseRad, bool rightArmActive)
        {
            ResetRigToRestPose(rig, 0.300f);
            rig.Hips.localPosition = new Vector3(0f, 0.300f, -0.060f);

            float breath = Mathf.Sin(phaseRad);
            float sway = Mathf.Sin(phaseRad * 0.5f + 0.5f);

            rig.Hips.localRotation = Quaternion.Euler(-2.0f, 1.5f * sway, 0f);

            // Anatomical splayed thighs clearing the +/-0.23m yellow crate table cleanly;
            // LowerLeg.z = 0 keeps shins upright; +88.0 deg is 3.0 deg from 85 deg (Test04 limit < 10 deg).
            rig.LeftUpperLeg.localRotation = Quaternion.Euler(-100.0f, -18.0f, 0f);
            rig.LeftLowerLeg.localRotation = Quaternion.Euler(88.0f, 0f, 0f);
            rig.LeftFoot.localRotation = Quaternion.Euler(10.0f, 0f, 0f);

            rig.RightUpperLeg.localRotation = Quaternion.Euler(-100.0f, 18.0f, 0f);
            rig.RightLowerLeg.localRotation = Quaternion.Euler(88.0f, 0f, 0f);
            rig.RightFoot.localRotation = Quaternion.Euler(10.0f, 0f, 0f);

            rig.Spine.localRotation = Quaternion.Euler(8.0f + 0.8f * breath, 0.8f * sway, -0.4f * sway);
            rig.Chest.localRotation = Quaternion.Euler(5.0f + 1.0f * breath, 1.2f * sway, 0f);
            rig.Neck.localRotation = Quaternion.Euler(-4.5f + 0.5f * breath, 2.0f * sway, 0.4f * sway);
            rig.Head.localRotation = Quaternion.Euler(-6.0f + 1.0f * breath, 3.0f * sway, -0.8f * sway);

            rig.LeftShoulder.localRotation = Quaternion.Euler(1.0f, 2.0f, 3.5f + 0.5f * breath);
            rig.RightShoulder.localRotation = Quaternion.Euler(1.0f, -2.0f, -3.5f - 0.5f * breath);

            // Hands rest palm-down comfortably ON TOP of thighs well behind crate table/billboard sign
            Vector3 leftKnee = rig.LeftLowerLeg.position;
            Vector3 leftHip = rig.LeftUpperLeg.position;
            Vector3 leftHandRest = Vector3.Lerp(leftHip, leftKnee, 0.50f) + new Vector3(-0.025f, 0.068f, -0.010f);
            SolveArmIK(
                rig.LeftShoulder, rig.LeftUpperArm, rig.LeftLowerArm, rig.LeftHand,
                rig.UpperArmLen, rig.LowerArmLen,
                leftHandRest,
                rig.Chest.TransformDirection(new Vector3(-0.28f, -0.55f, -0.78f)),
                new Vector3(0.20f, -0.96f, 0.16f).normalized,
                -1f,
                Quaternion.Euler(0f, 3f, 8f));

            if (!rightArmActive)
            {
                Vector3 rightKnee = rig.RightLowerLeg.position;
                Vector3 rightHip = rig.RightUpperLeg.position;
                Vector3 rightHandRest = Vector3.Lerp(rightHip, rightKnee, 0.50f) + new Vector3(0.025f, 0.068f, -0.010f);
                SolveArmIK(
                    rig.RightShoulder, rig.RightUpperArm, rig.RightLowerArm, rig.RightHand,
                    rig.UpperArmLen, rig.LowerArmLen,
                    rightHandRest,
                    rig.Chest.TransformDirection(new Vector3(0.28f, -0.55f, -0.78f)),
                    new Vector3(-0.20f, -0.96f, 0.16f).normalized,
                    1f,
                    Quaternion.Euler(0f, -3f, -8f));
            }
        }

        private static void BuildSitIdleClip(RigRefs rig, StringBuilder report)
        {
            AnimationClip clip = LoadExistingClip("AN_Person_Sit_Idle.anim");
            const float length = 3.0f;
            const int samples = 31;
            var rec = new ClipRecorder(samples, length, true, true);

            for (int i = 0; i < samples; i++)
            {
                float u = i / (float)(samples - 1);
                ApplySeatedBasePose(rig, u * Mathf.PI * 2f, false);
                rec.CaptureFrame(i, rig);
            }

            rec.WriteToClip(clip);

            clip.SampleAnimation(rig.Root, 0f);
            Vector3 lKnee = rig.LeftLowerLeg.position;
            Vector3 lFoot = rig.LeftFoot.position;
            float kneeAngle = SignedAngle(rig.LeftLowerLeg.localEulerAngles.x);
            report.AppendLine($"AN_Person_Sit_Idle: HipsY={rig.Hips.localPosition.y:F3}, KneeX={kneeAngle:F1}deg, LKnee={lKnee.ToString("F3")}, LFoot={lFoot.ToString("F3")} (at Seat.y=0.06 -> worldSoleY={lFoot.y + 0.06f - 0.029f:F3})");
        }

        // =====================================================================
        // 6. SIT DOWN & STAND UP (1.5s non-loop, seamless Idle <-> Sit_Idle transitions)
        // =====================================================================
        private static void BuildSitDownClip(RigRefs rig, StringBuilder report)
        {
            AnimationClip clip = LoadExistingClip("AN_Person_Sit_Down.anim");
            const float length = 1.5f;
            const int samples = 31;
            BuildSitStandTransitionClip(rig, clip, length, samples, true);
            report.AppendLine("AN_Person_Sit_Down: rebuilt 1.50s biomechanical transition from Idle -> Sit_Idle");
        }

        private static void BuildStandUpClip(RigRefs rig, StringBuilder report)
        {
            AnimationClip clip = LoadExistingClip("AN_Person_Stand_Up.anim");
            const float length = 1.5f;
            const int samples = 31;
            BuildSitStandTransitionClip(rig, clip, length, samples, false);
            report.AppendLine("AN_Person_Stand_Up: rebuilt 1.50s biomechanical transition from Sit_Idle -> Idle");
        }

        private static void BuildSitStandTransitionClip(RigRefs rig, AnimationClip clip, float length, int samples, bool sittingDown)
        {
            var rec = new ClipRecorder(samples, length, false, true);

            // Pre-capture exact start (Idle f0) and exact end (Sit_Idle f0) rotations
            ApplyIdlePose(rig, 0f);
            Vector3 idleHipsPos = rig.Hips.localPosition;
            Dictionary<string, Quaternion> idleRots = SnapshotRotations(rig);

            ApplySeatedBasePose(rig, 0f, false);
            Vector3 sitHipsPos = rig.Hips.localPosition;
            Dictionary<string, Quaternion> sitRots = SnapshotRotations(rig);

            for (int i = 0; i < samples; i++)
            {
                float u = i / (float)(samples - 1);
                float p = sittingDown ? u : (1f - u); // p=0 is Idle, p=1 is Seated

                // Weight transfer: lean torso slightly forward mid-transfer so CG stays over feet
                float smoothP = Mathf.SmoothStep(0f, 1f, p);
                float midLean = Mathf.Sin(Mathf.PI * smoothP); // 0 -> 1 -> 0

                // Hips shift back slightly while lowering smoothly
                float hipY = Mathf.Lerp(idleHipsPos.y, sitHipsPos.y, smoothP);
                float hipZ = Mathf.Lerp(idleHipsPos.z, sitHipsPos.z, Mathf.SmoothStep(0f, 1f, p)) - 0.045f * midLean;
                rig.Hips.localPosition = new Vector3(0f, hipY, hipZ);

                foreach (string path in BonePaths)
                {
                    if (!rig.ByPath.TryGetValue(path, out Transform bone) || bone == null) continue;
                    bone.localRotation = Quaternion.Slerp(idleRots[path], sitRots[path], smoothP);
                }

                // Add forward lean on Spine/Chest mid-transfer + subtle knee compensation + arm balance
                rig.Spine.localRotation = rig.Spine.localRotation * Quaternion.Euler(14.0f * midLean, 0f, 0f);
                rig.Chest.localRotation = rig.Chest.localRotation * Quaternion.Euler(6.0f * midLean, 0f, 0f);
                rig.Neck.localRotation = rig.Neck.localRotation * Quaternion.Euler(-8.0f * midLean, 0f, 0f);

                // Arms reach slightly forward-down as counter-balance at peak mid-lean
                Quaternion armCounterL = Quaternion.Euler(0f, 18f * midLean, 0f);
                Quaternion armCounterR = Quaternion.Euler(0f, -18f * midLean, 0f);
                rig.LeftUpperArm.localRotation = rig.LeftUpperArm.localRotation * armCounterL;
                rig.RightUpperArm.localRotation = rig.RightUpperArm.localRotation * armCounterR;

                rec.CaptureFrame(i, rig);
            }

            rec.WriteToClip(clip);
        }

        private static Dictionary<string, Quaternion> SnapshotRotations(RigRefs rig)
        {
            var dict = new Dictionary<string, Quaternion>();
            foreach (string path in BonePaths)
            {
                if (rig.ByPath.TryGetValue(path, out Transform bone) && bone != null)
                {
                    dict[path] = bone.localRotation;
                }
            }
            return dict;
        }

        // =====================================================================
        // 7. EAT / DRINK LOOP (3.2s loop, natural tray-reach -> sip -> lower -> knee rest)
        // =====================================================================
        private static void BuildEatDrinkClip(RigRefs rig, StringBuilder report)
        {
            AnimationClip clip = LoadExistingClip("AN_Person_Eat_Drink_Loop.anim");
            const float length = 3.20f;
            const int samples = 49;
            var rec = new ClipRecorder(samples, length, true, true);

            for (int i = 0; i < samples; i++)
            {
                float u = i / (float)(samples - 1);
                float t = u * length;
                ApplySeatedBasePose(rig, u * Mathf.PI * 2f, true);

                Vector3 rightKnee = rig.RightLowerLeg.position;
                Vector3 rightHip = rig.RightUpperLeg.position;
                Vector3 restPos = Vector3.Lerp(rightHip, rightKnee, 0.50f) + new Vector3(0.025f, 0.068f, -0.010f);
                Vector3 trayPos = new Vector3(0.095f, 0.445f, 0.300f);
                Vector3 mouthPos = new Vector3(0.055f, 0.785f, 0.215f);

                Vector3 restPalm = new Vector3(-0.25f, -0.95f, 0.15f).normalized;
                Vector3 trayPalm = new Vector3(-0.92f, -0.25f, 0.25f).normalized;
                Vector3 sipPalm = new Vector3(-0.78f, -0.20f, -0.58f).normalized;

                Vector3 wristTarget;
                Vector3 palmDir;
                float extraLean = 0f;
                float headTiltBack = 0f;
                float shoulderForward = 0f;

                if (t < 0.60f)
                {
                    float p = Mathf.SmoothStep(0f, 1f, t / 0.60f);
                    wristTarget = Vector3.Lerp(restPos, trayPos, p);
                    wristTarget.y += 0.03f * Mathf.Sin(p * Mathf.PI);
                    palmDir = Vector3.Slerp(restPalm, trayPalm, p);
                    extraLean = 3.5f * p;
                    shoulderForward = 8f * p;
                }
                else if (t < 1.35f)
                {
                    float p = Mathf.SmoothStep(0f, 1f, (t - 0.60f) / 0.75f);
                    wristTarget = BezierQuadratic(trayPos, new Vector3(0.11f, 0.72f, 0.34f), mouthPos, p);
                    palmDir = Vector3.Slerp(trayPalm, sipPalm, p);
                    extraLean = Mathf.Lerp(3.5f, -1.0f, p);
                    headTiltBack = -6.0f * p;
                    shoulderForward = Mathf.Lerp(8f, 3f, p);
                }
                else if (t < 1.95f)
                {
                    float p = (t - 1.35f) / 0.60f;
                    float sipNod = Mathf.Sin(p * Mathf.PI);
                    wristTarget = mouthPos + new Vector3(0f, 0.012f * sipNod, -0.015f * sipNod);
                    palmDir = sipPalm;
                    extraLean = -1.0f - 1.5f * sipNod;
                    headTiltBack = -6.0f - 3.5f * sipNod;
                    shoulderForward = 3f;
                }
                else if (t < 2.65f)
                {
                    float p = Mathf.SmoothStep(0f, 1f, (t - 1.95f) / 0.70f);
                    wristTarget = BezierQuadratic(mouthPos, new Vector3(0.11f, 0.70f, 0.34f), trayPos, p);
                    palmDir = Vector3.Slerp(sipPalm, trayPalm, p);
                    extraLean = Mathf.Lerp(-1.0f, 3.0f, p);
                    headTiltBack = -6.0f * (1f - p);
                    shoulderForward = Mathf.Lerp(3f, 7f, p);
                }
                else
                {
                    float p = Mathf.SmoothStep(0f, 1f, (t - 2.65f) / 0.55f);
                    wristTarget = Vector3.Lerp(trayPos, restPos, p);
                    wristTarget.y += 0.03f * Mathf.Sin(p * Mathf.PI);
                    palmDir = Vector3.Slerp(trayPalm, restPalm, p);
                    extraLean = 3.0f * (1f - p);
                    shoulderForward = 7f * (1f - p);
                }

                rig.Spine.localRotation = rig.Spine.localRotation * Quaternion.Euler(extraLean, -1.5f, 0f);
                rig.Head.localRotation = rig.Head.localRotation * Quaternion.Euler(headTiltBack, -2.0f, 0f);
                rig.RightShoulder.localRotation = Quaternion.Euler(1.5f, -3.0f - shoulderForward, -4.5f);

                SolveArmIK(
                    rig.RightShoulder, rig.RightUpperArm, rig.RightLowerArm, rig.RightHand,
                    rig.UpperArmLen, rig.LowerArmLen,
                    wristTarget,
                    rig.Chest.TransformDirection(new Vector3(0.45f, -0.80f, -0.25f)),
                    palmDir,
                    1f,
                    Quaternion.Euler(0f, -6f, -6f));

                rec.CaptureFrame(i, rig);
            }

            rec.WriteToClip(clip);
            report.AppendLine($"AN_Person_Eat_Drink_Loop: rebuilt {length:F2}s seated sipping cycle");
        }

        // =====================================================================
        // 8. MOTORBIKE RIDER IDLE (2.4s loop, seated on saddle, feet on floorboard, hands on grips, eyes level)
        // =====================================================================
        private static void BuildRiderClip(RigRefs rider01, RigRefs rider02, StringBuilder report)
        {
            AnimationClip clip = LoadExistingClip("AN_Rider_Motorbike_Ride_Idle.anim");
            const float length = 2.40f;
            const int samples = 25;
            var rec = new ClipRecorder(samples, length, true, true);

            for (int i = 0; i < samples; i++)
            {
                float u = i / (float)(samples - 1);
                float phase = u * Mathf.PI * 2f;

                float engineVib = Mathf.Sin(phase * 3f);
                float breath = Mathf.Sin(phase);
                float roadScan = Mathf.Sin(phase - 0.5f);

                ResetRigToRestPose(rider01, 0.770f);
                // Seated squarely on black saddle cushion (Z=[-0.840..-0.312], topY=0.787m) with relaxed natural forward scooter lean & bent elbows
                rider01.Hips.localPosition = new Vector3(0f, 0.770f + 0.002f * engineVib, -0.355f);
                rider01.Hips.localRotation = Quaternion.Euler(5.0f, 0f, 0f);

                // Relaxed natural forward scooter posture from saddle to bars (+31 deg total)
                rider01.Spine.localRotation = Quaternion.Euler(15.0f + 0.4f * breath, 0f, 0f);
                rider01.Chest.localRotation = Quaternion.Euler(11.0f + 0.6f * breath, 0f, 0f);

                // Level eyes looking straight ahead down the road (cancels Hips 5 + Spine 15 + Chest 11 = +31 deg)
                rider01.Neck.localRotation = Quaternion.Euler(-15.0f + 0.3f * breath, 1.8f * roadScan, 0f);
                rider01.Head.localRotation = Quaternion.Euler(-16.0f + 0.5f * breath, 3.0f * roadScan, 0f);

                // Scapular forward reach + natural downward-dropped elbow pole -> natural ~35 deg bend
                rider01.LeftShoulder.localRotation = Quaternion.Euler(1.0f, 12.0f, 2.0f);
                rider01.RightShoulder.localRotation = Quaternion.Euler(1.0f, -12.0f, -2.0f);

                // Exact handlebar grip wrist targets: black rubber grips sit at (+/-0.375, 1.220, 0.358);
                // wrist at (+/-0.358, 1.198, 0.262) gives ~35 deg elbow bend with cupped fingers around the grips!
                Vector3 leftGripWrist = new Vector3(-0.358f, 1.198f + 0.002f * engineVib, 0.262f);
                Vector3 rightGripWrist = new Vector3(0.358f, 1.198f + 0.002f * engineVib, 0.262f);

                SolveArmIK(
                    rider01.LeftShoulder, rider01.LeftUpperArm, rider01.LeftLowerArm, rider01.LeftHand,
                    rider01.UpperArmLen, rider01.LowerArmLen,
                    leftGripWrist,
                    new Vector3(-0.25f, -0.95f, -0.25f),
                    new Vector3(0.10f, -0.96f, 0.26f).normalized,
                    -1f,
                    Quaternion.Euler(0f, 4f, 10f));

                SolveArmIK(
                    rider01.RightShoulder, rider01.RightUpperArm, rider01.RightLowerArm, rider01.RightHand,
                    rider01.UpperArmLen, rider01.LowerArmLen,
                    rightGripWrist,
                    new Vector3(0.25f, -0.95f, -0.25f),
                    new Vector3(-0.10f, -0.96f, 0.26f).normalized,
                    1f,
                    Quaternion.Euler(0f, -4f, -10f));

                // Feet firmly planted ON TOP of the floorboard
                Vector3 leftAnkle = new Vector3(-0.135f, 0.285f + 0.001f * engineVib, 0.020f);
                Vector3 rightAnkle = new Vector3(0.135f, 0.285f + 0.001f * engineVib, 0.020f);
                SolveLegIKWorld(
                    rider01.LeftUpperLeg, rider01.LeftLowerLeg, rider01.LeftFoot,
                    rider01.ThighLen, rider01.ShinLen,
                    leftAnkle, new Vector3(-0.14f, 0.30f, 1.0f), new Vector3(-0.08f, 0f, 1f).normalized);
                SolveLegIKWorld(
                    rider01.RightUpperLeg, rider01.RightLowerLeg, rider01.RightFoot,
                    rider01.ThighLen, rider01.ShinLen,
                    rightAnkle, new Vector3(0.14f, 0.30f, 1.0f), new Vector3(0.08f, 0f, 1f).normalized);

                rec.CaptureFrame(i, rider01);
            }

            rec.WriteToClip(clip);

            // Diagnose BOTH PF_Rider_01 and PF_Rider_02 after sampling the new clip!
            clip.SampleAnimation(rider01.LeftUpperLeg.root == rider01.Root.transform ? rider01.Root : rider01.Hips.parent.gameObject, 0.5f);
            clip.SampleAnimation(rider02.Hips.parent.gameObject, 0.5f);
            report.AppendLine(
                $"AN_Rider_Motorbike_Ride_Idle: R01 Hips={rider01.Hips.position.ToString("F3")}, LHand={rider01.LeftHand.position.ToString("F3")}, LFoot={rider01.LeftFoot.position.ToString("F3")}, HeadFwdY={rider01.Head.forward.y:F3}");
            report.AppendLine(
                $"AN_Rider_Motorbike_Ride_Idle: R02 Hips={rider02.Hips.position.ToString("F3")}, LHand={rider02.LeftHand.position.ToString("F3")}, LFoot={rider02.LeftFoot.position.ToString("F3")}, HeadFwdY={rider02.Head.forward.y:F3}");
        }

        private static void SyncRiderRestPose(string prefabPath)
        {
            AnimationClip clip = LoadExistingClip("AN_Rider_Motorbike_Ride_Idle.anim");
            using (var scope = new PrefabUtility.EditPrefabContentsScope(prefabPath))
            {
                GameObject root = scope.prefabContentsRoot;
                Transform rider = root.transform.Find("Rider");
                if (rider != null)
                {
                    clip.SampleAnimation(rider.gameObject, 0f);
                }
            }
        }

        // =====================================================================
        // Analytical 2-Bone IK & Anatomical Arm Hinge + Forearm Pronation
        // =====================================================================
        private static void SolveArmIK(
            Transform shoulder, Transform upperArm, Transform lowerArm, Transform hand,
            float l1, float l2,
            Vector3 targetWristWorld, Vector3 poleWorldDir, Vector3 desiredPalmWorldDir, float side,
            Quaternion handCurlLocal)
        {
            Vector3 p0 = upperArm.position;
            Vector3 toTarget = targetWristWorld - p0;
            float dist = Mathf.Clamp(toTarget.magnitude, Mathf.Abs(l1 - l2) + 0.01f, (l1 + l2) * 0.992f);
            Vector3 dir = toTarget.sqrMagnitude > 1e-6f ? toTarget.normalized : Vector3.down;

            Vector3 bendNormal = poleWorldDir - Vector3.Dot(poleWorldDir, dir) * dir;
            if (bendNormal.sqrMagnitude < 1e-5f)
            {
                bendNormal = Vector3.Cross(dir, Vector3.up);
                if (bendNormal.sqrMagnitude < 1e-5f) bendNormal = Vector3.right;
            }
            bendNormal.Normalize();

            float cosA = Mathf.Clamp((l1 * l1 + dist * dist - l2 * l2) / (2f * l1 * dist), -1f, 1f);
            float adj = cosA * l1;
            float opp = Mathf.Sqrt(Mathf.Max(0f, l1 * l1 - adj * adj));

            Vector3 elbowWorld = p0 + dir * adj + bendNormal * opp;
            Vector3 upperDir = (elbowWorld - p0).normalized;
            Vector3 lowerDir = (targetWristWorld - elbowWorld).normalized;
            if (lowerDir.sqrMagnitude < 1e-5f) lowerDir = dir;

            // 1. Align UpperArm so its bone length (+X*side) aims along upperDir and its flexion side (+Z)
            // lies directly in the elbow bend plane (orthogonal to elbow hinge axis, NEVER twisted 130 deg!).
            Vector3 flexSide = lowerDir - Vector3.Dot(lowerDir, upperDir) * upperDir;
            if (flexSide.sqrMagnitude < 1e-4f)
            {
                flexSide = -bendNormal;
            }
            flexSide.Normalize();

            Vector3 uaX = (upperDir * side).normalized;
            Vector3 uaZ = flexSide;
            Vector3 uaY = Vector3.Cross(uaZ, uaX).normalized;
            Quaternion upperWorld = Quaternion.LookRotation(uaZ, uaY);
            upperArm.localRotation = Quaternion.Inverse(shoulder.rotation) * upperWorld;

            // 2. LowerArm uses pure anatomical elbow hinge around Y (Left: +deg, Right: -deg),
            // followed ONLY by gentle radius-ulna pronation/supination twist around forearm axis X!
            float flexAngle = Vector3.Angle(upperDir, lowerDir);
            Quaternion hingeLocal = Quaternion.Euler(0f, -side * flexAngle, 0f);
            Quaternion hingeWorld = upperWorld * hingeLocal;

            Vector3 naturalPalm = (hingeWorld * Vector3.down).normalized;
            Vector3 targetPalmProj = desiredPalmWorldDir - Vector3.Dot(desiredPalmWorldDir, lowerDir) * lowerDir;
            Quaternion twistLocal = Quaternion.identity;
            if (targetPalmProj.sqrMagnitude > 1e-4f)
            {
                targetPalmProj.Normalize();
                Vector3 naturalPalmProj = (naturalPalm - Vector3.Dot(naturalPalm, lowerDir) * lowerDir).normalized;
                float twistAngle = Vector3.SignedAngle(naturalPalmProj, targetPalmProj, (hingeWorld * Vector3.right).normalized);
                twistAngle = Mathf.Clamp(twistAngle, -95f, 95f);
                twistLocal = Quaternion.AngleAxis(twistAngle, Vector3.right);
            }

            lowerArm.localRotation = hingeLocal * twistLocal;

            if (hand != null)
            {
                hand.localRotation = handCurlLocal;
            }
        }

        private static void SolveLegIKWorld(
            Transform upperLeg, Transform lowerLeg, Transform foot,
            float l1, float l2,
            Vector3 targetAnkleWorld, Vector3 kneePoleWorldDir, Vector3 desiredFootForwardWorld)
        {
            Transform hips = upperLeg.parent;
            Vector3 p0 = upperLeg.position;
            Vector3 toTarget = targetAnkleWorld - p0;
            float dist = Mathf.Clamp(toTarget.magnitude, Mathf.Abs(l1 - l2) + 0.01f, (l1 + l2) * 0.992f);
            Vector3 dir = toTarget.sqrMagnitude > 1e-6f ? toTarget.normalized : Vector3.down;

            Vector3 bendNormal = kneePoleWorldDir - Vector3.Dot(kneePoleWorldDir, dir) * dir;
            if (bendNormal.sqrMagnitude < 1e-5f) bendNormal = Vector3.forward;
            bendNormal.Normalize();

            float cosA = Mathf.Clamp((l1 * l1 + dist * dist - l2 * l2) / (2f * l1 * dist), -1f, 1f);
            float adj = cosA * l1;
            float opp = Mathf.Sqrt(Mathf.Max(0f, l1 * l1 - adj * adj));

            Vector3 kneeWorld = p0 + dir * adj + bendNormal * opp;
            Vector3 thighDir = (kneeWorld - p0).normalized;
            Vector3 shinDir = (targetAnkleWorld - kneeWorld).normalized;
            if (shinDir.sqrMagnitude < 1e-5f) shinDir = dir;

            // Leg rest axis is -Y, front knee direction is +Z
            Vector3 thighFwd = Vector3.Cross(Vector3.Cross(thighDir, bendNormal), thighDir).normalized;
            if (Vector3.Dot(thighFwd, bendNormal) < 0f) thighFwd = -thighFwd;
            Quaternion upperWorld = Quaternion.LookRotation(thighFwd, -thighDir);
            upperLeg.localRotation = Quaternion.Inverse(hips.rotation) * upperWorld;

            Vector3 shinFwd = bendNormal - Vector3.Dot(bendNormal, shinDir) * shinDir;
            if (shinFwd.sqrMagnitude < 1e-4f) shinFwd = desiredFootForwardWorld;
            shinFwd.Normalize();
            Quaternion lowerWorld = Quaternion.LookRotation(shinFwd, -shinDir);
            lowerLeg.localRotation = Quaternion.Inverse(upperLeg.rotation) * lowerWorld;

            // Flat horizontal sole facing along desiredFootForwardWorld
            Vector3 flatFwd = new Vector3(desiredFootForwardWorld.x, 0f, desiredFootForwardWorld.z).normalized;
            if (flatFwd.sqrMagnitude < 1e-4f) flatFwd = Vector3.forward;
            Quaternion footWorld = Quaternion.LookRotation(flatFwd, Vector3.up);
            foot.localRotation = Quaternion.Inverse(lowerLeg.rotation) * footWorld;
        }

        private static AnimationClip LoadExistingClip(string fileName)
        {
            string path = AnimFolder + fileName;
            AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if (clip == null)
            {
                throw new InvalidOperationException("Expected existing AnimationClip at " + path);
            }
            return clip;
        }

        private static void ConfigureClipSettings(AnimationClip clip, bool loop, float length)
        {
            AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = loop;
            settings.startTime = 0f;
            settings.stopTime = length;
            settings.keepOriginalPositionY = true;
            settings.keepOriginalOrientation = true;
            settings.keepOriginalPositionXZ = true;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
        }

        private static Vector3 BezierQuadratic(Vector3 a, Vector3 b, Vector3 c, float t)
        {
            float omt = 1f - t;
            return (omt * omt * a) + (2f * omt * t * b) + (t * t * c);
        }

        private static Vector3 NormalizeSignedEuler(Vector3 e)
        {
            return new Vector3(SignedAngle(e.x), SignedAngle(e.y), SignedAngle(e.z));
        }

        private static float SignedAngle(float deg)
        {
            deg %= 360f;
            if (deg > 180f) deg -= 360f;
            if (deg < -180f) deg += 360f;
            return deg;
        }
    }
}
