using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Bot nhân viên đa năng (StaffAI):
/// Tự động lo cả Khu Burger, Khu Cafe, Drive-Thru và Take-Away:
/// 1. Dọn mọi bàn bẩn (Burger & Cafe)
/// 2. Lấy đúng loại món (Burger hoặc Coffee) từ máy đã xây và giao cho bàn ăn gần nhất
/// 3. Phụ chất Burger lên Quầy xếp Drive-Thru và chất Burger/Coffee lên 2 khay bàn Take-Away
/// </summary>
public class StaffAI : MonoBehaviour
{
    [Header("Components")]
    public NavMeshAgent agent;
    public Animator anim;
    public PlayerStacking myStack;

    [Header("Hành vi Bot")]
    public Transform restPoint;
    public DriveThruCounter driveThruCounter;
    public TakeAwayStation takeAwayStation;
    public bool helpDriveThru = true;
    public bool helpTakeAway = true;
    public bool helpCafeWing = true;
    public float interactDistance = 2.8f;
    public float pickupInterval = 0.45f;
    public float serveInterval = 0.25f;
    public float searchInterval = 0.3f;
    public float stuckTimeout = 2.5f;

    private enum State
    {
        Idle,
        GoingToClean,
        GoingToMachine,
        DeliveringToTable,
        DeliveringToDriveThru,
        DeliveringToTakeAway
    }

    private State currentState = State.Idle;
    private DiningTable targetTable;
    private MachineStation targetMachine;
    private FoodType desiredPickupType = FoodType.Burger;

    private float actionTimer;
    private float searchTimer;
    private float stuckTimer;
    private Vector3 lastStuckCheckPos;
    private NavMeshPath cachedPath;

    private void Awake()
    {
        if (agent == null) agent = GetComponent<NavMeshAgent>();
        if (anim == null) anim = GetComponent<Animator>();
        if (myStack == null) myStack = GetComponent<PlayerStacking>();
        cachedPath = new NavMeshPath();
        lastStuckCheckPos = transform.position;
    }

    public void Init(Transform rest, DriveThruCounter dtCounter)
    {
        restPoint = rest;
        driveThruCounter = dtCounter;
    }

    public void ApplyStats(float moveSpeed, int stackCapacity)
    {
        if (agent != null) agent.speed = moveSpeed;
        if (myStack != null) myStack.maxCapacity = stackCapacity;
    }

    private void Update()
    {
        if (agent == null || myStack == null) return;

        if (anim != null)
        {
            anim.SetFloat("Speed", agent.velocity.magnitude);
        }

        switch (currentState)
        {
            case State.Idle:
                UpdateIdle();
                break;
            case State.GoingToClean:
                UpdateGoingToClean();
                break;
            case State.GoingToMachine:
                UpdateGoingToMachine();
                break;
            case State.DeliveringToTable:
                UpdateDeliveringToTable();
                break;
            case State.DeliveringToDriveThru:
                UpdateDeliveringToDriveThru();
                break;
            case State.DeliveringToTakeAway:
                UpdateDeliveringToTakeAway();
                break;
        }
    }

    private void UpdateIdle()
    {
        searchTimer += Time.deltaTime;
        if (searchTimer < searchInterval) return;
        searchTimer = 0f;

        if (driveThruCounter == null && helpDriveThru)
        {
            driveThruCounter = FindFirstObjectByType<DriveThruCounter>();
        }
        if (takeAwayStation == null && helpTakeAway)
        {
            takeAwayStation = FindFirstObjectByType<TakeAwayStation>();
        }

        // 1. Nếu trên tay ĐANG CẦM ĐỒ -> giao đúng loại món đang cầm
        if (myStack.HasItems())
        {
            FoodType heldType = myStack.CurrentFoodType;

            DiningTable tableNeed = FindNearestTable(t => t.HasCustomerWaitingFor(heldType));
            if (tableNeed != null)
            {
                SetTargetTable(tableNeed, State.DeliveringToTable);
                return;
            }

            if (heldType == FoodType.Burger && IsDriveThruReadyForFood())
            {
                currentState = State.DeliveringToDriveThru;
                actionTimer = serveInterval;
                MoveTo(driveThruCounter.transform.position);
                return;
            }

            if (IsTakeAwayReadyForFood(heldType))
            {
                currentState = State.DeliveringToTakeAway;
                actionTimer = serveInterval;
                MoveTo(takeAwayStation.transform.position);
                return;
            }
        }
        else
        {
            // 2. Tay trống -> Ưu tiên 1: dọn bàn bẩn gần nhất (cả Burger & Cafe)
            DiningTable dirtyTable = FindNearestTable(t => t.IsDirty());
            if (dirtyTable != null)
            {
                SetTargetTable(dirtyTable, State.GoingToClean);
                return;
            }

            // 3. Tay trống -> Ưu tiên 2: tìm nhu cầu gần nhất (bàn ăn / Drive-Thru / Take-Away) mà có máy đi tới được
            if (TryPickBestFoodTypeToFetch(out FoodType neededType, out MachineStation bestMachine))
            {
                desiredPickupType = neededType;
                targetMachine = bestMachine;
                currentState = State.GoingToMachine;
                actionTimer = pickupInterval;
                MoveTo(bestMachine.transform.position);
                return;
            }
        }

        // 4. Rảnh việc -> về điểm đứng nghỉ
        if (restPoint != null)
        {
            if (HorizontalDistance(transform.position, restPoint.position) > 1.2f)
            {
                MoveTo(restPoint.position);
            }
            else if (agent.hasPath)
            {
                agent.ResetPath();
            }
        }
    }

    private bool TryPickBestFoodTypeToFetch(out FoodType chosenType, out MachineStation chosenMachine)
    {
        chosenType = FoodType.Burger;
        chosenMachine = null;

        float bestScore = float.MaxValue;

        // Tự động thu thập toàn bộ loại món từ các máy đang hoạt động trong scene (chạy chung cho mọi Theme)
        MachineStation[] allMachines = FindObjectsByType<MachineStation>(FindObjectsSortMode.None);
        List<FoodType> typesToCheck = new List<FoodType>();
        for (int i = 0; i < allMachines.Length; i++)
        {
            MachineStation m = allMachines[i];
            if (m == null || !m.IsBuiltAndActive()) continue;
            if (!helpCafeWing && m.foodType == FoodType.Coffee) continue;
            if (!typesToCheck.Contains(m.foodType))
            {
                typesToCheck.Add(m.foodType);
            }
        }

        for (int i = 0; i < typesToCheck.Count; i++)
        {
            FoodType ft = typesToCheck[i];
            MachineStation machine = FindNearestMachine(ft);
            if (machine == null) continue;

            // Ưu tiên bàn ăn cần đúng món này trước
            DiningTable table = FindNearestTable(t => t.HasCustomerWaitingFor(ft));
            if (table != null)
            {
                float score = HorizontalDistance(transform.position, table.transform.position);
                if (score < bestScore)
                {
                    bestScore = score;
                    chosenType = ft;
                    chosenMachine = machine;
                }
                continue;
            }

            // Kiểm tra Drive-Thru (Theme 1 - Burger) và Take-Away (mọi Theme)
            if (ft == FoodType.Burger && IsDriveThruReadyForFood())
            {
                float score = 50f + HorizontalDistance(transform.position, driveThruCounter.transform.position);
                if (score < bestScore)
                {
                    bestScore = score;
                    chosenType = ft;
                    chosenMachine = machine;
                }
            }
            else if (IsTakeAwayReadyForFood(ft))
            {
                float score = 60f + HorizontalDistance(transform.position, takeAwayStation.transform.position);
                if (score < bestScore)
                {
                    bestScore = score;
                    chosenType = ft;
                    chosenMachine = machine;
                }
            }
        }

        return chosenMachine != null;
    }

    private bool IsDriveThruReadyForFood()
    {
        return helpDriveThru
            && driveThruCounter != null
            && driveThruCounter.gameObject.activeInHierarchy
            && driveThruCounter.isUnlocked
            && driveThruCounter.CanAcceptFood()
            && CanReach(driveThruCounter.transform.position);
    }

    private bool IsTakeAwayReadyForFood(FoodType type)
    {
        return helpTakeAway
            && takeAwayStation != null
            && takeAwayStation.gameObject.activeInHierarchy
            && takeAwayStation.isUnlocked
            && takeAwayStation.CanAcceptFood(type)
            && CanReach(takeAwayStation.transform.position);
    }

    private void UpdateGoingToClean()
    {
        if (targetTable == null || !targetTable.IsDirty())
        {
            ResetToIdle();
            return;
        }

        if (HasReachedDestination(targetTable.transform.position))
        {
            targetTable.CleanTable();
            ResetToIdle();
        }
        else if (CheckIfStuck())
        {
            ResetToIdle();
        }
    }

    private void UpdateGoingToMachine()
    {
        if (targetMachine == null || !targetMachine.IsBuiltAndActive() || !myStack.CanStack(desiredPickupType))
        {
            ResetToIdle();
            return;
        }

        if (HasReachedDestination(targetMachine.transform.position))
        {
            if (agent.hasPath) agent.ResetPath();
            ResetStuckTracker();

            actionTimer += Time.deltaTime;
            if (actionTimer >= pickupInterval)
            {
                actionTimer = 0f;
                targetMachine.GiveFoodTo(myStack, playSound: false);

                if (!myStack.CanStack(desiredPickupType))
                {
                    ResetToIdle();
                }
            }
        }
        else if (CheckIfStuck())
        {
            ResetToIdle();
        }
    }

    private void UpdateDeliveringToTable()
    {
        if (targetTable == null || !myStack.HasItems())
        {
            ResetToIdle();
            return;
        }

        FoodType heldType = myStack.CurrentFoodType;
        if (!targetTable.HasCustomerWaitingFor(heldType))
        {
            ResetToIdle();
            return;
        }

        if (HasReachedDestination(targetTable.transform.position))
        {
            if (agent.hasPath) agent.ResetPath();
            ResetStuckTracker();

            actionTimer += Time.deltaTime;
            if (actionTimer >= serveInterval)
            {
                actionTimer = 0f;
                bool served = targetTable.ServeOneFrom(myStack, playSound: false);
                if (!served || !myStack.HasItems() || !targetTable.HasCustomerWaitingFor(myStack.CurrentFoodType))
                {
                    ResetToIdle();
                }
            }
        }
        else if (CheckIfStuck())
        {
            ResetToIdle();
        }
    }

    private void UpdateDeliveringToDriveThru()
    {
        if (!IsDriveThruReadyForFood() || !myStack.HasItems(FoodType.Burger))
        {
            ResetToIdle();
            return;
        }

        if (HasReachedDestination(driveThruCounter.transform.position))
        {
            if (agent.hasPath) agent.ResetPath();
            ResetStuckTracker();

            actionTimer += Time.deltaTime;
            if (actionTimer >= serveInterval)
            {
                actionTimer = 0f;
                bool placed = driveThruCounter.PlaceOneFrom(myStack, playSound: false);
                if (!placed || !driveThruCounter.CanAcceptFood() || !myStack.HasItems(FoodType.Burger))
                {
                    ResetToIdle();
                }
            }
        }
        else if (CheckIfStuck())
        {
            ResetToIdle();
        }
    }

    private void UpdateDeliveringToTakeAway()
    {
        if (!myStack.HasItems())
        {
            ResetToIdle();
            return;
        }

        FoodType heldType = myStack.CurrentFoodType;
        if (!IsTakeAwayReadyForFood(heldType))
        {
            ResetToIdle();
            return;
        }

        if (HasReachedDestination(takeAwayStation.transform.position))
        {
            if (agent.hasPath) agent.ResetPath();
            ResetStuckTracker();

            actionTimer += Time.deltaTime;
            if (actionTimer >= serveInterval)
            {
                actionTimer = 0f;
                bool placed = takeAwayStation.PlaceOneFrom(myStack, heldType, playSound: false);
                if (!placed || !takeAwayStation.CanAcceptFood(heldType) || !myStack.HasItems(heldType))
                {
                    ResetToIdle();
                }
            }
        }
        else if (CheckIfStuck())
        {
            ResetToIdle();
        }
    }

    private void SetTargetTable(DiningTable table, State nextState)
    {
        targetTable = table;
        currentState = nextState;
        actionTimer = serveInterval;
        MoveTo(table.transform.position);
    }

    private void MoveTo(Vector3 targetPos)
    {
        ResetStuckTracker();
        if (agent != null && agent.isOnNavMesh)
        {
            if (NavMesh.SamplePosition(targetPos, out NavMeshHit hit, 2.5f, NavMesh.AllAreas))
            {
                agent.SetDestination(hit.position);
            }
            else
            {
                agent.SetDestination(targetPos);
            }
        }
    }

    private bool HasReachedDestination(Vector3 targetPos)
    {
        if (HorizontalDistance(transform.position, targetPos) <= interactDistance)
        {
            return true;
        }

        if (!agent.pathPending && agent.hasPath && agent.remainingDistance <= 0.6f && agent.velocity.sqrMagnitude < 0.05f)
        {
            return true;
        }

        return false;
    }

    private bool CheckIfStuck()
    {
        if (HorizontalDistance(transform.position, lastStuckCheckPos) > 0.25f)
        {
            ResetStuckTracker();
            return false;
        }

        stuckTimer += Time.deltaTime;
        return stuckTimer >= stuckTimeout;
    }

    private void ResetStuckTracker()
    {
        stuckTimer = 0f;
        lastStuckCheckPos = transform.position;
    }

    private void ResetToIdle()
    {
        currentState = State.Idle;
        targetTable = null;
        targetMachine = null;
        searchTimer = searchInterval;
        actionTimer = 0f;
        ResetStuckTracker();
    }

    private bool CanReach(Vector3 worldPos)
    {
        if (agent == null || !agent.isOnNavMesh) return false;
        if (!NavMesh.SamplePosition(worldPos, out NavMeshHit hit, 2.5f, NavMesh.AllAreas)) return false;

        if (cachedPath == null) cachedPath = new NavMeshPath();
        return NavMesh.CalculatePath(transform.position, hit.position, NavMesh.AllAreas, cachedPath)
            && cachedPath.status == NavMeshPathStatus.PathComplete;
    }

    private DiningTable FindNearestTable(System.Predicate<DiningTable> condition)
    {
        if (TableManager.Instance == null) return null;

        DiningTable best = null;
        float bestDist = float.MaxValue;

        List<DiningTable> allTables = TableManager.Instance.GetAllTables();
        for (int i = 0; i < allTables.Count; i++)
        {
            DiningTable t = allTables[i];
            if (t == null || !t.gameObject.activeInHierarchy || !t.isBuilt) continue;
            if (!helpCafeWing && t.acceptedFood == FoodType.Coffee) continue;
            if (!condition(t)) continue;
            if (!CanReach(t.transform.position)) continue;

            float d = HorizontalDistance(transform.position, t.transform.position);
            if (d < bestDist)
            {
                bestDist = d;
                best = t;
            }
        }

        return best;
    }

    private MachineStation FindNearestMachine(FoodType type)
    {
        MachineStation[] machines = FindObjectsByType<MachineStation>(FindObjectsSortMode.None);
        MachineStation best = null;
        float bestDist = float.MaxValue;

        for (int i = 0; i < machines.Length; i++)
        {
            MachineStation m = machines[i];
            if (m == null || !m.IsBuiltAndActive()) continue;
            if (m.foodType != type) continue;
            if (!CanReach(m.transform.position)) continue;

            float d = HorizontalDistance(transform.position, m.transform.position);
            if (d < bestDist)
            {
                bestDist = d;
                best = m;
            }
        }

        return best;
    }

    private float HorizontalDistance(Vector3 a, Vector3 b)
    {
        float dx = a.x - b.x;
        float dz = a.z - b.z;
        return Mathf.Sqrt(dx * dx + dz * dz);
    }
}
