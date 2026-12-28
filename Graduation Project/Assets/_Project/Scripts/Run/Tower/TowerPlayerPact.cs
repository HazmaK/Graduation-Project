using RetroFPS.Player;
using RetroFPS.Stats;
using RetroFPS.Weapons;
using Kind = RetroFPS.Run.Tower.TowerRoomModifierKind;

namespace RetroFPS.Run.Tower
{
    /// <summary>One attempt only. Separate sources preserve all permanent and card modifiers.</summary>
    public sealed class TowerPlayerPact
    {
        private const int PactSource = -3101;
        private const int DashSource = -3102;
        private PlayerHealth _health;
        private PlayerMovement _movement;
        private PlayerEnergy _will;
        private PlayerAmmoInventory _ammo;
        private WeaponBase _blade, _bow, _gun;
        private StatSheet _stats;
        private Kind _kind;
        private WeaponSlot? _lastHit;
        private int _count;
        private bool _primed;

        public void Start(Kind kind, StatSheet stats, PlayerHealth player)
        {
            Stop();
            if (stats == null || player == null || stats.Count > StatSheet.MaxModifiers - 2) return;
            _health = player;
            _stats = stats;
            _kind = kind;
            _will = player.GetComponent<PlayerEnergy>();
            _ammo = player.GetComponent<PlayerAmmoInventory>();
            _movement = player.GetComponent<PlayerMovement>();
            var weapons = player.GetComponent<WeaponController>();
            _blade = weapons?.RegisteredWeapon(WeaponSlot.ExecutionerBlade);
            _bow = weapons?.RegisteredWeapon(WeaponSlot.RepeaterArbalest);
            _gun = weapons?.RegisteredWeapon(WeaponSlot.GothicShotgun);
            stats.BeginBatch();
            switch (kind)
            {
                case Kind.BladeTithe: Multiply(StatId.DamageTaken, 1.12f); break;
                case Kind.Focus: Multiply(StatId.DashRechargeTime, 1.25f); break;
                case Kind.Crossfeed: Multiply(StatId.AmmoPickupAmount, .70f); break;
                case Kind.Relay: Multiply(StatId.OrbDropChance, .70f); break;
                case Kind.Aftershock: Multiply(StatId.DashRechargeTime, 1.20f); break;
                case Kind.LastStand:
                    Multiply(StatId.HealReceived, .85f);
                    stats.Add(PactSource, new StatModifier(StatId.DamageDealt, StatOp.Multiply, 1.25f,
                        StatCondition.HealthBelowHalf));
                    break;
            }
            stats.EndBatch();
            if (_blade != null) _blade.OnHitFeedback += BladeHit;
            if (_gun != null) _gun.OnHitFeedback += GunHit;
            if (_bow != null) _bow.OnHitFeedback += BowHit;
            if (_movement != null && kind == Kind.Aftershock) _movement.OnDashStarted += Prime;
            RunEvents.OnPhaseChanged += PhaseChanged;
            RunEvents.OnRunChanged += RunChanged;
        }

        private void Multiply(StatId id, float factor) =>
            _stats.Add(PactSource, new StatModifier(id, StatOp.Multiply, factor));

        private void Prime()
        {
            if (!_primed && _stats != null)
                _primed = _stats.Add(DashSource, new StatModifier(StatId.DamageDealt, StatOp.Multiply, 1.30f));
        }

        private void BladeHit(bool crit) => Hit(WeaponSlot.ExecutionerBlade, crit);
        private void GunHit(bool crit) => Hit(WeaponSlot.GothicShotgun, crit);
        private void BowHit(bool crit) => Hit(WeaponSlot.RepeaterArbalest, crit);

        // Use the weapon that dealt the hit, even when a bolt lands after switching slots.
        private void Hit(WeaponSlot slot, bool critical)
        {
            if (_stats == null || _health == null || _health.IsDead) return;
            switch (_kind)
            {
                case Kind.BladeTithe:
                    if (slot == WeaponSlot.ExecutionerBlade && ++_count % 3 == 0) _health.Heal(5);
                    break;
                case Kind.Focus:
                    if (critical && ++_count % 2 == 0 && _will != null) _will.Restore();
                    break;
                case Kind.Crossfeed:
                    if (_ammo == null) break;
                    if (slot == WeaponSlot.GothicShotgun) _ammo.AddAmmo(AmmoType.Bolts, 2);
                    if (slot == WeaponSlot.RepeaterArbalest && ++_count % 5 == 0) _ammo.AddAmmo(AmmoType.Shells, 1);
                    break;
                case Kind.Relay:
                    if (_lastHit.HasValue && _lastHit.Value != slot && ++_count % 2 == 0) _health.Heal(5);
                    _lastHit = slot;
                    break;
                case Kind.Aftershock:
                    if (_primed) _stats.RemoveSource(DashSource);
                    _primed = false;
                    break;
            }
        }

        private void PhaseChanged(RunPhase phase) { if (phase != RunPhase.Tower) Stop(); }
        private void RunChanged(RunState run) => Stop();

        public void Stop()
        {
            if (_stats == null) return;
            RunEvents.OnPhaseChanged -= PhaseChanged;
            RunEvents.OnRunChanged -= RunChanged;
            if (_blade != null) _blade.OnHitFeedback -= BladeHit;
            if (_gun != null) _gun.OnHitFeedback -= GunHit;
            if (_bow != null) _bow.OnHitFeedback -= BowHit;
            if (_movement != null && _kind == Kind.Aftershock) _movement.OnDashStarted -= Prime;
            var sheet = _stats;
            _stats = null;
            _lastHit = null;
            _count = 0;
            _primed = false;
            sheet.BeginBatch();
            sheet.RemoveSource(DashSource);
            sheet.RemoveSource(PactSource);
            sheet.EndBatch();
        }
    }
}
