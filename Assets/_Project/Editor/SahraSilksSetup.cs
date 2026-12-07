// AI-assisted: Claude Code, 07.12.2026, Sahra's third outfit, the king's silks (Merve 06.12: "the same clothes Nura and Aisha wear in our colors, orange red"): Nura's clothes on Sahra's own body (same VRoid skeleton), the cloth textures dyed, Sahra's skin kept; added to the player prefab as the third outfit. Reviewed by: pending.
using System.IO;
using System.Linq;
using System.Text;
using Ashes.Gameplay;
using Ashes.Player;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Ashes.EditorTools
{
    public static partial class CharacterSetup
    {
        private const string SilksFolder = "Assets/_Project/Art/Characters/Sahra_VRoid/Silks";
        private const string SilksModel = "Model_Silks";

        /// <summary>Ashes &gt; Characters &gt; Add Sahra's Silks. Run it again after Set Up VRoid Sahra And Nura.</summary>
        [MenuItem("Ashes/Characters/Add Sahra's Silks (third outfit)")]
        public static void AddSahraSilks()
        {
            var log = new StringBuilder("[Ashes Silks] ");
            var sahra = AssetDatabase.LoadMainAssetAtPath(SahraDress2Vrm) as GameObject;
            var nura = AssetDatabase.LoadMainAssetAtPath(NuraVrm) as GameObject;
            if (sahra == null || nura == null) { Debug.LogError("[Ashes Silks] Missing " + SahraDress2Vrm + " or " + NuraVrm); return; }
            if (!AssetDatabase.IsValidFolder(SilksFolder)) AssetDatabase.CreateFolder("Assets/_Project/Art/Characters/Sahra_VRoid", "Silks");
            SkinnedMeshRenderer source = nura.GetComponentsInChildren<SkinnedMeshRenderer>(true).First(r => r.name == "Body");
            Material[] silkMaterials = source.sharedMaterials.Select(m => m.name.Contains("SKIN") || m.name.Contains("HairBack") ? m : Dyed(m)).ToArray();

            GameObject root = PrefabUtility.LoadPrefabContents(VRoidPrefab);
            try
            {
                Transform old = root.transform.Find(SilksModel);
                if (old != null) Object.DestroyImmediate(old.gameObject);
                var ac = AssetDatabase.LoadAssetAtPath<AnimatorController>(AnimFolder + "/AC_Sahra.controller");
                GameObject model = InstallVrm(root, sahra, SilksModel, ac, log, longDress: true);
                SkinnedMeshRenderer body = model.GetComponentsInChildren<SkinnedMeshRenderer>(true).First(r => r.name == "Body");
                Material[] own = body.sharedMaterials;

                // Nura's body mesh on Sahra's bones, by name (a bone Sahra doesn't have: its nearest parent she does have).
                var mine = model.GetComponentsInChildren<Transform>(true).GroupBy(t => t.name).ToDictionary(g => g.Key, g => g.First());
                int missing = 0;
                Transform[] bones = source.bones.Select(b =>
                {
                    for (Transform t = b; t != null; t = t.parent)
                    {
                        if (mine.TryGetValue(t.name, out Transform found)) return found;
                        missing++;
                    }
                    return model.transform;
                }).ToArray();
                body.sharedMesh = source.sharedMesh;
                body.bones = bones;
                body.localBounds = source.localBounds;
                body.sharedMaterials = silkMaterials.Select(m =>
                {
                    string part = m.name.Contains("SKIN") ? "Body_00_SKIN" : m.name.Contains("HairBack") ? "HairBack" : null;
                    Material ownPart = part != null ? own.FirstOrDefault(o => o != null && o.name.Contains(part)) : null;
                    return ownPart != null ? ownPart : m;
                }).ToArray();

                log.AppendLine(HideLegsUnderSkirt(model, SilksFolder + "/Silks_LegsHidden.asset"));

                var movement = root.GetComponent<PlayerMovement>();
                if (!model.TryGetComponent(out FootPlacement feet)) feet = model.AddComponent<FootPlacement>();
                var fso = new SerializedObject(feet); fso.FindProperty("_movement").objectReferenceValue = movement; fso.ApplyModifiedPropertiesWithoutUndo();
                model.SetActive(false);

                var oso = new SerializedObject(root.GetComponent<SahraOutfits>());
                SerializedProperty list = oso.FindProperty("_outfits"), names = oso.FindProperty("_names");
                list.arraySize = 3;
                list.GetArrayElementAtIndex(2).objectReferenceValue = model;
                names.arraySize = 3;
                names.GetArrayElementAtIndex(2).stringValue = "king's silks";
                oso.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root, VRoidPrefab);
                log.AppendLine(source.bones.Length + " bones, " + missing + " steps up to a parent.");
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
            AssetDatabase.SaveAssets();
            Debug.Log(log.ToString());
        }

        private static Material Dyed(Material source)
        {
            string name = source.name.Replace(" (Instance)", "");
            string path = SilksFolder + "/M_Silks_" + name + ".mat";
            var mat = new Material(source) { name = "M_Silks_" + name };
            var done = new System.Collections.Generic.Dictionary<Texture, Texture2D>();
            foreach (string property in new[] { "_MainTex", "_ShadeTex" })
            {
                if (!mat.HasProperty(property) || !(mat.GetTexture(property) is Texture2D tex)) continue;
                if (!done.TryGetValue(tex, out Texture2D dyed)) done[tex] = dyed = DyedTexture(tex, SilksFolder + "/T_Silks_" + name + property + ".png");
                mat.SetTexture(property, dyed);
            }
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        private static Texture2D DyedTexture(Texture2D source, string path)
        {
            var rt = RenderTexture.GetTemporary(source.width, source.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            RenderTexture before = RenderTexture.active;
            Graphics.Blit(source, rt);
            RenderTexture.active = rt;
            var copy = new Texture2D(source.width, source.height, TextureFormat.RGBA32, false);
            copy.ReadPixels(new Rect(0, 0, source.width, source.height), 0, 0);
            RenderTexture.active = before;
            RenderTexture.ReleaseTemporary(rt);
            Color[] pixels = copy.GetPixels();
            for (int i = 0; i < pixels.Length; i++) pixels[i] = Dye(pixels[i]);
            copy.SetPixels(pixels);
            copy.Apply();
            File.WriteAllBytes(path, copy.EncodeToPNG());
            Object.DestroyImmediate(copy);
            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.alphaIsTransparency = true;
            importer.maxTextureSize = 2048;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        /// <summary>Cloth colours become flame orange-red with their light and dark kept; gold trim and grey or white stay.</summary>
        public static Color Dye(Color c)
        {
            Color.RGBToHSV(c, out float h, out float s, out float v);
            bool gold = h > 0.085f && h < 0.17f;
            if (s < 0.12f || gold) return c;
            Color d = Color.HSVToRGB(Mathf.Lerp(0.005f, 0.05f, v), Mathf.Clamp01(s * 0.3f + 0.65f), Mathf.Clamp01(v * 1.05f + 0.14f));
            d.a = c.a;
            return d;
        }

        /// <summary>Batch check: builds the silks, then Nura and the silks side by side (Screenshots/Cast/silks.png).</summary>
        public static void SilksPreview()
        {
            AddSahraSilks();
            UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.DefaultGameObjects);
            var nura = Object.Instantiate((GameObject)AssetDatabase.LoadMainAssetAtPath(NuraVrm));
            var player = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(VRoidPrefab));
            GameObject silks = player.transform.Find(SilksModel).gameObject;
            silks.transform.SetParent(null, true);
            Object.DestroyImmediate(player);
            silks.SetActive(true);
            Camera cam = Camera.main;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.gray;
            cam.fieldOfView = 30f;
            nura.transform.SetPositionAndRotation(new Vector3(-1.7f, 0f, 0f), Quaternion.Euler(0f, 180f, 0f));
            silks.transform.SetPositionAndRotation(Vector3.zero, Quaternion.Euler(0f, 180f, 0f));
            Object.Instantiate(silks, new Vector3(1.7f, 0f, 0f), Quaternion.identity);
            cam.transform.position = new Vector3(0f, 1f, 5.4f);
            cam.transform.LookAt(new Vector3(0f, 0.9f, 0f));
            Object.FindFirstObjectByType<Light>().transform.rotation = Quaternion.Euler(30f, 160f, 0f);
            var rt = new RenderTexture(1800, 1000, 24);
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var shot = new Texture2D(1800, 1000, TextureFormat.RGB24, false);
            shot.ReadPixels(new Rect(0, 0, 1800, 1000), 0, 0);
            Directory.CreateDirectory("Screenshots/Cast");
            File.WriteAllBytes("Screenshots/Cast/silks.png", shot.EncodeToPNG());
        }
    }
}
