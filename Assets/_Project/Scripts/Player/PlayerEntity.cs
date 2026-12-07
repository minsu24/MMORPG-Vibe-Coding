using System;
using System.Collections.Generic;
using UnityEngine;
using System.Collections;
using EasternFantasy.Player;
using EasternFantasy.Skill;
using EasternFantasy.Inventory;
using EasternFantasy.Advancement;


namespace EasternFantasy.Player
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(PlayerMovement2D))]
    public sealed partial class PlayerEntity : Entity
    {
        [Header("Combat State")]
        [SerializeField, Min(.01f)] private float combatTimeout = 10f;
        private readonly PlayerCombatState combatState = new PlayerCombatState();

        [Header("Class Growth")]
        [SerializeField] private PlayerStatGrowthTable statGrowth;

        [Header("Maximum Stats")]
        [SerializeField, Min(1f)] private float maximumHealth = 100f;
        [SerializeField, Min(0f)] private float maximumMana = 100f;
        [SerializeField, Min(0f)] private float maximumMental = 100f;

        [Header("Base Stats")]
        [SerializeField, Min(0f)] private float baseAttackPower = 10f;
        [SerializeField, Min(0f)] private float baseDefensePower = 5f;
        [SerializeField, Range(0f, 100f)] private float baseDamageReduction;
        [SerializeField, Range(0f, 1f)] private float lifeStealRate;
        [SerializeField, Range(0f, 1f)] private float criticalChance = 0.05f;
        [SerializeField, Min(1f)] private float criticalDamageMultiplier = 1.5f;
        [SerializeField, Min(0f)] private float baseSpeed = 6f;
        [SerializeField] private float invincibleDuration = 1.0f; // 무적 시간 (초)
        [SerializeField, Min(0f)] private float knockbackPower = 8f;
        [SerializeField, Min(0f)] private float horizontalKnockbackPower = 8f;
        [SerializeField, Min(0f)] private float verticalKnockbackPower = 4f;
        private SpriteRenderer[] spriteRenderers;
        private readonly HashSet<EnemyController> pendingSpawnContacts = new HashSet<EnemyController>();

        private PlayerMovement2D playerController;
        private SwordswomanDrawingAttack drawingAttack;
        private MonkSkillCaster monkSkillCaster;
        private PlayerProgression playerProgression;
        private PlayerSkillSystem playerSkillSystem;
        private PlayerInventory playerInventory;
        private PlayerAdvancementSystem advancementSystem;
        private float healthLevelBonus;
        private float manaLevelBonus;
        private float attackLevelBonus;
        private float defenseLevelBonus;
        private float healthSkillBonus;
        private float manaSkillBonus;
        private float speedSkillBonus;
        private float healthSetBonus;
        private float manaSetBonus;
        private float activeDamageReduction;
        private Coroutine damageReductionRoutine;
        private ItemDefinition attackPotion;
        private float attackPotionRemaining;
        private ItemDefinition reductionPotion;
        private float reductionPotionRemaining;

        

        public bool isInvincible, isKnockback = false;
        public event Action<float> Damaged;
        public event Action<float> DamageReduced;
        public event Action Died;
        public event Action StatsChanged;
        public event Action<EnemyController> AttackTargetHit;
        public EnemyController LastAttackTarget { get; private set; }

        public void NotifyAttackTarget(EnemyController enemy)
        {
            if (IsDead || enemy == null || !enemy.isActiveAndEnabled || enemy.HP <= 0f) return;
            RegisterCombat();
            LastAttackTarget = enemy;
            AttackTargetHit?.Invoke(enemy);
        }
        public bool IsInCombat
        {
            get
            {
                var energy = Energy;
                return !IsDead && combatState.IsActive(Time.time, energy != null ? energy.CombatTimeout : combatTimeout);
            }
        }

        public void RegisterCombat()
        {
            if (IsDead) return;
            if (!IsInCombat) LastAttackTarget = null;
            combatState.Register(Time.time);
        }

        public void EndCombat()
        {
            combatState.Clear();
            LastAttackTarget = null;
        }

        private int playerLayer, EnemyLayer;

        public override float maxHP => maximumHealth + healthLevelBonus + healthSkillBonus + healthSetBonus;
        public override float maxMP => maximumMana + manaLevelBonus + manaSkillBonus + manaSetBonus;
        public override float maxMental => maximumMental;
        public float Defense => ApplySetStat(EquipmentSetStat.Defense, baseDefensePower + defenseLevelBonus +
            (playerInventory != null ? playerInventory.EquippedDefenseBonus : 0f) +
            (advancementSystem != null ? advancementSystem.DefenseBonus : 0f));
        public float AttackPower => Attack_Power * (1f + (attackPotion != null ? attackPotion.UseAmount : 0f));
        public float DamageReduction => Mathf.Clamp(baseDamageReduction +
            (activeDamageReduction + (reductionPotion != null ? reductionPotion.UseAmount : 0f)
                + (playerInventory != null ? playerInventory.EquippedDamageReduction : 0f)) * 100f, 0f, 100f);
        public float LifeStealRate => Mathf.Clamp01(lifeStealRate
            + (playerInventory != null ? playerInventory.EquippedLifeStealRate : 0f));
        public float CriticalChance => criticalChance;
        public float CriticalDamageMultiplier => criticalDamageMultiplier;
        public string ClassName => statGrowth != null ? statGrowth.ClassName : "DOSA";
        public string ResourceName => statGrowth != null ? statGrowth.ResourceName : "MP";
        public bool IsDead => HP <= 0f;
        public bool HasCastSuperArmor => !IsDead
            && ((drawingAttack != null && drawingAttack.IsActive)
                || (monkSkillCaster != null && monkSkillCaster.IsCastingEnergyWave));
        public bool IsCrowdControlImmune => playerController != null && playerController.IsDashing;
        public bool IsDamageImmune => isInvincible || IsCrowdControlImmune;
        public bool AdminInvulnerability { get; internal set; }
        public bool AdminOnePunchEnabled { get; internal set; }
        public bool HasInfiniteMana { get; internal set; }
        // Attackers use accepted hits, rather than HP loss, to apply reactions.
        public uint HitReactionVersion { get; private set; }
        public float ActiveDamageReduction => activeDamageReduction;
        public MonkEnergy Energy => GetComponent<MonkEnergy>();

        public void ConfigureClass(PlayerStatGrowthTable growthTable)
        {
            if (growthTable != null)
                statGrowth = growthTable;
        }

        private void Awake()
        {
            Setup();
            Attack_Power = baseAttackPower;
            Speed = baseSpeed;
            EnemyLayer = LayerMask.NameToLayer("Enemy");
            playerLayer = LayerMask.NameToLayer("Player");
            playerController =   GetComponent<PlayerMovement2D>();
            drawingAttack = GetComponent<SwordswomanDrawingAttack>();
            monkSkillCaster = GetComponent<MonkSkillCaster>();
            spriteRenderers = GetComponentsInChildren<SpriteRenderer>(true);
        }

        private void Start()
        {
            playerProgression = GetComponent<PlayerProgression>();
            playerSkillSystem = GetComponent<PlayerSkillSystem>();
            playerInventory = GetComponent<PlayerInventory>();
            advancementSystem = GetComponent<PlayerAdvancementSystem>();
            if (playerProgression != null)
            {
                playerProgression.LevelChanged += ApplyLevelStats;
            }

            if (playerSkillSystem != null)
                playerSkillSystem.SkillsChanged += ApplySkillStats;
            if (playerInventory != null)
                playerInventory.InventoryChanged += RecalculateStats;
            if (advancementSystem != null)
                advancementSystem.Advanced += RecalculateStats;

            RecalculateStats();
        }

        private void ApplyLevelStats(int level)
        {
            RecalculateStats();
        }

        private void ApplySkillStats()
        {
            RecalculateStats();
        }

        private void RecalculateStats()
        {
            float previousMaxHealth = maxHP;
            float previousMaxMana = maxMP;
            int level = playerProgression != null ? playerProgression.CurrentLevel : 1;

            healthLevelBonus = statGrowth != null ? statGrowth.GetHealthBonus(level) : 0f;
            manaLevelBonus = statGrowth != null ? statGrowth.GetResourceBonus(level) : 0f;
            attackLevelBonus = statGrowth != null ? statGrowth.GetAttackBonus(level) : 0f;
            defenseLevelBonus = statGrowth != null ? statGrowth.GetDefenseBonus(level) : 0f;
            healthSkillBonus = playerSkillSystem != null
                ? playerSkillSystem.GetEffectTotal(SkillEffectType.MaximumHealth)
                : 0f;
            manaSkillBonus = playerSkillSystem != null
                ? playerSkillSystem.GetEffectTotal(SkillEffectType.MaximumMana)
                : 0f;
            speedSkillBonus = playerSkillSystem != null
                ? playerSkillSystem.GetEffectTotal(SkillEffectType.MoveSpeed)
                : 0f;

            float equipmentAttackBonus = playerInventory != null
                ? playerInventory.EquippedAttackBonus
                : 0f;
            float advancementAttackBonus = advancementSystem != null
                ? advancementSystem.AttackBonus
                : 0f;
            float titleAttackBonusRate = playerInventory?.GetEquipped(EquipmentSlot.Title)?.TitleAttackBonusRate ?? 0f;
            Attack_Power = ApplySetStat(EquipmentSetStat.Attack, baseAttackPower + attackLevelBonus + equipmentAttackBonus
                + advancementAttackBonus) * (1f + titleAttackBonusRate);
            Speed = ApplySetStat(EquipmentSetStat.MoveSpeed, baseSpeed + speedSkillBonus);
            float healthWithoutSet = maximumHealth + healthLevelBonus + healthSkillBonus;
            float manaWithoutSet = maximumMana + manaLevelBonus + manaSkillBonus;
            healthSetBonus = ApplySetStat(EquipmentSetStat.MaximumHealth, healthWithoutSet) - healthWithoutSet;
            manaSetBonus = ApplySetStat(EquipmentSetStat.MaximumMana, manaWithoutSet) - manaWithoutSet;

            // Keep the current resource and grant only the newly gained capacity.
            HP += Mathf.Max(0f, maxHP - previousMaxHealth);
            MP += Mathf.Max(0f, maxMP - previousMaxMana);
            StatsChanged?.Invoke();
        }

        private float ApplySetStat(EquipmentSetStat stat, float value) =>
            playerInventory != null ? playerInventory.ApplySetBonuses(stat, value) : value;

        public float RollAttackDamage(out bool isCritical)
        {
            isCritical = UnityEngine.Random.value < criticalChance;
            return AttackPower * (isCritical ? criticalDamageMultiplier : 1f);
        }

        internal bool TryApplyPotionBuff(ItemDefinition potion)
        {
            if (IsDead || potion == null || potion.UseAmount <= 0f || potion.BuffDuration <= 0f) return false;

            switch (potion.ConsumableEffect)
            {
                case ConsumableEffect.IncreaseAttackPower:
                    attackPotion = potion;
                    attackPotionRemaining = potion.BuffDuration;
                    break;
                case ConsumableEffect.IncreaseDamageReduction:
                    reductionPotion = potion;
                    reductionPotionRemaining = potion.BuffDuration;
                    break;
                default:
                    return false;
            }
            StatsChanged?.Invoke();
            return true;
        }

        public ItemDefinition GetActivePotionBuff(ConsumableEffect effect, out float remaining)
        {
            switch (effect)
            {
                case ConsumableEffect.IncreaseAttackPower:
                    remaining = attackPotionRemaining;
                    return attackPotion;
                case ConsumableEffect.IncreaseDamageReduction:
                    remaining = reductionPotionRemaining;
                    return reductionPotion;
                default:
                    remaining = 0f;
                    return null;
            }
        }

        private void Update() => AdvancePotionBuffs(Time.deltaTime);

        private void AdvancePotionBuffs(float deltaTime)
        {
            bool attackExpired = AdvancePotionTimer(ref attackPotionRemaining, deltaTime);
            bool reductionExpired = AdvancePotionTimer(ref reductionPotionRemaining, deltaTime);
            if (attackExpired) attackPotion = null;
            if (reductionExpired) reductionPotion = null;
            if (attackExpired || reductionExpired) StatsChanged?.Invoke();
        }

        private static bool AdvancePotionTimer(ref float remaining, float deltaTime)
        {
            if (remaining <= 0f) return false;
            remaining = Mathf.Max(0f, remaining - deltaTime);
            return remaining == 0f;
        }

        public void ApplyLifeSteal(float dealtDamage)
        {
            float rate = LifeStealRate;
            if (dealtDamage > 0f && rate > 0f && !IsDead)
                HP += dealtDamage * rate;
        }

        public bool RestoreHealth(float amount)
        {
            if (amount <= 0f || IsDead || HP >= maxHP)
                return false;

            HP += amount;
            StatsChanged?.Invoke();
            return true;
        }

        public bool RestoreMana(float amount)
        {
            if (amount <= 0f || MP >= maxMP)
                return false;

            MP += amount;
            StatsChanged?.Invoke();
            return true;
        }

        public bool TrySpendMana(float amount)
        {
            if (amount < 0f || (!HasInfiniteMana && MP < amount))
                return false;

            if (HasInfiniteMana)
            {
                RestoreMana(maxMP);
                return true;
            }

            MP -= amount;
            StatsChanged?.Invoke();
            return true;
        }

        public override void TakeDamage(float damage)
        {
            if (IsDead || IsDamageImmune || damage <= 0f)
                return;
            MonkEnergy monkEnergy = Energy;
            if (monkEnergy != null && monkEnergy.TryParry())
                return;
            if (AdminInvulnerability)
            {
                RegisterAcceptedHit();
                return;
            }

            float defendedDamage = damage
                * (100f / (100f + Mathf.Max(0f, Defense)));
            ApplyIncomingDamage(Mathf.Max(1f, defendedDamage));
        }

        // Boss attacks based on maximum health bypass armor and still use percentage mitigation.
        public void TakeMaxHealthDamage(float fraction)
        {
            if (IsDead || IsDamageImmune || fraction <= 0f) return;
            MonkEnergy monkEnergy = Energy;
            if (monkEnergy != null && monkEnergy.TryParry()) return;
            if (AdminInvulnerability) { RegisterAcceptedHit(); return; }
            ApplyIncomingDamage(maxHP * Mathf.Clamp01(fraction));
        }

        private void ApplyIncomingDamage(float damage)
        {
            float reduction = DamageReduction / 100f;
            float appliedDamage = Mathf.Min(damage * (1f - reduction), HP);
            HP -= appliedDamage;
            if (reduction > 0f) DamageReduced?.Invoke(damage * reduction);
            if (appliedDamage > 0f) NotifyResolvedDamage(appliedDamage);
            else RegisterAcceptedHit();
        }

        private void NotifyResolvedDamage(float appliedDamage)
        {
            RegisterAcceptedHit();
            Damaged?.Invoke(appliedDamage);

            if (IsDead)
            {
                ClearPotionBuffs();
                EndCombat();
                Died?.Invoke();
            }
        }

        private void RegisterAcceptedHit()
        {
            unchecked { HitReactionVersion++; }
            RegisterCombat();
        }

        public void Revive()
        {
            if (playerController != null) playerController.EndDash();
            HP = maxHP;
            MP = maxMP;
            if (Energy != null)
                Energy.ResetEnergy();
            isInvincible = false;
            isKnockback = false;
            ClearPotionBuffs();
            activeDamageReduction = 0f;
            if (damageReductionRoutine != null)
            {
                StopCoroutine(damageReductionRoutine);
                damageReductionRoutine = null;
            }
            SetVisualAlpha(1f);
            StatsChanged?.Invoke();
        }

        public void KillForTesting()
        {
            if (IsDead)
                return;

            HP = 0f;
            ClearPotionBuffs();
            StatsChanged?.Invoke();
            Died?.Invoke();
        }

        private void ClearPotionBuffs()
        {
            attackPotion = null;
            attackPotionRemaining = 0f;
            reductionPotion = null;
            reductionPotionRemaining = 0f;
        }

        public void ActivateDamageReduction(float reductionRate, float duration)
        {
            if (damageReductionRoutine != null)
                StopCoroutine(damageReductionRoutine);
            damageReductionRoutine = StartCoroutine(DamageReductionRoutine(reductionRate, duration));
        }

        private IEnumerator DamageReductionRoutine(float reductionRate, float duration)
        {
            activeDamageReduction = Mathf.Clamp01(reductionRate);
            StatsChanged?.Invoke();
            yield return new WaitForSeconds(Mathf.Max(0f, duration));
            activeDamageReduction = 0f;
            damageReductionRoutine = null;
            StatsChanged?.Invoke();
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            var enemy = collision.collider.GetComponentInParent<EnemyController>();
            if (enemy != null && enemy.IsSpawnContactProtected) pendingSpawnContacts.Add(enemy);
            HandleMonsterContact(collision.collider);
        }
        private void OnCollisionStay2D(Collision2D collision)
        {
            var enemy = collision.collider.GetComponentInParent<EnemyController>();
            if (enemy == null || !pendingSpawnContacts.Contains(enemy) || enemy.IsSpawnContactProtected) return;
            pendingSpawnContacts.Remove(enemy);
            HandleMonsterContact(collision.collider);
        }
        private void OnCollisionExit2D(Collision2D collision)
        {
            var enemy = collision.collider.GetComponentInParent<EnemyController>();
            if (enemy != null) pendingSpawnContacts.Remove(enemy);
        }

        private void HandleMonsterContact(Collider2D collider)
        {
            if (IsDead || IsDamageImmune || collider == null) return;
            EnemyController enemy = collider.GetComponentInParent<EnemyController>();
            if (enemy == null || !enemy.CanDealContactDamage || enemy.ContactDamage <= 0f) return;
            uint previousHit = HitReactionVersion;
            TakeDamage(enemy.ContactDamage);
            if (!IsDead && HitReactionVersion != previousHit)
            {
                float direction = transform.position.x > enemy.transform.position.x ? 1f : -1f;
                ApplyKnockback(direction);
            }
        }

        public void ApplyKnockback(float direction)
        {
            if (IsDead || IsCrowdControlImmune) return;
            // Burst casts resist hit interruption; damage and normal post-hit invincibility still apply.
            if (HasCastSuperArmor)
            {
                StartCoroutine(InvincibleCoroutine());
                return;
            }
            StartCoroutine(KnockBackTRoutine()); // 이동 제어권 강탈
            playerController.body.linearVelocity = Vector2.zero;
            Vector2 knockbackForce = new Vector2(direction * horizontalKnockbackPower, verticalKnockbackPower);
            playerController.body.AddForce(knockbackForce, ForceMode2D.Impulse);
            StartCoroutine(InvincibleCoroutine());
        }
        private IEnumerator InvincibleCoroutine()
        {
            isInvincible = true;
            Physics2D.IgnoreLayerCollision(EnemyLayer, playerLayer, true);
            SetVisualAlpha(0.5f);
            yield return new WaitForSeconds(invincibleDuration);
            if (!IsDead)
            {
                Physics2D.IgnoreLayerCollision(EnemyLayer, playerLayer, false);
                SetVisualAlpha(1.0f);
            }
            isInvincible = false;
        }
        public void ClearHitTransparency()
        {
            SetVisualAlpha(1f);
        }

        private void SetVisualAlpha(float alpha)
        {
            foreach (SpriteRenderer renderer in spriteRenderers)
            {
                Color color = renderer.color;
                color.a = alpha;
                renderer.color = color;
            }
        }

        private IEnumerator KnockBackTRoutine()
        {
            isKnockback = true;
            yield return new WaitForSeconds(0.5f);
            isKnockback = false;
        }

        private void OnDestroy()
        {
            if (playerProgression != null)
                playerProgression.LevelChanged -= ApplyLevelStats;
            if (playerSkillSystem != null)
                playerSkillSystem.SkillsChanged -= ApplySkillStats;
            if (playerInventory != null)
                playerInventory.InventoryChanged -= RecalculateStats;
            if (advancementSystem != null)
                advancementSystem.Advanced -= RecalculateStats;
        }
    }
}
