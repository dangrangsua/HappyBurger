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
/// Cong cu Auto-Wire toan bo Gameplay cho Theme 2 (Bai Bien) trong 1 click:
/// Menu: HappyBurger -> Theme 2 (Beach) -> Setup Theme 2 Gameplay (Auto-Wire)
/// - Tao 3 Food Prefab (BBQ, IceCream, Mocktail) tu Theme 2/v3/*.fbx + gan FoodItem
/// - Tao 2 Beach Customer Prefab Variant (Khach_Beach_BBQ, Khach_Beach_Bar) tu Khach.prefab
/// - Gan MachineStation + InteractableZone + BuildingUpgrade cho 4 may (May_BBQ_1/2, May_Kem, May_Mocktail)
/// - Gan DiningTable + SeatPoints/FoodPoint/MoneyPoint + BuildingUpgrade cho 17 ban (3 Sunbed, 4 Ban_2, 3 Ban_Tiec, 7 Ban_Bar)
/// - Gan CheckoutQueue, TakeAwayStation, PassiveIncomeZone, HRManager, PlayerUpgradeManager + BuildingUpgrade cho 5 quay/phong
/// - Noi TableManager, CustomerSpawners, ProgressionManager (themeIndex = 2), ThemeManager & rebake NavMesh
/// </summary>
public static class Theme2GameplayAutoSetup
{
    private const string MapRootName = "--- THEME2_BEACH_MAP ---";
    private const string Theme2ScenePath = "Assets/Scenes/Theme 2.unity";
    private const string Theme2V3Dir = "Assets/Prefabs/Theme 2/v3";
    private const string FoodPrefabDir = "Assets/Prefabs/Theme 2/Food";
    private const string BeachAiPrefabDir = "Assets/Prefabs/Theme 2/AI";

    [MenuItem("HappyBurger/Theme 2 (Beach)/Setup Theme 2 Gameplay (Auto-Wire)", false, 51)]
    public static void SetupTheme2Gameplay()
    {
        var activeScene = EditorSceneManager.GetActiveScene();
        if (!string.Equals(activeScene.name, "Theme 2", StringComparison.OrdinalIgnoreCase))
        {
            bool openTheme2 = EditorUtility.DisplayDialog(
                "Canh bao nham Scene!",
                $"Ban dang mo Scene '{activeScene.name}', khong phai 'Theme 2'.\n\nMo '{Theme2ScenePath}' va chay Setup Gameplay?",
                "Mo Theme 2 & Setup",
                "Huy"
            );
            if (!openTheme2) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            activeScene = EditorSceneManager.OpenScene(Theme2ScenePath, OpenSceneMode.Single);
        }

        GameObject mapRoot = GameObject.Find(MapRootName);
        if (mapRoot == null)
        {
            EditorUtility.DisplayDialog("Thieu Map Theme 2", $"Khong tim thay '{MapRootName}'. Hay chay 'Build Beach Map' truoc roi bam lai!", "OK");
            return;
        }

        Transform stationsRoot = mapRoot.transform.Find("04_Theme2_Stations_And_Tables");
        Transform spawnsRoot = mapRoot.transform.Find("05_Customer_Spawn_Markers");
        if (stationsRoot == null)
        {
            EditorUtility.DisplayDialog("Thieu Stations", "Khong tim thay '04_Theme2_Stations_And_Tables' trong Map Theme 2.", "OK");
            return;
        }

        // 1. Tao / cap nhat 3 Prefab do an Theme 2 (BBQ, IceCream, Mocktail)
        GameObject bbqPrefab = EnsureFoodPrefab("BBQ", $"{Theme2V3Dir}/BBQ.fbx", FoodType.BBQ, 0.18f, 0.0f);
        GameObject iceCreamPrefab = EnsureFoodPrefab("IceCream", $"{Theme2V3Dir}/IceCream.fbx", FoodType.IceCream, 0.45f, 0.15f);
        GameObject mocktailPrefab = EnsureFoodPrefab("Mocktail", $"{Theme2V3Dir}/Mocktail.fbx", FoodType.Mocktail, 0.48f, 0.18f);

        // 2. Tao / cap nhat 2 Prefab Khach Bai Bien (BBQ/IceCream va BeachBar Mocktail)
        GameObject baseCustomer = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/AI/Khach.prefab");
        GameObject beachBbqCustomer = EnsureBeachCustomerPrefab("Khach_Beach_BBQ", baseCustomer, FoodType.BBQ, new[] { FoodType.BBQ, FoodType.IceCream });
        GameObject beachBarCustomer = EnsureBeachCustomerPrefab("Khach_Beach_Bar", baseCustomer, FoodType.Mocktail, new[] { FoodType.Mocktail });

        // 3. Tai cac Prefab dung chung tu Theme 1
        GameObject moneyPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Money 1.prefab");
        GameObject trashPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Trash.prefab");
        GameObject takeAwayCustomerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/AI/KhachTakeAway.prefab");
        GameObject staffPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/AI/BotStaff/character-male-e.prefab");

        // 4. Auto-wire 4 May che bien
        Transform machinesGroup = stationsRoot.Find("Machines");
        SetupMachine(machinesGroup, "May_BBQ_1", "may_bbq_1", "May nuong BBQ #1", bbqPrefab, FoodType.BBQ, new[] { 40, 140, 320 }, new Vector3(0f, 0f, -1.7f));
        SetupMachine(machinesGroup, "May_BBQ_2", "may_bbq_2", "May nuong BBQ #2", bbqPrefab, FoodType.BBQ, new[] { 320, 460, 720 }, new Vector3(0f, 0f, -1.7f));
        SetupMachine(machinesGroup, "May_Kem", "may_kem_1", "May lam Kem", iceCreamPrefab, FoodType.IceCream, new[] { 100, 260, 520 }, new Vector3(0f, 0f, 1.7f));
        BuildingUpgrade mocktailUpgrade = SetupMachine(machinesGroup, "May_Mocktail", "may_mocktail_1", "May pha Mocktail", mocktailPrefab, FoodType.Mocktail, new[] { 450, 620, 920 }, new Vector3(0f, 0f, -1.7f));

        // 5. Auto-wire 17 Ban an
        List<DiningTable> sandTables = new List<DiningTable>();
        List<DiningTable> barTables = new List<DiningTable>();

        Transform sunbedsGroup = stationsRoot.Find("Sunbeds_Lv1 (x3)");
        for (int i = 1; i <= 3; i++)
        {
            DiningTable dt = SetupDiningTable(
                sunbedsGroup, $"Sunbed_{i}", $"sunbed_{i}", $"Ghe Sunbed #{i}",
                FoodType.BBQ, new[] { FoodType.IceCream },
                new[] { 45, 110, 210 }, new[] { 15, 22, 30 },
                seatOffsets: new[] { new Vector3(0f, 0f, -0.95f) },
                foodOffset: new Vector3(0.65f, 0.55f, 0f),
                moneyOffset: new Vector3(-1.15f, 0.05f, 0f),
                triggerSize: new Vector3(2.8f, 2.0f, 3.0f),
                obstacleCenter: new Vector3(0f, 0.5f, 0.35f),
                obstacleSize: new Vector3(0.85f, 1.0f, 1.15f),
                moneyPrefab, trashPrefab
            );
            if (dt != null) sandTables.Add(dt);
        }

        Transform ban2Group = stationsRoot.Find("Ban_2_Umbrella (x4)");
        for (int i = 1; i <= 4; i++)
        {
            DiningTable dt = SetupDiningTable(
                ban2Group, $"Ban_2_{i}", $"ban_o_{i}", $"Ban O che nang #{i}",
                FoodType.BBQ, new[] { FoodType.IceCream },
                new[] { 90, 190, 340 }, new[] { 18, 26, 36 },
                seatOffsets: new[] { new Vector3(-1.05f, 0f, 0f), new Vector3(1.05f, 0f, 0f) },
                foodOffset: new Vector3(0f, 0.85f, 0f),
                moneyOffset: new Vector3(0f, 0.05f, -1.25f),
                triggerSize: new Vector3(3.4f, 2.0f, 3.0f),
                obstacleCenter: new Vector3(0f, 0.6f, 0f),
                obstacleSize: new Vector3(0.85f, 1.2f, 0.85f),
                moneyPrefab, trashPrefab
            );
            if (dt != null) sandTables.Add(dt);
        }

        Transform banTiecGroup = stationsRoot.Find("Ban_Tiec_Party (x3)");
        for (int i = 1; i <= 3; i++)
        {
            DiningTable dt = SetupDiningTable(
                banTiecGroup, $"Ban_Tiec_{i}", $"ban_tiec_{i}", $"Ban Tiec #{i}",
                FoodType.BBQ, new[] { FoodType.IceCream },
                new[] { 200, 420, 750 }, new[] { 24, 34, 48 },
                seatOffsets: new[]
                {
                    new Vector3(-1.05f, 0f, 1.05f),
                    new Vector3(1.05f, 0f, 1.05f),
                    new Vector3(-1.05f, 0f, -1.05f),
                    new Vector3(1.05f, 0f, -1.05f)
                },
                foodOffset: new Vector3(0f, 0.88f, 0f),
                moneyOffset: new Vector3(1.75f, 0.05f, 0f),
                triggerSize: new Vector3(4.2f, 2.0f, 3.6f),
                obstacleCenter: new Vector3(0f, 0.6f, 0f),
                obstacleSize: new Vector3(1.50f, 1.2f, 0.75f),
                moneyPrefab, trashPrefab
            );
            if (dt != null) sandTables.Add(dt);
        }

        Transform banBarGroup = stationsRoot.Find("Ban_Bar_Deck (x7)");
        for (int i = 1; i <= 7; i++)
        {
            DiningTable dt = SetupDiningTable(
                banBarGroup, $"Ban_Bar_{i}", $"ban_bar_{i}", $"Ban Bar #{i}",
                FoodType.Mocktail, Array.Empty<FoodType>(),
                new[] { 380, 650, 980 }, new[] { 28, 40, 56 },
                seatOffsets: new[] { new Vector3(-1.05f, 0f, 0f), new Vector3(1.05f, 0f, 0f) },
                foodOffset: new Vector3(0f, 1.05f, 0f),
                moneyOffset: new Vector3(0f, 0.05f, -1.25f),
                triggerSize: new Vector3(3.4f, 2.2f, 3.0f),
                obstacleCenter: new Vector3(0f, 0.65f, 0f),
                obstacleSize: new Vector3(0.80f, 1.3f, 0.80f),
                moneyPrefab, trashPrefab
            );
            if (dt != null) barTables.Add(dt);
        }

        // 6. Auto-wire 5 Quay & Phong chuc nang + CustomerSpawners
        Transform countersGroup = stationsRoot.Find("Counters_And_Rooms");
        Transform spawnBbq = spawnsRoot != null ? spawnsRoot.Find("Spawn_BBQ_Kem") : null;
        Transform spawnTakeAway = spawnsRoot != null ? spawnsRoot.Find("Spawn_TakeAway") : null;
        Transform spawnBeachBar = spawnsRoot != null ? spawnsRoot.Find("Spawn_BeachBar") : null;

        CheckoutQueue mainQueue = SetupCheckoutCounter(countersGroup, "Quay_Thanh_Toan", "quay_thanh_toan", "Quay Thanh Toan", 30, spawnBbq, beachBbqCustomer);
        SetupTakeAwayCounter(countersGroup, "Quay_TakeAway", "take_away", "Quay Take-Away", 350, spawnTakeAway, takeAwayCustomerPrefab, moneyPrefab);
        SetupPassiveIncomeCounter(countersGroup, "Quay_Van_Luot_Song", "van_luot_song", "Quay Van Luot Song", 800, moneyPrefab);
        SetupUpgradeRoom(countersGroup, "Phong_Upgrade", "phong_upgrade", "Phong Upgrade", 180);
        SetupHRRoom(countersGroup, "Phong_HR", "phong_hr", "Phong HR", 260, staffPrefab);

        // Secondary queue + Spawner cho Khu Beach Bar (bat khi May_Mocktail Lv1 duoc xay)
        if (spawnBeachBar != null && beachBarCustomer != null)
        {
            // Dat tai X = 22.5 thang cong Spawn_BeachBar (tranh hang rao Fence_Front_7 o X = 16.6)
            GameObject barQueueGo = EnsureChild(countersGroup, "BeachBar_CheckoutQueue", new Vector3(22.5f, 0.08f, -9.2f));
            CheckoutQueue barQueue = GetOrAdd<CheckoutQueue>(barQueueGo);
            barQueue.isDefaultQueue = false;
            barQueue.startPoint = EnsureChild(barQueueGo.transform, "StartPoint", new Vector3(0f, 0f, -1.2f)).transform;
            barQueue.queueDirection = new Vector3(0f, 0f, -1f);
            barQueue.spacing = 1.25f;
            barQueue.maxQueue = 5;

            CustomerSpawner barSpawner = GetOrAdd<CustomerSpawner>(spawnBeachBar.gameObject);
            barSpawner.customerPrefab = beachBarCustomer;
            barSpawner.targetQueue = barQueue;
            barSpawner.exitPoint = spawnBeachBar;
            barSpawner.spawnInterval = 4.2f;
            spawnBeachBar.gameObject.SetActive(false);

            if (mocktailUpgrade != null)
            {
                AppendObjectToEnable(mocktailUpgrade, spawnBeachBar.gameObject);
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
        Undo.RecordObject(tableManager, "Wire Theme 2 TableManager");
        tableManager.burgerTables = sandTables;
        tableManager.cafeTables = barTables;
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

                // Xoa sach cac Pad_* cu cua Theme 1 de khong bao gio trung nodeId (quay_thanh_toan, phong_upgrade, phong_hr, take_away...)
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

            Undo.RecordObject(pm, "Configure ProgressionManager for Theme 2");
            pm.themeIndex = 2;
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

        // 10. Canh chan Player + CapsuleCollider sat mat cat (Y = 0) & dat vi tri trong tren bai cat
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player != null)
        {
            GroundPlayerToSand(player, overrideXZ: true, targetX: -2.0f, targetZ: -6.5f);
        }

        // 11. Dam bao co NavMeshSurface, bat active & Rebake
        string navMeshLocation = EnsureAndRebakeNavMesh(mapRoot);

        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(activeScene);

        Debug.Log($"<color=#35CFE6>[Theme2GameplayAutoSetup]</color> Hoan tat! Da auto-wire 4 May, {sandTables.Count} Ban Cat, {barTables.Count} Ban Bar, 5 Quay/Phong, TableManager, ProgressionManager (Theme 2) & NavMesh ({navMeshLocation})!");
        EditorUtility.DisplayDialog(
            "Theme 2 Gameplay Auto-Setup Complete!",
            $"Da gan va noi day tu dong toan bo Gameplay cho Theme 2:\n\n" +
            $"- 3 Food Prefab: BBQ, IceCream, Mocktail ({FoodPrefabDir})\n" +
            $"- 2 Customer Prefab: Khach_Beach_BBQ, Khach_Beach_Bar ({BeachAiPrefabDir})\n" +
            $"- 4 May che bien (MachineStation + InteractableZone + BuildingUpgrade)\n" +
            $"- {sandTables.Count + barTables.Count} Ban an (DiningTable + SeatPoints + BuildingUpgrade)\n" +
            $"- 5 Quay/Phong (CheckoutQueue, TakeAway, PassiveIncome, Upgrade, HR)\n" +
            $"- Da canh lai chan Player & CapsuleCollider sat mat cat (Y = 0)\n" +
            $"- NavMeshSurface dang nam o: {navMeshLocation}\n\n" +
            $"Bam Ctrl+S roi bam Play de test ngay!",
            "OK"
        );
    }

    [MenuItem("HappyBurger/Theme 2 (Beach)/Fix Player Ground & Rebake NavMesh", false, 52)]
    public static void FixPlayerGroundAndRebakeNavMeshOnly()
    {
        GameObject mapRoot = GameObject.Find(MapRootName);
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player != null)
        {
            GroundPlayerToSand(player, overrideXZ: false, targetX: 0f, targetZ: 0f);
        }

        string navMeshLocation = EnsureAndRebakeNavMesh(mapRoot);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorUtility.DisplayDialog(
            "Fixed Player Ground & NavMesh",
            $"Da canh day CapsuleCollider & chan Player sat mat cat (Y = 0)!\n\nNavMeshSurface dang nam tren object:\n{navMeshLocation}\n\nBam Ctrl+S de luu Scene.",
            "OK"
        );
    }

    private static void GroundPlayerToSand(GameObject player, bool overrideXZ, float targetX, float targetZ)
    {
        if (player == null) return;

        // Tinh do cao chan nhan vat trong local space (bo qua ParticleSystemRenderer)
        float minWorldY = float.MaxValue;
        Renderer[] renderers = player.GetComponentsInChildren<Renderer>(true);
        foreach (Renderer r in renderers)
        {
            if (r == null || !r.enabled || r is ParticleSystemRenderer) continue;
            if (r.bounds.min.y < minWorldY) minWorldY = r.bounds.min.y;
        }

        float localFeetY = minWorldY < float.MaxValue ? (minWorldY - player.transform.position.y) : -1.0f;

        // Canh day CapsuleCollider trung khit voi gan ban chan nhan vat de khong bi lo lung!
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

        Undo.RecordObject(player.transform, "Ground Player to Sand");
        float px = overrideXZ ? targetX : player.transform.position.x;
        float pz = overrideXZ ? targetZ : player.transform.position.z;
        player.transform.position = new Vector3(px, -localFeetY + 0.02f, pz);

        Debug.Log($"<color=#35CFE6>[Theme2GameplayAutoSetup]</color> Da canh Player sat cat: localFeetY={localFeetY:F2}, playerPos={player.transform.position}");
    }

    private static string EnsureAndRebakeNavMesh(GameObject mapRoot)
    {
        ApplyTheme2NavMeshModifiers(mapRoot);

        NavMeshSurface[] surfaces = UnityEngine.Object.FindObjectsByType<NavMeshSurface>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        if (surfaces == null || surfaces.Length == 0)
        {
            Transform sandBase = mapRoot != null ? mapRoot.transform.Find("01_Beach_Terrain_And_Ocean/Sand_Walkable_Base") : null;
            if (sandBase != null)
            {
                NavMeshSurface surf = Undo.AddComponent<NavMeshSurface>(sandBase.gameObject);
                surf.collectObjects = CollectObjects.All;
                surf.BuildNavMesh();
                return GetHierarchyPath(sandBase);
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

    private static void ApplyTheme2NavMeshModifiers(GameObject mapRoot)
    {
        if (mapRoot == null) return;

        // 1. Giong het Theme 1: ignoreFromBuild = true cho toan bo ban ghe, may, quay, day den & decor ven bo
        // -> NavMesh phu kin duoi ghe de Khach/Bot di thang vao dung SeatPoint (khong bi duc lo) va khong bake len day den!
        Transform stationsRoot = mapRoot.transform.Find("04_Theme2_Stations_And_Tables");
        if (stationsRoot != null)
        {
            SetNavMeshIgnore(stationsRoot.gameObject, ignoreFromBuild: true);
            for (int g = 0; g < stationsRoot.childCount; g++)
            {
                Transform group = stationsRoot.GetChild(g);
                for (int i = 0; i < group.childCount; i++)
                {
                    SetNavMeshIgnore(group.GetChild(i).gameObject, ignoreFromBuild: true);
                }
            }
        }

        Transform stringLights = mapRoot.transform.Find("02_Boardwalk_Fences_And_Decor/String_Lights");
        if (stringLights != null) SetNavMeshIgnore(stringLights.gameObject, ignoreFromBuild: true);

        Transform shoreDecor = mapRoot.transform.Find("02_Boardwalk_Fences_And_Decor/Shoreline_Decor");
        if (shoreDecor != null) SetNavMeshIgnore(shoreDecor.gameObject, ignoreFromBuild: true);

        // 2. Chan Not Walkable cho Bien, Hang rao tre & Cay dua/Da
        Transform ocean = mapRoot.transform.Find("01_Beach_Terrain_And_Ocean/Ocean_NotWalkable");
        if (ocean != null) SetNavMeshNotWalkable(ocean.gameObject);

        Transform fences = mapRoot.transform.Find("02_Boardwalk_Fences_And_Decor/Bamboo_Fences");
        if (fences != null) SetNavMeshNotWalkable(fences.gameObject);

        Transform nature = mapRoot.transform.Find("03_Tropical_Nature");
        if (nature != null) SetNavMeshNotWalkable(nature.gameObject);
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
        mod.area = 1; // Not Walkable
        mod.applyToChildren = true;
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
            Debug.LogWarning($"[Theme2GameplayAutoSetup] Khong tim thay FBX do an: {fbxPath}");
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

    private static GameObject EnsureBeachCustomerPrefab(string name, GameObject baseCustomerPrefab, FoodType primary, FoodType[] possible)
    {
        if (baseCustomerPrefab == null) return null;
        EnsureFolder(BeachAiPrefabDir);
        string prefabPath = $"{BeachAiPrefabDir}/{name}.prefab";

        GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
        if (existing != null)
        {
            CustomerAI ai = existing.GetComponent<CustomerAI>();
            if (ai != null)
            {
                ai.useCustomFoodType = true;
                ai.primaryFoodType = primary;
                ai.possibleFoodTypes = possible;
                ai.foodVisuals = BuildTheme2FoodVisuals(possible);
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
            custAi.foodVisuals = BuildTheme2FoodVisuals(possible);
        }

        GameObject saved = PrefabUtility.SaveAsPrefabAsset(temp, prefabPath);
        UnityEngine.Object.DestroyImmediate(temp);
        return saved;
    }

    private static FoodVisualEntry[] BuildTheme2FoodVisuals(FoodType[] types)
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
                case FoodType.BBQ:
                    icon = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/bbq.png");
                    color = new Color(1.00f, 0.84f, 0.58f, 1f);
                    break;
                case FoodType.IceCream:
                    icon = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/icecream.png");
                    color = new Color(1.00f, 0.80f, 0.90f, 1f);
                    break;
                case FoodType.Mocktail:
                    icon = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/mocktail.png");
                    color = new Color(0.68f, 0.95f, 1.00f, 1f);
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

        // Xoa MachineStation cu tren object cha (neu co) va dat xuong PickupZone de Lv0 khong bi tinh la may dang mo!
        MachineStation parentStation = go.GetComponent<MachineStation>();
        if (parentStation != null)
        {
            Undo.DestroyObjectImmediate(parentStation);
        }

        // Trigger dung mua/nang cap tren chinh may
        BoxCollider upgradeCol = GetOrAdd<BoxCollider>(go);
        upgradeCol.isTrigger = true;
        upgradeCol.center = new Vector3(0f, 1.0f, 0f);
        upgradeCol.size = new Vector3(3.2f, 2.0f, 3.2f);

        // Vung lay do an (InteractableZone + MachineStation - tu tat o Lv0 va bat o Lv1)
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

        // Xoa listener cu tranh trung lap roi noi persistent listener GiveFoodToPlayer
        while (zone.OnInteract.GetPersistentEventCount() > 0)
        {
            UnityEventTools.RemovePersistentListener(zone.OnInteract, 0);
        }
        UnityEventTools.AddPersistentListener(zone.OnInteract, station.GiveFoodToPlayer);
        pickupGo.SetActive(false);

        GameObject[] levelModels = CollectLevelModels(t);
        RemoveChildIfExists(t, "NavObstacle");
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
        RemoveChildIfExists(t, "NavObstacle");
        // Gan NavMeshObstacle TRUC TIEP len ban giong het Theme 1_v2 (BuildingUpgrade tu bat/tat khi Lv0/Lv1)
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
        dt.moneyPerBurger = moneyPerLevel.Length > 0 ? moneyPerLevel[0] : 15;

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

        RemoveChildIfExists(wrapper.transform, "NavObstacle");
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
        ta.primaryFoodType = FoodType.BBQ;
        ta.secondaryFoodType = FoodType.IceCream;
        ta.burgerTrayPoint = EnsureChild(wrapper.transform, "BBQTrayPoint", new Vector3(-0.7f, 1.05f, 0f)).transform;
        ta.coffeeTrayPoint = EnsureChild(wrapper.transform, "IceCreamTrayPoint", new Vector3(0.7f, 1.05f, 0f)).transform;
        ta.queueStartPoint = EnsureChild(wrapper.transform, "TAQueueStartPoint", new Vector3(0f, 0f, -2.0f)).transform;
        ta.moneyDropPoint = EnsureChild(wrapper.transform, "TAMoneyDropPoint", new Vector3(2.1f, 0.05f, 0.4f)).transform;
        ta.customerSpawnPoint = spawnPoint != null ? spawnPoint : ta.queueStartPoint;
        ta.customerPrefab = takeAwayCustomerPrefab;
        ta.moneyPrefab = moneyPrefab;
        ta.queueDirection = new Vector3(0f, 0f, -1f);
        ta.queueSpacing = 1.25f;
        ta.maxQueue = 5;
        zoneGo.SetActive(false);

        RemoveChildIfExists(wrapper.transform, "NavObstacle");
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

        GameObject incomeGo = EnsureChild(wrapper.transform, "RentalIncomeZone", Vector3.zero);
        PassiveIncomeZone zone = GetOrAdd<PassiveIncomeZone>(incomeGo);
        zone.moneyPrefab = moneyPrefab;
        // Quay_Van_Luot_Song xoay 180 do va dat gan mep san go BarDeck (Y = 0.08) -> nang Y = 0.15 de tien khong lun san!
        GameObject rentalMoneyPt = EnsureChild(wrapper.transform, "RentalMoneyDropPoint", Vector3.zero);
        rentalMoneyPt.transform.position = wrapper.transform.position + new Vector3(0f, 0.15f, -2.2f);
        zone.moneyDropPoint = rentalMoneyPt.transform;
        zone.generateInterval = 3.5f;
        zone.maxMoneyCount = 12;
        zone.moneyValuePerStack = 25;
        incomeGo.SetActive(false);

        RemoveChildIfExists(wrapper.transform, "NavObstacle");
        AttachAutoSizedDirectNavObstacle(visualModel, visualModel, 0.10f, new Vector3(2.2f, 1.5f, 1.2f));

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

        RemoveChildIfExists(wrapper.transform, "NavObstacle");
        AttachAutoSizedDirectNavObstacle(visualModel, visualModel, 0.10f, new Vector3(2.2f, 1.8f, 1.5f));

        List<GameObject> toEnable = new List<GameObject>();
        PlayerUpgradeManager pum = UnityEngine.Object.FindFirstObjectByType<PlayerUpgradeManager>(FindObjectsInactive.Include);
        if (pum != null)
        {
            Undo.RecordObject(pum.transform, "Move Upgrade Trigger to Phong_Upgrade");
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

        RemoveChildIfExists(wrapper.transform, "NavObstacle");
        AttachAutoSizedDirectNavObstacle(visualModel, visualModel, 0.10f, new Vector3(2.2f, 1.8f, 1.5f));

        List<GameObject> toEnable = new List<GameObject>();
        HRManager hr = UnityEngine.Object.FindFirstObjectByType<HRManager>(FindObjectsInactive.Include);
        if (hr != null)
        {
            Undo.RecordObject(hr.transform, "Move HR Trigger to Phong_HR");
            Undo.RecordObject(hr, "Configure HRManager for Theme 2");
            hr.transform.position = wrapper.transform.position + new Vector3(-2.1f, 0.5f, 0f);
            if (staffPrefab != null) hr.staffPrefab = staffPrefab;
            // Phong_HR xoay 270 do -> set world position truoc mat phong (phia Tay, cung phia voi HRTriggerZone)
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

    private static void RemoveChildIfExists(Transform parent, string childName)
    {
        if (parent == null) return;
        Transform ch = parent.Find(childName);
        if (ch != null) Undo.DestroyObjectImmediate(ch.gameObject);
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

        // Da wrap truoc do (co con Visual_LV1)
        Transform existingVisual = existing.Find("Visual_LV1");
        if (existingVisual != null)
        {
            visualModel = existingVisual.gameObject;
            return existing.gameObject;
        }

        // Tao wrapper cung vi tri & goc xoay, dua FBX prefab vao lam con Visual_LV1 de BuildingUpgrade bat/tat sach se
        GameObject wrapper = new GameObject(stationName);
        Undo.RegisterCreatedObjectUndo(wrapper, "Wrap Theme 2 Station");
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
