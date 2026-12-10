using DistopiaGames.Stillness.Core;
using UnityEngine;
using UnityEngine.AI;

namespace DistopiaGames.Stillness.AI
{
    public enum StalkerState { Patrol, Investigate, Chase, LoseTrack }

    /// <summary>
    /// NavMesh-driven stalker AI with fog-limited vision, sprint noise hearing, and debug gizmos.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public class StalkerAI : MonoBehaviour
    {
        [SerializeField] private SurvivalSettingsSO settings;
        [SerializeField] private PlayerController player;
        [SerializeField] private Vector3[] patrolPoints;

        private NavMeshAgent _agent;
        private StalkerState _state = StalkerState.Patrol;
        private int _patrolIndex;
        private Vector3 _lastKnownPos;
        private float _loseTimer;

        public bool IsActiveForStory { get; set; } = false;

        private void Awake()
        {
            _agent = GetComponent<NavMeshAgent>();
            if (player == null) player = FindFirstObjectByType<PlayerController>();
        }

        private void Update()
        {
            if (settings == null || player == null || !_agent.isOnNavMesh) return;
            if (!IsActiveForStory && DistopiaGames.Stillness.Story.StoryDirector.Instance != null)
            {
                _agent.isStopped = true;
                return;
            }
            if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameState.Playing)
            {
                _agent.isStopped = true;
                return;
            }
            _agent.isStopped = false;

            bool seesPlayer = CanSeePlayer();
            bool hearsPlayer = CanHearPlayer();

            if (seesPlayer)
            {
                _state = StalkerState.Chase;
                _lastKnownPos = player.transform.position;
                _loseTimer = settings.loseTrackTime;
            }
            else if (hearsPlayer && _state != StalkerState.Chase)
            {
                _state = StalkerState.Investigate;
                _lastKnownPos = player.transform.position;
                _loseTimer = settings.loseTrackTime * 0.6f;
            }

            switch (_state)
            {
                case StalkerState.Patrol:
                    _agent.speed = settings.patrolSpeed;
                    if (patrolPoints != null && patrolPoints.Length > 0 && !_agent.pathPending && _agent.remainingDistance < 1.2f)
                    {
                        _patrolIndex = (_patrolIndex + 1) % patrolPoints.Length;
                        _agent.SetDestination(patrolPoints[_patrolIndex]);
                    }
                    break;

                case StalkerState.Investigate:
                case StalkerState.Chase:
                    _agent.speed = _state == StalkerState.Chase ? settings.chaseSpeed : settings.patrolSpeed * 1.2f;
                    _agent.SetDestination(_lastKnownPos);
                    if (_state == StalkerState.Chase && player.gameObject.activeInHierarchy &&
                        Vector3.Distance(transform.position, player.transform.position) <= 1.85f)
                    {
                        DistopiaGames.Stillness.Story.StoryDirector.Instance?.TriggerBadEnding();
                    }
                    if (!seesPlayer)
                    {
                        _loseTimer -= Time.deltaTime;
                        if (_loseTimer <= 0f) _state = StalkerState.LoseTrack;
                    }
                    break;

                case StalkerState.LoseTrack:
                    _state = StalkerState.Patrol;
                    break;
            }
        }

        private bool CanSeePlayer()
        {
            Vector3 toPlayer = player.transform.position - transform.position;
            float dist = toPlayer.magnitude;
            if (dist > settings.visionRangeFog) return false;
            if (Vector3.Angle(transform.forward, toPlayer) > settings.visionAngleDeg * 0.5f) return false;
            return !Physics.Raycast(transform.position + Vector3.up * 1.5f, toPlayer.normalized, dist - 0.5f);
        }

        private bool CanHearPlayer()
        {
            if (!player.IsSprinting) return false;
            return Vector3.Distance(transform.position, player.transform.position) <= settings.hearingRange;
        }

        private void OnDrawGizmosSelected()
        {
            if (settings == null) return;
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, settings.visionRangeFog);
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(transform.position, settings.hearingRange);
        }
    }
}
