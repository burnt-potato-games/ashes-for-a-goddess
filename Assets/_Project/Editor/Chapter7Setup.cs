// AI-assisted: Claude Code, 01.12.2026, Chapter 7 The Pyre in Palace (level-design §10): six soul embers at the places of each chapter's memory, a ghost look (desaturated, dark edges) only in Chapter 7, and the ambient servants hidden; guards and characters are off by the chapter rules (Phase 13 / Ch7). Reviewed by: pending.
using Ashes.Core;
using Ashes.Gameplay;
using Ashes.Level;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace Ashes.EditorTools
{
    /// <summary>Ashes &gt; Level &gt; Set Up Chapter 7 (Palace). Run after Chapters 4–6. Safe to run again (replaces "Chapter7").</summary>
    public static class Chapter7Setup
    {
        private const string PalacePath = "Assets/_Project/Scenes/Palace.unity";
        private const string MaterialPath = "Assets/_Project/Art/Materials/M_SoulEmber.mat";
        private const string ProfilePath = "Assets/_Project/Art/Volumes/VP_Ch7_Ghost.asset";

        [MenuItem("Ashes/Level/Set Up Chapter 7 (Palace)")]
        public static void Run()
        {
            Scene scene = SceneManager.GetActiveScene();
            if (scene.path != PalacePath)
            {
                if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
                scene = EditorSceneManager.OpenScene(PalacePath);
            }
            GameObject old = GameObject.Find("Chapter7");
            if (old != null) Object.DestroyImmediate(old);
            var root = new GameObject("Chapter7");
            root.AddComponent<ChapterDressing>().Configure(7, 7, DayPhaseMask.All);

            Transform tail = Find("ZafirTail");
            Vector3 Pos(Transform t, Vector3 fallback) => t != null ? t.position : fallback;
            Vector3 stage = Pos(Find("DanceStage"), Vector3.zero);
            var places = new (string title, int chapter, Vector3 at, string fallback)[]
            {
                ("The knife", 1, Pos(tail != null ? tail.Find("Zafir_Fountain") : null, stage), "By the fountain, a curved knife lifted from a dancer's silks."),
                ("The rehearsal", 2, Pos(tail != null ? tail.Find("Zafir_Practice") : null, stage), "The practice room by lamplight. Two dancers, one step apart."),
                ("The dances", 3, stage, "The Throne Hall, the drums, the court watching every turn."),
                ("The letters", 4, Pos(Find("ZafirTail_Ch4"), stage), "The City Gate at midnight. A sealed letter, royal wax."),
                ("The cord", 5, Pos(FindSpot("Ch5_Zafir_KeyScene"), stage), "Smoke and moonlight on the roof. A mended cord, warm from his hands."),
                ("The fall", 6, Pos(Find("DanceStage_KingsChamber_Ch6"), stage), "Rose-red lamps. A curtain opening. Arms that caught you."),
            };
            Material glow = EmberMaterial();
            for (int i = 0; i < places.Length; i++)
            {
                var ember = new GameObject("P_SoulEmber_" + (i + 1) + "_" + places[i].title.Replace("The ", ""));
                ember.transform.SetParent(root.transform, false);
                ember.transform.position = Floor(places[i].at) + Vector3.up * 1.1f;
                var trigger = ember.AddComponent<SphereCollider>();
                trigger.isTrigger = true;
                trigger.radius = 1.4f;
                ember.AddComponent<SoulEmber>().Configure(i + 1, places[i].chapter, places[i].title, places[i].fallback);
                GameObject orb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Object.DestroyImmediate(orb.GetComponent<Collider>());
                orb.name = "Glow";
                orb.transform.SetParent(ember.transform, false);
                orb.transform.localScale = Vector3.one * 0.45f;
                orb.GetComponent<Renderer>().sharedMaterial = glow;
                var lightGo = new GameObject("Light");
                lightGo.transform.SetParent(ember.transform, false);
                var light = lightGo.AddComponent<Light>();
                light.type = LightType.Point;
                light.color = new Color(1f, 0.55f, 0.2f);
                light.intensity = 4f;
                light.range = 7f;
            }

            // The ghost look: desaturated, a little darker, dark edges (only while Chapter 7 is shown).
            var ghost = new GameObject("Ch7_GhostVolume");
            ghost.transform.SetParent(root.transform, false);
            var volume = ghost.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 50f;
            volume.sharedProfile = GhostProfile();

            // The ambient servants are not in the ghost palace.
            GameObject servants = GameObject.Find("Ambient_Servants");
            if (servants != null && servants.GetComponent<ChapterDressing>() == null) servants.AddComponent<ChapterDressing>().Configure(1, 6, DayPhaseMask.All);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[Ashes Ch7] Chapter 7: six soul embers placed (fountain, practice room, Throne Hall, City Gate, rooftop, King's Chamber), the ghost look, servants hidden.");
        }

        private static Transform Find(string name) { GameObject go = GameObject.Find(name); return go != null ? go.transform : null; }

        private static Transform FindSpot(string name)
        {
            foreach (NPCSpawnPoint p in Object.FindObjectsByType<NPCSpawnPoint>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (p.name == name) return p.transform;
            return null;
        }

        private static Vector3 Floor(Vector3 p)
        {
            if (Physics.Raycast(p + Vector3.up * 0.5f, Vector3.down, out RaycastHit hit, 10f, ~0, QueryTriggerInteraction.Ignore)) return hit.point;
            return NavMesh.SamplePosition(p, out NavMeshHit nav, 4f, NavMesh.AllAreas) ? nav.position : p;
        }

        private static Material EmberMaterial()
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (mat != null) return mat;
            if (!AssetDatabase.IsValidFolder("Assets/_Project/Art/Materials")) AssetDatabase.CreateFolder("Assets/_Project/Art", "Materials");
            mat = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { name = "M_SoulEmber" };
            mat.SetColor("_BaseColor", new Color(1f, 0.5f, 0.15f));
            AssetDatabase.CreateAsset(mat, MaterialPath);
            return mat;
        }

        private static VolumeProfile GhostProfile()
        {
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(ProfilePath);
            if (profile != null) return profile;
            if (!AssetDatabase.IsValidFolder("Assets/_Project/Art/Volumes")) AssetDatabase.CreateFolder("Assets/_Project/Art", "Volumes");
            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, ProfilePath);
            var color = profile.Add<ColorAdjustments>(true);
            color.saturation.Override(-75f);
            color.postExposure.Override(-0.3f);
            var vignette = profile.Add<Vignette>(true);
            vignette.intensity.Override(0.4f);
            foreach (VolumeComponent c in profile.components) AssetDatabase.AddObjectToAsset(c, profile);
            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();
            return profile;
        }
    }
}
