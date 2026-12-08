using Core;
using Player.Data;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using Zenject;

namespace Player
{
    [RequireComponent(typeof(NavMeshAgent))]
    public class PlayerMovement : MonoBehaviour
    {
        [SerializeField] private Transform graphics;

        private InputReader _inputReader;
        private MovementSettingsSO _settings;
        private Camera _movementCamera;
        private NavMeshAgent _agent;
        private Vector3 _previousPosition;

        [Inject]
        private void Init(InputReader input, MovementSettingsSO settings, Camera movementCamera)
        {
            _inputReader = input;
            _settings = settings;
            _movementCamera = movementCamera;
            _agent = GetComponent<NavMeshAgent>();
            _agent.speed = settings.BaseSpeed;
            _agent.updateRotation = false;
            _agent.updateUpAxis = false;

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
            if (_agent != null && _agent.isActiveAndEnabled && _agent.isOnNavMesh)
            {
                _agent.ResetPath();
                _agent.velocity = Vector3.zero;
            }
        }

        private void Update()
        {
            if (_inputReader == null || !_agent.isActiveAndEnabled || !_agent.isOnNavMesh)
                return;

            var movement = ReadMovement();
            var forward = Vector3.ProjectOnPlane(_movementCamera.transform.forward, Vector3.up);
            if (forward.sqrMagnitude < 0.001f)
                forward = Vector3.ProjectOnPlane(_movementCamera.transform.up, Vector3.up);
            forward.Normalize();
            var right = Vector3.Cross(Vector3.up, forward);
            var direction = right * movement.x + forward * movement.y;

            // Прямое управление скоростью сохраняет ограничения NavMesh и сразу останавливает агента.
            _agent.velocity = direction * _settings.BaseSpeed;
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
