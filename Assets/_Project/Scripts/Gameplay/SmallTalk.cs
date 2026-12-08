// AI-assisted: Claude Code, 08.12.2026, a sentence from everybody (Merve 08.12: "talk with every npc even if it's for like one sentence"): servants, guards on duty, and the story people while their own talk is closed. Reviewed by: pending.
using Ashes.Core;

namespace Ashes.Gameplay
{
    public static class SmallTalk
    {
        private static string Pick(string[] lines, int i) => lines[((i % lines.Length) + lines.Length) % lines.Length];

        private static readonly string[][] Servants =
        {
            new[] { "Mind the hem, the floors are still wet.", "You're the new one. Eat before the dancing, not after.", "The king's cup is never empty. That's my whole life, dancer.", "Follow the fountain if you lose your way. Everyone does, the first week." },
            new[] { "They emptied every chest in the quarters. Guess who folds it all again.", "I saw nothing. I always see nothing.", "A knife, they say. I've got forty in the kitchen, and nobody asked me.", "Keep your head down today." },
            new[] { "No moon tonight. I've been told to bring twice the oil.", "He asked for you by name? ...Wear the good sandals.", "Quiet, isn't it. It gets quiet when he's waiting for something.", "I light the lamps. I don't ask who walks past them." },
            new[] { "Silk like that doesn't come as a gift. It comes as a collar.", "Banners, banners. My arms are falling off.", "A rider came in before dawn. Don't say I said so.", "You look tired. We all look tired." },
            new[] { "Two guards on our door now. To keep us safe, they said.", "The plum tree bloomed. First time since I was a boy.", "There's a man who keeps asking where you are. I said the fountain.", "If I were you, I'd dance badly tonight. But you won't." },
            new[] { "Every jar filled by dawn. Nobody says why.", "They told half the guards to go home. Who does that before a feast?", "Tomorrow I'll sleep. That's what I tell myself.", "Go with her light, dancer. I mean it this time." },
        };

        private static readonly string[][] Guards =
        {
            new[] { "Dancers keep to the open halls. Move along.", "New? Then learn this: closed doors are closed.", "Nothing to see here but me, and I'm not much." },
            new[] { "Someone in here has a blade that isn't mine. That's all I'll say.", "I've searched three hundred pillows. Don't talk to me.", "Keep walking, dancer. Slowly. Where I can see you." },
            new[] { "Nobody goes up to the chamber unless he calls.", "Dark night coming. Stay where there's lamps.", "I've stood here since the bell. My feet have opinions." },
            new[] { "Gate's busy. Riders, carts, questions. Yours isn't one I'm answering.", "You've come up in the world. Nice silks.", "If you see Zafir, tell him he's late." },
            new[] { "Doubled the watch. Don't ask me who we're watching.", "It's nothing personal. I just write down where you go.", "Evening, dancer. Morning, dancer. They blur together." },
            new[] { "Half of us are off tonight. Doesn't feel like a holiday.", "Carts at the gate, all empty. You tell me.", "Stay inside tomorrow. That's not an order. It's advice." },
        };

        private static readonly string[] NightServants = { "Shh. He's listening to the music.", "The hall's that way. Hurry.", "It's late, dancer. Even the lamps are yawning." };

        public static string[] Servant(int chapter, DayPhase phase, int who)
        {
            if (phase != DayPhase.Day) return new[] { "Servant: " + Pick(NightServants, who) };
            return new[] { "Servant: " + Pick(Of(Servants, chapter), who) };
        }

        public static string[] Guard(int chapter, int who) => new[] { "Guard: " + Pick(Of(Guards, chapter), who) };

        private static string[] Of(string[][] all, int chapter) => all[System.Math.Max(0, System.Math.Min(all.Length - 1, chapter - 1))];

        /// <summary>The story people before their own talk opens (Chapters 1 and 2: Nura first; Chapter 4: the morning, then Nura).</summary>
        public static string[] Named(string id, string name, int chapter)
        {
            string line;
            switch ((id ?? "").ToLowerInvariant())
            {
                case "nura": line = "One thing at a time, little star. Finish your morning, then come to me."; break;
                case "aisha": line = chapter == 1 ? "You must be the new one! Nura first. Then come and tell me everything." : "Nura wants you. Go, go. I'll still be here, and so will the gossip."; break;
                case "omar": line = "I'm carrying three messages and none of them is for you. Nura might have one."; break;
                case "tariq": line = chapter == 1 ? "Dancers report to Nura. Hall of Dancers, down the left corridor." : "On duty. Ask Nura, she knows everything anyway."; break;
                case "idris": line = "Nura first, dancer. Even the captain doesn't keep her waiting."; break;
                case "ilyas": line = "A moment, a moment, I'm counting. Nura was asking for you, I believe."; break;
                case "zafir": line = chapter == 1 ? "You're standing in my light. Nura's waiting for you." : "Not now. Nura's waiting for you."; break;
                default: line = "Not now, dancer. Nura is asking for you."; break;
            }
            return new[] { name + ": " + line };
        }
    }
}
