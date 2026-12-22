using UnityEngine;

public class PickUp_Ammo : PickUp
{
    [SerializeField] private int _magsAmount = 2; // Amount of ammo to add to each gun
    protected override void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            if (!other.TryGetComponent<PlayerReferences>(out PlayerReferences playerReferences))
            {
                Debug.LogWarning("PlayerReferences component not found on the player.");
                return;
            }

            Wand playerWand = playerReferences.PlayerWand;
            if (playerWand == null)
            {
                Debug.LogWarning("PlayerWand reference not found in PlayerReferences.");
                return;
            }

            foreach (GunBase gun in playerWand.Guns)
            {
                gun.RestockMagazines(_magsAmount); // Add the specified amount of ammo to each gun
            }

            // Destroy the ammo pickup after being collected
            Destroy(gameObject);
        }
    }
}
