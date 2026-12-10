using Gameplay;
using UnityEngine;
using UnityEngine.AI;
using Zenject;

namespace Enemy
{
    [RequireComponent(typeof(NavMeshAgent))]
    public class EnemyWander : MonoBehaviour
    {
        [SerializeField] private Transform graphics;
        [SerializeField, Min(0f)] private float radius = 3f;
        [SerializeField, Min(0.1f)] private float speed = 1.5f;
        [SerializeField, Min(1f)] private float rotationSpeed = 360f;
        [SerializeField] private Vector2 waitTime = new Vector2(1f, 3f);

        private GameModeManager _gameMode;
        private NavMeshAgent _agent;
        private NavMeshPath _path;
        private Vector3 _center;
        private Vector3 _previousPosition;
        private float _waitRemaining;
        private bool _hasCenter;
        private bool _hasDestination;

        public Vector3 AreaCenter => Application.isPlaying && _hasCenter ? _center : transform.position;
        public float Radius => radius;

        [Inject]
        private void Init(GameModeManager gameMode)
        {
            _gameMode = gameMode;
            _agent = GetComponent<NavMeshAgent>();
            _path = new NavMeshPath();
            _agent.speed = speed;
            _agent.stoppingDistance = 0.1f;
            _agent.updateRotation = false;
            _agent.updateUpAxis = false;
            _agent.autoBraking = true;
            _agent.obstacleAvoidanceType = ObstacleAvoidanceType.HighQualityObstacleAvoidance;
            _agent.avoidancePriority = 60;
            if (graphics == null)
                graphics = transform;
        }

        private void Start()
        {
            _center = transform.position;
            _hasCenter = true;
            _previousPosition = transform.position;
            _waitRemaining = Random.Range(0.2f, 0.6f);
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
            if (_gameMode == null || !_agent.isActiveAndEnabled || !_agent.isOnNavMesh)
                return;
            if (_gameMode.Mode != GameMode.Exploration || _gameMode.IsTransitioning || radius <= 0f)
            {
                StopMovement();
                return;
            }

            _agent.isStopped = false;
            if (_agent.pathPending)
                return;

            if (_hasDestination && (!_agent.hasPath || _agent.pathStatus != NavMeshPathStatus.PathComplete ||
                _agent.remainingDistance <= _agent.stoppingDistance + 0.05f))
            {
                _hasDestination = false;
                _agent.ResetPath();
                float minWait = Mathf.Max(0f, waitTime.x);
                _waitRemaining = Random.Range(minWait, Mathf.Max(minWait, waitTime.y));
            }

            if (_hasDestination)
                return;
            _waitRemaining -= Time.deltaTime;
            if (_waitRemaining > 0f)
                return;

            _hasDestination = TryChooseDestination();
            if (!_hasDestination)
                _waitRemaining = 0.5f;
        }

        private bool TryChooseDestination()
        {
            float targetRadius = Mathf.Max(0f, radius - _agent.radius);
            for (int i = 0; i < 12; i++)
            {
                var offset = Random.insideUnitCircle * targetRadius;
                var candidate = _center + new Vector3(offset.x, 0f, offset.y);
                if (!NavMesh.SamplePosition(candidate, out var hit, 1f, _agent.areaMask) ||
                    HorizontalDistance(hit.position, _center) > targetRadius ||
                    HorizontalDistance(hit.position, transform.position) < 0.4f ||
                    !_agent.CalculatePath(hit.position, _path) || _path.status != NavMeshPathStatus.PathComplete)
                    continue;

                bool insideZone = true;
                foreach (var corner in _path.corners)
                {
                    if (HorizontalDistance(corner, _center) > radius)
                    { insideZone = false; break; }
                }
                if (insideZone && _agent.SetPath(_path))
                    return true;
            }
            return false;
        }

        private static float HorizontalDistance(Vector3 a, Vector3 b) => Vector3.ProjectOnPlane(a - b, Vector3.up).magnitude;

        private void StopMovement()
        {
            if (_agent == null || !_agent.isActiveAndEnabled || !_agent.isOnNavMesh)
                return;
            _agent.isStopped = true;
            _agent.velocity = Vector3.zero;
        }

        private void LateUpdate()
        {
            var displacement = transform.position - _previousPosition;
            displacement.y = 0f;
            _previousPosition = transform.position;
            if (_gameMode == null || _gameMode.Mode != GameMode.Exploration || _gameMode.IsTransitioning ||
                displacement.sqrMagnitude < 0.000001f)
                return;
            graphics.rotation = Quaternion.RotateTowards(graphics.rotation,
                Quaternion.LookRotation(displacement, Vector3.up), rotationSpeed * Time.deltaTime);
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.55f, 0.15f, 1f);
            var center = AreaCenter + Vector3.up * 0.03f;
            var previous = center + Vector3.right * radius;
            for (int i = 1; i <= 64; i++)
            {
                float angle = i * Mathf.PI * 2f / 64f;
                var next = center + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * radius;
                Gizmos.DrawLine(previous, next);
                previous = next;
            }
            Gizmos.DrawLine(center - Vector3.right * 0.2f, center + Vector3.right * 0.2f);
            Gizmos.DrawLine(center - Vector3.forward * 0.2f, center + Vector3.forward * 0.2f);
        }
    }
}
