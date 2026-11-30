using System.Collections;
using System.Collections.Generic;
using EasternFantasy.Dialogue;
using EasternFantasy.Inventory;
using EasternFantasy.Player;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.UI;

public sealed partial class MON_SkullMonk
{
    [Header("Defeat cinematic")]
    [SerializeField] private Sprite[] deathFrames;
    [SerializeField] private DialogueSequence deathDialogue;
    [SerializeField] private AudioClip deathChime;
    [SerializeField] private AudioClip deathBurnSound;
    [SerializeField] private AudioClip deathAshSound;
    [SerializeField] private TMPro.TMP_FontAsset chapterEndFont;
    private static MON_SkullMonk deathOwner;
    public static bool IsDeathCinematicActive => deathOwner != null;
    public static bool IsChapterOneComplete => HasDefeatedEncounter("Chapter1.SkullMonk");
    private bool deathRunning, deathRewardsGranted, deathGameplayRestored;
    private Coroutine deathRoutine;
    private CinemachineCamera deathCamera;
    private CinemachineBrain deathBrain;
    private bool previousIgnoreTimeScale;
    private float deathOriginalSize;
    private float deathPlayerSpeed;
    private PlayerInputReader deathInput;
    private PlayerIdleAnimation deathPlayerAnimation;
    private Animator deathPlayerAnimator;
    private bool playerAnimationEnabled, playerMovementLocked;
    private AnimatorUpdateMode playerAnimatorMode;
    private GameObject deathOverlay;
    private Texture2D deathShadeTexture;
    private Sprite deathShadeSprite;
    private CanvasGroup deathShade;
    private AudioSource deathAudio;
    private const int DeathPrayerFrame = 3;
    private const int DeathAshFrame = 8;
    private readonly Dictionary<Canvas, bool> deathHiddenCanvases = new Dictionary<Canvas, bool>();
    private DialogueManager deathManager;

    protected override bool DropsCommonLootOnDefeat => false;

    private bool TryStartDeathSequence()
    {
        if (deathRunning) return true;
        if (deathFrames == null || deathFrames.Length < 11 || deathDialogue == null ||
            player == null || Camera.main == null) return false;
        deathRunning = true;
        deathOwner = this;
        deathRoutine = StartCoroutine(PlayDeathSequence());
        return true;
    }

    private IEnumerator PlayDeathSequence()
    {
        deathInput = player.GetComponent<PlayerInputReader>();
        deathInput?.SetInputBlocked(this, true);
        playerMovementLocked = playerController != null && playerController.IsMovementLocked;
        playerController?.SetMovementLocked(true);
        deathPlayerAnimation = player.GetComponent<PlayerIdleAnimation>();
        if (deathPlayerAnimation != null)
        {
            playerAnimationEnabled = deathPlayerAnimation.enabled;
            deathPlayerAnimation.FinishSkillAnimation();
            deathPlayerAnimation.enabled = false;
        }
        // Hit invincibility waits on scaled time, which remains paused throughout the farewell.
        player.GetComponent<PlayerEntity>()?.ClearHitTransparency();
        deathPlayerAnimator = player.GetComponentInChildren<Animator>();
        if (deathPlayerAnimator != null)
        {
            playerAnimatorMode = deathPlayerAnimator.updateMode;
            deathPlayerSpeed = deathPlayerAnimator.speed;
            deathPlayerAnimator.updateMode = AnimatorUpdateMode.UnscaledTime;
            deathPlayerAnimator.speed = 0f;
        }
        rb.linearVelocity = Vector2.zero;
        rb.simulated = false;
        capsuleCollider2D.enabled = false;
        animator.enabled = false;
        GameTimeController.SetPaused(this, true);
        // Keep the last impact pose for exactly the opening beat.
        yield return new WaitForSecondsRealtime(.2f);
        spriteRenderer.sprite = deathFrames[0];
        if (deathPlayerAnimator != null) deathPlayerAnimator.speed = 1f;
        deathAudio = gameObject.AddComponent<AudioSource>();
        deathAudio.playOnAwake = false;
        deathAudio.spatialBlend = 0f;
        deathAudio.ignoreListenerPause = true;
        if (deathChime != null) deathAudio.PlayOneShot(deathChime, .65f);
        if (encounterMusic != null) encounterMusic.Stop();
        yield return new WaitForSecondsRealtime(.65f);

        var view = Camera.main;
        deathOriginalSize = view.orthographicSize;
        deathBrain = view.GetComponent<CinemachineBrain>();
        if (deathBrain != null)
        {
            previousIgnoreTimeScale = deathBrain.IgnoreTimeScale;
            deathBrain.IgnoreTimeScale = true;
        }
        var cameraObject = new GameObject("Skull Monk Farewell Camera");
        deathCamera = cameraObject.AddComponent<CinemachineCamera>();
        deathCamera.Lens = LensSettings.FromCamera(view);
        deathCamera.transform.SetPositionAndRotation(view.transform.position, view.transform.rotation);
        deathCamera.Priority = 10000;
        CreateDeathShade();
        deathManager = DialogueManager.Instance;
        if (deathManager == null && introDialogueUiPrefab != null)
        {
            Instantiate(introDialogueUiPrefab);
            deathManager = DialogueManager.Instance;
        }
        foreach (var canvas in FindObjectsByType<Canvas>(FindObjectsSortMode.None))
        {
            if (canvas.gameObject == deathOverlay || (deathManager != null && canvas == deathManager.DialogueCanvas) || (deathManager != null &&
                (canvas.transform.IsChildOf(deathManager.transform) || deathManager.transform.IsChildOf(canvas.transform)))) continue;
            deathHiddenCanvases[canvas] = canvas.enabled;
            canvas.enabled = false;
        }

        // The actor's origin is near the shoulders; frame the actual visible body.
        Vector3 bossCenter = spriteRenderer.bounds.center;
        float side = player.transform.position.x < transform.position.x ? -1f : 1f;
        float destinationX = transform.position.x + side * 2.5f;
        Vector3 playerStart = player.transform.position;
        Vector3 playerEnd = new Vector3(destinationX, playerStart.y, playerStart.z);
        Vector3 focus = (bossCenter + playerEnd + Vector3.up) * .5f;
        focus.z = view.transform.position.z;
        float closeSize = Mathf.Max(2.8f, Mathf.Min(view.orthographicSize * .65f, 3.5f));
        yield return MoveDeathCamera(focus, closeSize, 1.2f, true);

        deathPlayerAnimation?.SetCinematicMovement(-side, true);
        float distance = Mathf.Abs(playerStart.x - destinationX);
        float duration = Mathf.Clamp(distance / 2.4f, .4f, 3f);
        var body = player.GetComponent<Rigidbody2D>();
        var hit = new RaycastHit2D[8];
        var filter = new ContactFilter2D();
        filter.SetLayerMask(Physics2D.GetLayerCollisionMask(player.layer));
        filter.useTriggers = false;
        for (float elapsed = 0; elapsed < duration; elapsed += Time.unscaledDeltaTime)
        {
            if (player == null) break;
            // Cast the player's body along the approach so the sequence respects walls.
            Vector3 next = Vector3.Lerp(playerStart, playerEnd, Mathf.Clamp01(elapsed / duration));
            float step = next.x - player.transform.position.x;
            int hitCount = body != null && Mathf.Abs(step) > .001f
                ? body.Cast(Vector2.right * Mathf.Sign(step), filter, hit, Mathf.Abs(step)) : 0;
            bool blocked = false;
            for (int i = 0; i < hitCount; i++)
                if (Mathf.Abs(hit[i].normal.x) > .5f && hit[i].collider != capsuleCollider2D) blocked = true;
            if (blocked) break;
            player.transform.position = next;
            yield return null;
        }
        deathPlayerAnimation?.SetCinematicMovement(-side, false);
        deathPlayerAnimation?.PlayIdle();
        if (deathPlayerAnimator != null)
        {
            deathPlayerAnimator.Update(0f);
            deathPlayerAnimator.speed = 0f;
        }
        for (int i = 1; i <= DeathPrayerFrame; i++)
        {
            spriteRenderer.sprite = deathFrames[i];
            yield return new WaitForSecondsRealtime(.2f);
        }
        // UI bootstrapping may replace the dialogue manager while the player approaches.
        deathManager = DialogueManager.Instance;
        if (deathManager == null && introDialogueUiPrefab != null)
        {
            Instantiate(introDialogueUiPrefab);
            yield return null;
            deathManager = DialogueManager.Instance;
        }
        if (deathManager != null && deathManager.DialogueCanvas != null)
            deathManager.DialogueCanvas.enabled = true;
        // Existing dialogue handles Space, portraits, and its own independent input lock.
        while (deathManager != null && deathManager.IsDialogueActive) yield return null;
        if (deathManager != null && deathManager.StartDialogue(deathDialogue))
            while (deathManager != null && deathManager.IsDialogueActive) yield return null;
        yield return new WaitForSecondsRealtime(.4f);
        if (deathBurnSound != null) deathAudio.PlayOneShot(deathBurnSound, .7f);
        float burnFrameEnd = Time.unscaledTime;
        for (int i = DeathPrayerFrame + 1; i < deathFrames.Length; i++)
        {
            spriteRenderer.sprite = deathFrames[i];
            if (i == DeathAshFrame && deathAshSound != null) deathAudio.PlayOneShot(deathAshSound, .5f);
            burnFrameEnd += i >= DeathAshFrame ? .28f : .22f;
            while (Time.unscaledTime < burnFrameEnd) yield return null;
        }
        // Let the final ash disperse without leaving a visible standing corpse.
        for (float elapsed = 0; elapsed < .5f; elapsed += Time.unscaledDeltaTime)
        {
            spriteRenderer.color = new Color(1, 1, 1, 1f - Mathf.Clamp01(elapsed / .5f));
            yield return null;
        }
        spriteRenderer.enabled = false;
        // The input lock remains held as normal time resumes for the pickup's physical fall.
        GameTimeController.SetPaused(this, false);
        GrantDeathRewards();
        Vector3 returnFocus = player != null ? player.transform.position + Vector3.up : bossCenter;
        returnFocus.z = deathCamera.transform.position.z;
        yield return MoveDeathCamera(returnFocus, deathOriginalSize, 1.25f, false);
        RestoreDeathGameplay();
        yield return ShowChapterCompletion();
        RestoreDeathSequence();
        deathRoutine = null;
    }

    private IEnumerator ShowChapterCompletion()
    {
        var canvas = deathOverlay.GetComponent<Canvas>();
        canvas.sortingOrder = 9500;
        var scaler = deathOverlay.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = .5f;
        var background = deathOverlay.GetComponentInChildren<Image>();
        background.enabled = false;
        CreateChapterText("Chapter", "제1장 — 끝나지 않은 집념", -28, 22);
        CreateChapterText("Title", "적멸의 인도자", -70, 36);
        CreateChapterText("Epitaph", "방황하던 영혼에게 마침내 안식을 선사하였습니다.", -116, 24);
        var separator = new GameObject("Separator", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        separator.transform.SetParent(deathOverlay.transform, false);
        separator.color = new Color(1, 1, 1, .09f);
        separator.raycastTarget = false;
        separator.rectTransform.anchorMin = separator.rectTransform.anchorMax = new Vector2(.5f, 1);
        separator.rectTransform.sizeDelta = new Vector2(900, 1);
        separator.rectTransform.anchoredPosition = new Vector2(0, -150);
        CreateChapterText("Ending", "제1장 끝", -177, 22);
        for (float elapsed = 0; elapsed < .65f; elapsed += Time.unscaledDeltaTime)
        {
            deathShade.alpha = Mathf.SmoothStep(0, 1, elapsed / .65f);
            yield return null;
        }
        deathShade.alpha = 1;
        for (float elapsed = 0; elapsed < 4.5f; elapsed += Time.unscaledDeltaTime)
        {
            if (elapsed > 1f && UnityEngine.InputSystem.Keyboard.current?.spaceKey.wasPressedThisFrame == true) break;
            yield return null;
        }
        for (float elapsed = 0; elapsed < .65f; elapsed += Time.unscaledDeltaTime)
        {
            deathShade.alpha = 1f - Mathf.SmoothStep(0, 1, elapsed / .65f);
            yield return null;
        }
        deathShade.alpha = 0;
    }

    private void CreateChapterText(string name, string value, float y, float size)
    {
        var label = new GameObject(name, typeof(RectTransform), typeof(TMPro.TextMeshProUGUI)).GetComponent<TMPro.TMP_Text>();
        label.transform.SetParent(deathOverlay.transform, false);
        label.font = chapterEndFont != null ? chapterEndFont : TMPro.TMP_Settings.defaultFontAsset;
        label.text = value;
        label.fontSize = size;
        label.alignment = TMPro.TextAlignmentOptions.Center;
        label.color = new Color32(230, 225, 215, 255);
        label.outlineColor = Color.black;
        label.outlineWidth = .18f;
        label.raycastTarget = false;
        label.rectTransform.anchorMin = label.rectTransform.anchorMax = new Vector2(.5f, 1);
        label.rectTransform.sizeDelta = new Vector2(1200, 42);
        label.rectTransform.anchoredPosition = new Vector2(0, y);
    }

    private IEnumerator MoveDeathCamera(Vector3 destination, float size, float seconds, bool darken)
    {
        if (deathCamera == null) yield break;
        Vector3 start = deathCamera.transform.position;
        float fromSize = deathCamera.Lens.OrthographicSize;
        float shade = deathShade.alpha;
        for (float elapsed = 0; elapsed < seconds; elapsed += Time.unscaledDeltaTime)
        {
            float t = Mathf.SmoothStep(0, 1, Mathf.Clamp01(elapsed / seconds));
            deathCamera.transform.position = Vector3.Lerp(start, destination, t);
            deathCamera.Lens.OrthographicSize = Mathf.Lerp(fromSize, size, t);
            deathShade.alpha = Mathf.Lerp(shade, darken ? 1f : 0f, t);
            yield return null;
        }
        deathCamera.transform.position = destination;
        deathCamera.Lens.OrthographicSize = size;
        deathShade.alpha = darken ? 1f : 0f;
    }

    private void CreateDeathShade()
    {
        deathOverlay = new GameObject("Farewell Vignette", typeof(Canvas), typeof(CanvasGroup));
        var canvas = deathOverlay.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 800;
        deathShade = deathOverlay.GetComponent<CanvasGroup>();
        deathShade.alpha = 0;
        deathShade.blocksRaycasts = false;
        deathShadeTexture = new Texture2D(128, 128, TextureFormat.RGBA32, false);
        var pixels = new Color[128 * 128];
        for (int y = 0; y < 128; y++)
            for (int x = 0; x < 128; x++)
            {
                float distance = new Vector2((x - 63.5f) / 63.5f, (y - 63.5f) / 63.5f).magnitude;
                pixels[y * 128 + x] = new Color(0, 0, 0, Mathf.SmoothStep(0, .8f, Mathf.InverseLerp(.4f, 1.3f, distance)));
            }
        deathShadeTexture.SetPixels(pixels);
        deathShadeTexture.Apply();
        deathShadeSprite = Sprite.Create(deathShadeTexture, new Rect(0, 0, 128, 128), Vector2.one * .5f);
        var image = new GameObject("Shade", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        image.transform.SetParent(deathOverlay.transform, false);
        image.sprite = deathShadeSprite;
        image.raycastTarget = false;
        image.rectTransform.anchorMin = Vector2.zero;
        image.rectTransform.anchorMax = Vector2.one;
        image.rectTransform.offsetMin = image.rectTransform.offsetMax = Vector2.zero;
    }

    private void GrantDeathRewards()
    {
        if (deathRewardsGranted) return;
        deathRewardsGranted = true;
        CommonMonsterLoot.DropFor(this);
        base.OnDefeated();
        EasternFantasy.Quest.QuestManager.Instance?.AddProgress(defeatQuest);
    }

    protected override IEnumerator DeadAnimation()
    {
        while (deathRunning) yield return null;
        Destroy(gameObject);
    }

    private void RestoreDeathSequence()
    {
        if (!deathRunning) return;
        deathRunning = false;
        if (deathManager != null && deathManager.IsShowing(deathDialogue)) deathManager.EndDialogue();
        if (deathOwner == this) deathOwner = null;
        GameTimeController.SetPaused(this, false);
        if (deathRoutine != null) StopCoroutine(deathRoutine);
        deathRoutine = null;
        RestoreDeathGameplay();
        if (deathAudio != null)
        {
            deathAudio.Stop();
            Destroy(deathAudio);
            deathAudio = null;
        }
        if (deathOverlay != null) Destroy(deathOverlay);
        if (deathShadeSprite != null) Destroy(deathShadeSprite);
        if (deathShadeTexture != null) Destroy(deathShadeTexture);
    }
    private void RestoreDeathGameplay()
    {
        if (deathGameplayRestored) return;
        deathGameplayRestored = true;
        GameTimeController.SetPaused(this, false);
        if (deathCamera != null) Destroy(deathCamera.gameObject);
        if (deathBrain != null) deathBrain.IgnoreTimeScale = previousIgnoreTimeScale;
        if (deathPlayerAnimation != null)
        {
            deathPlayerAnimation.SetCinematicMovement(deathPlayerAnimation.FacingDirectionX, false);
            deathPlayerAnimation.enabled = playerAnimationEnabled;
        }
        if (deathPlayerAnimator != null)
        {
            deathPlayerAnimator.updateMode = playerAnimatorMode;
            deathPlayerAnimator.speed = deathPlayerSpeed;
        }
        playerController?.SetMovementLocked(playerMovementLocked);
        deathInput?.SetInputBlocked(this, false);
        foreach (var canvas in deathHiddenCanvases) if (canvas.Key != null) canvas.Key.enabled = canvas.Value;
        deathHiddenCanvases.Clear();
    }

}
