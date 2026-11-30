using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace EasternFantasy.Player
{
    public sealed partial class PetCompanionActor
    {
        private const float WispVolleyRange = 8f;
        private const float WispFirstOrbTime = .30f;
        private const float WispOrbInterval = .10f;
        private const float WispReleaseTime = .72f;
        private const float WispCastDuration = 1.20f;
        private static readonly Vector2[] WispVolleyOffsets =
        {
            new Vector2(-.72f, .58f), new Vector2(.72f, .58f),
            new Vector2(-.72f, -.53f), new Vector2(.72f, -.53f)
        };
        private readonly WillOWispProjectile[] stagedWispOrbs = new WillOWispProjectile[WispVolleyOffsets.Length];
        private bool UsesWispVolley => companionId == "will-o-wisp" && rangedProjectile != null;

        private EnemyController[] FindWispTargets()
        {
            Vector2 origin = transform.position;
            return FindObjectsByType<EnemyController>(FindObjectsSortMode.None)
                .Where(enemy => IsLiving(enemy) && enemy.gameObject.scene == gameObject.scene
                    && (enemy is not MON_SkullMonk boss || boss.IsCombatReady))
                .Select(enemy => (Enemy: enemy, Distance: ((Vector2)RangedAimPoint(enemy) - origin).sqrMagnitude))
                .Where(candidate => candidate.Distance <= WispVolleyRange * WispVolleyRange)
                .OrderBy(candidate => candidate.Distance)
                .ThenBy(candidate => candidate.Enemy.GetInstanceID())
                .Take(WispVolleyOffsets.Length)
                .Select(candidate => candidate.Enemy)
                .ToArray();
        }

        private void AdvanceWispVolley()
        {
            float previousElapsed = skillElapsed;
            skillElapsed += Time.deltaTime;
            if (previousElapsed < WispReleaseTime)
            {
                for (int i = 0; i < stagedWispOrbs.Length; i++)
                {
                    float orbAge = skillElapsed - WispFirstOrbTime - i * WispOrbInterval;
                    if (orbAge < 0f) break;
                    if (stagedWispOrbs[i] == null)
                    {
                        var orb = Instantiate(rangedProjectile, transform.position + (Vector3)WispVolleyOffsets[i], Quaternion.identity);
                        SceneManager.MoveGameObjectToScene(orb.gameObject, gameObject.scene);
                        orb.StageCompanionVolleyOrb(visual);
                        stagedWispOrbs[i] = orb;
                    }
                    float pop = Mathf.SmoothStep(.22f, 1f, Mathf.Clamp01(orbAge / .09f));
                    stagedWispOrbs[i].transform.localScale = rangedProjectile.transform.localScale * pop;
                }

                if (skillElapsed >= WispReleaseTime) ReleaseWispVolley();
            }

            if (skillElapsed < WispCastDuration) return;
            skillPhase = SkillPhase.None;
            PlayAnimation("Companion_Idle");
        }

        private void ReleaseWispVolley()
        {
            var enemies = FindWispTargets();
            if (enemies.Length == 0)
            {
                ClearStagedWispOrbs();
                return;
            }

            EnemyAttackAudio.PlayAt(gameObject, "Audio/WispAttack", .45f);
            for (int i = 0; i < stagedWispOrbs.Length; i++)
            {
                EnemyController enemy = enemies[i % enemies.Length];
                var orb = stagedWispOrbs[i];
                orb.transform.localScale = rangedProjectile.transform.localScale;
                orb.LaunchAtEnemy(RangedAimPoint(enemy), skillDamage, visual, enemy, homeToTarget: true);
                stagedWispOrbs[i] = null;
            }
        }

        private void CancelWispVolley()
        {
            if (skillPhase != SkillPhase.WispVolley) return;
            ClearStagedWispOrbs();
            skillPhase = SkillPhase.None;
            animationState = null;
        }

        private void ClearStagedWispOrbs()
        {
            for (int i = 0; i < stagedWispOrbs.Length; i++)
            {
                if (stagedWispOrbs[i] != null) Destroy(stagedWispOrbs[i].gameObject);
                stagedWispOrbs[i] = null;
            }
        }
    }
}

