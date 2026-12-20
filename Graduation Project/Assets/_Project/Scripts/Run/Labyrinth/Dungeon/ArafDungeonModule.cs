using System;
using UnityEngine;

namespace RetroFPS.Run.Labyrinth
{
    /// <summary>Authors prefab geometry, doorway sockets and optional gameplay anchors.</summary>
    [DisallowMultipleComponent]
    public sealed class ArafDungeonModule : MonoBehaviour
    {
        [SerializeField] private string moduleId = string.Empty;
        [SerializeField] private DungeonModuleKind kind = DungeonModuleKind.Corridor;
        [SerializeField] private Bounds localBounds = new Bounds(new Vector3(0f, 2.5f, 0f), new Vector3(6f, 5f, 6f));
        [SerializeField, Min(0.01f)] private float weight = 1f;
        [SerializeField] private ArafDoorSocket[] sockets;
        [SerializeField] private Transform[] patrolPoints;
        [SerializeField] private Transform altarAnchor;
        [SerializeField] private Transform lightPillarAnchor;
        [SerializeField] private Transform portalAnchor;

        /// <summary>The authored identifier; snapshots fall back to the object name when empty.</summary>
        public string ModuleId => moduleId;
        /// <summary>The module's gameplay purpose.</summary>
        public DungeonModuleKind Kind => kind;
        /// <summary>The occupied bounds in module local space.</summary>
        public Bounds LocalBounds => localBounds;
        /// <summary>The authored selection weight; snapshots normalize invalid values.</summary>
        public float Weight => weight;
        /// <summary>The number of explicitly authored socket slots.</summary>
        public int SocketCount => sockets == null ? 0 : sockets.Length;
        /// <summary>The number of explicitly authored patrol-point slots.</summary>
        public int PatrolPointCount => patrolPoints == null ? 0 : patrolPoints.Length;
        /// <summary>The optional altar placement anchor.</summary>
        public Transform AltarAnchor => altarAnchor;
        /// <summary>The optional seal light-pillar placement anchor.</summary>
        public Transform LightPillarAnchor => lightPillarAnchor;
        /// <summary>The optional portal placement anchor.</summary>
        public Transform PortalAnchor => portalAnchor;

        /// <summary>Returns an authored socket slot, which may be null.</summary>
        public ArafDoorSocket GetSocket(int index) => (sockets ?? Array.Empty<ArafDoorSocket>())[index];

        /// <summary>Returns an authored patrol-point transform, which may be null.</summary>
        public Transform GetPatrolPoint(int index) => (patrolPoints ?? Array.Empty<Transform>())[index];

        /// <summary>Allocates a geometry snapshot, discovering child sockets when none are assigned.</summary>
        /// <remarks>Null socket and patrol slots are omitted. Call during setup, outside frame hot paths.</remarks>
        public ModuleSpec ToSpec()
        {
            ArafDoorSocket[] sourceSockets = sockets;
            if (sourceSockets == null || sourceSockets.Length == 0)
                sourceSockets = GetComponentsInChildren<ArafDoorSocket>(true);

            int socketCount = 0;
            for (int i = 0; i < sourceSockets.Length; i++)
            {
                if (sourceSockets[i] != null)
                    socketCount++;
            }

            SocketSpec[] socketSpecs = socketCount == 0 ? Array.Empty<SocketSpec>() : new SocketSpec[socketCount];
            Transform moduleRoot = transform;
            int socketIndex = 0;
            for (int i = 0; i < sourceSockets.Length; i++)
            {
                if (sourceSockets[i] != null)
                    socketSpecs[socketIndex++] = sourceSockets[i].ToSpec(moduleRoot);
            }

            int patrolCount = 0;
            for (int i = 0; i < PatrolPointCount; i++)
            {
                if (patrolPoints[i] != null)
                    patrolCount++;
            }

            Vector3[] positions = patrolCount == 0 ? Array.Empty<Vector3>() : new Vector3[patrolCount];
            int patrolIndex = 0;
            for (int i = 0; i < PatrolPointCount; i++)
            {
                if (patrolPoints[i] != null)
                    positions[patrolIndex++] = moduleRoot.InverseTransformPoint(patrolPoints[i].position);
            }

            return new ModuleSpec(string.IsNullOrEmpty(moduleId) ? name : moduleId,
                kind, localBounds, socketSpecs, weight, positions, prefab: this);
        }

        private void OnDrawGizmosSelected()
        {
            Matrix4x4 previousMatrix = Gizmos.matrix;
            Color previousColor = Gizmos.color;
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireCube(localBounds.center, localBounds.size);
            Gizmos.matrix = previousMatrix;
            Gizmos.color = previousColor;
        }
    }
}
