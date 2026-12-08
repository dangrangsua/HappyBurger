using UnityEngine;

public class MoneyItem : MonoBehaviour
{
    public int moneyValue = 15;

    [Header("Hiệu ứng VFX Nhặt tiền (Tuỳ chọn)")]
    public GameObject pickupVfxPrefab;
    public float vfxLifetime = 2f;

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            // Cộng tiền
            if (MoneyManager.Instance != null)
            {
                MoneyManager.Instance.AddMoney(moneyValue);
            }

            // DÒNG NÀY RẤT QUAN TRỌNG: Gọi phát tiếng nhặt tiền FMOD
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayMoneySound();
            }

            // Phát hiệu ứng VFX nếu bạn đã kéo Prefab vào
            if (pickupVfxPrefab != null)
            {
                GameObject vfx = Instantiate(pickupVfxPrefab, transform.position + Vector3.up * 0.25f, Quaternion.identity);
                Destroy(vfx, Mathf.Max(0.2f, vfxLifetime));
            }

            // Xóa cục tiền
            Destroy(gameObject);
        }
    }
}