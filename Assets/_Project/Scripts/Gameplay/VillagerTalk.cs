// AI-assisted: Claude Code, 07.12.2026, what the people outside the palace say (Merve 07.12: filler NPCs outside, small talking scenes): one short exchange each, per chapter. Reviewed by: pending.
using UnityEngine;

namespace Ashes.Gameplay
{
    public static class VillagerTalk
    {
        /// <summary>x and z of the places outside: the foot of the stairs, the temple front, the palms, the sundial walk, the ruins road.</summary>
        public static readonly Vector2[] Spots =
        {
            new Vector2(-4f, -203f), new Vector2(-2.5f, -202f), new Vector2(3f, -188f), new Vector2(-4f, -187f),
            new Vector2(22f, -186f), new Vector2(-18f, -184f), new Vector2(56f, -153f), new Vector2(0f, -118f),
        };

        public static string[] For(int chapter, int person)
        {
            string[][] talks = Talks[Mathf.Clamp(chapter, 1, Talks.Length) - 1];
            return talks[person % talks.Length];
        }

        private static readonly string[][][] Talks =
        {
            new[]
            {
                new[] { "Pilgrim: You're the new dancer. I walked nine days to see the palace of the sun, and it's colder than home.", "Sahra: And yet you stayed.", "Pilgrim: Where else is there light to pray to?" },
                new[] { "Water carrier: My grandmother says you couldn't look at the sun when she was a girl.", "Water carrier: I look at it every day. It looks like a coin somebody rubbed too long." },
                new[] { "Trader: Thirty nights to the Long Flame. Nobody buys jewels before it. They buy candles.", "Sahra: Then sell candles.", "Trader: I do. Keep one close, dancer." },
                new[] { "Old servant: The fountain in the garden never stops. Out here we count the cups.", "Old servant: Go with her light, girl." },
            },
            new[]
            {
                new[] { "Pilgrim: Guards turned over every cart this morning. For a knife, they say!", "Sahra: In a palace full of kitchens.", "Pilgrim: That's what I said. Not to their faces." },
                new[] { "Water carrier: They searched my jars. All of them. What did they think, that I'd drown a blade?" },
                new[] { "Trader: Ash-walkers, that's the word in the market. One of them inside the walls.", "Sahra: Do you believe it?", "Trader: I believe anyone who lost a village might start walking." },
                new[] { "Old servant: When the captain is nervous, the doors are locked early. Be inside before the bell." },
            },
            new[]
            {
                new[] { "Pilgrim: No moon tonight. My village used to leave a lamp in every window on nights like this.", "Sahra: Used to?", "Pilgrim: ...By the last light, dancer. Don't make me say it." },
                new[] { "Water carrier: Is it true the king sees right through a person?", "Sahra: I'll tell you if I find out." },
                new[] { "Trader: He was gentle once, the king. He wept at the temple steps. I saw it.", "Trader: Then the sun went pale, and he stopped." },
                new[] { "Old servant: The old dances greeted the dawn. The new ones only beg for it." },
            },
            new[]
            {
                new[] { "Pilgrim: They've hung the first banners. Eight nights.", "Sahra: You don't look glad.", "Pilgrim: Which village is next? Tell me that, and I'll tell you if I'm glad." },
                new[] { "Water carrier: A rider nearly ran me down by the gate. Royal wax on his bag, and not one word of sorry." },
                new[] { "Trader: I used to trade with a town called Tamra. Figs like honey.", "Sahra: ...I've heard of it.", "Trader: Everyone has. Nobody goes." },
                new[] { "Old servant: Those silks are the king's gift? Walk carefully in them." },
            },
            new[]
            {
                new[] { "Pilgrim: Guards at every door, and all of them facing in. Is that how you keep thieves out?", "Sahra: No. It isn't." },
                new[] { "Water carrier: Plum blossoms in the garden, they say. Out here nothing blooms.", "Sahra: I'll bring you a branch.", "Water carrier: Bring me the rain, if he has that too." },
                new[] { "Trader: A cord like that, I sold one once. Desert weave. The woman who bought it is ash now.", "Sahra: Where did she live?", "Trader: Somewhere that isn't there any more." },
                new[] { "Old servant: Somebody is always three steps behind you, girl. I only thought you should know." },
            },
            new[]
            {
                new[] { "Pilgrim: Tomorrow the Long Flame. I'll stand at the front this time. I want to see her face in it.", "Sahra: Whose?", "Pilgrim: The Goddess. Who else would be in the fire?" },
                new[] { "Water carrier: No village has been named. Everyone is so relieved.", "Water carrier: So why did they tell me to fill every jar by dawn?" },
                new[] { "Trader: I'm leaving before the gate closes. Come with me, dancer. There's room in the cart.", "Sahra: I can't.", "Trader: No. The ones who should never can." },
                new[] { "Old servant: May she rise, child. And if she doesn't, run." },
            },
        };
    }
}
