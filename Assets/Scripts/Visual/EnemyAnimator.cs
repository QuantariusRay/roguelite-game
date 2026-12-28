using UnityEngine;
using UnityEngine.AI;

public class EnemyAnimator : MonoBehaviour
{
    Animator animator;
    NavMeshAgent agent;
    EnemyBrain brain;
    Health health;
    bool bound;
    bool driving;
    bool wasAttacking;

    void Start()
    {
        Bind();
    }

    void Bind()
    {
        brain = GetComponentInParent<EnemyBrain>();
        agent = brain != null ? brain.GetComponent<NavMeshAgent>() : GetComponentInParent<NavMeshAgent>();
        health = brain != null ? brain.Health : GetComponentInParent<Health>();
        animator = GetComponent<Animator>() ?? GetComponentInChildren<Animator>();
        if (animator != null)
        {
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            var controller = Resources.Load<RuntimeAnimatorController>("HeroAnimator");
            if (controller != null)
                animator.runtimeAnimatorController = controller;
        }

        driving = animator != null && animator.runtimeAnimatorController != null && animator.avatar != null && animator.avatar.isHuman;
        bound = true;
    }

    void Update()
    {
        if (!bound)
            Bind();
        if (!driving || animator == null)
            return;

        bool dead = health != null && health.IsDead;
        bool ranged = brain != null && brain.Definition != null && brain.Definition.attackKind == AttackKind.RangedBolt;
        float speed = 0f;
        if (!dead && agent != null && agent.enabled)
        {
            Vector3 planar = agent.velocity;
            planar.y = 0f;
            float maxSpeed = Mathf.Max(0.05f, agent.speed);
            speed = Mathf.Clamp01(planar.magnitude / maxSpeed);
        }

        animator.SetFloat("Speed", speed, 0.1f, Time.deltaTime);
        animator.SetBool("Ranged", ranged);
        animator.SetBool("Dead", dead);
        animator.SetInteger("Combo", 1);

        bool attacking = brain != null && brain.IsAttacking;
        if (attacking && !wasAttacking)
        {
            animator.SetInteger("Combo", 1);
            animator.SetBool("Ranged", ranged);
            animator.ResetTrigger("Attack");
            animator.SetTrigger("Attack");
        }

        wasAttacking = attacking;
    }
}
