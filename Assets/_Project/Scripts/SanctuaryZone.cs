using System.Collections.Generic;
using UnityEngine;

// Local bounds are independent of the monster wall thickness and include jump height.
[DisallowMultipleComponent]
public sealed class SanctuaryZone : MonoBehaviour
{
    [SerializeField] private Vector2 localCenter = new Vector2(0f, 2.5f);
    [SerializeField] private Vector2 localSize = new Vector2(6f, 15f);
    private static readonly List<SanctuaryZone> activeZones = new List<SanctuaryZone>();

    private void OnEnable() { if (!activeZones.Contains(this)) activeZones.Add(this); }
    private void OnDisable() => activeZones.Remove(this);

    public static bool Contains(Transform actor)
    {
        if (actor == null) return false;
        // Players persist in DontDestroyOnLoad, so their scene is not the zone's scene.
        foreach (var zone in activeZones)
            if (zone != null && zone.isActiveAndEnabled
                && new Rect(zone.localCenter - zone.localSize * .5f, zone.localSize)
                    .Contains((Vector2)zone.transform.InverseTransformPoint(actor.position)))
                return true;
        return false;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(.25f, .9f, .8f, .25f);
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.DrawCube(localCenter, new Vector3(localSize.x, localSize.y, .1f));
    }
}
