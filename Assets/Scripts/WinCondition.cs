using UnityEngine;

public class WinCondition : MonoBehaviour
{
    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            if(other.TryGetComponent<PlayerReferences>(out PlayerReferences playerReferences))
            {
                playerReferences.PlayerController.enabled = false;
                playerReferences.FirstPersonJump.enabled = false;
                GameManager.Instance.GameWin();
            }
        }
        Destroy(gameObject); // Destroy the win condition object after triggering the win
    }
}
