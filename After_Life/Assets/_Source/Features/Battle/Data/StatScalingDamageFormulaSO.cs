using System;
using Features.Battle.Model;
using UnityEngine;

namespace Features.Battle.Data
{
    public enum DamageStatSource
    {
        User,
        Target
    }

    public enum DamageStat
    {
        Attack,
        Defense,
        MaxHealth
    }

    [CreateAssetMenu(menuName = "After Life/Battle/Damage Formula/Stat Scaling", fileName = "DamageFormula")]
    public class StatScalingDamageFormulaSO : DamageFormulaSO
    {
        [field: SerializeField] public DamageStatSource Source { get; private set; }
        [field: SerializeField] public DamageStat Stat { get; private set; }
        [field: SerializeField, Min(0)] public int Percentage { get; private set; } = 100;

        public override int Calculate(BattleUnit user, BattleUnit target)
        {
            if (user == null)
                throw new ArgumentNullException(nameof(user));
            if (target == null)
                throw new ArgumentNullException(nameof(target));
            if (Percentage < 0)
                throw new InvalidOperationException("Процент урона не может быть отрицательным.");

            var source = Source switch
            {
                DamageStatSource.User => user,
                DamageStatSource.Target => target,
                _ => throw new InvalidOperationException("Неизвестный источник характеристики.")
            };

            int value = Stat switch
            {
                DamageStat.Attack => source.Attack,
                DamageStat.Defense => source.Defense,
                DamageStat.MaxHealth => source.MaxHealth,
                _ => throw new InvalidOperationException("Неизвестная характеристика урона.")
            };

            // Целочисленное деление округляет вниз без погрешности float.
            return checked((int)((long)value * Percentage / 100));
        }
    }
}
