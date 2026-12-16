// AI-assisted: Claude Code, 15.12.2026, nobles inside the palace and a fuller Throne Hall (Merve 15.12: "the throne room area should always be with more npc because i hear loud murmuring there. add nobles inside the palace aswell."). Reviewed by: pending.
// AI-assisted: Claude Code, 16.12.2026, the Throne Hall pairs off the arch's steps: one pair each side of the dance platform, two pairs moved to the courtyard, garden and fountain (Merve 16.12). Reviewed by Merve Özal.
using UnityEngine;

namespace Ashes.Gameplay
{
    /// <summary>
    /// The court inside the palace (placed by PalaceLife). In the Throne Hall two pairs stand and talk beside the dance
    /// floor and two sit on its benches, by day and before the night's dance, in Chapters 1-6; its carpets are not on the NavMesh, so they stand on
    /// the floor itself and do not walk. Ten more nobles stroll the courtyard, the fountain, the garden and the entrance
    /// by day. Each has an [E] talk (and gossip, see Gossip).
    /// </summary>
    public static class PalaceNobles
    {
        public struct Place
        {
            public string Look;
            /// <summary>Throne Hall: a fixed spot (x, floor, z); elsewhere the PalaceLife room it starts in.</summary>
            public Vector3 At;
            public string Room;
            public float Yaw;
            /// <summary>Sits on the bench at At, facing the dance floor (polish D1).</summary>
            public bool Sits;

            public bool InThroneHall => Room == null;
            public static readonly Vector3 DanceFloor = new Vector3(1.6f, -57f, -350f);
            public bool Female => Look.Contains("_F");
        }

        // The Throne Hall (15.12.2026, read from the level): walls at x -4.6 and 7.6, the statue and the two couches by the
        // entrance (z -345..-350), the dance platform (x -1.5..4.6, z -353..-347), the arch to the throne at z -359, a guard at
        // (4.4, -357). The pairs stand on the open floor between the platform and the arch.
        public static readonly Place[] Places =
        {
            // Merve 16.12 "they wait in front of stairs": one pair on each side of the dance platform, away from the arch's
            // steps; the other two pairs talk in the courtyard (same order, so each keeps its lines).
            new Place { Look = "Noble_F3", At = new Vector3(-3.7f, -57f, -352.4f), Yaw = 90f },
            new Place { Look = "Noble_M2", At = new Vector3(-2.6f, -57f, -352.6f), Yaw = 270f },
            new Place { Look = "Noble_F1", Room = "Courtyard" },
            new Place { Look = "Noble_M1", Room = "Courtyard" },
            new Place { Look = "Noble_F4", At = new Vector3(6.7f, -57f, -352.4f), Yaw = 270f },
            new Place { Look = "Noble_F2", At = new Vector3(5.6f, -57f, -352.6f), Yaw = 90f },
            new Place { Look = "Noble_M2", Room = "Garden" },
            new Place { Look = "Noble_F5", Room = "Fountain" },
            new Place { Look = "Noble_M1", At = new Vector3(-3.4f, -56.9f, -349.9f), Sits = true },
            new Place { Look = "Noble_F3", At = new Vector3(6.7f, -56.9f, -347f), Sits = true },

            new Place { Look = "Noble_F2", Room = "Courtyard" },
            new Place { Look = "Noble_M1", Room = "Courtyard" },
            new Place { Look = "Noble_F5", Room = "Fountain" },
            new Place { Look = "Noble_F4", Room = "Garden" },
            new Place { Look = "Noble_M2", Room = "Garden" },
            new Place { Look = "Noble_F1", Room = "Entrance" },
        };

        /// <summary>The Throne Hall is full by day and before the dance; the others are about only by day; nobody in Chapter 7.</summary>
        public static bool Here(Place place, int chapter, Ashes.Core.DayPhase phase)
        {
            if (chapter < 1 || chapter >= 7) return false;
            return phase == Ashes.Core.DayPhase.Day || (place.InThroneHall && phase == Ashes.Core.DayPhase.Night);
        }

        /// <summary>
        /// Floor in the Throne Hall at about the wanted height, with room for a person, up to 2 m from the wanted place.
        /// Not on a planter's ledge or a bench (Merve 15.12): the ray starts just above the floor, so a ledge it starts in is
        /// not hit, and the room check then finds the ledge.
        /// </summary>
        public static bool HallSpot(Vector3 wanted, Transform self, out Vector3 at)
        {
            for (int ring = 0; ring <= 4; ring++)
                for (int i = 0; i < (ring == 0 ? 1 : 8); i++)
                {
                    Vector3 p = wanted + Quaternion.Euler(0f, 45f * i, 0f) * Vector3.forward * (0.5f * ring);
                    if (!Physics.Raycast(p + Vector3.up * 0.6f, Vector3.down, out RaycastHit floor, 1.2f, ~0, QueryTriggerInteraction.Ignore) || floor.normal.y < 0.8f) continue;
                    if (Mathf.Abs(floor.point.y - wanted.y) > 0.35f || (self != null && floor.transform.IsChildOf(self))) continue;
                    if (Physics.CheckCapsule(floor.point + Vector3.up * 0.5f, floor.point + Vector3.up * 1.6f, 0.3f, ~0, QueryTriggerInteraction.Ignore)) continue;
                    at = floor.point;
                    return true;
                }
            at = wanted;
            return false;
        }

        /// <summary>What this noble says this chapter ("N:" is the speaker).</summary>
        public static string[] For(int chapter, int place)
        {
            string[][] talks = Talks[Mathf.Clamp(chapter, 1, 6) - 1];
            string[] lines = (string[])talks[place % talks.Length].Clone();
            for (int i = 0; i < lines.Length; i++) if (lines[i].StartsWith("N:")) lines[i] = (Places[place].Female ? "Noblewoman" : "Nobleman") + lines[i].Substring(1);
            return lines;
        }

        private static readonly string[][][] Talks =
        {
            new[]
            {
                new[] { "N: So you are the new one. The last dancer had better ankles. Don't take it to heart." },
                new[] { "N: The Festival of the Long Flame is coming, and the court already smells of smoke and perfume.", "Sahra: Which is stronger?", "N: Depends who is standing next to you." },
                new[] { "N: The king watches the dancers. We watch the king. It passes the time." },
                new[] { "N: Ask for nothing at court, dancer. Things come to you anyway, and that's worse." },
            },
            new[]
            {
                new[] { "N: A knife, in the palace! My husband slept with his boots on.", "Sahra: Did it help?", "N: Not me." },
                new[] { "N: They searched the dancers' rooms first. Nobody searched ours. Draw your own conclusions." },
                new[] { "N: The captain asks everyone the same question, and writes nothing down. That's what frightens me." },
                new[] { "N: Dance well tonight. A court with a thief in it wants something pretty to look at." },
            },
            new[]
            {
                new[] { "N: No moon tonight. The whole court goes quiet on nights like this.", "Sahra: Why?", "N: Nobody says, dancer. Nobody ever says." },
                new[] { "N: I've stopped counting the lamps. There are never enough." },
                new[] { "N: You've been noticed. Here, that is the same as being warned." },
                new[] { "N: My father remembers when the sun stayed out past noon. I've stopped asking him about it." },
            },
            new[]
            {
                new[] { "N: King's silks on a dancer. The whole hall saw it. Half of us are jealous and the other half are worried." },
                new[] { "N: Letters leave this palace every day now. I wish one would come in." },
                new[] { "N: Your Zafir has very good manners for a dancer. Too good. Where did he learn them?", "Sahra: He's not my Zafir.", "N: Then whose is he?" },
                new[] { "N: Smile at the captain. He hasn't slept in days, and a smile costs you nothing yet." },
            },
            new[]
            {
                new[] { "N: Twice the guards, half the wine. This is no way to prepare a festival." },
                new[] { "N: Those cords you dancers wear, the old desert weave. My grandmother had one. She never took it off.", "Sahra: Why not?", "N: She said it was how they would know her." },
                new[] { "N: The king's servant limps today. The doors in this palace must be very hard." },
                new[] { "N: Stay near the lamps, dancer. The dark corners have ears this week." },
            },
            new[]
            {
                new[] { "N: Tomorrow the Long Flame. I've never seen the king so calm. I don't like it." },
                new[] { "N: Half the guards sent home tonight. Is that a gift or a warning?", "Sahra: Maybe both.", "N: That's what I was afraid of." },
                new[] { "N: I've ordered a new dress for the Long Flame. Red, of course. Everybody will wear red." },
                new[] { "N: Whatever happens tomorrow, dance as if he's watching. He always is." },
            },
        };
    }
}
