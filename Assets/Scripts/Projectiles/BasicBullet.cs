using UnityEngine;

public class BasicBullet : MonoBehaviour, IProjectile
{
    private float _speed;
    private float _lifetime;
    private float _damage;

    // Update is called once per frame
    void Update()
    {
        Move();
        UpdateLifetime();
    }

    private void Move()
    {
        transform.Translate(_speed * Time.deltaTime * Vector3.forward);
    }

    private void UpdateLifetime()
    {
        _lifetime -= Time.deltaTime;
        if (_lifetime <= 0)
        {
            Destroy(gameObject);
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Projectile")) { return; }
        if (other.TryGetComponent<IDamageable>(out IDamageable damageable))
        {
            damageable.TakeDamage(_damage);
        }
        Destroy(gameObject);
    }

    public void Initialize(float speed, float lifetime, float damage)
    {
        _speed = speed;
        _lifetime = lifetime;
        _damage = damage;
    }
}
