using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;


public class Wand : MonoBehaviour
{
    [Header("GUNS")]
    public GunRevolver RevolverGun;
    public GunShotgun ShotgunGun;
    public GunAR ARGun;

    [Header("MAGIC")]
    public Ward WardSpell;

    private InputSystem_Actions _inputActions;
    public List<GunBase> Guns => _guns;
    private List<GunBase> _guns;
    private int _currentGunIndex = 0;

    private void Awake()
    {
        _inputActions = new InputSystem_Actions();        
    }

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        _guns = new List<GunBase> { RevolverGun, ShotgunGun, ARGun };
        foreach (var gun in _guns)
        {
            gun.enabled = false;
        }
        _guns[_currentGunIndex].enabled = true;
    }

    private void SelectIndex(int index)
    {
        if (index < 0 || index >= _guns.Count)
        {
            Debug.LogWarning($"Invalid gun index: {index}");
            return;
        }
        _guns[_currentGunIndex].enabled = false;
        _currentGunIndex = index;
        _guns[_currentGunIndex].enabled = true;
        Debug.Log($"Selected Gun: {_guns[_currentGunIndex].name}");
    }

    private void ChangeIndex(InputAction.CallbackContext context)
    {
        if (context.performed)
        {
            float scrollValue = context.ReadValue<float>();
            if (scrollValue > 0)
            {
                SelectIndex((_currentGunIndex + 1) % _guns.Count);
            }
            else if (scrollValue < 0)
            {
                SelectIndex((_currentGunIndex - 1 + _guns.Count) % _guns.Count);
            }
            Debug.Log($"Selected Gun: {_guns[_currentGunIndex].name}");
        }
    }

    private void SubscribeInputs(bool enable)
    {
        if (enable)
        {
            _inputActions.Player.Enable();
            _inputActions.Player.ChangeGun.performed += ChangeIndex;
            _inputActions.Player.Revolver.performed += ctx => SelectIndex(0);
            _inputActions.Player.Shotgun.performed += ctx => SelectIndex(1);
            _inputActions.Player.AR.performed += ctx => SelectIndex(2);
            _inputActions.Player.Shield.performed += ctx => WardSpell.CastWard();
        }
        else
        {
            _inputActions.Player.ChangeGun.performed -= ChangeIndex;
            _inputActions.Player.Revolver.performed -= ctx => SelectIndex(0);
            _inputActions.Player.Shotgun.performed -= ctx => SelectIndex(1);
            _inputActions.Player.AR.performed -= ctx => SelectIndex(2);
            _inputActions.Player.Shield.performed -= ctx => WardSpell.CastWard();
            _inputActions.Player.Disable();
        }
    }

    private void OnEnable()
    {
        SubscribeInputs(true);
    }

    private void OnDisable()
    {
        SubscribeInputs(false);
    }

    private void OnDestroy()
    {
        SubscribeInputs(false);
        _inputActions.Dispose();
    }
}
