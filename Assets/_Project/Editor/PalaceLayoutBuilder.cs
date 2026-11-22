// AI-assisted: Claude Code, 18.11.2026, builds Palace_Layout: the Temple Gardens palace plus walkable wings from Toon Deserted Temples pieces (Merve: "build a separate layout in a different level"). Reviewed by: pending.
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
    /// Menu Ashes > Palace > Build Palace Layout (Wings). Copies Palace.unity to Palace_Layout.unity (Palace itself is not
    /// changed) and adds, under one root "PalaceWings" (one child per wing, easy to move or delete):
    /// a bridge over the lily pond to the south ledge, the opened giant-head door into the corridor hall, a floor over the
    /// hall's pit, the Dancers' Quarters with the practice room and a rooftop terrace (west), the Throne Hall with the
    /// King's Chamber (east), the Guard Post with a tower and the locked City Gate (south), stone pillars under the new
    /// platforms and a sea far below. Then it re-bakes the NavMesh and checks a path from Sahra to every room.
    /// Coordinates are world metres; the corridor hall floor is at y 0.1, its inner walls at x = +-7.
    /// </summary>
    public static class PalaceLayoutBuilder
    {
        private const string PalacePath = "Assets/_Project/Scenes/Palace.unity";
        private const string LayoutPath = "Assets/_Project/Scenes/Palace_Layout.unity";
        private const string NavMeshPath = "Assets/_Project/Scenes/Palace_Layout_NavMesh.asset";
        private const string ToonRoot = "Assets/Toon Deserted Temples";
        private const float Floor = 0.1f;   // corridor hall and new platforms
        private const float SeaLevel = -40f;

        private static readonly Color Ember = new Color32(0xE8, 0x64, 0x2C, 0xFF);
        private static readonly Color OldGold = new Color32(0xC9, 0xA2, 0x5B, 0xFF);

        private static Dictionary<string, string> _paths;
        private static Transform _parent;
        private static readonly List<string> Removed = new List<string>();
        private static readonly Dictionary<string, Vector3> Targets = new Dictionary<string, Vector3>();

        [MenuItem("Ashes/Palace/Build Palace Layout (Wings)")]
        public static void Run()
        {
            if (File.Exists(LayoutPath)) AssetDatabase.DeleteAsset(LayoutPath);
            AssetDatabase.CopyAsset(PalacePath, LayoutPath);
            Scene scene = EditorSceneManager.OpenScene(LayoutPath, OpenSceneMode.Single);
            Index();
            Removed.Clear();
            Targets.Clear();

            var root = new GameObject("PalaceWings");
            SceneManager.MoveGameObjectToScene(root, scene);

            BuildPondBridge(Group(root, "Wing_PondBridge"));
            OpenHeadDoorAndPit(Group(root, "Wing_CorridorFixes"));
            BuildDancersQuarters(Group(root, "Wing_DancersQuarters"));
            BuildThroneHall(Group(root, "Wing_ThroneHall"));
            BuildGuardPost(Group(root, "Wing_GuardPost_CityGate"));
            BuildSea(Group(root, "Sea"));

            Debug.Log("[Ashes Layout] Removed from the demo copy: " + (Removed.Count == 0 ? "nothing" : string.Join(", ", Removed)) + ".");
            Physics.SyncTransforms();
            Bake(scene);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("[Ashes Layout] Saved " + LayoutPath + ".");
        }

        // ------------------------------------------------------------------ pond bridge (plaza -> south ledge)

        private static void BuildPondBridge(Transform wing)
        {
            _parent = wing;
            // Deck at y -3.9 from the plaza's south edge (z 69) to z 59, on stone blocks standing in the pond.
            for (float z = 67f; z >= 59f; z -= 4f)
            {
                P("TFD_Pavement_01A", 0f, -3.98f, z, 0f);
                P("TFD_Building_Block_03A", 0f, -8.02f, z, 0f);
            }
            // Overlap the plaza's rock edge so there is no gap between the plaza and the deck.
            P("TFD_Pavement_02A", -1f, -3.98f, 70f, 0f);
            P("TFD_Pavement_02A", 1f, -3.98f, 70f, 0f);
            // Steps up to the ledge (y -0.9) between z 57 and z 54, with a ramp collider for smooth walking.
            // A 4 m gap in the low balustrade along the pond edge, then steps from the deck up onto the ledge's paving.
            CutOpening(new Bounds(new Vector3(0f, -0.3f, 54.8f), new Vector3(4.2f, 1.6f, 1.2f)));
            Stairs(new Vector3(0f, -3.9f, 61f), new Vector3(0f, -0.85f, 55.1f), 4f, wing);
            foreach (float x in new[] { -2.2f, 2.2f })
            {
                for (float z = 67f; z >= 59f; z -= 4f) P("TFD_Railing_01A", x, -3.9f, z, 0f);
            }
            SplitWaterBlockers(-2.6f, 2.6f, 52f, 70f);
            Targets["Entrance_PondBridge"] = new Vector3(0f, -3.9f, 63f);
            Marker(wing, "Entrance_PondBridge", Targets["Entrance_PondBridge"]);
        }

        /// <summary>The water blockers are strips along x; cut the ones under the bridge so the bridge is walkable.</summary>
        private static void SplitWaterBlockers(float x0, float x1, float z0, float z1)
        {
            GameObject blockers = GameObject.Find("Water Blockers (invisible)");
            if (blockers == null) return;
            int cut = 0;
            foreach (BoxCollider box in blockers.GetComponentsInChildren<BoxCollider>().ToList())
            {
                Bounds b = box.bounds;
                if (b.max.x <= x0 || b.min.x >= x1 || b.center.z < z0 || b.center.z > z1) continue;
                float y = box.transform.position.y, z = box.transform.position.z, h = box.size.y;
                if (b.min.x < x0) MakeBlocker(blockers.transform, b.min.x, x0, y, z, h);
                if (b.max.x > x1) MakeBlocker(blockers.transform, x1, b.max.x, y, z, h);
                Object.DestroyImmediate(box.gameObject);
                cut++;
            }
            Debug.Log("[Ashes Layout] Water blockers cut for the bridge: " + cut + ".");
        }

        private static void MakeBlocker(Transform parent, float x0, float x1, float y, float z, float h)
        {
            var go = new GameObject("Blocker");
            go.layer = 2;
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3((x0 + x1) * 0.5f, y, z);
            go.AddComponent<BoxCollider>().size = new Vector3(x1 - x0, h, 1f);
        }

        // ------------------------------------------------------------------ corridor: head door and pit

        private static void OpenHeadDoorAndPit(Transform wing)
        {
            _parent = wing;
            // The giant-head entrance between the south ledge and the hall has a closed door: switch the door parts off
            // (parts of a prefab instance can be switched off, not deleted).
            foreach (Transform t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None).ToList())
            {
                if (t != null && t.name.Contains("Head_Entrance_02") && t.name.Contains("Door") && t.gameObject.activeSelf)
                {
                    Removed.Add(t.name + " (switched off)");
                    t.gameObject.SetActive(false);
                }
            }
            // The entrance itself is not walkable in the demo (2 m step up from the ledge, the door slot, a 1 m sill):
            // a ramp up, a level walkway at y 1.1 over the slot and the sill, and a ramp down into the hall.
            Ramp(wing, new Vector3(0f, -0.93f, 50.2f), new Vector3(0f, 1.1f, 46.2f), 3f);
            Ramp(wing, new Vector3(0f, 1.1f, 46.2f), new Vector3(0f, 1.1f, 41.2f), 3f);
            Ramp(wing, new Vector3(0f, 1.1f, 41.2f), new Vector3(0f, 0.07f, 38.4f), 3f);
            P("TFD_Pavement_02A", -0.5f, 1.02f, 44.5f, 0f);
            P("TFD_Pavement_02A", 0.5f, 1.02f, 44.5f, 0f);

            // The pit trap across the middle of the hall (z -22..-18): a floor over it.
            for (float x = -6f; x <= 6f; x += 4f) P("TFD_Pavement_01A", x, Floor - 0.08f, -20f, 0f);
            Targets["Entrance_CorridorHall"] = new Vector3(0f, Floor, 30f);
            Marker(wing, "Room_CorridorHall", new Vector3(0f, Floor, 0f));
        }

        private static GameObject OutermostPiece(GameObject go)
        {
            GameObject outer = PrefabUtility.GetOutermostPrefabInstanceRoot(go);
            if (outer != null) return outer;
            LODGroup lod = go.GetComponentInParent<LODGroup>();
            return lod != null ? lod.gameObject : go;
        }

        /// <summary>Deletes the demo pieces (walls, tablets, decorations) inside a doorway box in the hall walls.</summary>
        private static void CutOpening(Bounds box)
        {
            var hits = Physics.OverlapBox(box.center, box.extents, Quaternion.identity, ~(1 << 2), QueryTriggerInteraction.Ignore);
            foreach (Collider c in hits)
            {
                if (c == null) continue;
                string n = c.name;
                if (n.Contains("Pavement") || n.Contains("Ceiling") || n.Contains("Floor") || n.Contains("Grate")) continue;
                if (c.transform.root.name == "PalaceWings") continue;
                GameObject piece = OutermostPiece(c.gameObject);
                if (piece == null || piece.transform.root.name == "PalaceWings") continue;
                Bounds pb = Bounds(piece);
                if (pb.size.y > 30f || pb.size.x > 12f || pb.size.z > 12f) continue; // never remove big structural masses or whole sections
                Removed.Add(piece.name);
                if (PrefabUtility.IsPartOfPrefabInstance(piece) && !PrefabUtility.IsOutermostPrefabInstanceRoot(piece)) piece.SetActive(false);
                else Object.DestroyImmediate(piece);
            }
        }

        // ------------------------------------------------------------------ west: Dancers' Quarters, practice room, roof terrace

        private static void BuildDancersQuarters(Transform wing)
        {
            _parent = wing;
            // Opening in the hall's west wall between the brazier at z -8 and the column at z -4.
            CutOpening(new Bounds(new Vector3(-10f, 3f, -6f), new Vector3(8f, 5.5f, 3.6f)));
            for (float x = -5f; x >= -15f; x -= 2f)          // the hall floor stops at x -6: tiles from there to the platform
                foreach (float z in new[] { -7f, -5f })
                    P("TFD_Pavement_02A", x, Floor - 0.08f, z, 0f);

            // Platform x -48..-16, z -22..10.
            Platform(-48f, -16f, -22f, 10f, wing, "TFD_Pavement_06A");

            // Practice room: open hall x -30..-16, z -22..-2 (14 x 20) with a mirror wall, braziers and columns.
            Transform practice = Group(wing.gameObject, "PracticeRoom");
            _parent = practice;
            WallRun(-30f, -22f, -30f, -2f, 0f);                   // west wall (mirror side)
            WallRun(-30f, -22f, -16f, -22f, 90f);                 // south wall
            WallRun(-16f, -22f, -16f, -10f, 180f);                // east wall, open between z -10 and -2 (entrance)
            for (float z = -20f; z <= -4f; z += 4f)               // the mirror wall: polished tablets
                P("TFD_Wall_Writing_Tablet_06A", -29.7f, 4f + Floor, z, 0f);
            foreach (Vector3 c in new[] { new Vector3(-26f, 0f, -18f), new Vector3(-20f, 0f, -18f), new Vector3(-26f, 0f, -6f), new Vector3(-20f, 0f, -6f) })
            {
                P("TFD_Braizer_01A", c.x, Floor, c.z, 0f);
                P("TFD_Fire_01A", c.x, Floor + 2.25f, c.z, 0f);
                PointLight("BrazierLight", c + new Vector3(0f, Floor + 2.7f, 0f), Ember, 3f, 9f);
            }
            P("TFD_Cloth_03B", -23f, Floor, -12f, 0f);              // practice rug
            Targets["Room_PracticeRoom"] = new Vector3(-23f, Floor, -12f);
            Marker(practice, "Room_PracticeRoom", Targets["Room_PracticeRoom"]);

            // Dancers' Quarters: three 8 x 8 rooms along the north edge (x -46..-22, z 2..10), doors facing south.
            Transform quarters = Group(wing.gameObject, "DancersQuarters");
            _parent = quarters;
            for (int i = 0; i < 3; i++)
            {
                float x0 = -46f + i * 8f, x1 = x0 + 8f, cx = (x0 + x1) * 0.5f;
                WallRun(x0, 10f, x1, 10f, 270f);                   // back wall
                if (i == 0) WallRun(x0, 2f, x0, 10f, 0f);
                WallRun(x1, 2f, x1, 10f, 180f);                     // partition / end wall
                P("TFD_Wall_04A", x0 + 2f, Floor, 2f, 90f);         // front wall with a doorway on the right
                Doorway(x0 + 6f, 2f, true);
                P("TFD_Cloth_08A", x0 + 5f, Floor + 4f, 2.3f, 270f).transform.localScale = new Vector3(1f, 0.55f, 1f);
                for (float x = x0 + 2f; x < x1; x += 4f) P("TFD_Ceiling_03A", x, Floor + 4.1f, 8f, 0f);
                for (float x = x0 + 2f; x < x1; x += 4f) P("TFD_Ceiling_03A", x, Floor + 4.1f, 4f, 0f);
                P("TFD_Blanket_01" + (char)('A' + i % 2), cx - 1.5f, Floor, 8f, 0f);
                P("TFD_Chest_02" + (char)('A' + i % 2), cx + 2f, Floor, 9f, 180f);
                P("TFD_Candles_Cluster_01A", cx - 3f, Floor, 9.2f, 0f);
                PointLight("RoomLight", new Vector3(cx, Floor + 3f, 6f), OldGold, 1.6f, 6f);
                Marker(quarters, "Room_DancersQuarters_" + (i + 1), new Vector3(cx, Floor, 6f));
            }
            Targets["Room_DancersQuarters"] = new Vector3(-34f, Floor, 6f);
            Marker(quarters, "Room_DancersQuarters", Targets["Room_DancersQuarters"]);

            // Rooftop terrace on the quarters' roof (y 4.2), stairs up at the east end, railings.
            Transform roof = Group(wing.gameObject, "RooftopTerrace");
            _parent = roof;
            Stairs(new Vector3(-19f, Floor, -1f), new Vector3(-19f, Floor + 4.1f, 7.5f), 3f, roof);
            foreach (Vector2 l in new[] { new Vector2(-21f, 6f), new Vector2(-21f, 8f), new Vector2(-19f, 8.6f) })
                P("TFD_Pavement_02A", l.x, Floor + 4.04f, l.y, 0f);   // landing between the stairs and the roof
            for (float x = -44f; x <= -24f; x += 4f) P("TFD_Railing_01A", x, Floor + 4.2f, 10.2f, 90f);
            for (float x = -44f; x <= -28f; x += 4f) P("TFD_Railing_01A", x, Floor + 4.2f, 1.8f, 90f);
            P("TFD_Railing_01A", -46.2f, Floor + 4.2f, 6f, 0f);
            P("TFD_Cloth_05C", -36f, Floor + 4.2f, 6f, 0f);
            P("TFD_Lamp_02A", -30f, Floor + 7f, 6f, 0f);
            Targets["Room_RooftopTerrace"] = new Vector3(-34f, Floor + 4.2f, 6f);
            Marker(roof, "Room_RooftopTerrace", Targets["Room_RooftopTerrace"]);
            Targets["Entrance_DancersQuarters"] = new Vector3(-17f, Floor, -6f);
            Marker(wing, "Entrance_DancersQuarters", Targets["Entrance_DancersQuarters"]);
        }

        // ------------------------------------------------------------------ east: Throne Hall and King's Chamber

        private static void BuildThroneHall(Transform wing)
        {
            _parent = wing;
            CutOpening(new Bounds(new Vector3(10f, 3f, -6f), new Vector3(8f, 5.5f, 3.6f)));
            for (float x = 5f; x <= 15f; x += 2f)             // the hall floor stops at x 6: tiles from there to the platform
                foreach (float z in new[] { -7f, -5f })
                    P("TFD_Pavement_02A", x, Floor - 0.08f, z, 0f);

            // Platform x 16..56, z -26..14.
            Platform(16f, 56f, -26f, 14f, wing, "TFD_Pavement_01A");

            Transform hall = Group(wing.gameObject, "ThroneHall");
            _parent = hall;
            // Walls 8 m high round x 18..46, z -22..10; the entrance gate faces the corridor (west wall).
            Wall8(18f, -22f, 18f, -10f, 0f); P("TFD_Gate_01A_Module_04", 18f, Floor, -6f, 0f); Wall8(18f, -2f, 18f, 10f, 0f);
            P("TFD_Wall_05A", 18f, Floor, -9.5f, 0f); P("TFD_Wall_05A", 18f, Floor + 4f, -9.5f, 0f);
            P("TFD_Wall_05A", 18f, Floor, -2.5f, 0f); P("TFD_Wall_05A", 18f, Floor + 4f, -2.5f, 0f);
            Wall8(18f, 10f, 46f, 10f, 270f);
            Wall8(18f, -22f, 46f, -22f, 90f);
            Wall8(46f, -22f, 46f, -10f, 180f); Doorway(46f, -6f, false); P("TFD_Wall_04A", 46f, Floor + 4f, -6f, 180f);
            Wall8(46f, -2f, 46f, 10f, 180f);
            P("TFD_Wall_05A", 46f, Floor, -9.5f, 180f); P("TFD_Wall_05A", 46f, Floor + 4f, -9.5f, 180f);
            P("TFD_Wall_05A", 46f, Floor, -2.5f, 180f); P("TFD_Wall_05A", 46f, Floor + 4f, -2.5f, 180f);
            // Two rows of fluted columns with carved capitals.
            foreach (float z in new[] { -16f, 4f })
                for (float x = 24f; x <= 40f; x += 8f)
                {
                    P("TFD_Column_02A_Module_03", x, Floor, z, 0f);
                    P("TFD_Column_02A_Module_02", x, Floor + 4f, z, 0f);
                }
            // Dais in front of the east wall: 1 m high, steps on the west side, the throne spot on top.
            foreach (float z in new[] { -12f, -8f, -4f, 0f })
                P("TFD_Building_Block_03A", 42f, Floor - 2.9f, z, 0f);
            Stairs(new Vector3(37.2f, Floor, -6f), new Vector3(39.9f, Floor + 1.1f, -6f), 4f, hall);
            Stairs(new Vector3(45.6f, Floor, -6f), new Vector3(43.9f, Floor + 1.1f, -6f), 2.6f, hall); // down to the King's Chamber door
            P("TFD_Altar_01A", 42f, Floor + 1.1f, -6f, 90f);
            P("TFD_Cloth_04B", 42f, Floor + 1.1f, -6f, 90f);
            foreach (float z in new[] { -13f, 1f })
            {
                P("TFD_Braizer_01A", 40.5f, Floor + 1.1f, z, 0f);
                P("TFD_Fire_01A", 40.5f, Floor + 3.35f, z, 0f);
                PointLight("DaisLight", new Vector3(40.5f, Floor + 3.8f, z), Ember, 3.2f, 10f);
            }
            foreach (float z in new[] { -18f, -10f, -2f, 6f })
                P("TFD_Cloth_09B", 45.72f, Floor + 7.9f, z, 180f);
            for (float x = 22f; x <= 42f; x += 4f)
                for (float z = -20f; z <= 8f; z += 4f)
                    P("TFD_Ceiling_03A", x, Floor + 8.1f, z, 0f);
            P("TFD_Cloth_03B", 30f, Floor, -6f, 90f);
            foreach (float x in new[] { 26f, 34f })
            {
                P("TFD_Lamp_02A", x, Floor + 8f, -6f, 0f);
                PointLight("HallLamp", new Vector3(x, Floor + 5.8f, -6f), OldGold, 2.2f, 10f);
            }
            Targets["Room_ThroneHall"] = new Vector3(30f, Floor, -6f);
            Marker(hall, "Room_ThroneHall", Targets["Room_ThroneHall"]);
            Marker(hall, "ThroneSpot", new Vector3(42f, Floor + 1.1f, -6f));
            Marker(hall, "HideSpot_CurtainAlcove", new Vector3(24f, Floor, 8f));

            // King's Chamber behind the throne: x 46..54, z -14..2, door through the east wall behind a curtain.
            Transform chamber = Group(wing.gameObject, "KingsChamber");
            _parent = chamber;
            WallRun(46f, 2f, 54f, 2f, 270f);
            WallRun(46f, -14f, 54f, -14f, 90f);
            WallRun(54f, -14f, 54f, 2f, 180f);
            P("TFD_Cloth_08C", 46.3f, Floor + 4f, -7f, 0f).transform.localScale = new Vector3(1f, 0.55f, 1f); // curtain to the servants' passage
            for (float x = 48f; x <= 52f; x += 4f)
                for (float z = -12f; z <= 0f; z += 4f)
                    P("TFD_Ceiling_03A", x, Floor + 4.1f, z, 0f);
            P("TFD_Blanket_02A", 51f, Floor, -3f, 0f);
            P("TFD_Chest_01B", 52.5f, Floor, -12.5f, 0f);
            P("TFD_Candles_Corner_01A", 53.3f, Floor, 1.3f, 180f);
            PointLight("ChamberLight", new Vector3(50f, Floor + 3f, -6f), new Color32(0xC8, 0x3C, 0x5A, 0xFF), 1.8f, 7f); // rose red
            Targets["Room_KingsChamber"] = new Vector3(50f, Floor, -6f);
            Marker(chamber, "Room_KingsChamber", Targets["Room_KingsChamber"]);
            Targets["Entrance_ThroneHall"] = new Vector3(17f, Floor, -6f);
            Marker(wing, "Entrance_ThroneHall", Targets["Entrance_ThroneHall"]);
        }

        // ------------------------------------------------------------------ south: Guard Post, tower, City Gate

        private static void BuildGuardPost(Transform wing)
        {
            _parent = wing;
            // The hall's open south end (z -34) continues onto a gate platform x -16..16, z -62..-34.
            Platform(-16f, 16f, -62f, -34f, wing, "TFD_Pavement_07A");
            for (float x = -5f; x <= 5f; x += 2f)               // the hall floor stops at z -33: close the gap to the platform
                P("TFD_Pavement_02A", x, Floor - 0.08f, -33f, 0f);
            // Guard room on the west side: x -14..-6, z -50..-38, door to the east.
            Transform room = Group(wing.gameObject, "GuardPost");
            _parent = room;
            WallRun(-14f, -38f, -6f, -38f, 270f);
            WallRun(-14f, -50f, -6f, -50f, 90f);
            WallRun(-14f, -50f, -14f, -38f, 0f);
            Doorway(-6f, -44f, false);
            P("TFD_Wall_04A", -6f, Floor, -40f, 180f);
            P("TFD_Wall_04A", -6f, Floor, -48f, 180f);
            for (float x = -12f; x <= -8f; x += 4f)
                for (float z = -48f; z <= -40f; z += 4f)
                    P("TFD_Ceiling_03A", x, Floor + 4.1f, z, 0f);
            P("TFD_Table_01A", -10f, Floor, -44f, 0f);
            P("TFD_Chair_01A", -11f, Floor, -44f, 90f);
            P("TFD_Box_01A", -12.8f, Floor, -48.6f, 0f);
            PointLight("GuardLight", new Vector3(-10f, Floor + 3f, -44f), OldGold, 1.6f, 6f);
            Targets["Room_GuardPost"] = new Vector3(-10f, Floor, -44f);
            Marker(room, "Room_GuardPost", Targets["Room_GuardPost"]);

            // Watch tower on the east side: a 4 x 4 m stone block tower, 12 m high.
            Transform tower = Group(wing.gameObject, "WatchTower");
            _parent = tower;
            for (int i = 0; i < 3; i++) P("TFD_Building_Block_03A", 11f, Floor + i * 4f, -42f, 0f);
            for (float a = 0f; a < 360f; a += 90f)
            {
                Vector3 off = Quaternion.Euler(0f, a, 0f) * new Vector3(0f, 0f, 2f);
                P("TFD_Railing_03A", 11f + off.x, Floor + 12f, -42f + off.z, a + 90f);
            }
            P("TFD_Braizer_01A", 11f, Floor + 12f, -42f, 0f);
            PointLight("TowerFire", new Vector3(11f, Floor + 14.8f, -42f), Ember, 4f, 14f);

            // City Gate across the south end, locked (an invisible barrier inside the arch).
            Transform gate = Group(wing.gameObject, "CityGate");
            _parent = gate;
            P("TFD_Gate_01A_Module_04", 0f, Floor, -60f, 90f);
            foreach (float x in new[] { -3.5f, 3.5f })
            {
                P("TFD_Wall_05A", x, Floor, -60f, 90f);
                P("TFD_Wall_05A", x, Floor + 4f, -60f, 90f);
            }
            Wall8(-16f, -60f, -4f, -60f, 90f);
            Wall8(4f, -60f, 16f, -60f, 90f);
            P("TFD_Cloth_09A", -8f, Floor + 7.9f, -59.7f, 270f);
            P("TFD_Cloth_09A", 8f, Floor + 7.9f, -59.7f, 270f);
            var barrier = new GameObject("LockedGate (invisible)");
            barrier.transform.SetParent(gate, false);
            barrier.transform.position = new Vector3(0f, Floor + 3f, -60f);
            barrier.AddComponent<BoxCollider>().size = new Vector3(6f, 6f, 1.5f);
            Targets["Room_CityGate"] = new Vector3(0f, Floor, -56f);
            Marker(gate, "Room_CityGate", Targets["Room_CityGate"]);
            Targets["Entrance_GuardPost"] = new Vector3(0f, Floor, -36f);
            Marker(wing, "Entrance_GuardPost", Targets["Entrance_GuardPost"]);
            // Railings along the open sides of the gate platform.
            for (float z = -58f; z <= -36f; z += 4f)
            {
                P("TFD_Railing_01A", -15.8f, Floor, z, 0f);
                P("TFD_Railing_01A", 15.8f, Floor, z, 0f);
            }
        }

        // ------------------------------------------------------------------ sea

        private static void BuildSea(Transform wing)
        {
            var sea = GameObject.CreatePrimitive(PrimitiveType.Plane);
            sea.name = "Sea (far below)";
            Object.DestroyImmediate(sea.GetComponent<Collider>());
            sea.transform.SetParent(wing, false);
            sea.transform.position = new Vector3(20f, SeaLevel, 60f);
            sea.transform.localScale = new Vector3(200f, 1f, 200f);
            var mat = AssetDatabase.LoadAssetAtPath<Material>(ToonRoot + "/Models/Materials/TFD_Water_Deep_01A.mat");
            if (mat != null) sea.GetComponent<MeshRenderer>().sharedMaterial = mat;
        }

        // ------------------------------------------------------------------ building blocks

        /// <summary>A floor of 4 x 4 m tiles at the hall level with stone pillars down to the sea and railings on open edges.</summary>
        private static void Platform(float x0, float x1, float z0, float z1, Transform wing, string tile)
        {
            Transform t = Group(wing.gameObject, "Platform");
            Transform prev = _parent;
            _parent = t;
            for (float x = x0 + 2f; x < x1; x += 4f)
                for (float z = z0 + 2f; z < z1; z += 4f)
                    P(tile, x, Floor - 0.08f, z, ((int)(x + z) & 4) == 0 ? 0f : 90f);
            // Slab edge and pillars every 8 m along the edges.
            for (float x = x0 + 2f; x < x1; x += 8f)
                foreach (float z in new[] { z0 + 2f, z1 - 2f })
                    Pillar(x, z);
            for (float z = z0 + 10f; z < z1 - 6f; z += 8f)
                foreach (float x in new[] { x0 + 2f, x1 - 2f })
                    Pillar(x, z);
            _parent = prev;
        }

        private static void Pillar(float x, float z)
        {
            for (float y = Floor - 4.2f; y > SeaLevel - 4f; y -= 4f)
                P("TFD_Column_01A_Module_13", x, y, z, 0f);
        }

        /// <summary>4 m high wall pieces from (x0,z0) to (x1,z1) along one axis; yaw turns the decorated face.</summary>
        private static void WallRun(float x0, float z0, float x1, float z1, float yaw)
        {
            bool alongX = Mathf.Abs(x1 - x0) > Mathf.Abs(z1 - z0);
            float len = alongX ? Mathf.Abs(x1 - x0) : Mathf.Abs(z1 - z0);
            for (float d = 2f; d < len; d += 4f)
            {
                float x = alongX ? Mathf.Min(x0, x1) + d : x0;
                float z = alongX ? z0 : Mathf.Min(z0, z1) + d;
                P("TFD_Wall_04A", x, Floor, z, yaw);
            }
        }

        /// <summary>8 m high walls (two 4 m courses).</summary>
        private static void Wall8(float x0, float z0, float x1, float z1, float yaw)
        {
            bool alongX = Mathf.Abs(x1 - x0) > Mathf.Abs(z1 - z0);
            float len = alongX ? Mathf.Abs(x1 - x0) : Mathf.Abs(z1 - z0);
            for (float d = 2f; d < len; d += 4f)
            {
                float x = alongX ? Mathf.Min(x0, x1) + d : x0;
                float z = alongX ? z0 : Mathf.Min(z0, z1) + d;
                P("TFD_Wall_04A", x, Floor, z, yaw);
                P("TFD_Wall_04A", x, Floor + 4f, z, yaw);
            }
        }

        /// <summary>
        /// A 4 m wall section with a 2 m wide, 3.3 m high opening in the middle: two 1 m wall pieces and a beam as lintel
        /// (the pack's door wall TFD_Wall_09A has a solid collider, so nobody can walk through it).
        /// </summary>
        private static void Doorway(float cx, float cz, bool alongX)
        {
            foreach (float off in new[] { -1.5f, 1.5f })
            {
                float x = alongX ? cx + off : cx, z = alongX ? cz : cz + off;
                P("TFD_Wall_05A", x, Floor, z, alongX ? 90f : 0f);
            }
            P("TFD_Beam_14A", cx, Floor + 3.55f, cz, alongX ? 0f : 90f);
        }

        /// <summary>
        /// Toon stair pieces from bottom to top (1 m rise each), plus an invisible ramp collider over them so walking and
        /// the NavMesh are smooth whatever the step heights are.
        /// </summary>
        private static void Stairs(Vector3 bottom, Vector3 top, float width, Transform parent)
        {
            Vector3 flat = new Vector3(top.x - bottom.x, 0f, top.z - bottom.z);
            float run = flat.magnitude, rise = top.y - bottom.y;
            Vector3 dir = flat.normalized;
            int steps = Mathf.Max(1, Mathf.RoundToInt(rise));
            float yaw = Quaternion.LookRotation(dir).eulerAngles.y;
            Vector3 side = Vector3.Cross(Vector3.up, dir);
            for (int i = 0; i < steps; i++)
            {
                for (float w = -width * 0.5f + 1f; w < width * 0.5f; w += 2f)
                {
                    Vector3 p = bottom + dir * (run * i / steps) + side * w + Vector3.up * (rise * i / steps);
                    GameObject s = P("TFD_Stairs_02A", p.x, p.y, p.z, yaw - 90f);
                    if (s == null) continue;
                    s.transform.localScale = new Vector3(run / steps / 2.07f, rise / steps, 1f);
                    foreach (Collider c in s.GetComponentsInChildren<Collider>()) c.enabled = false; // the ramp below carries the walking
                }
            }
            var ramp = new GameObject("StairRamp (invisible)");
            ramp.transform.SetParent(parent, false);
            ramp.transform.position = (bottom + top) * 0.5f;
            ramp.transform.rotation = Quaternion.LookRotation(top - bottom, Vector3.up);
            ramp.AddComponent<BoxCollider>().size = new Vector3(width, 0.1f, (top - bottom).magnitude + 0.6f);
        }

        /// <summary>An invisible walkable slab from one point to another (ramps, and level walkways over gaps).</summary>
        private static void Ramp(Transform parent, Vector3 from, Vector3 to, float width)
        {
            var ramp = new GameObject("WalkRamp (invisible)");
            ramp.transform.SetParent(parent, false);
            ramp.transform.position = (from + to) * 0.5f;
            ramp.transform.rotation = Quaternion.LookRotation(to - from, Vector3.up);
            ramp.AddComponent<BoxCollider>().size = new Vector3(width, 0.1f, (to - from).magnitude + 0.4f);
        }

        // ------------------------------------------------------------------ NavMesh and checks

        private static void Bake(Scene scene)
        {
            NavMeshSurface surface = Object.FindFirstObjectByType<NavMeshSurface>();
            if (surface == null)
            {
                var navGo = new GameObject("NavMesh (play area)");
                SceneManager.MoveGameObjectToScene(navGo, scene);
                surface = navGo.AddComponent<NavMeshSurface>();
            }
            surface.RemoveData();
            surface.transform.position = new Vector3(5f, 10f, 30f);
            surface.collectObjects = CollectObjects.Volume;
            surface.size = new Vector3(120f, 60f, 200f);
            surface.center = Vector3.zero;
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            surface.layerMask = ~(1 << 2);
            // The characters' own colliders would put little NavMesh patches on their heads: bake without them.
            GameObject sahra = GameObject.Find("P_Sahra"), zafir = GameObject.Find("P_Zafir");
            sahra.SetActive(false);
            zafir.SetActive(false);
            surface.BuildNavMesh();
            sahra.SetActive(true);
            zafir.SetActive(true);
            if (File.Exists(NavMeshPath)) AssetDatabase.DeleteAsset(NavMeshPath);
            AssetDatabase.CreateAsset(surface.navMeshData, NavMeshPath);

            Vector3 start = sahra.transform.position;
            NavMesh.SamplePosition(start + Vector3.up * 0.2f, out NavMeshHit s, 1f, NavMesh.AllAreas);
            Debug.Log("[Ashes Layout] Sahra's start on the NavMesh at " + s.position + ".");
            var path = new NavMeshPath();
            foreach (var kv in Targets.OrderBy(k => k.Key))
            {
                string result;
                if (!NavMesh.SamplePosition(kv.Value, out NavMeshHit t, 2.5f, NavMesh.AllAreas)) result = "not on NavMesh";
                else if (!NavMesh.CalculatePath(s.position, t.position, NavMesh.AllAreas, path)) result = "no path";
                else result = path.status + " (" + PathLength(path).ToString("0") + " m)";
                Debug.Log("[Ashes Layout] Path Sahra -> " + kv.Key + ": " + result);
            }
            Debug.Log("[Ashes Layout] NavMesh: " + NavMesh.CalculateTriangulation().indices.Length / 3 + " triangles.");
        }

        private static float PathLength(NavMeshPath p)
        {
            float d = 0f;
            for (int i = 1; i < p.corners.Length; i++) d += Vector3.Distance(p.corners[i - 1], p.corners[i]);
            return d;
        }

        // ------------------------------------------------------------------ helpers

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

        private static Transform Group(GameObject parent, string name)
        {
            var g = new GameObject(name);
            g.transform.SetParent(parent.transform, false);
            return g.transform;
        }

        private static GameObject P(string piece, float x, float y, float z, float yaw)
        {
            if (!_paths.TryGetValue(piece, out string path))
            {
                Debug.LogWarning("[Ashes Layout] Missing Toon piece " + piece + ".");
                return new GameObject("Missing_" + piece);
            }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path), _parent);
            go.transform.position = new Vector3(x, y, z);
            go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            if (piece.Contains("Cloth"))
            {
                foreach (Collider c in go.GetComponentsInChildren<Collider>()) c.enabled = false; // curtains and rugs never block the way
            }
            return go;
        }

        private static void PointLight(string name, Vector3 position, Color color, float intensity, float range)
        {
            var go = new GameObject(name);
            go.transform.SetParent(_parent, false);
            go.transform.position = position;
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
            go.transform.position = position;
        }

        private static Bounds Bounds(GameObject go)
        {
            Renderer[] rs = go.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
            Bounds b = rs[0].bounds;
            foreach (Renderer r in rs) b.Encapsulate(r.bounds);
            return b;
        }
    }
}
