// AI-assisted: Claude Code, 17.11.2026, shared enums for the game data (Phase 4). Reviewed by: pending.
namespace Ashes.Data
{
    /// <summary>How Sahra can get a clue (technical_design.md 2.2 ClueData).</summary>
    public enum ClueSource
    {
        Talk,
        Eavesdrop,
        DanceReward,
        Object,
    }

    /// <summary>Content = offline answer; Hesitate = one evasive line when the model is online but fails.</summary>
    public enum FallbackType
    {
        Content,
        Hesitate,
    }
}
