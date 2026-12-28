using UnityEngine;

namespace MedievalKingdoms
{
    [RequireComponent(typeof(CharacterController))]
    [RequireComponent(typeof(Health))]
    public class MonsterAI : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField] private float detectionRange = 14f;
        [SerializeField] private float attackRange = 1.8f;
        [SerializeField] private float moveSpeed = 2.8f;
        [SerializeField] private float attackDamage = 12f;
        [SerializeField] private float attackCooldown = 1.4f;
        [SerializeField] private float gravity = -20f;
        private CharacterController controller;
        private Health health;
        private float verticalVelocity;
        private float nextAttack;

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            health = GetComponent<Health>();
            health.Died += Die;
            if (target == null)
            {
                ThirdPersonPlayerController player = FindFirstObjectByType<ThirdPersonPlayerController>();
                if (player != null) target = player.transform;
            }
        }

        private void Update()
        {
            if (health.IsDead || target == null) return;
            Vector3 delta = target.position - transform.position;
            delta.y = 0f;
            float distance = delta.magnitude;
            if (distance <= detectionRange && distance > attackRange)
            {
                Vector3 direction = delta.normalized;
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(direction), 8f * Time.deltaTime);
                controller.Move(direction * moveSpeed * Time.deltaTime);
            }
            else if (distance <= attackRange && Time.time >= nextAttack)
            {
                nextAttack = Time.time + attackCooldown;
                Health playerHealth = target.GetComponentInParent<Health>();
                if (playerHealth != null) playerHealth.TakeDamage(attackDamage);
            }

            if (controller.isGrounded && verticalVelocity < 0f) verticalVelocity = -2f;
            verticalVelocity += gravity * Time.deltaTime;
            controller.Move(Vector3.up * verticalVelocity * Time.deltaTime);
        }

        private void Die()
        {
            controller.enabled = false;
            foreach (Collider c in GetComponentsInChildren<Collider>()) c.enabled = false;
            Destroy(gameObject, 3f);
        }

        private void OnDestroy() { if (health != null) health.Died -= Die; }
    }
}