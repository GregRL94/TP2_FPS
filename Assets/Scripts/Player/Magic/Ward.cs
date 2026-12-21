using UnityEngine;

public class Ward : MonoBehaviour
{
    [SerializeField] private GameObject _wardPrefab;
    [SerializeField] private float _duration = 5f;
    [SerializeField] private float _cooldown = 10f;

    private float _currentDuration;
    private float _currentCooldown;
    private bool _wardActive;
    private bool _wardOnCooldown;

    // Update is called once per frame
    void Update()
    {
        UpdateWardTimers();
    }

    public void CastWard()
    {
        if (_currentCooldown > 0)
        {
            Debug.Log("Ward is on cooldown!");
            return;
        }

        if (_wardActive)
        {
            Debug.Log("Ward is already active!");
            return;
        }

        _wardPrefab.SetActive(true);
        _wardActive = true;
        _currentDuration = _duration;
    }

    public void DeactivateWard()
    {
        if (!_wardActive)
        {
            Debug.Log("Ward is not active!");
            return;
        }

        _wardPrefab.SetActive(false);
        _wardActive = false;
        _wardOnCooldown = true;
        _currentCooldown = _cooldown;
    }

    private void UpdateWardTimers()
    {
        if (_wardActive)
        {
            _currentDuration -= Time.deltaTime;
            if (_currentDuration <= 0)
            {
                DeactivateWard();
            }
        }

        if (_wardOnCooldown)
        {
            _currentCooldown -= Time.deltaTime;
            if (_currentCooldown <= 0)
            {
                _wardOnCooldown = false;
                Debug.Log("Ward is ready to use again!");
            }
        }
    }
}
