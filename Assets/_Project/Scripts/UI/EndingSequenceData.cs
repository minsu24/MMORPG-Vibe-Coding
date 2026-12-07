using System;
using TMPro;
using UnityEngine;

namespace EasternFantasy.UI
{
    [CreateAssetMenu(menuName = "Eastern Fantasy/Ending Sequence")]
    public sealed class EndingSequenceData : ScriptableObject
    {
        public enum CameraMotion { Still, ZoomIn, ZoomOut, PanRight, PanLeft }
        public enum EntryMotion { Fade, MoveLeft, MoveRight, MoveUp }
        public enum Atmosphere { None, GentleLight, OminousMist }
        public enum Completion { Credits, Title }

        [Serializable]
        public sealed class Shot
        {
            public string sceneName;
            public Sprite artwork;
            [Min(.1f)] public float duration = 5f;
            public CameraMotion motion;
            [Min(1f)] public float startScale = 1.08f;
            [Min(1f)] public float endScale = 1.02f;
            public Vector2 startFocus = new(.5f, .5f);
            public Vector2 endFocus = new(.5f, .5f);
            public EntryMotion entry;
            [Range(0f, 1f)] public float entryStrength = 1f;
            [Min(.1f)] public float entryDuration = .8f;
            public Atmosphere atmosphere;
            [TextArea(2, 5)] public string subtitle;
            [Min(0f)] public float subtitleStart = .3f;
            [Min(0f)] public float subtitleEnd = 4.8f;
            public EasternFantasy.Opening.OpeningSceneData.SubtitleCue[] subtitleCues =
                Array.Empty<EasternFantasy.Opening.OpeningSceneData.SubtitleCue>();
            [Min(0f)] public float fadeIn = .4f;
            [Min(0f)] public float fadeOut = .4f;
            public AudioClip narration;
            [Min(0f)] public float narrationAt = .35f;
            [Tooltip("Extend the shot if necessary so its narration finishes naturally.")]
            public bool fitNarration = true;
            public bool keepBgm = true;
            public AudioClip newBgm;
            [Range(0f, 1f)] public float bgmVolume = .16f;
            public AudioClip musicAccent;
            [Min(0f)] public float musicAccentAt;
            public bool enableSfx;
            public AudioClip sfx;
            [Min(0f)] public float sfxAt;
            public bool autoAdvance = true;

            public float PlaybackDuration => fitNarration && narration != null
                ? Mathf.Max(duration, narrationAt + narration.length + fadeOut + .15f)
                : Mathf.Max(.1f, duration);
        }

        public Shot[] scenes = Array.Empty<Shot>();
        public TMP_FontAsset font;
        public Material illustrationMaterial;
        public GameObject subtitlePrefab;
        public bool allowNextScene = true;
        [Header("Chapter completion screen")]
        public Sprite completionArtwork;
        public Sprite continueButtonSprite;
        public Vector2 continueButtonPosition = new(0, -326);
        public Vector2 continueButtonSize = new(520, 108);
        [Min(0f)] public float completionFadeSeconds = .65f;
        [Tooltip("Destination after the credits. Title replays always return to the title.")]
        public Completion completion = Completion.Credits;
    }
}
