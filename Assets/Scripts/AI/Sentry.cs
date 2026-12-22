using UnityEngine;

[System.Serializable]
public class DetectionSettings
{
    [field: SerializeField, Tooltip("The center of the detection zone.")] public Transform DetectionCenter { get; private set; }
    [field: SerializeField, Tooltip("The detection zone readius.")] public float DetectionRadius { get; private set; }
    [field: SerializeField, Tooltip("The layer of the player.")] public LayerMask PlayerLayer { get; private set; }
    [field: SerializeField, Tooltip("Objects on these layers will block the enemy's vision.")] public LayerMask VisionObstacleMask { get; private set; }
}

[System.Serializable]
public class TurretSettings
{
    [field: SerializeField, Tooltip("The turret's HP.")] public float Health { get; private set; }
    [field: SerializeField, Tooltip("The turret's fire rate.")] public float FireRate { get; private set; }
    [field: SerializeField, Tooltip("The turret's projectile prefab.")] public GameObject ProjectilePrefab { get; private set; }
    [field: SerializeField, Tooltip("The turret's projectile spawn point.")] public Transform ProjectileSpawnPoint { get; private set; }
    [field: SerializeField, Tooltip("The turret's projectile speed.")] public float ProjectileSpeed { get; private set; }
    [field: SerializeField, Tooltip("The turret's projectile damage.")] public float ProjectileDamage { get; private set; }
    [field: SerializeField, Tooltip("The turret's projectile lifetime.")] public float ProjectileLifetime { get; private set; }
}

public class Sentry : MonoBehaviour, IDamageable
{
    public DetectionSettings DetectionSettings = new DetectionSettings();
    public TurretSettings TurretSettings = new TurretSettings();

    private Transform _playerTransform;
    private float _nextFireTimer;

    private float _currentHealth;

    private void Start()
    {
        _currentHealth = TurretSettings.Health;
    }

    // Update is called once per frame
    void Update()
    {
        UpdateShootTimer();
        if (!TryDetectPlayer(out _playerTransform))
        {
            _playerTransform = null;
            return;
        }
        Vector3 aimAt = new Vector3(_playerTransform.position.x, _playerTransform.position.y + 0.75f, _playerTransform.position.z);
        transform.LookAt(aimAt);
        Shoot();
    }

    private bool TryDetectPlayer(out Transform playerTransform)
    {
        playerTransform = null;

        Collider[] hits = Physics.OverlapSphere(DetectionSettings.DetectionCenter.position, DetectionSettings.DetectionRadius, DetectionSettings.PlayerLayer);
        if (hits.Length > 0)
        {
            return LineOfSightCheck(hits[0].transform, out playerTransform);
        }
        return false;
    }

    private bool LineOfSightCheck(Transform target, out Transform playerTransform)
    {
        Vector3 directionToTarget = (target.position - transform.position).normalized;
        float distanceToTarget = Vector3.Distance(transform.position, target.position);

        if (Physics.Raycast(transform.position, directionToTarget, distanceToTarget, DetectionSettings.VisionObstacleMask))
        {
            // There is an obstacle in the way
            Debug.DrawLine(transform.position, target.position, Color.red);
            playerTransform = null;
            return false;
        }
        Debug.DrawLine(transform.position, target.position, Color.green);
        playerTransform = target;
        return true;
    }

    private void Shoot()
    {
        if (_nextFireTimer > 0f)
        {
            return; // Still in cooldown, cannot shoot yet
        }
        GameObject projectile = Instantiate(TurretSettings.ProjectilePrefab, TurretSettings.ProjectileSpawnPoint.position, TurretSettings.ProjectileSpawnPoint.rotation);
        projectile.transform.SetParent(null); // Detach the projectile from the turret
        projectile.GetComponent<IProjectile>().Initialize(TurretSettings.ProjectileSpeed, TurretSettings.ProjectileLifetime, TurretSettings.ProjectileDamage);
        _nextFireTimer = 1 / TurretSettings.FireRate;
    }

    private void UpdateShootTimer()
    {
        if (_nextFireTimer > 0f)
        {
            _nextFireTimer -= Time.deltaTime;
        }
    }

    public void TakeDamage(float damage)
    {
        _currentHealth -= damage;
        if (_currentHealth <= 0f)
        {
            Destroy(gameObject);
        }
    }
}
