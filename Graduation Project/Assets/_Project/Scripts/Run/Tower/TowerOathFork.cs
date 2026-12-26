using System;
using UnityEngine;
using Kind = RetroFPS.Run.Tower.TowerRoomModifierKind;

namespace RetroFPS.Run.Tower
{
    /// <summary>Commits one lane for the lifetime of this generated fork, including backtracking.</summary>
    [DisallowMultipleComponent]
    public sealed class TowerOathFork : MonoBehaviour
    {
        [SerializeField] private GameObject safeGates;
        [SerializeField] private GameObject riskGates;
        // Keep adjacent pairs disjoint. Each rule appears on both sides over a full rotation.
        private static readonly (Kind left, Kind right)[] Pairs =
        {
            (Kind.GlassFangs, Kind.StoneGuard),
            (Kind.HeavyBlow, Kind.HollowArmor),
            (Kind.StoneGuard, Kind.Rush),
            (Kind.Swarm, Kind.GlassFangs),
            (Kind.Rush, Kind.HeavyBlow),
            (Kind.HollowArmor, Kind.Swarm)
        };
        private int _pair;
        private bool _previewShown;
        public static int PairCount => Pairs.Length;
        public TowerRoomModifierSpec Left => TowerRoomModifierCatalog.GetSpec(Pairs[_pair].left);
        public TowerRoomModifierSpec Right => TowerRoomModifierCatalog.GetSpec(Pairs[_pair].right);

        public void SetPair(int rotation, int floorIndex)
        {
            if (HasChosen || _previewShown) return;
            _pair = (int)(((uint)rotation % (uint)PairCount + (uint)floorIndex % (uint)PairCount) % (uint)PairCount);
        }

        /// <summary>Raised once after both ends of the unchosen lane close.</summary>
        public event Action<bool> Chosen;

        public bool HasChosen { get; private set; }
        public bool ChoseRight { get; private set; }

        /// <summary>Each group contains the blockers at both ends of its lane.</summary>
        public void Configure(GameObject safeGates, GameObject riskGates)
        {
            this.safeGates = safeGates;
            this.riskGates = riskGates;
            ApplyGates();
        }

        private void Awake() => ApplyGates();

        private void ApplyGates()
        {
            if (safeGates != null) safeGates.SetActive(HasChosen && ChoseRight);
            if (riskGates != null) riskGates.SetActive(HasChosen && !ChoseRight);
        }

        private static string Reward(TowerRoomModifierSpec spec) => spec.RareWeightBoost > 0
            ? "+2 cevher, daha yüksek nadir kart şansı" : "+4 cevher";

        internal void Preview()
        {
            if (_previewShown || HasChosen) return;
            _previewShown = true;
            RunEvents.ShowTowerChoice(
                "SOL • " + Left.Subtitle + " • " + Reward(Left),
                "SAĞ • " + Right.Subtitle + " • " + Reward(Right));
        }

        internal void HidePreview()
        {
            if (!_previewShown) return;
            _previewShown = false;
            RunEvents.ShowTowerChoice(null, null);
        }

        private void OnDisable() => HidePreview();

        /// <summary>Only the first crossing can commit a route and its encounter rewards.</summary>
        public bool TryChoose(bool right)
        {
            if (HasChosen || safeGates == null || riskGates == null || safeGates == riskGates) return false;
            HasChosen = true;
            ChoseRight = right;
            ApplyGates();
            var choice = right ? Right : Left;
            Chosen?.Invoke(right);
            HidePreview();
            RunEvents.RaiseTowerBanner(choice.Title + (right ? " • Sol yol kapandı" : " • Sağ yol kapandı"),
                "Düşman " + choice.Subtitle + " • " + Reward(choice));
            return true;
        }
    }
}
