using UnityEngine;
using UnityEngine.UI;

namespace MedievalKingdoms
{
    public class CombatHUD : MonoBehaviour
    {
        [SerializeField] private Health playerHealth;
        [SerializeField] private Text healthText;
        [SerializeField] private Slider healthBar;

        private void Start()
        {
            if (playerHealth == null)
            {
                ThirdPersonPlayerController player = FindFirstObjectByType<ThirdPersonPlayerController>();
                if (player != null) playerHealth = player.GetComponent<Health>();
            }
            if (playerHealth != null)
            {
                playerHealth.Changed += Refresh;
                Refresh(playerHealth.Current, playerHealth.Max);
            }
        }

        private void Refresh(float current, float max)
        {
            if (healthText != null) healthText.text = $"Health: {Mathf.CeilToInt(current)} / {Mathf.CeilToInt(max)}";
            if (healthBar != null) { healthBar.maxValue = max; healthBar.value = current; }
        }

        private void OnDestroy()
        {
            if (playerHealth != null) playerHealth.Changed -= Refresh;
        }
    }
}