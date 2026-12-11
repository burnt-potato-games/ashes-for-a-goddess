// AI-assisted: Claude Code, 04.12.2026, builds UI_PalaceMap from the Celestial kit's palace map (chart, constellation routes, pins, sealed parchment) with our rooms on the kit's pin positions; adds it to Palace and Test (Phase 15 Celestial step 6c). Reviewed by: pending.
// 11.12.2026: repo cleanup, the Test scene was removed from the scene list.
using System.Collections.Generic;
using Ashes.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Ashes.EditorTools
{
    /// <summary>
    /// Ashes &gt; UI &gt; Build Celestial Palace Map. Art in Assets/_Project/UI/Celestial/Map (the kit's 10_Components/09_PalaceMap:
    /// chart background, constellation routes, sealed parchment; the pins cropped to their art as T_Map_Pin*). The eight pins
    /// sit where the kit's routes put them (fractions of the chart, y down); our rooms take the kit's places:
    /// Palace Kitchens → Rooftop Terrace, Dancers' Court → Dancers' Quarters, North Gate → Guard Post · City Gate.
    /// Safe to run again.
    /// </summary>
    public static class CelestialMapSetup
    {
        public const string ArtFolder = CelestialPauseSetup.CelestialFolder + "/Map";
        public const string PrefabPath = "Assets/_Project/UI/UI_PalaceMap.prefab";
        private const string ObjectName = "UI_PalaceMap";
        private static readonly string[] Scenes = { "Assets/_Project/Scenes/Palace.unity" };

        /// <summary>Pin bases as fractions of the chart (x right, y down), measured on the kit's map panel and routes.</summary>
        public static readonly Dictionary<MapPlace, Vector2> PinAt = new Dictionary<MapPlace, Vector2>
        {
            [MapPlace.RooftopTerrace] = new Vector2(0.240f, 0.270f),
            [MapPlace.ThroneHall] = new Vector2(0.520f, 0.208f),
            [MapPlace.CrimsonZenith] = new Vector2(0.780f, 0.165f),
            [MapPlace.KingsChamber] = new Vector2(0.640f, 0.425f),
            [MapPlace.GardenOfDusk] = new Vector2(0.361f, 0.487f),
            [MapPlace.DancersQuarters] = new Vector2(0.420f, 0.705f),
            [MapPlace.CityGate] = new Vector2(0.839f, 0.665f),
            [MapPlace.LanternHouse] = new Vector2(0.161f, 0.766f),
        };

        private const float ChartW = 1920f, ChartH = 1088f; // the 2452×1390 chart at 1920 wide

        [MenuItem("Ashes/UI/Build Celestial Palace Map")]
        public static void Run()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { ArtFolder }))
            {
                var ti = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(guid));
                if (ti.textureType == TextureImporterType.Sprite && !ti.mipmapEnabled && ti.maxTextureSize >= 4096) continue;
                ti.textureType = TextureImporterType.Sprite;
                ti.mipmapEnabled = false;
                ti.alphaIsTransparency = true;
                ti.maxTextureSize = 4096; // the chart is 2452 px wide
                ti.textureCompression = TextureImporterCompression.CompressedHQ;
                ti.SaveAndReimport();
            }
            UiKitSetup.MakeFonts();
            BuildPrefab();
            foreach (string path in Scenes) AddToScene(path);
            AssetDatabase.SaveAssets();
            Debug.Log("[Ashes UI] Celestial palace map built (UI_PalaceMap) and added to Palace and Test.");
        }

        private static Sprite Art(string name)
        {
            var s = AssetDatabase.LoadAssetAtPath<Sprite>(ArtFolder + "/" + name + ".png");
            if (s == null) Debug.LogWarning("[Ashes UI] Missing map sprite " + name);
            return s;
        }

        public static Vector2 ToCanvas(Vector2 f) => new Vector2(f.x * ChartW - ChartW * 0.5f, ChartH * 0.5f - f.y * ChartH);

        private static void BuildPrefab()
        {
            var root = new GameObject(ObjectName, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 26;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 1f;
            Material kit = CelestialChapterRevealSetup.KitImageMaterial();
            Material additive = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/UI/M_UI_Additive.mat");

            var panel = new GameObject("Map", typeof(RectTransform), typeof(Image));
            panel.transform.SetParent(root.transform, false);
            var pRect = (RectTransform)panel.transform;
            pRect.anchorMin = Vector2.zero; pRect.anchorMax = Vector2.one; pRect.offsetMin = pRect.offsetMax = Vector2.zero;
            Image back = panel.GetComponent<Image>();
            back.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(CelestialPauseSetup.CelestialFolder + "/T_Cel_StageVoid.png");
            back.raycastTarget = true;

            var stageGo = new GameObject("Chart", typeof(RectTransform));
            stageGo.transform.SetParent(panel.transform, false);
            var stage = (RectTransform)stageGo.transform;
            stage.anchorMin = stage.anchorMax = new Vector2(0.5f, 0.5f);
            stage.sizeDelta = new Vector2(ChartW, ChartH);
            Image chart = Full("Background", stage, Art("T_Cel_Map_MapChartBackground_2x"), kit);
            Image routes = Full("Routes", stage, Art("T_Cel_Map_MapConstellationRoutes_2x"), kit);
            routes.color = new Color(1f, 0.93f, 0.8f, 0.9f);

            var glowGo = new GameObject("HereGlow", typeof(RectTransform), typeof(Image));
            glowGo.transform.SetParent(stage, false);
            var glowRect = (RectTransform)glowGo.transform;
            glowRect.anchorMin = glowRect.anchorMax = new Vector2(0.5f, 0.5f);
            glowRect.pivot = new Vector2(0.5f, 0.2f);
            glowRect.sizeDelta = new Vector2(170f, 170f);
            Image glow = glowGo.GetComponent<Image>();
            glow.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(CelestialNightSurvivedSetup.ArtFolder + "/T_Particle_Glow_Gold_256.png");
            glow.material = additive;
            glow.raycastTarget = false;

            var pins = new List<PalaceMapView.Pin>();
            foreach (KeyValuePair<MapPlace, Vector2> p in PinAt)
            {
                var pinGo = new GameObject("Pin_" + p.Key, typeof(RectTransform), typeof(Image));
                pinGo.transform.SetParent(stage, false);
                var rect = (RectTransform)pinGo.transform;
                rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
                rect.pivot = new Vector2(0.5f, 0.04f);
                rect.anchoredPosition = ToCanvas(p.Value);
                Image image = pinGo.GetComponent<Image>();
                image.sprite = Art("T_Map_PinOpen");
                image.material = kit;
                image.SetNativeSize();
                rect.sizeDelta *= 0.7f;

                var labelGo = new GameObject("Label_" + p.Key, typeof(RectTransform));
                labelGo.transform.SetParent(stage, false);
                var lRect = (RectTransform)labelGo.transform;
                lRect.anchorMin = lRect.anchorMax = new Vector2(0.5f, 0.5f);
                lRect.sizeDelta = new Vector2(520f, 40f);
                lRect.anchoredPosition = ToCanvas(p.Value) + new Vector2(0f, -26f);
                var label = labelGo.AddComponent<TextMeshProUGUI>();
                var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(UiKitSetup.HeadingFontPath);
                if (font != null) label.font = font;
                label.fontSize = 23f;
                label.characterSpacing = 18f;
                label.alignment = TextAlignmentOptions.Center;
                label.textWrappingMode = TextWrappingModes.NoWrap;
                label.raycastTarget = false;
                label.text = PalaceMapView.LabelOf(p.Key);
                pins.Add(new PalaceMapView.Pin { Place = p.Key, Image = image, Label = label, Rect = rect });
            }

            TMP_Text title = Label(stage, "Title", new Vector2(0f, 470f), new Vector2(900f, 50f), UiKitSetup.HeadingFontPath, 26f, new Color32(0xFB, 0xE6, 0xA8, 0xFF), 30f);
            title.text = "SAMA'ZAR · NIGHT IX";
            TMP_Text hint = Label(stage, "Hint", new Vector2(0f, -500f), new Vector2(900f, 36f), UiKitSetup.HeadingFontPath, 17f, new Color32(0xBF, 0xAE, 0x8E, 0xCC), 30f);
            hint.text = "<color=#FBE6A8>M · ESC</color>  CLOSE";

            // The sealed notice: the kit's parchment with live text.
            var noticeGo = new GameObject("SealedNotice", typeof(RectTransform), typeof(Image));
            noticeGo.transform.SetParent(stage, false);
            var nRect = (RectTransform)noticeGo.transform;
            nRect.anchorMin = nRect.anchorMax = new Vector2(0.5f, 0.5f);
            nRect.sizeDelta = new Vector2(560f, 328f);
            Image noticeImage = noticeGo.GetComponent<Image>();
            noticeImage.sprite = Art("T_Cel_Map_SealedNoticeParchmentNotext_2x");
            noticeImage.material = kit;
            noticeImage.raycastTarget = false;
            TMP_Text noticeText = Label(nRect, "Text", Vector2.zero, new Vector2(400f, 190f), CelestialChapterRevealSetup.CormorantPath, 26f, new Color32(0x3B, 0x29, 0x21, 0xFF), 0f);
            noticeText.fontStyle = FontStyles.Italic;
            noticeText.textWrappingMode = TextWrappingModes.Normal;

            PalaceMapView view = root.AddComponent<PalaceMapView>();
            var so = new SerializedObject(view);
            so.FindProperty("_panel").objectReferenceValue = panel;
            SerializedProperty list = so.FindProperty("_pins");
            list.arraySize = pins.Count;
            for (int i = 0; i < pins.Count; i++)
            {
                SerializedProperty e = list.GetArrayElementAtIndex(i);
                e.FindPropertyRelative("Place").enumValueIndex = (int)pins[i].Place;
                e.FindPropertyRelative("Image").objectReferenceValue = pins[i].Image;
                e.FindPropertyRelative("Label").objectReferenceValue = pins[i].Label;
                e.FindPropertyRelative("Rect").objectReferenceValue = pins[i].Rect;
            }
            so.FindProperty("_pinOpen").objectReferenceValue = Art("T_Map_PinOpen");
            so.FindProperty("_pinSealed").objectReferenceValue = Art("T_Map_PinSealed");
            so.FindProperty("_pinHere").objectReferenceValue = Art("T_Map_PinHere");
            so.FindProperty("_hereGlow").objectReferenceValue = glow;
            so.FindProperty("_notice").objectReferenceValue = nRect;
            so.FindProperty("_noticeText").objectReferenceValue = noticeText;
            so.FindProperty("_title").objectReferenceValue = title;
            so.ApplyModifiedPropertiesWithoutUndo();

            panel.SetActive(false);
            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
        }

        private static Image Full(string name, RectTransform parent, Sprite sprite, Material material)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = rect.offsetMax = Vector2.zero;
            Image image = go.GetComponent<Image>();
            image.sprite = sprite;
            image.material = material;
            image.raycastTarget = false;
            return image;
        }

        private static TMP_Text Label(RectTransform parent, string name, Vector2 position, Vector2 size, string fontPath, float fontSize, Color colour, float spacing)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;
            rect.anchoredPosition = position;
            var text = go.AddComponent<TextMeshProUGUI>();
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(fontPath);
            if (font != null) text.font = font;
            text.fontSize = fontSize;
            text.color = colour;
            text.characterSpacing = spacing;
            text.alignment = TextAlignmentOptions.Center;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.raycastTarget = false;
            return text;
        }

        private static void AddToScene(string path)
        {
            Scene scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            foreach (GameObject old in scene.GetRootGameObjects())
            {
                if (old.name == ObjectName) Object.DestroyImmediate(old);
            }
            var map = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath), scene);
            map.name = ObjectName;
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
    }
}
