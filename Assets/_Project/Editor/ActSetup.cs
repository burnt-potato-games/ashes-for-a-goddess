// AI-assisted: Claude Code, 07.12.2026, fills SO_Acts from the local animation packs (PROTOFACTOR, Dance MoCap, LIFE Conversations) and gives AC_NPC, AC_Sahra and AC_Zafir a state per act. Safe to run again. Reviewed by: pending.
using System.IO;
using System.Linq;
using Ashes.Gameplay;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Ashes.EditorTools
{
    public static class ActSetup
    {
        private static readonly string[] Packs = { "Assets/PROTOFACTOR", "Assets/Dance_MoCap_Collection", "Assets/LIFE_Conversations" };
        private static readonly string[] Controllers = { "AC_NPC", "AC_Sahra", "AC_Zafir" };

        private static readonly (string Act, string File)[] Map =
        {
            ("LookAround", "Humanoid@IdleLookAroundUnarmed"), ("Yawn", "Humanoid@IdleLookAroundScratchYawnUnarmed"),
            ("LookLeft", "Humanoid@Idle1LookLeft"), ("LookRight", "Humanoid@Idle1LookRight"), ("Shift", "Humanoid@Idle1MoveOnSpot"),
            ("TouchCheek", "Humanoid@Idle1TouchCheek"), ("ScratchHead", "Humanoid@Idle1ScratchHead"), ("FootTap", "Humanoid@Idle1FootTap"),
            ("Laugh1", "Humanoid@Idle1LaughA"), ("Laugh2", "Humanoid@Idle1LaughB"), ("Agree", "Humanoid@Idle1AgreeA"), ("Disagree", "Humanoid@Idle1DisagreeA"),
            ("Explain1", "Humanoid@Idle1ExplainA"), ("Explain2", "Humanoid@Idle1ExplainB"), ("Greet", "Humanoid@Idle1Greet"), ("Wave", "Humanoid@Idle1Wave"),
            ("Point", "Humanoid@Idle1PointOut"), ("Surprised", "Humanoid@Idle1SurprisedA"), ("Argue", "Humanoid@Idle1ArgueA"),
            ("Kneel", "Humanoid@IdleKneelCampfire"), ("SitGround", "Humanoid@IdleSitCampfire"), ("SitGround2", "Humanoid@IdleSit2Campfire"),
            ("SitSeat", "Humanoid@IdleSit1"), ("Cheer", "Humanoid@Cheer1"),
            ("TalkCalm", "Convo_01_Low_Key_Loop_IP"), ("TalkWarm", "Convo_02_Up_Beat_Loop_IP"), ("TalkLively", "Convo_03_Animated_Loop_IP"),
            ("TalkArgue", "Convo_05_Argument_1_Loop_IP"), ("TalkSad", "Convo_07_Sad_Loop_IP"), ("TalkListen", "Convo_11_Listening_Loop_IP"),
            ("TalkIdea", "Convo_10_Big_Idea_Loop_IP"),
            ("Dance1", "slow rhythm dance 01"), ("Dance2", "slow rhythm dance 03"), ("Dance3", "slow rhythm dance 06"), ("DanceFast", "mid rhythm dance 01"),
        };

        // On our VRoid characters the packs' clips face backwards: the clip is turned half round and kept in place (import settings of the local pack file).
        private static void TurnAround(string path)
        {
            var importer = AssetImporter.GetAtPath(path) as ModelImporter;
            if (importer == null) return;
            ModelImporterClipAnimation[] clips = importer.clipAnimations.Length > 0 ? importer.clipAnimations : importer.defaultClipAnimations;
            if (clips.Length == 0 || clips.All(c => Mathf.Approximately(c.rotationOffset, 180f))) return;
            foreach (ModelImporterClipAnimation c in clips)
            {
                c.rotationOffset = 180f;
                c.lockRootRotation = true;
                c.lockRootHeightY = true;
            }
            importer.clipAnimations = clips;
            importer.SaveAndReimport();
        }

        [MenuItem("Ashes/Characters/Set Up Acts (animation packs)")]
        public static void Run()
        {
            var files = Packs.Where(Directory.Exists).SelectMany(p => Directory.GetFiles(p, "*.*", SearchOption.AllDirectories))
                .Where(f => f.ToLowerInvariant().EndsWith(".fbx")).ToList();
            const string path = "Assets/_Project/Resources/SO_Acts.asset";
            ActSet set = AssetDatabase.LoadAssetAtPath<ActSet>(path);
            if (set == null)
            {
                set = ScriptableObject.CreateInstance<ActSet>();
                AssetDatabase.CreateAsset(set, path);
            }
            set.Acts.Clear();
            foreach ((string act, string file) in Map)
            {
                string found = files.FirstOrDefault(f => Path.GetFileNameWithoutExtension(f) == file);
                if (found != null) TurnAround(found.Replace(Path.DirectorySeparatorChar, '/'));
                AnimationClip clip = found == null ? null : AssetDatabase.LoadAllAssetsAtPath(found.Replace('\\', '/')).OfType<AnimationClip>().FirstOrDefault(c => !c.name.StartsWith("__preview"));
                if (clip == null) { Debug.LogWarning("[Ashes Acts] no clip for " + act + " (" + file + ")"); continue; }
                Debug.Log("[Ashes Acts] " + act + " = " + clip.name + " " + clip.length.ToString("0.0") + " s" + (clip.isLooping ? " loop" : "") + (clip.isHumanMotion ? "" : " NOT HUMANOID"));
                set.Acts.Add(new ActSet.Act { Name = act, Clip = clip });
            }
            EditorUtility.SetDirty(set);
            foreach (string name in Controllers)
            {
                var ac = AssetDatabase.LoadAssetAtPath<AnimatorController>("Assets/_Project/Art/Animation/" + name + ".controller");
                if (ac == null) continue;
                AnimatorStateMachine machine = ac.layers[0].stateMachine;
                int i = 0;
                foreach (ActSet.Act act in set.Acts)
                {
                    string state = ActSet.StatePrefix + act.Name;
                    AnimatorState s = machine.states.Select(x => x.state).FirstOrDefault(x => x.name == state);
                    if (s == null) s = machine.AddState(state, new Vector3(520f + 240f * (i / 12), 60f * (i % 12), 0f));
                    s.motion = act.Clip;
                    i++;
                }
                EditorUtility.SetDirty(ac);
            }
            AssetDatabase.SaveAssets();
        }
    }
}
