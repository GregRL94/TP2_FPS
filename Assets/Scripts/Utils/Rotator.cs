using UnityEngine;

public class Rotator : MonoBehaviour
{
    [SerializeField] private float _rotationSpeed = 50f;

    // Update is called once per frame
    void Update()
    {
        transform.Rotate(Time.deltaTime * _rotationSpeed * Vector3.up);
    }
}
