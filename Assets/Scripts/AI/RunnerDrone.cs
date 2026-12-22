using UnityEngine;

[System.Serializable]
public class DroneSettings
{
    [field: SerializeField, Tooltip("The Drone's HP.")] public float Health { get; private set; }
    [field: SerializeField, Tooltip("The Drone's speed.")] public float Speed { get; private set; }
    [field: SerializeField, Tooltip("The Drone's damage.")] public float Damage { get; private set; }
}

public class RunnerDrone : MonoBehaviour, IDamageable
{
    public DetectionSettings DetectionSettings = new DetectionSettings();
    public DroneSettings DroneSettings = new DroneSettings();
    private Transform _playerTransform;
    private float _currentHealth;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        _currentHealth = DroneSettings.Health;
    }

    // Update is called once per frame
    void Update()
    {
        if (!TryDetectPlayer(out _playerTransform))
        {
            _playerTransform = null;
            return;
        }

        Vector3 aimAt = new Vector3(_playerTransform.position.x, _playerTransform.position.y + 0.75f, _playerTransform.position.z);
        transform.LookAt(aimAt);
        transform.position = Vector3.MoveTowards(transform.position, aimAt, DroneSettings.Speed * Time.deltaTime);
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
        Vector3 adjustedHeight = new Vector3(target.position.x, target.position.y + 1f, target.position.z);
        Vector3 directionToTarget = (adjustedHeight - transform.position).normalized;
        float distanceToTarget = Vector3.Distance(transform.position, adjustedHeight);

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

    public void TakeDamage(float damage)
    {
        _currentHealth -= damage;
        if (_currentHealth <= 0f)
        {
            Destroy(gameObject);
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            other.GetComponent<IDamageable>()?.TakeDamage(DroneSettings.Damage);
            Destroy(gameObject);
        }
    }
}
