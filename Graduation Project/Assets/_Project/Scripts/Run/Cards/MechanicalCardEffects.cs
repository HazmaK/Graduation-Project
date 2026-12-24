using RetroFPS.Combat;
using RetroFPS.Run.Meta;
using UnityEngine;

namespace RetroFPS.Run.Cards
{
    /// <summary>Run-owned effects shared by weapons, movement and parries.</summary>
    public static class MechanicalCardEffects
    {
        private static readonly Collider[] Hits = new Collider[32];
        private static readonly IDamageable[] Targets = new IDamageable[32];

        /// <summary>Whether the current run holds verdict echo.</summary>
        public static bool HasVerdictEcho => RunEvents.CurrentRun?.Cards.HasId("verdict_echo") == true;
        /// <summary>Whether the current run holds broken seal.</summary>
        public static bool HasBrokenSeal => RunEvents.CurrentRun?.Cards.HasId("broken_seal") == true;
        /// <summary>Whether the current run holds ash wake.</summary>
        public static bool HasAshWake => RunEvents.CurrentRun?.Cards.HasId("ash_wake") == true;
        /// <summary>Whether the current run holds blood tempest.</summary>
        public static bool HasBloodTempest => RunEvents.CurrentRun?.Cards.HasId("blood_tempest") == true;
        /// <summary>Whether the current run holds brief ember.</summary>
        public static bool HasBriefEmber => RunEvents.CurrentRun?.Cards.HasId("brief_ember") == true;
        /// <summary>Whether the current run holds death sentence.</summary>
        public static bool HasDeathSentence => RunEvents.CurrentRun?.Cards.HasId("death_sentence") == true;

        /// <summary>Whether the held card's mechanical curse is still active (not purified).</summary>
        public static bool IsCurseActive(string id)
        {
            CardInventory cards = RunEvents.CurrentRun?.Cards;
            return cards != null && cards.HasId(id) && !cards.IsCursePurified(id);
        }

        /// <summary>Whether verdict echo's whiff recovery penalty is active.</summary>
        public static bool HasVerdictEchoCurse => IsCurseActive("verdict_echo");
        /// <summary>Whether broken seal's shortened sunder duration penalty is active.</summary>
        public static bool HasBrokenSealCurse => IsCurseActive("broken_seal");
        /// <summary>Whether ash wake's shortened dash duration penalty is active.</summary>
        public static bool HasAshWakeCurse => IsCurseActive("ash_wake");
        /// <summary>Whether blood tempest's halved ammo drop penalty is active.</summary>
        public static bool HasBloodTempestCurse => IsCurseActive("blood_tempest");
        /// <summary>Whether brief ember's cold-weapon damage penalty is active.</summary>
        public static bool HasBriefEmberCurse => IsCurseActive("brief_ember");

        internal static IDamageable RootTarget(IDamageable target)
        {
            if (target is Hitbox hitbox) target = hitbox.Target;
            return target is IDamageProxy proxy ? proxy.DamageOwner : target;
        }

        internal static void OnSunderKill(IDamageable target, Vector3 point, Transform owner)
        {
            RunBountyTracker.RecordSunderKill();
            if (HasBrokenSeal) TriggerAoEBlast(point, 4f, 60f, 0f, 2f, owner, target);
        }

        /// <summary>Hits each living enemy once, excluding the attacker and the original direct hit.</summary>
        public static void TriggerAoEBlast(Vector3 origin, float radius, float damage, float stunDuration,
            float applySunderDuration, Transform ignoreRoot, IDamageable excludeTarget = null)
        {
            int count = Physics.OverlapSphereNonAlloc(origin, radius, Hits, GameLayers.PlayerAttackMask,
                QueryTriggerInteraction.Ignore);
            int used = 0;
            excludeTarget = RootTarget(excludeTarget);
            for (int i = 0; i < count; i++)
            {
                Collider col = Hits[i];
                Hits[i] = null;
                if (col == null || (ignoreRoot != null && col.transform.IsChildOf(ignoreRoot))) continue;
                CombatTargetLookup.Binding binding = CombatTargetLookup.Get(col);
                IDamageable target = RootTarget(binding.Entity);
                IEncounterEnemy enemy = target as IEncounterEnemy ?? binding.Enemy;
                if (target == null || enemy == null || !enemy.IsAlive || ReferenceEquals(target, excludeTarget)) continue;
                int j = 0;
                while (j < used && !ReferenceEquals(Targets[j], target)) j++;
                if (j < used) continue;
                Targets[used++] = target;
                Vector3 point = col.ClosestPoint(origin);
                target.TakeDamage(damage, point, (origin - point).normalized);
                if (!enemy.IsAlive) continue;
                if (stunDuration > 0f)
                    (target as IStunnable ?? binding.Stunnable)?.Stun(stunDuration, Vector3.zero);
                if (applySunderDuration > 0f)
                    SunderMarks.Apply(target, enemy.EnemyTransform, applySunderDuration, 1.25f);
            }
            System.Array.Clear(Targets, 0, used);
            if (CombatVFXManager.Instance != null) CombatVFXManager.Instance.SpawnOccultEnergyBurst(origin, false);
            if (CombatAudio.Instance != null) CombatAudio.Instance.PlayBladeSlam(origin);
        }
    }
}
