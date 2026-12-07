using EasternFantasy.Player;
using UnityEngine;

namespace EasternFantasy.Skill
{
    public static class SkillResourcePayment
    {
        public readonly struct Payment
        {
            public readonly float Mana, Energy;
            public Payment(float mana, float energy) { Mana = mana; Energy = energy; }
            public void Refund(PlayerEntity player)
            {
                if (player == null || player.IsDead) return;
                player.RestoreMana(Mana);
                player.Energy?.Gain(Energy);
            }
        }

        public static bool CanAfford(PlayerEntity player, SkillDefinition skill, Payment refund)
        {
            if (player == null || player.IsDead || skill == null) return false;
            if (skill.ResourceCost == SkillResourceCost.Mana)
                return player.HasInfiniteMana || Mathf.Min(player.maxMP, player.MP + refund.Mana) >= skill.ManaCost;
            float energy = player.Energy != null ? Mathf.Min(player.Energy.Maximum, player.Energy.Current + refund.Energy) : 0f;
            if (skill.ResourceCost == SkillResourceCost.Energy)
                return player.Energy != null && energy >= skill.EnergyCost;
            if (skill.ResourceCost == SkillResourceCost.FullEnergy)
                return player.Energy != null && energy >= player.Energy.Maximum - .001f;
            return CanAfford(player, skill);
        }

        public static bool TrySpend(PlayerEntity player, SkillDefinition skill, out Payment payment)
        {
            float mana = player != null ? player.MP : 0f;
            float energy = player != null && player.Energy != null ? player.Energy.Current : 0f;
            bool spent = TrySpend(player, skill);
            payment = spent ? new Payment(Mathf.Max(0f, mana - player.MP),
                Mathf.Max(0f, energy - (player.Energy != null ? player.Energy.Current : 0f))) : default;
            return spent;
        }

        public static bool CanAfford(PlayerEntity player, SkillDefinition skill)
        {
            if (player == null || player.IsDead || skill == null) return false;
            switch (skill.ResourceCost)
            {
                case SkillResourceCost.None:
                    return true;
                case SkillResourceCost.Mana:
                    return player.HasInfiniteMana || player.MP >= skill.ManaCost;
                case SkillResourceCost.Energy:
                    return player.Energy != null && player.Energy.Current >= skill.EnergyCost;
                case SkillResourceCost.FullEnergy:
                    return player.Energy != null && player.Energy.IsFull;
                default:
                    return false;
            }
        }

        public static bool TrySpend(PlayerEntity player, SkillDefinition skill)
        {
            if (!CanAfford(player, skill)) return false;
            switch (skill.ResourceCost)
            {
                case SkillResourceCost.None:
                    return true;
                case SkillResourceCost.Mana:
                    return player.TrySpendMana(skill.ManaCost);
                case SkillResourceCost.Energy:
                    return player.Energy.TrySpend(skill.EnergyCost);
                case SkillResourceCost.FullEnergy:
                    return player.Energy.TrySpendFullCharge();
                default:
                    return false;
            }
        }

        public static string GetUnavailableReason(PlayerEntity player, SkillDefinition skill)
        {
            if (CanAfford(player, skill)) return string.Empty;
            if (player == null || skill == null) return "캐릭터를 찾을 수 없습니다";
            switch (skill.ResourceCost)
            {
                case SkillResourceCost.Mana:
                    return $"MP 부족 (필요 {skill.ManaCost:0.#})";
                case SkillResourceCost.Energy:
                    return player.Energy == null ? "기력을 사용할 수 없습니다"
                        : $"기력 부족 (필요 {skill.EnergyCost:0.#})";
                case SkillResourceCost.FullEnergy:
                    return player.Energy == null ? "기력을 사용할 수 없습니다"
                        : "기력이 완전히 충전되어야 합니다";
                default:
                    return string.Empty;
            }
        }
    }
}
