using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UI;
using TMPro;

[Serializable]
public struct FoodVisualEntry
{
    public FoodType foodType;
    public Sprite icon;
    public Color bubbleColor;
}

public class CustomerAI : MonoBehaviour
{
    public enum CustomerType { Burger, Cafe }

    [Header("Loại khách hàng (Theme 1 mặc định)")]
    public CustomerType myType;

    [Header("Đa món ăn cho Theme 2 / Theme 3 (Tuỳ chọn)")]
    [Tooltip("Bật khi dùng cho Theme mới (Bãi Biển / Rạp Phim). Tắt = chạy y hệt Theme 1.")]
    public bool useCustomFoodType = false;
    public FoodType primaryFoodType = FoodType.Burger;
    [Tooltip("Nếu điền nhiều món (VD: BBQ & IceCream), khách sẽ chọn ngẫu nhiên 1 món trong các máy đã xây.")]
    public FoodType[] possibleFoodTypes;
    [Tooltip("Bảng đổi Icon + màu nền bong bóng theo từng loại món (dùng khi useCustomFoodType = true)")]
    public FoodVisualEntry[] foodVisuals;

    [Header("Animation & UI")]
    public Animator anim;
    public GameObject orderBubble;
    public TextMeshProUGUI quantityText;

    [Header("Cài đặt Đơn hàng & Ăn uống")]
    public int minOrder = 1;
    public int maxOrder = 3;
    private int initialOrderCount;
    private int burgersNeeded;
    public float eatingDuration = 5f;

    [Header("Hàng đợi & Điểm rời quán (Tự gán từ CustomerSpawner nếu để trống)")]
    public CheckoutQueue assignedQueue;
    public Transform exitPoint;

    public FoodType RequestedFoodType { get; private set; } = FoodType.Burger;

    private NavMeshAgent agent;
    private DiningTable myTable;
    private Transform myAssignedSeat;
    private Image bubbleBgImage;
    private Image foodIconImage;

    private enum State { GoingToQueue, GoingToTable, WaitingForFood, Eating, Leaving }
    private State currentState;
    private int myIndexInLine = -1;

    void Start()
    {
        agent = GetComponent<NavMeshAgent>();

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
            Transform bg = orderBubble.transform.Find("BubbleBG");
            if (bg != null) bubbleBgImage = bg.GetComponent<Image>();

            Transform icon = orderBubble.transform.Find("FoodIcon");
            if (icon != null) foodIconImage = icon.GetComponent<Image>();

            WorldBubbleOverlay.ApplyAlwaysOnTop(orderBubble);
            orderBubble.SetActive(false);
        }

        ResolveRequestedFoodType();

        CheckoutQueue queue = assignedQueue != null ? assignedQueue : CheckoutQueue.Instance;
        if (queue != null && !queue.IsFull())
        {
            assignedQueue = queue;
            currentState = State.GoingToQueue;
            queue.JoinLine(this);
        }
        else
        {
            Destroy(gameObject, 0.5f);
        }
    }

    private void ResolveRequestedFoodType()
    {
        if (!useCustomFoodType)
        {
            RequestedFoodType = myType == CustomerType.Cafe ? FoodType.Coffee : FoodType.Burger;
            return;
        }

        if (possibleFoodTypes != null && possibleFoodTypes.Length > 0)
        {
            // Chỉ chọn các món có máy đang hoạt động trong scene (tránh đòi Kem trước khi xây Máy Kem)
            List<FoodType> available = new List<FoodType>();
            MachineStation[] activeMachines = FindObjectsByType<MachineStation>(FindObjectsSortMode.None);

            for (int i = 0; i < possibleFoodTypes.Length; i++)
            {
                FoodType candidate = possibleFoodTypes[i];
                for (int m = 0; m < activeMachines.Length; m++)
                {
                    if (activeMachines[m] != null && activeMachines[m].IsBuiltAndActive() && activeMachines[m].foodType == candidate)
                    {
                        if (!available.Contains(candidate)) available.Add(candidate);
                        break;
                    }
                }
            }

            if (available.Count > 0)
            {
                RequestedFoodType = available[UnityEngine.Random.Range(0, available.Count)];
            }
            else
            {
                RequestedFoodType = possibleFoodTypes[0];
            }
        }
        else
        {
            RequestedFoodType = primaryFoodType;
        }

        ApplyCustomFoodVisual();
    }

    private void ApplyCustomFoodVisual()
    {
        if (foodVisuals == null || foodVisuals.Length == 0) return;

        for (int i = 0; i < foodVisuals.Length; i++)
        {
            if (foodVisuals[i].foodType == RequestedFoodType)
            {
                if (foodIconImage != null && foodVisuals[i].icon != null)
                {
                    foodIconImage.sprite = foodVisuals[i].icon;
                }
                if (bubbleBgImage != null && foodVisuals[i].bubbleColor.a > 0.01f)
                {
                    bubbleBgImage.color = foodVisuals[i].bubbleColor;
                }
                break;
            }
        }
    }

    public void MoveToQueuePosition(Vector3 targetPos, int index)
    {
        myIndexInLine = index;
        if (agent != null) agent.SetDestination(targetPos);
    }

    void Update()
    {
        if (agent == null) return;

        if (anim != null)
        {
            anim.SetFloat("Speed", agent.velocity.magnitude);
        }

        if (currentState == State.GoingToQueue && myIndexInLine == 0)
        {
            if (!agent.pathPending && agent.remainingDistance <= 0.1f)
            {
                CheckForEmptyTable();
            }
        }
        else if (currentState == State.GoingToTable)
        {
            if (!agent.pathPending && agent.remainingDistance <= agent.stoppingDistance)
            {
                if (myAssignedSeat != null)
                {
                    transform.rotation = Quaternion.Slerp(transform.rotation, myAssignedSeat.rotation, Time.deltaTime * 8f);

                    if (Quaternion.Angle(transform.rotation, myAssignedSeat.rotation) < 2f)
                    {
                        StartWaitingForFood();
                    }
                }
            }
        }
        else if (currentState == State.WaitingForFood)
        {
            if (orderBubble != null && orderBubble.activeSelf && Camera.main != null)
            {
                orderBubble.transform.rotation = Camera.main.transform.rotation;
            }
        }
        else if (currentState == State.Leaving)
        {
            if (!agent.pathPending && agent.remainingDistance <= 0.5f)
            {
                Destroy(gameObject);
            }
        }
    }

    void StartWaitingForFood()
    {
        currentState = State.WaitingForFood;

        // Re-check lại món nếu khách đợi hàng dài trong lúc người chơi vừa xây thêm máy mới
        if (useCustomFoodType && myTable != null && !myTable.AcceptsFood(RequestedFoodType))
        {
            RequestedFoodType = myTable.acceptedFood;
            ApplyCustomFoodVisual();
        }

        burgersNeeded = UnityEngine.Random.Range(minOrder, maxOrder + 1);
        initialOrderCount = burgersNeeded;
        UpdateOrderUI();

        if (orderBubble != null) orderBubble.SetActive(true);

        if (myTable != null)
        {
            myTable.RegisterCustomerWaiting(this);
        }
    }

    void UpdateOrderUI()
    {
        if (quantityText != null)
        {
            quantityText.text = burgersNeeded.ToString();
        }
    }

    public bool ReceiveSingleFood()
    {
        burgersNeeded--;
        UpdateOrderUI();

        if (burgersNeeded <= 0)
        {
            if (orderBubble != null) orderBubble.SetActive(false);
            currentState = State.Eating;

            StartCoroutine(EatAndLeaveRoutine());
            return true;
        }

        return false;
    }

    private IEnumerator EatAndLeaveRoutine()
    {
        bool hasEatingParam = HasAnimatorBoolParam(anim, "IsEating");
        if (hasEatingParam) anim.SetBool("IsEating", true);

        yield return new WaitForSeconds(eatingDuration);

        if (hasEatingParam && anim != null) anim.SetBool("IsEating", false);

        if (myTable != null)
        {
            myTable.CustomerFinishedEating(myAssignedSeat, initialOrderCount);
        }

        LeaveRestaurant();
    }

    private static bool HasAnimatorBoolParam(Animator targetAnim, string paramName)
    {
        if (targetAnim == null || targetAnim.runtimeAnimatorController == null) return false;
        AnimatorControllerParameter[] parameters = targetAnim.parameters;
        for (int i = 0; i < parameters.Length; i++)
        {
            if (parameters[i].type == AnimatorControllerParameterType.Bool && parameters[i].name == paramName)
                return true;
        }
        return false;
    }

    void LeaveRestaurant()
    {
        currentState = State.Leaving;

        Transform targetExit = exitPoint;
        if (targetExit == null)
        {
            GameObject foundExit = GameObject.Find("SpawnBurger");
            if (foundExit != null) targetExit = foundExit.transform;
        }

        if (targetExit != null && agent != null)
        {
            agent.SetDestination(targetExit.position);
        }
        else
        {
            Destroy(gameObject, 1f);
        }
    }

    public bool IsStillWaiting()
    {
        return currentState == State.WaitingForFood && burgersNeeded > 0;
    }

    void CheckForEmptyTable()
    {
        if (TableManager.Instance == null || agent == null) return;

        if (useCustomFoodType)
        {
            myTable = TableManager.Instance.GetTableForFood(RequestedFoodType);
        }
        else if (myType == CustomerType.Burger)
        {
            myTable = TableManager.Instance.GetBurgerTable();
        }
        else
        {
            myTable = TableManager.Instance.GetCafeTable();
        }

        if (myTable != null)
        {
            myAssignedSeat = myTable.ClaimSeat();
            if (myAssignedSeat != null)
            {
                CheckoutQueue queue = assignedQueue != null ? assignedQueue : CheckoutQueue.Instance;
                if (queue != null)
                {
                    queue.LeaveLine(this);
                }
                currentState = State.GoingToTable;
                agent.SetDestination(myAssignedSeat.position);
            }
        }
    }
}
