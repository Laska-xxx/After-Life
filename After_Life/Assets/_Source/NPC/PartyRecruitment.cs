using Battle.Data;
using Party;
using UnityEngine;
using Zenject;

namespace NPC
{
    [RequireComponent(typeof(NpcInteraction))]
    public class PartyRecruitment : MonoBehaviour
    {
        [SerializeField] private UnitConfigSO member;

        private PartyService _party;
        private NpcInteraction _interaction;
        private bool _connected;

        [Inject]
        private void Init(PartyService party)
        {
            _party = party;
            _interaction = GetComponent<NpcInteraction>();
            if (isActiveAndEnabled)
                Connect();
        }

        private void OnEnable()
        {
            if (_party != null)
                Connect();
        }

        private void OnDisable()
        {
            if (!_connected)
                return;

            _interaction.DialogueCompleted -= OnDialogueCompleted;
            _party.MemberAdded -= OnMemberAdded;
            _connected = false;
        }

        private void Connect()
        {
            if (_connected)
                return;

            _interaction.DialogueCompleted += OnDialogueCompleted;
            _party.MemberAdded += OnMemberAdded;
            _connected = true;
            RefreshInteraction();
        }

        private void OnDialogueCompleted()
        {
            _party.TryAdd(member);
        }

        private void OnMemberAdded(UnitConfigSO addedMember)
        {
            if (addedMember == member)
                RefreshInteraction();
        }

        private void RefreshInteraction()
        {
            if (_party.Contains(member))
                _interaction.enabled = false;
        }
    }
}
