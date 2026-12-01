using UnityEngine;

public class CoinPickup : MonoBehaviour
{
    [SerializeField] float spinSpeed = 120f;
    [SerializeField] float bobAmp = 0.2f;
    Vector3 startPos;
    bool collected;

    void Start() => startPos = transform.position;

    void Update()
    {
        if (collected) return;
        transform.Rotate(0f, spinSpeed * Time.deltaTime, 0f, Space.World);
        transform.position = startPos + Vector3.up * (Mathf.Sin(Time.time * 3f) * bobAmp);
    }

    public void Collect()
    {
        if (collected) return;
        collected = true;
        GameLoop.Instance?.CollectCoin();
        Destroy(gameObject);
    }
}
