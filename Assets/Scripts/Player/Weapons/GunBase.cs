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
    protected bool _isReloading;

    private void Awake()
    {
        _inputActions = new InputSystem_Actions();
    }

    private void Start()
    {        
        _currentMagazines = _maxMagazines;
        _currentAmmo = _ammoPerMagazine;
        MainDisplay.Instance.UpdateAmmoDisplay(_currentAmmo, _ammoPerMagazine, _currentMagazines);
        Debug.Log("Initialized");
    }

    protected virtual void Update()
    {
        UpdateFireTimer();
        UpdateReload();
    }

    protected void StartReload()
    {
        if (_currentMagazines <= 0)
        {
            Debug.Log("Out of magazines! Cannot reload.");
            return;
        }

        Debug.Log("Reloading...");
        _reloadTimer = _reloadTime;
        _currentMagazines--;
        _isReloading = true;
        MainDisplay.Instance.UpdateAmmoDisplay(_currentAmmo, _ammoPerMagazine, _currentMagazines);
        MainDisplay.Instance.UpdateReloadingMessage(_isReloading);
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
                Debug.Log($"Current Ammo: {_currentAmmo}, Current Magazines: {_currentMagazines}");
                _isReloading = false;
                MainDisplay.Instance.UpdateAmmoDisplay(_currentAmmo, _ammoPerMagazine, _currentMagazines);
                MainDisplay.Instance.UpdateReloadingMessage(_isReloading);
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
        if (_isReloading) { return; }

        if (_currentAmmo <= 0 && _currentMagazines > 0)
        {
            Debug.Log("Out of ammo! Auto reloading !");
            StartReload();
            return;
        }
        // Implement firing logic in derived classes
    }

    protected virtual void InstantiateProjectile()
    {
        Quaternion rotation = _shootingPoint.rotation;
        if (_dispersion != 0)
        {
            float randomAngleX = Random.Range(-_dispersion, _dispersion);
            float randomAngleY = Random.Range(-_dispersion, _dispersion);
            rotation = _shootingPoint.rotation * Quaternion.Euler(randomAngleX, randomAngleY, 0);
        }

        GameObject bullet = Instantiate(_bulletPrefab, _shootingPoint.position, rotation);
        bullet.transform.SetParent(null); // Ensure the bullet is not parented to the gun
        IProjectile projectile = bullet.GetComponent<IProjectile>();
        if (projectile != null)
        {
            projectile.Initialize(_bulletSpeed, _bulletLifetime, _bulletDamage);
        }
    }

    public void RestockMagazines(int magazines)
    {
        _currentMagazines = Mathf.Min(_currentMagazines + magazines, _maxMagazines);
        Debug.Log($"Restocked magazines. Current Magazines: {_currentMagazines}");
        MainDisplay.Instance.UpdateAmmoDisplay(_currentAmmo, _ammoPerMagazine, _currentMagazines);
    }

    protected virtual void SubscribeInputs(bool enable)
    {
        // Implement input subscription logic in derived classes
    }

    protected void OnEnable()
    {
        _nextFireTimer = 0f;
        MainDisplay.Instance.UpdateAmmoDisplay(_currentAmmo, _ammoPerMagazine, _currentMagazines);
        MainDisplay.Instance.UpdateReloadingMessage(_isReloading);
        SubscribeInputs(true);
    }

    protected void OnDisable()
    {
        if (_isReloading)
        {
            _isReloading = false;
            _reloadTimer = 0f;
            _currentMagazines++; // Refund the magazine since reload was interrupted
        }
        SubscribeInputs(false);
    }

    protected void OnDestroy()
    {
        SubscribeInputs(false);
        _inputActions.Dispose();
    }
}
