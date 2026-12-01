using System.Collections.Generic;
using UnityEngine;
using EasternFantasy.Dialogue;

public partial class MON_Goblin : EnemyController
{
    [SerializeField] private DialogueSequence defeatedDialogue;
    [Tooltip("Stable ID for this goblin encounter within its scene. Use a different ID for each encounter.")]
    [SerializeField] private string encounterId = "tutorial-goblin";

    private static readonly HashSet<string> defeatedEncounters = new HashSet<string>();
    private string EncounterKey => SceneStateIdentity.Key(gameObject.scene) + ":" + encounterId;
    private bool hudEncounterEngaged;
    public bool WasDefeatedThisSession => defeatedEncounters.Contains(EncounterKey);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetSession() => defeatedEncounters.Clear();

    private void Start()
    {
        if (!WasDefeatedThisSession) return;
        // Keep scene references intact for the portal, without rewards or defeat dialogue.
        HP = 0f;
        gameObject.SetActive(false);
    }

    protected override void MonsterAbility()
    {
        TryBeginLeapAttack();
    }

    private void LateUpdate()
    {
        if (HasLivingPlayer && (CanDetectLivingPlayer() || HP < maxHP)) hudEncounterEngaged = true;
        EasternFantasy.UI.OptionalHudPanels.SetEncounterHidden(this,
            hudEncounterEngaged && HasLivingPlayer && HP > 0f);
    }

    protected override void OnDefeated()
    {
        EasternFantasy.UI.OptionalHudPanels.SetEncounterHidden(this, false);
        FinishLeapAttack(false);
        defeatedEncounters.Add(EncounterKey);
        base.OnDefeated();
        if (defeatedDialogue != null && DialogueManager.Instance != null)
            DialogueManager.Instance.StartDialogue(defeatedDialogue);
        
    }

    protected override void OnDisable()
    {
        EasternFantasy.UI.OptionalHudPanels.SetEncounterHidden(this, false);
        hudEncounterEngaged = false;
        FinishLeapAttack(false);
        base.OnDisable();
    }
}
