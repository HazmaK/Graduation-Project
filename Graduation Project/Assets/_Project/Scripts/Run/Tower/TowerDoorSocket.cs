using System;
using UnityEngine;

namespace RetroFPS.Run.Tower
{
    /// <summary>Authors a standard Tower doorway at its floor center.</summary>
    public sealed class TowerDoorSocket : MonoBehaviour
    {
        /// <summary>Standard doorway width in metres.</summary>
        public const float StandardWidth = 6f;
        /// <summary>Standard doorway height in metres.</summary>
        public const float StandardHeight = 5f;

        [SerializeField] private TowerSocketRole role = TowerSocketRole.MainExit;

        /// <summary>Authored connection purpose.</summary>
        public TowerSocketRole Role => role;

        /// <summary>Sets the doorway role for prefab builders.</summary>
        public void Configure(TowerSocketRole socketRole) => role = socketRole;

        /// <summary>Snaps forward to a cardinal direction relative to the module root.</summary>
        public TowerDir ComputeLocalOutwardDir(Transform moduleRoot)
        {
            if (moduleRoot == null)
                throw new ArgumentNullException(nameof(moduleRoot));
            return TowerDirExtensions.FromHorizontalVector(
                moduleRoot.InverseTransformDirection(transform.forward));
        }

        /// <summary>Captures module-local floor position, direction and role.</summary>
        public TowerSocketSpec ToSpec(Transform moduleRoot)
        {
            if (moduleRoot == null)
                throw new ArgumentNullException(nameof(moduleRoot));
            return new TowerSocketSpec(moduleRoot.InverseTransformPoint(transform.position),
                ComputeLocalOutwardDir(moduleRoot), role);
        }

#if UNITY_EDITOR
        private void OnDrawGizmosSelected()
        {
            Color previousColor = Gizmos.color;
            Matrix4x4 previousMatrix = Gizmos.matrix;
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.color = role == TowerSocketRole.Entry ? Color.green
                : role == TowerSocketRole.SideBranch ? Color.yellow : Color.cyan;
            Gizmos.DrawWireCube(new Vector3(0f, StandardHeight * 0.5f, 0f),
                new Vector3(StandardWidth, StandardHeight, 0f));
            Vector3 center = new Vector3(0f, StandardHeight * 0.5f, 0f);
            Vector3 tip = center + Vector3.forward * 2f;
            Gizmos.DrawLine(center, tip);
            Gizmos.DrawLine(tip, tip + new Vector3(0.4f, 0f, -0.5f));
            Gizmos.DrawLine(tip, tip + new Vector3(-0.4f, 0f, -0.5f));
            Gizmos.color = previousColor;
            Gizmos.matrix = previousMatrix;
        }
#endif
    }
}
