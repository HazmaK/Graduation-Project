using System;
using RetroFPS.Run.Cards;
using RetroFPS.Weapons;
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
        // Every pair offers a player pact. Adjacent pairs share no rule, including the wrap.
        private static readonly (Kind left, Kind right)[] Pairs =
        {
            (Kind.BladeTithe, Kind.Focus),
            (Kind.Relay, Kind.Crossfeed),
            (Kind.Aftershock, Kind.LastStand),
            (Kind.StoneGuard, Kind.BladeTithe),
            (Kind.Focus, Kind.Crossfeed),
            (Kind.GlassFangs, Kind.Relay),
            (Kind.LastStand, Kind.BladeTithe),
            (Kind.Aftershock, Kind.HeavyBlow),
            (Kind.HollowArmor, Kind.Focus),
            (Kind.Relay, Kind.Aftershock),
            (Kind.Rush, Kind.LastStand),
            (Kind.Crossfeed, Kind.Swarm)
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
            ? "+2 cevher, nadir şansı artar" : "+4 cevher";

        private static string Description(TowerRoomModifierSpec spec) =>
            (spec.IsPlayerPact ? "" : "Düşman ") + spec.Subtitle + " • " + Reward(spec);

        private static string Offer(TowerRoomModifierSpec spec, CardInventory cards, WeaponSlot? held)
        {
            var hint = spec.Kind switch
            {
                Kind.BladeTithe when cards?.GetActiveSetTier(CardArchetype.Verdict) >= 2 => "Setin alınan hasarı azaltır",
                Kind.BladeTithe when cards?.GetActiveSetTier(CardArchetype.Executioner) >= 2 => "Setin kılıç hasarını artırır",
                Kind.BladeTithe => held == WeaponSlot.ExecutionerBlade ? "Kılıcın hazır" : "İyileşmek için kılıca geç",
                Kind.Focus when cards?.GetActiveSetTier(CardArchetype.Verdict) == 3 => "Setin dolum cezasını hafifletir",
                Kind.Focus => held == WeaponSlot.GothicShotgun ? "Saçmalar tek isabet sayılır" : "Kritiklerle irade yenile",
                Kind.Crossfeed when cards?.GetActiveSetTier(CardArchetype.Tempest) == 3 => "Setin ikmal kaybını azaltır",
                Kind.Crossfeed => held == WeaponSlot.RepeaterArbalest ? "Ok isabetleri fişek verir" : "Pompalı isabetleri ok verir",
                Kind.Relay when cards?.HasId("brief_ember") == true => "Kısa Ömürlü Kor • Geçişte +%40 hasar",
                Kind.Relay => "Örnek seri • Ok, kılıç, ok",
                Kind.Aftershock when cards?.HasId("ash_wake") == true => "Kül Göçü de atılmayla tetiklenir",
                Kind.Aftershock => held == WeaponSlot.GothicShotgun ? "Atıl ve yakından ateş et" : "Üst üste atılmak bonusu katlamaz",
                Kind.LastStand when cards?.GetActiveSetTier(CardArchetype.BloodOath) >= 2 => "Setin iyileşme kaybını azaltır",
                Kind.LastStand => "Canın yarıya çıkınca bonus biter",
                _ => null
            };
            return (spec.IsPlayerPact ? "" : "Düşman ") + spec.Subtitle + "\n" + Reward(spec)
                + (hint == null ? "" : "   •   " + hint);
        }

        internal void Preview(PlayerHealth player)
        {
            if (_previewShown || HasChosen) return;
            _previewShown = true;
            var held = player.GetComponent<WeaponController>()?.CurrentSlot;
            var cards = RunEvents.CurrentRun?.Cards;
            RunEvents.ShowTowerChoice("SOL • " + Offer(Left, cards, held), "SAĞ • " + Offer(Right, cards, held));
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
                Description(choice));
            return true;
        }
    }
}
