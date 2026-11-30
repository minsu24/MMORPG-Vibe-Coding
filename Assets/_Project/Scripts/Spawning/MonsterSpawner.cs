using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class MonsterSpawner : MonoBehaviour
{
    [Header("Spawn Target")]
    [SerializeField] private EnemyController monsterPrefab;
    [SerializeField] private Transform[] spawnPoints;
    [SerializeField] private Transform spawnedMonsterRoot;

    [Header("Spawn Rules")]
    [SerializeField, Min(1)] private int maximumAlive = 6;
    [SerializeField, Min(0f)] private float initialSpawnDelay;
    [SerializeField, Min(0.1f)] private float refillInterval = 10f;
    [SerializeField, Min(0f)] private float spawnContactGraceSeconds = .7f;

    private sealed class SpawnSlot
    {
        public readonly Transform Point;
        public EnemyController Monster;

        public SpawnSlot(Transform point) => Point = point;
    }

    private SpawnSlot[] slots;
    internal string StateKey { get; set; }
    private float nextRefillTime;

    public int CurrentAliveCount
    {
        get
        {
            if (slots == null) return 0;
            int count = 0;
            foreach (var slot in slots)
                if (slot.Monster != null) count++;
            return count;
        }
    }

    private IEnumerator Start()
    {
        InitializeSlots();
        if (SceneWorldState.TryRestoreSpawner(this, out var saved))
        {
            for (int i = 0; monsterPrefab != null && i < slots.Length && i < saved.MonstersBySlot.Count; i++)
            {
                var state = saved.MonstersBySlot[i];
                if (state == null || !state.Active || slots[i].Monster != null) continue;
                var monster = CreateMonster(state.Position, state.Rotation);
                state.Apply(monster);
                monster.BeginSpawnContactGrace(spawnContactGraceSeconds);
                slots[i].Monster = monster;
            }
            nextRefillTime = Time.time + saved.RemainingDelay;
        }
        else nextRefillTime = Time.time + initialSpawnDelay;

        while (true)
        {
            while (Time.time < nextRefillTime) yield return null;
            RefillMissingMonsters();
            nextRefillTime = Time.time + refillInterval;
            yield return null;
        }
    }

    internal SceneWorldState.SpawnerState CaptureState()
    {
        var state = new SceneWorldState.SpawnerState { RemainingDelay = Mathf.Max(0f, nextRefillTime - Time.time) };
        if (slots == null) return state;
        foreach (var slot in slots)
        {
            var monster = slot.Monster;
            state.MonstersBySlot.Add(monster != null && monster.HP > 0f
                ? SceneWorldState.EnemyState.Capture(monster) : null);
        }
        return state;
    }

    [ContextMenu("Refill Missing Monsters")]
    public void RefillMissingMonsters()
    {
        if (monsterPrefab == null)
        {
            Debug.LogWarning($"[{nameof(MonsterSpawner)}] Monster Prefab is not assigned.", this);
            return;
        }

        InitializeSlots();
        if (slots.Length == 0)
        {
            Debug.LogWarning($"[{nameof(MonsterSpawner)}] At least one Spawn Point is required.", this);
            return;
        }

        for (int i = 0; i < slots.Length; i++)
        {
            var slot = slots[i];
            if (slot.Monster != null || slot.Point == null)
                continue;

            var monster = CreateMonster(slot.Point.position, slot.Point.rotation);
            monster.name = $"{monsterPrefab.name}_{i + 1}";
            monster.BeginSpawnContactGrace(spawnContactGraceSeconds);
            slot.Monster = monster;
        }
    }

    private void InitializeSlots()
    {
        if (slots != null) return;

        var points = new List<Transform>();
        if (spawnPoints != null)
            foreach (var point in spawnPoints)
                if (point != null) points.Add(point);

        slots = new SpawnSlot[points.Count > 0 ? maximumAlive : 0];
        // Preserve the configured population even when there are fewer points than monsters.
        for (int i = 0; i < slots.Length; i++)
            slots[i] = new SpawnSlot(points[i % points.Count]);
    }

    private EnemyController CreateMonster(Vector3 position, Quaternion rotation)
    {
        var monster = Instantiate(monsterPrefab, position, rotation, spawnedMonsterRoot);
        if (monster.transform.parent == null)
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(monster.gameObject, gameObject.scene);
        return monster;
    }

    private void OnValidate()
    {
        maximumAlive = Mathf.Max(1, maximumAlive);
        initialSpawnDelay = Mathf.Max(0f, initialSpawnDelay);
        refillInterval = Mathf.Max(0.1f, refillInterval);
    }

    private void OnDrawGizmosSelected()
    {
        if (spawnPoints == null)
            return;

        Gizmos.color = new Color(0.9f, 0.25f, 0.65f, 0.9f);
        foreach (Transform spawnPoint in spawnPoints)
        {
            if (spawnPoint == null)
                continue;

            Gizmos.DrawWireSphere(spawnPoint.position, 0.35f);
        }
    }
}
