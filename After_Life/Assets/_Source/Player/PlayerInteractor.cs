using System;
using Core;
using UnityEngine;
using UnityEngine.InputSystem;
using Zenject;

namespace Player
{
    [RequireComponent(typeof(CapsuleCollider))]
    public class PlayerInteractor : MonoBehaviour
    {
        private readonly Collider[] _overlaps = new Collider[64];
        private CapsuleCollider _body;
        private InputReader _inputReader;
        private bool _usingGamepad;

        public event Action Changed;
        public IInteractable CurrentTarget { get; private set; }
        public string Hint { get; private set; } = string.Empty;

        [Inject]
        private void Init(InputReader inputReader)
        {
            _inputReader = inputReader;
        }

        private void Awake()
        {
            _body = GetComponent<CapsuleCollider>();
        }

        private void OnDisable()
        {
            SetTarget(null);
        }

        private void Update()
        {
            if (!CanReadInput())
            {
                SetTarget(null);
                return;
            }

            UpdateInputDevice();
            SetTarget(FindTarget());
            if (_inputReader.GameInput.Player.Interact.WasPressedThisFrame())
                TryInteract();
        }

        public bool TryInteract()
        {
            if (!isActiveAndEnabled || !CanReadInput())
                return false;

            SetTarget(FindTarget());
            if (CurrentTarget == null || !CurrentTarget.Interact())
                return false;

            SetTarget(null);
            return true;
        }

        private bool CanReadInput()
        {
            return _inputReader?.GameInput != null && _inputReader.CurrentActionMapType == ActionMapType.Player;
        }

        private void UpdateInputDevice()
        {
            var actions = _inputReader.GameInput.Player;
            if (actions.Move.WasPerformedThisFrame() && actions.Move.activeControl != null)
                _usingGamepad = actions.Move.activeControl.device is Gamepad;
            if (actions.MoveToPoint.WasPressedThisFrame())
                _usingGamepad = false;
            if (actions.Interact.WasPressedThisFrame() && actions.Interact.activeControl != null)
                _usingGamepad = actions.Interact.activeControl.device is Gamepad;
        }

        private IInteractable FindTarget()
        {
            if (_body == null || !_body.enabled)
                return null;

            var bounds = _body.bounds;
            float radius = Mathf.Min(bounds.extents.x, bounds.extents.z);
            float halfHeight = Mathf.Max(0f, bounds.extents.y - radius);
            int count = Physics.OverlapCapsuleNonAlloc(bounds.center + Vector3.up * halfHeight,
                bounds.center - Vector3.up * halfHeight, radius, _overlaps, ~0, QueryTriggerInteraction.Collide);

            IInteractable closest = null;
            float closestDistance = float.PositiveInfinity;
            for (int i = 0; i < count; i++)
            {
                var zone = _overlaps[i];
                if (!zone.isTrigger)
                    continue;

                var target = zone.GetComponentInParent<IInteractable>();
                if (target == null || !target.CanInteract)
                    continue;

                float distance = (zone.bounds.center - bounds.center).sqrMagnitude;
                if (distance >= closestDistance)
                    continue;

                closest = target;
                closestDistance = distance;
            }
            return closest;
        }

        private void SetTarget(IInteractable target)
        {
            string hint = string.Empty;
            if (target != null)
            {
                var actions = _inputReader.GameInput.Player;
                string key = _usingGamepad ? actions.Interact.GetBindingDisplayString(group: "Gamepad") : "E";
                hint = $"{key} — {target.Prompt}";
            }

            if (CurrentTarget == target && Hint == hint)
                return;

            CurrentTarget = target;
            Hint = hint;
            Changed?.Invoke();
        }
    }
}
