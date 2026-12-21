// AI-assisted: Claude, 21.12.2026, imports Kayra's Mixamo crowd clips (Resources/CrowdReactions) as looping humanoid clips, plus a play-mode test menu (Kayra's animation task: crowd reactions after dance night). Reviewed by: pending.
using Ashes.Gameplay;
using UnityEditor;
using UnityEngine;

namespace Ashes.Crowd.Editor
{
    /// <summary>Mixamo FBX (Without Skin) -> Humanoid avatar from the file itself, one looping clip named after the file, in place.</summary>
    public class CrowdClipImporter : AssetPostprocessor
    {
        public const string Folder = "Assets/_Project/Animation/CrowdReactions/Resources/CrowdReactions/";

        private static bool Ours(string path) => path.Replace('\\', '/').StartsWith(Folder) && path.EndsWith(".fbx", System.StringComparison.OrdinalIgnoreCase);

        private void OnPreprocessModel()
        {
            if (!Ours(assetPath)) return;
            var importer = (ModelImporter)assetImporter;
            importer.importAnimation = true;
            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.importBlendShapes = false;
            importer.importCameras = false;
            importer.importLights = false;
        }

        private void OnPreprocessAnimation()
        {
            if (!Ours(assetPath)) return;
            var importer = (ModelImporter)assetImporter;
            ModelImporterClipAnimation[] clips = importer.clipAnimations;
            if (clips == null || clips.Length == 0) clips = importer.defaultClipAnimations;
            if (clips == null || clips.Length == 0) return;
            string name = System.IO.Path.GetFileNameWithoutExtension(assetPath);
            var clip = clips[0];
            clip.name = name;
            clip.loopTime = true;
            clip.loopPose = true;
            clip.lockRootRotation = true;
            clip.lockRootHeightY = true;
            clip.lockRootPositionXZ = true;
            clip.keepOriginalOrientation = true;
            clip.keepOriginalPositionY = true;
            clip.keepOriginalPositionXZ = true;
            importer.clipAnimations = new[] { clip };
        }

        [MenuItem("Ashes/Animation/Crowd: reimport clips")]
        private static void Reimport()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:Model", new[] { Folder.TrimEnd('/') }))
                AssetDatabase.ImportAsset(AssetDatabase.GUIDToAssetPath(guid), ImportAssetOptions.ForceUpdate);
            Debug.Log("[Ashes Crowd] Crowd clips reimported.");
        }

        [MenuItem("Ashes/Animation/Crowd: test applause (Great)")]
        private static void TestGreat() => Test(DanceOutcome.Great);

        [MenuItem("Ashes/Animation/Crowd: test applause (Fine)")]
        private static void TestFine() => Test(DanceOutcome.Fine);

        [MenuItem("Ashes/Animation/Crowd: test applause (Great)", true)]
        private static bool CanTestGreat() => Application.isPlaying;

        [MenuItem("Ashes/Animation/Crowd: test applause (Fine)", true)]
        private static bool CanTestFine() => Application.isPlaying;

        private static void Test(DanceOutcome outcome)
        {
            int n = CrowdApplause.Applaud(outcome); // around Sahra, wherever she stands
            Debug.Log("[Ashes Crowd] " + outcome + ": " + n + " watchers react (within " + CrowdApplauseRules.Radius + " m of Sahra).");
        }
    }
}
