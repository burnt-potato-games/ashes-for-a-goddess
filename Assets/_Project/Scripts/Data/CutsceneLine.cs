// AI-assisted: Claude Code, 17.11.2026, cutscene line shape (Phase 4 data class; the cutscene system comes in Phase 14). Reviewed by: pending.
using System;

namespace Ashes.Data
{
    [Serializable]
    public class CutsceneLine
    {
        public string Part = "";
        public string Background = "";
        public string Speaker = "";
        public string Line = "";
        public string Route = "";
    }
}
