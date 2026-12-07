using UnityEngine;

namespace EasternFantasy.Player
{
    [RequireComponent(typeof(SpriteRenderer), typeof(Collider2D), typeof(Rigidbody2D))]
    public sealed class PlayerProjectile : MonoBehaviour
    {
        [SerializeField] private GameObject explosionPrefab;
        [SerializeField, Min(0f)] private float explosionLifetime = 0.25f;
        [SerializeField] private AudioClip hitSound;
        [SerializeField, Range(0f, 1f)] private float hitSoundVolume = .25f;
        private Vector2 direction;
        private Vector2 startPosition;
        private float speed;
        private float maximumTravelDistance;
        private float damage;
        private bool isCritical;
        private Entity owner;
        private Rigidbody2D body;
        private bool launched;
        

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
        }

        public void Launch(
            Vector2 launchDirection,
            float launchSpeed,
            float travelDistance,
            float attackDamage,
            Entity attackOwner,
            bool critical = false)
        {
            direction = launchDirection.normalized;
            speed = Mathf.Max(0f, launchSpeed);
            maximumTravelDistance = Mathf.Max(0f, travelDistance);
            damage = Mathf.Max(0f, attackDamage);
            isCritical = critical;
            owner = attackOwner;
            if (!PlayerCombatEffect.Track(gameObject, owner as PlayerEntity)) return;
            startPosition = body.position;
            launched = true;

            GetComponent<SpriteRenderer>().flipX = direction.x < 0f;
        }

        private void FixedUpdate()
        {
            if (!launched)
                return;

            if (owner != null && SanctuaryZone.Contains(owner.transform))
            {
                launched = false;
                Destroy(gameObject);
                return;
            }

            float travelledDistance = Vector2.Distance(startPosition, body.position);
            float remainingDistance = maximumTravelDistance - travelledDistance;
            float stepDistance = speed * Time.fixedDeltaTime;

            Vector2 next = body.position + direction * Mathf.Min(stepDistance, Mathf.Max(0f, remainingDistance));
            if (SanctuaryBarrier.TryBlock(gameObject.scene, body.position, next, out Vector2 blockedAt))
            {
                body.position = blockedAt;
                launched = false;
                Destroy(gameObject);
                return;
            }

            if (remainingDistance <= stepDistance)
            {
                body.position = startPosition + direction * maximumTravelDistance;
                launched = false;
                Destroy(gameObject);
                return;
            }

            body.MovePosition(body.position + direction * stepDistance);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!launched || (owner != null && SanctuaryZone.Contains(owner.transform)))
                return;

            Entity hitEntity = other.GetComponentInParent<Entity>();
            if (hitEntity == null || hitEntity == owner)
                return;

            float healthBeforeHit = hitEntity.HP;
            if (hitEntity is EnemyController targetEnemy)
            {
                if (owner is PlayerEntity attackingPlayer) attackingPlayer.NotifyAttackTarget(targetEnemy);
                targetEnemy.TakeDamage(damage, isCritical, true, hitSound, hitSoundVolume);
            }
            else
                hitEntity.TakeDamage(damage);
            if (hitEntity is EnemyController enemy && enemy.HP > 0f)
                enemy.ApplyKnockback(Mathf.Sign(direction.x));
            float dealtDamage = Mathf.Max(0f, healthBeforeHit - hitEntity.HP);
            if (owner is PlayerEntity playerOwner)
                playerOwner.ApplyLifeSteal(dealtDamage);
            launched = false;

            if (explosionPrefab != null)
            {
                GameObject explosion = Instantiate(
                    explosionPrefab,
                    transform.position,
                    Quaternion.identity
                );
                PlayerCombatEffect.Track(explosion, owner as PlayerEntity);
                Destroy(explosion, explosionLifetime);
            }

            Destroy(gameObject);
        }
    }
}
