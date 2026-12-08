using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Gắn lên Prefab khách Take-Away (KhachTakeAway.prefab).
/// Xếp hàng trước bàn Take_Away -> tự bốc đúng loại món (Burger hoặc Coffee) từ mặt bàn
/// -> ôm chồng đồ trên tay (carryPoint) đi ra cửa biến mất.
/// </summary>
public class TakeAwayCustomer : MonoBehaviour
{
    [Header("Animation & UI")]
    public Animator anim;
    public GameObject orderBubble;
    public TextMeshProUGUI quantityText;
    public Image bubbleBgImage;
    public Color burgerBubbleColor = new Color(1f, 0.94f, 0.78f, 1f);
    public Color coffeeBubbleColor = new Color(0.75f, 0.92f, 1f, 1f);

    [Header("Đổi Icon theo món")]
    public Image foodIconImage;
    public Sprite burgerSprite;
    public Sprite coffeeSprite;
    [Tooltip("Bảng icon & màu nền mở rộng cho Theme 2 / Theme 3 (BBQ, IceCream, Mocktail, Popcorn, Hotdog, Cola...)")]
    public FoodVisualEntry[] extraFoodVisuals;

    [Header("Ôm đồ trên tay khi rời đi")]
    public Transform carryPoint;
    public float carryItemHeight = 0.35f;
    public float coffeeCarryItemHeight = 0.55f;
    public float itemGrabFlyDuration = 0.18f;

    [Header("Cài đặt Đơn hàng")]
    public int minOrder = 1;
    public int maxOrder = 3;
    public float grabInterval = 0.3f;

    private enum State { GoingToQueue, GrabbingFood, Leaving }
    private State currentState = State.GoingToQueue;

    private NavMeshAgent agent;
    private TakeAwayStation station;
    private Transform exitPoint;
    private FoodType desiredFood;

    private int indexInLine = -1;
    private int initialOrderCount;
    private int itemsNeeded;
    private float grabTimer;
    private readonly List<GameObject> carriedItems = new List<GameObject>();

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        if (anim == null) anim = GetComponent<Animator>();

        if (orderBubble == null)
        {
            Transform bubbleTrans = transform.Find("OrderCanvas");
            if (bubbleTrans != null) orderBubble = bubbleTrans.gameObject;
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

        if (bubbleBgImage == null && orderBubble != null)
        {
            Transform bg = orderBubble.transform.Find("BubbleBG");
            if (bg != null) bubbleBgImage = bg.GetComponent<Image>();
        }

        if (foodIconImage == null && orderBubble != null)
        {
            Transform icon = orderBubble.transform.Find("FoodIcon");
            if (icon != null) foodIconImage = icon.GetComponent<Image>();
        }

        if (carryPoint == null)
        {
            Transform cp = transform.Find("CarryPoint");
            if (cp != null) carryPoint = cp;
        }

        if (orderBubble != null)
        {
            WorldBubbleOverlay.ApplyAlwaysOnTop(orderBubble);
            orderBubble.SetActive(false);
        }
    }

    public void Init(TakeAwayStation targetStation, FoodType foodToBuy, Transform exit)
    {
        station = targetStation;
        desiredFood = foodToBuy;
        exitPoint = exit;
        currentState = State.GoingToQueue;

        int safeMin = Mathf.Max(1, minOrder);
        int safeMax = Mathf.Max(safeMin, maxOrder);
        initialOrderCount = Random.Range(safeMin, safeMax + 1);
        itemsNeeded = initialOrderCount;

        ApplyFoodVisual();

        if (orderBubble != null) orderBubble.SetActive(false);
    }

    private void ApplyFoodVisual()
    {
        if (extraFoodVisuals != null)
        {
            for (int i = 0; i < extraFoodVisuals.Length; i++)
            {
                if (extraFoodVisuals[i].foodType == desiredFood)
                {
                    if (bubbleBgImage != null && extraFoodVisuals[i].bubbleColor.a > 0.01f)
                    {
                        bubbleBgImage.color = extraFoodVisuals[i].bubbleColor;
                    }
                    if (foodIconImage != null && extraFoodVisuals[i].icon != null)
                    {
                        foodIconImage.sprite = extraFoodVisuals[i].icon;
                    }
                    return;
                }
            }
        }

        if (bubbleBgImage != null)
        {
            bubbleBgImage.color = FoodItem.IsTallItem(desiredFood) ? coffeeBubbleColor : burgerBubbleColor;
        }

        if (foodIconImage != null)
        {
            Sprite targetSprite = FoodItem.IsTallItem(desiredFood) ? coffeeSprite : burgerSprite;
            if (targetSprite != null) foodIconImage.sprite = targetSprite;
        }
    }

    public void MoveToQueuePosition(Vector3 targetPos, int queueIndex)
    {
        indexInLine = queueIndex;
        if (agent != null && agent.isOnNavMesh)
        {
            agent.SetDestination(targetPos);
        }
    }

    private void Update()
    {
        if (agent == null) return;

        if (anim != null)
        {
            anim.SetFloat("Speed", agent.velocity.magnitude);
        }

        if (currentState == State.GoingToQueue)
        {
            if (indexInLine == 0 && !agent.pathPending && agent.remainingDistance <= 0.25f)
            {
                StartGrabbingFood();
            }
        }
        else if (currentState == State.GrabbingFood)
        {
            // Xoay mặt hướng về bàn Take_Away
            if (station != null)
            {
                Vector3 lookDir = station.transform.position - transform.position;
                lookDir.y = 0f;
                if (lookDir.sqrMagnitude > 0.001f)
                {
                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(lookDir), Time.deltaTime * 8f);
                }
            }

            if (orderBubble != null && orderBubble.activeSelf && Camera.main != null)
            {
                orderBubble.transform.rotation = Camera.main.transform.rotation;
            }

            grabTimer += Time.deltaTime;
            if (grabTimer >= grabInterval)
            {
                grabTimer = 0f;
                TryGrabOneItem();
            }
        }
        else if (currentState == State.Leaving)
        {
            if (!agent.pathPending && agent.remainingDistance <= 0.6f)
            {
                Destroy(gameObject);
            }
        }
    }

    private void StartGrabbingFood()
    {
        currentState = State.GrabbingFood;
        grabTimer = grabInterval;
        if (agent.hasPath) agent.ResetPath();

        UpdateOrderUI();
        if (orderBubble != null) orderBubble.SetActive(true);
    }

    private void TryGrabOneItem()
    {
        if (station == null || itemsNeeded <= 0) return;

        GameObject food = station.TryTakeOneFood(desiredFood);
        if (food == null) return; // Trên khay chưa có đúng món -> đứng đợi tiếp

        itemsNeeded--;
        UpdateOrderUI();

        int slotIndex = carriedItems.Count;
        carriedItems.Add(food);
        StartCoroutine(FlyItemToHandRoutine(food, slotIndex));

        if (itemsNeeded <= 0)
        {
            if (orderBubble != null) orderBubble.SetActive(false);
            currentState = State.Leaving;

            station.OnCustomerFinished(this, initialOrderCount);
            LeaveShop();
        }
    }

    private IEnumerator FlyItemToHandRoutine(GameObject food, int stackIndex)
    {
        if (food == null) yield break;

        Vector3 worldScale = food.transform.lossyScale;
        Vector3 startPos = food.transform.position;
        Transform hand = carryPoint != null ? carryPoint : transform;
        FoodItem fi = food.GetComponent<FoodItem>();
        float stepH = (fi != null && fi.stackHeightOverride > 0f)
            ? fi.stackHeightOverride
            : (FoodItem.IsTallItem(desiredFood) ? coffeeCarryItemHeight : carryItemHeight);
        Vector3 localOffset = Vector3.up * (stackIndex * stepH);

        float elapsed = 0f;
        float duration = Mathf.Max(0.02f, itemGrabFlyDuration);

        while (elapsed < duration && food != null && hand != null)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);

            Vector3 targetWorld = hand.TransformPoint(localOffset);
            Vector3 pos = Vector3.Lerp(startPos, targetWorld, t);
            pos.y += Mathf.Sin(t * Mathf.PI) * 0.45f;
            food.transform.position = pos;

            yield return null;
        }

        if (food != null && hand != null)
        {
            food.transform.SetParent(hand, worldPositionStays: false);
            food.transform.localPosition = localOffset;
            food.transform.localRotation = Quaternion.identity;

            // Giữ đúng kích thước thật theo lossyScale dù hand/root có scale khác 1
            Vector3 parentScale = hand.lossyScale;
            food.transform.localScale = new Vector3(
                parentScale.x != 0f ? worldScale.x / parentScale.x : worldScale.x,
                parentScale.y != 0f ? worldScale.y / parentScale.y : worldScale.y,
                parentScale.z != 0f ? worldScale.z / parentScale.z : worldScale.z
            );
        }
    }

    private void LeaveShop()
    {
        if (exitPoint != null && agent != null && agent.isOnNavMesh)
        {
            agent.SetDestination(exitPoint.position);
        }
        else
        {
            Destroy(gameObject, 1.5f);
        }
    }

    private void UpdateOrderUI()
    {
        if (quantityText != null)
        {
            bool hasCustomIcon = false;
            if (extraFoodVisuals != null)
            {
                for (int i = 0; i < extraFoodVisuals.Length; i++)
                {
                    if (extraFoodVisuals[i].foodType == desiredFood && extraFoodVisuals[i].icon != null)
                    {
                        hasCustomIcon = true;
                        break;
                    }
                }
            }

            bool hasDistinctIcons = hasCustomIcon || (burgerSprite != null && coffeeSprite != null);
            if (hasDistinctIcons)
            {
                quantityText.text = itemsNeeded.ToString();
            }
            else
            {
                quantityText.text = desiredFood.ToString()[0] + " " + itemsNeeded;
            }
        }
    }
}
