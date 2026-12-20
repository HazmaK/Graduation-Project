using System;
using UnityEngine;

namespace RetroFPS.Run.Labyrinth
{
    /// <summary>Authors a standard six-metre-wide, five-metre-tall module doorway.</summary>
    [DisallowMultipleComponent]
    public sealed class ArafDoorSocket : MonoBehaviour
    {
        [SerializeField] private DungeonSocketRole role = DungeonSocketRole.Internal;

        /// <summary>The connection purpose of this doorway.</summary>
        public DungeonSocketRole Role => role;

        /// <summary>Snaps the forward direction in module local space to the nearest XZ cardinal.</summary>
        /// <exception cref="ArgumentNullException">The module root is null.</exception>
        public LabyrinthDir ComputeLocalOutwardDir(Transform moduleRoot)
        {
            if (moduleRoot == null)
                throw new ArgumentNullException(nameof(moduleRoot));

            Vector3 forward = moduleRoot.InverseTransformDirection(transform.forward);
            if (Mathf.Abs(forward.x) > Mathf.Abs(forward.z))
                return forward.x >= 0f ? LabyrinthDir.East : LabyrinthDir.West;

            return forward.z >= 0f ? LabyrinthDir.North : LabyrinthDir.South;
        }

        /// <summary>Captures the doorway's floor position, cardinal direction and role.</summary>
        /// <exception cref="ArgumentNullException">The module root is null.</exception>
        public SocketSpec ToSpec(Transform moduleRoot)
        {
            if (moduleRoot == null)
                throw new ArgumentNullException(nameof(moduleRoot));

            return new SocketSpec(moduleRoot.InverseTransformPoint(transform.position),
                ComputeLocalOutwardDir(moduleRoot), role);
        }

        private void OnDrawGizmos()
        {
            Color previousColor = Gizmos.color;
            Matrix4x4 previousMatrix = Gizmos.matrix;
            Gizmos.matrix = Matrix4x4.identity;
            Gizmos.color = role == DungeonSocketRole.IslandMouth ? Color.magenta : Color.cyan;

            Transform socketTransform = transform;
            Vector3 floor = socketTransform.position;
            Vector3 halfWidth = socketTransform.right * 3f;
            Vector3 height = Vector3.up * 5f;
            Vector3 bottomLeft = floor - halfWidth;
            Vector3 bottomRight = floor + halfWidth;
            Gizmos.DrawLine(bottomLeft, bottomRight);
            Gizmos.DrawLine(bottomRight, bottomRight + height);
            Gizmos.DrawLine(bottomRight + height, bottomLeft + height);
            Gizmos.DrawLine(bottomLeft + height, bottomLeft);

            Vector3 center = floor + height * 0.5f;
            Vector3 forward = socketTransform.forward;
            Vector3 tip = center + forward * 2f;
            Gizmos.DrawLine(center, tip);
            Gizmos.DrawLine(tip, tip - forward * 0.5f + socketTransform.right * 0.4f);
            Gizmos.DrawLine(tip, tip - forward * 0.5f - socketTransform.right * 0.4f);

            Gizmos.color = previousColor;
            Gizmos.matrix = previousMatrix;
        }
    }
}
