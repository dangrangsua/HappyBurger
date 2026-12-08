using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class DiningTable : MonoBehaviour
{
    [Header("Loại món phục vụ tại bàn")]
    public FoodType acceptedFood = FoodType.Burger;
    [Tooltip("Các loại món bổ sung bàn này có thể phục vụ (VD Theme 2: acceptedFood = BBQ, thêm IceCream)")]
    public FoodType[] additionalAcceptedFoods;
    [Tooltip("Sẽ được BuildingUpgrade bật lên true khi bàn đã xây xong Lv1")]
    public bool isBuilt = true;
    [Tooltip("Nếu > 0 sẽ ghi đè moneyValue của cọc tiền theo cấp bàn (Lv1/Lv2/Lv3)")]
    public int overrideMoneyValue = 0;

    [Header("Khoảng cách đặt món trên bàn")]
    public float burgerStackHeight = 0.15f;
    [Tooltip("Nâng cốc Coffee lên vừa mặt bàn (vì pivot cốc nằm giữa thân)")]
    public float coffeeBaseYOffset = 0.28f;
    [Tooltip("Khoảng cách xếp chồng trục Y giữa các cốc Coffee (không bị chèn vào nhau)")]
    public float coffeeStackHeight = 0.55f;

    [Header("Điểm đặt & Tiền")]
    public Transform foodPlacementPoint;
    public GameObject moneyPrefab;
    [Header("Xếp Tiền Cạnh Bàn")]
    public Transform moneyDropPoint; // Điểm thả tiền cạnh bàn
    public float moneySpacing = 0.4f; // Khoảng cách giữa các cọc tiền (chiều ngang/dọc)
    public float moneyHeight = 0.2f;  // Độ dày của 1 cọc tiền (chiều cao)
    public int gridX = 2; // Số cột ngang (như trong ảnh là 2)
    public int gridZ = 2; // Số cột dọc

    // Danh sách lưu lại số tiền đang có trên sàn để xếp chồng lên tiếp
    private List<GameObject> activeMoneyList = new List<GameObject>();
    public int moneyPerBurger = 10;

    [Header("Rác & Dọn dẹp")]
    public GameObject trashPrefab;      // Kéo Prefab Rác vào đây
    public GameObject cleanVfxPrefab;   // Slot VFX dọn bàn (tuỳ chọn)
    public ParticleSystem cleanVfxInstance;
    public float cleanVfxLifetime = 2f;
    private bool isDirty = false;       // Bàn có đang bẩn không?
    private List<GameObject> trashOnTable = new List<GameObject>(); // Danh sách rác trên bàn

    [Header("Danh sách ghế")]
    public Transform[] seatPoints;
    private List<Transform> occupiedSeats = new List<Transform>();

    private List<CustomerAI> waitingCustomers = new List<CustomerAI>();
    private List<GameObject> foodsOnTable = new List<GameObject>();

    private PlayerStacking playerInside;
    private float serveTimer;
    private int servedComboCount;
    public float serveSpeed = 0.25f;

    public bool AcceptsFood(FoodType type)
    {
        if (type == acceptedFood) return true;
        if (additionalAcceptedFoods != null)
        {
            for (int i = 0; i < additionalAcceptedFoods.Length; i++)
            {
                if (additionalAcceptedFoods[i] == type) return true;
            }
        }
        return false;
    }

    public bool HasCustomerWaitingFor(FoodType type)
    {
        if (!isBuilt) return false;
        waitingCustomers.RemoveAll(c => c == null || !c.IsStillWaiting());
        for (int i = 0; i < waitingCustomers.Count; i++)
        {
            if (waitingCustomers[i].RequestedFoodType == type) return true;
        }
        return false;
    }

    public FoodType GetNeededFoodType()
    {
        while (waitingCustomers.Count > 0 && (waitingCustomers[0] == null || !waitingCustomers[0].IsStillWaiting()))
        {
            waitingCustomers.RemoveAt(0);
        }

        if (waitingCustomers.Count > 0)
        {
            return waitingCustomers[0].RequestedFoodType;
        }

        return acceptedFood;
    }

    public bool IsDirty()
    {
        return isBuilt && isDirty;
    }

    public bool NeedsFood()
    {
        if (!isBuilt) return false;
        while (waitingCustomers.Count > 0 && (waitingCustomers[0] == null || !waitingCustomers[0].IsStillWaiting()))
        {
            waitingCustomers.RemoveAt(0);
        }
        return waitingCustomers.Count > 0;
    }

    public bool HasEmptySeat()
    {
        // QUAN TRỌNG: Bàn chưa xây, đang ẩn hoặc đang bẩn -> Chặn khách mới vào
        if (!isBuilt || !gameObject.activeInHierarchy || isDirty) return false;
        if (seatPoints == null || seatPoints.Length == 0) return false;

        return occupiedSeats.Count < seatPoints.Length;
    }

    public Transform ClaimSeat()
    {
        if (HasEmptySeat())
        {
            for (int i = 0; i < seatPoints.Length; i++)
            {
                if (seatPoints[i] != null && !occupiedSeats.Contains(seatPoints[i]))
                {
                    occupiedSeats.Add(seatPoints[i]);
                    return seatPoints[i];
                }
            }
        }
        return null;
    }

    public void RegisterCustomerWaiting(CustomerAI customer)
    {
        if (customer != null && !waitingCustomers.Contains(customer))
        {
            waitingCustomers.Add(customer);
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            playerInside = other.GetComponent<PlayerStacking>();
            serveTimer = serveSpeed; // Giao ngay cái đầu tiên khi bước vào
            servedComboCount = 0;

            // Nếu bước vào mà bàn đang có rác -> Dọn luôn
            if (isDirty) CleanTable(true);
        }
    }

    // Dùng thêm OnTriggerStay: Nếu Player đang đứng sẵn lúc khách vừa ăn xong, sẽ tự động dọn rác ngay lập tức
    private void OnTriggerStay(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            if (playerInside == null) playerInside = other.GetComponent<PlayerStacking>();
            if (isDirty) CleanTable(true);
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            playerInside = null;
            serveTimer = 0f;
            servedComboCount = 0;
        }
    }

    private void Update()
    {
        if (!isBuilt || playerInside == null) return;

        waitingCustomers.RemoveAll(c => c == null || !c.IsStillWaiting());

        if (waitingCustomers.Count == 0 || !playerInside.HasItems() || !HasCustomerWaitingFor(playerInside.CurrentFoodType))
        {
            servedComboCount = 0;
            return;
        }

        serveTimer += Time.deltaTime;
        if (serveTimer >= serveSpeed)
        {
            serveTimer = 0f;
            ServeOneFoodToFrontCustomer();
        }
    }

    private void ServeOneFoodToFrontCustomer()
    {
        if (ServeOneFrom(playerInside, playSound: true))
        {
            // Giữ logic tăng combo cho Player đã xử lý bên trong ServeOneFrom
        }
    }

    /// <summary>
    /// Giao 1 món từ tay Player hoặc Bot nhân viên (StaffAI) cho khách đang chờ đúng món tại bàn.
    /// </summary>
    public bool ServeOneFrom(PlayerStacking carrier, bool playSound = true)
    {
        if (!NeedsFood() || carrier == null || !carrier.HasItems()) return false;

        waitingCustomers.RemoveAll(c => c == null || !c.IsStillWaiting());

        int matchIndex = -1;
        for (int i = 0; i < waitingCustomers.Count; i++)
        {
            if (carrier.HasItems(waitingCustomers[i].RequestedFoodType))
            {
                matchIndex = i;
                break;
            }
        }
        if (matchIndex < 0) return false;

        CustomerAI currentCustomer = waitingCustomers[matchIndex];
        FoodType neededFood = currentCustomer.RequestedFoodType;

        GameObject food = carrier.RemoveItem(neededFood);
        if (food == null) return false;

        foodsOnTable.RemoveAll(f => f == null);

        Vector3 worldScale = food.transform.lossyScale;
        Transform anchor = foodPlacementPoint != null ? foodPlacementPoint : transform;

        food.transform.SetParent(null);
        food.transform.position = CalculateFoodPlacementPosition(anchor, foodsOnTable.Count, food, neededFood);
        food.transform.rotation = Quaternion.identity;
        food.transform.localScale = worldScale;

        foodsOnTable.Add(food);

        if (playSound && AudioManager.Instance != null)
        {
            servedComboCount++;
            AudioManager.Instance.PlayPlaceBurgerSound(servedComboCount);
        }

        bool isSatisfied = currentCustomer.ReceiveSingleFood();
        if (isSatisfied)
        {
            waitingCustomers.RemoveAt(matchIndex);
        }

        if (carrier.CompareTag("Player"))
        {
            DailyMissionManager.NotifyFoodDelivered(neededFood, 1);
        }

        return true;
    }

    private Vector3 CalculateFoodPlacementPosition(Transform anchor, int index, GameObject foodObj, FoodType type)
    {
        FoodItem fi = foodObj != null ? foodObj.GetComponent<FoodItem>() : null;
        if (fi != null && (fi.stackHeightOverride > 0f || fi.baseYOffsetOverride > 0f))
        {
            float baseY = fi.baseYOffsetOverride;
            float stepY = fi.stackHeightOverride > 0f ? fi.stackHeightOverride : burgerStackHeight;
            return anchor.position + Vector3.up * (baseY + index * stepY);
        }

        if (FoodItem.IsTallItem(type))
        {
            return anchor.position + Vector3.up * (coffeeBaseYOffset + index * coffeeStackHeight);
        }

        return anchor.position + Vector3.up * (index * burgerStackHeight);
    }

    // GỌI KHI KHÁCH ĂN XONG
    public void CustomerFinishedEating(Transform seat, int burgerCount)
    {
        // 1. Nhả ghế ra
        if (occupiedSeats.Contains(seat))
        {
            occupiedSeats.Remove(seat);
        }

        // 2. Chỉ xóa đúng số bánh khách này đã ăn (tránh xóa nhầm bánh của khách khác cùng bàn 2/4 ghế)
        foodsOnTable.RemoveAll(f => f == null);
        int toRemove = Mathf.Min(burgerCount, foodsOnTable.Count);
        for (int i = 0; i < toRemove; i++)
        {
            int lastIdx = foodsOnTable.Count - 1;
            Destroy(foodsOnTable[lastIdx]);
            foodsOnTable.RemoveAt(lastIdx);
        }

        // 3. Sinh tiền và Rác
        SpawnMoney(burgerCount);
        SpawnTrash();
    }

    void SpawnMoney(int count)
    {
        if (moneyPrefab == null) return;

        // Dọn dẹp danh sách: Nếu người chơi đã nhặt cục tiền nào thì loại bỏ khỏi danh sách đếm
        activeMoneyList.RemoveAll(m => m == null);

        // Lấy vị trí bắt đầu xếp (nếu không gán điểm DropPoint thì mặc định chệch ra mép bàn 1.5f)
        Vector3 startPos = moneyDropPoint != null ? moneyDropPoint.position : transform.position + new Vector3(1.5f, 0, 0);

        for (int i = 0; i < count; i++)
        {
            int currentMoneyCount = activeMoneyList.Count;

            // Toán học để chia lưới (Grid Math)
            int itemsPerLayer = gridX * gridZ; // Ví dụ lưới 2x2 = 4 cục/lớp
            int currentLayer = currentMoneyCount / itemsPerLayer; // Đang ở tầng thứ mấy
            int posInLayer = currentMoneyCount % itemsPerLayer;   // Vị trí thứ mấy trong tầng đó

            int xPos = posInLayer % gridX;
            int zPos = posInLayer / gridX;

            // Tính toán tọa độ cuối cùng cho cục tiền này
            Vector3 targetPos = startPos + new Vector3(xPos * moneySpacing, currentLayer * moneyHeight, zPos * moneySpacing);

            // Sinh ra tiền và thêm vào danh sách
            GameObject money = Instantiate(moneyPrefab, targetPos, moneyPrefab.transform.rotation);
            if (overrideMoneyValue > 0)
            {
                MoneyItem mi = money.GetComponent<MoneyItem>();
                if (mi != null) mi.moneyValue = overrideMoneyValue;
            }
            activeMoneyList.Add(money);
        }
    }

    // --- LOGIC XỬ LÝ RÁC ---
    void SpawnTrash()
    {
        isDirty = true; // Khóa bàn lại!
        if (trashPrefab != null)
        {
            Vector3 spawnBasePos = foodPlacementPoint != null ? foodPlacementPoint.position : transform.position;
            // Vứt rác hơi lệch ra 1 tí so với tiền
            Vector3 randomOffset = new Vector3(Random.Range(-0.5f, 0.5f), 0, Random.Range(-0.5f, 0.5f));
            
            GameObject trash = Instantiate(trashPrefab, spawnBasePos + randomOffset, Quaternion.identity);
            trashOnTable.Add(trash);
        }
    }

    public void CleanTable(bool playSound = false)
    {
        bool hadTrash = isDirty || trashOnTable.Count > 0;

        // Hủy toàn bộ rác trên bàn
        for (int i = trashOnTable.Count - 1; i >= 0; i--)
        {
            Destroy(trashOnTable[i]);
        }
        trashOnTable.Clear();

        isDirty = false; // Mở khóa bàn! Khách hàng ở quầy sẽ tự động check và đi vào.

        if (hadTrash)
        {
            if (playSound && AudioManager.Instance != null)
                AudioManager.Instance.PlayCleanTrashSound();
            if (cleanVfxInstance != null) cleanVfxInstance.Play();
            if (cleanVfxPrefab != null)
            {
                Vector3 pos = foodPlacementPoint != null ? foodPlacementPoint.position : transform.position + Vector3.up * 0.5f;
                GameObject vfx = Instantiate(cleanVfxPrefab, pos, Quaternion.identity);
                Destroy(vfx, Mathf.Max(0.2f, cleanVfxLifetime));
            }
        }

        Debug.Log("Người chơi đã dọn rác, bàn lại sạch sẽ!");
    }
}



// private IEnumerator ServeFoodRoutine(PlayerStacking playerStack)
//     {
//         // Khởi tạo bộ đếm bánh mỗi khi bắt đầu phục vụ
//         int servedCount = 0; 

//         while (waitingCustomers.Count > 0 && playerStack.HasItems())
//         {
//             CustomerAI currentCustomer = waitingCustomers[0];

//             if (currentCustomer != null && currentCustomer.IsStillWaiting())
//             {
//                 GameObject food = playerStack.RemoveItem();

//                 if (food != null)
//                 {
//                     food.transform.SetParent(foodPlacementPoint != null ? foodPlacementPoint : transform);
//                     food.transform.localPosition = Vector3.up * (foodsOnTable.Count * 0.15f);
//                     food.transform.localRotation = Quaternion.identity;

//                     foodsOnTable.Add(food);

//                     // --- PHÁT ÂM THANH ĐẶT BÁNH VỚI TONE CAO DẦN ---
//                     servedCount++; // Tăng đếm số bánh
//                     if (AudioManager.Instance != null)
//                     {
//                         AudioManager.Instance.PlayPlaceBurgerSound(servedCount);
//                     }
//                     // ------------------------------------------------

//                     bool isSatisfied = currentCustomer.ReceiveSingleFood();
//                     if (isSatisfied)
//                     {
//                         waitingCustomers.RemoveAt(0);
//                     }
//                 }
//             }
//             else
//             {
//                 waitingCustomers.RemoveAt(0);
//             }

//             yield return new WaitForSeconds(serveSpeed);
//         }

//         servingCoroutine = null;
//     }