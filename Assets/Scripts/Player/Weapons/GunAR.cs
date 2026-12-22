using UnityEngine;

public class GunAR : GunBase
{
    private bool _fireRequested = false;

    protected override void Update()
    {
        base.Update();
        if (_fireRequested)
        {
            Fire();
        }
    }
    protected override void Fire()
    {
        base.Fire();
        if (_nextFireTimer <= 0 && _currentAmmo > 0)
        {
            Debug.Log("Firing !");
            InstantiateProjectile();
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
            _inputActions.Player.Attack.started += ctx => _fireRequested = true;
            _inputActions.Player.Attack.canceled += ctx => _fireRequested = false;
            _inputActions.Player.Reload.performed += ctx => StartReload();
        }
        else
        {
            _inputActions.Player.Attack.started -= ctx => _fireRequested = true;
            _inputActions.Player.Attack.canceled -= ctx => _fireRequested = false;
            _inputActions.Player.Reload.performed -= ctx => StartReload();
            _inputActions.Player.Disable();
        }
    }
}
