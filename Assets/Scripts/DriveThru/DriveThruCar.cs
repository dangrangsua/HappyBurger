using UnityEngine;
using TMPro;

/// <summary>
/// Gắn lên Prefab xe (ví dụ: Assets/Prefabs/car.prefab).
/// Điều khiển xe chạy theo Waypoints, giữ khoảng cách dọc đường với xe trước,
/// dừng tại cửa sổ nhận đơn Burger và rời đi sau khi đủ đồ.
/// </summary>
public class DriveThruCar : MonoBehaviour
{
    [Header("Di chuyển & Chỉnh hướng Model")]
    public float moveSpeed = 6f;
    public float turnSpeed = 320f;
    [Tooltip("Chỉnh 0, 90, -90 hoặc 180 nếu mũi xe trong model bị xoay lệch hướng chạy")]
    public float modelYawOffset = 0f;

    [Header("Đơn hàng & UI trên nóc xe")]
    public int minOrder = 4;
    public int maxOrder = 7;
    public GameObject orderBubble;
    public TextMeshProUGUI quantityText;
    [Tooltip("Điểm bánh sẽ bay tới (để trống sẽ tự lấy phía trên thân xe)")]
    public Transform foodReceivePoint;

    [Header("Hiệu ứng (Tuỳ chọn)")]
    public ParticleSystem exhaustVfx;

    private enum State { Entering, WaitingAtWindow, Leaving }
    private State currentState;

    private DriveThruManager manager;
    private Transform[] entryPath;
    private Transform[] exitPath;
    private int wpIndex;

    private int initialOrderCount;
    private int burgersNeeded;
    private float distanceCovered;
    private Quaternion windowTargetRotation;
    private bool hasWindowRotation;

    public float DistanceCovered => distanceCovered;

    private void Awake()
    {
        // Tự động tìm OrderCanvas / TextMeshProUGUI giống CustomerAI nếu chưa kéo trong Inspector
        if (orderBubble == null)
        {
            Transform bubbleTrans = transform.Find("OrderCanvas");
            if (bubbleTrans != null)
            {
                orderBubble = bubbleTrans.gameObject;
            }
            else
            {
                Canvas c = GetComponentInChildren<Canvas>(true);
                if (c != null) orderBubble = c.gameObject;
            }
        }

        if (quantityText == null && orderBubble != null)
        {
            quantityText = orderBubble.GetComponentInChildren<TextMeshProUGUI>(true);
        }

        if (orderBubble != null)
        {
            WorldBubbleOverlay.ApplyAlwaysOnTop(orderBubble);
            orderBubble.SetActive(false);
        }
    }

    public void Init(DriveThruManager mgr, Transform[] entry, Transform[] exit)
    {
        manager = mgr;
        entryPath = entry;
        exitPath = exit;
        currentState = State.Entering;
        distanceCovered = 0f;

        if (orderBubble != null) orderBubble.SetActive(false);

        // Xoay sẵn đầu xe về waypoint tiếp theo ngay lúc spawn
        if (entryPath != null && entryPath.Length > 1 && entryPath[1] != null)
        {
            wpIndex = 1;
            Vector3 initialDir = entryPath[1].position - transform.position;
            initialDir.y = 0f;
            if (initialDir.sqrMagnitude > 0.001f)
            {
                transform.rotation = Quaternion.LookRotation(initialDir) * Quaternion.Euler(0f, modelYawOffset, 0f);
            }
        }
        else
        {
            wpIndex = 0;
        }

        // Lưu sẵn hướng dừng chuẩn tại cửa sổ (hướng từ waypoint áp chót -> waypoint cửa sổ)
        hasWindowRotation = false;
        if (entryPath != null && entryPath.Length >= 2)
        {
            Transform prev = entryPath[entryPath.Length - 2];
            Transform last = entryPath[entryPath.Length - 1];
            if (prev != null && last != null)
            {
                Vector3 dir = last.position - prev.position;
                dir.y = 0f;
                if (dir.sqrMagnitude > 0.001f)
                {
                    windowTargetRotation = Quaternion.LookRotation(dir) * Quaternion.Euler(0f, modelYawOffset, 0f);
                    hasWindowRotation = true;
                }
            }
        }
    }

    private void Update()
    {
        if (manager == null) return;

        if (currentState == State.Entering)
        {
            MoveAlongEntry();
        }
        else if (currentState == State.WaitingAtWindow)
        {
            SetExhaustActive(false);

            if (hasWindowRotation)
            {
                transform.rotation = Quaternion.RotateTowards(transform.rotation, windowTargetRotation, turnSpeed * Time.deltaTime);
            }

            if (orderBubble != null && orderBubble.activeSelf && Camera.main != null)
            {
                orderBubble.transform.rotation = Camera.main.transform.rotation;
            }
        }
        else if (currentState == State.Leaving)
        {
            MoveAlongExit();
        }
    }

    private void MoveAlongEntry()
    {
        if (entryPath == null || wpIndex >= entryPath.Length)
        {
            ReachWindow();
            return;
        }

        // Bỏ qua nếu có phần tử null trong mảng waypoint
        if (entryPath[wpIndex] == null)
        {
            wpIndex++;
            return;
        }

        // Kiểm tra khoảng cách dọc đường với xe ngay phía trước để tự dừng êm
        DriveThruCar ahead = manager.GetCarAhead(this);
        if (ahead != null && (ahead.DistanceCovered - distanceCovered) <= manager.carSpacing)
        {
            SetExhaustActive(false);
            return;
        }

        SetExhaustActive(true);
        MoveTowardsPoint(entryPath[wpIndex].position, trackDistance: true);

        if (Vector3.Distance(transform.position, entryPath[wpIndex].position) <= 0.05f)
        {
            wpIndex++;
            if (wpIndex >= entryPath.Length)
            {
                ReachWindow();
            }
        }
    }

    private void MoveAlongExit()
    {
        if (exitPath == null || exitPath.Length == 0 || wpIndex >= exitPath.Length)
        {
            Destroy(gameObject);
            return;
        }

        if (exitPath[wpIndex] == null)
        {
            wpIndex++;
            return;
        }

        SetExhaustActive(true);
        MoveTowardsPoint(exitPath[wpIndex].position, trackDistance: false);

        if (Vector3.Distance(transform.position, exitPath[wpIndex].position) <= 0.05f)
        {
            wpIndex++;
            if (wpIndex >= exitPath.Length)
            {
                Destroy(gameObject);
            }
        }
    }

    private void MoveTowardsPoint(Vector3 target, bool trackDistance)
    {
        Vector3 oldPos = transform.position;
        Vector3 nextPos = Vector3.MoveTowards(oldPos, target, moveSpeed * Time.deltaTime);
        transform.position = nextPos;

        if (trackDistance)
        {
            distanceCovered += Vector3.Distance(oldPos, nextPos);
        }

        Vector3 dir = target - oldPos;
        dir.y = 0f;
        if (dir.sqrMagnitude > 0.0001f)
        {
            Quaternion targetRot = Quaternion.LookRotation(dir) * Quaternion.Euler(0f, modelYawOffset, 0f);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRot, turnSpeed * Time.deltaTime);
        }
    }

    private void ReachWindow()
    {
        currentState = State.WaitingAtWindow;
        SetExhaustActive(false);

        int safeMin = Mathf.Max(1, minOrder);
        int safeMax = Mathf.Max(safeMin, maxOrder);
        burgersNeeded = Random.Range(safeMin, safeMax + 1);
        initialOrderCount = burgersNeeded;

        UpdateOrderUI();
        if (orderBubble != null) orderBubble.SetActive(true);

        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayCarHornSound();
    }

    private void UpdateOrderUI()
    {
        if (quantityText != null)
        {
            quantityText.text = burgersNeeded.ToString();
        }
    }

    public bool IsWaitingAtWindow()
    {
        return currentState == State.WaitingAtWindow && burgersNeeded > 0;
    }

    public Vector3 GetReceivePosition()
    {
        if (foodReceivePoint != null) return foodReceivePoint.position;
        return transform.position + Vector3.up * 1.2f;
    }

    /// <summary>
    /// Nhận 1 cái Burger. Trả về true nếu xe đã đủ đơn và bắt đầu rời đi.
    /// </summary>
    public bool ReceiveSingleFood()
    {
        if (!IsWaitingAtWindow()) return false;

        burgersNeeded--;
        UpdateOrderUI();

        if (burgersNeeded <= 0)
        {
            if (orderBubble != null) orderBubble.SetActive(false);

            currentState = State.Leaving;
            wpIndex = 0;

            if (manager != null)
            {
                manager.OnCarServed(this, initialOrderCount);
            }

            return true;
        }

        return false;
    }

    private void SetExhaustActive(bool active)
    {
        if (exhaustVfx == null) return;

        if (active && !exhaustVfx.isPlaying)
        {
            exhaustVfx.Play();
        }
        else if (!active && exhaustVfx.isPlaying)
        {
            exhaustVfx.Stop();
        }
    }
}
