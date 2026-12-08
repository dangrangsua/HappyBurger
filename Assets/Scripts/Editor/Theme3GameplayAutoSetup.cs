#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using Unity.AI.Navigation;

/// <summary>
/// Cong cu Auto-Wire toan bo Gameplay cho Theme 3 (Rap Chieu Phim) trong 1 click:
/// Menu: HappyBurger -> Theme 3 (Cinema) -> Setup Theme 3 Gameplay (Auto-Wire)
/// - Tao 3 Food Prefab (Popcorn, Hotdog, Cola) tu Theme 3/v3/*.fbx + gan FoodItem
/// - Tao 2 Cinema Customer Prefab Variant (Khach_Cinema_Snack, Khach_Cinema_Lounge) tu Khach.prefab
/// - Gan MachineStation + InteractableZone + NavMeshObstacle truc tiep + BuildingUpgrade cho 4 may
/// - Gan DiningTable + SeatPoints/FoodPoint/MoneyPoint + NavMeshObstacle truc tiep + BuildingUpgrade cho 16 ban
/// - Gan CheckoutQueue, TakeAwayStation (Quay_Ve), PassiveIncomeZone (Khu_Gap_Thu), HR, Upgrade + NavMeshObstacle
/// - Gan NavMeshModifier (Ignore cho ban/ghe/props, NotWalkable cho tuong/duong/cay), canh chan Player & Rebake NavMesh
/// - Noi TableManager, CustomerSpawners, ProgressionManager (themeIndex = 3), ThemeManager
/// </summary>
public static class Theme3GameplayAutoSetup
{
    private const string MapRootName = "--- THEME3_CINEMA_MAP ---";
    private const string Theme3ScenePath = "Assets/Scenes/Theme 3.unity";
    private const string Theme3V3Dir = "Assets/Prefabs/Theme 3/v3";
    private const string FoodPrefabDir = "Assets/Prefabs/Theme 3/Food";
    private const string CinemaAiPrefabDir = "Assets/Prefabs/Theme 3/AI";

    [MenuItem("HappyBurger/Theme 3 (Cinema)/Setup Theme 3 Gameplay (Auto-Wire)", false, 61)]
    public static void SetupTheme3Gameplay()
    {
        var activeScene = EditorSceneManager.GetActiveScene();
        if (!string.Equals(activeScene.name, "Theme 3", StringComparison.OrdinalIgnoreCase))
        {
            bool openTheme3 = EditorUtility.DisplayDialog(
                "Canh bao nham Scene!",
                $"Ban dang mo Scene '{activeScene.name}', khong phai 'Theme 3'.\n\nMo '{Theme3ScenePath}' va chay Setup Gameplay?",
                "Mo Theme 3 & Setup",
                "Huy"
            );
            if (!openTheme3) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            activeScene = EditorSceneManager.OpenScene(Theme3ScenePath, OpenSceneMode.Single);
        }

        GameObject mapRoot = GameObject.Find(MapRootName);
        if (mapRoot == null)
        {
            EditorUtility.DisplayDialog("Thieu Map Theme 3", $"Khong tim thay '{MapRootName}'. Hay chay 'Build Cinema Map' truoc roi bam lai!", "OK");
            return;
        }

        Transform stationsRoot = mapRoot.transform.Find("04_Theme3_Stations_And_Tables");
        Transform spawnsRoot = mapRoot.transform.Find("05_Cinema_Lighting_And_Spawns/Customer_Spawn_Markers");
        if (stationsRoot == null)
        {
            EditorUtility.DisplayDialog("Thieu Stations", "Khong tim thay '04_Theme3_Stations_And_Tables' trong Map Theme 3.", "OK");
            return;
        }

        // 1. Tao / cap nhat 3 Prefab do an Theme 3 (Popcorn, Hotdog, Cola)
        GameObject popcornPrefab = EnsureFoodPrefab("Popcorn", $"{Theme3V3Dir}/Popcorn.fbx", FoodType.Popcorn, 0.28f, 0.0f);
        GameObject hotdogPrefab = EnsureFoodPrefab("Hotdog", $"{Theme3V3Dir}/Hotdog.fbx", FoodType.Hotdog, 0.18f, 0.0f);
        GameObject colaPrefab = EnsureFoodPrefab("Cola", $"{Theme3V3Dir}/Cola.fbx", FoodType.Cola, 0.46f, 0.16f);

        // 2. Tao / cap nhat 2 Prefab Khach Rap Phim (Snack: Popcorn/Hotdog, Lounge: Cola)
        GameObject baseCustomer = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/AI/Khach.prefab");
        GameObject cinemaSnackCustomer = EnsureCinemaCustomerPrefab("Khach_Cinema_Snack", baseCustomer, FoodType.Popcorn, new[] { FoodType.Popcorn, FoodType.Hotdog });
        GameObject cinemaLoungeCustomer = EnsureCinemaCustomerPrefab("Khach_Cinema_Lounge", baseCustomer, FoodType.Cola, new[] { FoodType.Cola });

        // 3. Tai cac Prefab dung chung tu Theme 1
        GameObject moneyPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Money 1.prefab");
        GameObject trashPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Trash.prefab");
        GameObject takeAwayCustomerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/AI/KhachTakeAway.prefab");
        GameObject staffPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/AI/BotStaff/character-male-e.prefab");

        // 4. Auto-wire 4 May che bien (gan NavMeshObstacle truc tiep)
        Transform machinesGroup = stationsRoot.Find("Machines");
        SetupMachine(machinesGroup, "May_Popcorn_1", "may_popcorn_1", "May lam Bap rang #1", popcornPrefab, FoodType.Popcorn, new[] { 40, 140, 320 }, new Vector3(0f, 0f, -1.7f));
        SetupMachine(machinesGroup, "May_Popcorn_2", "may_popcorn_2", "May lam Bap rang #2", popcornPrefab, FoodType.Popcorn, new[] { 320, 480, 760 }, new Vector3(0f, 0f, -1.7f));
        SetupMachine(machinesGroup, "May_Hotdog", "may_hotdog_1", "May lam Hotdog", hotdogPrefab, FoodType.Hotdog, new[] { 110, 260, 520 }, new Vector3(0f, 0f, 1.7f));
        BuildingUpgrade colaUpgrade = SetupMachine(machinesGroup, "May_Cola", "may_cola_1", "May rot Nuoc ngot", colaPrefab, FoodType.Cola, new[] { 450, 660, 960 }, new Vector3(0f, 0f, -1.7f));

        // 5. Auto-wire 16 Ban an (gan NavMeshObstacle truc tiep & SeatPoint nam ngoai ban kinh carve 0.5m)
        List<DiningTable> lobbyTables = new List<DiningTable>();
        List<DiningTable> loungeTables = new List<DiningTable>();

        Transform banDungGroup = stationsRoot.Find("Ban_Dung_Standing (x3)");
        for (int i = 1; i <= 3; i++)
        {
            DiningTable dt = SetupDiningTable(
                banDungGroup, $"Ban_Dung_{i}", $"ban_dung_{i}", $"Ban dung #{i}",
                FoodType.Popcorn, new[] { FoodType.Hotdog },
                new[] { 45, 110, 220 }, new[] { 16, 24, 34 },
                seatOffsets: new[] { new Vector3(0f, 0f, -0.95f) },
                foodOffset: new Vector3(0f, 1.05f, 0f),
                moneyOffset: new Vector3(1.05f, 0.05f, 0f),
                triggerSize: new Vector3(2.8f, 2.2f, 2.8f),
                obstacleCenter: new Vector3(0f, 0.6f, 0f),
                obstacleSize: new Vector3(0.75f, 1.2f, 0.75f),
                moneyPrefab, trashPrefab
            );
            if (dt != null) lobbyTables.Add(dt);
        }

        Transform ban2Group = stationsRoot.Find("Ban_2_Tables (x3)");
        for (int i = 1; i <= 3; i++)
        {
            DiningTable dt = SetupDiningTable(
                ban2Group, $"Ban_2_{i}", $"ban_2_{i}", $"Ban 2 #{i}",
                FoodType.Popcorn, new[] { FoodType.Hotdog },
                new[] { 95, 200, 360 }, new[] { 20, 28, 40 },
                seatOffsets: new[] { new Vector3(-1.05f, 0f, 0f), new Vector3(1.05f, 0f, 0f) },
                foodOffset: new Vector3(0f, 0.85f, 0f),
                moneyOffset: new Vector3(0f, 0.05f, -1.25f),
                triggerSize: new Vector3(3.4f, 2.0f, 3.0f),
                obstacleCenter: new Vector3(0f, 0.6f, 0f),
                obstacleSize: new Vector3(0.85f, 1.2f, 0.85f),
                moneyPrefab, trashPrefab
            );
            if (dt != null) lobbyTables.Add(dt);
        }

        Transform sofaGroup = stationsRoot.Find("Sofa_Double (x3)");
        for (int i = 1; i <= 3; i++)
        {
            DiningTable dt = SetupDiningTable(
                sofaGroup, $"Sofa_{i}", $"sofa_{i}", $"Ghe Sofa doi #{i}",
                FoodType.Popcorn, new[] { FoodType.Hotdog },
                new[] { 220, 440, 780 }, new[] { 26, 38, 52 },
                seatOffsets: new[]
                {
                    new Vector3(-1.05f, 0f, 1.05f),
                    new Vector3(1.05f, 0f, 1.05f),
                    new Vector3(-1.05f, 0f, -1.05f),
                    new Vector3(1.05f, 0f, -1.05f)
                },
                foodOffset: new Vector3(0f, 0.72f, 0f),
                moneyOffset: new Vector3(1.75f, 0.05f, 0f),
                triggerSize: new Vector3(4.2f, 2.0f, 3.6f),
                obstacleCenter: new Vector3(0f, 0.55f, 0f),
                obstacleSize: new Vector3(1.45f, 1.1f, 0.75f),
                moneyPrefab, trashPrefab
            );
            if (dt != null) lobbyTables.Add(dt);
        }

        Transform banTronGroup = stationsRoot.Find("Ban_Tron_Lounge (x7)");
        for (int i = 1; i <= 7; i++)
        {
            DiningTable dt = SetupDiningTable(
                banTronGroup, $"Ban_Tron_{i}", $"ban_tron_{i}", $"Ban tron #{i}",
                FoodType.Cola, Array.Empty<FoodType>(),
                new[] { 380, 660, 1020 }, new[] { 30, 44, 60 },
                seatOffsets: new[] { new Vector3(-1.05f, 0f, 0f), new Vector3(1.05f, 0f, 0f) },
                foodOffset: new Vector3(0f, 0.85f, 0f),
                moneyOffset: new Vector3(0f, 0.05f, -1.25f),
                triggerSize: new Vector3(3.4f, 2.0f, 3.0f),
                obstacleCenter: new Vector3(0f, 0.6f, 0f),
                obstacleSize: new Vector3(0.85f, 1.2f, 0.85f),
                moneyPrefab, trashPrefab
            );
            if (dt != null) loungeTables.Add(dt);
        }

        // 6. Auto-wire 5 Quay & Phong chuc nang + CustomerSpawners
        Transform countersGroup = stationsRoot.Find("Counters_And_Rooms");
        Transform spawnSnack = spawnsRoot != null ? spawnsRoot.Find("Spawn_Cinema_Snack") : null;
        Transform spawnTicket = spawnsRoot != null ? spawnsRoot.Find("Spawn_Cinema_Ticket") : null;
        Transform spawnLounge = spawnsRoot != null ? spawnsRoot.Find("Spawn_Cinema_Lounge") : null;

        SetupCheckoutCounter(countersGroup, "Quay_Thanh_Toan", "quay_thanh_toan", "Quay Thanh Toan", 30, spawnSnack, cinemaSnackCustomer);
        SetupTakeAwayCounter(countersGroup, "Quay_Ve", "quay_ve", "Quay Ve / Snack", 320, spawnTicket, takeAwayCustomerPrefab, moneyPrefab);
        SetupPassiveIncomeCounter(countersGroup, "Khu_Gap_Thu", "khu_gap_thu", "Khu May Gap Thu", 820, moneyPrefab);
        SetupUpgradeRoom(countersGroup, "Phong_Upgrade", "phong_upgrade", "Phong Upgrade", 180);
        SetupHRRoom(countersGroup, "Phong_HR", "phong_hr", "Phong HR", 280, staffPrefab);

        // Secondary queue + Spawner cho Khu Lounge Cola (bat khi May_Cola Lv1 duoc xay)
        if (spawnLounge != null && cinemaLoungeCustomer != null)
        {
            // Dat tai X = 22.8 thang hang tham do & cong Spawn_Cinema_Lounge (tranh cot day nhung X = 20.2)
            GameObject loungeQueueGo = EnsureChild(countersGroup, "Lounge_CheckoutQueue", new Vector3(22.8f, 0.04f, -9.5f));
            CheckoutQueue loungeQueue = GetOrAdd<CheckoutQueue>(loungeQueueGo);
            loungeQueue.isDefaultQueue = false;
            loungeQueue.startPoint = EnsureChild(loungeQueueGo.transform, "StartPoint", new Vector3(0f, 0f, -1.2f)).transform;
            loungeQueue.queueDirection = new Vector3(0f, 0f, -1f);
            loungeQueue.spacing = 1.25f;
            loungeQueue.maxQueue = 5;

            CustomerSpawner loungeSpawner = GetOrAdd<CustomerSpawner>(spawnLounge.gameObject);
            loungeSpawner.customerPrefab = cinemaLoungeCustomer;
            loungeSpawner.targetQueue = loungeQueue;
            loungeSpawner.exitPoint = spawnLounge;
            loungeSpawner.spawnInterval = 4.2f;
            spawnLounge.gameObject.SetActive(false);

            if (colaUpgrade != null)
            {
                AppendObjectToEnable(colaUpgrade, spawnLounge.gameObject);
            }
        }

        // 7. Noi TableManager
        TableManager tableManager = UnityEngine.Object.FindFirstObjectByType<TableManager>(FindObjectsInactive.Include);
        if (tableManager == null)
        {
            GameObject tmGo = new GameObject("TableManager");
            Undo.RegisterCreatedObjectUndo(tmGo, "Create TableManager");
            tableManager = tmGo.AddComponent<TableManager>();
        }
        tableManager.gameObject.SetActive(true);
        Undo.RecordObject(tableManager, "Wire Theme 3 TableManager");
        tableManager.burgerTables = lobbyTables;
        tableManager.cafeTables = loungeTables;
        tableManager.extraTables = new List<DiningTable>();

        // 8. Bat lai ProgressionManager, don sach 27 Pad_* & WC_Area cu cua Theme 1, tat SpawnBurger & Cafe_TakeAway_System cu
        CleanupLegacyTheme1Gameplay(activeScene);

        ProgressionManager pm = UnityEngine.Object.FindFirstObjectByType<ProgressionManager>(FindObjectsInactive.Include);
        if (pm != null)
        {
            Transform pmRoot = pm.transform.root;
            if (pmRoot != null && !pmRoot.gameObject.activeSelf)
            {
                Undo.RecordObject(pmRoot.gameObject, "Enable Progression System");
                pmRoot.gameObject.SetActive(true);
            }
            if (!pm.gameObject.activeSelf)
            {
                Undo.RecordObject(pm.gameObject, "Enable ProgressionManager");
                pm.gameObject.SetActive(true);
            }

            if (pmRoot != null)
            {
                Transform legacyWc = pmRoot.Find("WC_Area");
                if (legacyWc != null && legacyWc.gameObject.activeSelf)
                {
                    Undo.RecordObject(legacyWc.gameObject, "Hide Legacy Theme 1 WC_Area");
                    legacyWc.gameObject.SetActive(false);
                }

                // Xoa sach cac Pad_* cu cua Theme 1 de khong trung nodeId (quay_thanh_toan, phong_upgrade, phong_hr, ban_2_1..3...)
                List<GameObject> legacyPads = new List<GameObject>();
                for (int i = 0; i < pmRoot.childCount; i++)
                {
                    Transform ch = pmRoot.GetChild(i);
                    if (ch != null && ch.name.StartsWith("Pad_", StringComparison.OrdinalIgnoreCase))
                    {
                        legacyPads.Add(ch.gameObject);
                    }
                }
                foreach (GameObject pad in legacyPads)
                {
                    Undo.DestroyObjectImmediate(pad);
                }
            }

            Undo.RecordObject(pm, "Configure ProgressionManager for Theme 3");
            pm.themeIndex = 3;
        }

        // 9. Cap nhat ThemeManager scene names neu co trong Scene
        ThemeManager themeMgr = UnityEngine.Object.FindFirstObjectByType<ThemeManager>(FindObjectsInactive.Include);
        if (themeMgr != null && themeMgr.themes != null && themeMgr.themes.Length >= 3)
        {
            Undo.RecordObject(themeMgr, "Sync ThemeManager Scene Names");
            themeMgr.themes[0].sceneName = "Theme 1_v2";
            themeMgr.themes[1].sceneName = "Theme 2";
            themeMgr.themes[2].sceneName = "Theme 3";
        }

        // 10. Canh chan Player + CapsuleCollider sat san sanh rap (Y = 0)
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player != null)
        {
            GroundPlayerToFloor(player, overrideXZ: true, targetX: -2.0f, targetZ: -5.5f);
        }

        // 11. Gan NavMeshModifier (Ignore cho ban ghe/props, NotWalkable cho tuong/duong/cay) & Rebake NavMesh
        string navMeshLocation = EnsureAndRebakeNavMesh(mapRoot);

        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(activeScene);

        Debug.Log($"<color=#E8B84B>[Theme3GameplayAutoSetup]</color> Hoan tat! Da auto-wire 4 May, {lobbyTables.Count} Ban Sanh, {loungeTables.Count} Ban Lounge, 5 Quay/Phong, NavMeshObstacle truc tiep, ProgressionManager (Theme 3) & NavMesh ({navMeshLocation})!");
        EditorUtility.DisplayDialog(
            "Theme 3 Gameplay Auto-Setup Complete!",
            $"Da gan va noi day tu dong toan bo Gameplay cho Theme 3 (Rap Chieu Phim):\n\n" +
            $"- 3 Food Prefab: Popcorn, Hotdog, Cola ({FoodPrefabDir})\n" +
            $"- 2 Customer Prefab: Khach_Cinema_Snack, Khach_Cinema_Lounge ({CinemaAiPrefabDir})\n" +
            $"- 4 May che bien + {lobbyTables.Count + loungeTables.Count} Ban an + 5 Quay/Phong\n" +
            $"- Da gan NavMeshObstacle (Carve) truc tiep len tung ban/may/quay + NavMeshModifier chuan\n" +
            $"- ProgressionManager (themeIndex = 3), TableManager, Player grounding & NavMesh ({navMeshLocation})!\n\n" +
            $"Bam Ctrl+S roi bam Play de test ngay!",
            "OK"
        );
    }

    [MenuItem("HappyBurger/Theme 3 (Cinema)/Fix Player Ground & Rebake NavMesh", false, 62)]
    public static void FixPlayerGroundAndRebakeNavMeshOnly()
    {
        GameObject mapRoot = GameObject.Find(MapRootName);
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player != null)
        {
            GroundPlayerToFloor(player, overrideXZ: false, targetX: 0f, targetZ: 0f);
        }

        string navMeshLocation = EnsureAndRebakeNavMesh(mapRoot);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorUtility.DisplayDialog(
            "Fixed Player Ground & NavMesh (Theme 3)",
            $"Da canh day CapsuleCollider & chan Player sat san (Y = 0) + Rebake NavMesh!\n\nNavMeshSurface nam tren:\n{navMeshLocation}",
            "OK"
        );
    }

    // =========================================================================
    // PLAYER GROUNDING & NAVMESH MODIFIERS
    // =========================================================================
    private static void GroundPlayerToFloor(GameObject player, bool overrideXZ, float targetX, float targetZ)
    {
        if (player == null) return;

        float minWorldY = float.MaxValue;
        Renderer[] renderers = player.GetComponentsInChildren<Renderer>(true);
        foreach (Renderer r in renderers)
        {
            if (r == null || !r.enabled || r is ParticleSystemRenderer) continue;
            if (r.bounds.min.y < minWorldY) minWorldY = r.bounds.min.y;
        }

        float localFeetY = minWorldY < float.MaxValue ? (minWorldY - player.transform.position.y) : -1.0f;

        CapsuleCollider capsule = player.GetComponent<CapsuleCollider>();
        if (capsule != null)
        {
            Undo.RecordObject(capsule, "Align Player CapsuleCollider Bottom");
            float safeScaleY = Mathf.Max(0.01f, Mathf.Abs(player.transform.lossyScale.y));
            float localFeetInColliderSpace = localFeetY / safeScaleY;
            capsule.center = new Vector3(capsule.center.x, localFeetInColliderSpace + capsule.height * 0.5f, capsule.center.z);
        }

        Rigidbody rb = player.GetComponent<Rigidbody>();
        if (rb != null)
        {
            Undo.RecordObject(rb, "Fix Player Rigidbody Gravity");
            rb.useGravity = true;
            rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
        }

        Undo.RecordObject(player.transform, "Ground Player to Cinema Floor");
        float px = overrideXZ ? targetX : player.transform.position.x;
        float pz = overrideXZ ? targetZ : player.transform.position.z;
        player.transform.position = new Vector3(px, -localFeetY + 0.02f, pz);
    }

    private static string EnsureAndRebakeNavMesh(GameObject mapRoot)
    {
        ApplyTheme3NavMeshModifiers(mapRoot);

        NavMeshSurface[] surfaces = UnityEngine.Object.FindObjectsByType<NavMeshSurface>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        if (surfaces == null || surfaces.Length == 0)
        {
            Transform lobbyBase = mapRoot != null ? mapRoot.transform.Find("01_Cinema_Architecture_And_Floors/Lobby_Walkable_ColliderBase") : null;
            if (lobbyBase != null)
            {
                NavMeshSurface surf = Undo.AddComponent<NavMeshSurface>(lobbyBase.gameObject);
                surf.collectObjects = CollectObjects.All;
                surf.BuildNavMesh();
                return GetHierarchyPath(lobbyBase);
            }
            return "(Khong tim thay NavMeshSurface)";
        }

        List<string> paths = new List<string>();
        foreach (NavMeshSurface s in surfaces)
        {
            if (s == null) continue;
            if (!s.gameObject.activeInHierarchy)
            {
                Undo.RecordObject(s.gameObject, "Enable NavMeshSurface");
                s.gameObject.SetActive(true);
            }
            s.collectObjects = CollectObjects.All;
            s.BuildNavMesh();
            paths.Add(GetHierarchyPath(s.transform));
        }
        return string.Join(", ", paths);
    }

    private static void ApplyTheme3NavMeshModifiers(GameObject mapRoot)
    {
        if (mapRoot == null) return;

        // 1. Ignore From Build cho ban ghe, may, quay, tham do & props trang tri -> NavMesh phu kin duoi ghe den SeatPoint
        Transform stationsRoot = mapRoot.transform.Find("04_Theme3_Stations_And_Tables");
        if (stationsRoot != null)
        {
            SetNavMeshIgnore(stationsRoot.gameObject, true);
            for (int g = 0; g < stationsRoot.childCount; g++)
            {
                Transform group = stationsRoot.GetChild(g);
                for (int i = 0; i < group.childCount; i++)
                {
                    SetNavMeshIgnore(group.GetChild(i).gameObject, true);
                }
            }
        }

        Transform propsRoot = mapRoot.transform.Find("02_Cinema_Props_Carpet_And_Posters");
        if (propsRoot != null) SetNavMeshIgnore(propsRoot.gameObject, true);

        // 2. Chan Not Walkable cho Tuong rap, Long duong pho dem & Cay canh
        Transform walls = mapRoot.transform.Find("01_Cinema_Architecture_And_Floors/Cinema_Walls");
        if (walls != null) SetNavMeshNotWalkable(walls.gameObject);

        Transform road = mapRoot.transform.Find("03_Night_Street_And_Plaza/Road_NotWalkable");
        if (road != null) SetNavMeshNotWalkable(road.gameObject);

        Transform foliage = mapRoot.transform.Find("03_Night_Street_And_Plaza/Street_Foliage");
        if (foliage != null) SetNavMeshNotWalkable(foliage.gameObject);
    }

    private static void SetNavMeshIgnore(GameObject go, bool ignoreFromBuild)
    {
        NavMeshModifier mod = GetOrAdd<NavMeshModifier>(go);
        Undo.RecordObject(mod, "Set NavMeshModifier Ignore");
        mod.ignoreFromBuild = ignoreFromBuild;
        mod.overrideArea = false;
        mod.applyToChildren = true;
    }

    private static void SetNavMeshNotWalkable(GameObject go)
    {
        NavMeshModifier mod = GetOrAdd<NavMeshModifier>(go);
        Undo.RecordObject(mod, "Set NavMeshModifier NotWalkable");
        mod.ignoreFromBuild = false;
        mod.overrideArea = true;
        mod.area = 1;
        mod.applyToChildren = true;
    }

    // =========================================================================
    // PREFAB GENERATORS
    // =========================================================================
    private static GameObject EnsureFoodPrefab(string name, string fbxPath, FoodType type, float stackHeight, float baseYOffset)
    {
        EnsureFolder(FoodPrefabDir);
        string prefabPath = $"{FoodPrefabDir}/{name}.prefab";
        GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
        if (existing != null)
        {
            FoodItem fi = existing.GetComponent<FoodItem>();
            if (fi != null)
            {
                fi.foodType = type;
                fi.stackHeightOverride = stackHeight;
                fi.baseYOffsetOverride = baseYOffset;
                EditorUtility.SetDirty(existing);
            }
            return existing;
        }

        GameObject fbx = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
        if (fbx == null)
        {
            Debug.LogWarning($"[Theme3GameplayAutoSetup] Khong tim thay FBX do an: {fbxPath}");
            return null;
        }

        GameObject temp = (GameObject)PrefabUtility.InstantiatePrefab(fbx);
        temp.name = name;
        FoodItem foodItem = temp.AddComponent<FoodItem>();
        foodItem.foodType = type;
        foodItem.stackHeightOverride = stackHeight;
        foodItem.baseYOffsetOverride = baseYOffset;

        GameObject saved = PrefabUtility.SaveAsPrefabAsset(temp, prefabPath);
        UnityEngine.Object.DestroyImmediate(temp);
        return saved;
    }

    private static GameObject EnsureCinemaCustomerPrefab(string name, GameObject baseCustomerPrefab, FoodType primary, FoodType[] possible)
    {
        if (baseCustomerPrefab == null) return null;
        EnsureFolder(CinemaAiPrefabDir);
        string prefabPath = $"{CinemaAiPrefabDir}/{name}.prefab";

        GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
        if (existing != null)
        {
            CustomerAI ai = existing.GetComponent<CustomerAI>();
            if (ai != null)
            {
                ai.useCustomFoodType = true;
                ai.primaryFoodType = primary;
                ai.possibleFoodTypes = possible;
                ai.foodVisuals = BuildTheme3FoodVisuals(possible);
                EditorUtility.SetDirty(existing);
            }
            return existing;
        }

        GameObject temp = (GameObject)PrefabUtility.InstantiatePrefab(baseCustomerPrefab);
        temp.name = name;
        CustomerAI custAi = temp.GetComponent<CustomerAI>();
        if (custAi != null)
        {
            custAi.useCustomFoodType = true;
            custAi.primaryFoodType = primary;
            custAi.possibleFoodTypes = possible;
            custAi.foodVisuals = BuildTheme3FoodVisuals(possible);
        }

        GameObject saved = PrefabUtility.SaveAsPrefabAsset(temp, prefabPath);
        UnityEngine.Object.DestroyImmediate(temp);
        return saved;
    }

    private static FoodVisualEntry[] BuildTheme3FoodVisuals(FoodType[] types)
    {
        if (types == null || types.Length == 0) return Array.Empty<FoodVisualEntry>();
        FoodVisualEntry[] entries = new FoodVisualEntry[types.Length];
        for (int i = 0; i < types.Length; i++)
        {
            FoodType ft = types[i];
            Sprite icon = null;
            Color color = Color.white;
            switch (ft)
            {
                case FoodType.Popcorn:
                    icon = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/popcorn.png");
                    color = new Color(1.00f, 0.92f, 0.56f, 1f);
                    break;
                case FoodType.Hotdog:
                    icon = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/hotdog.png");
                    color = new Color(1.00f, 0.72f, 0.58f, 1f);
                    break;
                case FoodType.Cola:
                    icon = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/cola.png");
                    color = new Color(0.72f, 0.88f, 1.00f, 1f);
                    break;
            }
            entries[i] = new FoodVisualEntry { foodType = ft, icon = icon, bubbleColor = color };
        }
        return entries;
    }

    // =========================================================================
    // STATION & TABLE WIRING
    // =========================================================================
    private static BuildingUpgrade SetupMachine(
        Transform group, string objName, string nodeId, string displayName,
        GameObject foodPrefab, FoodType foodType, int[] costs, Vector3 pickupLocalOffset)
    {
        if (group == null) return null;
        Transform t = group.Find(objName);
        if (t == null) return null;

        GameObject go = t.gameObject;

        // Xoa MachineStation cu tren object cha (neu co) va dat xuong PickupZone de Bot di dung toi vi tri lay do phia truoc may
        MachineStation parentStation = go.GetComponent<MachineStation>();
        if (parentStation != null)
        {
            Undo.DestroyObjectImmediate(parentStation);
        }

        BoxCollider upgradeCol = GetOrAdd<BoxCollider>(go);
        upgradeCol.isTrigger = true;
        upgradeCol.center = new Vector3(0f, 1.0f, 0f);
        upgradeCol.size = new Vector3(3.2f, 2.0f, 3.2f);

        GameObject pickupGo = EnsureChild(t, "PickupZone", pickupLocalOffset);
        BoxCollider pickupCol = GetOrAdd<BoxCollider>(pickupGo);
        pickupCol.isTrigger = true;
        pickupCol.center = new Vector3(0f, 0.8f, 0f);
        pickupCol.size = new Vector3(2.4f, 1.8f, 2.2f);

        MachineStation station = GetOrAdd<MachineStation>(pickupGo);
        station.burgerPrefab = foodPrefab;
        station.foodType = foodType;

        InteractableZone zone = GetOrAdd<InteractableZone>(pickupGo);
        zone.requiredTime = 0.6f;
        zone.isInstant = false;

        while (zone.OnInteract.GetPersistentEventCount() > 0)
        {
            UnityEventTools.RemovePersistentListener(zone.OnInteract, 0);
        }
        UnityEventTools.AddPersistentListener(zone.OnInteract, station.GiveFoodToPlayer);
        pickupGo.SetActive(false);

        GameObject[] levelModels = CollectLevelModels(t);
        AttachAutoSizedDirectNavObstacle(go, levelModels.Length > 0 ? levelModels[0] : null, 0.10f, new Vector3(1.4f, 1.4f, 1.1f));

        BuildingUpgrade bu = GetOrAdd<BuildingUpgrade>(go);
        bu.nodeId = nodeId;
        bu.displayName = displayName;
        bu.startUnbuilt = true;
        bu.currentLevel = 0;
        bu.upgradeCosts = costs;
        bu.levelModels = levelModels;
        bu.targetMachineZone = zone;
        bu.machineCooldownPerLevel = new[] { 0.85f, 0.55f, 0.30f };
        bu.objectsToEnableWhenBuilt = new[] { pickupGo };
        bu.autoCreateFloorPad = true;
        bu.padLocalOffset = new Vector3(0f, 0.06f, pickupLocalOffset.z * 0.6f);

        EditorUtility.SetDirty(go);
        return bu;
    }

    private static DiningTable SetupDiningTable(
        Transform group, string objName, string nodeId, string displayName,
        FoodType acceptedFood, FoodType[] additionalFoods,
        int[] costs, int[] moneyPerLevel,
        Vector3[] seatOffsets, Vector3 foodOffset, Vector3 moneyOffset, Vector3 triggerSize,
        Vector3 obstacleCenter, Vector3 obstacleSize,
        GameObject moneyPrefab, GameObject trashPrefab)
    {
        if (group == null) return null;
        Transform t = group.Find(objName);
        if (t == null) return null;

        GameObject go = t.gameObject;
        BoxCollider col = GetOrAdd<BoxCollider>(go);
        col.isTrigger = true;
        col.center = new Vector3(0f, 1.0f, 0f);
        col.size = triggerSize;

        GameObject foodPt = EnsureChild(t, "FoodPlacementPoint", foodOffset);
        GameObject moneyPt = EnsureChild(t, "MoneyDropPoint", moneyOffset);
        AttachDirectNavObstacle(go, obstacleCenter, obstacleSize);

        Transform[] seats = new Transform[seatOffsets.Length];
        for (int i = 0; i < seatOffsets.Length; i++)
        {
            seats[i] = EnsureChild(t, $"SeatPoint_{i + 1}", seatOffsets[i]).transform;
        }

        DiningTable dt = GetOrAdd<DiningTable>(go);
        dt.acceptedFood = acceptedFood;
        dt.additionalAcceptedFoods = additionalFoods;
        dt.isBuilt = false;
        dt.foodPlacementPoint = foodPt.transform;
        dt.moneyDropPoint = moneyPt.transform;
        dt.seatPoints = seats;
        dt.moneyPrefab = moneyPrefab;
        dt.trashPrefab = trashPrefab;
        dt.moneyPerBurger = moneyPerLevel.Length > 0 ? moneyPerLevel[0] : 16;

        BuildingUpgrade bu = GetOrAdd<BuildingUpgrade>(go);
        bu.nodeId = nodeId;
        bu.displayName = displayName;
        bu.startUnbuilt = true;
        bu.currentLevel = 0;
        bu.upgradeCosts = costs;
        bu.tableMoneyPerLevel = moneyPerLevel;
        bu.levelModels = CollectLevelModels(t);
        bu.targetTable = dt;
        bu.objectsToEnableWhenBuilt = Array.Empty<GameObject>();
        bu.autoCreateFloorPad = true;
        bu.padLocalOffset = new Vector3(0f, 0.06f, 0f);

        EditorUtility.SetDirty(go);
        return dt;
    }

    private static CheckoutQueue SetupCheckoutCounter(
        Transform group, string objName, string nodeId, string displayName, int cost,
        Transform spawnerTransform, GameObject customerPrefab)
    {
        GameObject wrapper = EnsureSingleStationWrapper(group, objName, out GameObject visualModel);
        if (wrapper == null) return null;

        BoxCollider col = GetOrAdd<BoxCollider>(wrapper);
        col.isTrigger = true;
        col.center = new Vector3(0f, 1.0f, 0f);
        col.size = new Vector3(3.6f, 2.0f, 3.6f);

        CheckoutQueue queue = GetOrAdd<CheckoutQueue>(wrapper);
        queue.isDefaultQueue = true;
        queue.startPoint = EnsureChild(wrapper.transform, "QueueStartPoint", new Vector3(0f, 0f, -2.0f)).transform;
        queue.queueDirection = new Vector3(0f, 0f, -1f);
        queue.spacing = 1.25f;
        queue.maxQueue = 6;

        AttachAutoSizedDirectNavObstacle(visualModel, visualModel, 0.10f, new Vector3(2.2f, 1.4f, 1.1f));

        List<GameObject> toEnable = new List<GameObject>();
        if (spawnerTransform != null && customerPrefab != null)
        {
            CustomerSpawner spawner = GetOrAdd<CustomerSpawner>(spawnerTransform.gameObject);
            spawner.customerPrefab = customerPrefab;
            spawner.targetQueue = queue;
            spawner.exitPoint = spawnerTransform;
            spawner.spawnInterval = 3.2f;
            spawnerTransform.gameObject.SetActive(false);
            toEnable.Add(spawnerTransform.gameObject);
        }

        BuildingUpgrade bu = GetOrAdd<BuildingUpgrade>(wrapper);
        bu.nodeId = nodeId;
        bu.displayName = displayName;
        bu.startUnbuilt = true;
        bu.currentLevel = 0;
        bu.upgradeCosts = new[] { cost };
        bu.levelModels = new[] { visualModel };
        bu.objectsToEnableWhenBuilt = toEnable.ToArray();
        bu.autoCreateFloorPad = true;
        bu.padLocalOffset = new Vector3(0f, 0.06f, 0f);

        EditorUtility.SetDirty(wrapper);
        return queue;
    }

    private static void SetupTakeAwayCounter(
        Transform group, string objName, string nodeId, string displayName, int cost,
        Transform spawnPoint, GameObject takeAwayCustomerPrefab, GameObject moneyPrefab)
    {
        GameObject wrapper = EnsureSingleStationWrapper(group, objName, out GameObject visualModel);
        if (wrapper == null) return;

        BoxCollider buildCol = GetOrAdd<BoxCollider>(wrapper);
        buildCol.isTrigger = true;
        buildCol.center = new Vector3(0f, 1.0f, 0f);
        buildCol.size = new Vector3(3.8f, 2.0f, 3.8f);

        GameObject zoneGo = EnsureChild(wrapper.transform, "TakeAwayZone", new Vector3(0f, 0f, 1.5f));
        BoxCollider zoneCol = GetOrAdd<BoxCollider>(zoneGo);
        zoneCol.isTrigger = true;
        zoneCol.center = new Vector3(0f, 1.0f, 0f);
        zoneCol.size = new Vector3(3.4f, 2.0f, 2.2f);

        TakeAwayStation ta = GetOrAdd<TakeAwayStation>(zoneGo);
        ta.isUnlocked = true;
        ta.orderMode = TakeAwayStation.AllowedOrderMode.Both;
        ta.primaryFoodType = FoodType.Popcorn;
        ta.secondaryFoodType = FoodType.Hotdog;
        ta.burgerTrayPoint = EnsureChild(wrapper.transform, "PopcornTrayPoint", new Vector3(-0.7f, 1.05f, 0f)).transform;
        ta.coffeeTrayPoint = EnsureChild(wrapper.transform, "HotdogTrayPoint", new Vector3(0.7f, 1.05f, 0f)).transform;
        ta.queueStartPoint = EnsureChild(wrapper.transform, "TAQueueStartPoint", new Vector3(0f, 0f, -2.0f)).transform;
        ta.moneyDropPoint = EnsureChild(wrapper.transform, "TAMoneyDropPoint", new Vector3(2.1f, 0.05f, 0.4f)).transform;
        ta.customerSpawnPoint = spawnPoint != null ? spawnPoint : ta.queueStartPoint;
        ta.customerPrefab = takeAwayCustomerPrefab;
        ta.moneyPrefab = moneyPrefab;
        ta.queueDirection = new Vector3(0f, 0f, -1f);
        ta.queueSpacing = 1.25f;
        ta.maxQueue = 5;
        zoneGo.SetActive(false);

        AttachAutoSizedDirectNavObstacle(visualModel, visualModel, 0.10f, new Vector3(2.4f, 1.5f, 1.1f));

        BuildingUpgrade bu = GetOrAdd<BuildingUpgrade>(wrapper);
        bu.nodeId = nodeId;
        bu.displayName = displayName;
        bu.startUnbuilt = true;
        bu.currentLevel = 0;
        bu.upgradeCosts = new[] { cost };
        bu.levelModels = new[] { visualModel };
        bu.objectsToEnableWhenBuilt = new[] { zoneGo };
        bu.autoCreateFloorPad = true;
        bu.padLocalOffset = new Vector3(0f, 0.06f, 0f);

        EditorUtility.SetDirty(wrapper);
    }

    private static void SetupPassiveIncomeCounter(
        Transform group, string objName, string nodeId, string displayName, int cost, GameObject moneyPrefab)
    {
        GameObject wrapper = EnsureSingleStationWrapper(group, objName, out GameObject visualModel);
        if (wrapper == null) return;

        BoxCollider buildCol = GetOrAdd<BoxCollider>(wrapper);
        buildCol.isTrigger = true;
        buildCol.center = new Vector3(0f, 1.0f, 0f);
        buildCol.size = new Vector3(3.6f, 2.0f, 3.6f);

        GameObject incomeGo = EnsureChild(wrapper.transform, "ArcadeIncomeZone", Vector3.zero);
        PassiveIncomeZone zone = GetOrAdd<PassiveIncomeZone>(incomeGo);
        zone.moneyPrefab = moneyPrefab;
        zone.moneyDropPoint = EnsureChild(wrapper.transform, "ArcadeMoneyDropPoint", new Vector3(0f, 0.05f, 2.2f)).transform;
        zone.generateInterval = 3.2f;
        zone.maxMoneyCount = 12;
        zone.moneyValuePerStack = 30;
        incomeGo.SetActive(false);

        AttachAutoSizedDirectNavObstacle(visualModel, visualModel, 0.10f, new Vector3(2.2f, 1.6f, 1.2f));

        BuildingUpgrade bu = GetOrAdd<BuildingUpgrade>(wrapper);
        bu.nodeId = nodeId;
        bu.displayName = displayName;
        bu.startUnbuilt = true;
        bu.currentLevel = 0;
        bu.upgradeCosts = new[] { cost };
        bu.levelModels = new[] { visualModel };
        bu.objectsToEnableWhenBuilt = new[] { incomeGo };
        bu.autoCreateFloorPad = true;
        bu.padLocalOffset = new Vector3(0f, 0.06f, 0f);

        EditorUtility.SetDirty(wrapper);
    }

    private static void SetupUpgradeRoom(Transform group, string objName, string nodeId, string displayName, int cost)
    {
        GameObject wrapper = EnsureSingleStationWrapper(group, objName, out GameObject visualModel);
        if (wrapper == null) return;

        BoxCollider buildCol = GetOrAdd<BoxCollider>(wrapper);
        buildCol.isTrigger = true;
        buildCol.center = new Vector3(0f, 1.0f, 0f);
        buildCol.size = new Vector3(3.6f, 2.0f, 3.6f);

        AttachAutoSizedDirectNavObstacle(visualModel, visualModel, 0.10f, new Vector3(2.2f, 1.8f, 1.5f));

        List<GameObject> toEnable = new List<GameObject>();
        PlayerUpgradeManager pum = UnityEngine.Object.FindFirstObjectByType<PlayerUpgradeManager>(FindObjectsInactive.Include);
        if (pum != null)
        {
            Undo.RecordObject(pum.transform, "Move Upgrade Trigger to Cinema Phong_Upgrade");
            pum.transform.position = wrapper.transform.position + new Vector3(-2.1f, 0.5f, 0f);
            pum.gameObject.SetActive(false);
            toEnable.Add(pum.gameObject);
        }

        BuildingUpgrade bu = GetOrAdd<BuildingUpgrade>(wrapper);
        bu.nodeId = nodeId;
        bu.displayName = displayName;
        bu.startUnbuilt = true;
        bu.currentLevel = 0;
        bu.upgradeCosts = new[] { cost };
        bu.levelModels = new[] { visualModel };
        bu.objectsToEnableWhenBuilt = toEnable.ToArray();
        bu.autoCreateFloorPad = true;
        bu.padLocalOffset = new Vector3(0f, 0.06f, 0f);

        EditorUtility.SetDirty(wrapper);
    }

    private static void SetupHRRoom(Transform group, string objName, string nodeId, string displayName, int cost, GameObject staffPrefab)
    {
        GameObject wrapper = EnsureSingleStationWrapper(group, objName, out GameObject visualModel);
        if (wrapper == null) return;

        BoxCollider buildCol = GetOrAdd<BoxCollider>(wrapper);
        buildCol.isTrigger = true;
        buildCol.center = new Vector3(0f, 1.0f, 0f);
        buildCol.size = new Vector3(3.6f, 2.0f, 3.6f);

        AttachAutoSizedDirectNavObstacle(visualModel, visualModel, 0.10f, new Vector3(2.2f, 1.8f, 1.5f));

        List<GameObject> toEnable = new List<GameObject>();
        HRManager hr = UnityEngine.Object.FindFirstObjectByType<HRManager>(FindObjectsInactive.Include);
        if (hr != null)
        {
            Undo.RecordObject(hr.transform, "Move HR Trigger to Cinema Phong_HR");
            Undo.RecordObject(hr, "Configure HRManager for Theme 3");
            hr.transform.position = wrapper.transform.position + new Vector3(-2.1f, 0.5f, 0f);
            if (staffPrefab != null) hr.staffPrefab = staffPrefab;
            // Phong_HR xoay 270 do -> dat world position phia truoc mat phong (phia Tay, cung phia voi HRTriggerZone)
            GameObject staffSpawnGo = EnsureChild(wrapper.transform, "StaffSpawnPoint", Vector3.zero);
            staffSpawnGo.transform.position = wrapper.transform.position + new Vector3(-2.6f, 0f, -1.6f);
            GameObject staffRestGo = EnsureChild(wrapper.transform, "StaffRestPoint", Vector3.zero);
            staffRestGo.transform.position = wrapper.transform.position + new Vector3(-2.8f, 0f, -3.2f);
            hr.staffSpawnPoint = staffSpawnGo.transform;
            hr.staffRestPoint = staffRestGo.transform;
            hr.driveThruCounter = null;
            hr.gameObject.SetActive(false);
            toEnable.Add(hr.gameObject);
        }

        BuildingUpgrade bu = GetOrAdd<BuildingUpgrade>(wrapper);
        bu.nodeId = nodeId;
        bu.displayName = displayName;
        bu.startUnbuilt = true;
        bu.currentLevel = 0;
        bu.upgradeCosts = new[] { cost };
        bu.levelModels = new[] { visualModel };
        bu.objectsToEnableWhenBuilt = toEnable.ToArray();
        bu.autoCreateFloorPad = true;
        bu.padLocalOffset = new Vector3(0f, 0.06f, 0f);

        EditorUtility.SetDirty(wrapper);
    }

    // =========================================================================
    // UTILITIES
    // =========================================================================
    private static void CleanupLegacyTheme1Gameplay(UnityEngine.SceneManagement.Scene activeScene)
    {
        string[] legacyToDisable = { "SpawnBurger", "Cafe_TakeAway_System" };
        foreach (GameObject rootGo in activeScene.GetRootGameObjects())
        {
            if (rootGo == null) continue;
            for (int i = 0; i < legacyToDisable.Length; i++)
            {
                if (rootGo.name.Equals(legacyToDisable[i], StringComparison.OrdinalIgnoreCase) && rootGo.activeSelf)
                {
                    Undo.RecordObject(rootGo, $"Disable Legacy Theme 1 {rootGo.name}");
                    rootGo.SetActive(false);
                }
            }
        }
    }

    private static void AttachDirectNavObstacle(GameObject target, Vector3 localCenter, Vector3 size)
    {
        if (target == null) return;
        NavMeshObstacle obs = GetOrAdd<NavMeshObstacle>(target);
        Undo.RecordObject(obs, "Configure Direct NavMeshObstacle");
        obs.shape = NavMeshObstacleShape.Box;
        obs.center = localCenter;
        obs.size = size;
        obs.carving = true;
        obs.carveOnlyStationary = true;
        obs.carvingMoveThreshold = 0.1f;
        obs.carvingTimeToStationary = 0.25f;
        obs.enabled = true;
    }

    private static void AttachAutoSizedDirectNavObstacle(GameObject target, GameObject visualModel, float shrinkMargin, Vector3 fallbackSize)
    {
        if (target == null) return;
        Vector3 size = fallbackSize;
        Vector3 localCenter = new Vector3(0f, fallbackSize.y * 0.5f, 0f);

        if (visualModel != null)
        {
            bool wasActive = visualModel.activeSelf;
            visualModel.SetActive(true);
            MeshRenderer[] mrs = visualModel.GetComponentsInChildren<MeshRenderer>(true);
            if (mrs.Length > 0)
            {
                Bounds b = mrs[0].bounds;
                for (int i = 1; i < mrs.Length; i++) b.Encapsulate(mrs[i].bounds);

                Vector3 localExtents = target.transform.InverseTransformVector(b.extents);
                float sx = Mathf.Clamp(Mathf.Abs(localExtents.x) * 2f - shrinkMargin, 0.7f, 2.8f);
                float sy = Mathf.Clamp(Mathf.Abs(localExtents.y) * 2f, 1.0f, 2.2f);
                float sz = Mathf.Clamp(Mathf.Abs(localExtents.z) * 2f - shrinkMargin, 0.7f, 2.0f);
                size = new Vector3(sx, sy, sz);

                Vector3 cLocal = target.transform.InverseTransformPoint(b.center);
                localCenter = new Vector3(cLocal.x, sy * 0.5f, cLocal.z);
            }
            visualModel.SetActive(wasActive);
        }

        AttachDirectNavObstacle(target, localCenter, size);
    }

    private static GameObject EnsureSingleStationWrapper(Transform group, string stationName, out GameObject visualModel)
    {
        visualModel = null;
        if (group == null) return null;

        Transform existing = group.Find(stationName);
        if (existing == null) return null;

        Transform existingVisual = existing.Find("Visual_LV1");
        if (existingVisual != null)
        {
            visualModel = existingVisual.gameObject;
            return existing.gameObject;
        }

        GameObject wrapper = new GameObject(stationName);
        Undo.RegisterCreatedObjectUndo(wrapper, "Wrap Theme 3 Station");
        wrapper.transform.SetParent(group, false);
        wrapper.transform.position = existing.position;
        wrapper.transform.rotation = existing.rotation;
        wrapper.transform.localScale = Vector3.one;

        existing.name = "Visual_LV1";
        existing.SetParent(wrapper.transform, true);
        visualModel = existing.gameObject;
        return wrapper;
    }

    private static GameObject[] CollectLevelModels(Transform container)
    {
        List<GameObject> models = new List<GameObject>();
        for (int lv = 1; lv <= 3; lv++)
        {
            Transform ch = container.Find($"LV{lv}");
            if (ch != null) models.Add(ch.gameObject);
        }
        return models.ToArray();
    }

    private static GameObject EnsureChild(Transform parent, string childName, Vector3 localPos)
    {
        Transform ch = parent.Find(childName);
        if (ch == null)
        {
            GameObject go = new GameObject(childName);
            Undo.RegisterCreatedObjectUndo(go, $"Create {childName}");
            go.transform.SetParent(parent, false);
            ch = go.transform;
        }
        ch.localPosition = localPos;
        ch.localRotation = Quaternion.identity;
        return ch.gameObject;
    }

    private static T GetOrAdd<T>(GameObject go) where T : Component
    {
        T comp = go.GetComponent<T>();
        if (comp == null) comp = Undo.AddComponent<T>(go);
        return comp;
    }

    private static void AppendObjectToEnable(BuildingUpgrade bu, GameObject obj)
    {
        if (bu == null || obj == null) return;
        List<GameObject> list = bu.objectsToEnableWhenBuilt != null
            ? new List<GameObject>(bu.objectsToEnableWhenBuilt)
            : new List<GameObject>();
        if (!list.Contains(obj))
        {
            list.Add(obj);
            bu.objectsToEnableWhenBuilt = list.ToArray();
        }
    }

    private static string GetHierarchyPath(Transform t)
    {
        string path = t.name;
        while (t.parent != null)
        {
            t = t.parent;
            path = t.name + "/" + path;
        }
        return path;
    }

    private static void EnsureFolder(string folderPath)
    {
        if (AssetDatabase.IsValidFolder(folderPath)) return;
        string[] parts = folderPath.Split('/');
        string current = parts[0];
        for (int i = 1; i < parts.Length; i++)
        {
            string next = current + "/" + parts[i];
            if (!AssetDatabase.IsValidFolder(next))
            {
                AssetDatabase.CreateFolder(current, parts[i]);
            }
            current = next;
        }
    }
}
#endif
