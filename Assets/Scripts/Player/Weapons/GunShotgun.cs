using UnityEngine;

public class GunShotgun : GunBase
{
    [SerializeField] private int _pelletsPerShot = 5;

    protected override void Fire()
    {
        base.Fire();
        if (_nextFireTimer <= 0 && _currentAmmo > 0)
        {
            Debug.Log("Firing !");
            for (int i = 0; i < _pelletsPerShot; i++)
            {
                InstantiateProjectile();
            }
            _nextFireTimer = 1f / _fireRate;
            _currentAmmo--;
            Debug.Log($"Current Ammo: {_currentAmmo}");
            MainDisplay.Instance.UpdateAmmoDisplay(_currentAmmo, _ammoPerMagazine, _currentMagazines);
        }
    }

    protected override void SubscribeInputs(bool enable)
    {
        if (enable)
        {
            _inputActions.Player.Enable();
            _inputActions.Player.Attack.performed += ctx => Fire();
            _inputActions.Player.Reload.performed += ctx => StartReload();
        }
        else
        {
            _inputActions.Player.Attack.performed -= ctx => Fire();
            _inputActions.Player.Reload.performed -= ctx => StartReload();
            _inputActions.Player.Disable();
        }
    }
}
