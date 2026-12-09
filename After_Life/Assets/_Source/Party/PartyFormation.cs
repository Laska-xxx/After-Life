using System;
using Gameplay;
using Party.Data;
using Player;
using UnityEngine;
using Zenject;

namespace Party
{
    public class PartyFormation : MonoBehaviour
    {
        [SerializeField] private PlayerMovement leader;

        private GameModeManager _gameMode;
        private PartyFollowSettingsSO _settings;
        private Vector3 _previousPosition;
        private Vector3 _forward;
        private Vector3 _desiredForward;
        private bool _connected;

        public event Action LeaderTeleported;
        public Transform Leader => leader.transform;
        public Vector3 LeaderFacingDirection => leader.FacingDirection;
        public Vector3 Forward => _forward;
        public bool CanFollow => isActiveAndEnabled && leader.isActiveAndEnabled &&
            _gameMode.Mode == GameMode.Exploration && !_gameMode.IsTransitioning;

        [Inject]
        private void Init(GameModeManager gameMode, PartyFollowSettingsSO settings)
        {
            _gameMode = gameMode;
            _settings = settings;
            if (isActiveAndEnabled)
                Connect();
        }

        private void OnEnable()
        {
            if (_settings != null)
                Connect();
        }

        private void OnDisable()
        {
            if (!_connected)
                return;
            leader.Teleported -= OnLeaderTeleported;
            _connected = false;
        }

        private void Connect()
        {
            if (_connected)
                return;
            leader.Teleported += OnLeaderTeleported;
            _connected = true;
            ResetDirection();
        }

        private void Update()
        {
            var displacement = Leader.position - _previousPosition;
            displacement.y = 0f;
            _previousPosition = Leader.position;
            if (!CanFollow)
                return;

            if (displacement.sqrMagnitude > 0.0001f)
                _desiredForward = displacement.normalized;

            _forward = Vector3.RotateTowards(_forward, _desiredForward,
                _settings.FormationRotationSpeed * Mathf.Deg2Rad * Time.deltaTime, 0f);
        }

        public Vector3 GetSlotPosition(int slot)
        {
            if (slot < 0 || slot >= PartyService.MaxMembers - 1)
                throw new ArgumentOutOfRangeException(nameof(slot));

            float offset = slot == 0 ? 0f : (slot == 1 ? -_settings.SlotSpacing : _settings.SlotSpacing);
            var right = Vector3.Cross(Vector3.up, _forward);
            return Leader.position - _forward * _settings.DistanceBehind + right * offset;
        }

        private void OnLeaderTeleported()
        {
            ResetDirection();
            LeaderTeleported?.Invoke();
        }

        private void ResetDirection()
        {
            _previousPosition = Leader.position;
            _forward = Vector3.ProjectOnPlane(leader.FacingDirection, Vector3.up).normalized;
            if (_forward.sqrMagnitude < 0.001f)
                _forward = Vector3.forward;
            _desiredForward = _forward;
        }
    }
}
