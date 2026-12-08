using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Gắn lên vùng Trigger phía sau bàn Take_Away (BoxCollider IsTrigger = true).
/// - Nửa trái (burgerTrayPoint): chất chồng Burger.
/// - Nửa phải (coffeeTrayPoint): chất chồng Coffee.
/// - Khách Take-Away tự xếp hàng phía trước bàn, tự lấy đúng món cần rồi ôm trên tay đi ra cửa và thả tiền lại.
/// </summary>
public class TakeAwayStation : MonoBehaviour
{
    public enum AllowedOrderMode { Both, BurgerOnly, CoffeeOnly }

    [Header("Mở khóa & Loại món bán tại quầy (Mặc định Theme 1: Burger & Coffee)")]
    public bool isUnlocked = true;
    public AllowedOrderMode orderMode = AllowedOrderMode.Both;
    public FoodType primaryFoodType = FoodType.Burger;
    public FoodType secondaryFoodType = FoodType.Coffee;

    [Header("2 Khay đồ ăn trên bàn (Trái: Burger | Phải: Coffee)")]
    public Transform burgerTrayPoint;
    public Transform coffeeTrayPoint;
    public int maxPerTray = 12;
    public int trayGridX = 2;
    public int trayGridZ = 2;
    public float trayItemSpacing = 0.45f;
    public float trayItemHeight = 0.2f;
    public float coffeeTrayItemHeight = 0.55f;
    public float coffeeBaseYOffset = 0.28f;
    public float placeSpeed = 0.12f;

    [Header("Spawn & Hàng đợi Khách Take-Away")]
    public GameObject customerPrefab;
    public Transform customerSpawnPoint;
    public Transform queueStartPoint;
    public Vector3 queueDirection = new Vector3(0f, 0f, -1f);
    public float queueSpacing = 1.4f;
    public int maxQueue = 5;
    public float spawnInterval = 4f;

    [Header("Xếp Tiền cạnh quầy (Giống DiningTable)")]
    public GameObject moneyPrefab;
    public Transform moneyDropPoint;
    public float moneySpacing = 0.4f;
    public float moneyHeight = 0.2f;
    public int moneyGridX = 2;
    public int moneyGridZ = 2;
    [Tooltip("Nếu > 0 sẽ ghi đè moneyValue trên MoneyItem; để 0 giữ nguyên giá trị mặc định của Prefab")]
    public int moneyPerItem = 0;

    private readonly List<GameObject> burgerStack = new List<GameObject>();
    private readonly List<GameObject> coffeeStack = new List<GameObject>();
    private readonly List<TakeAwayCustomer> customerQueue = new List<TakeAwayCustomer>();
    private readonly List<GameObject> activeMoneyList = new List<GameObject>();

    private PlayerStacking playerInside;
    private float placeTimer;
    private int placedComboCount;
    private float spawnTimer;

    private void Start()
    {
        spawnTimer = spawnInterval; // Sinh khách đầu tiên ngay để dễ test
    }

    public void UnlockStation()
    {
        isUnlocked = true;
        spawnTimer = spawnInterval;
    }

    public bool SupportsFood(FoodType type)
    {
        if (orderMode == AllowedOrderMode.BurgerOnly) return type == primaryFoodType;
        if (orderMode == AllowedOrderMode.CoffeeOnly) return type == secondaryFoodType;
        return type == primaryFoodType || type == secondaryFoodType;
    }

    public bool CanAcceptFood(FoodType type)
    {
        if (!SupportsFood(type)) return false;
        List<GameObject> list = GetTrayList(type);
        CleanupNulls(list);
        return list.Count < maxPerTray;
    }

    public bool HasFood(FoodType type)
    {
        if (!SupportsFood(type)) return false;
        List<GameObject> list = GetTrayList(type);
        CleanupNulls(list);
        return list.Count > 0;
    }

    public FoodType PickRandomOrderType()
    {
        if (orderMode == AllowedOrderMode.BurgerOnly) return primaryFoodType;
        if (orderMode == AllowedOrderMode.CoffeeOnly) return secondaryFoodType;
        return Random.value < 0.5f ? primaryFoodType : secondaryFoodType;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            playerInside = other.GetComponent<PlayerStacking>();
            placeTimer = placeSpeed;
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
        if (!isUnlocked) return;

        UpdatePlayerDeposit();
        UpdateCustomerSpawning();
    }

    private void UpdatePlayerDeposit()
    {
        if (playerInside == null || !playerInside.HasItems())
        {
            placedComboCount = 0;
            return;
        }

        FoodType heldType = playerInside.CurrentFoodType;
        if (!CanAcceptFood(heldType))
        {
            placedComboCount = 0;
            return;
        }

        placeTimer += Time.deltaTime;
        if (placeTimer >= placeSpeed)
        {
            placeTimer = 0f;
            PlaceOneFrom(playerInside, heldType, playSound: true);
        }
    }

    /// <summary>
    /// Đặt 1 món từ tay Player (hoặc Bot) lên đúng khay Burger hoặc Coffee trên bàn Take_Away.
    /// </summary>
    public bool PlaceOneFrom(PlayerStacking carrier, FoodType type, bool playSound = true)
    {
        if (!isUnlocked || carrier == null || !carrier.HasItems(type) || !CanAcceptFood(type))
        {
            return false;
        }

        GameObject food = carrier.RemoveItem(type);
        if (food == null) return false;

        List<GameObject> list = GetTrayList(type);
        Transform anchor = GetTrayAnchor(type);
        int index = list.Count;

        Vector3 worldScale = food.transform.lossyScale;
        food.transform.SetParent(null);
        food.transform.position = anchor.position + anchor.rotation * CalculateTraySlotLocalPosition(index, type);
        food.transform.rotation = anchor.rotation;
        food.transform.localScale = worldScale;

        list.Add(food);

        if (playSound && AudioManager.Instance != null)
        {
            placedComboCount++;
            AudioManager.Instance.PlayPlaceBurgerSound(placedComboCount);
        }

        if (carrier.CompareTag("Player"))
        {
            DailyMissionManager.NotifyFoodDelivered(type, 1);
        }

        return true;
    }

    /// <summary>
    /// Khách Take-Away tự rút 1 món đúng loại trên khay tương ứng.
    /// </summary>
    public GameObject TryTakeOneFood(FoodType neededType)
    {
        List<GameObject> list = GetTrayList(neededType);
        CleanupNulls(list);
        if (list.Count == 0) return null;

        int lastIdx = list.Count - 1;
        GameObject food = list[lastIdx];
        list.RemoveAt(lastIdx);
        return food;
    }

    private void UpdateCustomerSpawning()
    {
        CleanupQueue();
        if (customerPrefab == null || queueStartPoint == null) return;
        if (customerQueue.Count >= maxQueue) return;

        spawnTimer += Time.deltaTime;
        if (spawnTimer >= spawnInterval)
        {
            spawnTimer = 0f;
            SpawnCustomer();
        }
    }

    private void SpawnCustomer()
    {
        Vector3 spawnPos = customerSpawnPoint != null
            ? customerSpawnPoint.position
            : queueStartPoint.position + queueDirection.normalized * (maxQueue * queueSpacing + 2f);

        if (NavMesh.SamplePosition(spawnPos, out NavMeshHit hit, 5f, NavMesh.AllAreas))
        {
            spawnPos = hit.position;
        }

        GameObject obj = Instantiate(customerPrefab, spawnPos, Quaternion.identity);
        TakeAwayCustomer customer = obj.GetComponent<TakeAwayCustomer>();
        if (customer == null)
        {
            Debug.LogWarning("[TakeAwayStation] customerPrefab chưa gắn script TakeAwayCustomer!", obj);
            Destroy(obj);
            return;
        }

        Transform exitTarget = customerSpawnPoint != null ? customerSpawnPoint : queueStartPoint;
        customer.Init(this, PickRandomOrderType(), exitTarget);

        customerQueue.Add(customer);
        UpdateQueuePositions();
    }

    public void OnCustomerFinished(TakeAwayCustomer customer, int orderCount)
    {
        customerQueue.Remove(customer);
        UpdateQueuePositions();
        SpawnMoney(orderCount);
    }

    private void UpdateQueuePositions()
    {
        CleanupQueue();
        if (queueStartPoint == null) return;

        Vector3 dir = queueDirection.sqrMagnitude > 0.001f ? queueDirection.normalized : Vector3.back;
        for (int i = 0; i < customerQueue.Count; i++)
        {
            Vector3 targetPos = queueStartPoint.position + dir * (i * queueSpacing);
            customerQueue[i].MoveToQueuePosition(targetPos, i);
        }
    }

    private void SpawnMoney(int count)
    {
        if (moneyPrefab == null) return;

        activeMoneyList.RemoveAll(m => m == null);

        Vector3 startPos = moneyDropPoint != null
            ? moneyDropPoint.position
            : transform.position + new Vector3(-2f, 0f, 0f);

        int safeGridX = Mathf.Max(1, moneyGridX);
        int safeGridZ = Mathf.Max(1, moneyGridZ);
        int itemsPerLayer = safeGridX * safeGridZ;

        for (int i = 0; i < count; i++)
        {
            int currentCount = activeMoneyList.Count;
            int layer = currentCount / itemsPerLayer;
            int posInLayer = currentCount % itemsPerLayer;

            int xPos = posInLayer % safeGridX;
            int zPos = posInLayer / safeGridX;

            Vector3 targetPos = startPos + new Vector3(
                xPos * moneySpacing,
                layer * moneyHeight,
                zPos * moneySpacing
            );

            GameObject moneyObj = Instantiate(moneyPrefab, targetPos, moneyPrefab.transform.rotation);
            if (moneyPerItem > 0)
            {
                MoneyItem item = moneyObj.GetComponent<MoneyItem>();
                if (item != null) item.moneyValue = moneyPerItem;
            }

            activeMoneyList.Add(moneyObj);
        }
    }

    private List<GameObject> GetTrayList(FoodType type)
    {
        return type == secondaryFoodType ? coffeeStack : burgerStack;
    }

    private Transform GetTrayAnchor(FoodType type)
    {
        if (type == secondaryFoodType && coffeeTrayPoint != null) return coffeeTrayPoint;
        if (type == primaryFoodType && burgerTrayPoint != null) return burgerTrayPoint;
        return transform;
    }

    private Vector3 CalculateTraySlotLocalPosition(int index, FoodType type)
    {
        int safeX = Mathf.Max(1, trayGridX);
        int safeZ = Mathf.Max(1, trayGridZ);
        int perLayer = safeX * safeZ;

        int layer = index / perLayer;
        int posInLayer = index % perLayer;

        int xPos = posInLayer % safeX;
        int zPos = posInLayer / safeX;

        float offsetX = (xPos - (safeX - 1) * 0.5f) * trayItemSpacing;
        float offsetZ = (zPos - (safeZ - 1) * 0.5f) * trayItemSpacing;
        bool isTall = FoodItem.IsTallItem(type);
        float stepY = isTall ? coffeeTrayItemHeight : trayItemHeight;
        float baseY = isTall ? coffeeBaseYOffset : 0f;

        return new Vector3(offsetX, baseY + layer * stepY, offsetZ);
    }

    private void CleanupNulls(List<GameObject> list)
    {
        for (int i = list.Count - 1; i >= 0; i--)
        {
            if (list[i] == null) list.RemoveAt(i);
        }
    }

    private void CleanupQueue()
    {
        for (int i = customerQueue.Count - 1; i >= 0; i--)
        {
            if (customerQueue[i] == null) customerQueue.RemoveAt(i);
        }
    }

    private void OnDrawGizmos()
    {
        // Khay món 1 (Cam)
        if (burgerTrayPoint != null)
        {
            Gizmos.color = new Color(1f, 0.55f, 0.1f, 0.9f);
            DrawTrayPreview(burgerTrayPoint, primaryFoodType);
        }

        // Khay món 2 (Xanh dương)
        if (coffeeTrayPoint != null)
        {
            Gizmos.color = new Color(0.2f, 0.8f, 1f, 0.9f);
            DrawTrayPreview(coffeeTrayPoint, secondaryFoodType);
        }

        // Hàng đợi khách Take-Away (Vàng)
        if (queueStartPoint != null)
        {
            Vector3 dir = queueDirection.sqrMagnitude > 0.001f ? queueDirection.normalized : Vector3.back;
            Gizmos.color = Color.yellow;
            for (int i = 0; i < maxQueue; i++)
            {
                Vector3 p = queueStartPoint.position + dir * (i * queueSpacing);
                Gizmos.DrawWireSphere(p + Vector3.up * 0.25f, 0.35f);
            }
        }
    }

    private void DrawTrayPreview(Transform anchor, FoodType type)
    {
        int previewCount = Mathf.Max(1, trayGridX) * Mathf.Max(1, trayGridZ);
        float boxH = FoodItem.IsTallItem(type) ? coffeeTrayItemHeight : trayItemHeight;
        for (int i = 0; i < previewCount; i++)
        {
            Vector3 worldPos = anchor.position + anchor.rotation * CalculateTraySlotLocalPosition(i, type);
            Gizmos.DrawWireCube(worldPos, new Vector3(trayItemSpacing * 0.8f, boxH * 0.8f, trayItemSpacing * 0.8f));
        }
    }
}
