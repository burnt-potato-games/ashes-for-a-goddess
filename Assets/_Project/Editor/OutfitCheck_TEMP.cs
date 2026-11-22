// TEMPORARY batch check (not committed): dancer outfit prefabs + renders in idle / walk / run poses.
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace Ashes.EditorTools
{
    public static class OutfitCheckTemp
    {
        const string RenderDir = "Assets/_Project/Art/Renders/Characters";

        static void Lights()
        {
            var sunGo = new GameObject("Sun");
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional; sun.shadows = LightShadows.Soft;
            sun.color = new Color(1f, 0.92f, 0.8f); sun.intensity = 1.3f;
            sunGo.transform.rotation = Quaternion.Euler(40f, 150f, 0f);
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.62f, 0.58f, 0.68f);
            RenderSettings.ambientEquatorColor = new Color(0.55f, 0.45f, 0.40f);
            RenderSettings.ambientGroundColor = new Color(0.25f, 0.18f, 0.15f);
        }

        static void RenderTo(Camera cam, string file, int w = 1920, int h = 1080)
        {
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            cam.aspect = (float)w / h;
            cam.targetTexture = rt; cam.Render(); RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply();
            cam.targetTexture = null; RenderTexture.active = null;
            File.WriteAllBytes(file, tex.EncodeToJPG(90));
            Debug.Log("[OCHECK] render " + file);
        }

        static GameObject Place(string prefab, Vector3 pos, float yaw, float speed, float time)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(prefab));
            go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw, 0));
            var a = go.GetComponentInChildren<Animator>();
            a.cullingMode = AnimatorCullingMode.AlwaysAnimate;   // no camera renders during the update in batch mode
            a.Rebind();
            a.SetFloat("Speed", speed);
            for (float t = 0; t < time; t += 1f / 30f) a.Update(1f / 30f);
            return go;
        }

        static Camera Cam()
        {
            var camGo = new GameObject("Cam");
            var cam = camGo.AddComponent<Camera>();
            camGo.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
            cam.fieldOfView = 30f; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.3f, 0.26f, 0.32f);
            return cam;
        }

        static void Scene()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.transform.localScale = new Vector3(30f, 0.2f, 30f); floor.transform.position = new Vector3(0, -0.1f, 0);
            floor.GetComponent<Renderer>().sharedMaterial = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = new Color(0.62f, 0.5f, 0.38f) };
            Lights();
        }

        public static void Run()
        {
            CharacterSetup.SetUpDancers();
            const string S = "Assets/_Project/Prefabs/Player/P_Sahra_Dancer.prefab";
            const string Z = "Assets/_Project/Prefabs/Characters/P_Zafir_Dancer.prefab";
            const string Z2 = "Assets/_Project/Prefabs/Characters/P_Zafir_Dancer_NoKnife.prefab";
            foreach (string p in new[] { S, Z, Z2 })
            {
                var g = AssetDatabase.LoadAssetAtPath<GameObject>(p);
                var smrs = g.GetComponentsInChildren<SkinnedMeshRenderer>(true);
                Debug.Log("[OCHECK] " + p + " meshes: " + string.Join(", ", smrs.Select(s => s.name + (s.gameObject.activeSelf ? "" : "(off)") + "[" + string.Join("/", s.sharedMaterials.Select(m => m ? m.name : "null")) + "] missingBones=" + s.bones.Count(b => b == null))));
            }

            // 1. idle, front and back
            Scene();
            Place(S, new Vector3(-0.6f, 0, 0), 0, 0, 0.6f);
            Place(Z, new Vector3(0.6f, 0, 0), -10, 0, 0.6f);
            var cam = Cam();
            cam.transform.position = new Vector3(0f, 1.2f, 5.2f); cam.transform.LookAt(new Vector3(0f, 0.95f, 0f));
            RenderTo(cam, RenderDir + "/Outfits_01_Dancers_Idle.jpg");
            cam.transform.position = new Vector3(0f, 1.3f, -5.2f); cam.transform.LookAt(new Vector3(0f, 0.95f, 0f));
            RenderTo(cam, RenderDir + "/Outfits_02_Dancers_Back.jpg");

            // 2. close-ups: Sahra's veil and hair, Zafir's sheath with and without the knife
            Scene();
            Place(S, new Vector3(0, 0, 0), 150, 0, 0.6f);
            cam = Cam(); cam.fieldOfView = 28f;
            cam.transform.position = new Vector3(-0.9f, 1.6f, -1.2f); cam.transform.LookAt(new Vector3(0, 1.4f, 0));
            RenderTo(cam, RenderDir + "/Outfits_03_Sahra_Veil.jpg", 1280, 1280);
            Scene();
            Place(Z, new Vector3(-0.45f, 0, 0), 0, 0, 0.6f);
            Place(Z2, new Vector3(0.45f, 0, 0), 0, 0, 0.6f);
            cam = Cam(); cam.fieldOfView = 30f;
            cam.transform.position = new Vector3(0f, 1.0f, 2.4f); cam.transform.LookAt(new Vector3(0, 0.85f, 0));
            RenderTo(cam, RenderDir + "/Outfits_04_Zafir_Knife_and_Ch2.jpg");

            // 3. walk and run: four moments of each cycle side by side (side view), to check for clipping
            foreach (var (label, speed, cycle) in new[] { ("Walk", 0.95f, 1.1f), ("Run", 4.8f, 0.7f) })
            {
                Scene();
                for (int i = 0; i < 4; i++)
                {
                    float t = 1.0f + cycle * i / 4f;
                    Place(S, new Vector3(-2.7f + i * 1.8f, 0, 0), 90, speed, t);           // facing +X, seen from the side
                    Place(Z, new Vector3(-2.7f + i * 1.8f, 0, -1.8f), 90, speed, t);
                }
                cam = Cam(); cam.fieldOfView = 34f;
                cam.transform.position = new Vector3(0f, 1.4f, 8f); cam.transform.LookAt(new Vector3(0f, 0.9f, -0.9f));
                RenderTo(cam, RenderDir + "/Outfits_0" + (label == "Walk" ? "5" : "6") + "_" + label + "_Side.jpg");
                cam.transform.position = new Vector3(7.5f, 1.3f, 3.5f); cam.transform.LookAt(new Vector3(0f, 0.85f, -0.9f));
                RenderTo(cam, RenderDir + "/Outfits_0" + (label == "Walk" ? "7" : "8") + "_" + label + "_Front.jpg");
            }
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        }
    }
}
