using System;
using UnityEngine;

namespace Battle.Data
{
    public enum BattleTutorialAction
    {
        Continue,
        ChooseAttack,
        ChooseTarget,
        OpenSkills,
        UseAbility
    }

    [Serializable]
    public class BattleTutorialStep
    {
        [field: SerializeField] public string Title { get; private set; }
        [field: SerializeField, TextArea] public string Text { get; private set; }
        [field: SerializeField] public BattleTutorialAction Action { get; private set; }
        [field: SerializeField] public string HighlightElement { get; private set; }
        [field: SerializeField] public AbilityConfigSO Ability { get; private set; }

        public bool IsConfigured => !string.IsNullOrWhiteSpace(Title) && !string.IsNullOrWhiteSpace(Text) &&
            Enum.IsDefined(typeof(BattleTutorialAction), Action) &&
            (Action != BattleTutorialAction.UseAbility || Ability != null && Ability.IsConfigured);
    }
}
