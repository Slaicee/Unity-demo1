using UnityEngine;
using UnityEngine.Events;

public class Coin : MonoBehaviour
{
    public int coinValue = 1;
    public float rotationSpeed = 90f;
    public float bobAmplitude = 0.3f;
    public float bobFrequency = 1.5f;

    public UnityEvent<Coin> OnCollected;

    private Vector3 startPosition;
    private float bobOffset;

    void Start()
    {
        startPosition = transform.position;
        bobOffset = Random.Range(0f, Mathf.PI * 2f);
    }

    void Update()
    {
        // 绕Y轴旋转，让金币看起来有吸引力
        transform.Rotate(Vector3.up, rotationSpeed * Time.deltaTime, Space.World);

        // 正弦上下浮动，模拟悬浮效果
        float bob = Mathf.Sin(Time.time * bobFrequency + bobOffset) * bobAmplitude;
        transform.position = startPosition + Vector3.up * bob;
    }

    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            OnCollected?.Invoke(this);
            Destroy(gameObject);
        }
    }
}
