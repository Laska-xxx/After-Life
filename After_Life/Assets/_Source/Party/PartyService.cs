using System;
using System.Collections.Generic;
using Battle;
using Battle.Data;

namespace Party
{
    public class PartyService
    {
        public const int MaxMembers = 4;

        private readonly List<UnitConfigSO> _members = new List<UnitConfigSO>();

        public event Action<UnitConfigSO> MemberAdded;
        public IReadOnlyList<UnitConfigSO> Members { get; }

        public PartyService(UnitConfigSO startingHero)
        {
            if (startingHero == null || startingHero.Team != BattleTeam.Heroes)
                throw new ArgumentException("Начальный участник отряда должен быть героем.", nameof(startingHero));

            Members = _members.AsReadOnly();
            _members.Add(startingHero);
        }

        public bool Contains(UnitConfigSO member) => _members.Contains(member);

        public bool TryAdd(UnitConfigSO member)
        {
            if (member == null || member.Team != BattleTeam.Heroes || _members.Contains(member) || _members.Count >= MaxMembers)
                return false;

            _members.Add(member);
            MemberAdded?.Invoke(member);
            return true;
        }
    }
}
