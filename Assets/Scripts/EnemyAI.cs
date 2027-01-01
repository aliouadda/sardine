using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
public class EnemyAI : MonoBehaviour
{
    private enum State { Patrol, Chase, Attack }

    [SerializeField] private AudioClip growlClip;

    [Header("References")]
    [SerializeField] private PlayerStats playerStats;
    [SerializeField] private DayNightCycle dayNightCycle;

    [Header("Day Stats")]
    [SerializeField] private float dayPatrolSpeed = 2.2f;
    [SerializeField] private float dayChaseSpeed = 3.8f;
    [SerializeField] private float dayDetectRange = 12f;
    [SerializeField] private float dayLoseRange = 17f;

    [Header("Night Stats")]
    [SerializeField] private float nightPatrolSpeed = 3.0f;
    [SerializeField] private float nightChaseSpeed = 5.0f;
    [SerializeField] private float nightDetectRange = 19f;
    [SerializeField] private float nightLoseRange = 25f;

    [Header("Patrol")]
    [SerializeField] private float patrolRadius = 20f;
    [SerializeField] private float patrolWaitSeconds = 2f;
    [SerializeField] private float sampleDistance = 5f;

    [Header("Detection & Attack")]
    [SerializeField] private bool requireLineOfSight = true;
    [SerializeField] private float attackRange = 2.0f;
    [SerializeField] private float attackDamage = 20f;
    [SerializeField] private float attackCooldown = 1.2f;
    [SerializeField] private float turnSpeed = 8f;

    private NavMeshAgent _agent;
    private Transform _playerTarget;
    private State _state = State.Patrol;
    private float _waitTimer;
    private float _attackTimer;
    private Vector3 _home;
    private bool _placed;

    private void DealDamage()
    {
        if (enabled && Vector3.Distance(transform.position, _playerTarget.position) <= attackRange * 1.3f)
            playerStats.TakeDamage(attackDamage);
    }

    private void Awake()
    {
        _agent = GetComponent<NavMeshAgent>();
        _home = transform.position;

        if (playerStats == null)
            playerStats = FindAnyObjectByType<PlayerStats>();

        if (dayNightCycle == null)
            dayNightCycle = FindAnyObjectByType<DayNightCycle>();

        if (playerStats != null)
            _playerTarget = playerStats.transform;
    }

    private void Update()
    {
        // The NavMesh is built at runtime, so snap onto it once it exists
        if (!_placed)
        {
            if (!NavMesh.SamplePosition(_home, out NavMeshHit start, 20f, NavMesh.AllAreas) || !_agent.Warp(start.position))
                return;

            _home = start.position;
            _placed = true;
            PickNewPatrolPoint();
        }

        if (!_agent.isOnNavMesh)
            return;

        if (playerStats != null && playerStats.IsDead)
        {
            StopAgent();
            return;
        }

        if (_attackTimer > 0f)
            _attackTimer -= Time.deltaTime;

        bool isNight = dayNightCycle != null && dayNightCycle.IsNight;
        float patrolSpeed = isNight ? nightPatrolSpeed : dayPatrolSpeed;
        float chaseSpeed = isNight ? nightChaseSpeed : dayChaseSpeed;
        float detectRange = isNight ? nightDetectRange : dayDetectRange;
        float loseRange = isNight ? nightLoseRange : dayLoseRange;

        float dist = _playerTarget != null
            ? Vector3.Distance(transform.position, _playerTarget.position)
            : Mathf.Infinity;
        if (_playerTarget != null && Campfire.Protects(_playerTarget.position))
            dist = Mathf.Infinity;
        bool canSeePlayer = _playerTarget != null && (!requireLineOfSight || HasLineOfSight());

        switch (_state)
        {
            case State.Patrol:
                _agent.speed = patrolSpeed;
                _agent.isStopped = false;
                UpdatePatrol();

                if (dist <= detectRange && canSeePlayer)
                    {
                    _state = State.Chase;
                    if (growlClip) AudioSource.PlayClipAtPoint(growlClip, transform.position);
                }
                break;

            case State.Chase:
                _agent.speed = chaseSpeed;
                _agent.isStopped = false;

                if (_playerTarget == null || dist > loseRange)
                {
                    _state = State.Patrol;
                    PickNewPatrolPoint();
                    break;
                }

                _agent.SetDestination(_playerTarget.position);

                if (dist <= attackRange && canSeePlayer)
                    _state = State.Attack;
                break;

            case State.Attack:
                _agent.isStopped = true;
                FacePlayer();

                if (_playerTarget == null || dist > attackRange * 1.15f || !canSeePlayer)
                {
                    _agent.isStopped = false;
                    _state = State.Chase;
                    break;
                }

                if (_attackTimer <= 0f)
                {
                    GetComponent<EnemyAnimator>().PlayAttack();
                    Invoke(nameof(DealDamage), 0.5f);
                    
                    _attackTimer = attackCooldown;
                }
                break;
        }
    }

    private void UpdatePatrol()
    {
        if (_agent.pathPending || _agent.remainingDistance > 0.6f)
            return;

        _waitTimer += Time.deltaTime;
        if (_waitTimer >= patrolWaitSeconds)
        {
            _waitTimer = 0f;
            PickNewPatrolPoint();
        }
    }

    private void PickNewPatrolPoint()
    {
        for (int i = 0; i < 8; i++)
        {
            Vector2 circle = Random.insideUnitCircle * patrolRadius;
            Vector3 candidate = _home + new Vector3(circle.x, 0f, circle.y);

            if (NavMesh.SamplePosition(candidate, out NavMeshHit hit, sampleDistance, NavMesh.AllAreas))
            {
                _agent.SetDestination(hit.position);
                return;
            }
        }
    }

    private bool HasLineOfSight()
    {
        Vector3 origin = transform.position + Vector3.up * 0.6f;
        Vector3 target = _playerTarget.position + Vector3.up * 0.5f;
        Vector3 delta = target - origin;
        float distance = delta.magnitude;

        if (distance <= 0.01f)
            return true;

        RaycastHit[] hits = Physics.RaycastAll(
            origin,
            delta.normalized,
            distance,
            Physics.DefaultRaycastLayers,
            QueryTriggerInteraction.Ignore
        );

        foreach (RaycastHit hit in hits)
        {
            if (hit.transform.IsChildOf(transform) || hit.transform.IsChildOf(_playerTarget))
                continue;

            return false;
        }

        return true;
    }

    private void FacePlayer()
    {
        if (_playerTarget == null)
            return;

        Vector3 dir = _playerTarget.position - transform.position;
        dir.y = 0f;
        if (dir.sqrMagnitude < 0.001f)
            return;

        Quaternion targetRot = Quaternion.LookRotation(dir);
        transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, turnSpeed * Time.deltaTime);
    }

    private void StopAgent()
    {
        if (!_agent.isStopped)
        {
            _agent.isStopped = true;
            _agent.ResetPath();
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, dayDetectRange);

        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, attackRange);
    }
}
