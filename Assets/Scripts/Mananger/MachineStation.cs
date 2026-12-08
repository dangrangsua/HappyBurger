using UnityEngine;

public class MachineStation : MonoBehaviour
{
    public GameObject burgerPrefab; // Prefab đồ ăn máy này nhả ra (Burger hoặc Coffee)
    public FoodType foodType = FoodType.Burger;

    private PlayerStacking cachedPlayerStack;

    private void Awake()
    {
        // Tự đồng bộ foodType theo FoodItem / tên Prefab nếu quên đổi dropdown
        if (burgerPrefab != null)
        {
            foodType = FoodItem.DetectFromPrefab(burgerPrefab, foodType);
        }
    }

    /// <summary>
    /// Kiểm tra máy đã thực sự được xây và đang hoạt động (tránh khách đòi món hoặc Bot lấy đồ từ máy Lv0 chưa xây).
    /// </summary>
    public bool IsBuiltAndActive()
    {
        if (!gameObject.activeInHierarchy || burgerPrefab == null) return false;

        BuildingUpgrade bu = GetComponent<BuildingUpgrade>();
        if (bu != null && bu.startUnbuilt && bu.currentLevel <= 0) return false;

        return true;
    }

    // Hàm này được InteractableZone gọi cho Player
    public void GiveFoodToPlayer()
    {
        if (cachedPlayerStack == null)
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null)
            {
                cachedPlayerStack = player.GetComponent<PlayerStacking>();
            }
        }

        if (cachedPlayerStack != null)
        {
            GiveFoodTo(cachedPlayerStack, playSound: true);
        }
        else
        {
            Debug.Log("Lỗi: Không tìm thấy Player! Hãy kiểm tra lại Tag.");
        }
    }

    /// <summary>
    /// Dùng chung cho cả Player và Bot nhân viên (StaffAI) để lấy đồ từ máy.
    /// </summary>
    public bool GiveFoodTo(PlayerStacking carrier, bool playSound = true)
    {
        if (carrier == null || burgerPrefab == null) return false;
        if (!carrier.CanStack(foodType)) return false;

        carrier.AddItem(burgerPrefab, foodType);

        if (playSound && AudioManager.Instance != null)
        {
            AudioManager.Instance.PlaySpawnBurgerSound();
        }

        return true;
    }
}