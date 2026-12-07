using UnityEngine;

[DisallowMultipleComponent]
public sealed class BrokenSealFloatingFragments : MonoBehaviour
{
    private const float CycleSeconds = 12f;

    [SerializeField] private Transform[] fragments;

    private Vector3[] origins;
    private Quaternion[] rotations;

    private void Awake() => CaptureRestPoses();

    private void LateUpdate() => SampleAtTime(Time.timeSinceLevelLoad);

    private void CaptureRestPoses()
    {
        if (origins != null || fragments == null)
            return;

        origins = new Vector3[fragments.Length];
        rotations = new Quaternion[fragments.Length];
        for (int i = 0; i < fragments.Length; i++)
        {
            if (!fragments[i])
                continue;

            origins[i] = fragments[i].localPosition;
            rotations[i] = fragments[i].localRotation;
        }
    }

    public void SampleAtTime(float seconds)
    {
        CaptureRestPoses();
        if (origins == null)
            return;

        float cycle = Mathf.Repeat(seconds, CycleSeconds) * (2f * Mathf.PI / CycleSeconds);
        for (int i = 0; i < fragments.Length; i++)
        {
            Transform fragment = fragments[i];
            if (!fragment)
                continue;

            int cadence = i % 3;
            float phase = 1.69f * i;
            float horizontal = Mathf.Sin(cycle * (1 + i % 2) + phase * .8f) * (.048f + cadence * .012f);
            float vertical = Mathf.Sin(cycle * (1 + cadence) + phase) * (.125f + cadence * .024f);
            float tilt = Mathf.Sin(cycle * (1 + cadence) + phase + .65f) * (4f + cadence);
            fragment.localPosition = origins[i] + new Vector3(horizontal, vertical, 0f);
            fragment.localRotation = rotations[i] * Quaternion.Euler(0f, 0f, tilt);
        }
    }
}
