using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using EasternFantasy.Player;
using EasternFantasy.Saving;
using EasternFantasy.Skill;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace EasternFantasy.Editor
{
    public static class SkillDashCancelValidation
    {
        private const string Report = "Artifacts/SkillDashCancel/Validation.txt";
        private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
        private static GameObject holder;
        private static Scene previous, fixture;
        private static int checks;
        private static bool background;
        private static T Get<T>(object owner, string field) => (T)owner.GetType().GetField(field, Hidden).GetValue(owner);
        private static void Set(object owner, string field, object value) => owner.GetType().GetField(field, Hidden).SetValue(owner, value);
        private static void Check(bool passed, string message)
        {
            File.AppendAllText(Report, (passed ? "PASS " : "FAIL ") + message + "\n");
            if (!passed) throw new InvalidOperationException(message);
            checks++;
        }
        public static string Run()
        {
            if (!Application.isPlaying) throw new InvalidOperationException("Play Mode required");
            Directory.CreateDirectory("Artifacts/SkillDashCancel");
            File.WriteAllText(Report, "Real player prefab dash-cancellation regression\n");
            checks = 0; background = Application.runInBackground; Application.runInBackground = true;
            SaveGameService.BeginAdminSession();
            SaveGameService.Instance.StartCoroutine(Guard());
            return "Started dash cancellation validation";
        }
        private static IEnumerator Guard()
        {
            previous = SceneManager.GetActiveScene();
            fixture = SceneManager.CreateScene("SkillDashCancel_Validation");
            SceneManager.SetActiveScene(fixture);
            var iterator = Validate();
            try
            {
                while (true)
                {
                    bool next;
                    try { next = iterator.MoveNext(); }
                    catch (Exception exception) { File.AppendAllText(Report, "ERROR " + exception + "\n"); yield break; }
                    if (!next) break;
                    yield return iterator.Current;
                }
                File.AppendAllText(Report, "COMPLETE " + checks + " checks passed\n");
            }
            finally
            {
                DestroyFixture();
                SceneManager.SetActiveScene(previous);
                SceneManager.UnloadSceneAsync(fixture);
                Application.runInBackground = background;
            }
        }
        private static PlayerEntity Spawn(string prefab)
        {
            DestroyFixture();
            holder = new GameObject("Dash cancel fixtures"); holder.SetActive(false);
            var actor = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/_Project/Prefabs/Player/" + prefab + ".prefab"), holder.transform);
            UnityEngine.Object.DestroyImmediate(actor.GetComponent<PlayerClassRuntime>());
            foreach (var script in actor.GetComponents<MonoBehaviour>())
                if (!(script is PlayerEntity || script is PlayerMovement2D || script is PlayerIdleAnimation
                    || script is PlayerInputReader || script is PlayerProgression || script is PlayerSkillSystem
                    || script is EasternFantasy.Inventory.PlayerInventory || script is MonkEnergy
                    || script is MonkSkillCaster || script is SwordswomanSkillCaster
                    || script is SwordswomanDrawingAttack || script is PlayerActiveSkillCaster
                    || script is PlayerProjectileShooter)) script.enabled = false;
            actor.transform.position = new Vector3(10000, 30, 0);
            actor.SetActive(false);
            actor.transform.SetParent(null, true);
            UnityEngine.Object.DestroyImmediate(holder);
            holder = actor;
            actor.SetActive(true);
            var entity = actor.GetComponent<PlayerEntity>();
            var input = actor.GetComponent<PlayerInputReader>(); Set(input, "hasFocus", true);
            var body = actor.GetComponent<Rigidbody2D>();
            body.constraints = RigidbodyConstraints2D.FreezePositionY | RigidbodyConstraints2D.FreezeRotation;
            entity.isInvincible = false;
            return entity;
        }
        private static void DestroyFixture()
        {
            if (holder == null) return;
            var entity = holder.GetComponent<PlayerEntity>();
            if (entity != null) entity.HP = 0;
            UnityEngine.Object.DestroyImmediate(holder);
            holder = null;
        }
        private static SkillDefinition Learn(PlayerEntity actor, object caster, string name)
        {
            var skill = Get<SkillDefinition>(caster, name);
            Get<Dictionary<SkillDefinition, int>>(actor.GetComponent<PlayerSkillSystem>(), "skillLevels")[skill] = 1;
            return skill;
        }
        private static void Ready(object caster) => Get<Dictionary<SkillDefinition, float>>(caster, "cooldownEnds").Clear();
        private static IEnumerator DashEnds(PlayerEntity actor)
        {
            var movement = actor.GetComponent<PlayerMovement2D>();
            float limit = Time.realtimeSinceStartup + 2f;
            while (movement.IsDashing && Time.realtimeSinceStartup < limit) yield return null;
            yield return null;
            Check(!movement.IsDashing && !movement.IsMovementLocked && !actor.GetComponent<PlayerIdleAnimation>().IsAttacking,
                "Dash completion restores movement and animation state");
        }
        private static IEnumerator Validate()
        {
            var actor = Spawn("MonkPlayer"); yield return null;
            var skills = actor.GetComponent<PlayerSkillSystem>(); var monk = actor.GetComponent<MonkSkillCaster>();
            var wave = Learn(actor, monk, "energyWaveSkill"); var dash = Learn(actor, monk, "dashSkill");
            var punch = Learn(actor, monk, "straightPunchSkill"); var movement = actor.GetComponent<PlayerMovement2D>();
            var energy = actor.GetComponent<MonkEnergy>(); energy.Gain(energy.Maximum);
            Check(skills.TryCast(wave) && movement.IsMovementLocked, "Wave starts with real movement lock");
            Check(skills.TryCast(dash), "Public skill input accepts dash during wave windup");
            Check(monk.GetCooldownRemaining(wave) == 0 && Mathf.Approximately(energy.Current, energy.Maximum), "Unreleased wave refunds energy and cooldown");
            monk.OnEnergyWaveRelease();
            Check(!monk.IsCastingEnergyWave && Get<MonkEnergyWave>(monk, "activeWave") == null, "Cancelled wave cannot release through a stale animation event");
            Check(monk.GetCooldownRemaining(dash) > 0 && !skills.TryCast(dash), "Dash keeps its own cooldown and cannot chain itself");
            yield return DashEnds(actor);
            Ready(monk); energy.Gain(energy.Maximum);
            Check(skills.TryCast(wave), "Second wave starts");
            Get<Dictionary<SkillDefinition, float>>(monk, "cooldownEnds")[dash] = Time.time + 10;
            Check(!skills.TryCast(dash) && Get<bool>(monk, "wavePending") && movement.IsMovementLocked,
                "Unavailable dash preserves the ongoing wave");
            Get<Dictionary<SkillDefinition, float>>(monk, "cooldownEnds").Remove(dash);
            var blocker = new object(); var input = actor.GetComponent<PlayerInputReader>(); input.SetInputBlocked(blocker, true);
            Check(!skills.TryCast(dash) && Get<bool>(monk, "wavePending"), "UI input lock cannot be bypassed by cancellation");
            input.SetInputBlocked(blocker, false);
            actor.ApplyKnockback(1);
            Check(!actor.isKnockback && monk.IsCastingEnergyWave, "Enemy hit still cannot interrupt protected wave casting");
            float limit = Time.realtimeSinceStartup + 4;
            while (Get<bool>(monk, "wavePending") && Time.realtimeSinceStartup < limit) yield return null;
            var releasedWave = Get<MonkEnergyWave>(monk, "activeWave");
            Check(releasedWave != null, "Real wave animation reaches its release event");
            Check(skills.TryCast(dash) && releasedWave != null, "Recovery cancellation preserves the released wave");
            Check(monk.GetCooldownRemaining(wave) > 0 && energy.Current < 1, "Released wave keeps cooldown and energy cost");
            yield return DashEnds(actor);
            Ready(monk); Check(skills.TryCast(punch) && skills.TryCast(dash), "Straight-punch windup cancels into dash");
            Check(monk.GetCooldownRemaining(punch) == 0, "Unreleased straight punch refunds cooldown");
            monk.OnStraightPunchHit(1); Check(!Get<bool>(monk, "punchActive"), "Cancelled punch ignores later hit frames");
            yield return DashEnds(actor);

            actor = Spawn("SwordswomanPlayer"); yield return null;
            skills = actor.GetComponent<PlayerSkillSystem>(); var sword = actor.GetComponent<SwordswomanSkillCaster>();
            var drawing = actor.GetComponent<SwordswomanDrawingAttack>();
            var drawSkill = Learn(actor, sword, "drawingSkill"); dash = Learn(actor, sword, "dashSkill");
            var slash = Learn(actor, sword, "doubleSlashSkill"); movement = actor.GetComponent<PlayerMovement2D>();
            actor.RestoreMana(actor.maxMP); float before = actor.MP;
            Check(skills.TryCast(drawSkill) && movement.IsMovementLocked, "Drawing starts with real movement lock");
            Check(skills.TryCast(dash) && !drawing.IsActive, "Public skill input cancels drawing windup");
            Check(Mathf.Approximately(actor.MP, before) && sword.GetCooldownRemaining(drawSkill) == 0, "Unreleased drawing refunds actual mana payment and cooldown");
            var origin = actor.transform.position; drawing.Release();
            Check(actor.transform.position == origin, "Cancelled drawing ignores stale teleport/hit event");
            yield return DashEnds(actor);
            Ready(sword); before = actor.MP; Check(skills.TryCast(drawSkill), "Drawing recast accepted");
            actor.ApplyKnockback(1);
            Check(!actor.isKnockback && drawing.IsActive, "Enemy hit still cannot interrupt protected drawing");
            limit = Time.realtimeSinceStartup + 4;
            while (!Get<bool>(drawing, "released") && Time.realtimeSinceStartup < limit) yield return null;
            Check(Get<bool>(drawing, "released") && drawing.IsActive, "Real drawing animation releases before recovery ends");
            Check(skills.TryCast(dash), "Released drawing recovery cancels into dash");
            Check(Mathf.Approximately(actor.MP, before - drawSkill.ManaCost) && sword.GetCooldownRemaining(drawSkill) > 0,
                "Released drawing keeps mana cost and cooldown");
            yield return DashEnds(actor);
            Ready(sword); actor.RestoreMana(actor.maxMP); before = actor.MP;
            Check(skills.TryCast(slash) && skills.TryCast(dash), "Dash-slash windup cancels before movement starts");
            Check(Mathf.Approximately(actor.MP, before) && sword.GetCooldownRemaining(slash) == 0, "Unreleased dash slash refunds mana and cooldown");
            yield return DashEnds(actor);
            Ready(sword); before = actor.MP; Check(skills.TryCast(slash), "Dash-slash recast accepted");
            sword.OnDashSlashStart(); Check(movement.IsDashing, "Dash-slash movement starts");
            Check(skills.TryCast(dash) && !Get<bool>(sword, "slashActive"), "Evasion replaces active dash-slash movement");
            Check(Mathf.Approximately(actor.MP, before - slash.ManaCost) && sword.GetCooldownRemaining(slash) > 0,
                "Started dash-slash movement keeps its cost and cooldown");
            yield return DashEnds(actor);

            actor = Spawn("Player"); yield return null;
            skills = actor.GetComponent<PlayerSkillSystem>(); var dosa = actor.GetComponent<PlayerActiveSkillCaster>();
            var burst = Learn(actor, dosa, "tripleTalismanSkill"); var teleport = Learn(actor, dosa, "teleportSkill");
            actor.RestoreMana(actor.maxMP); before = actor.MP;
            Check(skills.TryCast(burst), "Triple talisman launches its first projectile immediately");
            int fired = UnityEngine.Object.FindObjectsByType<PlayerProjectile>(FindObjectsSortMode.None).Length;
            Check(fired > 0 && skills.TryCast(teleport), "Teleport cancels triple-talisman animation immediately");
            Check(Mathf.Approximately(actor.MP, before - burst.ManaCost - teleport.ManaCost)
                && dosa.GetCooldownRemaining(burst) > 0 && dosa.GetCooldownRemaining(teleport) > 0,
                "Released talisman and teleport both keep normal costs and cooldowns");
            yield return new WaitForSeconds(.3f);
            Check(UnityEngine.Object.FindObjectsByType<PlayerProjectile>(FindObjectsSortMode.None).Length == fired,
                "Existing talismans persist but cancelled burst cannot spawn later shots");
        }
    }
}
