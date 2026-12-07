using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using EasternFantasy.UI;

namespace EasternFantasy.Quest
{
    [DisallowMultipleComponent]
    public sealed partial class QuestTrackerUI : MonoBehaviour
    {
        [SerializeField] private GameObject trackerRoot;
        [SerializeField] private TMP_Text questListText;

        private QuestManager manager;
        private Transform markerTarget;
        private string markerLabel;
        private RectTransform edgeMarker;
        private TMP_Text edgeMarkerText;
        private float nextTargetRefresh;
        private const string VisibilityKey = "Settings.QuestTrackerVisible";
        private bool userVisible;
        private bool hasTrackedQuest;

        private void Start()
        {
            PreparePresentation();
            userVisible = PlayerPrefs.GetInt(VisibilityKey, 1) != 0;
            manager = QuestManager.Instance;
            if (manager == null)
            {
                Debug.LogError("QuestTrackerUI needs an active QuestManager.", this);
                if (trackerRoot != null) trackerRoot.SetActive(false);
                return;
            }

            manager.QuestsChanged += Refresh;
            SceneManager.activeSceneChanged += OnSceneChanged;
            Refresh();
            CreateEdgeMarker();
        }

        private void Update()
        {
            if (OptionalHudPanels.CanToggle && Keyboard.current?.lKey.wasPressedThisFrame == true)
                Toggle();
            ApplyVisibility();
            if (!userVisible || OptionalHudPanels.EncounterHidden) return;
            if (edgeMarker == null)
                return;
            if (Time.unscaledTime >= nextTargetRefresh)
            {
                nextTargetRefresh = Time.unscaledTime + 0.5f;
                markerTarget = FindMarkerTarget(out markerLabel);
            }

            Camera camera = Camera.main;
            if (markerTarget == null || camera == null)
            {
                edgeMarker.gameObject.SetActive(false);
                return;
            }

            Vector3 screenPoint = camera.WorldToScreenPoint(
                markerTarget.position + Vector3.up * 1.3f);
            if (screenPoint.z < 0f)
            {
                screenPoint.x = Screen.width - screenPoint.x;
                screenPoint.y = Screen.height - screenPoint.y;
            }
            RectTransform canvasRect = edgeMarker.parent as RectTransform;
            Canvas canvas = edgeMarker.GetComponentInParent<Canvas>();
            RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect,
                screenPoint, canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay
                    ? canvas.worldCamera : null, out Vector2 localPoint);
            Vector2 half = canvasRect.rect.size * 0.5f;
            Vector2 edge = new Vector2(Mathf.Max(20f, half.x - 95f),
                Mathf.Max(20f, half.y - 55f));
            if (Mathf.Abs(localPoint.x) < edge.x
                && Mathf.Abs(localPoint.y) < edge.y)
            {
                edgeMarker.gameObject.SetActive(false);
                return;
            }

            string label = string.IsNullOrWhiteSpace(markerLabel) ? "목표" : markerLabel;
            bool horizontal = Mathf.Abs(localPoint.x) / edge.x >= Mathf.Abs(localPoint.y) / edge.y;
            string text = horizontal
                ? localPoint.x < 0f ? $"← {label}" : $"{label} →"
                : localPoint.y < 0f ? $"↓ {label}" : $"↑ {label}";
            if (edgeMarkerText.text != text)
                edgeMarkerText.text = text;
            float width = Mathf.Min(Mathf.Max(185f, edgeMarkerText.preferredWidth + 16f),
                Mathf.Max(1f, canvasRect.rect.width - 24f));
            edgeMarker.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width);
            float horizontalLimit = Mathf.Max(0f, half.x - width * .5f - 12f);
            edgeMarker.gameObject.SetActive(true);
            edgeMarker.anchoredPosition = new Vector2(
                Mathf.Clamp(localPoint.x, -horizontalLimit, horizontalLimit),
                Mathf.Clamp(localPoint.y, -edge.y, edge.y));
        }

        public void Toggle()
        {
            if (!OptionalHudPanels.CanToggle) return;
            userVisible = !userVisible;
            PlayerPrefs.SetInt(VisibilityKey, userVisible ? 1 : 0);
            PlayerPrefs.Save();
            ApplyVisibility();
        }

        private void ApplyVisibility()
        {
            bool visible = userVisible && !OptionalHudPanels.EncounterHidden;
            if (trackerRoot != null) trackerRoot.SetActive(visible && hasTrackedQuest);
            if (!visible && edgeMarker != null) edgeMarker.gameObject.SetActive(false);
        }

        private void CreateEdgeMarker()
        {
            Canvas canvas = GetComponentInParent<Canvas>();
            if (canvas == null)
                return;
            GameObject marker = new GameObject("Quest Edge Marker",
                typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            marker.transform.SetParent(canvas.rootCanvas.transform, false);
            edgeMarker = marker.GetComponent<RectTransform>();
            edgeMarker.anchorMin = edgeMarker.anchorMax = new Vector2(0.5f, 0.5f);
            edgeMarker.sizeDelta = new Vector2(185f, 52f);
            edgeMarkerText = marker.GetComponent<TextMeshProUGUI>();
            edgeMarkerText.font = questListText.font;
            edgeMarkerText.fontSize = 25f;
            edgeMarkerText.fontStyle = FontStyles.Bold;
            edgeMarkerText.color = new Color(1f, 0.82f, 0.42f);
            edgeMarkerText.alignment = TextAlignmentOptions.Center;
            edgeMarkerText.textWrappingMode = TextWrappingModes.NoWrap;
            edgeMarkerText.overflowMode = TextOverflowModes.Ellipsis;
            edgeMarkerText.raycastTarget = false;
            marker.SetActive(false);
        }

        private Transform FindMarkerTarget(out string label)
        {
            label = null;
            if (manager == null)
                return null;
            var toad = ToadHuntQuestController.Instance;
            if (toad != null && toad.Relic != null) return toad.Relic.transform;
            QuestGiver[] givers = FindObjectsByType<QuestGiver>(FindObjectsSortMode.None);
            foreach (QuestProgress progress in manager.Quests)
            {
                if (progress.Status != QuestStatus.ReadyToTurnIn)
                    continue;
                foreach (QuestGiver giver in givers)
                    if (giver.Quest == progress.Definition && giver.isActiveAndEnabled && giver.CanTurnInCurrentQuest)
                    {
                        label = giver.TrackerDestinationLabel;
                        return giver.transform;
                    }
            }

            foreach (QuestProgress progress in manager.Quests)
            {
                if (progress.Status != QuestStatus.Active)
                    continue;
                Scene currentScene = SceneManager.GetActiveScene();
                string route = progress.Definition.GetTrackerRoute(currentScene.name);
                if (route != null)
                    foreach (var portal in FindObjectsByType<PortalManager>(FindObjectsSortMode.None))
                        if (portal.gameObject.scene == currentScene && !portal.IsLocked
                            && portal.DestinationScene == progress.Definition.MapObjectiveScene)
                        {
                            label = route;
                            return portal.transform;
                        }
                if (toad != null && toad.Definition != null && progress.Definition == toad.Definition.quest)
                {
                    foreach (var frog in FindObjectsByType<MON_Frog>(FindObjectsSortMode.None))
                        if (frog.HP > 0f) return frog.transform;
                }
                var boss = FindFirstObjectByType<MON_SkullMonk>();
                if (boss != null && boss.DefeatQuest == progress.Definition && boss.HP > 0f)
                    return boss.transform;

                MON_Ghost[] ghosts = FindObjectsByType<MON_Ghost>(FindObjectsSortMode.None);
                MON_Ghost nearest = null;
                float nearestDistance = float.PositiveInfinity;
                Camera camera = Camera.main;
                Vector3 origin = camera != null ? camera.transform.position : Vector3.zero;
                foreach (MON_Ghost ghost in ghosts)
                {
                    if (ghost.Quest != progress.Definition || ghost.HP <= 0f)
                        continue;
                    float distance = (ghost.transform.position - origin).sqrMagnitude;
                    if (distance < nearestDistance)
                    {
                        nearest = ghost;
                        nearestDistance = distance;
                    }
                }
                Transform nearestTarget = nearest != null ? nearest.transform : null;
                foreach (MON_Spider spider in FindObjectsByType<MON_Spider>(FindObjectsSortMode.None))
                {
                    if (spider.Quest != progress.Definition || spider.HP <= 0f) continue;
                    float distance = (spider.transform.position - origin).sqrMagnitude;
                    if (distance >= nearestDistance) continue;
                    nearestDistance = distance;
                    nearestTarget = spider.transform;
                }
                foreach (MON_HumanFacedBird bird in FindObjectsByType<MON_HumanFacedBird>(FindObjectsSortMode.None))
                {
                    if (bird.Quest != progress.Definition || bird.HP <= 0f) continue;
                    float distance = (bird.transform.position - origin).sqrMagnitude;
                    if (distance >= nearestDistance) continue;
                    nearestDistance = distance;
                    nearestTarget = bird.transform;
                }
                return nearestTarget;
            }
            foreach (QuestGiver giver in givers)
                if (giver.isActiveAndEnabled && giver.CanOfferQuest)
                {
                    label = giver.TrackerDestinationLabel;
                    return giver.transform;
                }
            return null;
        }

        public void Refresh()
        {
            nextTargetRefresh = 0f;
            if (manager == null || trackerRoot == null || questListText == null)
                return;

            var tracked = new List<QuestProgress>();
            foreach (QuestProgress progress in manager.Quests)
            {
                if (progress.Status == QuestStatus.Completed)
                    continue;

                QuestDefinition quest = progress.Definition;
                if (manager.FindProgress(quest.HideTrackerWhileQuestActive) is { Status: not QuestStatus.Completed })
                    continue;

                tracked.Add(progress);
            }

            RenderQuests(tracked);
            hasTrackedQuest = tracked.Count > 0;
            ApplyVisibility();
        }

        private void OnSceneChanged(Scene previous, Scene next) => Refresh();

        private void OnDestroy()
        {
            SceneManager.activeSceneChanged -= OnSceneChanged;
            if (manager != null)
                manager.QuestsChanged -= Refresh;
            if (edgeMarker != null)
                Destroy(edgeMarker.gameObject);
        }
    }
}
