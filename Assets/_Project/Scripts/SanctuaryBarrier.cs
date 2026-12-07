using UnityEngine;
using UnityEngine.SceneManagement;

[DisallowMultipleComponent, RequireComponent(typeof(BoxCollider2D))]
public sealed class SanctuaryBarrier : MonoBehaviour
{
    [SerializeField] private Material veilMaterial;
    private Mesh mesh;
    private MeshRenderer veil;
    private MaterialPropertyBlock properties;
    private static readonly RaycastHit2D[] rayHits = new RaycastHit2D[8];
    private static readonly Collider2D[] overlaps = new Collider2D[8];

    private void Awake()
    {
        if (veilMaterial == null) return;
        var wall = GetComponent<BoxCollider2D>();
        var root = new GameObject("Sanctuary Veil", typeof(MeshFilter), typeof(MeshRenderer));
        root.layer = gameObject.layer;
        root.transform.SetParent(transform, false);
        root.transform.localPosition = wall.offset;
        float halfWidth = wall.size.x * .5f;
        float halfHeight = wall.size.y * .5f;
        mesh = new Mesh { name = "Sanctuary Veil" };
        mesh.vertices = new[]
        {
            new Vector3(-halfWidth, -halfHeight), new Vector3(-halfWidth, halfHeight),
            new Vector3(halfWidth, halfHeight), new Vector3(halfWidth, -halfHeight)
        };
        mesh.uv = new[] { Vector2.zero, Vector2.up, Vector2.one, Vector2.right };
        mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
        mesh.RecalculateBounds();
        root.GetComponent<MeshFilter>().sharedMesh = mesh;
        veil = root.GetComponent<MeshRenderer>();
        veil.sharedMaterial = veilMaterial;
        veil.sortingLayerID = SortingLayer.NameToID("Default");
        veil.sortingOrder = 7;
        properties = new MaterialPropertyBlock();
        properties.SetFloat("_HitTime", -100f);
        veil.SetPropertyBlock(properties);
    }

    public void Pulse(Vector2 point)
    {
        if (veil == null) return;
        var wall = GetComponent<BoxCollider2D>();
        properties.SetFloat("_HitTime", Time.time);
        properties.SetFloat("_HitY", Mathf.InverseLerp(wall.bounds.min.y, wall.bounds.max.y, point.y));
        veil.SetPropertyBlock(properties);
    }

    public static bool TryBlock(Scene scene, Vector2 from, Vector2 to, out Vector2 point)
    {
        point = from;
        var physics = scene.GetPhysicsScene2D();
        var filter = new ContactFilter2D();
        filter.SetLayerMask(LayerMask.GetMask("EnemyWall"));
        filter.useTriggers = false;
        int count = physics.OverlapPoint(from, filter, overlaps);
        for (int i = 0; i < count; i++)
        {
            if (!overlaps[i].TryGetComponent<SanctuaryBarrier>(out var barrier)) continue;
            barrier.Pulse(from);
            return true;
        }
        Vector2 delta = to - from;
        count = physics.Raycast(from, delta.normalized, delta.magnitude, filter, rayHits);
        for (int i = 0; i < count; i++)
        {
            if (!rayHits[i].collider.TryGetComponent<SanctuaryBarrier>(out var barrier)) continue;
            point = rayHits[i].point;
            barrier.Pulse(point);
            return true;
        }
        return false;
    }

    private void OnDestroy()
    {
        if (mesh != null) Destroy(mesh);
    }
}
