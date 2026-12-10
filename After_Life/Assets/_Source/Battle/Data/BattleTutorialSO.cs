using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Battle.Data
{
    [CreateAssetMenu(menuName = "After Life/Battle/Tutorial", fileName = "BattleTutorial")]
    public class BattleTutorialSO : ScriptableObject
    {
        [field: SerializeField] public UnitConfigSO Hero { get; private set; }
        [field: SerializeField] public List<BattleTutorialStep> Steps { get; private set; } = new List<BattleTutorialStep>();

        public bool IsConfigured => Hero != null && Hero.Team == BattleTeam.Heroes && Hero.IsConfigured &&
            Hero.BasicAttack != null && Hero.BasicAttack.NeedsTargetSelection && !Hero.BasicAttack.IsMultipleTarget &&
            Steps != null && Steps.Count > 0 && Steps.All(step => step != null && step.IsConfigured &&
                (step.Action != BattleTutorialAction.UseAbility || Hero.Skills.Contains(step.Ability)));
    }
}
