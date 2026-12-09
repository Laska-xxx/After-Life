using Battle.Data;
using Party.Data;
using Player.Data;
using UnityEngine;
using UnityEngine.AI;
using Zenject;

namespace Party
{
    [RequireComponent(typeof(NavMeshAgent), typeof(CapsuleCollider))]
    public class PartyFollower : MonoBehaviour
    {
        [SerializeField] private UnitConfigSO member;
        [SerializeField] private Transform graphics;

        private static readonly Vector2[] PlacementOffsets =
        {
            Vector2.zero, Vector2.right, Vector2.left, Vector2.up, Vector2.down,
            new Vector2(1, 1), new Vector2(-1, 1), new Vector2(1, -1), new Vector2(-1, -1)
        };

        private readonly Collider[] _overlaps = new Collider[32];
        private readonly Plane[] _cameraPlanes = new Plane[6];
        private PartyService _party;
        private PartyFormation _formation;
        private PartyFollowSettingsSO _settings;
        private MovementSettingsSO _movementSettings;
        private Camera _camera;
        private NavMeshAgent _agent;
        private NavMeshObstacle _obstacle;
        private CapsuleCollider _body;
        private Renderer[] _renderers;
        private NavMeshPath _path;
        private NavMeshQueryFilter _filter;
        private Vector3 _previousPosition;
        private float _nextRepathTime;
        private int _enableAfterFrame;
        private int _slot = -1;
        private bool _connected;
        private bool _needsPlacement;

        public bool IsFollowing => _slot >= 0;

        [Inject]
        private void Init(PartyService party, PartyFormation formation, PartyFollowSettingsSO settings,
            MovementSettingsSO movementSettings, Camera gameCamera)
        {
            _party = party;
            _formation = formation;
            _settings = settings;
            _movementSettings = movementSettings;
            _camera = gameCamera;
            _agent = GetComponent<NavMeshAgent>();
            _obstacle = GetComponent<NavMeshObstacle>();
            _body = GetComponent<CapsuleCollider>();
            _renderers = GetComponentsInChildren<Renderer>(true);
            _path = new NavMeshPath();
            _filter = new NavMeshQueryFilter { agentTypeID = _agent.agentTypeID, areaMask = _agent.areaMask };
            _agent.updateRotation = false;
            _agent.updateUpAxis = false;
            _agent.autoBraking = true;
            _agent.acceleration = settings.Acceleration;
            _agent.stoppingDistance = settings.StoppingDistance;
            _agent.obstacleAvoidanceType = ObstacleAvoidanceType.HighQualityObstacleAvoidance;
            _agent.speed = movementSettings.BaseSpeed;
            if (graphics == null)
                graphics = transform;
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
            _party.MemberAdded -= OnMemberAdded;
            _formation.LeaderTeleported -= OnLeaderTeleported;
            _connected = false;
            StopMovement();
        }

        private void Connect()
        {
            if (_connected)
                return;
            _party.MemberAdded += OnMemberAdded;
            _formation.LeaderTeleported += OnLeaderTeleported;
            _connected = true;
            _previousPosition = transform.position;
            _nextRepathTime = 0f;
            RefreshMembership();
        }

        private void OnMemberAdded(UnitConfigSO addedMember)
        {
            if (addedMember == member)
                RefreshMembership();
        }

        private void RefreshMembership()
        {
            if (IsFollowing)
                return;
            for (int i = 1; i < _party.Members.Count; i++)
            {
                if (_party.Members[i] != member)
                    continue;

                _slot = i - 1;
                _agent.avoidancePriority = 50 + _slot;
                if (_obstacle != null)
                    _obstacle.enabled = false;
                // Вырезанное препятствием место возвращается в NavMesh на следующем обновлении.
                _enableAfterFrame = Time.frameCount + 2;
                return;
            }
            _agent.enabled = false;
        }

        private void OnLeaderTeleported()
        {
            if (!IsFollowing)
                return;
            _needsPlacement = true;
            _nextRepathTime = 0f;
        }

        private void LateUpdate()
        {
            if (!IsFollowing)
                return;
            if (!_formation.CanFollow || Time.frameCount < _enableAfterFrame)
            {
                StopMovement();
                _previousPosition = transform.position;
                return;
            }

            var slotPosition = _formation.GetSlotPosition(_slot);
            float distance = Vector3.ProjectOnPlane(slotPosition - transform.position, Vector3.up).magnitude;
            if (_needsPlacement)
            {
                if (Time.time >= _nextRepathTime)
                {
                    _nextRepathTime = Time.time + _settings.RepathInterval;
                    _needsPlacement = !TryPlaceAtSlot(slotPosition);
                }
                return;
            }

            if (distance > _settings.TeleportThreshold && Time.time >= _nextRepathTime && !IsVisible() &&
                TryPlaceAtSlot(slotPosition))
                return;

            if (!TryEnableAgent())
                return;

            float catchUp = Mathf.Clamp01((distance - _settings.CatchUpDistance) / _settings.CatchUpDistance);
            float speed = _movementSettings.BaseSpeed * Mathf.Lerp(1f, _settings.MaxSpeedMultiplier, catchUp);
            _agent.speed = Mathf.MoveTowards(_agent.speed, speed, _settings.SpeedChangeRate * Time.deltaTime);

            if (distance <= _settings.StoppingDistance)
            {
                StopMovement();
            }
            else if (Time.time >= _nextRepathTime)
            {
                _nextRepathTime = Time.time + _settings.RepathInterval;
                if (NavMesh.SamplePosition(slotPosition, out var hit, _settings.SlotSampleDistance, _filter) &&
                    _agent.CalculatePath(hit.position, _path) && _path.status == NavMeshPathStatus.PathComplete)
                {
                    _agent.isStopped = false;
                    _agent.SetPath(_path);
                }
                else
                {
                    StopMovement();
                }
            }
            RotateGraphics();
        }

        private bool TryEnableAgent()
        {
            if (_agent.isActiveAndEnabled && _agent.isOnNavMesh)
                return true;
            if (!NavMesh.SamplePosition(transform.position, out var hit, _agent.radius, _filter))
                return false;
            transform.position = hit.position;
            _agent.enabled = true;
            _previousPosition = transform.position;
            return _agent.isOnNavMesh;
        }

        private bool TryPlaceAtSlot(Vector3 slotPosition)
        {
            var right = Vector3.Cross(Vector3.up, _formation.Forward);
            float spacing = Mathf.Max(_agent.radius * 2.5f, _settings.SlotSpacing * 0.5f);
            foreach (var offset in PlacementOffsets)
            {
                var candidate = slotPosition + (right * offset.x + _formation.Forward * offset.y) * spacing;
                if (!NavMesh.SamplePosition(candidate, out var hit, _settings.SlotSampleDistance, _filter) ||
                    !NavMesh.CalculatePath(_formation.Leader.position, hit.position, _filter, _path) ||
                    _path.status != NavMeshPathStatus.PathComplete || !IsPositionClear(hit.position))
                    continue;

                if (!_agent.enabled)
                {
                    transform.position = hit.position;
                    _agent.enabled = true;
                }
                if (!_agent.Warp(hit.position))
                    continue;

                StopMovement();
                _agent.speed = _movementSettings.BaseSpeed;
                graphics.rotation = Quaternion.LookRotation(_formation.Forward, Vector3.up);
                _previousPosition = transform.position;
                _nextRepathTime = 0f;
                return true;
            }
            return false;
        }

        private bool IsPositionClear(Vector3 position)
        {
            var bounds = _body.bounds;
            float radius = Mathf.Max(0.01f, Mathf.Min(bounds.extents.x, bounds.extents.z) - 0.02f);
            float halfHeight = Mathf.Max(0f, bounds.extents.y - radius - 0.02f);
            var center = position + bounds.center - transform.position + Vector3.up * 0.02f;
            int count = Physics.OverlapCapsuleNonAlloc(center + Vector3.up * halfHeight,
                center - Vector3.up * halfHeight, radius, _overlaps, ~0, QueryTriggerInteraction.Ignore);
            if (count == _overlaps.Length)
                return false;
            for (int i = 0; i < count; i++)
            {
                if (!_overlaps[i].transform.IsChildOf(transform))
                    return false;
            }
            return true;
        }

        private bool IsVisible()
        {
            var bounds = _body.bounds;
            foreach (var renderer in _renderers)
            {
                if (renderer.enabled && renderer.gameObject.activeInHierarchy)
                    bounds.Encapsulate(renderer.bounds);
            }
            GeometryUtility.CalculateFrustumPlanes(_camera, _cameraPlanes);
            return GeometryUtility.TestPlanesAABB(_cameraPlanes, bounds);
        }

        private void RotateGraphics()
        {
            var displacement = transform.position - _previousPosition;
            displacement.y = 0f;
            _previousPosition = transform.position;
            if (displacement.sqrMagnitude < 0.000001f)
            {
                if (_agent.pathPending || (_agent.hasPath && _agent.remainingDistance > _agent.stoppingDistance + 0.01f))
                    return;
                displacement = Vector3.ProjectOnPlane(_formation.LeaderFacingDirection, Vector3.up);
                if (displacement.sqrMagnitude < 0.000001f)
                    return;
            }
            graphics.rotation = Quaternion.RotateTowards(graphics.rotation,
                Quaternion.LookRotation(displacement, Vector3.up), _movementSettings.RotationSpeed * Time.deltaTime);
        }

        private void StopMovement()
        {
            if (_agent == null || !_agent.isActiveAndEnabled || !_agent.isOnNavMesh)
                return;
            _agent.isStopped = true;
            _agent.ResetPath();
            _agent.velocity = Vector3.zero;
        }
    }
}
