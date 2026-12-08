using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Gắn lên Quầy giao Drive-Thru (ví dụ: Quay giao burger) kèm BoxCollider (IsTrigger = true).
/// Quản lý Spawn xe, xếp hàng theo Waypoints, giao bánh từ Quầy xếp (DriveThruCounter)
/// hoặc từ tay PlayerStacking, và thả cọc tiền theo lưới giống DiningTable.
/// </summary>
public class DriveThruManager : MonoBehaviour
{
    [Header("Mở khóa (Sau này nối với BuildingUpgrade Lv5)")]
    public bool isUnlocked = true;

    [Header("Đường chạy (Entry: 0 = Spawn -> Cuối = Cửa sổ)")]
    public Transform[] entryWaypoints;
    [Tooltip("Đường thoát từ Cửa sổ ra ngoài map")]
    public Transform[] exitWaypoints;

    [Header("Cài đặt Xe & Hàng đợi")]
    public GameObject[] carPrefabs;
    public float spawnInterval = 4f;
    public int maxCars = 5;
    public float carSpacing = 3.5f;

    [Header("Cài đặt Giao đồ (2 bước: Quầy xếp -> Quầy giao)")]
    [Tooltip("Kéo Quầy xếp (Quay lam burger có gắn DriveThruCounter) vào đây")]
    public DriveThruCounter foodCounter;
    [Tooltip("Bật = Player phải đứng ở Quầy giao để giao cho xe. Tắt = Tự rút từ Quầy xếp giao cho xe luôn.")]
    public bool requirePlayerAtWindow = true;
    public float serveSpeed = 0.18f;
    public float foodFlyDuration = 0.2f;
    public float foodFlyArcHeight = 0.75f;

    [Header("Xếp Tiền (Giống DiningTable)")]
    public GameObject moneyPrefab;
    public Transform moneyDropPoint;
    public float moneySpacing = 0.4f;
    public float moneyHeight = 0.2f;
    public int gridX = 2;
    public int gridZ = 2;
    [Tooltip("Nếu > 0 sẽ ghi đè moneyValue trên MoneyItem; để 0 sẽ giữ nguyên giá trị mặc định của Prefab")]
    public int moneyPerBurger = 0;

    private readonly List<DriveThruCar> carQueue = new List<DriveThruCar>();
    private readonly List<GameObject> activeMoneyList = new List<GameObject>();

    private PlayerStacking playerAtWindow;
    private float spawnTimer;
    private float serveTimer;
    private int servedComboCount;

    private void Start()
    {
        // Cho chiếc xe đầu tiên ra ngay khi bắt đầu để dễ test
        spawnTimer = spawnInterval;
    }

    public void UnlockDriveThru()
    {
        isUnlocked = true;
        spawnTimer = spawnInterval;

        if (foodCounter != null)
        {
            foodCounter.UnlockCounter();
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            playerAtWindow = other.GetComponent<PlayerStacking>();
            serveTimer = serveSpeed; // Giao ngay khi vừa bước vào vùng
            servedComboCount = 0;
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            playerAtWindow = null;
            serveTimer = 0f;
            servedComboCount = 0;
        }
    }

    private void Update()
    {
        if (!isUnlocked) return;

        CleanupCarQueue();
        UpdateSpawning();
        UpdateServing();
    }

    private void UpdateSpawning()
    {
        if (carPrefabs == null || carPrefabs.Length == 0) return;
        if (entryWaypoints == null || entryWaypoints.Length == 0 || entryWaypoints[0] == null) return;
        if (carQueue.Count >= maxCars) return;
        if (!HasSpaceAtSpawnPoint()) return;

        spawnTimer += Time.deltaTime;
        if (spawnTimer >= spawnInterval)
        {
            spawnTimer = 0f;
            SpawnCar();
        }
    }

    private bool HasSpaceAtSpawnPoint()
    {
        if (carQueue.Count == 0) return true;

        DriveThruCar lastCar = carQueue[carQueue.Count - 1];
        if (lastCar == null) return true;

        return lastCar.DistanceCovered >= carSpacing;
    }

    private void SpawnCar()
    {
        GameObject prefab = carPrefabs[Random.Range(0, carPrefabs.Length)];
        if (prefab == null) return;

        Transform spawnPoint = entryWaypoints[0];
        GameObject carObj = Instantiate(prefab, spawnPoint.position, spawnPoint.rotation);

        DriveThruCar car = carObj.GetComponent<DriveThruCar>();
        if (car == null)
        {
            Debug.LogWarning("[DriveThruManager] Prefab xe chưa gắn script DriveThruCar!", carObj);
            Destroy(carObj);
            return;
        }

        car.Init(this, entryWaypoints, exitWaypoints);
        carQueue.Add(car);
    }

    private void UpdateServing()
    {
        if (carQueue.Count == 0)
        {
            servedComboCount = 0;
            return;
        }

        DriveThruCar frontCar = carQueue[0];
        if (frontCar == null || !frontCar.IsWaitingAtWindow())
        {
            servedComboCount = 0;
            return;
        }

        if (requirePlayerAtWindow && playerAtWindow == null)
        {
            return;
        }

        serveTimer += Time.deltaTime;
        if (serveTimer < serveSpeed) return;

        GameObject food = PullOneFood();
        if (food == null)
        {
            servedComboCount = 0;
            return;
        }

        serveTimer = 0f;
        servedComboCount++;

        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayPlaceBurgerSound(servedComboCount);
        }

        // Hiệu ứng bánh bay ra cửa sổ xe
        StartCoroutine(FlyFoodToCarRoutine(food, frontCar));

        bool isSatisfied = frontCar.ReceiveSingleFood();
        if (isSatisfied)
        {
            servedComboCount = 0;
        }
    }

    /// <summary>
    /// Ưu tiên rút bánh từ Quầy xếp (DriveThruCounter), hết mới rút từ tay Player.
    /// </summary>
    private GameObject PullOneFood()
    {
        if (foodCounter != null && foodCounter.HasFood())
        {
            return foodCounter.TakeOneFood();
        }

        if (playerAtWindow != null && playerAtWindow.HasItems())
        {
            GameObject handFood = playerAtWindow.RemoveItem();
            if (handFood != null)
            {
                FoodItem fi = handFood.GetComponent<FoodItem>();
                DailyMissionManager.NotifyFoodDelivered(fi != null ? fi.foodType : FoodType.Burger, 1);
            }
            return handFood;
        }

        return null;
    }

    private IEnumerator FlyFoodToCarRoutine(GameObject food, DriveThruCar targetCar)
    {
        if (food == null) yield break;

        Vector3 startPos = food.transform.position;
        Vector3 fallbackEndPos = targetCar != null ? targetCar.GetReceivePosition() : startPos + transform.forward;
        float elapsed = 0f;
        float duration = Mathf.Max(0.02f, foodFlyDuration);

        while (elapsed < duration && food != null)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);

            Vector3 endPos = targetCar != null ? targetCar.GetReceivePosition() : fallbackEndPos;
            Vector3 pos = Vector3.Lerp(startPos, endPos, t);
            pos.y += Mathf.Sin(t * Mathf.PI) * foodFlyArcHeight;

            food.transform.position = pos;
            yield return null;
        }

        if (food != null)
        {
            Destroy(food);
        }
    }

    public DriveThruCar GetCarAhead(DriveThruCar self)
    {
        int index = carQueue.IndexOf(self);
        if (index > 0) return carQueue[index - 1];
        return null;
    }

    public void OnCarServed(DriveThruCar car, int orderCount)
    {
        carQueue.Remove(car);
        SpawnMoney(orderCount);
    }

    private void SpawnMoney(int count)
    {
        if (moneyPrefab == null) return;

        activeMoneyList.RemoveAll(m => m == null);

        Vector3 startPos = moneyDropPoint != null
            ? moneyDropPoint.position
            : transform.position + new Vector3(1.5f, 0f, 0f);

        int safeGridX = Mathf.Max(1, gridX);
        int safeGridZ = Mathf.Max(1, gridZ);
        int itemsPerLayer = safeGridX * safeGridZ;

        for (int i = 0; i < count; i++)
        {
            int currentMoneyCount = activeMoneyList.Count;
            int currentLayer = currentMoneyCount / itemsPerLayer;
            int posInLayer = currentMoneyCount % itemsPerLayer;

            int xPos = posInLayer % safeGridX;
            int zPos = posInLayer / safeGridX;

            Vector3 targetPos = startPos + new Vector3(
                xPos * moneySpacing,
                currentLayer * moneyHeight,
                zPos * moneySpacing
            );

            GameObject moneyObj = Instantiate(moneyPrefab, targetPos, moneyPrefab.transform.rotation);

            if (moneyPerBurger > 0)
            {
                MoneyItem moneyItem = moneyObj.GetComponent<MoneyItem>();
                if (moneyItem != null)
                {
                    moneyItem.moneyValue = moneyPerBurger;
                }
            }

            activeMoneyList.Add(moneyObj);
        }
    }

    private void CleanupCarQueue()
    {
        for (int i = carQueue.Count - 1; i >= 0; i--)
        {
            if (carQueue[i] == null)
            {
                carQueue.RemoveAt(i);
            }
        }
    }

    // --- VẼ GIZMOS TRỰC QUAN TRONG SCENE VIEW ---
    private void OnDrawGizmos()
    {
        DrawPathGizmos(entryWaypoints, Color.green, isEntry: true);
        DrawPathGizmos(exitWaypoints, Color.cyan, isEntry: false);
        DrawEstimatedCarSlots();
    }

    private void DrawPathGizmos(Transform[] points, Color lineColor, bool isEntry)
    {
        if (points == null || points.Length == 0) return;

        for (int i = 0; i < points.Length; i++)
        {
            if (points[i] == null) continue;

            // Màu điểm mốc: Spawn = Vàng, Cửa sổ = Đỏ, các điểm cua = màu đường
            if (isEntry && i == 0) Gizmos.color = Color.yellow;
            else if (isEntry && i == points.Length - 1) Gizmos.color = Color.red;
            else Gizmos.color = lineColor;

            Gizmos.DrawSphere(points[i].position, 0.25f);

            if (i + 1 < points.Length && points[i + 1] != null)
            {
                Gizmos.color = lineColor;
                Vector3 a = points[i].position;
                Vector3 b = points[i + 1].position;
                Gizmos.DrawLine(a, b);

                // Vẽ mũi tên nhỏ chỉ hướng chạy ở giữa mỗi đoạn
                Vector3 mid = (a + b) * 0.5f;
                Vector3 dir = (b - a).normalized;
                if (dir.sqrMagnitude > 0.001f)
                {
                    Vector3 right = Quaternion.LookRotation(dir) * Quaternion.Euler(0f, 150f, 0f) * Vector3.forward;
                    Vector3 left = Quaternion.LookRotation(dir) * Quaternion.Euler(0f, -150f, 0f) * Vector3.forward;
                    Gizmos.DrawLine(mid, mid + right * 0.45f);
                    Gizmos.DrawLine(mid, mid + left * 0.45f);
                }
            }
        }
    }

    /// <summary>
    /// Vẽ trước vị trí dự kiến các xe sẽ xếp hàng dọc theo entryWaypoints theo carSpacing.
    /// </summary>
    private void DrawEstimatedCarSlots()
    {
        if (entryWaypoints == null || entryWaypoints.Length < 2 || carSpacing <= 0.1f) return;

        // Tính tổng chiều dài đường vào
        float totalLen = 0f;
        for (int i = 0; i < entryWaypoints.Length - 1; i++)
        {
            if (entryWaypoints[i] == null || entryWaypoints[i + 1] == null) return;
            totalLen += Vector3.Distance(entryWaypoints[i].position, entryWaypoints[i + 1].position);
        }

        Gizmos.color = new Color(1f, 0.5f, 0f, 0.8f);
        for (int slot = 0; slot < maxCars; slot++)
        {
            float distFromStart = totalLen - slot * carSpacing;
            if (distFromStart < 0f) break;

            if (TrySamplePointAlongPath(entryWaypoints, distFromStart, out Vector3 pos, out Vector3 dir))
            {
                Matrix4x4 oldMatrix = Gizmos.matrix;
                Quaternion rot = dir.sqrMagnitude > 0.001f ? Quaternion.LookRotation(dir) : Quaternion.identity;
                Gizmos.matrix = Matrix4x4.TRS(pos + Vector3.up * 0.4f, rot, Vector3.one);
                Gizmos.DrawWireCube(Vector3.zero, new Vector3(1.2f, 0.7f, Mathf.Min(2.2f, carSpacing * 0.75f)));
                Gizmos.matrix = oldMatrix;
            }
        }
    }

    private bool TrySamplePointAlongPath(Transform[] path, float targetDist, out Vector3 position, out Vector3 direction)
    {
        float accumulated = 0f;
        for (int i = 0; i < path.Length - 1; i++)
        {
            Vector3 a = path[i].position;
            Vector3 b = path[i + 1].position;
            float segLen = Vector3.Distance(a, b);

            if (accumulated + segLen >= targetDist || i == path.Length - 2)
            {
                float t = segLen > 0.0001f ? Mathf.Clamp01((targetDist - accumulated) / segLen) : 0f;
                position = Vector3.Lerp(a, b, t);
                direction = (b - a).normalized;
                return true;
            }
            accumulated += segLen;
        }

        position = Vector3.zero;
        direction = Vector3.forward;
        return false;
    }
}
