using Features.Battle.Model;
using UnityEngine;

namespace Features.Battle.Data
{
    public abstract class DamageFormulaSO : ScriptableObject
    {
        public abstract int Calculate(BattleUnit user, BattleUnit target);
    }
}
