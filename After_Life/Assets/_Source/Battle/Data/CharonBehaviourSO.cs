using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Battle.Data
{
    [CreateAssetMenu(menuName = "After Life/Battle/Charon Behaviour", fileName = "CharonBehaviour")]
    public class CharonBehaviourSO : EnemyBehaviourSO
    {
        [field: SerializeField, Min(1)] public int FirstMarkTurn { get; private set; } = 2;
        [field: SerializeField, Min(1)] public int CaptureDelay { get; private set; } = 2;
        [field: SerializeField] public UnitConfigSO PriorityHero { get; private set; }
        [field: SerializeField, Range(0, 100)] public int PriorityHeroChance { get; private set; } = 75;
        [field: SerializeField, Min(1)] public int DomeBasicHits { get; private set; } = 3;
        [field: SerializeField, Range(0, 100)] public int ReleaseHealthPercent { get; private set; } = 20;
        [field: SerializeField, Min(1)] public int ClosedDamagePercent { get; private set; } = 10;
        [field: SerializeField, Min(1)] public int SoulWindowDamagePercent { get; private set; } = 130;
        [field: SerializeField, Min(1)] public int SoulWindowCycles { get; private set; } = 2;
        [field: SerializeField, Min(1)] public int BoatWindowDamagePercent { get; private set; } = 100;
        [field: SerializeField, Min(1)] public int BoatWindowCycles { get; private set; } = 1;
        [field: SerializeField, Min(1)] public int BoatSkipAttacks { get; private set; } = 1;
        [field: SerializeField, Min(1)] public int AfterWindowDelay { get; private set; } = 1;
        [field: SerializeField, Min(1)] public int MarkedDeathDelay { get; private set; } = 2;
        [field: SerializeField, Min(1)] public int BoatTravelTurns { get; private set; } = 3;
        [field: SerializeField] public UnitConfigSO Boat { get; private set; }
        [field: SerializeField] public UnitConfigSO Dome { get; private set; }
        [field: SerializeField] public List<UnitConfigSO> Passengers { get; private set; } = new List<UnitConfigSO>();
        [field: SerializeField] public AbilityConfigSO PaddleAttack { get; private set; }

        public override bool IsConfigured => FirstMarkTurn > 0 && CaptureDelay > 0 && DomeBasicHits > 0 &&
            PriorityHeroChance >= 0 && PriorityHeroChance <= 100 && ReleaseHealthPercent >= 0 && ReleaseHealthPercent <= 100 &&
            ClosedDamagePercent > 0 && SoulWindowDamagePercent > 0 && SoulWindowCycles > 0 &&
            BoatWindowDamagePercent > 0 && BoatWindowCycles > 0 && BoatSkipAttacks > 0 && AfterWindowDelay > 0 &&
            MarkedDeathDelay > 0 && BoatTravelTurns > 0 && Boat != null && Boat.IsStructure && Boat.IsConfigured &&
            Dome != null && Dome.IsStructure && Dome.IsConfigured && Boat.Team == BattleTeam.Enemies && Dome.Team == BattleTeam.Enemies &&
            Passengers != null && Passengers.Count > 0 && Passengers.All(unit => unit != null && !unit.IsStructure && unit.Team == BattleTeam.Enemies && unit.IsConfigured) &&
            PaddleAttack != null && PaddleAttack.IsConfigured;

        public override EnemyBehaviour CreateBehaviour() => new CharonBehaviour(this);
    }
}
