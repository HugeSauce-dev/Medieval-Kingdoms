using UnityEngine;

namespace MedievalKingdoms
{
    [RequireComponent(typeof(CharacterController))]
    public class ThirdPersonPlayerController : MonoBehaviour
    {
        [Header("Movement")]
        [SerializeField] private float moveSpeed = 5f;
        [SerializeField] private float rotationSpeed = 12f;
        [SerializeField] private float jumpHeight = 1.4f;
        [SerializeField] private float gravity = -22f;
        [Header("Camera")]
        [SerializeField] private Transform cameraPivot;
        [SerializeField] private float lookSensitivity = 2f;
        [SerializeField] private float minPitch = -35f;
        [SerializeField] private float maxPitch = 65f;
        [Header("Combat")]
        [SerializeField] private float attackRange = 2f;
        [SerializeField] private float attackRadius = 0.8f;
        [SerializeField] private float attackDamage = 30f;
        [SerializeField] private float attackCooldown = 0.55f;
        [SerializeField] private LayerMask attackMask = ~0;

        private CharacterController controller;
        private Camera mainCamera;
        private float verticalVelocity;
        private float pitch;
        private float nextAttackTime;
        private bool mobileAttackRequested;

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            mainCamera = Camera.main;
            if (cameraPivot == null && mainCamera != null) cameraPivot = mainCamera.transform.parent;
        }

        private void Update()
        {
            Look();
            Move();
            if (Input.GetMouseButtonDown(0) || Input.GetKeyDown(KeyCode.J) || mobileAttackRequested)
            {
                mobileAttackRequested = false;
                Attack();
            }
        }

        private void Look()
        {
            if (cameraPivot == null) return;
            float x = Input.GetAxis("Mouse X") * lookSensitivity;
            float y = Input.GetAxis("Mouse Y") * lookSensitivity;
            transform.Rotate(Vector3.up * x);
            pitch = Mathf.Clamp(pitch - y, minPitch, maxPitch);
            cameraPivot.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        }

        private void Move()
        {
            float x = Input.GetAxisRaw("Horizontal");
            float z = Input.GetAxisRaw("Vertical");
            Vector3 direction = (transform.right * x + transform.forward * z).normalized;
            controller.Move(direction * moveSpeed * Time.deltaTime);

            if (controller.isGrounded && verticalVelocity < 0f) verticalVelocity = -2f;
            if (controller.isGrounded && Input.GetKeyDown(KeyCode.Space))
                verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
            verticalVelocity += gravity * Time.deltaTime;
            controller.Move(Vector3.up * verticalVelocity * Time.deltaTime);
        }

        public void RequestMobileAttack() => mobileAttackRequested = true;

        public void Attack()
        {
            if (Time.time < nextAttackTime) return;
            nextAttackTime = Time.time + attackCooldown;
            Vector3 origin = transform.position + Vector3.up * 1.1f + transform.forward * 0.7f;
            Collider[] hits = Physics.OverlapSphere(origin, attackRadius, attackMask, QueryTriggerInteraction.Ignore);
            foreach (Collider hit in hits)
            {
                if (hit.transform.root == transform.root) continue;
                Health health = hit.GetComponentInParent<Health>();
                if (health != null) health.TakeDamage(attackDamage);
            }
        }
    }
}