using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace EasternFantasy.UI
{
    [DisallowMultipleComponent]
    public sealed class EndingCutscenePlayer : MonoBehaviour
    {
        private const string SeenKey = "Ending.ChapterOne.Seen.v1";
        private const string SubtitlesKey = "Ending.Subtitles";
        private static bool replayRequested;
        private static readonly int CameraData = Shader.PropertyToID("_CameraData");
        private static readonly int EffectData = Shader.PropertyToID("_EffectData");
        private static readonly int EntryData = Shader.PropertyToID("_EndingEntry");
        private EndingSequenceData data;
        private System.IDisposable playerCombat;
        private GameObject overlay;
        private RawImage artwork;
        private Image fade;
        private CanvasGroup subtitleGroup;
        private TMP_Text subtitle, subtitleButton;
        private GameObject completionRoot;
        private GameObject playbackControls;
        private GameObject nextHitArea;
        private CanvasGroup completionGroup;
        private Button continueButton;
        private bool waitingForContinue, continueRequested;
        private int completionShownFrame;
        private Vector2 subtitleRestPosition;
        private Material illustration;
        private AudioSource voice, bgm, sfx;
        private bool next, skip, showSubtitles, replay;
        public bool IsPlaying { get; private set; }
        public static bool HasSeen => PlayerPrefs.GetInt(SeenKey, 0) != 0;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetRequest() => replayRequested = false;

        public static void ReplayFromTitle()
        {
            if (!HasSeen || PortalSceneTransition.IsTransitioning) return;
            replayRequested = true;
            if (!PortalSceneTransition.TryLoad(EndingCreditExit.SceneName, null)) replayRequested = false;
        }

        private void Awake()
        {
            replay = replayRequested;
            replayRequested = false;
            data = Resources.Load<EndingSequenceData>("Ending/ChapterOneEnding");
            if (data == null || data.scenes.Length == 0 || (HasSeen && !replay)) return;
            IsPlaying = true;
            playerCombat = EasternFantasy.Player.PlayerCombatEffect.SuspendForCinematic(
                FindFirstObjectByType<EasternFantasy.Player.PlayerEntity>());
            showSubtitles = PlayerPrefs.GetInt(SubtitlesKey, 1) != 0;
            BuildUI();
            voice = CreateAudio();
            bgm = CreateAudio();
            bgm.loop = true;
            sfx = CreateAudio();
        }

        private IEnumerator Start()
        {
            if (!IsPlaying) yield break;
            // The transition owns silence and input until the destination is fully revealed.
            while (SceneLoadingScreen.IsVisible || PortalSceneTransition.IsTransitioning) yield return null;
            for (int i = 0; i < data.scenes.Length; i++)
            {
                var scene = data.scenes[i];
                if (skip) break;
                if (scene == null || scene.artwork == null) continue;
                next = false;
                bool travelOut = i + 1 < data.scenes.Length && data.scenes[i + 1] != null
                    && data.scenes[i + 1].entry != EndingSequenceData.EntryMotion.Fade;
                yield return PlayShot(scene, travelOut);
            }
            voice.Stop();
            sfx.Stop();
            fade.color = Color.black;
            subtitleGroup.alpha = 0;
            artwork.enabled = false;
            PlayerPrefs.SetInt(SeenKey, 1);
            PlayerPrefs.Save();
            if (!skip) yield return ShowCompletion();
            bgm.Stop();
            GetComponent<EndingCreditExit>().BeginCredits(replay || data.completion == EndingSequenceData.Completion.Title);
            overlay.SetActive(false);
            IsPlaying = false;
        }

        private IEnumerator ShowCompletion()
        {
            playbackControls.SetActive(false);
            nextHitArea.SetActive(false);
            completionRoot.SetActive(true);
            completionGroup.alpha = 0f;
            continueButton.interactable = false;
            waitingForContinue = true;
            continueRequested = false;
            for (float elapsed = 0; elapsed < data.completionFadeSeconds && !skip; elapsed += Time.unscaledDeltaTime)
            {
                completionGroup.alpha = Smooth(0, data.completionFadeSeconds, elapsed);
                yield return null;
            }
            if (!skip)
            {
                completionGroup.alpha = 1f;
                completionShownFrame = Time.frameCount;
                continueButton.interactable = true;
                continueButton.Select();
                while (!continueRequested && !skip) yield return null;
            }
            waitingForContinue = false;
        }

        public void ContinueToCredits()
        {
            if (!waitingForContinue || !continueButton.interactable || Time.frameCount <= completionShownFrame) return;
            continueRequested = true;
            continueButton.interactable = false;
        }

        private IEnumerator PlayShot(EndingSequenceData.Shot scene, bool travelOut)
        {
            float duration = scene.PlaybackDuration;
            illustration.SetTexture("_EndingFromTex", artwork.texture != null ? artwork.texture : Texture2D.blackTexture);
            illustration.SetVector("_EndingFromCamera", illustration.GetVector(CameraData));
            artwork.texture = scene.artwork.texture;
            artwork.GetComponent<AspectRatioFitter>().aspectRatio = scene.artwork.rect.width / scene.artwork.rect.height;
            subtitle.text = scene.subtitle;
            if (!scene.keepBgm) bgm.Stop();
            if (scene.newBgm != null && (bgm.clip != scene.newBgm || !bgm.isPlaying))
            {
                bgm.clip = scene.newBgm;
                bgm.volume = scene.bgmVolume;
                bgm.Play();
            }
            bool voiceStarted = false, sfxStarted = false, musicAccentStarted = false;
            for (float elapsed = 0; !next && !skip; elapsed += Time.unscaledDeltaTime)
            {
                float time = Mathf.Min(elapsed, duration);
                DrawShot(scene, time, duration);
                float alpha = scene.entry == EndingSequenceData.EntryMotion.Fade ? 1f - Smooth(0, scene.fadeIn, time) : 0f;
                if (scene.autoAdvance && !travelOut) alpha = Mathf.Max(alpha, Smooth(duration - scene.fadeOut, duration, time));
                fade.color = new Color(0, 0, 0, alpha);
                DrawSubtitle(scene, time);
                if (!voiceStarted && scene.narration != null && time >= scene.narrationAt)
                {
                    voiceStarted = true;
                    voice.clip = scene.narration;
                    voice.Play();
                }
                if (!sfxStarted && scene.enableSfx && scene.sfx != null && time >= scene.sfxAt)
                {
                    sfxStarted = true;
                    sfx.PlayOneShot(scene.sfx, .35f);
                }
                if (!musicAccentStarted && scene.musicAccent != null && time >= scene.musicAccentAt)
                {
                    musicAccentStarted = true;
                    sfx.PlayOneShot(scene.musicAccent, scene.bgmVolume);
                }
                if (elapsed >= duration && scene.autoAdvance) break;
                yield return null;
            }
            voice.Stop();
            sfx.Stop();
            fade.color = travelOut ? Color.clear : Color.black;
        }

        private void DrawShot(EndingSequenceData.Shot scene, float time, float duration)
        {
            float t = Smooth(0, duration, time);
            float scale = scene.motion == EndingSequenceData.CameraMotion.Still ? scene.startScale
                : Mathf.Lerp(scene.startScale, scene.endScale, t);
            Vector2 focus = Vector2.Lerp(scene.startFocus, scene.endFocus, t);
            if (scene.motion == EndingSequenceData.CameraMotion.PanRight) focus.x = t;
            if (scene.motion == EndingSequenceData.CameraMotion.PanLeft) focus.x = 1f - t;
            illustration.SetVector(CameraData, new Vector4(scale, focus.x, focus.y, 0));
            int effect = scene.atmosphere == EndingSequenceData.Atmosphere.GentleLight ? 7
                : scene.atmosphere == EndingSequenceData.Atmosphere.OminousMist ? 8 : 0;
            illustration.SetVector(EffectData, new Vector4(effect, t, time, duration));
            Vector2 direction = scene.entry switch
            {
                EndingSequenceData.EntryMotion.MoveLeft => Vector2.left,
                EndingSequenceData.EntryMotion.MoveRight => Vector2.right,
                EndingSequenceData.EntryMotion.MoveUp => Vector2.up,
                _ => Vector2.zero
            };
            float entry = Mathf.Clamp01(time / Mathf.Max(.1f, scene.entryDuration));
            illustration.SetVector(EntryData, new Vector4(direction.x, direction.y, entry,
                direction == Vector2.zero ? 0f : scene.entryStrength));
        }

        private void DrawSubtitle(EndingSequenceData.Shot scene, float time)
        {
            string text = scene.subtitle;
            float start = scene.subtitleStart;
            float end = scene.subtitleEnd;
            if (scene.subtitleCues != null && scene.subtitleCues.Length > 0)
            {
                bool found = false;
                foreach (var cue in scene.subtitleCues)
                {
                    if (time < cue.start || time >= cue.end) continue;
                    text = cue.text;
                    start = cue.start;
                    end = cue.end;
                    found = true;
                    break;
                }
                if (!found)
                {
                    subtitleGroup.alpha = 0f;
                    return;
                }
            }
            subtitle.text = text;
            float appear = Smooth(start, start + .24f, time);
            subtitleGroup.alpha = showSubtitles ? appear * (1f - Smooth(end - .20f, end, time)) : 0f;
            subtitle.rectTransform.anchoredPosition = subtitleRestPosition + Vector2.down * (5f * (1f - appear));
        }

        private static float Smooth(float start, float end, float value) => end <= start
            ? (value >= end ? 1f : 0f) : Mathf.SmoothStep(0, 1, Mathf.InverseLerp(start, end, value));

        private void Update()
        {
            if (!IsPlaying || SceneLoadingScreen.IsVisible || PortalSceneTransition.IsTransitioning) return;
            var keyboard = Keyboard.current;
            if (keyboard?.escapeKey.wasPressedThisFrame == true) { Skip(); return; }
            if (waitingForContinue) return;
            if (keyboard != null && (keyboard.spaceKey.wasPressedThisFrame || keyboard.enterKey.wasPressedThisFrame
                || keyboard.numpadEnterKey.wasPressedThisFrame)) NextScene();
        }

        public void Skip() => skip = true;
        public void NextScene()
        {
            if (IsPlaying && !waitingForContinue && data.allowNextScene) next = true;
        }

        private void ToggleSubtitles()
        {
            showSubtitles = !showSubtitles;
            PlayerPrefs.SetInt(SubtitlesKey, showSubtitles ? 1 : 0);
            PlayerPrefs.Save();
            subtitleButton.text = showSubtitles ? "자막 켬" : "자막 끔";
        }

        private AudioSource CreateAudio()
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0;
            return source;
        }

        private void BuildUI()
        {
            overlay = new GameObject("Chapter One Ending", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            SceneManager.MoveGameObjectToScene(overlay, gameObject.scene);
            var canvas = overlay.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.overrideSorting = true;
            canvas.sortingOrder = 1000;
            var scaler = overlay.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = .5f;
            var background = Rect("Black Background", overlay.transform);
            background.gameObject.AddComponent<Image>().color = Color.black;
            var frame = Rect("Frame16x9", overlay.transform);
            var frameFit = frame.gameObject.AddComponent<AspectRatioFitter>();
            frameFit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            frameFit.aspectRatio = 16f / 9f;
            var art = Rect("Illustration", frame);
            artwork = art.gameObject.AddComponent<RawImage>();
            artwork.raycastTarget = false;
            art.gameObject.AddComponent<AspectRatioFitter>().aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            illustration = new Material(data.illustrationMaterial);
            artwork.material = illustration;
            fade = Rect("Fade", frame).gameObject.AddComponent<Image>();
            fade.color = Color.black;
            fade.raycastTarget = false;
            var click = Rect("Next Scene Hit Area", frame).gameObject.AddComponent<Image>();
            click.color = Color.clear;
            click.raycastTarget = data.allowNextScene;
            var clickButton = click.gameObject.AddComponent<Button>();
            clickButton.transition = Selectable.Transition.None;
            clickButton.onClick.AddListener(NextScene);
            nextHitArea = click.gameObject;
            var caption = Instantiate(data.subtitlePrefab, frame, false);
            subtitleGroup = caption.GetComponent<CanvasGroup>();
            subtitleGroup.blocksRaycasts = false;
            subtitleGroup.alpha = 0f;
            subtitle = caption.GetComponentInChildren<TMP_Text>();
            subtitle.text = "";
            subtitleRestPosition = subtitle.rectTransform.anchoredPosition;
            playbackControls = Rect("Playback Controls", overlay.transform).gameObject;
            subtitleButton = MakeButton("Subtitles", showSubtitles ? "자막 켬" : "자막 끔", new Vector2(-375, -45), ToggleSubtitles);
            MakeButton("Skip", "건너뛰기  Esc", new Vector2(-150, -45), Skip);
            if (data.allowNextScene) MakeButton("Next", "다음 장면  Space / Enter", new Vector2(-205, -108), NextScene);
            BuildCompletion(frame);
        }

        private void BuildCompletion(Transform frame)
        {
            var root = Rect("Chapter Completion", frame);
            completionRoot = root.gameObject;
            completionGroup = completionRoot.AddComponent<CanvasGroup>();
            var image = completionRoot.AddComponent<Image>();
            image.sprite = data.completionArtwork;
            var buttonRect = Rect("Continue To Credits", root);
            buttonRect.anchorMin = buttonRect.anchorMax = new Vector2(.5f, .5f);
            buttonRect.sizeDelta = data.continueButtonSize;
            buttonRect.anchoredPosition = data.continueButtonPosition;
            var buttonImage = buttonRect.gameObject.AddComponent<Image>();
            buttonImage.sprite = data.continueButtonSprite;
            buttonImage.preserveAspect = true;
            continueButton = buttonRect.gameObject.AddComponent<Button>();
            continueButton.targetGraphic = buttonImage;
            continueButton.transition = Selectable.Transition.None;
            continueButton.onClick.AddListener(ContinueToCredits);
            buttonRect.gameObject.AddComponent<MenuButtonHoverEffect>().Configure(buttonImage, 1.035f, new Color(1f, .94f, .8f));
            var label = Label("Label", buttonRect, "계속하기", 48);
            label.font = subtitle.font;
            label.color = new Color(.95f, .83f, .61f);
            var navigation = continueButton.navigation;
            navigation.mode = Navigation.Mode.None;
            continueButton.navigation = navigation;
            completionRoot.SetActive(false);
        }

        private static RectTransform Rect(string name, Transform parent)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            return rect;
        }

        private TMP_Text Label(string name, Transform parent, string value, float size)
        {
            var label = Rect(name, parent).gameObject.AddComponent<TextMeshProUGUI>();
            label.font = data.font;
            label.text = value;
            label.fontSize = size;
            label.alignment = TextAlignmentOptions.Center;
            label.color = new Color(.97f, .94f, .87f);
            label.raycastTarget = false;
            return label;
        }

        private TMP_Text MakeButton(string name, string text, Vector2 position, UnityEngine.Events.UnityAction action)
        {
            var rect = Rect(name, playbackControls.transform);
            rect.anchorMin = rect.anchorMax = new Vector2(1, 1);
            rect.sizeDelta = new Vector2(name == "Next" ? 340 : 210, 52);
            rect.anchoredPosition = position;
            rect.gameObject.AddComponent<Image>().color = new Color(.04f, .04f, .05f, .85f);
            var button = rect.gameObject.AddComponent<Button>();
            button.onClick.AddListener(action);
            var navigation = button.navigation;
            navigation.mode = Navigation.Mode.None;
            button.navigation = navigation;
            var label = Label("Label", rect, text, 22);
            OrnateCornerButton.PlacePlayback(button, label, name);
            return label;
        }

        private void OnDestroy()
        {
            playerCombat?.Dispose();
            if (illustration != null) Destroy(illustration);
            if (overlay != null) Destroy(overlay);
        }
    }
}
