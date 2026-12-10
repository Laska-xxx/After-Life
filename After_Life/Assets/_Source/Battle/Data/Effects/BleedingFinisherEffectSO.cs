using System.Linq;
using UnityEngine;

namespace Battle.Data
{
    [CreateAssetMenu(menuName = "After Life/Battle/Effects/Bleeding Finisher", fileName = "BleedingFinisherEffect")]
    public class BleedingFinisherEffectSO : AbilityEffectSO
    {
        [field: SerializeField, Min(0)] public int AmplificationPercent { get; private set; } = 20;
        [field: SerializeField, Range(0, 100)] public int TransferPercent { get; private set; } = 50;
        public override bool IsConfigured => base.IsConfigured && AmplificationPercent >= 0 && TransferPercent >= 0 && TransferPercent <= 100;
        public override bool CanApply(AbilityContext context, BattleUnit target) => context.IsLastHit && target.HasBleeding;

        public override void Apply(AbilityContext context, BattleUnit target)
        {
            target.AmplifyBleeding(AmplificationPercent);
            if (target.IsAlive)
            {
                context.Battle.AddLog($"{context.Battle.GetUnitName(target)}: урон кровотечения +{AmplificationPercent}%");
                return;
            }
            var candidates = context.Battle.Model.Units.Where(unit => unit.IsAlive && unit.Team != context.User.Team).ToArray();
            int count = target.Bleeding.Count * TransferPercent / 100;
            if (candidates.Length == 0 || count == 0) return;
            var recipient = candidates[context.Random.Next(candidates.Length)];
            foreach (var stack in target.Bleeding.Take(count)) recipient.AddBleeding(stack.Copy());
            context.Battle.AddLog($"{context.Battle.GetUnitName(recipient)}: перенесено {count} стак. кровотечения");
        }
    }
}
