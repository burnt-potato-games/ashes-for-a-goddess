// AI-assisted: Claude Code, 25.11.2026, Chapter 3 Do 1: the King's Chamber door trigger; Zafir's scripted save and the door clue (Phase 13; Zafir really walks up to the guard and talks to him: Merve 06.12, 07.12.2026). Reviewed by: pending.
using System.Collections;
using System.Linq;
using Ashes.Core;
using Ashes.Level;
using Ashes.Player;
using Ashes.UI;
using UnityEngine;

namespace Ashes.Gameplay
{
    /// <summary>P_DoorScout: a trigger at the King's Chamber door.</summary>
    [RequireComponent(typeof(Collider))]
    public class DoorScout : MonoBehaviour
    {
        [SerializeField] private string _holder = "The King's Chamber door";

        private const float GuardRange = 25f, WalkSpeed = 3f, TalkSeconds = 9f;
        private bool _saving;

        private void Reset() => GetComponent<Collider>().isTrigger = true;

        private void OnDisable() => _saving = false;

        private void OnTriggerEnter(Collider other)
        {
            PlayerMovement sahra = other.GetComponentInParent<PlayerMovement>();
            if (sahra == null || _saving) return;
            GameManager game = GameManager.Instance;
            if (game == null || !game.Flow.IsRunning) return;
            if (!Chapter3Rules.ScoutDue(game.Flow.Chapter, game.Flow.Phase == DayPhase.Day, game.Journal.FoundIds.Contains(Chapter3Rules.DoorClue))) return;
            StartCoroutine(Save(game, sahra));
        }

        private static bool StillDay(GameManager game) => game.Flow.IsRunning && game.Flow.Chapter == Chapter3Rules.Chapter && game.Flow.Phase == DayPhase.Day;

        // The guard turns to Sahra; Zafir comes up to him from out of sight, stands by him and talks; later he goes again.
        private IEnumerator Save(GameManager game, PlayerMovement sahra)
        {
            _saving = true;
            // Zafir's scripted save: nobody sees her for a moment, the meter is cleared.
            GuardAI.IgnoreSahraFor(20f);
            if (SuspicionMeter.Instance != null) SuspicionMeter.Instance.ResetMeter();
            GuardAI guard = FindObjectsByType<GuardAI>(FindObjectsSortMode.None)
                .Where(g => g.IsWatching && Vector3.Distance(g.transform.position, transform.position) < GuardRange)
                .OrderBy(g => Vector3.Distance(g.transform.position, transform.position)).FirstOrDefault();
            TalkableNPC zafir = FindObjectsByType<TalkableNPC>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault(n => n.CharacterId == "Zafir");
            Vector3 home = Vector3.zero, from = Vector3.zero;
            Quaternion homeRotation = Quaternion.identity, guardRotation = Quaternion.identity;
            bool wasActive = false, came = false;
            if (guard != null && zafir != null && !zafir.InConversation)
            {
                came = true;
                Transform z = zafir.transform;
                wasActive = zafir.gameObject.activeSelf;
                home = z.position;
                homeRotation = z.rotation;
                guardRotation = guard.transform.rotation;
                guard.Attend(sahra.transform, 3f);
                Vector3 beside = Beside(guard.transform, sahra.transform.position);
                from = HiddenStart(beside, sahra.transform.position);
                zafir.gameObject.SetActive(true);
                Teleport.To(z, NPCSpawnPoint.FloorBelow(from, z), z.rotation);
                NpcWalk.Walking.Add(zafir.gameObject);
                yield return NpcWalk.Walk(z, beside, WalkSpeed, () => !StillDay(game), 8f, straight: true);
                if (StillDay(game))
                {
                    NpcWalk.Face(z, guard.transform.position);
                    guard.Attend(z, TalkSeconds);
                }
            }
            if (!StillDay(game)) { Done(zafir); yield break; }
            SpeechView.Say(Chapter3Rules.SaveLine);
            yield return new WaitForSeconds(2.5f);
            game.AddClue(Chapter3Rules.DoorClue, _holder);
            Debug.Log("[Ashes Ch3] Door scouted (Zafir's save" + (came ? ", he is with " + guard.name : "") + ").");
            if (came)
            {
                for (float t = 0f; t < TalkSeconds - 2.5f && StillDay(game); t += Time.deltaTime) yield return null;
                if (StillDay(game)) yield return NpcWalk.Walk(zafir.transform, from, 2f, () => !StillDay(game) || !NpcWalk.VisibleToPlayer(zafir.transform.position, zafir.transform), 12f, straight: true);
                if (guard.IsStationary) guard.transform.rotation = guardRotation;
                if (StillDay(game))
                {
                    Teleport.To(zafir.transform, home, homeRotation);
                    zafir.gameObject.SetActive(wasActive);
                }
            }
            Done(zafir);
        }

        private void Done(TalkableNPC zafir)
        {
            if (zafir != null) NpcWalk.Walking.Remove(zafir.gameObject);
            _saving = false;
        }

        // Between the guard and Sahra, a little to the side (the door's floor is partly off the NavMesh: the real floor counts).
        private static Vector3 Beside(Transform guard, Vector3 sahra)
        {
            Vector3 to = sahra - guard.position;
            to.y = 0f;
            for (int i = 0; i < 8; i++)
            {
                Vector3 dir = Quaternion.Euler(0f, 35f + 45f * i, 0f) * to.normalized;
                if (Clear(guard.position, dir, 1.6f) > 1.5f) return NPCSpawnPoint.FloorBelow(guard.position + dir * 1.4f, guard);
            }
            return guard.position + to.normalized * 1.4f;
        }

        // Where he comes from: the clear, straight way (4 to 8 m) that the player sees least.
        private static Vector3 HiddenStart(Vector3 near, Vector3 sahra)
        {
            Vector3 best = near;
            float bestScore = float.MinValue;
            for (int i = 0; i < 16; i++)
            {
                Vector3 dir = Quaternion.Euler(0f, 22.5f * i, 0f) * Vector3.forward;
                float length = Mathf.Min(Clear(near, dir, 8.5f) - 0.5f, 8f);
                if (length < 2f) continue;
                Vector3 p = near + dir * length;
                Vector3 floor = NPCSpawnPoint.FloorBelow(p, null);
                if (floor == p || Mathf.Abs(floor.y - near.y) > 1.2f) continue; // no floor there
                float score = length + (NpcWalk.VisibleToPlayer(floor) ? 0f : 100f) + (Vector3.Distance(floor, sahra) > 3f ? 10f : 0f);
                if (score > bestScore) { bestScore = score; best = floor; }
            }
            return best;
        }

        // How far a body can go that way before something solid (people don't count).
        private static float Clear(Vector3 from, Vector3 dir, float max)
        {
            float clear = max;
            foreach (RaycastHit hit in Physics.SphereCastAll(from + Vector3.up, 0.3f, dir, max, ~0, QueryTriggerInteraction.Ignore))
                if (hit.collider.GetComponentInParent<Animator>() == null && hit.collider.GetComponentInChildren<Animator>() == null && hit.distance < clear) clear = hit.distance;
            return clear;
        }
    }
}
