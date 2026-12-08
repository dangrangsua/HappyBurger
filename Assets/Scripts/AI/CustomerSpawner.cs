using UnityEngine;

public class CustomerSpawner : MonoBehaviour
{
    [Header("Cài đặt Cửa ra vào")]
    public GameObject customerPrefab; 
    public CheckoutQueue targetQueue; // Để trống sẽ dùng CheckoutQueue.Instance mặc định
    public Transform exitPoint; // Để trống sẽ tự lấy vị trí của Spawner làm cửa ra
    public float spawnInterval = 3f;

    [Header("Cân bằng tốc độ spawn theo Level (Lv1 -> Lv10)")]
    public bool scaleWithLevel = true;
    public float startSpawnInterval = 3.8f; // Lv1 (chậm, dễ thở)
    public float minSpawnInterval = 1.5f;   // Lv10 (nhanh, đông khách)
    
    private float timer = 0f;

    private float GetCurrentSpawnInterval()
    {
        if (!scaleWithLevel || ProgressionManager.Instance == null)
            return spawnInterval;

        float t = Mathf.Clamp01((ProgressionManager.Instance.CurrentLevel - 1) / 9f);
        return Mathf.Lerp(startSpawnInterval, minSpawnInterval, t);
    }

    void Update()
    {
        if (customerPrefab == null) return;

        CheckoutQueue queue = targetQueue != null ? targetQueue : CheckoutQueue.Instance;

        // Chặn: Nếu Quầy thanh toán tồn tại và Hàng đợi CHƯA FULL
        if (queue != null && !queue.IsFull())
        {
            timer += Time.deltaTime;
            
            if (timer >= GetCurrentSpawnInterval())
            {
                GameObject customerObj = Instantiate(customerPrefab, transform.position, Quaternion.identity);
                CustomerAI ai = customerObj.GetComponent<CustomerAI>();
                if (ai != null)
                {
                    ai.assignedQueue = queue;
                    if (ai.exitPoint == null)
                    {
                        ai.exitPoint = exitPoint != null ? exitPoint : transform;
                    }
                }
                timer = 0f; 
            }
        }
    }
}