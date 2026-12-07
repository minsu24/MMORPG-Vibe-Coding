using System.Collections;
using System.Collections.Generic;
using EasternFantasy.Player;
using UnityEngine;

namespace EasternFantasy.Skill
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(PlayerEntity), typeof(PlayerMovement2D), typeof(PlayerIdleAnimation))]
    [RequireComponent(typeof(PlayerSkillSystem))]
    public sealed class SwordswomanSkillCaster : MonoBehaviour, IPlayerSkillCaster, IPlayerEvasionSkillCaster, ISkillCooldownReset
    {
        [SerializeField] private SkillDefinition dashSkill;
        [SerializeField] private SkillDefinition doubleSlashSkill;
        [SerializeField] private SkillDefinition drawingSkill;
        [Header("Dash")]
        [SerializeField, Min(0.01f), Tooltip("Distance travelled in world units, unless blocked by terrain.")]
        private float dashDistance = 4f;
        [SerializeField, Min(0.01f)] private float dashDuration = 0.25f;
        [SerializeField] private AudioClip dashSound;
        [SerializeField, Range(0f, 1f)] private float dashSoundVolume = .5f;
        [Header("Dash Slash")]
        [SerializeField, Min(0.01f)] private float slashDashDistance = 3.2f;
        [SerializeField, Min(0.01f)] private float slashDashDuration = .2f;
        [SerializeField] private Vector2 doubleSlashOffset = new Vector2(.85f, .15f);
        [SerializeField] private Vector2 doubleSlashSize = new Vector2(2.15f, 1.8f);
        [SerializeField] private LayerMask enemyLayers;
        [Header("Dash Slash Audio")]
        [SerializeField] private AudioClip firstSlashSound, doubleSlashHitSound;
        [SerializeField, Range(0f, 1f)] private float slashSoundVolume = .45f;
        [SerializeField, Range(0f, 1f)] private float doubleSlashHitVolume = .4f;

        private PlayerEntity entity;
        private PlayerMovement2D movement;
        private PlayerIdleAnimation animationController;
        private PlayerSkillSystem skills;
        private SwordswomanDrawingAttack drawingAttack;
        private Coroutine dashRoutine;
        private AudioSource dashAudio;
        private AudioSource slashAudio;
        private Coroutine slashRoutine;
        private bool slashActive;
        private float doubleSlashDamageMultiplier;
        private float slashDamage;
        private bool slashCritical;
        private float slashDirection;
        private int lastSweep;
        private bool slashDashStarted;
        private Vector2 lastSweepPosition;
        private Vector3 lastAfterimagePosition;
        private SpriteRenderer characterRenderer;
        private Sprite afterimageSprite;
        private readonly List<(SpriteRenderer Renderer, float ExpiresAt)> afterimages = new();
        private const float AfterimageLifetime = .18f;
        private const float AfterimageSpacing = .55f;
        private static readonly Color AfterimageTint = new(1f, .43f, .53f, .46f);
        private Collider2D[] hitBuffer = new Collider2D[16];
        private readonly HashSet<EnemyController> hitEnemies = new HashSet<EnemyController>();
        private readonly Dictionary<SkillDefinition, float> cooldownEnds = new Dictionary<SkillDefinition, float>();
        public void ResetSkillCooldowns() => cooldownEnds.Clear();
        private SkillResourcePayment.Payment slashPayment;
        public bool IsEvasionSkill(SkillDefinition skill) => skill != null && skill == dashSkill;

        private void Awake()
        {
            entity = GetComponent<PlayerEntity>();
            movement = GetComponent<PlayerMovement2D>();
            animationController = GetComponent<PlayerIdleAnimation>();
            skills = GetComponent<PlayerSkillSystem>();
            drawingAttack = GetComponent<SwordswomanDrawingAttack>();
            var animator = GetComponentInChildren<Animator>();
            characterRenderer = animator != null ? animator.GetComponent<SpriteRenderer>() : null;
            if (enemyLayers.value == 0)
            {
                int layer = LayerMask.NameToLayer("Enemy");
                if (layer >= 0) enemyLayers = 1 << layer;
            }
        }

        public bool TryCast(SkillDefinition skill)
        {
            if (IsEvasionSkill(skill)) return TryDash();
            if (!isActiveAndEnabled || !animationController.CanPerformCombatAction
                || skill == null || (skill != doubleSlashSkill && skill != drawingSkill)
                || skill.ActivationType != SkillActivationType.Active
                || entity.IsDead || entity.isKnockback || Time.timeScale <= 0f
                || dashRoutine != null || slashActive || (drawingAttack != null && drawingAttack.IsActive)
                || movement.IsMovementLocked || movement.IsDashing
                || skills.GetSkillLevel(skill) <= 0 || GetCooldownRemaining(skill) > 0f
                || !SkillResourcePayment.CanAfford(entity, skill))
                return false;

            if (skill == doubleSlashSkill)
            {
                if (!movement.CanDash
                    || !animationController.TryRequestSkillAnimation("SwordDoubleSlash", stopGroundedMovement: true))
                    return false;
                if (!SkillResourcePayment.TrySpend(entity, skill, out slashPayment))
                {
                    animationController.FinishSkillAnimation();
                    return false;
                }
                doubleSlashDamageMultiplier = skill.GetDamageMultiplier(skills.GetSkillLevel(skill));
                slashActive = true;
                lastSweep = 0;
                slashDashStarted = false;
                afterimageSprite = null;
                hitEnemies.Clear();
                slashDirection = animationController.FacingDirectionX < 0f ? -1f : 1f;
                lastSweepPosition = movement.body.position;
                slashRoutine = StartCoroutine(WaitForDashSlash());
            }
            else if (drawingAttack == null || !drawingAttack.TryStart(skill))
            {
                return false;
            }
            cooldownEnds[skill] = Time.time + skills.GetCooldownSeconds(skill);
            return true;
        }

        private bool TryDash()
        {
            bool drawing = drawingAttack != null && drawingAttack.IsActive;
            bool refundSlash = slashActive && !slashDashStarted && lastSweep == 0;
            var refund = drawing ? drawingAttack.DashRefund : refundSlash ? slashPayment : default;
            if (!isActiveAndEnabled || Time.timeScale <= 0f || animationController == null
                || !animationController.CanPerformEvasionAction || !animationController.HasSkillAnimation("SwordDash")
                || movement == null || !movement.CanDashAfterSkillCancel || dashRoutine != null
                || (movement.IsMovementLocked && !drawing) || (movement.IsDashing && !slashActive)
                || skills == null || skills.GetSkillLevel(dashSkill) <= 0 || GetCooldownRemaining(dashSkill) > 0f
                || !SkillResourcePayment.CanAfford(entity, dashSkill, refund)) return false;

            if (drawing && drawingAttack.CancelForDash()) cooldownEnds.Remove(drawingSkill);
            if (slashActive)
            {
                if (refundSlash) { slashPayment.Refund(entity); cooldownEnds.Remove(doubleSlashSkill); }
                if (slashRoutine != null) StopCoroutine(slashRoutine);
                FinishDashSlash();
                hitEnemies.Clear();
            }
            animationController.FinishSkillAnimation();
            if (!animationController.TryRequestSkillAnimation("SwordDash", dashDuration)) return false;
            if (!movement.BeginDash(animationController.FacingDirectionX, dashDistance, dashDuration))
            { animationController.FinishSkillAnimation(); return false; }
            if (!SkillResourcePayment.TrySpend(entity, dashSkill))
            { movement.EndDash(); animationController.FinishSkillAnimation(); return false; }
            PlayDashSound();
            cooldownEnds[dashSkill] = Time.time + skills.GetCooldownSeconds(dashSkill);
            dashRoutine = StartCoroutine(WaitForDash());
            return true;
        }

        public float GetCooldownRemaining(SkillDefinition skill)
        {
            return skill != null && cooldownEnds.TryGetValue(skill, out float end)
                ? Mathf.Max(0f, end - Time.time) : 0f;
        }

        private void PlayDashSound()
        {
            if (dashSound == null) return;
            if (dashAudio == null)
            {
                var audioObject = new GameObject("Swordswoman Dash Audio");
                audioObject.transform.SetParent(transform, false);
                dashAudio = audioObject.AddComponent<AudioSource>();
                dashAudio.playOnAwake = false;
                dashAudio.loop = false;
                dashAudio.spatialBlend = 0f;
            }
            dashAudio.PlayOneShot(dashSound, dashSoundVolume);
        }

        public void OnDashSlashStart()
        {
            if (!slashActive || slashDashStarted || entity.IsDead || entity.isKnockback) return;
            slashDashStarted = true;
            lastSweepPosition = movement.body.position;
            lastAfterimagePosition = transform.position;
            if (characterRenderer != null) afterimageSprite = characterRenderer.sprite;
            movement.BeginDash(slashDirection, slashDashDistance, slashDashDuration);
        }

        public void OnDashSlashSweep(int phase)
        {
            if (SanctuaryZone.Contains(transform)) return;
            if (!slashActive || entity.IsDead || entity.isKnockback
                || phase != lastSweep + 1 || phase > 3) return;
            lastSweep = phase;
            if (phase == 1)
            {
                PlaySlashSound(firstSlashSound);
                slashDamage = entity.RollAttackDamage(out slashCritical) * doubleSlashDamageMultiplier;
            }

            Vector2 position = movement.body.position;
            Vector2 center = (lastSweepPosition + position) * .5f
                + new Vector2(doubleSlashOffset.x * slashDirection, doubleSlashOffset.y);
            Vector2 size = doubleSlashSize + new Vector2(Mathf.Abs(position.x - lastSweepPosition.x), 0f);
            lastSweepPosition = position;
            ContactFilter2D filter = new ContactFilter2D
            {
                useLayerMask = true, layerMask = enemyLayers, useTriggers = true
            };
            PhysicsScene2D physics = gameObject.scene.GetPhysicsScene2D();
            int count;
            while (true)
            {
                count = physics.OverlapBox(center, size, 0f, filter, hitBuffer);
                if (count < hitBuffer.Length) break;
                System.Array.Resize(ref hitBuffer, hitBuffer.Length * 2);
            }
            for (int i = 0; i < count; i++)
            {
                EnemyController enemy = hitBuffer[i] != null
                    ? hitBuffer[i].GetComponentInParent<EnemyController>() : null;
                if (enemy == null || enemy.HP <= 0f || !hitEnemies.Add(enemy)) continue;
                float before = enemy.HP;
                entity.NotifyAttackTarget(enemy);
                enemy.TakeDamage(slashDamage, slashCritical, true, doubleSlashHitSound, doubleSlashHitVolume);
                float dealt = Mathf.Max(0f, before - enemy.HP);
                if (dealt <= 0f) continue;
                entity.ApplyLifeSteal(dealt);
                if (enemy.HP > 0f) enemy.ApplyKnockback(slashDirection);
            }
        }

        private void LateUpdate()
        {
            for (int i = afterimages.Count - 1; i >= 0; i--)
            {
                var image = afterimages[i];
                float remaining = (image.ExpiresAt - Time.time) / AfterimageLifetime;
                if (remaining <= 0f)
                {
                    Destroy(image.Renderer.gameObject);
                    afterimages.RemoveAt(i);
                    continue;
                }
                Color tint = AfterimageTint;
                tint.a *= remaining;
                image.Renderer.color = tint;
            }

            // Sample the dash poses before the sword arc appears so the trail never repeats the swing.
            if (!slashActive || !movement.IsDashing || characterRenderer == null) return;
            if (lastSweep == 0) afterimageSprite = characterRenderer.sprite;
            if (afterimageSprite == null) return;
            Vector3 position = transform.position;
            while ((position.x - lastAfterimagePosition.x) * slashDirection >= AfterimageSpacing)
            {
                AddAfterimage(lastAfterimagePosition - position);
                lastAfterimagePosition.x += AfterimageSpacing * slashDirection;
            }
        }

        private void AddAfterimage(Vector3 offset)
        {
            var ghost = new GameObject("Dash Slash Afterimage", typeof(SpriteRenderer));
            if (!PlayerCombatEffect.Track(ghost, entity)) return;
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(ghost, gameObject.scene);
            var visual = characterRenderer.transform;
            ghost.transform.SetPositionAndRotation(visual.position + offset, visual.rotation);
            ghost.transform.localScale = visual.lossyScale;
            var renderer = ghost.GetComponent<SpriteRenderer>();
            renderer.sprite = afterimageSprite;
            renderer.sharedMaterial = characterRenderer.sharedMaterial;
            renderer.flipX = characterRenderer.flipX;
            renderer.flipY = characterRenderer.flipY;
            renderer.sortingLayerID = characterRenderer.sortingLayerID;
            renderer.sortingOrder = characterRenderer.sortingOrder - 1;
            renderer.color = AfterimageTint;
            afterimages.Add((renderer, Time.time + AfterimageLifetime));
        }

        private IEnumerator WaitForDash()
        {
            while (movement.IsDashing && !entity.IsDead) yield return null;
            movement.EndDash();
            animationController.FinishSkillAnimation();
            dashRoutine = null;
        }

        private void PlaySlashSound(AudioClip clip)
        {
            if (clip == null) return;
            if (slashAudio == null)
            {
                var root = new GameObject("Dash Slash Cast Audio");
                root.transform.SetParent(transform, false);
                slashAudio = root.AddComponent<AudioSource>();
                slashAudio.playOnAwake = false;
                slashAudio.loop = false;
                slashAudio.spatialBlend = 0f;
            }
            slashAudio.PlayOneShot(clip, slashSoundVolume);
        }

        private IEnumerator WaitForDashSlash()
        {
            yield return null;
            while (animationController.IsAttacking && !animationController.IsBasicAttackActive
                && !entity.IsDead && !entity.isKnockback)
                yield return null;
            FinishDashSlash();
        }

        private void FinishDashSlash()
        {
            slashPayment = default;
            slashActive = false;
            slashRoutine = null;
            if (slashDashStarted) movement.EndDash();
            if (!animationController.IsBasicAttackActive)
            {
                animationController.FinishSkillAnimation();
                if (!entity.IsDead) animationController.SetJumping(!movement.IsGrounded);
            }
        }

        private void OnDisable()
        {
            if (dashAudio != null) dashAudio.Stop();
            if (slashAudio != null) slashAudio.Stop();
            if (dashRoutine != null)
            {
                StopCoroutine(dashRoutine);
                dashRoutine = null;
                if (movement != null) movement.EndDash();
                if (animationController != null) animationController.FinishSkillAnimation();
            }
            if (slashRoutine != null) StopCoroutine(slashRoutine);
            if (slashActive) FinishDashSlash();
            foreach (var image in afterimages)
                if (image.Renderer != null) Destroy(image.Renderer.gameObject);
            afterimages.Clear();
            hitEnemies.Clear();
        }

        private void OnDrawGizmosSelected()
        {
            var animation = GetComponent<PlayerIdleAnimation>();
            float direction = animation != null && animation.FacingDirectionX < 0f ? -1f : 1f;
            Gizmos.color = new Color(1f, 0.25f, 0.3f, 0.8f);
            Gizmos.DrawWireCube(transform.position
                + new Vector3(doubleSlashOffset.x * direction, doubleSlashOffset.y), doubleSlashSize);
        }
    }
}
