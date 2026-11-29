// AI-assisted: Claude Code, 22.11.2026, day phases and room ids for the day/night flow (Phase 8). Reviewed by: pending.
using System;

namespace Ashes.Core
{
    /// <summary>The phases of one palace chapter (technical_design.md: DayPhase).</summary>
    public enum DayPhase
    {
        Day,
        Night,
        KeyScene,
        Ending,
    }

    /// <summary>Several phases at once, for spawn points and chapter dressing.</summary>
    [Flags]
    public enum DayPhaseMask
    {
        None = 0,
        Day = 1,
        Night = 2,
        KeyScene = 4,
        Ending = 8,
        All = Day | Night | KeyScene | Ending,
    }

    /// <summary>Rooms of the palace (technical_design.md: RoomId, derived).</summary>
    public enum RoomId
    {
        DancersQuarters,
        GardenOfDusk,
        GuardPost,
        CityGate,
        ThroneHall,
        KingsChamber,
        RooftopTerrace,
        GardenOfDawn,
        Temple,
    }

    public static class DayPhaseExtensions
    {
        /// <summary>The mask bit for one phase.</summary>
        public static DayPhaseMask ToMask(this DayPhase phase)
        {
            return (DayPhaseMask)(1 << (int)phase);
        }

        /// <summary>True when the mask holds the phase.</summary>
        public static bool Includes(this DayPhaseMask mask, DayPhase phase)
        {
            return (mask & phase.ToMask()) != 0;
        }
    }
}
