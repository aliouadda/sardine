using UnityEngine;
using UnityEngine.AI;

public class EnemyAnimator : MonoBehaviour
{
    private Animator _anim;
    private NavMeshAgent _agent;

    private void Awake()
    {
        _anim = GetComponentInChildren<Animator>();
        _agent = GetComponent<NavMeshAgent>();
        GetComponent<EnemyHealth>().OnDied += () => _anim.SetTrigger("Die");
    }

    private void Update()
    {
        float speed = _agent.enabled ? _agent.velocity.magnitude : 0f;
        _anim.SetFloat("Speed", speed, 0.1f, Time.deltaTime);
    }

    public void PlayAttack() => _anim.SetTrigger("Attack");
}