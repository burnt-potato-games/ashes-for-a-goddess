// AI-assisted: Claude Code, 18.11.2026, builds the palace rooms of Docs/Design/level-design.md from Toon Deserted Temples pieces as room prefabs, and renders previews (Merve's decision 18.11: level design with the Toon pack). Reviewed by: pending.
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Ashes.EditorTools
{
    /// <summary>
    /// Menu Ashes > Palace > Build Rooms. Each room is a prefab in Assets/_Project/Prefabs/Rooms whose children are plain
    /// Toon prefab instances (move, swap or delete them by hand). The room origin is the centre of its floor at y = 0;
    /// the pack works on a 4 m grid (walls 4 m long, floor tiles 4 x 4 m). Rebuilding a room overwrites its prefab, so
    /// hand edits belong in the Palace scene or in a copy.
    /// </summary>
    public static class PalaceRoomBuilder
    {
        private const string ToonRoot = "Assets/Toon Deserted Temples";
        private const string RoomsFolder = "Assets/_Project/Prefabs/Rooms";
        private const string PreviewFolder = "Logs/RoomPreviews";

        // Palette from Docs/Design/design.md 1.1.
        private static readonly Color Ember = new Color32(0xE8, 0x64, 0x2C, 0xFF);
        private static readonly Color OldGold = new Color32(0xC9, 0xA2, 0x5B, 0xFF);
        private static readonly Color MoonCream = new Color32(0xF1, 0xE3, 0xC8, 0xFF);

        private static Dictionary<string, string> _paths;
        private static Transform _parent;

        [MenuItem("Ashes/Palace/Build Rooms")]
        public static void BuildAll()
        {
            BuildGardenOfDusk();
            Debug.Log("[Ashes Palace] Rooms built in " + RoomsFolder + ".");
        }

        [MenuItem("Ashes/Palace/Render Room Previews")]
        public static void RenderAll()
        {
            RenderRoom("P_Room_GardenOfDusk", new[]
            {
                new Shot("1_overview_dusk", new Vector3(22f, 30f, -24f), new Vector3(0f, 0f, 1f), false),
                new Shot("2_overview_night", new Vector3(22f, 30f, -24f), new Vector3(0f, 0f, 1f), true),
                new Shot("3_fountain_night", new Vector3(4.5f, 1.8f, -6.6f), new Vector3(-1f, 1.6f, 1.5f), true),
                new Shot("4_throne_gate_dusk", new Vector3(-3f, 1.7f, -6.5f), new Vector3(0f, 4.5f, 12f), false),
                new Shot("5_south_walkway_dusk", new Vector3(-10.6f, 1.7f, -10f), new Vector3(10f, 2.2f, -9.5f), false),
                new Shot("6_west_door_night", new Vector3(6f, 1.7f, 1.5f), new Vector3(-12f, 2.2f, 0f), true),
            });
        }

        /// <summary>Batch entry: build every room, then render the previews.</summary>
        public static void BuildAndRender()
        {
            BuildAll();
            RenderAll();
        }

        // ---------------------------------------------------------------- Garden of Dusk (hub)

        /// <summary>
        /// 24 x 24 m courtyard. Doors: west to the Dancers' Quarters, east to the Guard Post, north (a tall gate) to the
        /// Throne Hall. Colonnades along north and south with a walkway behind them, two curtained alcoves in the south
        /// wall (hiding spots), a screen by the guards' stop (hiding + eavesdrop), a square pool with a fountain in the
        /// middle, four braziers and palms.
        /// </summary>
        public static void BuildGardenOfDusk()
        {
            GameObject root = Begin("P_Room_GardenOfDusk");
            Transform floor = Group(root, "Floor");
            Transform walls = Group(root, "Walls");
            Transform colonnade = Group(root, "Colonnade");
            Transform pool = Group(root, "Fountain");
            Transform garden = Group(root, "Plants");
            Transform lights = Group(root, "Lights");
            Transform markers = Group(root, "Markers");

            // Floor: plain stone under the colonnades, patterned stone in the open court, ornate ring round the pool.
            _parent = floor;
            for (int ix = 0; ix < 6; ix++)
            {
                for (int iz = 0; iz < 6; iz++)
                {
                    float x = -10f + ix * 4f, z = -10f + iz * 4f;
                    bool walkway = Mathf.Abs(z) > 8f;
                    bool ring = Mathf.Abs(x) <= 6f && Mathf.Abs(z) <= 6f;
                    string tile = walkway ? "TFD_Pavement_08A" : ring ? "TFD_Pavement_06A" : "TFD_Pavement_01A";
                    P(tile, x, 0f, z, (ix + iz) % 2 * 90f);
                }
            }

            // Outer walls, 8 m tall (TFD_Wall_06A is 8 x 8 m; walls run along Z, so yaw 90 runs them along X).
            _parent = walls;
            foreach (float x in new[] { -8f, 8f })
            {
                P("TFD_Wall_06A", x, 0f, 12f, 90f);
            }
            // North: a 6 m gate to the Throne Hall between two narrow wall strips.
            P("TFD_Gate_01A_Module_04", 0f, 0f, 12f, 90f);
            foreach (float x in new[] { -3.5f, 3.5f })
            {
                P("TFD_Wall_05A", x, 0f, 12f, 90f);
                P("TFD_Wall_05A", x, 4f, 12f, 90f);
            }
            // West and east: 8 m walls with the same keyhole-arch gate as the north side in the middle.
            foreach (float side in new[] { -12f, 12f })
            {
                float yaw = side < 0f ? 0f : 180f;
                P("TFD_Wall_06A", side, 0f, -8f, yaw);
                P("TFD_Wall_06A", side, 0f, 8f, yaw);
                P("TFD_Gate_01A_Module_04", side, 0f, 0f, yaw);
                foreach (float z in new[] { -3.5f, 3.5f })
                {
                    P("TFD_Wall_05A", side, 0f, z, yaw);
                    P("TFD_Wall_05A", side, 4f, z, yaw);
                }
            }

            // Tall burgundy banners on the big wall faces and wall lamps beside the side gates.
            foreach (float x in new[] { -8f, 8f })
            {
                P("TFD_Cloth_09B", x, 7.9f, 11.72f, 90f);
            }
            foreach (float side in new[] { -12f, 12f })
            {
                float inward = side < 0f ? 1f : -1f;
                foreach (float z in new[] { -8f, 8f })
                {
                    P("TFD_Cloth_09B", side + 0.28f * inward, 7.9f, z, side < 0f ? 0f : 180f);
                }
                foreach (float z in new[] { -4.6f, 4.6f })
                {
                    P("TFD_Lamp_01A", side + 0.28f * inward, 3.6f, z, side < 0f ? 180f : 0f);
                }
            }
            // South: 8 m walls at the ends, two 4 m alcoves (1 m deep) in the middle.
            foreach (float x in new[] { -8f, 8f })
            {
                P("TFD_Wall_06A", x, 0f, -12f, 270f);
            }
            foreach (float x in new[] { -2f, 2f })
            {
                P("TFD_Wall_04A", x, 0f, -13f, 270f);           // alcove back wall
                P("TFD_Wall_04A", x, 4f, -12f, 270f);           // wall above the alcove
                P("TFD_Pavement_02A", x - 1f, 0f, -12.5f, 0f);
                P("TFD_Pavement_02A", x + 1f, 0f, -12.5f, 0f);
            }
            foreach (float x in new[] { -4f, 0f, 4f })
            {
                P("TFD_Wall_05A", x, 0f, -12.5f, 0f);           // alcove side walls
            }

            // Colonnades: fluted columns with drum capitals every 4 m, carved beams on top, a ceiling over the walkway.
            _parent = colonnade;
            foreach (float z in new[] { -8f, 8f })
            {
                foreach (float x in new[] { -10f, -6f, -2f, 2f, 6f, 10f })
                {
                    P("TFD_Column_02A_Module_03", x, 0f, z, 0f);
                    P("TFD_Column_02A_Module_02", x, 4f, z, 0f);
                }
                float beamYaw = z > 0f ? 180f : 0f;             // carved side faces the court
                foreach (float x in new[] { -8f, -4f, 0f, 4f, 8f })
                {
                    P("TFD_Beam_12A", x, 6f, z, beamYaw);
                }
                foreach (float x in new[] { -11f, 11f })
                {
                    P("TFD_Beam_05A", x, 6f, z, 0f);
                }
                float zc = z > 0f ? 10f : -10f;
                for (float x = -10f; x <= 10f; x += 4f)
                {
                    P("TFD_Ceiling_03A", x, 8f, zc, 0f);
                }
            }
            // A few vines on the colonnade.
            P("TFD_Column_Vine_01A", -10f, 0f, 8f, 180f);
            P("TFD_Column_Vine_02A", 6f, 0f, -8f, 0f);
            P("TFD_Column_Vine_05A", -12f, 0f, 9f, 90f);

            // Pool: 8 x 8 m stone rim, water, a pedestal with a spray in the middle, lilies.
            _parent = pool;
            foreach (float z in new[] { -3.5f, 3.5f })
            {
                foreach (float x in new[] { -3f, -1f, 1f, 3f })
                {
                    P("TFD_Building_Block_05A", x, 0f, z, 0f);
                }
            }
            foreach (float x in new[] { -3.5f, 3.5f })
            {
                foreach (float z in new[] { -2f, 0f, 2f })
                {
                    P("TFD_Building_Block_05A", x, 0f, z, 90f);
                }
            }
            Water("Water", new Vector3(0f, 0.65f, 0f), 6f);
            P("TFD_Column_02A_Module_06", 0f, 0f, 0f, 0f);          // carved drum as the fountain pedestal
            P("TFD_Column_02A_Module_02", 0f, 1.2f, 0f, 22.5f);
            P("TFD_Urn_01A", 0f, 3.2f, 0f, 0f);
            P("TFD_Water_Particles_01A", 0f, 3.6f, 0f, 0f);
            P("TFD_Water_Lily_Flower_01A", -1.8f, 0.66f, 1.5f, 30f);
            P("TFD_Water_Lily_Flower_02B", 1.6f, 0.66f, -1.7f, 110f);
            P("TFD_Water_Lily_Flower_01B", 2.0f, 0.66f, 1.9f, 200f);

            // Plants: palms in the open corners, bushes and flowers along the walls and the pool.
            _parent = garden;
            P("TFD_Palm_Tree_02A", -8.5f, 0f, -5.5f, 20f);
            P("TFD_Palm_Tree_01B", 8.5f, 0f, -5.5f, 140f);
            P("TFD_Palm_Tree_03C", -8.5f, 0f, 5.5f, 260f);
            P("TFD_Palm_Tree_02B", 8.5f, 0f, 5.5f, 75f);
            P("TFD_Bush_02A", -10.5f, 0f, -4.5f, 90f);
            P("TFD_Bush_02A", 10.5f, 0f, 4.5f, 270f);
            P("TFD_Plant_05A", -10.5f, 0f, 4.8f, 0f);
            P("TFD_Plant_06A", 10.6f, 0f, -4.8f, 180f);
            foreach (Vector3 v in new[] { new Vector3(-4.6f, 0f, -1.5f), new Vector3(4.6f, 0f, 1.5f), new Vector3(1.5f, 0f, 4.6f), new Vector3(-1.5f, 0f, -4.6f) })
            {
                P("TFD_Flowers_Patch_01" + (char)('A' + Mathf.Abs((int)(v.x + v.z)) % 4), v.x, 0f, v.z, v.x * 37f);
            }
            P("TFD_Grass_Patch_02A", -6.5f, 0f, -6.5f, 0f);
            P("TFD_Grass_Patch_03B", 6.5f, 0f, 6.5f, 45f);

            // Lights: four braziers at the pool corners (ember), hanging lamps under the colonnade (old gold).
            _parent = lights;
            foreach (Vector3 c in new[] { new Vector3(-5.2f, 0f, -5.2f), new Vector3(5.2f, 0f, -5.2f), new Vector3(-5.2f, 0f, 5.2f), new Vector3(5.2f, 0f, 5.2f) })
            {
                P("TFD_Braizer_01A", c.x, 0f, c.z, 0f);
                P("TFD_Fire_01A", c.x, 2.25f, c.z, 0f);
                PointLight("BrazierLight", c + new Vector3(0f, 2.6f, 0f), Ember, 3.2f, 9f);
            }
            foreach (float z in new[] { -10f, 10f })
            {
                foreach (float x in new[] { -6f, 0f, 6f })
                {
                    P("TFD_Lamp_02A", x, 7.9f, z, 0f);
                    PointLight("LampLight", new Vector3(x, 5.6f, z), OldGold, 1.8f, 7f);
                }
            }
            foreach (float side in new[] { -11.2f, 11.2f })
            {
                foreach (float z in new[] { -4.6f, 4.6f })
                {
                    PointLight("WallLampLight", new Vector3(side, 3.2f, z), OldGold, 1.5f, 6f);
                }
            }

            // Alcoves: burgundy curtains and candles (hiding spots).
            foreach (float x in new[] { -2f, 2f })
            {
                // Half-drawn curtain across the alcove mouth (the banner mesh is 6.8 m long; scaled to the 4 m alcove).
                GameObject curtain = P("TFD_Cloth_08B", x - 1f, 3.95f, -12.05f, 270f);
                if (curtain != null) curtain.transform.localScale = new Vector3(1f, 0.58f, 1f);
                P("TFD_Candles_Corner_01A", x + 1.4f, 0.1f, -12.6f, 180f);
                Marker(markers, "HideSpot_Alcove" + (x < 0f ? "West" : "East"), new Vector3(x, 0f, -12.3f));
            }

            // Screen by the guards' stop under the north-east colonnade (lattice screen comes from Blender later).
            _parent = colonnade;
            foreach (float z in new[] { 9.0f, 10.0f, 11.0f })
            {
                P("TFD_Wall_Block_01A", 4.2f, 0f, z, 0f);
            }
            P("TFD_Cloth_02B", 4.2f, 1.45f, 10f, 90f);
            P("TFD_Candles_Cluster_02A", 5.2f, 0.1f, 11.4f, 0f);
            Marker(markers, "HideSpot_LatticeScreen", new Vector3(3.3f, 0f, 10f));
            Marker(markers, "Eavesdrop_GuardsStop", new Vector3(5.5f, 0f, 9.5f));

            // Doors and the garden guard's loop (level-design.md 4: fountain, Dancers' Quarters door, lattice screen stop,
            // Throne Hall door, Guard Post door, fountain).
            Marker(markers, "Door_DancersQuarters", new Vector3(-12f, 0f, 0f));
            Marker(markers, "Door_GuardPost", new Vector3(12f, 0f, 0f));
            Marker(markers, "Door_ThroneHall", new Vector3(0f, 0f, 12f));
            Marker(markers, "Patrol_0_Fountain", new Vector3(0f, 0f, -5.8f));
            Marker(markers, "Patrol_1_DancersQuartersDoor", new Vector3(-9.5f, 0f, 0f));
            Marker(markers, "Patrol_2_ScreenStop", new Vector3(6.5f, 0f, 6.5f));
            Marker(markers, "Patrol_3_ThroneHallDoor", new Vector3(0f, 0f, 9.5f));
            Marker(markers, "Patrol_4_GuardPostDoor", new Vector3(9.5f, 0f, 0f));

            Save(root);
        }

        // ---------------------------------------------------------------- helpers

        private static GameObject Begin(string name)
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Index();
            return new GameObject(name);
        }

        private static Transform Group(GameObject root, string name)
        {
            var g = new GameObject(name);
            g.transform.SetParent(root.transform, false);
            return g.transform;
        }

        private static void Index()
        {
            if (_paths != null) return;
            _paths = new Dictionary<string, string>();
            foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { ToonRoot }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                string name = Path.GetFileNameWithoutExtension(path);
                if (!_paths.ContainsKey(name)) _paths.Add(name, path);
            }
        }

        /// <summary>Places a Toon piece as a prefab instance under the current group.</summary>
        private static GameObject P(string piece, float x, float y, float z, float yaw)
        {
            if (!_paths.TryGetValue(piece, out string path))
            {
                Debug.LogWarning("[Ashes Palace] Missing Toon piece " + piece + ".");
                return null;
            }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path), _parent);
            go.transform.localPosition = new Vector3(x, y, z);
            go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            return go;
        }

        private static void Water(string name, Vector3 position, float size)
        {
            var water = GameObject.CreatePrimitive(PrimitiveType.Plane);
            water.name = name;
            Object.DestroyImmediate(water.GetComponent<Collider>());
            water.transform.SetParent(_parent, false);
            water.transform.localPosition = position;
            water.transform.localScale = new Vector3(size / 10f, 1f, size / 10f);
            var mat = AssetDatabase.LoadAssetAtPath<Material>(ToonRoot + "/Models/Materials/TFD_Water_Shallow_01A.mat");
            if (mat != null) water.GetComponent<MeshRenderer>().sharedMaterial = mat;
        }

        private static void PointLight(string name, Vector3 position, Color color, float intensity, float range)
        {
            var go = new GameObject(name);
            go.transform.SetParent(_parent, false);
            go.transform.localPosition = position;
            var light = go.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = color;
            light.intensity = intensity;
            light.range = range;
            light.shadows = LightShadows.None;
        }

        private static void Marker(Transform parent, string name, Vector3 position)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
        }

        private static void Save(GameObject root)
        {
            if (!AssetDatabase.IsValidFolder(RoomsFolder))
            {
                AssetDatabase.CreateFolder("Assets/_Project/Prefabs", "Rooms");
            }
            string path = RoomsFolder + "/" + root.name + ".prefab";
            PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            Debug.Log("[Ashes Palace] Saved " + path + ".");
        }

        // ---------------------------------------------------------------- previews

        private readonly struct Shot
        {
            public readonly string Name;
            public readonly Vector3 From;
            public readonly Vector3 To;
            public readonly bool Night;

            public Shot(string name, Vector3 from, Vector3 to, bool night)
            {
                Name = name;
                From = from;
                To = to;
                Night = night;
            }
        }

        private static void RenderRoom(string room, Shot[] shots)
        {
            Directory.CreateDirectory(PreviewFolder);
            foreach (Shot shot in shots)
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(RoomsFolder + "/" + room + ".prefab");
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                foreach (Light l in instance.GetComponentsInChildren<Light>(true)) l.enabled = shot.Night;

                var sunGo = new GameObject("Sun");
                var sun = sunGo.AddComponent<Light>();
                sun.type = LightType.Directional;
                sun.shadows = LightShadows.Soft;
                if (shot.Night)
                {
                    sun.color = new Color(0.62f, 0.66f, 1f);                            // moonlight
                    sun.intensity = 1.1f;
                    sunGo.transform.rotation = Quaternion.Euler(60f, -35f, 0f);
                    RenderSettings.ambientMode = AmbientMode.Trilight;
                    RenderSettings.ambientSkyColor = new Color(0.36f, 0.32f, 0.58f);    // night plum
                    RenderSettings.ambientEquatorColor = new Color(0.34f, 0.24f, 0.36f);
                    RenderSettings.ambientGroundColor = new Color(0.12f, 0.08f, 0.12f);
                    RenderSettings.fog = true;
                    RenderSettings.fogMode = FogMode.Exponential;
                    RenderSettings.fogColor = new Color(0.16f, 0.11f, 0.22f);
                    RenderSettings.fogDensity = 0.0025f;
                }
                else
                {
                    sun.color = new Color(1f, 0.82f, 0.62f);                            // low dusk sun
                    sun.intensity = 1.5f;
                    sunGo.transform.rotation = Quaternion.Euler(28f, -60f, 0f);
                    RenderSettings.ambientMode = AmbientMode.Trilight;
                    RenderSettings.ambientSkyColor = new Color(0.62f, 0.58f, 0.68f);
                    RenderSettings.ambientEquatorColor = new Color(0.55f, 0.45f, 0.40f);
                    RenderSettings.ambientGroundColor = new Color(0.25f, 0.18f, 0.15f);
                    RenderSettings.fog = false;
                }
                RenderSettings.skybox = AssetDatabase.LoadAssetAtPath<Material>(ToonRoot + "/Skybox/TFD_Skybox_0" + (shot.Night ? "3" : "1") + "A/TFD_Skybox_0" + (shot.Night ? "3" : "1") + "A.mat");

                var volumeProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>("Assets/_Project/Settings/URP/VP_Global.asset");
                if (volumeProfile != null)
                {
                    var v = new GameObject("Global Volume").AddComponent<Volume>();
                    v.isGlobal = true;
                    v.sharedProfile = volumeProfile;
                }

                var camGo = new GameObject("PreviewCamera");
                var cam = camGo.AddComponent<Camera>();
                var data = camGo.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
                data.renderPostProcessing = true;
                cam.fieldOfView = 55f;
                cam.farClipPlane = 400f;
                cam.clearFlags = CameraClearFlags.Skybox;
                camGo.transform.position = shot.From;
                camGo.transform.LookAt(shot.To);

                const int w = 2560, h = 1440; // 2x of 1280 x 720
                var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
                cam.targetTexture = rt;
                cam.Render();
                RenderTexture.active = rt;
                var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
                tex.Apply();
                cam.targetTexture = null;
                RenderTexture.active = null;
                string file = PreviewFolder + "/" + room + "_" + shot.Name + ".png";
                File.WriteAllBytes(file, tex.EncodeToPNG());
                Debug.Log("[Ashes Palace] Preview " + file);
            }
        }
    }
}
