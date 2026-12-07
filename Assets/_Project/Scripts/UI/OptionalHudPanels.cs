using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace EasternFantasy.UI
{
    internal static class OptionalHudPanels
    {
        private static readonly HashSet<object> encounterHiders = new();
        public static bool EncounterHidden => encounterHiders.Count > 0
            || (EasternFantasy.Dialogue.DialogueManager.Instance != null
                && EasternFantasy.Dialogue.DialogueManager.Instance.IsDialogueActive);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset() => encounterHiders.Clear();

        public static void SetEncounterHidden(object owner, bool hidden)
        {
            if (owner == null) return;
            if (hidden) encounterHiders.Add(owner);
            else encounterHiders.Remove(owner);
        }

        public static bool CanToggle
        {
            get
            {
                if (EncounterHidden || GameplayHudVisibility.IsMenuScene || SceneLoadingScreen.IsVisible
                    || SettingsMenuController.BlocksGameplayShortcuts || Time.timeScale <= 0f) return false;
                var selected = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
                return selected == null || (selected.GetComponent<TMP_InputField>() == null
                    && selected.GetComponent<InputField>() == null);
            }
        }
    }
}
