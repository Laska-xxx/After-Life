using System.Linq;
using Battle.Data;

namespace Battle
{
    public class BattleTutorial
    {
        private readonly BattleController _battle;
        private readonly BattleTutorialSO _config;
        private BattleUnit _hero;
        private bool _started;
        private bool _interrupted;

        public int StepIndex { get; private set; }
        public int StepCount => _config.Steps.Count;
        public bool IsCompleted => _started && StepIndex >= StepCount;
        public bool IsActive => _started && !_interrupted && !IsCompleted && _battle.Phase != BattlePhase.Finished;
        public BattleTutorialStep CurrentStep => StepIndex < StepCount ? _config.Steps[StepIndex] : null;
        public bool IsWaitingForHero => IsActive && CurrentStep.Action != BattleTutorialAction.Continue && _battle.CurrentUnit != _hero;
        public bool IsBlocking => IsActive && !IsWaitingForHero;
        public bool CanContinue => IsBlocking && CurrentStep.Action == BattleTutorialAction.Continue;
        public bool CanOpenSkills => !IsBlocking || CurrentStep.Action == BattleTutorialAction.OpenSkills ||
            CurrentStep.Action == BattleTutorialAction.UseAbility;
        public bool CanChooseTarget => !IsBlocking || CurrentStep.Action == BattleTutorialAction.ChooseTarget ||
            CurrentStep.Action == BattleTutorialAction.UseAbility;

        public BattleTutorial(BattleController battle, BattleTutorialSO config)
        {
            _battle = battle;
            _config = config;
        }

        public bool CanChooseAbility(AbilityConfigSO ability)
        {
            if (!IsBlocking) return true;
            return CurrentStep.Action switch
            {
                BattleTutorialAction.ChooseAttack => ability == _config.Hero.BasicAttack,
                BattleTutorialAction.UseAbility => ability == CurrentStep.Ability,
                _ => false
            };
        }

        internal void Reset()
        {
            StepIndex = 0;
            _hero = _battle.Model.Units.FirstOrDefault(unit => _battle.GetConfig(unit) == _config.Hero);
            _interrupted = _hero == null;
            _started = true;
        }

        internal void Refresh()
        {
            if (_hero != null && !_hero.IsAlive) _interrupted = true;
        }

        internal bool Continue()
        {
            if (!CanContinue) return false;
            StepIndex++;
            return true;
        }

        internal void OnSkillsOpened()
        {
            if (IsBlocking && CurrentStep.Action == BattleTutorialAction.OpenSkills) StepIndex++;
        }

        internal void OnAbilityChosen(AbilityConfigSO ability)
        {
            if (IsBlocking && CurrentStep.Action == BattleTutorialAction.ChooseAttack && ability == _config.Hero.BasicAttack)
                StepIndex++;
        }

        internal void OnAbilityUsed(BattleUnit user, AbilityConfigSO ability)
        {
            if (!IsActive || user != _hero) return;
            if (CurrentStep.Action == BattleTutorialAction.ChooseTarget && ability == _config.Hero.BasicAttack ||
                CurrentStep.Action == BattleTutorialAction.UseAbility && ability == CurrentStep.Ability)
                StepIndex++;
        }

        internal void OnTargetSelectionCancelled()
        {
            if (IsBlocking && CurrentStep.Action == BattleTutorialAction.ChooseTarget && StepIndex > 0 &&
                _config.Steps[StepIndex - 1].Action == BattleTutorialAction.ChooseAttack)
                StepIndex--;
        }
    }
}
