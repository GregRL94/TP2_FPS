using System.Collections;
using UnityEngine;

public class PlayerHealth : MonoBehaviour, IDamageable
{
    [SerializeField] private PlayerReferences _playerReferences;
    [SerializeField] private float _maxHealth = 100;
    [SerializeField] private float _gameOverDelay = 2f; // Delay before triggering game over after death
    private float _currentHealth;
    private bool _isDead = false;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        _currentHealth = _maxHealth;
    }

    public void Heal(float amount)
    {
        _currentHealth += amount;
        _currentHealth = Mathf.Clamp(_currentHealth, 0f, _maxHealth);
        MainDisplay.Instance.UpdateHealthDisplay((int)_currentHealth);
        Debug.Log("Player healed " + amount + " health. Current health: " + _currentHealth);
    }

    public void TakeDamage(float damage)
    {
        _currentHealth -= damage;
        _currentHealth = Mathf.Clamp(_currentHealth, 0f, _maxHealth);
        MainDisplay.Instance.UpdateHealthDisplay((int)_currentHealth);
        Debug.Log("Player took " + damage + " damage. Current health: " + _currentHealth);

        if (_isDead) { return; }
        if (_currentHealth <= 0f)
        {
            StartCoroutine(Die());
        }
    }

    IEnumerator Die()
    {
        _isDead = true;
        // Disable player controls
        if (_playerReferences.PlayerController != null)
        {
            _playerReferences.PlayerController.enabled = false;
        }
        if (_playerReferences.FirstPersonJump != null)
        {
            _playerReferences.FirstPersonJump.enabled = false;
        }
        // Wait for the specified delay before triggering game over
        yield return new WaitForSeconds(_gameOverDelay);
        // Trigger game over (you can implement your own game over logic here)
        GameManager.Instance.GameOver();
    }
}
