using UnityEngine;

public class GunBase : MonoBehaviour
{
    [Header("Gun Settings")]
    [SerializeField] protected Transform _shootingPoint;
    [SerializeField] protected float _fireRate;
    [SerializeField] protected int _maxMagazines;
    [SerializeField] protected int _ammoPerMagazine;
    [SerializeField] protected float _reloadTime;
    [SerializeField] protected float _dispersion = 0f;
    [SerializeField] protected bool _isAutomatic = false;

    [Header("Bullet Settings")]
    [SerializeField] protected GameObject _bulletPrefab;
    [SerializeField] protected float _bulletLifetime;
    [SerializeField] protected float _bulletSpeed;
    [SerializeField] protected float _bulletDamage;

    protected InputSystem_Actions _inputActions;
    protected int _currentMagazines;
    protected int _currentAmmo;
    protected float _nextFireTimer;
    protected float _reloadTimer;

    private void Start()
    {
        _inputActions = new InputSystem_Actions();
        _currentMagazines = _maxMagazines;
        _currentAmmo = _ammoPerMagazine;
    }

    private void Update()
    {
        UpdateFireTimer();
        UpdateReload();
    }

    protected void StartReload()
    {
        Debug.Log("Reloading...");
        _reloadTimer = _reloadTime;
        _currentMagazines--;
    }

    protected void UpdateReload()
    {
        if (_reloadTimer > 0)
        {
            _reloadTimer -= Time.deltaTime;
            if (_reloadTimer <= 0)
            {
                Debug.Log("Reloaded!");
                _currentAmmo = _ammoPerMagazine;
            }
        }
    }

    protected void UpdateFireTimer()
    {
        if (_nextFireTimer > 0)
        {
            _nextFireTimer -= Time.deltaTime;
        }
    }

    protected virtual void Fire()
    {
        if (_nextFireTimer <= 0 && _currentAmmo > 0)
        {
            _nextFireTimer = 1f / _fireRate;
            InstantiateProjectiles();
            _currentAmmo--;
        }
    }

    protected virtual void InstantiateProjectiles()
    {
        Quaternion rotation = _shootingPoint.rotation;
        if (_dispersion != 0)
        {
            float randomAngleX = Random.Range(-_dispersion, _dispersion);
            float randomAngleY = Random.Range(-_dispersion, _dispersion);
            rotation = _shootingPoint.rotation * Quaternion.Euler(randomAngleX, randomAngleY, 0);
        }

        GameObject bullet = Instantiate(_bulletPrefab, _shootingPoint.position, rotation);
        IProjectile projectile = bullet.GetComponent<IProjectile>();
        if (projectile != null)
        {
            projectile.Initialize(_bulletSpeed, _bulletLifetime, _bulletDamage);
        }
    }

    public void RestockMagazines(int magazines)
    {
        _currentMagazines = Mathf.Min(_currentMagazines + magazines, _maxMagazines);
    }

    protected virtual void SubscribeInput(bool enable)
    {
        // Subscribe to input events here
    }

    protected void OnEnable()
    {
        SubscribeInput(true);
    }

    protected void OnDisable()
    {
        SubscribeInput(false);
    }

    protected void OnDestroy()
    {
        SubscribeInput(false);
        _inputActions.Dispose();
    }
}
