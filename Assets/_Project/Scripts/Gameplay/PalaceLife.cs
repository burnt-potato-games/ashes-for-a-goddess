// AI-assisted: Codex, 20.12.2026, Chapter 1 Zafir greeting before Nura. Reviewed by pending.
// AI-assisted: Claude Code, 07.12.2026, the palace is alive (Merve 07.12: "all npc's to move in map, behavior states, not stay in one place"): every character has a state (stand, stroll, visit, chat, greet), walks between places that change each chapter and plays acts that fit the job. Reviewed by: pending.
// AI-assisted: Claude Code, 14.12.2026, Chapter 4: Aisha starts the day next to Nura and both wait for Sahra; the king's chamber door. Reviewed by: pending.
// AI-assisted: Claude Code, 14.12.2026, nobles and pilgrims outside, in the water temple and in the Crimson Zenith (OutsideNobles); villagers carry their gender in their name (voices). Reviewed by: pending.
// AI-assisted: Claude Code, 15.12.2026, builds the Crimson Zenith's doors (polish list C4). Reviewed by: pending.
// AI-assisted: Claude Code, 15.12.2026, servants, villagers and the people outside pass on clues by day (polish list D2). Reviewed by: pending.
// AI-assisted: Claude Code, 15.12.2026, nobles inside the palace and four talking pairs in the Throne Hall (Merve 15.12). Reviewed by: pending.
// AI-assisted: Claude Code, 15.12.2026, the one-time setup (Sahra's acts, the doors, the benches, the NavMesh link) runs outside the Start coroutine, so a rebuild in the same frame cannot skip it (Merve 15.12: benches had no [E] from the title menu). Reviewed by Merve Özal.
// AI-assisted: Claude Code, 16.12.2026, NPCs whose skirt ends at or above the knee no longer sit on benches: half kneel by the Zenith's big fire, half stroll (court ones in the rooms); seated skirt wearers keep their knees together (VRoidSeatSkirt); at the private dance (Ch 3 and 6) Vashir sits on the couch by the dance floor; waiting spots kept out of narrow corridors, away from stairs and doors and 3 m apart, and a third fewer court nobles outside the hall. Reviewed by Merve Özal.
// AI-assisted: Claude Code, 16.12.2026, Chapter 3 night: Vashir holds the audience on his throne, then walks up to his chamber couch as Nura brings the summons (Merve 16.12). Reviewed by Merve Özal.
// AI-assisted: Claude Code, 16.12.2026, a NavMesh link through the King's Chamber door (the bake left a gap there), so the king and Zafir can walk in. Reviewed by Merve Özal.
// AI-assisted: Claude Code, 16.12.2026, the king is in his chamber, unseen, before Nura has finished; a character placed facing a wall turns to the open side (Merve 16.12). Reviewed by Merve Özal.
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Ashes.Core;
using Ashes.Level;
using Ashes.Player;
using UnityEngine;
using UnityEngine.AI;

namespace Ashes.Gameplay
{
    /// <summary>
    /// Added in code by DayNightManager. Places come from marker objects "Spot_Nura_Sit_1" or "Spot_Nura_Talk_1_Ch5"
    /// (who, what, number, chapter; see LifeRules); without markers a character strolls around where the chapter put
    /// them and visits one of the palace's shared places.
    /// </summary>
    public class PalaceLife : MonoBehaviour
    {
        private sealed class Person
        {
            public Transform T;
            public string Id;
            public LifeRules.Job Job;
            public TalkableNPC Npc;
            public CharacterActs Acts;
            public Animator Animator;
            public Vector3 Home, Seen;
            public Quaternion HomeRotation;
            public readonly List<LifeSpot> Spots = new List<LifeSpot>();
            public readonly List<Vector3> Visits = new List<Vector3>();
            public bool Walks, Moving, Away, Arrived;
            public bool Stays; // keeps to the place and its act (OutsideNobles)
            public string Act;
            public int Stuck;
            public float HoldUntil, GreetAt, NeighbourAt;
            public Person Partner;
        }

        private sealed class LifeSpot
        {
            public Vector3 At;
            public Quaternion Facing;
            public LifeRules.Spot Info;
        }

        // The palace's shared places; Merve's "Room_..." objects join them.
        private static readonly Dictionary<string, Vector3> Shared = new Dictionary<string, Vector3>
        {
            { "Fountain", new Vector3(-1.7f, -62.8f, -322f) }, { "Courtyard", new Vector3(2f, -62.9f, -313f) }, { "Garden", new Vector3(25f, -60f, -293f) },
            { "Throne", new Vector3(4f, -57.9f, -345f) }, { "Entrance", new Vector3(0f, -58.9f, -280f) }, { "Room_Vashir", new Vector3(2.4f, -48.9f, -394f) },
        };

        private static readonly string[] ChatActs = { "Explain1", "TalkCalm", "TalkLively", "Laugh1", "Explain2", "Agree" };

        private readonly List<Person> _people = new List<Person>();
        private readonly List<Vector3> _servantPosts = new List<Vector3>();
        private Transform _sahra;
        private Transform[] _markers;
        private float _freezeUntil;

        private IEnumerator Start()
        {
            DayNightManager day = GetComponent<DayNightManager>();
            if (day != null) day.PhaseShown += OnPhaseShown;
            while (_sahra == null)
            {
                PlayerMovement player = FindFirstObjectByType<PlayerMovement>();
                if (player != null) { _sahra = player.transform; break; }
                yield return null;
            }
            SetUp();
            yield return null;
            if (_people.Count == 0) Rebuild();
        }

        // Once, as soon as Sahra is there. Not part of the Start coroutine any more (Merve 15.12 "I can't interact with the
        // benches"): a phase shown in the same frame rebuilt the people, and Rebuild's StopAllCoroutines ended Start before
        // the benches and the Zenith doors were made when the game came from the title menu.
        /// <summary>Both sides of the King's Chamber door (z -385) on the NavMesh.</summary>
        public static readonly Vector3 KingsDoorOut = new Vector3(2.2f, -48.9f, -383.4f), KingsDoorIn = new Vector3(2.3f, -48.9f, -387.2f);

        private bool _setUp;

        private void SetUp()
        {
            if (_setUp || _sahra == null) return;
            _setUp = true;
            CharacterActs.On(_sahra.gameObject);
            GameObject door = GameObject.Find("Vashir_Room_Door");
            if (door != null && door.GetComponent<SwingDoor>() == null) door.AddComponent<SwingDoor>();
            // Merve 14.12: the Crimson Zenith gets doors (open by day, shut at night, open for the festival).
            if (FindFirstObjectByType<ZenithDoors>() == null) ZenithDoors.Build();
            BenchSeat.Build(); // [E] Sit on every bench (polish D1)
            // A NavMesh baked before 07.12 stops at the steep steps to the Dancers' Quarters: a link joins the two floors.
            if (!Reachable(Shared["Courtyard"], new Vector3(26.2f, -55.9f, -403f), 400f, out _))
                NavMesh.AddLink(new NavMeshLinkData { startPosition = new Vector3(26.2f, -59.9f, -388.8f), endPosition = new Vector3(26.2f, -55.9f, -394.6f), width = 1.2f, bidirectional = true, costModifier = -1f, agentTypeID = 0 });
            // Merve 16.12: the King's Chamber door was baked shut into the NavMesh, so nobody could walk in (Vashir, Zafir in Chapter 6).
            if (!Joined(KingsDoorOut, KingsDoorIn))
                NavMesh.AddLink(new NavMeshLinkData { startPosition = KingsDoorOut, endPosition = KingsDoorIn, width = 0f, // a wide link did not catch in the narrow doorway
                    bidirectional = true, costModifier = -1f, agentTypeID = 0 });
        }

        private void OnDestroy()
        {
            DayNightManager day = GetComponent<DayNightManager>();
            if (day != null) day.PhaseShown -= OnPhaseShown;
        }

        private void OnPhaseShown(DayPhase phase)
        {
            if (isActiveAndEnabled && _sahra != null) Rebuild();
        }

        /// <summary>Everyone starts the chapter or phase from where they were put.</summary>
        private void Rebuild()
        {
            SetUp(); // the benches and doors exist before anyone is seated
            KingInHisChamber = false;
            StopAllCoroutines();
            foreach (Person p in _people)
            {
                if (p.T == null || !p.Moving) continue;
                NpcWalk.SetSpeed(p.Animator, 0f);
            }
            foreach (KingSeat seat in FindObjectsByType<KingSeat>(FindObjectsInactive.Include, FindObjectsSortMode.None)) seat.Away = false;
            _people.Clear();
            _freezeUntil = Time.time + 2f;
            GameManager game = GameManager.Instance;
            bool running = game != null && game.Flow.IsRunning;
            int chapter = running ? game.Flow.Chapter : 1;
            DayPhase phase = running ? game.Flow.Phase : DayPhase.Day;

            foreach (TalkableNPC npc in FindObjectsByType<TalkableNPC>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (npc.GetComponent<KingsServant>() != null) continue; // he shadows Sahra
                Named(npc);
                if (npc.CharacterId == "Vashir") KingSeat.On(npc.gameObject);
                bool visiting = chapter == 4 && npc.CharacterId == "Omar" && running && game.IntroPending; // at Sahra's door
                // AI-assisted: Codex, 21.12.2026, the gate meeting and walk back are scheduled by ZafirTail. Reviewer pending.
                bool gateDuty = chapter == 1 && npc.CharacterId == "Zafir" && running && game.IntroPending;
                if (phase == DayPhase.Day && !visiting && !gateDuty && npc.gameObject.activeInHierarchy) Settle(npc.transform, LifeRules.HomeOf(npc.CharacterId, chapter));
                Add(npc.transform, npc.CharacterId, npc, LifeRules.JobOf(npc.CharacterId), LifeRules.Walks(npc.CharacterId, chapter, phase));
                if (npc.CharacterId == "Vashir")
                {
                    Person king = _people[_people.Count - 1];
                    if (KingOnHisCouch(npc, chapter, phase)) { king.Stays = true; king.Act = "SitSeat"; }
                    else if (phase == DayPhase.Night && DanceRules.ForTheKingAlone(chapter) && npc.gameObject.activeInHierarchy) { king.Stays = true; StartCoroutine(KingAfterAudience(king, chapter)); }
                }
            }
            if (Together(chapter, phase))
            {
                Person nura = _people.FirstOrDefault(p => p.Id == "Nura"), aisha = _people.FirstOrDefault(p => p.Id == "Aisha");
                if (nura != null && aisha != null)
                {
                    StoryQuests.BesideNura(nura.Npc, aisha.Npc);
                    foreach (Person p in new[] { nura, aisha }) { p.Home = p.Seen = p.T.position; p.HomeRotation = p.T.rotation; }
                }
            }
            GuardAI[] guards = FindObjectsByType<GuardAI>(FindObjectsSortMode.None);
            for (int i = 0; i < guards.Length; i++)
            {
                GuardAI g = guards[i];
                int who = i;
                Chatty(g.transform, () => Is(DayPhase.Day) && g.IsWatching && !g.SeesSahra, () => SmallTalk.Guard(Chapter, who));
            }
            foreach (GuardAI guard in guards)
                if (guard.IsStationary) { Straighten(guard); Add(guard.transform, "Guard", null, LifeRules.Job.Guard, false); }
            Servants(chapter);
            Outside(chapter, phase);
            Nobles(chapter, phase);
            Court(chapter, phase);

            foreach (Person p in _people)
            {
                Places(p, chapter);
                string after = phase == DayPhase.KeyScene && p.Npc != null ? LifeRules.AfterDance(p.Id, chapter) : null;
                if (p.Job == LifeRules.Job.King && phase == DayPhase.Day && p.T.gameObject.activeInHierarchy) StartCoroutine(KingsDay(p));
                else if (p.Stays) StartCoroutine(Stand(p));
                else StartCoroutine(Live(p));
                if (after != null && p.T.gameObject.activeInHierarchy) StartCoroutine(Leave(p, after));
            }
            StartCoroutine(Greetings());
        }

        /// <summary>Closer than this to a wall or prop in front, a standing character turns around.</summary>
        public const float FacingWallWithin = 0.8f;

        // Merve 16.12 "Idris is looking at the wall": a spot whose facing points into a brazier, a wall or a stand turns the
        // character around (or to the most open side), so nobody stares at the wall.
        private static void OffTheWall(Transform t)
        {
            BenchSeat seated = t.GetComponent<BenchSeat>();
            if (seated != null && seated.enabled) return;
            if (Free(t, t.forward, FacingWallWithin) >= FacingWallWithin) return;
            Vector3 best = -t.forward;
            float room = 0f;
            for (int i = 0; i < 8; i++)
            {
                Vector3 d = Quaternion.Euler(0f, 180f + 45f * ((i + 1) / 2) * (i % 2 == 0 ? 1 : -1), 0f) * t.forward;
                float free = Free(t, d, 3f);
                if (free > room + 0.2f) { room = free; best = d; }
            }
            t.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(best, Vector3.up).normalized, Vector3.up);
            Debug.Log("[Ashes Life] " + t.name + " faced a wall; turned to the open side.");
        }

        private static float Free(Transform t, Vector3 dir, float within)
        {
            float free = within;
            foreach (RaycastHit h in Physics.RaycastAll(t.position + Vector3.up * 1.4f, dir, within, ~0, QueryTriggerInteraction.Ignore))
            {
                if (h.collider.transform.IsChildOf(t) || h.collider.GetComponentInParent<TalkableNPC>() != null || h.collider.GetComponentInParent<CharacterController>() != null) continue;
                free = Mathf.Min(free, h.distance);
            }
            return free;
        }

        private void Add(Transform t, string id, TalkableNPC npc, LifeRules.Job job, bool walks)
        {
            // AI-assisted: Codex, 21.12.2026, include villagers spawned after audio setup. Reviewer pending.
            if (job == LifeRules.Job.Villager && walks && !t.TryGetComponent<Ashes.Audio.Footsteps>(out _))
                t.gameObject.AddComponent<Ashes.Audio.Footsteps>().SetUp(Ashes.Audio.AudioRules.IsFemale(t.name)
                    ? Ashes.Audio.Footsteps.Walker.Woman : Ashes.Audio.Footsteps.Walker.Man);
            if (npc != null && t.gameObject.activeInHierarchy) OffTheWall(t);
            _people.Add(new Person
            {
                T = t, Id = id, Npc = npc, Job = job, Walks = walks, Acts = CharacterActs.On(t.gameObject), Animator = t.GetComponentInChildren<Animator>(true),
                Home = t.position, Seen = t.position, HomeRotation = t.rotation,
            });
        }

        private static readonly bool NewInside = false; // Merve 08.12: the new looks inside the palace come later
        private Transform _servants;

        // The servants' posts change hands every chapter; the ghost palace has none.
        private void Servants(int chapter)
        {
            if (_servants == null)
            {
                GameObject group = GameObject.Find("Ambient_Servants");
                if (group == null) return;
                _servants = group.transform;
                if (NewInside) NewLooks();
                _servantPosts.Clear();
                foreach (Transform s in _servants) _servantPosts.Add(s.position);
            }
            for (int i = 0; i < _servants.childCount && i < _servantPosts.Count; i++)
            {
                Transform s = _servants.GetChild(i);
                bool here = chapter != StealthRules.GhostChapter;
                if (s.gameObject.activeSelf != here) s.gameObject.SetActive(here);
                if (!here) continue;
                string[] rooms = LifeRules.RoomsFor("Servant", LifeRules.Job.Servant, chapter, i * 3);
                if (!NpcWalk.VisibleToPlayer(s.position, s)) Settle(s, rooms[0], rooms[1], rooms[2]);
                int who = i;
                Chatty(s, () => !DanceMinigame.Dancing && !ZafirTail.Active, () => SmallTalk.Servant(Chapter, GameManager.Instance != null ? GameManager.Instance.Flow.Phase : DayPhase.Day, who), who * 2 + 1);
                Add(s, "Servant", null, LifeRules.Job.Servant, true);
            }
        }

        // ------------------------------------------------------------------ people outside (Merve 07.12: "I don't want the player to be stuck in the palace")
        private readonly List<GameObject> _villagers = new List<GameObject>();
        private readonly List<StoryPoint> _talks = new List<StoryPoint>();

        private void Outside(int chapter, DayPhase phase)
        {
            bool here = phase == DayPhase.Day && chapter != StealthRules.GhostChapter;
            if (here && _villagers.Count == 0) MakeVillagers();
            GameManager game = GameManager.Instance;
            // Chapter 1: three of them stand along the road from the carriage.
            Vector3[] road = here && game != null && QuestRules.OnTheRoad(chapter, phase, game.HasFlag, game.IntroPending) ? Arrival.Road() : null;
            GameObject driver = Driver(road);
            for (int i = 0; i < _villagers.Count; i++)
            {
                GameObject v = _villagers[i];
                if (driver != null && i == 0) { v.SetActive(false); continue; }
                if (road != null && i < Arrival.Talks.Length && Arrival.Spot(road, i, out Vector3 at, out Quaternion facing))
                {
                    int person = i;
                    // AI-assisted: Codex, 18.12.2026, use authored roles for nearby NPCs. Reviewer: pending.
                    _talks[i].Speaker = SpeakerOf(Arrival.Talks[person]);
                    v.SetActive(true);
                    v.transform.SetPositionAndRotation(NPCSpawnPoint.FloorBelow(at, v.transform), facing);
                    _talks[i].Use = _ => { if (StoryQuests.Instance != null) StoryQuests.Instance.Chat(v.transform, Arrival.Talks[person], QuestRules.Way[person]); };
                    Add(v.transform, "Villager", null, LifeRules.Job.Villager, false);
                    continue;
                }
                Vector2 spot = VillagerTalk.Spots[(i + (chapter - 1) * 2) % VillagerTalk.Spots.Length];
                NavMeshHit hit = default;
                bool found = here && NavMesh.SamplePosition(new Vector3(spot.x, -65f, spot.y), out hit, 25f, NavMesh.AllAreas) && Vector2.Distance(new Vector2(hit.position.x, hit.position.z), spot) < 6f;
                v.SetActive(found);
                if (!found) continue;
                v.transform.SetPositionAndRotation(NPCSpawnPoint.FloorBelow(hit.position, v.transform), Quaternion.Euler(0f, i * 73f, 0f));
                string[] lines = VillagerTalk.For(chapter, i);
                _talks[i].Speaker = SpeakerOf(lines);
                int gossip = i * 2;
                _talks[i].Use = _ => Gossip.Chat(v.transform, lines, gossip);
                Add(v.transform, "Villager", null, LifeRules.Job.Villager, true);
            }
        }

        // ------------------------------------------------------------------ nobles and pilgrims at the temples (Merve 14.12)
        private GameObject[] _nobles;

        private void Nobles(int chapter, DayPhase phase)
        {
            bool here = phase == DayPhase.Day && chapter != StealthRules.GhostChapter;
            if (_nobles == null)
            {
                if (!here) return;
                MakeNobles();
            }
            int unseated = 0, kneelers = 0;
            for (int i = 0; i < _nobles.Length; i++)
            {
                GameObject n = _nobles[i];
                if (n == null) continue;
                OutsideNobles.Place place = OutsideNobles.Places[i];
                n.SetActive(false); // not in the way of its own search
                // A short dress does not sit (Merve 16.12): the first, third... kneel by the big fire, the others stroll about the hall.
                bool walks = place.Walks, kneels = false;
                Vector3 wanted = place.At;
                float yaw = place.Yaw;
                if (place.Sits && Ashes.Characters.VRoidSeatSkirt.IsShortSkirt(n))
                {
                    if (unseated++ % 2 == 1) walks = true;
                    else
                    {
                        kneels = true;
                        wanted = OutsideNobles.KneelByFire[kneelers++ % OutsideNobles.KneelByFire.Length];
                        Vector3 toFire = OutsideNobles.BigFire - wanted;
                        yaw = Mathf.Atan2(toFire.x, toFire.z) * Mathf.Rad2Deg;
                    }
                }
                if (!here || !OutsideNobles.FreeSpot(wanted, n.transform, out Vector3 at)) continue;
                n.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f));
                n.SetActive(true);
                Add(n.transform, place.Noble ? "Noble" : "Villager", null, place.Noble ? LifeRules.Job.Courtier : LifeRules.Job.Villager, walks);
                Person p = _people[_people.Count - 1];
                p.Stays = !walks;
                p.Act = kneels ? "Kneel" : place.Act;
                if (walks || kneels) continue;
                if (place.Sits && BenchSeat.Seat(n, BenchSeat.Nearest(at, 4f), OutsideNobles.InZenith(31.5f, 0f)) != null) p.Act = "SitSeat";
            }
        }

        private void MakeNobles()
        {
            GameObject[] nobles = Looks("Nobles"), pilgrims = Looks("Outside");
            _nobles = new GameObject[OutsideNobles.Places.Length];
            for (int i = 0; i < _nobles.Length; i++)
            {
                OutsideNobles.Place place = OutsideNobles.Places[i];
                GameObject look = (place.Noble ? nobles : pilgrims).FirstOrDefault(g => g.name == "P_" + place.Look);
                if (look == null) continue;
                GameObject n = Instantiate(look);
                bool woman = place.Noble ? place.Female : (place.Look[place.Look.Length - 1] - '0') % 2 == 1;
                n.name = (place.Noble ? "P_Noble_" : "P_Pilgrim_") + i + (woman ? "_F" : "_M");
                int who = i;
                var point = StoryPoint.Make("Talk", n.transform.position, n.transform, null);
                point.Speaker = place.Noble ? "Noble" : "Pilgrim";
                point.Use = _ => Gossip.Chat(n.transform, OutsideNobles.For(Chapter, who), who);
                _nobles[i] = n;
            }
        }

        // ------------------------------------------------------------------ the court inside the palace (Merve 15.12)
        private GameObject[] _court;

        private void Court(int chapter, DayPhase phase)
        {
            if (_court == null)
            {
                if (!PalaceNobles.Places.Any(p => PalaceNobles.Here(p, chapter, phase))) return;
                GameObject[] looks = Looks("Nobles");
                _court = new GameObject[PalaceNobles.Places.Length];
                for (int i = 0; i < _court.Length; i++)
                {
                    PalaceNobles.Place place = PalaceNobles.Places[i];
                    GameObject look = looks.FirstOrDefault(g => g.name == "P_" + place.Look);
                    if (look == null) continue;
                    GameObject n = Instantiate(look);
                    n.name = "P_CourtNoble_" + i + (place.Female ? "_F" : "_M");
                    int who = i;
                    var point = StoryPoint.Make("Talk", n.transform.position, n.transform, null);
                    point.Speaker = "Noble";
                    point.Use = _ => Gossip.Chat(n.transform, PalaceNobles.For(Chapter, who), 100 + who);
                    _court[i] = n;
                }
            }
            for (int i = 0; i < _court.Length; i++)
            {
                GameObject n = _court[i];
                if (n == null) continue;
                PalaceNobles.Place place = PalaceNobles.Places[i];
                n.SetActive(false); // not in the way of its own search
                if (!PalaceNobles.Here(place, chapter, phase)) continue;
                Vector3 at;
                Quaternion facing;
                // A short dress meant to sit in the throne hall strolls in the court's rooms instead (Merve 16.12).
                bool inHall = place.InThroneHall && !(place.Sits && Ashes.Characters.VRoidSeatSkirt.IsShortSkirt(n));
                if (!inHall && i % 3 == 2) continue; // Merve 16.12: the palace was too crowded; a third of the court outside the hall stays away
                if (inHall)
                {
                    if (place.Sits)
                    {
                        Transform bench = BenchSeat.Nearest(place.At, 1.5f);
                        if (bench == null) continue;
                        n.SetActive(true);
                        BenchSeat.Seat(n, bench, PalaceNobles.Place.DanceFloor);
                        Add(n.transform, "Noble", null, LifeRules.Job.Courtier, false);
                        _people[_people.Count - 1].Stays = true;
                        _people[_people.Count - 1].Act = "SitSeat";
                        continue;
                    }
                    // The hall's carpets are not on the NavMesh: they stand on the floor itself and stay.
                    if (!PalaceNobles.HallSpot(place.At, n.transform, out at)) continue;
                    facing = Quaternion.Euler(0f, place.Yaw, 0f);
                }
                else
                {
                    // Their room first; when it is crowded, another of the court's rooms.
                    bool placed = false;
                    at = default;
                    foreach (string room in new[] { place.Room, "Courtyard", "Garden", "Entrance", "Fountain" })
                        if (RoomAt(room, out Vector3 centre) && OpenFloor(centre, 8f, out at)) { placed = true; break; }
                    if (!placed) continue;
                    facing = OpenFacing(at);
                }
                n.transform.SetPositionAndRotation(NPCSpawnPoint.FloorBelow(at, n.transform), facing);
                n.SetActive(true);
                Add(n.transform, "Noble", null, LifeRules.Job.Courtier, !inHall);
                _people[_people.Count - 1].Stays = inHall;
            }
        }

        // Someone who stays: prays or looks about, talks to a neighbour, and turns back after a talk with Sahra.
        private IEnumerator Stand(Person p)
        {
            yield return new WaitForSeconds(Random.Range(0.2f, 3f));
            while (p.T != null)
            {
                if (Busy(p) || p.Partner != null) { yield return new WaitForSeconds(0.5f); continue; }
                for (float t = 0f; t < 0.6f && !Busy(p); t += Time.deltaTime)
                {
                    p.T.rotation = Quaternion.Slerp(p.T.rotation, p.HomeRotation, 8f * Time.deltaTime);
                    yield return null;
                }
                if (Busy(p)) continue;
                if (p.Act != null) { if (p.Acts.Current != p.Act) p.Acts.Play(p.Act, 20f); yield return new WaitForSeconds(2f); continue; }
                if (Random.value < 0.4f) yield return Chat(p);
                else if (p.Acts.Current.Length == 0) p.Acts.Play(ActHere(p));
                yield return new WaitForSeconds(Random.Range(5f, 11f));
            }
        }

        private GameObject _driver;

        // The carriage's driver has his own model (Merve 08.12) and is there while Sahra is on the road; null = one of the villagers plays him.
        private GameObject Driver(Vector3[] road)
        {
            if (road == null || !Arrival.Spot(road, 0, out Vector3 at, out Quaternion facing))
            {
                if (_driver != null) _driver.SetActive(false);
                return null;
            }
            if (_driver == null)
            {
                GameObject look = Looks("Driver").FirstOrDefault();
                if (look == null) return null;
                _driver = Instantiate(look);
                _driver.name = "P_Driver";
                var point = StoryPoint.Make("Talk", _driver.transform.position, _driver.transform, null);
                point.Speaker = SpeakerOf(Arrival.Talks[0]);
                point.Use = _ => { if (StoryQuests.Instance != null) StoryQuests.Instance.Chat(_driver.transform, Arrival.Talks[0], QuestRules.Way[0]); };
            }
            _driver.SetActive(true);
            _driver.transform.SetPositionAndRotation(NPCSpawnPoint.FloorBelow(at, _driver.transform), facing);
            Add(_driver.transform, "Villager", null, LifeRules.Job.Villager, false);
            return _driver;
        }

        private static GameObject[] Looks(string place) => Resources.LoadAll<GameObject>(place).Where(g => g.GetComponentInChildren<Animator>(true) != null).OrderBy(g => g.name).ToArray();

        // Merve 08.12: the palace's servants in more colours (Resources/Inside), each on the spot of the one in the level.
        private void NewLooks()
        {
            GameObject[] looks = Looks("Inside");
            for (int i = 0; i < looks.Length && i < _servants.childCount; i++)
            {
                Transform old = _servants.GetChild(i);
                GameObject now = Instantiate(looks[i], old.position, old.rotation, _servants);
                now.name = old.name;
                now.transform.SetSiblingIndex(i);
                DestroyImmediate(old.gameObject);
            }
        }

        // Merve 08.12: the people outside have their own looks (Resources/Outside); the rest are copies of the servants' models.
        private void MakeVillagers()
        {
            if (_servants == null) return;
            GameObject[] looks = Looks("Outside");
            for (int i = 0; i < _servants.childCount; i++)
            {
                Transform model = _servants.GetChild(i);
                GameObject v = Instantiate(i < looks.Length ? looks[i] : model.gameObject);
                foreach (StoryPoint point in v.GetComponentsInChildren<StoryPoint>(true)) DestroyImmediate(point.gameObject);
                // AI-assisted: Codex, 21.12.2026, the second villager is the Water Temple pilgrim. Reviewer pending.
                bool woman = i == 1 || (i < looks.Length ? i % 2 == 0 : model.name.Contains("_F"));
                v.name = "P_Villager_" + _villagers.Count + (woman ? "_F" : "_M");
                CharacterActs copied = v.GetComponent<CharacterActs>();
                if (copied != null) DestroyImmediate(copied); // the copy gets its own
                v.transform.localScale = model.lossyScale;
                _villagers.Add(v);
                _talks.Add(StoryPoint.Make("Talk", v.transform.position, v.transform, null));
            }
        }

        private static bool RoomAt(string room, out Vector3 at)
        {
            at = default;
            if (string.IsNullOrEmpty(room)) return false;
            if (Shared.TryGetValue(room, out at)) return true;
            GameObject marker = GameObject.Find(room);
            if (marker == null) return false;
            at = NPCSpawnPoint.FloorBelow(marker.transform.position, null);
            return true;
        }

        // Puts a person on open floor in the first of these rooms the rest of the palace can be walked to from (Merve 07.12: "some of them got stuck").
        private void Settle(Transform t, params string[] rooms)
        {
            foreach (string room in rooms)
                if (RoomAt(room, out Vector3 centre) && OpenFloor(centre, 4f, out Vector3 at))
                {
                    Teleport.To(t, NPCSpawnPoint.FloorBelow(at, t), OpenFacing(at));
                    return;
                }
        }

        // A place with a metre of free floor around it, joined to the courtyard, nobody on it.
        /// <summary>Half the narrowest corridor someone may wait in; how far apart people wait; how far from stairs and doors.</summary>
        public const float CorridorHalf = 1.5f, Apart = 3f, ClearOfStairs = 2.5f, StepUp = 0.5f;

        // Stairs nearby (the floor a step up or down within ClearOfStairs) or a door, gate or stair object.
        private static bool ByStairsOrDoor(Vector3 at)
        {
            for (int i = 0; i < 8; i++)
            {
                Vector3 round = at + Quaternion.Euler(0f, i * 45f, 0f) * Vector3.forward * ClearOfStairs;
                if (NavMesh.SamplePosition(round, out NavMeshHit near, 1f, NavMesh.AllAreas) && Mathf.Abs(near.position.y - at.y) > StepUp) return true;
            }
            foreach (Collider c in Physics.OverlapSphere(at + Vector3.up, ClearOfStairs, ~0, QueryTriggerInteraction.Ignore))
            {
                string n = c.name + "/" + (c.transform.parent != null ? c.transform.parent.name : ""); // not the level roots ("OUTDOORS")
                if (n.IndexOf("Stair", System.StringComparison.OrdinalIgnoreCase) >= 0 || n.IndexOf("Door", System.StringComparison.OrdinalIgnoreCase) >= 0 || n.IndexOf("Gate", System.StringComparison.OrdinalIgnoreCase) >= 0 || n.IndexOf("Step", System.StringComparison.OrdinalIgnoreCase) >= 0) return true;
            }
            return false;
        }

        private bool OpenFloor(Vector3 centre, float radius, out Vector3 at)
        {
            at = centre;
            for (int i = 0; i < 24; i++)
            {
                Vector2 r = Random.insideUnitCircle * radius;
                if (!NavMesh.SamplePosition(centre + new Vector3(r.x, 0f, r.y), out NavMeshHit hit, 1.2f, NavMesh.AllAreas)) continue;
                // Merve 16.12: not in narrow corridors (under about 3 m wide), not by stairs or doorways, and apart from the others.
                if (NavMesh.FindClosestEdge(hit.position, out NavMeshHit edge, NavMesh.AllAreas) && edge.distance < (i < 16 ? CorridorHalf : 1f)) continue;
                if (_sahra != null && Vector3.Distance(_sahra.position, hit.position) < 2f) continue;
                if (i < 16 && ByStairsOrDoor(hit.position)) continue;
                bool taken = false;
                foreach (Person o in _people) if (o.T != null && Vector3.Distance(o.T.position, hit.position) < (i < 16 ? Apart : 1.6f)) taken = true;
                if (taken || !Reachable(hit.position, Shared["Courtyard"], 400f, out _)) continue;
                at = hit.position;
                return true;
            }
            return false;
        }

        // A guard on post who floats or stands in a wall: onto the floor beside it.
        private static void Straighten(GuardAI guard)
        {
            // Chapter 5's two extra guards stood on the furniture in Sahra's room: into the quarters' hall.
            if (guard.name.Contains("Doubled_1")) guard.transform.position = new Vector3(24.6f, -55.9f, -403f);
            else if (guard.name.Contains("Doubled_2")) guard.transform.position = new Vector3(28.6f, -55.9f, -403f);
            Vector3 p = guard.transform.position;
            if (!NavMesh.SamplePosition(p, out NavMeshHit hit, 4f, NavMesh.AllAreas)) return;
            Vector3 floor = NPCSpawnPoint.FloorBelow(hit.position, guard.transform);
            if (Vector3.Distance(floor, p) > 0.12f) guard.transform.position = floor;
        }

        private void Places(Person p, int chapter)
        {
            if (_markers == null) _markers = FindObjectsByType<Transform>(FindObjectsSortMode.None).Where(t => t.name.StartsWith("Spot_")).ToArray();
            foreach (Transform marker in _markers)
            {
                if (marker == null || !LifeRules.TryParse(marker.name, out LifeRules.Spot spot) || !spot.For(p.Id, chapter)) continue;
                p.Spots.Add(new LifeSpot { At = NPCSpawnPoint.FloorBelow(marker.position, null), Facing = marker.rotation, Info = spot });
            }
            if (!p.Walks) return;
            // Two rooms to visit this chapter: the next ones that can be walked to.
            foreach (string room in LifeRules.RoomsFor(p.Id, p.Job, chapter, _people.IndexOf(p)))
            {
                if (!RoomAt(room, out Vector3 at)) continue;
                if (Vector3.Distance(at, p.Home) > 8f && Reachable(p.Home, at, 220f, out Vector3 there)) p.Visits.Add(there);
                if (p.Visits.Count == 2) break;
            }
        }

        private static bool Reachable(Vector3 from, Vector3 to, float longest, out Vector3 there) => Route(from, to, longest, out there) != null;

        // Straight from one point to the other on the NavMesh (Reachable also tries starts around `from`, here on both sides of a door).
        private static bool Joined(Vector3 a, Vector3 b)
        {
            var path = new NavMeshPath();
            return NavMesh.SamplePosition(a, out NavMeshHit ha, 0.5f, NavMesh.AllAreas) && NavMesh.SamplePosition(b, out NavMeshHit hb, 0.5f, NavMesh.AllAreas)
                   && NavMesh.CalculatePath(ha.position, hb.position, NavMesh.AllAreas, path) && path.status == NavMeshPathStatus.PathComplete;
        }

        // The way there; a step off a dais first when the dais is not joined to the rest of the floor. Null = no way.
        private static List<Vector3> Route(Vector3 from, Vector3 to, float longest, out Vector3 there)
        {
            there = to;
            if (!NavMesh.SamplePosition(to, out NavMeshHit b, 3f, NavMesh.AllAreas)) return null;
            there = b.position;
            var path = new NavMeshPath();
            for (int i = 0; i < 9; i++)
            {
                Vector3 start = i == 0 ? from : from + Quaternion.Euler(0f, 45f * i, 0f) * Vector3.forward * 3f;
                if (!NavMesh.SamplePosition(start, out NavMeshHit a, i == 0 ? 2f : 1.5f, NavMesh.AllAreas)) continue;
                if (!NavMesh.CalculatePath(a.position, b.position, NavMesh.AllAreas, path) || path.status != NavMeshPathStatus.PathComplete) continue;
                if (i > 0 && Physics.Linecast(from + Vector3.up * 0.9f, a.position + Vector3.up * 0.9f, out RaycastHit wall, ~0, QueryTriggerInteraction.Ignore) && wall.collider.GetComponentInParent<Animator>() == null
                    && wall.collider.GetComponentInParent<TalkableNPC>() == null) continue;
                var route = new List<Vector3> { from };
                route.AddRange(path.corners);
                float length = 0f;
                for (int c = 1; c < route.Count; c++) length += Vector3.Distance(route[c - 1], route[c]);
                return length <= longest ? route : null;
            }
            return null;
        }

        // ------------------------------------------------------------------ one life
        private IEnumerator Live(Person p)
        {
            yield return new WaitForSeconds(Random.Range(0.5f, 6f));
            while (p.T != null)
            {
                if (!p.T.gameObject.activeInHierarchy) { yield return new WaitForSeconds(1f); continue; }
                // Somebody else (a story scene) moved this character: that is the new post.
                if ((p.T.position - p.Seen).sqrMagnitude > 0.04f)
                {
                    p.Seen = p.Home = p.T.position;
                    p.HomeRotation = p.T.rotation;
                    p.Away = false;
                    p.HoldUntil = Time.time + 6f;
                }
                if (Busy(p)) { yield return new WaitForSeconds(0.5f); continue; }
                if (p.Partner != null) { yield return null; continue; }

                if (Free(p) && Random.value < (p.Away ? 0.9f : 0.5f)) yield return Go(p);
                else if (Random.value < 0.75f && p.Acts.Play(ActHere(p))) yield return new WaitForSeconds(6f);
                yield return new WaitForSeconds(Random.Range(3f, 8f));
            }
        }

        // Dancing only in the Hall of Dancers (Merve 08.12); anywhere else the dancers look about.
        private static string ActHere(Person p)
        {
            string act = LifeRules.ActFor(p.Job, Random.Range(0, 1000));
            bool hall = RoomAt("Room_HallOfDancers", out Vector3 at) && Vector3.Distance(at, p.T.position) < 14f;
            return act.StartsWith("Dance") && !hall ? (Random.value < 0.6f ? "LookAround" : "TouchCheek") : act;
        }

        private static string SpeakerOf(string[] lines)
        {
            foreach (string line in lines)
            {
                Ashes.UI.SpeechRules.Split(line, out string speaker, out _);
                if (speaker.Length > 0 && speaker != "Sahra" && speaker != "You") return speaker;
            }
            return null;
        }

        // ------------------------------------------------------------------ a sentence from everybody (Merve 08.12)
        /// <param name="gossip">The person's number for `Gossip` (every third random person passes on a clue by day), or -1 for none.</param>
        private static void Chatty(Transform t, System.Func<bool> when, System.Func<string[]> lines, int gossip = -1)
        {
            if (t.Find("StoryPoint_Talk") != null) return;
            StoryPoint point = StoryPoint.Make("Talk", t.position, t, null);
            if (t.GetComponent<TalkableNPC>() == null)
                point.Speaker = t.GetComponent<GuardAI>() != null ? "Guard" : "Servant";
            point.When = when;
            point.Use = _ =>
            {
                if (StoryQuests.Instance == null) return;
                GuardAI guard = t.GetComponent<GuardAI>();
                bool talked = gossip >= 0 ? Gossip.Chat(t, lines(), gossip) : StoryQuests.Instance.Chat(t, lines());
                if (talked && guard != null) guard.Attend(StoryQuests.Instance.Sahra, 8f);
            };
        }

        private static bool Is(DayPhase phase) => GameManager.Instance != null && GameManager.Instance.Flow.IsRunning && GameManager.Instance.Flow.Phase == phase;
        private static int Chapter => GameManager.Instance != null && GameManager.Instance.Flow.IsRunning ? GameManager.Instance.Flow.Chapter : 1;

        private static void Named(TalkableNPC npc)
        {
            if (npc.SilentWithoutScene || !npc.UsesLLM) return;
            Chatty(npc.transform, () => Is(DayPhase.Day)
                && !(Chapter == 1 && npc.CharacterId == "Nura" && GameManager.Instance.IntroPending)
                && TalkableNPC.TalkAllowed != null && !npc.InConversation && !TalkableNPC.TalkAllowed(npc) && !(npc.CharacterId == "Zafir" && Chapter >= 5) && !NpcWalk.Walking.Contains(npc.gameObject),
                () => GameManager.Instance.ZafirUnknown
                    ? new[] { npc.DisplayName + ": Looking for the dancers? One of them is waiting by the palace gate. He'll show you the way." }
                    : SmallTalk.Named(npc.CharacterId, npc.DisplayName, Chapter));
        }

        /// <summary>Talking, in a scene, or somebody else's turn to move them.</summary>
        private bool Busy(Person p)
        {
            DayNightManager day = DayNightManager.Instance;
            return Time.time < _freezeUntil || Time.time < p.HoldUntil || (p.Npc != null && p.Npc.InConversation) || NpcWalk.Walking.Contains(p.T.gameObject)
                   || (day != null && day.IsBusy) || StoryCinema.Playing || DanceMinigame.Dancing || ConversationController.AnyOpen;
        }

        // Story people keep to their place until the chapter has been opened with its first talk.
        private static bool Free(Person p)
        {
            GameManager game = GameManager.Instance;
            if (!p.Walks || game == null) return false;
            if (p.Job == LifeRules.Job.Servant) return true;
            if (game.IntroPending) return false;
            return !((p.Id == "Nura" || p.Id == "Aisha") && Together(game.Flow.Chapter, game.Flow.Phase));
        }

        // Chapter 4, until the silks have been shown: Nura and Aisha stand together in the Hall of Dancers.
        private static bool Together(int chapter, DayPhase phase) => chapter == 4 && phase == DayPhase.Day && GameManager.Instance != null && !GameManager.Instance.HasFlag(QuestRules.HeardLetters);

        private IEnumerator Go(Person p)
        {
            LifeSpot spot = null;
            Vector3 to = p.Home;
            Quaternion facing = p.HomeRotation;
            bool away = false;
            if (p.Spots.Count > 0)
            {
                List<LifeSpot> open = p.Spots.Where(s => Vector3.Distance(s.At, p.T.position) > 1f && !Taken(s.At, p)).ToList();
                if (open.Count == 0) yield break;
                spot = open[Random.Range(0, open.Count)];
                to = spot.At;
                facing = spot.Facing;
            }
            else if (!p.Away)
            {
                away = true;
                to = p.Visits.Count > 0 && Random.value < 0.4f ? Near(p.Visits[Random.Range(0, p.Visits.Count)], 2.5f) : Near(p.Home, 7f);
                if (Taken(to, p)) yield break;
                facing = OpenFacing(to);
            }
            bool outside = p.Id == "Noble" || p.Id == "Villager"; // they keep to their place, also when stuck
            List<Vector3> path = Route(p.T.position, to, outside ? 40f : 240f, out to);
            if (path == null)
            {
                // Nowhere to go, four times over: stuck. Back onto open floor while nobody looks.
                p.Away = false;
                if (++p.Stuck >= 4 && !NpcWalk.VisibleToPlayer(p.T.position, p.T) && OpenFloor(outside ? p.Home : RoomAt(LifeRules.HomeOf(p.Id, GameManager.Instance.Flow.Chapter), out Vector3 room) ? room : Shared["Courtyard"], 4f, out Vector3 open)
                    && !NpcWalk.VisibleToPlayer(open))
                {
                    p.T.position = NPCSpawnPoint.FloorBelow(open, p.T);
                    p.Home = p.Seen = p.T.position;
                    p.Stuck = 0;
                }
                yield break;
            }
            p.Stuck = 0;

            yield return Follow(p, path);
            if (!p.Arrived) yield break;
            p.Away = away;
            for (float t = 0f; t < 0.6f && !Busy(p); t += Time.deltaTime)
            {
                p.T.rotation = Quaternion.Slerp(p.T.rotation, facing, 8f * Time.deltaTime);
                yield return null;
            }
            yield return Chat(p);
            string act = spot != null ? LifeRules.ActAt(spot.Info.What) : null;
            float stay = Random.Range(14f, 30f);
            if (act != null && !Busy(p) && p.Acts.Play(act, stay)) yield return new WaitForSeconds(stay);
        }

        // Walks this way, waiting for talks, scenes and Sahra; p.Arrived says whether it got there.
        private IEnumerator Follow(Person p, List<Vector3> path)
        {
            p.Arrived = false;
            p.Moving = true;
            p.Acts.Stop();
            yield return new WaitForSeconds(0.2f);
            p.Seen = p.T.position;
            int corner = 1;
            float end = Time.time + 240f, stuck = 0f;
            while (p.T != null && corner < path.Count && Time.time < end)
            {
                bool moved = (p.T.position - p.Seen).sqrMagnitude > 0.25f; // a story scene took over: leave it to them
                if (moved || !p.T.gameObject.activeInHierarchy) break;
                if (Busy(p) || InTheWay(p))
                {
                    NpcWalk.SetSpeed(p.Animator, 0f);
                    stuck += Time.deltaTime;
                    if (stuck > 25f) break;
                }
                else
                {
                    if (NpcWalk.Step(p.T, path[corner], 1.25f)) corner++;
                    NpcWalk.SetSpeed(p.Animator, 1.1f);
                    p.Seen = p.T.position;
                }
                yield return null;
            }
            p.Moving = false;
            if (p.T == null) yield break;
            NpcWalk.SetSpeed(p.Animator, 0f);
            p.Arrived = corner >= path.Count;
        }

        // Looking at the widest open side, not at a wall.
        private static Quaternion OpenFacing(Vector3 at)
        {
            float start = Random.Range(0f, 360f), best = -1f, yaw = start;
            for (int i = 0; i < 12; i++)
            {
                Vector3 way = Quaternion.Euler(0f, start + 30f * i, 0f) * Vector3.forward;
                float free = Physics.Raycast(at + Vector3.up * 1.3f, way, out RaycastHit wall, 12f, ~0, QueryTriggerInteraction.Ignore) ? wall.distance : 12f;
                if (free <= best + 0.5f) continue;
                best = free;
                yaw = start + 30f * i;
            }
            return Quaternion.Euler(0f, yaw, 0f);
        }

        // Merve 16.12: at the private dance (Chapters 3 and 6) Vashir waits in his chamber on the couch by the dance floor,
        // facing it, until the night is over. Any other time he gets up from it.
        private static bool KingOnHisCouch(TalkableNPC king, int chapter, DayPhase phase)
        {
            BenchSeat seated = king.GetComponent<BenchSeat>();
            // Merve 16.12: the audience is in the Throne Hall; only after it does he wait in his chamber.
            GameManager game = GameManager.Instance;
            bool audienceOver = game == null || !game.Flow.IsRunning || ConversationController.NightDanceOpen(game.Flow.Info, game.HasFlag(ConversationController.NightSceneFlag(chapter)));
            if (chapter == 3 && game != null && game.Flow.IsRunning && !game.HasFlag(QuestRules.KingSummons) && !StoryQuests.SummonsBegun) audienceOver = false; // he goes up as Nura brings the summons
            bool night = (phase == DayPhase.Night && audienceOver) || (phase == DayPhase.KeyScene && !king.gameObject.activeInHierarchy);
            DanceStage stage = DanceRules.ForTheKingAlone(chapter) && night ? DanceStage.For(chapter) : null;
            Transform couch = stage != null ? BenchSeat.Nearest(stage.transform.position, KingsCouchWithin) : null;
            if (couch == null)
            {
                if (seated != null && seated.enabled) seated.StandUp();
                return false;
            }
            king.gameObject.SetActive(true);
            Vector3 front = couch.position + couch.forward * (BenchSeat.SideToward(couch.forward, stage.transform.position - couch.position) * 0.8f);
            Teleport.To(king.transform, NPCSpawnPoint.FloorBelow(front, king.transform), Quaternion.LookRotation(Vector3.ProjectOnPlane(stage.transform.position - front, Vector3.up).normalized + Vector3.forward * 0.0001f, Vector3.up));
            bool sat = BenchSeat.Seat(king.gameObject, couch, stage.transform.position) != null;
            if (sat && phase == DayPhase.Night) KingInHisChamber = true;
            return sat;
        }

        /// <summary>The king sits on his chamber couch tonight; on the Chapter 3 night the chamber door waits for it (Merve 16.12).</summary>
        public static bool KingInHisChamber { get; private set; }

        // Merve 16.12: after the audience Sahra talks to Nura in the Throne Hall; as Nura begins, the king walks from his throne
        // toward his chamber, and the moment Sahra cannot see him he is there, seated on the couch, before she can climb up.
        private IEnumerator KingAfterAudience(Person p, int chapter)
        {
            GameManager game = GameManager.Instance;
            string sent = ConversationController.NightSceneFlag(chapter);
            bool Go() => chapter == 3 ? StoryQuests.SummonsBegun || game.HasFlag(QuestRules.KingSummons) : game.HasFlag(sent);
            while (p.T != null && game != null && game.Flow.Phase == DayPhase.Night && (!Go() || (p.Npc != null && p.Npc.InConversation) || ConversationController.AnyOpen))
                yield return new WaitForSeconds(0.25f);
            if (p.T == null || game == null || game.Flow.Phase != DayPhase.Night) yield break;
            KingSeat seat = p.T.GetComponent<KingSeat>();
            if (seat != null) seat.Away = true;
            p.Arrived = false;
            Coroutine walk = null;
            if (RoomAt("Room_Vashir", out Vector3 room))
            {
                if (seat != null && seat.Throne != null)
                    p.T.position = NPCSpawnPoint.FloorBelow(seat.Throne.position + seat.Throne.forward * 1.2f + Vector3.up, p.T); // off the throne's seat
                List<Vector3> way = Route(p.T.position, room, 400f, out _);
                Debug.Log("[Ashes Life] The king goes up to his chamber: " + (way != null ? way.Count + " corners" : "no way, out of sight") + " from " + p.T.position.ToString("F1"));
                if (way != null) walk = StartCoroutine(Follow(p, way));
            }
            // Out of her sight (or arrived) he is in his chamber at once; she never finds the room without him.
            while (p.T != null && !p.Arrived && NpcWalk.VisibleToPlayer(p.T.position + Vector3.up, p.T)) yield return new WaitForSeconds(0.25f);
            if (walk != null) StopCoroutine(walk);
            if (p.T == null) yield break;
            p.Moving = false;
            NpcWalk.SetSpeed(p.Animator, 0f);
            if (p.Npc != null && KingOnHisCouch(p.Npc, chapter, DayPhase.Night)) { p.Act = "SitSeat"; p.Arrived = true; p.Seen = p.T.position; }
        }

        /// <summary>How far from the private dance floor the king's couch may be.</summary>
        public const float KingsCouchWithin = 12f;

        // ------------------------------------------------------------------ the king's day (Merve 08.12: on his throne, but by day he may walk to his balcony and his room)
        private IEnumerator KingsDay(Person p)
        {
            KingSeat seat = p.T.GetComponent<KingSeat>();
            int turn = 0;
            while (p.T != null && seat != null)
            {
                for (float left = Random.Range(60f, 110f); left > 0f; left -= 1f) yield return new WaitForSeconds(1f);
                while (Busy(p) || seat.Throne == null || GameManager.Instance == null || GameManager.Instance.IntroPending) yield return new WaitForSeconds(2f);
                string[] rooms = turn++ % 2 == 0 ? new[] { "Kings_Balcony", "Room_Vashir" } : new[] { "Kings_Balcony" };
                yield return KingsWalk(p, seat, rooms);
            }
        }

        private IEnumerator KingsWalk(Person p, KingSeat seat, string[] rooms)
        {
            if (!NavMesh.SamplePosition(seat.Throne.position + seat.Throne.forward * 4.5f, out NavMeshHit foot, 3f, NavMesh.AllAreas)) yield break;
            Vector3 chair = seat.Throne.position + seat.Throne.forward * 1.2f;
            seat.Away = true;
            yield return new WaitForSeconds(0.7f);
            p.T.position = NPCSpawnPoint.FloorBelow(new Vector3(chair.x, seat.Throne.position.y + 1f, chair.z), p.T);
            yield return Follow(p, new List<Vector3> { p.T.position, foot.position });
            foreach (string room in rooms)
            {
                if (!p.Arrived || !RoomAt(room, out Vector3 at)) continue;
                List<Vector3> way = Route(p.T.position, at, 400f, out Vector3 there);
                if (way == null) continue;
                yield return Follow(p, way);
                if (!p.Arrived) break;
                Quaternion facing = room == "Kings_Balcony" ? Quaternion.Euler(0f, seat.Throne.eulerAngles.y, 0f) : OpenFacing(there); // over his hall
                for (float t = 0f; t < 0.8f; t += Time.deltaTime) { p.T.rotation = Quaternion.Slerp(p.T.rotation, facing, 6f * Time.deltaTime); yield return null; }
                for (float left = Random.Range(25f, 45f); left > 0f; left -= 8f)
                {
                    if (!Busy(p)) p.Acts.Play(LifeRules.ActFor(p.Job, Random.Range(0, 1000)));
                    yield return new WaitForSeconds(8f);
                }
            }
            List<Vector3> back = Route(p.T.position, foot.position, 400f, out _);
            for (int tries = 0; back != null && tries < 5; tries++)
            {
                yield return Follow(p, back);
                if (p.Arrived) break;
                back = Route(p.T.position, foot.position, 400f, out _);
            }
            if (p.Arrived) yield return Follow(p, new List<Vector3> { p.T.position, chair });
            while (!p.Arrived && (NpcWalk.VisibleToPlayer(p.T.position, p.T) || NpcWalk.VisibleToPlayer(chair))) yield return new WaitForSeconds(1f);
            p.T.position = new Vector3(chair.x, seat.Throne.position.y, chair.z);
            p.Seen = p.T.position;
            seat.Away = false;
        }

        // ------------------------------------------------------------------ the night's dance (Merve 08.12): everyone in the hall watches, and afterwards some of them go home
        private void LateUpdate()
        {
            if (_sahra == null || !(DanceMinigame.Dancing || Is(DayPhase.Night))) return;
            DanceStage stage = DanceStage.For(Chapter);
            if (stage == null) return;
            foreach (Person p in _people)
            {
                if (p.T == null || p.Moving || p.Job == LifeRules.Job.King || !p.T.gameObject.activeInHierarchy || NpcWalk.Walking.Contains(p.T.gameObject)) continue;
                if (p.Job == LifeRules.Job.Guard && p.Npc == null && !DanceMinigame.Dancing) continue; // on watch until it starts
                Vector3 d = p.T.position - stage.transform.position;
                if (Mathf.Abs(d.y) > 5f || d.magnitude > 20f || (p.Npc != null && p.Npc.InConversation) || StoryCinema.With(p.T)) continue;
                CourtDance dance = p.T.GetComponent<CourtDance>();
                if (dance != null && dance.Dancing) continue;
                Turn(p.T, DanceMinigame.Dancing ? _sahra.position : stage.transform.position);
            }
        }

        private IEnumerator Leave(Person p, string room)
        {
            yield return new WaitForSeconds(Random.Range(3f, 16f));
            for (int tries = 0; tries < 6 && p.T != null; tries++)
            {
                while (Busy(p)) yield return new WaitForSeconds(0.5f);
                List<Vector3> way = RoomAt(room, out Vector3 at) && OpenFloor(at, 3f + tries, out Vector3 open) ? Route(p.T.position, open, 400f, out _) : null;
                if (way == null) { yield return new WaitForSeconds(2f); continue; }
                yield return Follow(p, way);
                if (p.Arrived) { p.Home = p.T.position; p.T.rotation = p.HomeRotation = OpenFacing(p.T.position); yield break; }
                yield return new WaitForSeconds(2f);
            }
        }

        // Two people next to each other talk for a while.
        private IEnumerator Chat(Person p)
        {
            if (p.Partner != null || Busy(p)) yield break;
            Person other = _people.FirstOrDefault(o => o != p && o.T != null && o.Partner == null && !o.Moving && o.Act == null && o.Job != LifeRules.Job.King && o.T.gameObject.activeInHierarchy
                                                       && Vector3.Distance(o.T.position, p.T.position) < 3.5f && !Busy(o));
            if (other == null) yield break;
            p.Partner = other;
            other.Partner = p;
            // AI-assisted: Codex, 21.12.2026, a wave and answering nod in the first turn of a neighbour chat. Reviewer pending.
            bool greeting = LifeRules.CanGreetNeighbour(p.Job, Time.time, p.NeighbourAt)
                && LifeRules.CanGreetNeighbour(other.Job, Time.time, other.NeighbourAt)
                && !p.Acts.Seated && !other.Acts.Seated && !Is(DayPhase.Night)
                && Mathf.Abs(p.T.position.y - other.T.position.y) < .8f
                && Random.value < .4f && !NavMesh.Raycast(p.T.position, other.T.position, out _, NavMesh.AllAreas);
            for (int i = 0; i < 5 && !Busy(p) && !Busy(other); i++)
            {
                for (float t = 0f; t < 0.4f && !Busy(p) && !Busy(other); t += Time.deltaTime)
                {
                    Turn(p.T, other.T.position);
                    Turn(other.T, p.T.position);
                    yield return null;
                }
                if (Busy(p) || Busy(other)) break;
                if (i == 0 && greeting && p.Acts.Play("Greet", 2.3f))
                {
                    p.NeighbourAt = other.NeighbourAt = Time.time + 75f;
                    for (float t = 0f; t < .7f && !Busy(p) && !Busy(other); t += Time.deltaTime) yield return null;
                    if (Busy(p) || Busy(other)) break;
                    other.Acts.Play("Agree", 1.7f);
                    for (float t = 0f; t < 2f && !Busy(p) && !Busy(other); t += Time.deltaTime) yield return null;
                    continue;
                }
                (i % 2 == 0 ? p : other).Acts.Play(ChatActs[Random.Range(0, ChatActs.Length)], 4f);
                (i % 2 == 0 ? other : p).Acts.Play(Random.value < 0.5f ? "TalkListen" : "Agree", 4f);
                for (float t = 0f; t < 4f && !Busy(p) && !Busy(other); t += Time.deltaTime) yield return null;
            }
            p.Partner = other.Partner = null;
        }

        private static void Turn(Transform t, Vector3 at)
        {
            Vector3 look = at - t.position;
            look.y = 0f;
            if (look.sqrMagnitude > 0.01f) t.rotation = Quaternion.Slerp(t.rotation, Quaternion.LookRotation(look), 8f * Time.deltaTime);
        }

        // ------------------------------------------------------------------ Sahra walks past
        private IEnumerator Greetings()
        {
            var poll = new WaitForSeconds(0.3f);
            while (true)
            {
                yield return poll;
                if (_sahra == null || HidingSpot.SahraHidden) continue;
                foreach (Person p in _people)
                {
                    if (p.T == null || p.Moving || p.Partner != null || p.Job == LifeRules.Job.Guard || p.Job == LifeRules.Job.King || Time.time < p.GreetAt) continue;
                    if (!p.T.gameObject.activeInHierarchy || Vector3.Distance(p.T.position, _sahra.position) > 2.6f || p.Acts.Current.Length > 0 || Busy(p)) continue;
                    p.GreetAt = Time.time + 60f;
                    StartCoroutine(Greet(p));
                }
            }
        }

        private IEnumerator Greet(Person p)
        {
            for (float t = 0f; t < 0.5f && !Busy(p); t += Time.deltaTime) { Turn(p.T, _sahra.position); yield return null; }
            if (!Busy(p)) p.Acts.Play(Random.value < 0.6f ? "Greet" : "Agree");
        }

        // Close by, Sahra can talk to them; in front of them they don't walk into her.
        private bool InTheWay(Person p)
        {
            if (_sahra == null) return false;
            Vector3 d = _sahra.position - p.T.position;
            if (Mathf.Abs(d.y) > 1.5f) return false;
            d.y = 0f;
            return d.magnitude < (p.Npc != null || p.Job == LifeRules.Job.Villager ? 2f : 1.1f);
        }

        private bool Taken(Vector3 at, Person me) => _people.Any(o => o != me && o.T != null && Vector3.Distance(o.T.position, at) < 0.9f);

        private static Vector3 Near(Vector3 at, float radius)
        {
            Vector2 r = Random.insideUnitCircle.normalized * Random.Range(radius * 0.4f, radius);
            return NavMesh.SamplePosition(at + new Vector3(r.x, 0f, r.y), out NavMeshHit hit, 2f, NavMesh.AllAreas) ? hit.position : at;
        }
    }
}
