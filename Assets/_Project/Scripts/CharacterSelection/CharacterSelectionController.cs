using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace EasternFantasy.CharacterSelection
{
    [DisallowMultipleComponent]
    public sealed class CharacterSelectionController : MonoBehaviour
    {
        [SerializeField] private CharacterSelectionCard[] cards;
        [SerializeField] private TMP_Text classNameText;
        [SerializeField] private TMP_Text roleText;
        [SerializeField] private TMP_Text descriptionText;
        [SerializeField] private TMP_Text statsText;
        [SerializeField] private TMP_Text statusText;
        [SerializeField] private string gameplaySceneName = "MovementPrototype";
        [SerializeField] private string mainMenuSceneName = "MainScreen";
        private Texture2D summaryTexture;
        private Sprite summarySprite;

        private void Start()
        {
            foreach (var root in gameObject.scene.GetRootGameObjects())
            foreach (var button in root.GetComponentsInChildren<Button>(true))
            {
                if (button.name != "BackButton") continue;
                var label = button.GetComponentInChildren<TMP_Text>(true);
                if (label != null) EasternFantasy.UI.OrnateCornerButton.Apply(button, label);
            }
            if (statusText == null)
                statusText = classNameText.transform.parent.Find("Status")?.GetComponent<TMP_Text>();
            ArrangeLayout();
            foreach (CharacterSelectionCard card in cards)
                if (card != null)
                    card.Initialize(this);

            if (cards.Length > 0 && cards[0] != null)
                ShowDetails(cards[0].Definition);
        }

        private void ArrangeLayout()
        {
            // Leave the authored card placement and artwork unchanged.
            var details = classNameText.transform.parent as RectTransform;
            if (details == null) return;
            Place(details, new Vector2(0f, -435f), new Vector2(1760f, 170f));
            var summary = new GameObject("Class Summary Background", typeof(RectTransform), typeof(Image));
            summary.transform.SetParent(details, false);
            summary.transform.SetAsFirstSibling();
            Place((RectTransform)summary.transform, new Vector2(-655f, -3f), new Vector2(300f, 154f));
            var summaryImage = summary.GetComponent<Image>();
            const int width = 128, height = 64;
            summaryTexture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            summaryTexture.wrapMode = TextureWrapMode.Clamp;
            summaryTexture.filterMode = FilterMode.Bilinear;
            var pixels = new Color[width * height];
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    float horizontal = Mathf.Abs(2f * x / (width - 1) - 1f);
                    float vertical = Mathf.Abs(2f * y / (height - 1) - 1f);
                    float alpha = (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.35f, 1f, horizontal)))
                        * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.35f, 1f, vertical))) * .93f;
                    pixels[y * width + x] = new Color(.88f, .82f, .69f, alpha);
                }
            }
            summaryTexture.SetPixels(pixels);
            summaryTexture.Apply(false, true);
            summarySprite = Sprite.Create(summaryTexture, new Rect(0, 0, width, height), new Vector2(.5f, .5f));
            summaryImage.sprite = summarySprite;
            summaryImage.raycastTarget = false;
            Place(classNameText.rectTransform, new Vector2(-655f, 24f), new Vector2(210f, 58f));
            Place(roleText.rectTransform, new Vector2(-655f, -30f), new Vector2(210f, 38f));
            Place(descriptionText.rectTransform, new Vector2(-230f, 0f), new Vector2(600f, 140f));
            Place(statsText.rectTransform, new Vector2(465f, 23f), new Vector2(680f, 78f));
            Place(statusText.rectTransform, new Vector2(465f, -48f), new Vector2(680f, 40f));
            classNameText.alignment = roleText.alignment = TextAlignmentOptions.Center;
            classNameText.margin = roleText.margin = Vector4.zero;
            Fit(descriptionText, 25f, 25f);
            Fit(statsText, 25f, 23f);
            Fit(statusText, 27f, 25f);
            descriptionText.alignment = TextAlignmentOptions.MidlineLeft;
            descriptionText.lineSpacing = 8f;
            statsText.lineSpacing = 12f;
            descriptionText.color = statsText.color = statusText.color = new Color(.10f, .065f, .035f);
            descriptionText.fontStyle = FontStyles.Bold;
            statsText.fontStyle = FontStyles.Bold;
        }
        private static void Place(RectTransform rect, Vector2 position, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f);
            rect.localScale = Vector3.one; rect.anchoredPosition = position; rect.sizeDelta = size;
        }
        private void OnDestroy()
        {
            if (summarySprite != null) Destroy(summarySprite);
            if (summaryTexture != null) Destroy(summaryTexture);
        }
        private static void Fit(TMP_Text text, float maximum, float minimum)
        {
            text.enableAutoSizing = true; text.fontSizeMax = maximum; text.fontSizeMin = minimum;
            text.margin = Vector4.zero;
        }

        public void ShowDetails(CharacterClassDefinition definition)
        {
            if (definition == null)
                return;

            classNameText.text = definition.DisplayName;
            roleText.text = definition.CombatRole;
            descriptionText.text = definition.Description;
            statsText.text =
                $"공격력  {BuildStat(definition.Attack)}    " +
                $"방어력  {BuildStat(definition.Defense)}\n" +
                $"기동성  {BuildStat(definition.Mobility)}    " +
                $"사거리  {BuildStat(definition.Range)}";

            statusText.text = definition.CombatHint;
        }

        public void SelectClass(CharacterClassDefinition definition)
        {
            if (definition == null || PortalSceneTransition.IsTransitioning)
                return;

            ShowDetails(definition);
            if (!definition.Playable)
                return;

            EasternFantasy.Saving.SaveGameService.PrepareSelection();
            EasternFantasy.UI.UIFeedbackAudio.Play(EasternFantasy.UI.UIFeedbackCue.Confirm);
            CharacterSelectionState.CreateOrSelect(definition.ClassId);
            Time.timeScale = 1f;
            if (!Opening.OpeningCutsceneManager.TryPlayBeforeGameplay(gameplaySceneName))
                PortalSceneTransition.TryLoad(gameplaySceneName, null, showLoadingScreen: true);
        }

        public void ReturnToMainMenu()
        {
            if (PortalSceneTransition.IsTransitioning) return;
            SceneManager.LoadScene(mainMenuSceneName);
        }

        private static string BuildStat(int value)
        {
            value = Mathf.Clamp(value, 1, 5);
            return new string('●', value) + new string('○', 5 - value);
        }
    }
}
