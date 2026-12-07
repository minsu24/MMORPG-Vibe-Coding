using System;
using System.Collections.Generic;
using EasternFantasy.Skill;
using UnityEngine;

namespace EasternFantasy.Player
{
    // Detached combat visuals are owned explicitly so cinematic cleanup cannot remove scenery or rewards.
    [DisallowMultipleComponent]
    public sealed class PlayerCombatEffect : MonoBehaviour
    {
        private static readonly HashSet<PlayerCombatEffect> effects = new HashSet<PlayerCombatEffect>();
        private static readonly HashSet<PlayerEntity> suspended = new HashSet<PlayerEntity>();
        private PlayerEntity owner;
        public static bool IsCinematicActive => suspended.Count > 0;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset() { effects.Clear(); suspended.Clear(); }
        private void OnDestroy() => effects.Remove(this);
        public static bool Track(GameObject effect, PlayerEntity player)
        {
            if (effect == null || player == null) return true;
            if (suspended.Contains(player))
            {
                Remove(effect);
                return false;
            }
            var entry = effect.GetComponent<PlayerCombatEffect>() ?? effect.AddComponent<PlayerCombatEffect>();
            entry.owner = player;
            effects.Add(entry);
            return true;
        }
        private static void Remove(GameObject effect)
        {
            effect.SetActive(false); // Destroy is deferred, even when gameplay time is paused.
            Destroy(effect);
        }
        public static IDisposable SuspendForCinematic(PlayerEntity player) => player != null ? new CinematicScope(player) : null;
        private sealed class CinematicScope : IDisposable
        {
            private PlayerEntity player;
            private readonly List<Behaviour> disabled = new List<Behaviour>();
            public CinematicScope(PlayerEntity actor)
            {
                player = actor;
                suspended.Add(player);
                foreach (var behaviour in player.GetComponents<MonoBehaviour>())
                    if (behaviour is IPlayerSkillCaster || behaviour is SwordswomanDrawingAttack
                        || behaviour is IPlayerBasicAttack) Suspend(behaviour);
                foreach (var pet in FindObjectsByType<PetCompanionActor>(FindObjectsSortMode.None))
                    if (pet.Owner == player) Suspend(pet);
                player.GetComponent<PlayerIdleAnimation>()?.FinishSkillAnimation();
                foreach (var shield in player.GetComponentsInChildren<TalismanShieldEffect>(true)) shield.Hide();
                foreach (var audio in player.GetComponentsInChildren<AudioSource>(true)) audio.Stop();
                var snapshot = new PlayerCombatEffect[effects.Count]; effects.CopyTo(snapshot);
                foreach (var effect in snapshot)
                    if (effect != null && effect.owner == player) Remove(effect.gameObject);
                foreach (var number in FindObjectsByType<DamageText>(FindObjectsSortMode.None)) Remove(number.gameObject);
            }
            private void Suspend(Behaviour behaviour)
            {
                if (!behaviour.enabled) return;
                disabled.Add(behaviour); behaviour.enabled = false;
            }
            public void Dispose()
            {
                // Remove destroyed Unity objects as well, so scene/character changes cannot leave a stale lock.
                if (ReferenceEquals(player, null)) return;
                suspended.Remove(player);
                foreach (var behaviour in disabled) if (behaviour != null) behaviour.enabled = true;
                disabled.Clear(); player = null;
            }
        }
    }
}
