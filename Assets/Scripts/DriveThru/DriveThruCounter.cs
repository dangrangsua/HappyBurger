using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Gắn lên Quầy xếp Drive-Thru (ví dụ: Quay lam burger).
/// Player đứng vào vùng Trigger để đặt Burger từ tay lên quầy theo dạng lưới.
/// DriveThruManager sẽ ưu tiên rút Burger từ quầy này để giao cho xe.
/// </summary>
public class DriveThruCounter : MonoBehaviour
{
    [Header("Mở khóa & Loại món")]
    public bool isUnlocked = true;
    public FoodType acceptedFood = FoodType.Burger;

    [Header("Vị trí & Xếp lưới đồ ăn trên quầy")]
    public Transform foodPlacementPoint;
    public int maxCapacity = 16;
    public int gridX = 2;
    public int gridZ = 2;
    public float itemSpacing = 0.45f;
    public float itemHeight = 0.2f;

    [Header("Tốc độ đặt bánh")]
    public float placeSpeed = 0.12f;

    private readonly List<GameObject> stackedFoods = new List<GameObject>();
    private PlayerStacking playerInside;
    private float placeTimer;
    private int placedComboCount;

    public int CurrentCount
    {
        get
        {
            CleanupNullFoods();
            return stackedFoods.Count;
        }
    }

    public bool HasFood()
    {
        CleanupNullFoods();
        return stackedFoods.Count > 0;
    }

    public bool CanAcceptFood()
    {
        CleanupNullFoods();
        return stackedFoods.Count < maxCapacity;
    }

    public void UnlockCounter()
    {
        isUnlocked = true;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            playerInside = other.GetComponent<PlayerStacking>();
            placeTimer = placeSpeed; // Đặt ngay cái đầu tiên khi vừa bước vào
            placedComboCount = 0;
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            playerInside = null;
            placeTimer = 0f;
            placedComboCount = 0;
        }
    }

    private void Update()
    {
        if (!isUnlocked || playerInside == null) return;

        if (!playerInside.HasItems(acceptedFood) || !CanAcceptFood())
        {
            placedComboCount = 0;
            return;
        }

        placeTimer += Time.deltaTime;
        if (placeTimer >= placeSpeed)
        {
            placeTimer = 0f;
            PlaceOneFromPlayer();
        }
    }

    private void PlaceOneFromPlayer()
    {
        if (PlaceOneFrom(playerInside, playSound: true))
        {
            // Combo sound đã xử lý trong PlaceOneFrom
        }
    }

    /// <summary>
    /// Đặt 1 cái bánh từ tay Player hoặc Bot nhân viên (StaffAI) lên Quầy xếp Drive-Thru.
    /// </summary>
    public bool PlaceOneFrom(PlayerStacking carrier, bool playSound = true)
    {
        if (!isUnlocked || carrier == null || !carrier.HasItems(acceptedFood) || !CanAcceptFood()) return false;

        GameObject food = carrier.RemoveItem(acceptedFood);
        if (food == null) return false;

        Vector3 worldScale = food.transform.lossyScale;
        Transform anchor = foodPlacementPoint != null ? foodPlacementPoint : transform;
        int index = stackedFoods.Count;

        food.transform.SetParent(null);
        food.transform.position = anchor.position + anchor.rotation * CalculateSlotLocalPosition(index);
        food.transform.rotation = anchor.rotation;
        food.transform.localScale = worldScale;

        stackedFoods.Add(food);

        if (playSound && AudioManager.Instance != null)
        {
            placedComboCount++;
            AudioManager.Instance.PlayPlaceBurgerSound(placedComboCount);
        }

        if (carrier.CompareTag("Player"))
        {
            DailyMissionManager.NotifyFoodDelivered(acceptedFood, 1);
        }

        return true;
    }

    /// <summary>
    /// Rút 1 cái bánh trên cùng khỏi quầy để giao cho xe Drive-Thru.
    /// </summary>
    public GameObject TakeOneFood()
    {
        CleanupNullFoods();
        if (stackedFoods.Count == 0) return null;

        int lastIndex = stackedFoods.Count - 1;
        GameObject food = stackedFoods[lastIndex];
        stackedFoods.RemoveAt(lastIndex);

        if (food != null)
        {
            food.transform.SetParent(null);
        }

        return food;
    }

    private Vector3 CalculateSlotLocalPosition(int index)
    {
        int safeGridX = Mathf.Max(1, gridX);
        int safeGridZ = Mathf.Max(1, gridZ);
        int itemsPerLayer = safeGridX * safeGridZ;

        int layer = index / itemsPerLayer;
        int posInLayer = index % itemsPerLayer;

        int xPos = posInLayer % safeGridX;
        int zPos = posInLayer / safeGridX;

        // Căn giữa lưới theo X và Z xung quanh foodPlacementPoint
        float offsetX = (xPos - (safeGridX - 1) * 0.5f) * itemSpacing;
        float offsetZ = (zPos - (safeGridZ - 1) * 0.5f) * itemSpacing;

        return new Vector3(offsetX, layer * itemHeight, offsetZ);
    }

    private void CleanupNullFoods()
    {
        for (int i = stackedFoods.Count - 1; i >= 0; i--)
        {
            if (stackedFoods[i] == null)
            {
                stackedFoods.RemoveAt(i);
            }
        }
    }

    private void OnDrawGizmosSelected()
    {
        Transform anchor = foodPlacementPoint != null ? foodPlacementPoint : transform;
        Gizmos.color = new Color(1f, 0.75f, 0.1f, 0.85f);

        int previewCount = Mathf.Max(1, gridX) * Mathf.Max(1, gridZ);
        for (int i = 0; i < previewCount; i++)
        {
            Vector3 worldPos = anchor.position + anchor.rotation * CalculateSlotLocalPosition(i);
            Gizmos.DrawWireCube(worldPos, new Vector3(itemSpacing * 0.8f, itemHeight * 0.8f, itemSpacing * 0.8f));
        }
    }
}
