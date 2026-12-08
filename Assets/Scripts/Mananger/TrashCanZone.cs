using UnityEngine;

/// <summary>
/// Gắn lên thùng rác (kèm BoxCollider tích Is Trigger = true).
/// Khi Player bước vào vùng thùng rác, toàn bộ đồ ăn đang cầm trên tay sẽ bị vứt bỏ.
/// </summary>
public class TrashCanZone : MonoBehaviour
{
    [Header("Cài đặt vứt đồ")]
    [Tooltip("Bật = vứt nhanh từng món (mượt); Tắt = biến mất toàn bộ ngay lập tức")]
    public bool dumpOneByOne = false;
    public float dumpInterval = 0.08f;

    [Header("VFX (Tuỳ chọn)")]
    public GameObject dumpVfxPrefab;
    public float vfxLifetime = 1.5f;

    private PlayerStacking playerInside;
    private float dumpTimer;

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;

        playerInside = other.GetComponent<PlayerStacking>();
        if (playerInside == null || !playerInside.HasItems()) return;

        if (!dumpOneByOne)
        {
            DumpAll(playerInside);
        }
        else
        {
            dumpTimer = dumpInterval; // Vứt ngay món đầu tiên
        }
    }

    private void OnTriggerStay(Collider other)
    {
        if (!dumpOneByOne || !other.CompareTag("Player")) return;

        if (playerInside == null) playerInside = other.GetComponent<PlayerStacking>();
        if (playerInside == null || !playerInside.HasItems()) return;

        dumpTimer += Time.deltaTime;
        if (dumpTimer >= dumpInterval)
        {
            dumpTimer = 0f;
            GameObject item = playerInside.RemoveItem();
            if (item != null)
            {
                Destroy(item);
                PlayDumpFeedback();
            }
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            playerInside = null;
            dumpTimer = 0f;
        }
    }

    private void DumpAll(PlayerStacking stack)
    {
        bool dumpedAny = false;
        while (stack.HasItems())
        {
            GameObject item = stack.RemoveItem();
            if (item != null)
            {
                Destroy(item);
                dumpedAny = true;
            }
        }

        if (dumpedAny)
        {
            PlayDumpFeedback();
        }
    }

    private void PlayDumpFeedback()
    {
        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayCleanTrashSound();

        if (dumpVfxPrefab != null)
        {
            GameObject vfx = Instantiate(dumpVfxPrefab, transform.position + Vector3.up * 0.9f, Quaternion.identity);
            Destroy(vfx, Mathf.Max(0.2f, vfxLifetime));
        }
    }
}