// AI-assisted: Claude Code, 14.12.2026, nobles and pilgrims outside the palace, in the water temple and in the Crimson Zenith (Merve 14.12: "maybe add more npcs outside palace aswell, some in the crimson zenith, and some in the water temple, scatter them here and there"): who stands where, what they do and what they say per chapter. PalaceLife puts them there. Reviewed by: pending.
// AI-assisted: Claude Code, 15.12.2026, two nobles in the Crimson Zenith sit on its benches (polish list D1). Reviewed by: pending.
// AI-assisted: Claude Code, 15.12.2026, four more nobles sit on the Crimson Zenith's pews (Merve 15.12). Reviewed by Merve Özal.
// AI-assisted: Claude Code, 16.12.2026, KneelByFire: floor spots beside the Zenith's big fire where nobles in short dresses kneel instead of sitting. Reviewed by Merve Özal.
using Ashes.Level;
using UnityEngine;

namespace Ashes.Gameplay
{
    public static class OutsideNobles
    {
        public enum Area { Outside, WaterTemple, Zenith }

        public struct Place
        {
            /// <summary>"Noble_F1" (Resources/Nobles) or "Outside_3" (Resources/Outside, a pilgrim).</summary>
            public string Look;
            public Area Where;
            public Vector3 At;
            public float Yaw;
            /// <summary>Strolls around its place; whoever holds an act stays (the level has a NavMesh everywhere since 14.12).</summary>
            public bool Walks => Act == null && !Sits;
            /// <summary>Sits on the nearest bench, facing the fire (polish D1).</summary>
            public bool Sits;
            /// <summary>Held act ("Kneel"); null = looks about and talks to a neighbour.</summary>
            public string Act;

            public bool Noble => Look.StartsWith("Noble_");
            public bool Female => Look.Contains("_F");
        }

        // The aisle of the Crimson Zenith runs from its entrance to the fire, 45 degrees between x and z.
        private static readonly Vector3 ZenithDoor = new Vector3(145.7f, -54.6f, 39.8f);
        private const float Aisle = 45f;
        /// <summary>Which way the Zenith's aisle runs (ZenithDoors face it).</summary>
        public const float AisleYaw = Aisle;

        /// <summary>Metres along the aisle and to its right.</summary>
        public static Vector3 InZenith(float along, float right) => ZenithDoor + Quaternion.Euler(0f, Aisle, 0f) * new Vector3(right, 0f, along);

        public static readonly Place[] Places =
        {
            // Outside: by the temple front, on the path between the temples and near the way up to the Crimson Zenith.
            new Place { Look = "Noble_F1", Where = Area.Outside, At = new Vector3(-12f, -74.2f, -192f), Yaw = 60f },
            new Place { Look = "Noble_M1", Where = Area.Outside, At = new Vector3(-10.6f, -74.2f, -191.2f), Yaw = 240f },
            new Place { Look = "Noble_F5", Where = Area.Outside, At = new Vector3(2.1f, -72.8f, -82.8f), Yaw = 100f },
            new Place { Look = "Outside_3", Where = Area.Outside, At = new Vector3(-91f, -71.2f, -84.5f), Yaw = 90f },
            new Place { Look = "Noble_M2", Where = Area.Outside, At = new Vector3(104.6f, -69.2f, 2.4f), Yaw = 45f },
            new Place { Look = "Outside_4", Where = Area.Outside, At = new Vector3(110.5f, -69.6f, -1.2f), Yaw = 20f },

            // The water temple: the plazas before and behind it, the west walkway and the goddess's statue.
            new Place { Look = "Noble_F4", Where = Area.WaterTemple, At = new Vector3(3f, -75.4f, -183.2f), Yaw = 300f },
            new Place { Look = "Noble_F2", Where = Area.WaterTemple, At = new Vector3(1.7f, -75.5f, -182.4f), Yaw = 120f },
            new Place { Look = "Noble_M1", Where = Area.WaterTemple, At = new Vector3(-7.9f, -75.4f, -146f), Yaw = 90f },
            new Place { Look = "Outside_1", Where = Area.WaterTemple, At = new Vector3(-12.5f, -75.4f, -153.1f), Yaw = 270f, Act = "Kneel" },
            new Place { Look = "Noble_F3", Where = Area.WaterTemple, At = new Vector3(-13.5f, -75.4f, -154.4f), Yaw = 270f },
            new Place { Look = "Outside_2", Where = Area.WaterTemple, At = new Vector3(1.6f, -75.2f, -121.5f), Yaw = 200f },

            // The Crimson Zenith: a talk by the door, one by the side, the faithful near the fire.
            new Place { Look = "Noble_M2", Where = Area.Zenith, At = InZenith(3f, -4.2f), Yaw = Aisle + 90f },
            new Place { Look = "Noble_F1", Where = Area.Zenith, At = InZenith(3.2f, -2.8f), Yaw = Aisle - 90f },
            new Place { Look = "Noble_F5", Where = Area.Zenith, At = InZenith(10.2f, 5f), Yaw = Aisle, Sits = true },
            new Place { Look = "Outside_5", Where = Area.Zenith, At = InZenith(29.5f, -1.5f), Yaw = Aisle, Act = "Kneel" },
            new Place { Look = "Outside_6", Where = Area.Zenith, At = InZenith(29.8f, 1.6f), Yaw = Aisle, Act = "Kneel" },
            new Place { Look = "Noble_F2", Where = Area.Zenith, At = InZenith(27f, 0.2f), Yaw = Aisle },
            new Place { Look = "Noble_M1", Where = Area.Zenith, At = InZenith(28f, -7f), Yaw = Aisle, Sits = true },
            new Place { Look = "Noble_F4", Where = Area.Zenith, At = InZenith(14f, -10.5f), Yaw = Aisle + 60f },
            // Merve 15.12 "npcs are still not sitting in the temple": four more on the pews, facing the fire.
            new Place { Look = "Noble_M2", Where = Area.Zenith, At = InZenith(6f, -5f), Yaw = Aisle, Sits = true },
            new Place { Look = "Noble_F3", Where = Area.Zenith, At = InZenith(14f, 5f), Yaw = Aisle, Sits = true },
            new Place { Look = "Noble_F1", Where = Area.Zenith, At = InZenith(18f, -5f), Yaw = Aisle, Sits = true },
            new Place { Look = "Noble_M1", Where = Area.Zenith, At = InZenith(22f, 5f), Yaw = Aisle, Sits = true },
        };

        /// <summary>Solid floor with room for a person at this place or up to 2 m beside it; false = nowhere to stand.</summary>
        /// <summary>Where a noble in a short dress kneels instead of sitting: around the Zenith's big fire, off the carpet (Merve 16.12).</summary>
        public static readonly Vector3[] KneelByFire = { ByFire(-2.7f, 0.8f), ByFire(2.7f, 0.8f), ByFire(-4.2f, -1.2f), ByFire(4.2f, -1.2f), ByFire(-1.6f, 2.2f), ByFire(1.6f, 2.2f) };
        /// <summary>The big brazier at the Zenith's far end.</summary>
        public static Vector3 BigFire => Ashes.Audio.WorldLoops.ZenithFire;
        // A point beside the big fire: `right` across the hall, `before` towards the door.
        private static Vector3 ByFire(float right, float before) { Vector3 p = BigFire + Quaternion.Euler(0f, Aisle, 0f) * new Vector3(right, 0f, -before); p.y = InZenith(0f, 0f).y; return p; } // on the floor, not the brazier's rim

        public static bool FreeSpot(Vector3 wanted, Transform self, out Vector3 at)
        {
            for (int ring = 0; ring <= 4; ring++)
                for (int i = 0; i < (ring == 0 ? 1 : 8); i++)
                {
                    Vector3 p = wanted + Quaternion.Euler(0f, 45f * i, 0f) * Vector3.forward * (0.5f * ring);
                    if (!Physics.Raycast(p + Vector3.up * 1.2f, Vector3.down, out RaycastHit floor, 2.4f, ~0, QueryTriggerInteraction.Ignore) || floor.normal.y < 0.8f) continue;
                    if (self != null && floor.transform.IsChildOf(self)) continue;
                    if (Physics.CheckCapsule(floor.point + Vector3.up * 0.5f, floor.point + Vector3.up * 1.6f, 0.3f, ~0, QueryTriggerInteraction.Ignore)) continue;
                    at = floor.point;
                    return true;
                }
            at = wanted;
            return false;
        }

        /// <summary>What the person at this place says this chapter ("N:" is the speaker).</summary>
        public static string[] For(int chapter, int place)
        {
            Place p = Places[place];
            if (!p.Noble) return VillagerTalk.For(chapter, place);
            string[][] talks = (p.Where == Area.Outside ? Path : p.Where == Area.WaterTemple ? Water : Zenith)[Mathf.Clamp(chapter, 1, 6) - 1];
            int turn = 0; // the how-manieth noble of this area
            for (int i = 0; i < place; i++) if (Places[i].Noble && Places[i].Where == p.Where) turn++;
            string[] lines = (string[])talks[turn % talks.Length].Clone();
            for (int i = 0; i < lines.Length; i++) if (lines[i].StartsWith("N:")) lines[i] = (p.Female ? "Noblewoman" : "Nobleman") + lines[i].Substring(1);
            return lines;
        }

        private static readonly string[][][] Path =
        {
            new[]
            {
                new[] { "N: You're the king's new dancer? Stand in the light. What there is of it.", "Sahra: I'd rather stand in the shade.", "N: Then you came to the right country." },
                new[] { "N: We walk here every morning. One must be seen to be devout before a festival." },
            },
            new[]
            {
                new[] { "N: They searched my rooms. Mine! For a kitchen knife.", "Sahra: Did they find it?", "N: They found my letters, which is worse." },
                new[] { "N: A captain with no thief is a dangerous man. Smile at him, dancer, and keep walking." },
            },
            new[]
            {
                new[] { "N: No moon. My lamps cost more than my horses tonight.", "Sahra: Perhaps sell a horse." },
                new[] { "N: My mother swore the sand used to burn your feet at noon. Feel it now. Like a cellar floor." },
            },
            new[]
            {
                new[] { "N: Silks from the king himself. Do you know how long I have waited for a ribbon?", "Sahra: You may have them.", "N: Don't say that where someone can hear it." },
                new[] { "N: My cousin's lands are three days east. I have told my cousin to visit me. For a long while." },
            },
            new[]
            {
                new[] { "N: A duet before the whole court! We have wagers on which of you falls first.", "Sahra: And what did you wager?", "N: That neither of you will. Don't make me poor." },
                new[] { "N: There are more guards than guests this week. One does wonder who is guarding whom." },
            },
            new[]
            {
                new[] { "N: Tomorrow, then. I have ordered a new dress for it. It seems a strange thing to say aloud." },
                new[] { "N: If the sun comes back tomorrow, I shall be kinder. I've decided.", "Sahra: And if it doesn't?", "N: Then who would see?" },
            },
        };

        private static readonly string[][][] Water =
        {
            new[]
            {
                new[] { "N: This is the last spring that still runs. Put your hand in it. Cold, isn't it?", "Sahra: Everything here is." },
                new[] { "N: They say she wept this pool herself, the Goddess. I say someone dug it. But I say it quietly." },
            },
            new[]
            {
                new[] { "N: I asked the water who stole the knife. It showed me my own face.", "Sahra: And did you steal it?", "N: Ask me when I'm thirsty." },
                new[] { "N: Guards in the pool this morning, up to their belts. The fish were very brave." },
            },
            new[]
            {
                new[] { "N: On a night with no moon you float a candle here for somebody lost.", "Sahra: How many are there?", "N: I stopped counting at the second jetty." },
                new[] { "N: The water is a hand lower than last year. I put a scratch on the stone. Don't tell the priests." },
            },
            new[]
            {
                new[] { "N: Eight nights. Nobody says a village's name any more. Have you noticed?", "Sahra: I've noticed." },
                new[] { "N: My son drew the sun. He used grey. I gave him the yellow, and he asked me what it was for." },
            },
            new[]
            {
                new[] { "N: You are the one with the shadow behind you. The tall one, pretending to read the wall.", "Sahra: He's a slow reader." },
                new[] { "N: I come here because the water doesn't carry gossip to the king. Everything else does." },
            },
            new[]
            {
                new[] { "N: Wash your hands here before the festival. It's the custom.", "Sahra: To be clean?", "N: To have been seen doing it." },
                new[] { "N: I dreamed the pool was on fire, and nobody was afraid. Isn't that odd?" },
            },
        };

        private static readonly string[][][] Zenith =
        {
            new[]
            {
                new[] { "N: Keep your voice down. The fire hears, or so they teach us." },
                new[] { "N: Look at her wings. Whoever carved that had seen something rise.", "Sahra: Or wanted to." },
                new[] { "N: My family paid for these benches. Not one of us has ever sat through the whole prayer." },
            },
            new[]
            {
                new[] { "N: It never goes out, this fire. Nine priests, day and night, and a great deal of cedar.", "Sahra: And the sun?", "N: The sun has no priests. Perhaps that's the trouble." },
                new[] { "N: Pray for the captain. He looks like a man who lost a knife and found a rope." },
                new[] { "N: I light one candle for the king, and one for whoever has to stand near him." },
            },
            new[]
            {
                new[] { "N: The flame leaned toward you when you came in. A draught, I'm sure.", "Sahra: I'm sure." },
                new[] { "N: He used to kneel right there, the king. Now he stands. I liked him better kneeling." },
                new[] { "N: On moonless nights this is the only bright room in the kingdom. So we all become faithful." },
            },
            new[]
            {
                new[] { "N: They are stacking wood behind the altar. So much of it. One would think winter was coming." },
                new[] { "N: Read the old wall, there. It says she gives. It doesn't say a word about taking.", "Sahra: Does anyone else read it?", "N: Not aloud." },
                new[] { "N: I asked the priest which town it will be. He said, the Goddess chooses. He was looking at a map." },
            },
            new[]
            {
                new[] { "N: Sit a moment, dancer. You look like someone carrying a full cup through a crowd." },
                new[] { "N: They've polished the great bowl. I could see my face in it. I didn't care to." },
                new[] { "N: My grandmother said the bird burns and comes back. Nobody ever told me what happens to the branch." },
            },
            new[]
            {
                new[] { "N: Tomorrow you won't be able to move in here. Remember it like this. Quiet." },
                new[] { "N: No town was named. I should be glad. Why am I not glad?", "Sahra: Because they still need a fire.", "N: ...Go home, dancer. Please." },
                new[] { "N: By her light. That's what we say. I have said it all my life, and tonight I heard it." },
            },
        };
    }
}
