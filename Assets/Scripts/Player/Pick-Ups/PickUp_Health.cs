using UnityEngine;

public class PickUp_Health : PickUp
{
    [SerializeField] private float _healthAmount = 25f; // Amount of health to restore

    protected override void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            if (!other.TryGetComponent<PlayerReferences>(out PlayerReferences playerReferences))
            {
                Debug.LogWarning("PlayerReferences component not found on the player.");
                return;
            }
            PlayerHealth playerHealth = playerReferences.PlayerHealth;
            if (playerHealth == null)
            {
                Debug.LogWarning("PlayerHealth reference not found in PlayerReferences.");
                return;
            }
            playerHealth.Heal(_healthAmount); // Restore the specified amount of health
            // Destroy the health pickup after being collected
            Destroy(gameObject);
        }
    }
}
