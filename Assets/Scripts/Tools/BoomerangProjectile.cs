using System;
using System.Collections.Generic;
using UnityEngine;

public class BoomerangProjectile : MonoBehaviour
{
    [Header("Visual Spin")]
    [SerializeField] private Transform visualMesh; // Optional child mesh; defaults to this transform
    [SerializeField] private Vector3 spinAxis = Vector3.up; // Vector3.right for an end-over-end axe spin
    [SerializeField] private float spinSpeed = 1080f;

    private Transform _ownerRoot;
    private Transform _catchTarget;
    private Action _onCaught;

    private Vector3 _startPos;
    private Vector3 _aimDir;
    private Vector3 _sideDir;
    private Vector3 _returnStartPos;

    private float _damage;
    private float _maxDistance;
    private float _outboundDuration;
    private float _returnSpeed;
    private float _curveWidth;
    private float _arcHeight;
    private float _hitRadius;
    private float _catchRadius;
    private LayerMask _hitLayers;
    private bool _bounceOffWalls;
    private bool _bounceOffHittables;

    private float _elapsed;
    private float _returnElapsed;
    private float _returnDuration;
    private bool _returning;
    private bool _launched;
    private bool _finished;

    private readonly RaycastHit[] _hitBuffer = new RaycastHit[16];
    private readonly HashSet<IHittable> _hitTargets = new HashSet<IHittable>();

    public struct LaunchSettings
    {
        public Transform OwnerRoot;
        public Transform CatchTarget;
        public Vector3 StartPosition;
        public Vector3 AimDirection;
        public Vector3 SideDirection;
        public float Damage;
        public float MaxDistance;
        public float OutboundSpeed;
        public float ReturnSpeed;
        public float CurveWidth;
        public float ArcHeight;
        public float HitRadius;
        public float CatchRadius;
        public LayerMask HitLayers;
        public bool BounceOffWalls;
        public bool BounceOffHittables;
        public Action OnCaught;
    }

    private void Awake()
    {
        if (visualMesh == null)
            visualMesh = transform;
    }

    public void Launch(LaunchSettings settings)
    {
        _ownerRoot = settings.OwnerRoot;
        _catchTarget = settings.CatchTarget != null ? settings.CatchTarget : settings.OwnerRoot;
        _onCaught = settings.OnCaught;

        _startPos = settings.StartPosition;
        _aimDir = settings.AimDirection.sqrMagnitude > 0.0001f
            ? settings.AimDirection.normalized
            : transform.forward;
        _sideDir = settings.SideDirection.sqrMagnitude > 0.0001f
            ? settings.SideDirection.normalized
            : Vector3.Cross(Vector3.up, _aimDir).normalized;

        _damage = settings.Damage;
        _maxDistance = Mathf.Max(0.5f, settings.MaxDistance);
        _outboundDuration = _maxDistance / Mathf.Max(0.5f, settings.OutboundSpeed);
        _returnSpeed = Mathf.Max(0.5f, settings.ReturnSpeed);
        _curveWidth = settings.CurveWidth;
        _arcHeight = settings.ArcHeight;
        _hitRadius = Mathf.Max(0.05f, settings.HitRadius);
        _catchRadius = Mathf.Max(0.1f, settings.CatchRadius);
        _hitLayers = settings.HitLayers;
        _bounceOffWalls = settings.BounceOffWalls;
        _bounceOffHittables = settings.BounceOffHittables;

        transform.position = _startPos;
        transform.rotation = Quaternion.LookRotation(_aimDir, Vector3.up);

        _elapsed = 0f;
        _returnElapsed = 0f;
        _returning = false;
        _finished = false;
        _hitTargets.Clear();
        _launched = true;
    }

    private void Update()
    {
        if (!_launched || _finished) return;

        if (_catchTarget == null)
        {
            Destroy(gameObject);
            return;
        }

        // Clamp deltaTime so a frame hitch doesn't skip past targets or walls
        float dt = Mathf.Min(Time.deltaTime, 0.05f);

        if (visualMesh != null)
            visualMesh.Rotate(spinAxis, spinSpeed * dt, Space.Self);

        Vector3 prevPos = transform.position;

        if (!_returning)
        {
            _elapsed += dt;
            float t = Mathf.Clamp01(_elapsed / _outboundDuration);

            Vector3 endPos = _startPos + _aimDir * _maxDistance;
            Vector3 controlPos = Vector3.Lerp(_startPos, endPos, 0.5f)
                                 + _sideDir * _curveWidth
                                 + Vector3.up * _arcHeight;

            Vector3 nextPos = EvaluateQuadraticBezier(_startPos, controlPos, endPos, t);
            bool bounced = CheckSweptHits(prevPos, nextPos);

            if (!bounced)
            {
                transform.position = nextPos;
                if (t >= 1f)
                    StartReturn();
            }
        }
        else
        {
            _returnElapsed += dt;
            float t = Mathf.Clamp01(_returnElapsed / _returnDuration);

            Vector3 endPos = _catchTarget.position;
            Vector3 controlPos = Vector3.Lerp(_returnStartPos, endPos, 0.5f)
                                 - _sideDir * (_curveWidth * 0.75f)
                                 + Vector3.up * (_arcHeight * 0.4f);

            Vector3 nextPos = EvaluateQuadraticBezier(_returnStartPos, controlPos, endPos, t);
            CheckSweptHits(prevPos, nextPos);
            transform.position = nextPos;

            if (t >= 1f || Vector3.Distance(nextPos, endPos) <= _catchRadius)
                FinishCatch();
        }
    }

    private bool CheckSweptHits(Vector3 prevPos, Vector3 nextPos)
    {
        Vector3 delta = nextPos - prevPos;
        float dist = delta.magnitude;
        if (dist <= 0.0001f) return false;

        Vector3 dir = delta / dist;
        int hitCount = Physics.SphereCastNonAlloc(
            prevPos,
            _hitRadius,
            dir,
            _hitBuffer,
            dist,
            _hitLayers,
            QueryTriggerInteraction.Ignore);

        if (hitCount == 0) return false;

        // Insertion sort hits closest-first without allocating
        for (int i = 1; i < hitCount; i++)
        {
            RaycastHit current = _hitBuffer[i];
            int j = i - 1;
            while (j >= 0 && _hitBuffer[j].distance > current.distance)
            {
                _hitBuffer[j + 1] = _hitBuffer[j];
                j--;
            }
            _hitBuffer[j + 1] = current;
        }

        for (int i = 0; i < hitCount; i++)
        {
            RaycastHit hit = _hitBuffer[i];
            Collider col = hit.collider;
            if (col == null) continue;

            if (col.transform.IsChildOf(transform)) continue;
            if (_ownerRoot != null && col.transform.IsChildOf(_ownerRoot)) continue;

            Vector3 hitPoint = hit.distance > 0f ? hit.point : prevPos;
            Vector3 hitNormal = hit.distance > 0f ? hit.normal : -dir;

            IHittable hittable = col.GetComponentInParent<IHittable>();
            if (hittable != null)
            {
                if (_hitTargets.Add(hittable))
                    hittable.OnHit(_damage, hitPoint, hitNormal);

                if (!_returning && _bounceOffHittables)
                {
                    transform.position = prevPos + dir * Mathf.Max(0f, hit.distance - 0.02f);
                    StartReturn();
                    return true;
                }

                continue;
            }

            // Only bounce off solid walls outbound so the return can never get stuck
            if (!_returning && _bounceOffWalls)
            {
                transform.position = prevPos + dir * Mathf.Max(0f, hit.distance - 0.02f);
                StartReturn();
                return true;
            }
        }

        return false;
    }

    private void StartReturn()
    {
        if (_returning) return;

        _returning = true;
        _returnStartPos = transform.position;
        _returnElapsed = 0f;

        float distToCatch = _catchTarget != null
            ? Vector3.Distance(_returnStartPos, _catchTarget.position)
            : _maxDistance;

        _returnDuration = Mathf.Max(0.22f, distToCatch / _returnSpeed);

        // Allow hitting the same enemy/tree a second time on the way back
        _hitTargets.Clear();
    }

    private void FinishCatch()
    {
        if (_finished) return;
        _finished = true;

        _onCaught?.Invoke();
        Destroy(gameObject);
    }

    private static Vector3 EvaluateQuadraticBezier(Vector3 p0, Vector3 p1, Vector3 p2, float t)
    {
        float inv = 1f - t;
        return inv * inv * p0 + 2f * inv * t * p1 + t * t * p2;
    }
}
