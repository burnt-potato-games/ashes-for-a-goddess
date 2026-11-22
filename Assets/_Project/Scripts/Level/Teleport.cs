// AI-assisted: Claude Code, 22.11.2026, moves Sahra or a character without the CharacterController, NavMeshAgent or smoothing fighting it (Phase 8). Reviewed by: pending.
using Ashes.Player;
using UnityEngine;
using UnityEngine.AI;

namespace Ashes.Level
{
    public static class Teleport
    {
        public static void To(Transform target, Vector3 position, Quaternion rotation)
        {
            if (target == null) return;
            var controller = target.GetComponent<CharacterController>();
            bool controllerOn = controller != null && controller.enabled;
            if (controllerOn) controller.enabled = false;
            var agent = target.GetComponent<NavMeshAgent>();
            if (agent != null && agent.enabled && agent.isOnNavMesh)
            {
                agent.Warp(position);
            }
            else
            {
                target.position = position;
            }
            target.rotation = Quaternion.Euler(0f, rotation.eulerAngles.y, 0f);
            if (controllerOn) controller.enabled = true;
            var smoothing = target.GetComponent<StepSmoothing>();
            if (smoothing != null) smoothing.ResetSmoothing();
            Physics.SyncTransforms();
        }
    }
}
