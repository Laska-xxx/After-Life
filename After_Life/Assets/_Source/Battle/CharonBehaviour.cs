using System;
using System.Collections.Generic;
using System.Linq;
using Battle.Data;

namespace Battle
{
    public enum CharonPhase
    {
        WaitingForMark,
        Marked,
        Captured,
        SoulWindow,
        WaitingForBoat,
        Sailing,
        BoatWindow,
        Finished
    }

    public class CharonBehaviour : EnemyBehaviour
    {
        private readonly CharonBehaviourSO _settings;
        private readonly List<BattleUnit> _passengers = new List<BattleUnit>();
        private int _turns;
        private int _nextMechanicTurn;
        private int _captureTurn;
        private int _windowUntilCycle;
        private int _boatTurnsRemaining;
        private int _skipAttacks;

        public CharonPhase Phase { get; private set; }
        public BattleUnit MarkedHero { get; private set; }
        public BattleUnit Captive { get; private set; }
        public BattleUnit Boat { get; private set; }
        public BattleUnit Dome { get; private set; }
        public IReadOnlyList<BattleUnit> Passengers => _passengers.AsReadOnly();

        public CharonBehaviour(CharonBehaviourSO settings)
        {
            _settings = settings;
            _nextMechanicTurn = settings.FirstMarkTurn;
        }

        public override void Initialize(BattleController battle, BattleUnit unit) => unit.DamageTakenPercent = _settings.ClosedDamagePercent;

        public override AbilityConfigSO ChooseAbility(BattleController battle, BattleUnit unit, int cycle) =>
            Captive != null ? _settings.PaddleAttack : battle.GetConfig(unit).BasicAttack;

        public override bool BeforeTurn(BattleController battle, BattleUnit unit)
        {
            _turns++;
            UpdateState(battle, unit);
            if (_skipAttacks > 0)
            {
                _skipAttacks--;
                battle.AddLog("Харон пропускает атаку после остановки лодки.");
                return true;
            }
            if (Phase == CharonPhase.WaitingForMark && _turns >= _nextMechanicTurn)
            {
                StartMark(battle);
                return true;
            }
            if (Phase == CharonPhase.Marked && _turns >= _captureTurn)
            {
                Capture(battle);
                return true;
            }
            if (Phase == CharonPhase.WaitingForBoat && _turns >= _nextMechanicTurn)
            {
                StartBoat(battle);
                return true;
            }
            if (Phase == CharonPhase.Sailing && --_boatTurnsRemaining == 0)
            {
                Phase = CharonPhase.WaitingForMark;
                _nextMechanicTurn = _turns + _settings.AfterWindowDelay;
                Boat.TakeDamage(Boat.CurrentHealth);
                foreach (var passenger in _passengers) battle.LandUnit(passenger);
                battle.AddLog("Лодка достигла берега. Выжившие пассажиры вступают в бой со следующего цикла.");
            }
            return false;
        }

        public override void UpdateState(BattleController battle, BattleUnit unit)
        {
            if (Phase == CharonPhase.Finished) return;
            if (!unit.IsAlive)
            {
                Phase = CharonPhase.Finished;
                if (Captive != null) Captive.IsCaptured = false;
                Captive = null;
                MarkedHero = null;
                foreach (var enemy in battle.Model.Units.Where(target => target.Team == BattleTeam.Enemies && target.IsAlive))
                    enemy.TakeDamage(enemy.CurrentHealth);
                return;
            }
            if (MarkedHero != null && !MarkedHero.IsAlive)
            {
                MarkedHero = null;
                Phase = CharonPhase.WaitingForMark;
                _nextMechanicTurn = _turns + _settings.MarkedDeathDelay;
                battle.AddLog("Помеченный герой погиб. Харон готовит новую метку.");
            }
            if (Captive != null && !Captive.IsAlive)
            {
                Captive.IsCaptured = false;
                Captive = null;
                Dome.TakeDamage(Dome.CurrentHealth);
                Phase = CharonPhase.WaitingForMark;
                _nextMechanicTurn = _turns + _settings.MarkedDeathDelay;
            }
            if (Phase == CharonPhase.Captured && Dome != null && !Dome.IsAlive)
                Release(battle, unit);
            if (Phase == CharonPhase.Sailing && (!Boat.IsAlive || _passengers.All(passenger => !passenger.IsAlive)))
            {
                Phase = CharonPhase.BoatWindow;
                Boat.TakeDamage(Boat.CurrentHealth);
                foreach (var passenger in _passengers) passenger.TakeDamage(passenger.CurrentHealth);
                OpenWindow(battle, unit, _settings.BoatWindowDamagePercent, _settings.BoatWindowCycles);
                _skipAttacks = _settings.BoatSkipAttacks;
                battle.AddLog("Лодка остановлена. Харон уязвим и пропускает следующую атаку.");
            }
            if ((Phase == CharonPhase.SoulWindow || Phase == CharonPhase.BoatWindow) && battle.Cycle >= _windowUntilCycle)
            {
                Phase = Phase == CharonPhase.SoulWindow ? CharonPhase.WaitingForBoat : CharonPhase.WaitingForMark;
                unit.DamageTakenPercent = _settings.ClosedDamagePercent;
                _nextMechanicTurn = _turns + _settings.AfterWindowDelay;
            }
        }

        private void StartMark(BattleController battle)
        {
            var heroes = battle.Model.Units.Where(unit => unit.Team == BattleTeam.Heroes && unit.IsTargetable).ToArray();
            if (heroes.Length == 0) return;
            var priority = heroes.FirstOrDefault(unit => battle.GetConfig(unit) == _settings.PriorityHero);
            if (priority != null && (heroes.Length == 1 || battle.Roll(100) < _settings.PriorityHeroChance))
                MarkedHero = priority;
            else
            {
                var others = heroes.Where(unit => unit != priority).ToArray();
                MarkedHero = others[battle.Roll(others.Length)];
            }
            _captureTurn = _turns + _settings.CaptureDelay;
            Phase = CharonPhase.Marked;
            battle.AddLog($"Харон помечает {battle.GetUnitName(MarkedHero)}. Захват через {_settings.CaptureDelay} хода Харона.");
        }

        private void Capture(BattleController battle)
        {
            Captive = MarkedHero;
            MarkedHero = null;
            var freeHero = battle.Model.Units.FirstOrDefault(unit => unit.Team == BattleTeam.Heroes && unit.IsAlive && unit != Captive);
            var domeTarget = _settings.Dome.CreateUnit();
            int health = freeHero != null ? Math.Max(1, checked(_settings.DomeBasicHits * battle.GetBasicDamage(freeHero, domeTarget))) : 1;
            Dome = battle.AddUnit(_settings.Dome, health: health);
            Captive.IsCaptured = true;
            Phase = CharonPhase.Captured;
            battle.AddLog($"{battle.GetUnitName(Captive)} под куполом. Прочность: {health}.");
        }

        private void Release(BattleController battle, BattleUnit boss)
        {
            var hero = Captive;
            Captive = null;
            hero.IsCaptured = false;
            int penalty = (int)((long)hero.MaxHealth * _settings.ReleaseHealthPercent / 100);
            hero.TakeDamage(Math.Min(penalty, Math.Max(0, hero.CurrentHealth - 1)));
            battle.GiveExtraTurn(hero);
            Phase = CharonPhase.SoulWindow;
            OpenWindow(battle, boss, _settings.SoulWindowDamagePercent, _settings.SoulWindowCycles);
            battle.AddLog($"{battle.GetUnitName(hero)} освобождён, теряет до {penalty} HP и получает дополнительный ход.");
        }

        private void StartBoat(BattleController battle)
        {
            _passengers.Clear();
            Boat = battle.AddUnit(_settings.Boat);
            foreach (var config in _settings.Passengers) _passengers.Add(battle.AddUnit(config, true));
            _boatTurnsRemaining = _settings.BoatTravelTurns;
            Phase = CharonPhase.Sailing;
            battle.AddLog($"Харон вызывает лодку. До берега: {_boatTurnsRemaining} хода Харона.");
        }

        private void OpenWindow(BattleController battle, BattleUnit boss, int percent, int cycles)
        {
            boss.DamageTakenPercent = percent;
            _windowUntilCycle = battle.Cycle + cycles;
        }

        public override string GetTargetInfo(BattleUnit target)
        {
            if (target == MarkedHero) return $"Метка души · через {Math.Max(0, _captureTurn - _turns)} хода";
            if (target == Captive) return "Под куполом · герой не ходит и недоступен как цель";
            if (target == Dome && target.IsAlive) return "Разбейте купол, чтобы освободить героя";
            if (target == Boat && target.IsAlive) return $"До берега: {_boatTurnsRemaining} хода Харона";
            return string.Empty;
        }

        public override string GetIntent(BattleController battle, BattleUnit unit, int cycle)
        {
            string resistance = $"Получаемый урон: {unit.DamageTakenPercent}%";
            return Phase switch
            {
                CharonPhase.WaitingForMark => $"{resistance}\nМетка через {Math.Max(0, _nextMechanicTurn - _turns)} хода Харона",
                CharonPhase.Marked => $"{resistance}\nЗахват: {battle.GetUnitName(MarkedHero)} · через {Math.Max(0, _captureTurn - _turns)} хода",
                CharonPhase.Captured => $"{resistance}\nКупол: {Dome.CurrentHealth}/{Dome.MaxHealth} · удар веслом",
                CharonPhase.SoulWindow or CharonPhase.BoatWindow => $"{resistance}\nОкно урона: {Math.Max(0, _windowUntilCycle - battle.Cycle)} цикл.",
                CharonPhase.WaitingForBoat => $"{resistance}\nСледующая механика: лодка",
                CharonPhase.Sailing => $"{resistance}\nЛодка: {_boatTurnsRemaining} хода до берега",
                _ => string.Empty
            };
        }
    }
}
