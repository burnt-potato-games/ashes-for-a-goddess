// AI-assisted: Claude Code, 05.12.2026, the playtest graybox (Merve 05.12: "a simple graybox so I can see if it works faster"): a copy of Palace where the whole palace is shrunk to 60 % around the Throne Hall and drawn in plain grey (no plants, particles or textures), every gameplay object moved with it, the NavMesh rebaked. Palace itself is not changed; run it again after Palace changes. Reviewed by: pending.
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

namespace Ashes.EditorTools
{
    /// <summary>
    /// Ashes &gt; Palace &gt; Build Playtest Graybox. Makes Assets/_Project/Scenes/Playtest_Graybox.unity from Palace:
    /// the level art (corridors, rocks, temple, fountain, water, ramps) goes under "Graybox_Level", scaled by Scale
    /// around the Throne Hall dance floor, all grey; plants and particles are removed; the people, guards, spots,
    /// triggers and stages move to the same places in the smaller palace; the NavMesh is baked again.
    /// </summary>
    public static class GrayboxBuilder
    {
        public const float Scale = 0.6f;
        private const string PalacePath = "Assets/_Project/Scenes/Palace.unity";
        private const string GrayboxPath = "Assets/_Project/Scenes/Playtest_Graybox.unity";
        private const string MaterialFolder = "Assets/_Project/Art/Materials";

        private static readonly string[] LevelRoots = { "Corridor ", "Corridor", "Rocks", "Temple Structure", "Fountain", "Portal", "Water", "Walk Ramps (invisible)" };
        private static readonly string[] DropRoots = { "Vegetation", "Particles" };
        private static readonly string[] Leave = { "Directional Light", "Global Volume (Temple Gardens)", "Main Camera", "CM_PlayerCamera", "EventSystem", "AI", "Conversation", "P_GameManager", "NavMesh (play area)" };

        [MenuItem("Ashes/Palace/Build Playtest Graybox")]
        public static void Run()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (File.Exists(GrayboxPath)) AssetDatabase.DeleteAsset(GrayboxPath);
            AssetDatabase.CopyAsset(PalacePath, GrayboxPath);
            Scene scene = EditorSceneManager.OpenScene(GrayboxPath, OpenSceneMode.Single);
            GameObject[] roots = scene.GetRootGameObjects();

            // The middle of the shrink: the Throne Hall dance floor (the heart of every chapter).
            GameObject stage = roots.FirstOrDefault(r => r.name == "DanceStage");
            Vector3 centre = stage != null ? new Vector3(stage.transform.position.x, 0f, stage.transform.position.z) : Vector3.zero;

            // 1. Level art: under one root at the centre, scaled; plants and particles gone; one grey look.
            foreach (GameObject r in roots.Where(r => DropRoots.Contains(r.name))) Object.DestroyImmediate(r);
            var level = new GameObject("Graybox_Level");
            level.transform.position = centre;
            Material grey = Mat("M_Graybox", new Color(0.62f, 0.6f, 0.58f)), dark = Mat("M_Graybox_Dark", new Color(0.4f, 0.38f, 0.37f)), water = Mat("M_Graybox_Water", new Color(0.25f, 0.45f, 0.65f));
            int parts = 0;
            foreach (GameObject r in roots.Where(r => r != null && LevelRoots.Contains(r.name)))
            {
                r.transform.SetParent(level.transform, true);
                foreach (Renderer rend in r.GetComponentsInChildren<Renderer>(true))
                {
                    if (rend is ParticleSystemRenderer) { rend.enabled = false; continue; }
                    Material use = r.name == "Water" ? water : rend.bounds.size.y > 4f ? dark : grey;
                    rend.sharedMaterials = Enumerable.Repeat(use, Mathf.Max(1, rend.sharedMaterials.Length)).ToArray();
                    rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                    parts++;
                }
            }
            level.transform.localScale = Vector3.one * Scale;

            // 2. Gameplay: every place moves to the same spot in the smaller palace; bodies and art move with their place.
            int moved = 0;
            foreach (GameObject r in roots.Where(r => r != null && r != level && !LevelRoots.Contains(r.name) && !Leave.Contains(r.name)))
            {
                if (r.GetComponent<Canvas>() != null || r.GetComponent<RectTransform>() != null) continue; // UI
                moved += Move(r.transform, centre);
            }

            // Dance floors stand on the floor below them (their trigger box is only 1.2 m high now).
            foreach (Ashes.Gameplay.DanceStage s in Object.FindObjectsByType<Ashes.Gameplay.DanceStage>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (s.name.StartsWith("DanceStage_KingsChamber") && Physics.Raycast(s.transform.position + Vector3.up * 0.5f, Vector3.down, out RaycastHit floor, 4f, ~0, QueryTriggerInteraction.Ignore)) s.transform.position = floor.point;

            // 3. NavMesh: bake again on the grey palace (characters out of the way, as in WalkSurfaceTool).
            int baked = BakeSmallNavMesh(level.transform);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AddToBuildSettings(GrayboxPath);
            Debug.Log("[Ashes Graybox] Playtest_Graybox built: palace at " + (Scale * 100f).ToString("0") + " % around " + centre.ToString("F0") +
                      ", " + parts + " grey parts, " + moved + " gameplay places moved, NavMeshes baked: " + baked + ". Open it and press Play.");
        }

        // The palace is 60 % of its size, so its doors and bridges are too: the NavMesh is baked for a thinner walker
        // (agent radius and climb scaled too), or the narrow places close and the routes break in two.
        private static int BakeSmallNavMesh(Transform level)
        {
            NavMeshSurface surface = Object.FindFirstObjectByType<NavMeshSurface>();
            if (surface == null) return 0;
            NavMeshBuildSettings settings = NavMesh.GetSettingsByID(surface.agentTypeID);
            settings.agentRadius *= Scale;
            settings.agentClimb = Mathf.Max(settings.agentClimb * Scale, 0.25f);
            var sources = new List<NavMeshBuildSource>();
            NavMeshBuilder.CollectSources(level, surface.layerMask, NavMeshCollectGeometry.PhysicsColliders, surface.defaultArea, new List<NavMeshBuildMarkup>(), sources);
            Bounds bounds = new Bounds(level.position, Vector3.one * 600f);
            NavMeshData data = NavMeshBuilder.BuildNavMeshData(settings, sources, bounds, Vector3.zero, Quaternion.identity);
            string folder = "Assets/_Project/Scenes/Playtest_Graybox";
            if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder("Assets/_Project/Scenes", "Playtest_Graybox");
            string path = folder + "/NavMesh-Graybox.asset";
            if (AssetDatabase.LoadAssetAtPath<Object>(path) != null) AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(data, path);
            surface.navMeshData = data;
            surface.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            EditorUtility.SetDirty(surface);
            AssetDatabase.SaveAssets();
            return 1;
        }

        /// <summary>Where a point of Palace is in the graybox.</summary>
        public static Vector3 Shrink(Vector3 p, Vector3 centre) => centre + (p - centre) * Scale;

        // Places (empty objects, spots, route stops) move one by one; anything with a body (animator, renderer, light,
        // camera) moves as a whole with its place. Trigger boxes shrink with the rooms.
        private static int Move(Transform t, Vector3 centre)
        {
            Vector3 before = t.position;
            var children = t.Cast<Transform>().ToList();
            var childWorld = children.Select(c => c.position).ToList();
            t.position = Shrink(before, centre);
            int count = 1;
            foreach (Collider c in t.GetComponents<Collider>())
            {
                if (!c.isTrigger || t.GetComponentInChildren<Animator>(true) != null) continue;
                if (c is BoxCollider box) { box.size *= Scale; box.center *= Scale; }
                else if (c is SphereCollider sphere) { sphere.radius *= Scale; sphere.center *= Scale; }
                else if (c is CapsuleCollider cap) { cap.radius *= Scale; cap.height *= Scale; cap.center *= Scale; }
            }
            if (HasBody(t)) return count;
            for (int i = 0; i < children.Count; i++)
            {
                children[i].position = childWorld[i]; // undo the parent's move first, then place it itself
                count += Move(children[i], centre);
            }
            return count;
        }

        private static bool HasBody(Transform t) =>
            t.GetComponent<Animator>() != null || t.GetComponent<Renderer>() != null || t.GetComponent<Light>() != null || t.GetComponent<Camera>() != null;

        private static Material Mat(string name, Color color)
        {
            string path = MaterialFolder + "/" + name + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null) return mat;
            if (!AssetDatabase.IsValidFolder(MaterialFolder)) AssetDatabase.CreateFolder("Assets/_Project/Art", "Materials");
            mat = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = name };
            mat.SetColor("_BaseColor", color);
            mat.SetFloat("_Smoothness", 0.1f);
            mat.enableInstancing = true;
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        private static void AddToBuildSettings(string path)
        {
            var scenes = EditorBuildSettings.scenes.ToList();
            if (scenes.Any(s => s.path == path)) return;
            scenes.Add(new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
