// AI-assisted: Claude Code, 07.12.2026, the extra animations (Merve 07.12: "multiple animations that fit their jobs"): Resources/SO_Acts lists the clips by a short name, the Animator Controllers have a state of the same name ("Act_Laugh"). The clips are from local packs; without a pack the clip is missing and the act is skipped. Reviewed by: pending.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Ashes.Gameplay
{
    [CreateAssetMenu(menuName = "Ashes/Act Set")]
    public class ActSet : ScriptableObject
    {
        public const string StatePrefix = "Act_";

        [Serializable]
        public struct Act
        {
            public string Name;
            public AnimationClip Clip;
        }

        public List<Act> Acts = new List<Act>();

        private static ActSet _loaded;
        private Dictionary<string, AnimationClip> _byName;

        private static ActSet Loaded => _loaded != null ? _loaded : _loaded = Resources.Load<ActSet>("SO_Acts");

        /// <summary>The clip of an act; null when there is none (or its pack is not on this PC).</summary>
        public static AnimationClip Find(string act)
        {
            ActSet set = Loaded;
            if (set == null || string.IsNullOrEmpty(act)) return null;
            if (set._byName == null)
            {
                set._byName = new Dictionary<string, AnimationClip>();
                foreach (Act a in set.Acts) if (a.Clip != null) set._byName[a.Name] = a.Clip;
            }
            return set._byName.TryGetValue(act, out AnimationClip clip) ? clip : null;
        }
    }
}
