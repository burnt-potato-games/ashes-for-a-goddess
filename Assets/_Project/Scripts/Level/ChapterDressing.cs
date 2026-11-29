// AI-assisted: Claude Code, 22.11.2026, shows or hides palace dressing per chapter and phase (Phase 8). Reviewed by: pending.
using Ashes.Core;
using UnityEngine;

namespace Ashes.Level
{
    /// <summary>
    /// On GameObjects that change per chapter (banners from Chapter 4, plum blossoms in Chapter 5, fewer
    /// lanterns in Chapter 3, night-only lantern lights). DayNightManager turns the listed objects on when the
    /// chapter and phase match and off otherwise. Put it on a parent and list the children, so the component
    /// itself stays active.
    /// </summary>
    public class ChapterDressing : MonoBehaviour, IChapterFilter
    {
        [SerializeField, Range(0, 7)] private int _fromChapter;
        [SerializeField, Range(0, 7)] private int _toChapter;
        [SerializeField] private DayPhaseMask _phases = DayPhaseMask.All;

        [Tooltip("Objects to show; empty = the children of this object.")]
        [SerializeField] private GameObject[] _objects = new GameObject[0];

        public int FromChapter => _fromChapter;
        public int ToChapter => _toChapter;
        public DayPhaseMask Phases => _phases;

        public void Configure(int fromChapter, int toChapter, DayPhaseMask phases)
        {
            _fromChapter = fromChapter;
            _toChapter = toChapter;
            _phases = phases;
        }

        public void Apply(int chapter, DayPhase phase)
        {
            bool show = ChapterRules.Matches(this, chapter, phase);
            if (_objects != null && _objects.Length > 0)
            {
                foreach (GameObject item in _objects)
                {
                    if (item != null && item != gameObject) item.SetActive(show);
                }
                return;
            }
            foreach (Transform child in transform)
            {
                child.gameObject.SetActive(show);
            }
        }
    }
}
