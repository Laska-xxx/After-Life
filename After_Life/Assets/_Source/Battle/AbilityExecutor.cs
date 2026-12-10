using System;
using System.Collections.Generic;
using System.Linq;
using Battle.Data;

namespace Battle
{
    public enum AbilityExecutionResult
    {
        Unavailable,
        Preparing,
        Completed
    }

    public class AbilityExecutor
    {
        private readonly DamageCalculator _damageCalculator;
        private readonly Random _random;

        public AbilityExecutor(DamageCalculator damageCalculator, Random random)
        {
            _damageCalculator = damageCalculator ?? throw new ArgumentNullException(nameof(damageCalculator));
            _random = random ?? throw new ArgumentNullException(nameof(random));
        }

        public IReadOnlyList<BattleUnit> GetValidTargets(BattleModel model, BattleUnit user, AbilityConfigSO ability)
        {
            return model.Units.Where(unit => unit.IsTargetable && (ability.Target switch
            {
                AbilityTarget.Self => unit == user,
                AbilityTarget.SingleAlly or AbilityTarget.AllAllies or AbilityTarget.MultipleAllies => unit.Team == user.Team,
                _ => unit.Team != user.Team
            })).ToArray();
        }

        public bool CanUse(BattleController battle, AbilityState state)
        {
            if (!state.Owner.CanAct || !state.Config.IsConfigured || !state.IsReady(battle.Cycle) ||
                battle.GetAbilities(state.Owner).Any(other => other.IsPreparing))
                return false;
            var targets = GetValidTargets(battle.Model, state.Owner, state.Config);
            return targets.Count > 0 && HasApplicableEffect(battle, state, targets);
        }

        public bool CanExecute(BattleController battle, AbilityState state, IReadOnlyList<BattleUnit> selected)
        {
            if (!CanUse(battle, state)) return false;
            var targets = ResolveTargets(battle.Model, state, selected);
            return targets.Count > 0 && HasApplicableEffect(battle, state, targets);
        }

        public AbilityExecutionResult TryExecute(BattleController battle, AbilityState state, IReadOnlyList<BattleUnit> selected)
        {
            if (!CanExecute(battle, state, selected)) return AbilityExecutionResult.Unavailable;
            var targets = ResolveTargets(battle.Model, state, selected);
            if (state.Config.PreparationTurns > 0)
            {
                state.StartPreparation(targets);
                battle.AddLog($"{battle.GetUnitName(state.Owner)}: {PreparationText(state.Config)}");
                return AbilityExecutionResult.Preparing;
            }
            return Apply(battle, state, targets);
        }

        public AbilityExecutionResult ContinuePreparation(BattleController battle, AbilityState state)
        {
            if (!state.AdvancePreparation())
            {
                battle.AddLog($"{battle.GetUnitName(state.Owner)}: {PreparationText(state.Config)}");
                return AbilityExecutionResult.Preparing;
            }
            var selected = state.PreparedTargets.Where(unit => unit.IsTargetable).ToArray();
            state.ClearPreparation();
            var targets = ResolveTargets(battle.Model, state, selected);
            if (targets.Count == 0 || !HasApplicableEffect(battle, state, targets))
            {
                battle.AddLog($"{state.Config.DisplayName}: подходящих целей больше нет.");
                return AbilityExecutionResult.Unavailable;
            }
            return Apply(battle, state, targets);
        }

        public string GetPreparationIntent(AbilityState state) => PreparationText(state.Config);

        private static string PreparationText(AbilityConfigSO ability) => string.IsNullOrWhiteSpace(ability.PreparationText)
            ? $"Подготовка: {ability.DisplayName}" : ability.PreparationText;

        private IReadOnlyList<BattleUnit> ResolveTargets(BattleModel model, AbilityState state, IReadOnlyList<BattleUnit> selected)
        {
            var valid = GetValidTargets(model, state.Owner, state.Config);
            if (!state.Config.NeedsTargetSelection) return valid;
            int limit = state.Config.IsMultipleTarget ? state.Config.MaxTargets : 1;
            if (selected == null || selected.Count == 0 || selected.Count > limit ||
                selected.Distinct().Count() != selected.Count || selected.Any(unit => !valid.Contains(unit)))
                return Array.Empty<BattleUnit>();
            return selected.ToArray();
        }

        private bool HasApplicableEffect(BattleController battle, AbilityState state, IReadOnlyList<BattleUnit> targets)
        {
            var context = new AbilityContext(battle, state.Owner, _damageCalculator, _random, state.Config);
            return state.Config.Effects.Any(effect => EffectCandidates(context, effect, targets).Any());
        }

        private AbilityExecutionResult Apply(BattleController battle, AbilityState state, IReadOnlyList<BattleUnit> initialTargets)
        {
            var targets = initialTargets;
            if (state.Config.Target == AbilityTarget.SingleEnemy && state.Config.Effects.Any(effect => effect is DamageEffectSO) &&
                state.Owner.HasConfusion && _random.NextDouble() < state.Owner.WrongTargetChance)
            {
                var alternatives = battle.Model.Units.Where(unit => unit.IsTargetable && !unit.IsStructure && unit != targets[0]).ToArray();
                if (alternatives.Length > 0)
                {
                    targets = new[] { alternatives[_random.Next(alternatives.Length)] };
                    battle.AddLog($"Растерянность: {battle.GetUnitName(state.Owner)} атакует {battle.GetUnitName(targets[0])}");
                }
            }
            var context = new AbilityContext(battle, state.Owner, _damageCalculator, _random, state.Config);
            battle.AddLog($"{battle.GetUnitName(state.Owner)}: {state.Config.DisplayName}");
            for (int hit = 0; hit < state.Config.HitCount && state.Owner.IsAlive; hit++)
            {
                context.HitIndex = hit;
                foreach (var effect in state.Config.Effects)
                {
                    var candidates = EffectCandidates(context, effect, targets).ToArray();
                    if (effect.Target == EffectTarget.RandomSelectedTarget && candidates.Length > 0)
                        candidates = new[] { candidates[_random.Next(candidates.Length)] };
                    foreach (var target in candidates)
                    {
                        if (!effect.CanApply(context, target)) continue;
                        if (effect.Chance < 1f && _random.NextDouble() >= effect.Chance) continue;
                        effect.Apply(context, target);
                    }
                }
            }
            state.MarkUsed(battle.Cycle);
            return AbilityExecutionResult.Completed;
        }

        private static IEnumerable<BattleUnit> EffectCandidates(AbilityContext context, AbilityEffectSO effect, IReadOnlyList<BattleUnit> targets)
        {
            var candidates = effect.Target == EffectTarget.User ? new[] { context.User } : targets;
            return candidates.Where(target => effect.CanApply(context, target));
        }
    }
}
