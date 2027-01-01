using System;
using System.Collections.Generic;
using Core;
using Player.Data;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using Zenject;

namespace Player
{
    [RequireComponent(typeof(NavMeshAgent), typeof(CapsuleCollider))]
    public class PlayerMovement : MonoBehaviour
    {
        [SerializeField] private Transform graphics;

        private InputReader _inputReader;
        private MovementSettingsSO _settings;
        private Camera _movementCamera;
        private NavMeshAgent _agent;
        private CapsuleCollider _body;
        private NavMeshPath _path;
        private Vector3 _previousPosition;
        private bool _hasMoveTarget;
        private readonly List<RaycastResult> _uiHits = new List<RaycastResult>();
        private readonly RaycastHit[] _movementHits = new RaycastHit[16];

        public event Action Teleported;
        public Vector3 FacingDirection => graphics != null ? graphics.forward : transform.forward;

        [Inject]
        private void Init(InputReader input, MovementSettingsSO settings, Camera movementCamera)
        {
            _inputReader = input;
            _settings = settings;
            _movementCamera = movementCamera;
            _agent = GetComponent<NavMeshAgent>();
            _body = GetComponent<CapsuleCollider>();
            _path = new NavMeshPath();
            _agent.speed = settings.BaseSpeed;
            _agent.stoppingDistance = settings.StoppingDistance;
            _agent.updateRotation = false;
            _agent.updateUpAxis = false;
            _agent.obstacleAvoidanceType = ObstacleAvoidanceType.HighQualityObstacleAvoidance;

            if (graphics == null)
                graphics = transform;

            if (isActiveAndEnabled)
                OnEnable();
        }

        private void OnEnable()
        {
            _previousPosition = transform.position;
        }

        private void OnDisable()
        {
            StopMovement();
        }

        private void Update()
        {
            if (_inputReader == null || !_agent.isActiveAndEnabled || !_agent.isOnNavMesh)
                return;

            if (_inputReader.IsPaused)
                return;

            if (_inputReader.GameInput == null || _inputReader.CurrentActionMapType != ActionMapType.Player)
            {
                StopMovement();
                return;
            }

            var movement = ReadMovement();
            if (movement.sqrMagnitude > 0f)
            {
                if (_hasMoveTarget)
                    StopMovement();

                Move(movement);
                return;
            }

            if (_inputReader.GameInput.Player.MoveToPoint.WasPressedThisFrame() && TrySetMoveTarget())
                return;

            if (_hasMoveTarget)
            {
                if (!_agent.pathPending && (!_agent.hasPath || _agent.pathStatus != NavMeshPathStatus.PathComplete ||
                    _agent.remainingDistance <= _agent.stoppingDistance + 0.01f))
                    StopMovement();

                return;
            }

            _agent.velocity = Vector3.zero;
        }

        private void Move(Vector2 movement)
        {
            var forward = Vector3.ProjectOnPlane(_movementCamera.transform.forward, Vector3.up);
            if (forward.sqrMagnitude < 0.001f)
                forward = Vector3.ProjectOnPlane(_movementCamera.transform.up, Vector3.up);
            forward.Normalize();
            var right = Vector3.Cross(Vector3.up, forward);
            var direction = right * movement.x + forward * movement.y;

            _agent.velocity = LimitMovement(direction * _settings.BaseSpeed);
        }

        private Vector3 LimitMovement(Vector3 velocity)
        {
            float deltaTime = Mathf.Max(Time.deltaTime, 0.0001f);
            float distance = velocity.magnitude * deltaTime;
            if (distance < 0.000001f)
                return Vector3.zero;

            const float skin = 0.03f;
            var bounds = _body.bounds;
            float radius = Mathf.Min(bounds.extents.x, bounds.extents.z);
            float halfHeight = Mathf.Max(0f, bounds.extents.y - radius);
            var direction = velocity.normalized;
            int count = Physics.CapsuleCastNonAlloc(bounds.center + Vector3.up * halfHeight,
                bounds.center - Vector3.up * halfHeight, radius, direction, _movementHits, distance + skin,
                Physics.DefaultRaycastLayers & ~_settings.GroundMask.value, QueryTriggerInteraction.Ignore);

            for (int i = 0; i < count; i++)
            {
                var hit = _movementHits[i];
                if (hit.collider.transform.IsChildOf(transform) ||
                    hit.collider.GetComponentInParent<NavMeshAgent>() == null)
                    continue;
                distance = Mathf.Min(distance, Mathf.Max(0f, hit.distance - skin));
            }
            return direction * (distance / deltaTime);
        }

        private bool TrySetMoveTarget()
        {
            var screenPosition = _inputReader.GameInput.Player.PointerPosition.ReadValue<Vector2>();
            if (!_movementCamera.pixelRect.Contains(screenPosition) || IsPointerOverUI(screenPosition))
                return false;

            var ray = _movementCamera.ScreenPointToRay(screenPosition);
            if (!Physics.Raycast(ray, out var hit, Mathf.Infinity, _settings.GroundMask, QueryTriggerInteraction.Ignore))
                return false;

            if (!NavMesh.SamplePosition(hit.point, out var navHit, _settings.TargetSampleDistance, _agent.areaMask))
                return false;

            if (!_agent.CalculatePath(navHit.position, _path) || _path.status != NavMeshPathStatus.PathComplete)
                return false;

            _agent.velocity = Vector3.zero;
            _agent.speed = _settings.BaseSpeed;
            _hasMoveTarget = _agent.SetPath(_path);
            return _hasMoveTarget;
        }

        private bool IsPointerOverUI(Vector2 screenPosition)
        {
            if (EventSystem.current == null)
                return false;

            var pointer = new PointerEventData(EventSystem.current) { position = screenPosition };
            _uiHits.Clear();
            EventSystem.current.RaycastAll(pointer, _uiHits);
            return _uiHits.Count > 0;
        }

        private void StopMovement()
        {
            _hasMoveTarget = false;
            if (_agent == null || !_agent.isActiveAndEnabled || !_agent.isOnNavMesh)
                return;

            _agent.ResetPath();
            _agent.velocity = Vector3.zero;
        }

        public bool TeleportTo(Vector3 position, Quaternion rotation)
        {
            StopMovement();
            if (!_agent.Warp(position))
                return false;

            graphics.rotation = rotation;
            _previousPosition = transform.position;
            Teleported?.Invoke();
            return true;
        }

        private Vector2 ReadMovement()
        {
            if (_inputReader.GameInput == null || _inputReader.CurrentActionMapType != ActionMapType.Player)
                return Vector2.zero;

            var move = _inputReader.GameInput.Player.Move;
            var value = move.ReadValue<Vector2>();
            if (move.activeControl?.device is Keyboard)
                return value.normalized;

            var stick = Vector2.zero;
            foreach (var control in move.controls)
            {
                if (control is StickControl stickControl)
                {
                    // Используем исходное значение, чтобы применить deadzone из SO один раз.
                    var rawValue = stickControl.ReadUnprocessedValue();
                    if (rawValue.sqrMagnitude > stick.sqrMagnitude)
                        stick = rawValue;
                }
            }

            float deadzone = Mathf.Clamp(_settings.StickDeadzone, 0f, 0.95f);
            float magnitude = Mathf.Clamp01(stick.magnitude);
            if (magnitude <= deadzone)
                return Vector2.zero;

            float strength = (magnitude - deadzone) / (1f - deadzone);
            return stick.normalized * strength;
        }

        private void LateUpdate()
        {
            var displacement = transform.position - _previousPosition;
            displacement.y = 0f;
            _previousPosition = transform.position;
            if (_settings == null || displacement.sqrMagnitude < 0.000001f)
                return;

            var rotation = Quaternion.LookRotation(displacement, Vector3.up);
            graphics.rotation = Quaternion.RotateTowards(
                graphics.rotation, rotation, _settings.RotationSpeed * Time.deltaTime);
        }
    }
}
