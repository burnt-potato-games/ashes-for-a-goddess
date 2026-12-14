// AI-assisted: Claude Code, 08.12.2026, the servants' new looks (Merve 08.12: "change the ones inside the game for adding some color, you can use these new models inside as well, change their colors if possible"): sixteen people from the old and new servant models, each in clothes of another colour. PalaceLife uses the prefabs. Reviewed by: pending.
// AI-assisted: Claude Code, 14.12.2026, also builds the noble looks (NobleSetup). Reviewed by: pending.
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Ashes.EditorTools
{
    public static partial class CharacterSetup
    {
        private const string OutsideFolder = "Assets/_Project/Art/Characters/OutsideServants_VRoid";
        private const string DyedFolder = OutsideFolder + "/Dyed";

        private const float OwnColours = -1f;

        // Who stands where: the model and the hue of the clothes. Outside only the OutsideServant models as Tuana made them (Merve 08.12: "don't change their colors").
        private static readonly (string Model, float Hue)[] InsideCast =
        {
            ("Servant_F1", 0.11f), ("OutsideServant_1", 0.985f), ("Servant_M1", 0.64f), ("OutsideServant_4", 0.40f),
            ("Servant_F3", 0.93f), ("OutsideServant_3", 0.10f), ("Servant_M3", 0.045f), ("OutsideServant_5", 0.87f),
        };
        private static readonly (string Model, float Hue)[] OutsideCast =
        {
            ("OutsideServant_2", OwnColours), ("OutsideServant_5", OwnColours), ("OutsideServant_3", OwnColours), ("OutsideServant_4", OwnColours),
            ("OutsideServant_1", OwnColours), ("OutsideServant_5", OwnColours), ("OutsideServant_1", OwnColours), ("OutsideServant_4", OwnColours),
        };

        [MenuItem("Ashes/Characters/Add Servant Looks")]
        public static void AddServantLooks()
        {
            var log = new StringBuilder("[Ashes Servant Looks] ");
            var ac = AssetDatabase.LoadAssetAtPath<AnimatorController>(AnimFolder + "/AC_NPC.controller");
            if (ac == null) { Debug.LogError("[Ashes Servant Looks] No animator controller."); return; }
            if (!AssetDatabase.IsValidFolder(DyedFolder)) AssetDatabase.CreateFolder(OutsideFolder, "Dyed");
            MakeCast("Inside", InsideCast, ac, log);
            MakeCast("Outside", OutsideCast, ac, log);
            AssetDatabase.SaveAssets();
            Debug.Log(log.ToString());
        }

        /// <summary>The carriage's driver (Merve 08.12, Tuana's model).</summary>
        [MenuItem("Ashes/Characters/Add The Driver")]
        public static void AddDriver()
        {
            var log = new StringBuilder("[Ashes Driver] ");
            MakeCast("Driver", new[] { ("Driver", OwnColours) }, AssetDatabase.LoadAssetAtPath<AnimatorController>(AnimFolder + "/AC_NPC.controller"), log);
            AssetDatabase.SaveAssets();
            Debug.Log(log.ToString());
        }

        private static void MakeCast(string place, (string Model, float Hue)[] cast, AnimatorController ac, StringBuilder log)
        {
            string folder = "Assets/_Project/Resources/" + place;
            if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder("Assets/_Project/Resources", place);
            for (int i = 0; i < cast.Length; i++)
            {
                string from = (cast[i].Model == "Driver" ? "Assets/_Project/Art/Characters/Driver_VRoid" : cast[i].Model.StartsWith("Noble_") ? NobleFolder : cast[i].Model.StartsWith("Outside") ? OutsideFolder : ServantFolder) + "/" + cast[i].Model + ".vrm";
                var vrm = AssetDatabase.LoadMainAssetAtPath(from) as GameObject;
                if (vrm == null) { log.AppendLine("missing " + from); continue; }
                var root = new GameObject(place == "Nobles" ? "P_" + cast[i].Model : "P_" + place + "_" + (i + 1));
                var body = root.AddComponent<CapsuleCollider>();
                body.center = new Vector3(0f, 0.9f, 0f);
                body.height = 1.8f;
                body.radius = 0.25f;
                GameObject model = InstallVrm(root, vrm, "Model", ac, log);
                var perf = model.GetComponent(System.Type.GetType("Ashes.Characters.VRoidPerformance, Ashes.VRoid"));
                if (perf != null) { var so = new SerializedObject(perf); so.FindProperty("StandingOnly").boolValue = true; so.ApplyModifiedPropertiesWithoutUndo(); }
                if (cast[i].Hue >= 0f) DyeClothes(model, root.name, cast[i].Hue);
                PrefabUtility.SaveAsPrefabAsset(root, folder + "/" + root.name + ".prefab");
                log.AppendLine(root.name + " " + cast[i].Model);
                Object.DestroyImmediate(root);
            }
        }

        // The clothes' main colour becomes this hue, the other colours keep their distance to it; light and dark stay.
        private static void DyeClothes(GameObject model, string name, float hue)
        {
            var made = new Dictionary<Material, Material>();
            var pixels = new Dictionary<Texture, Texture2D>();
            var bins = new float[36];
            SkinnedMeshRenderer[] all = model.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            Material[] cloth = all.SelectMany(r => r.sharedMaterials).Where(m => m != null && m.name.Contains("Tops") && m.name.Contains("CLOTH")).Distinct().ToArray();
            foreach (Material m in cloth)
                foreach (string property in new[] { "_MainTex", "_ShadeTex" })
                {
                    Texture t = m.HasProperty(property) ? m.GetTexture(property) : null;
                    if (t == null || pixels.ContainsKey(t)) continue;
                    int w = Mathf.Min(1024, t.width), h = Mathf.Min(1024, t.height);
                    var rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                    RenderTexture before = RenderTexture.active;
                    Graphics.Blit(t, rt);
                    RenderTexture.active = rt;
                    var copy = new Texture2D(w, h, TextureFormat.RGBA32, false);
                    copy.ReadPixels(new Rect(0, 0, w, h), 0, 0);
                    RenderTexture.active = before;
                    RenderTexture.ReleaseTemporary(rt);
                    pixels[t] = copy;
                    foreach (Color c in copy.GetPixels())
                    {
                        Color.RGBToHSV(c, out float ch, out float cs, out float cv);
                        bins[Mathf.Min(35, (int)(ch * 36f))] += cs * cv * c.a;
                    }
                }
            float shift = hue - (System.Array.IndexOf(bins, bins.Max()) + 0.5f) / 36f;
            var dyed = new Dictionary<Texture, Texture2D>();
            foreach (var pair in pixels)
            {
                Color[] px = pair.Value.GetPixels();
                float sat = 0f, weight = 0.001f;
                foreach (Color c in px) { Color.RGBToHSV(c, out _, out float cs, out _); sat += cs * c.a; weight += c.a; }
                sat /= weight;
                bool grey = sat < 0.25f; // the old servants' greyish cloth is coloured through; black and white (the belt) stays
                for (int i = 0; i < px.Length; i++)
                {
                    Color.RGBToHSV(px[i], out float h, out float s, out float v);
                    if (sat < 0.02f || (!grey && s < 0.08f)) continue;
                    Color d = grey ? Color.HSVToRGB(Mathf.Repeat(hue, 1f), 0.58f, v * 0.85f) : Color.HSVToRGB(Mathf.Repeat(h + shift, 1f), Mathf.Min(s * 1.1f, 0.68f), v);
                    d.a = px[i].a;
                    px[i] = d;
                }
                pair.Value.SetPixels(px);
                string path = DyedFolder + "/T_" + name + "_" + dyed.Count + ".png";
                File.WriteAllBytes(path, pair.Value.EncodeToPNG());
                Object.DestroyImmediate(pair.Value);
                AssetDatabase.ImportAsset(path);
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                importer.alphaIsTransparency = true;
                importer.maxTextureSize = 1024;
                importer.SaveAndReimport();
                dyed[pair.Key] = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            }
            foreach (Material m in cloth)
            {
                var mat = new Material(m) { name = "M_" + name + "_" + made.Count };
                foreach (string property in new[] { "_MainTex", "_ShadeTex" })
                    if (m.HasProperty(property) && m.GetTexture(property) != null) mat.SetTexture(property, dyed[m.GetTexture(property)]);
                string path = DyedFolder + "/" + mat.name + ".mat";
                AssetDatabase.DeleteAsset(path);
                AssetDatabase.CreateAsset(mat, path);
                made[m] = mat;
            }
            foreach (SkinnedMeshRenderer r in all)
            {
                Material[] own = r.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < own.Length; i++) if (own[i] != null && made.TryGetValue(own[i], out Material now)) { own[i] = now; changed = true; }
                if (changed) r.sharedMaterials = own;
            }
        }
    }
}
