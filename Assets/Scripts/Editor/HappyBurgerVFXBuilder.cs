using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Tạo bộ 12 Prefab VFX chuẩn URP (Particles/Unlit) cho HappyBurger và 1-click Demo Showcase tạm thời.
/// KHÔNG tự động sửa hay gắn vào bất kỳ Scene/Prefab gameplay nào của project.
/// </summary>
public static class HappyBurgerVFXBuilder
{
    private const string TEX_DIR = "Assets/Art/VFX/Textures";
    private const string MAT_DIR = "Assets/Art/VFX/Materials";
    private const string PREFAB_DIR = "Assets/Prefabs/VFX";
    private const string DEMO_ROOT_NAME = "_VFX_Demo_Showcase";

    private static readonly string[] PrefabOrder =
    {
        "VFX_Upgrade_Burst",
        "VFX_Clean_Sparkle",
        "VFX_Money_Pickup",
        "VFX_Footstep_Dust",
        "VFX_Car_Exhaust",
        "VFX_Steam_Warm",
        "VFX_BBQ_SmokeEmbers",
        "VFX_IceCream_Chill",
        "VFX_Drink_Bubbles",
        "VFX_Popcorn_Warm",
        "VFX_Cinema_GoldDust",
        "VFX_Confetti_Celebrate"
    };

    [MenuItem("HappyBurger/VFX/1. Generate All VFX Prefabs Only", false, 10)]
    public static void GenerateAllVFXPrefabsOnly()
    {
        EnsureDirectories();

        Texture2D puffTex = SaveTexture("VFX_SoftPuff", GenerateSoftPuffTexture(128));
        Texture2D starTex = SaveTexture("VFX_Star4", GenerateStar4Texture(128));
        Texture2D bubbleTex = SaveTexture("VFX_Bubble", GenerateBubbleTexture(128));
        Texture2D confettiTex = SaveTexture("VFX_Confetti", GenerateConfettiTexture(64));
        Texture2D snowTex = SaveTexture("VFX_Snowflake", GenerateSnowflakeTexture(128));

        Material matPuffAlpha = SaveParticleMaterial("Mat_VFX_SoftPuff_Alpha", puffTex, additive: false);
        Material matStarAdd = SaveParticleMaterial("Mat_VFX_Star4_Add", starTex, additive: true);
        Material matBubbleAlpha = SaveParticleMaterial("Mat_VFX_Bubble_Alpha", bubbleTex, additive: false);
        Material matConfettiAlpha = SaveParticleMaterial("Mat_VFX_Confetti_Alpha", confettiTex, additive: false);
        Material matSnowAdd = SaveParticleMaterial("Mat_VFX_Snowflake_Add", snowTex, additive: true);

        // 1. Gameplay Core (5)
        SavePrefab("VFX_Upgrade_Burst", CreateUpgradeBurst(matPuffAlpha, matStarAdd));
        SavePrefab("VFX_Clean_Sparkle", CreateCleanSparkle(matStarAdd, matBubbleAlpha));
        SavePrefab("VFX_Money_Pickup", CreateMoneyPickup(matStarAdd));
        SavePrefab("VFX_Footstep_Dust", CreateFootstepDust(matPuffAlpha));
        SavePrefab("VFX_Car_Exhaust", CreateCarExhaust(matPuffAlpha));

        // 2. Machines & 3 Themes (7)
        SavePrefab("VFX_Steam_Warm", CreateSteamWarm(matPuffAlpha));
        SavePrefab("VFX_BBQ_SmokeEmbers", CreateBBQSmokeEmbers(matPuffAlpha, matStarAdd));
        SavePrefab("VFX_IceCream_Chill", CreateIceCreamChill(matPuffAlpha, matSnowAdd));
        SavePrefab("VFX_Drink_Bubbles", CreateDrinkBubbles(matBubbleAlpha));
        SavePrefab("VFX_Popcorn_Warm", CreatePopcornWarm(matPuffAlpha, matStarAdd));
        SavePrefab("VFX_Cinema_GoldDust", CreateCinemaGoldDust(matStarAdd));
        SavePrefab("VFX_Confetti_Celebrate", CreateConfettiCelebrate(matConfettiAlpha));

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log($"[HappyBurgerVFXBuilder] Đã tạo xong {PrefabOrder.Length} Prefab VFX tại {PREFAB_DIR}/ (chưa gắn vào Scene/Script nào).");
    }

    [MenuItem("HappyBurger/VFX/2. Spawn VFX Demo Showcase (Temporary)", false, 11)]
    public static void SpawnVFXDemoShowcase()
    {
        if (!AssetDatabase.LoadAssetAtPath<GameObject>($"{PREFAB_DIR}/{PrefabOrder[0]}.prefab"))
        {
            GenerateAllVFXPrefabsOnly();
        }

        ClearVFXDemoShowcase();

        GameObject root = new GameObject(DEMO_ROOT_NAME);
        Undo.RegisterCreatedObjectUndo(root, "Spawn VFX Demo Showcase");

        // Place neatly near SceneView pivot if available, otherwise (0, 0.5, 0)
        Vector3 origin = new Vector3(0f, 0.5f, 0f);
        if (SceneView.lastActiveSceneView != null)
        {
            Vector3 p = SceneView.lastActiveSceneView.pivot;
            origin = new Vector3(p.x, Mathf.Max(0.5f, p.y), p.z);
        }
        root.transform.position = origin;

        const int cols = 4;
        const float spacingX = 3.4f;
        const float spacingZ = 3.8f;

        for (int i = 0; i < PrefabOrder.Length; i++)
        {
            string name = PrefabOrder[i];
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{PREFAB_DIR}/{name}.prefab");
            if (prefab == null) continue;

            int col = i % cols;
            int row = i / cols;
            Vector3 localPos = new Vector3((col - 1.5f) * spacingX, 0f, -row * spacingZ);

            GameObject slot = new GameObject($"{i + 1:00}_{name}");
            slot.transform.SetParent(root.transform, false);
            slot.transform.localPosition = localPos;

            GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, slot.transform);
            inst.transform.localPosition = Vector3.zero;

            // Loop one-shot VFX ONLY inside the temporary showcase so user can preview them continuously
            foreach (ParticleSystem ps in inst.GetComponentsInChildren<ParticleSystem>(true))
            {
                var main = ps.main;
                if (!main.loop)
                {
                    main.loop = true;
                    main.duration = Mathf.Max(main.duration, 1.8f);
                }
                ps.Play(true);
            }

            // Simple 3D label under each VFX for easy identification
            GameObject lblObj = new GameObject("Label");
            lblObj.transform.SetParent(slot.transform, false);
            lblObj.transform.localPosition = new Vector3(0f, -0.35f, -0.9f);
            lblObj.transform.localRotation = Quaternion.Euler(45f, 0f, 0f);
            TextMesh tm = lblObj.AddComponent<TextMesh>();
            tm.text = name.Replace("VFX_", "");
            tm.characterSize = 0.08f;
            tm.fontSize = 36;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.color = Color.white;
        }

        Selection.activeGameObject = root;
        if (SceneView.lastActiveSceneView != null)
        {
            SceneView.lastActiveSceneView.FrameSelected();
        }
        Debug.Log($"[HappyBurgerVFXBuilder] Đã tạo khu xem thử '{DEMO_ROOT_NAME}' gồm {PrefabOrder.Length} VFX. Bấm Play hoặc chọn từng VFX trong Scene để xem; xem xong chạy '3. Clear VFX Demo Showcase' để xóa sạch.");
    }

    [MenuItem("HappyBurger/VFX/3. Clear VFX Demo Showcase", false, 12)]
    public static void ClearVFXDemoShowcase()
    {
        GameObject existing = GameObject.Find(DEMO_ROOT_NAME);
        if (existing != null)
        {
            Undo.DestroyObjectImmediate(existing);
            Debug.Log($"[HappyBurgerVFXBuilder] Đã xóa '{DEMO_ROOT_NAME}'.");
        }
    }

    [MenuItem("HappyBurger/VFX/4. Attach All VFX to Current Scene & Prefabs", false, 13)]
    public static void AttachAllVFXToCurrentSceneAndPrefabs()
    {
        // Always refresh VFX prefabs first so any size/opacity tweaks apply everywhere cleanly
        GenerateAllVFXPrefabsOnly();

        GameObject LoadVfx(string name) => AssetDatabase.LoadAssetAtPath<GameObject>($"{PREFAB_DIR}/{name}.prefab");

        GameObject vfxUpgrade = LoadVfx("VFX_Upgrade_Burst");
        GameObject vfxClean = LoadVfx("VFX_Clean_Sparkle");
        GameObject vfxMoney = LoadVfx("VFX_Money_Pickup");
        GameObject vfxFootstep = LoadVfx("VFX_Footstep_Dust");
        GameObject vfxExhaust = LoadVfx("VFX_Car_Exhaust");
        GameObject vfxSteam = LoadVfx("VFX_Steam_Warm");
        GameObject vfxBbq = LoadVfx("VFX_BBQ_SmokeEmbers");
        GameObject vfxChill = LoadVfx("VFX_IceCream_Chill");
        GameObject vfxBubbles = LoadVfx("VFX_Drink_Bubbles");
        GameObject vfxPopcorn = LoadVfx("VFX_Popcorn_Warm");
        GameObject vfxGoldDust = LoadVfx("VFX_Cinema_GoldDust");
        GameObject vfxConfetti = LoadVfx("VFX_Confetti_Celebrate");

        int upgradeCount = 0;
        int tableCount = 0;
        int machineCount = 0;
        int moneyPrefabsUpdated = 0;
        bool carUpdated = false;
        bool playerUpdated = false;
        bool uiUpdated = false;
        bool cinemaDustSpawned = false;

        // 1. BuildingUpgrade -> VFX_Upgrade_Burst (raise vfxOffset above tallest LV model)
        BuildingUpgrade[] upgrades = Object.FindObjectsByType<BuildingUpgrade>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (BuildingUpgrade bu in upgrades)
        {
            if (bu == null) continue;
            bu.upgradeVfxPrefab = vfxUpgrade;

            float maxTop = 1.4f;
            if (bu.levelModels != null)
            {
                foreach (GameObject lm in bu.levelModels)
                {
                    if (lm != null && TryComputeLocalMeshBounds(lm.transform, out Bounds lb))
                    {
                        float scaledTop = lb.max.y * lm.transform.lossyScale.y;
                        if (scaledTop > maxTop) maxTop = scaledTop;
                    }
                }
            }
            bu.vfxOffset = new Vector3(0f, Mathf.Clamp(maxTop * 0.85f, 1.25f, 2.65f), 0f);
            EditorUtility.SetDirty(bu);
            upgradeCount++;
        }

        // 2. DiningTable -> VFX_Clean_Sparkle
        DiningTable[] tables = Object.FindObjectsByType<DiningTable>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (DiningTable dt in tables)
        {
            if (dt == null) continue;
            dt.cleanVfxPrefab = vfxClean;
            EditorUtility.SetDirty(dt);
            tableCount++;
        }

        // 3. Money Prefabs -> VFX_Money_Pickup
        string[] moneyPrefabPaths = { "Assets/Prefabs/Money 1.prefab", "Assets/Prefabs/money.prefab" };
        foreach (string mPath in moneyPrefabPaths)
        {
            if (!File.Exists(mPath)) continue;
            GameObject root = PrefabUtility.LoadPrefabContents(mPath);
            try
            {
                MoneyItem mi = root.GetComponentInChildren<MoneyItem>(true);
                if (mi != null)
                {
                    mi.pickupVfxPrefab = vfxMoney;
                    PrefabUtility.SaveAsPrefabAsset(root, mPath);
                    moneyPrefabsUpdated++;
                }
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        // 4. PlayerMovement -> Child VFX_Footstep_Dust
        PlayerMovement pm = Object.FindFirstObjectByType<PlayerMovement>(FindObjectsInactive.Include);
        if (pm != null && vfxFootstep != null)
        {
            Transform oldFoot = pm.transform.Find("VFX_Footstep_Dust");
            if (oldFoot != null) Object.DestroyImmediate(oldFoot.gameObject);

            GameObject footGo = (GameObject)PrefabUtility.InstantiatePrefab(vfxFootstep, pm.transform);
            footGo.name = "VFX_Footstep_Dust";
            footGo.transform.localPosition = new Vector3(0f, 0.06f, 0f);
            footGo.transform.localRotation = Quaternion.identity;

            ParticleSystem ps = footGo.GetComponent<ParticleSystem>();
            if (ps != null)
            {
                var main = ps.main;
                main.playOnAwake = false;
                ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
            pm.footstepVfx = ps;
            EditorUtility.SetDirty(footGo);
            EditorUtility.SetDirty(pm);
            playerUpdated = true;
        }

        // 5. car.prefab -> Child VFX_Car_Exhaust at rear tailpipe
        const string carPrefabPath = "Assets/Prefabs/car.prefab";
        if (File.Exists(carPrefabPath) && vfxExhaust != null)
        {
            GameObject carRoot = PrefabUtility.LoadPrefabContents(carPrefabPath);
            try
            {
                DriveThruCar car = carRoot.GetComponent<DriveThruCar>();
                if (car != null)
                {
                    Transform oldEx = carRoot.transform.Find("VFX_Car_Exhaust");
                    if (oldEx != null) Object.DestroyImmediate(oldEx.gameObject);

                    // Compute car rear (+X in carRoot local space when modelYawOffset == 90)
                    Vector3 rearLocal = new Vector3(1.55f, 0.24f, 0.35f);
                    if (TryComputeLocalMeshBounds(carRoot.transform, out Bounds carBounds))
                    {
                        rearLocal = new Vector3(carBounds.max.x + 0.08f, carBounds.min.y + 0.24f, 0.35f);
                    }

                    GameObject exGo = (GameObject)PrefabUtility.InstantiatePrefab(vfxExhaust, carRoot.transform);
                    exGo.name = "VFX_Car_Exhaust";
                    exGo.transform.localPosition = rearLocal;
                    // VFX_Car_Exhaust emits toward -Z by default; -90 deg Y aims it out the rear (+X)
                    exGo.transform.localRotation = Quaternion.Euler(0f, -90f, 0f);

                    car.exhaustVfx = exGo.GetComponent<ParticleSystem>();
                    PrefabUtility.SaveAsPrefabAsset(carRoot, carPrefabPath);
                    carUpdated = true;
                }
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(carRoot);
            }
        }

        // 6. HappyBurgerUIController -> VFX_Confetti_Celebrate
        HappyBurgerUIController uiCtrl = Object.FindFirstObjectByType<HappyBurgerUIController>(FindObjectsInactive.Include);
        if (uiCtrl != null && vfxConfetti != null)
        {
            uiCtrl.celebrateVfxPrefab = vfxConfetti;
            EditorUtility.SetDirty(uiCtrl);
            uiUpdated = true;
        }

        // 7. Continuous Machine VFX (matched by FoodType, hidden while Lv0 if startUnbuilt)
        MachineStation[] machines = Object.FindObjectsByType<MachineStation>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (MachineStation ms in machines)
        {
            if (ms == null) continue;
            GameObject machineVfxPrefab = vfxSteam;
            switch (ms.foodType)
            {
                case FoodType.BBQ:      machineVfxPrefab = vfxBbq; break;
                case FoodType.IceCream: machineVfxPrefab = vfxChill; break;
                case FoodType.Mocktail:
                case FoodType.Cola:     machineVfxPrefab = vfxBubbles; break;
                case FoodType.Popcorn:  machineVfxPrefab = vfxPopcorn; break;
                default:                machineVfxPrefab = vfxSteam; break;
            }
            if (machineVfxPrefab == null) continue;

            Transform host = ms.transform;
            if (host.parent != null && (host.name.Contains("PickupZone") || host.name.Contains("Zone")))
            {
                host = host.parent;
            }

            Transform oldVfx = host.Find("VFX_MachineEffect");
            if (oldVfx != null) Object.DestroyImmediate(oldVfx.gameObject);

            // Place cleanly ABOVE the tallest LV1/LV2/LV3 mesh so larger upgraded machines never cover the VFX
            Vector3 localSpawn = new Vector3(0f, 2.2f, 0f);
            if (TryComputeLocalMeshBounds(host, out Bounds hostBounds))
            {
                localSpawn = new Vector3(
                    hostBounds.center.x,
                    Mathf.Clamp(hostBounds.max.y + 0.18f, 1.2f, 4.5f),
                    hostBounds.center.z
                );
            }

            GameObject mvfx = (GameObject)PrefabUtility.InstantiatePrefab(machineVfxPrefab, host);
            mvfx.name = "VFX_MachineEffect";
            mvfx.transform.localPosition = localSpawn;
            mvfx.transform.localRotation = Quaternion.identity;

            // Link to matching BuildingUpgrade so Lv0 stays clean until machine is built
            BuildingUpgrade ownerBu = host.GetComponent<BuildingUpgrade>();
            if (ownerBu == null)
            {
                foreach (BuildingUpgrade bu in upgrades)
                {
                    if (bu != null && bu.targetMachineZone != null && bu.targetMachineZone.transform.IsChildOf(host))
                    {
                        ownerBu = bu;
                        break;
                    }
                }
            }
            if (ownerBu != null && ownerBu.startUnbuilt)
            {
                var list = new List<GameObject>();
                if (ownerBu.objectsToEnableWhenBuilt != null)
                {
                    foreach (var go in ownerBu.objectsToEnableWhenBuilt)
                    {
                        if (go != null && !list.Contains(go)) list.Add(go);
                    }
                }
                list.Add(mvfx);
                ownerBu.objectsToEnableWhenBuilt = list.ToArray();
                mvfx.SetActive(ownerBu.currentLevel > 0);
                EditorUtility.SetDirty(ownerBu);
            }

            EditorUtility.SetDirty(mvfx);
            machineCount++;
        }

        // 8. Theme 3 Cinema Lounge Ambient Gold Dust
        ProgressionManager prog = Object.FindFirstObjectByType<ProgressionManager>(FindObjectsInactive.Include);
        int themeIdx = (prog != null && prog.themeIndex >= 1 && prog.themeIndex <= 3)
            ? prog.themeIndex
            : (EditorSceneManager.GetActiveScene().name.Contains("3") ? 3 : 1);

        if (themeIdx == 3 && vfxGoldDust != null)
        {
            GameObject oldDust = GameObject.Find("VFX_Cinema_GoldDust");
            if (oldDust != null) Object.DestroyImmediate(oldDust);

            GameObject dustGo = (GameObject)PrefabUtility.InstantiatePrefab(vfxGoldDust);
            dustGo.name = "VFX_Cinema_GoldDust";
            dustGo.transform.position = new Vector3(8f, 2.6f, 0f);
            ParticleSystem ps = dustGo.GetComponent<ParticleSystem>();
            if (ps != null)
            {
                var em = ps.emission;
                em.rateOverTime = 24f;
                var sh = ps.shape;
                sh.scale = new Vector3(36f, 3.5f, 26f);
            }
            EditorUtility.SetDirty(dustGo);
            cinemaDustSpawned = true;
        }

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        AssetDatabase.SaveAssets();
        Debug.Log(
            $"[HappyBurgerVFXBuilder] ĐÃ GẮN VFX HOÀN TẤT (Theme {themeIdx}):\n" +
            $"- BuildingUpgrade (VFX_Upgrade_Burst): {upgradeCount} điểm\n" +
            $"- DiningTable (VFX_Clean_Sparkle): {tableCount} bàn\n" +
            $"- MachineStation (Steam/BBQ/IceCream/Bubbles/Popcorn): {machineCount} máy\n" +
            $"- PlayerMovement (VFX_Footstep_Dust): {playerUpdated}\n" +
            $"- HappyBurgerUIController (VFX_Confetti_Celebrate): {uiUpdated}\n" +
            $"- Prefabs Global: Money ({moneyPrefabsUpdated}), car.prefab Exhaust ({carUpdated})\n" +
            $"- Theme 3 Cinema Gold Dust: {cinemaDustSpawned}"
        );
    }

    private static bool TryComputeLocalMeshBounds(Transform root, out Bounds localBounds)
    {
        localBounds = default;
        if (root == null) return false;

        MeshFilter[] filters = root.GetComponentsInChildren<MeshFilter>(true);
        bool hasAny = false;
        Matrix4x4 rootInv = root.worldToLocalMatrix;

        foreach (MeshFilter mf in filters)
        {
            if (mf == null || mf.sharedMesh == null) continue;
            Bounds mb = mf.sharedMesh.bounds;
            Matrix4x4 mat = rootInv * mf.transform.localToWorldMatrix;

            Vector3 c = mb.center;
            Vector3 e = mb.extents;
            for (int sx = -1; sx <= 1; sx += 2)
            {
                for (int sy = -1; sy <= 1; sy += 2)
                {
                    for (int sz = -1; sz <= 1; sz += 2)
                    {
                        Vector3 corner = mat.MultiplyPoint3x4(new Vector3(c.x + sx * e.x, c.y + sy * e.y, c.z + sz * e.z));
                        if (!hasAny)
                        {
                            localBounds = new Bounds(corner, Vector3.zero);
                            hasAny = true;
                        }
                        else
                        {
                            localBounds.Encapsulate(corner);
                        }
                    }
                }
            }
        }
        return hasAny;
    }

    // =========================================================================
    // 12 VFX BUILDERS
    // =========================================================================

    private static GameObject CreateUpgradeBurst(Material puffMat, Material starMat)
    {
        GameObject root = new GameObject("VFX_Upgrade_Burst");

        // Layer 1: Bold white-cream poof ring
        ParticleSystem puff = SetupBasePS(root, puffMat, duration: 1.1f, loop: false);
        var main = puff.main;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.55f, 0.9f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(2.2f, 4.2f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.8f, 1.45f);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.98f, 0.92f, 0.98f), new Color(1f, 0.92f, 0.72f, 0.95f));
        main.gravityModifier = -0.25f;

        var em = puff.emission;
        em.rateOverTime = 0f;
        em.SetBursts(new[] { new ParticleSystem.Burst(0f, 22) });

        var shape = puff.shape;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = 0.95f;
        shape.rotation = new Vector3(90f, 0f, 0f);

        SetFadeOutColor(puff);
        SetExpandThenShrinkSize(puff, 0.45f, 1.25f, 0.3f, 0.55f);

        // Layer 2: Bright golden rising stars
        GameObject starsGo = new GameObject("GoldStars");
        starsGo.transform.SetParent(root.transform, false);
        ParticleSystem stars = SetupBasePS(starsGo, starMat, duration: 1.1f, loop: false);
        var sm = stars.main;
        sm.startLifetime = new ParticleSystem.MinMaxCurve(0.65f, 1.1f);
        sm.startSpeed = new ParticleSystem.MinMaxCurve(3.0f, 5.4f);
        sm.startSize = new ParticleSystem.MinMaxCurve(0.35f, 0.65f);
        sm.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.86f, 0.15f, 1f), new Color(1f, 0.98f, 0.65f, 1f));
        sm.gravityModifier = 0.45f;

        var sem = stars.emission;
        sem.rateOverTime = 0f;
        sem.SetBursts(new[] { new ParticleSystem.Burst(0.02f, 26) });

        var ssh = stars.shape;
        ssh.shapeType = ParticleSystemShapeType.Cone;
        ssh.angle = 36f;
        ssh.radius = 0.7f;
        ssh.rotation = new Vector3(-90f, 0f, 0f);

        SetFadeOutColor(stars);
        SetShrinkSize(stars);
        return root;
    }

    private static GameObject CreateCleanSparkle(Material starMat, Material bubbleMat)
    {
        GameObject root = new GameObject("VFX_Clean_Sparkle");

        // Layer 1: Crisp cyan-white sparkles
        ParticleSystem stars = SetupBasePS(root, starMat, duration: 1.1f, loop: false);
        var main = stars.main;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.55f, 0.9f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(1.1f, 2.4f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.34f, 0.58f);
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.4f, 0.95f, 1f, 1f), Color.white);
        main.gravityModifier = -0.3f;

        var em = stars.emission;
        em.rateOverTime = 0f;
        em.SetBursts(new[] { new ParticleSystem.Burst(0f, 18) });

        var sh = stars.shape;
        sh.shapeType = ParticleSystemShapeType.Hemisphere;
        sh.radius = 0.7f;

        SetFadeOutColor(stars);
        SetExpandThenShrinkSize(stars, 0.25f, 1.15f, 0.35f, 0f);

        // Layer 2: Clear rising soap bubbles
        GameObject bubGo = new GameObject("SoapBubbles");
        bubGo.transform.SetParent(root.transform, false);
        ParticleSystem bub = SetupBasePS(bubGo, bubbleMat, duration: 1.1f, loop: false);
        var bm = bub.main;
        bm.startLifetime = new ParticleSystem.MinMaxCurve(0.7f, 1.2f);
        bm.startSpeed = new ParticleSystem.MinMaxCurve(1.1f, 2.1f);
        bm.startSize = new ParticleSystem.MinMaxCurve(0.22f, 0.42f);
        bm.startColor = new ParticleSystem.MinMaxGradient(new Color(0.7f, 0.96f, 1f, 0.98f), new Color(1f, 1f, 1f, 0.95f));
        bm.gravityModifier = -0.4f;

        var bem = bub.emission;
        bem.rateOverTime = 0f;
        bem.SetBursts(new[] { new ParticleSystem.Burst(0.04f, 14) });

        var bsh = bub.shape;
        bsh.shapeType = ParticleSystemShapeType.Cone;
        bsh.angle = 26f;
        bsh.radius = 0.55f;
        bsh.rotation = new Vector3(-90f, 0f, 0f);

        SetFadeOutColor(bub);
        return root;
    }

    private static GameObject CreateMoneyPickup(Material starMat)
    {
        GameObject root = new GameObject("VFX_Money_Pickup");
        ParticleSystem ps = SetupBasePS(root, starMat, duration: 0.8f, loop: false);
        var main = ps.main;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.4f, 0.7f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(2.0f, 3.8f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.3f, 0.54f);
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.22f, 0.98f, 0.4f, 1f), new Color(1f, 0.9f, 0.2f, 1f));
        main.gravityModifier = -0.3f;

        var em = ps.emission;
        em.rateOverTime = 0f;
        em.SetBursts(new[] { new ParticleSystem.Burst(0f, 18) });

        var sh = ps.shape;
        sh.shapeType = ParticleSystemShapeType.Sphere;
        sh.radius = 0.35f;

        SetFadeOutColor(ps);
        SetShrinkSize(ps);
        return root;
    }

    private static GameObject CreateFootstepDust(Material puffMat)
    {
        GameObject root = new GameObject("VFX_Footstep_Dust");
        ParticleSystem ps = SetupBasePS(root, puffMat, duration: 1.0f, loop: true);
        var main = ps.main;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.38f, 0.6f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.22f, 0.55f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.28f, 0.48f);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.98f, 0.95f, 0.88f, 0.8f), new Color(1f, 0.99f, 0.95f, 0.65f));
        main.gravityModifier = -0.1f;

        var em = ps.emission;
        em.rateOverTime = 18f;

        var sh = ps.shape;
        sh.shapeType = ParticleSystemShapeType.Circle;
        sh.radius = 0.22f;
        sh.rotation = new Vector3(90f, 0f, 0f);

        SetFadeOutColor(ps);
        SetExpandThenShrinkSize(ps, 0.55f, 1.25f, 0.45f, 0.75f);
        return root;
    }

    private static GameObject CreateCarExhaust(Material puffMat)
    {
        GameObject root = new GameObject("VFX_Car_Exhaust");
        ParticleSystem ps = SetupBasePS(root, puffMat, duration: 1.0f, loop: true);
        var main = ps.main;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.6f, 0.95f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.9f, 1.6f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.36f, 0.64f);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.88f, 0.9f, 0.92f, 0.78f), new Color(0.97f, 0.98f, 1f, 0.62f));
        main.gravityModifier = -0.22f;

        var em = ps.emission;
        em.rateOverTime = 16f;

        var sh = ps.shape;
        sh.shapeType = ParticleSystemShapeType.Cone;
        sh.angle = 18f;
        sh.radius = 0.1f;
        sh.rotation = new Vector3(0f, 180f, 0f);

        SetFadeOutColor(ps);
        SetExpandThenShrinkSize(ps, 0.5f, 1.55f, 0.65f, 1.25f);
        return root;
    }

    private static GameObject CreateSteamWarm(Material puffMat)
    {
        GameObject root = new GameObject("VFX_Steam_Warm");
        ParticleSystem ps = SetupBasePS(root, puffMat, duration: 2.0f, loop: true);
        var main = ps.main;
        main.startLifetime = new ParticleSystem.MinMaxCurve(1.1f, 1.65f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.65f, 1.05f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.45f, 0.78f);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.99f, 0.96f, 0.68f), new Color(1f, 0.95f, 0.88f, 0.52f));

        var em = ps.emission;
        em.rateOverTime = 9f;

        var sh = ps.shape;
        sh.shapeType = ParticleSystemShapeType.Cone;
        sh.angle = 15f;
        sh.radius = 0.28f;
        sh.rotation = new Vector3(-90f, 0f, 0f);

        SetSmoothFadeInOutColor(ps);
        SetExpandThenShrinkSize(ps, 0.55f, 1.4f, 0.75f, 1.5f);
        return root;
    }

    private static GameObject CreateBBQSmokeEmbers(Material puffMat, Material starMat)
    {
        GameObject root = new GameObject("VFX_BBQ_SmokeEmbers");

        // Layer 1: Bold warm grill smoke
        ParticleSystem smoke = SetupBasePS(root, puffMat, duration: 2.0f, loop: true);
        var main = smoke.main;
        main.startLifetime = new ParticleSystem.MinMaxCurve(1.2f, 1.85f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.75f, 1.25f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.54f, 0.92f);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.95f, 0.88f, 0.8f, 0.72f), new Color(0.85f, 0.8f, 0.75f, 0.54f));

        var em = smoke.emission;
        em.rateOverTime = 11f;

        var sh = smoke.shape;
        sh.shapeType = ParticleSystemShapeType.Cone;
        sh.angle = 18f;
        sh.radius = 0.36f;
        sh.rotation = new Vector3(-90f, 0f, 0f);

        SetSmoothFadeInOutColor(smoke);
        SetExpandThenShrinkSize(smoke, 0.6f, 1.55f, 0.7f, 1.65f);

        // Layer 2: Bright orange glowing embers
        GameObject emberGo = new GameObject("Embers");
        emberGo.transform.SetParent(root.transform, false);
        ParticleSystem embers = SetupBasePS(emberGo, starMat, duration: 2.0f, loop: true);
        var embM = embers.main;
        embM.startLifetime = new ParticleSystem.MinMaxCurve(0.7f, 1.2f);
        embM.startSpeed = new ParticleSystem.MinMaxCurve(1.05f, 1.85f);
        embM.startSize = new ParticleSystem.MinMaxCurve(0.18f, 0.32f);
        embM.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.42f, 0.06f, 1f), new Color(1f, 0.84f, 0.22f, 1f));

        var embE = embers.emission;
        embE.rateOverTime = 10f;

        var embSh = embers.shape;
        embSh.shapeType = ParticleSystemShapeType.Cone;
        embSh.angle = 24f;
        embSh.radius = 0.32f;
        embSh.rotation = new Vector3(-90f, 0f, 0f);

        SetFadeOutColor(embers);
        SetShrinkSize(embers);
        return root;
    }

    private static GameObject CreateIceCreamChill(Material puffMat, Material snowMat)
    {
        GameObject root = new GameObject("VFX_IceCream_Chill");

        // Layer 1: Crisp icy mist
        ParticleSystem mist = SetupBasePS(root, puffMat, duration: 2.0f, loop: true);
        var main = mist.main;
        main.startLifetime = new ParticleSystem.MinMaxCurve(1.0f, 1.55f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.35f, 0.65f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.5f, 0.82f);
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.55f, 0.92f, 1f, 0.62f), new Color(0.84f, 0.98f, 1f, 0.48f));
        main.gravityModifier = 0.02f;

        var em = mist.emission;
        em.rateOverTime = 8f;

        var sh = mist.shape;
        sh.shapeType = ParticleSystemShapeType.Sphere;
        sh.radius = 0.42f;

        SetSmoothFadeInOutColor(mist);

        // Layer 2: Clear glowing snowflakes
        GameObject snowGo = new GameObject("Snowflakes");
        snowGo.transform.SetParent(root.transform, false);
        ParticleSystem snow = SetupBasePS(snowGo, snowMat, duration: 2.0f, loop: true);
        var sm = snow.main;
        sm.startLifetime = new ParticleSystem.MinMaxCurve(0.95f, 1.5f);
        sm.startSpeed = new ParticleSystem.MinMaxCurve(0.55f, 0.95f);
        sm.startSize = new ParticleSystem.MinMaxCurve(0.24f, 0.4f);
        sm.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        sm.startColor = new ParticleSystem.MinMaxGradient(new Color(0.65f, 0.95f, 1f, 1f), Color.white);

        var sem = snow.emission;
        sem.rateOverTime = 9f;

        var ssh = snow.shape;
        ssh.shapeType = ParticleSystemShapeType.Cone;
        ssh.angle = 28f;
        ssh.radius = 0.35f;
        ssh.rotation = new Vector3(-90f, 0f, 0f);

        SetFadeOutColor(snow);
        return root;
    }

    private static GameObject CreateDrinkBubbles(Material bubbleMat)
    {
        GameObject root = new GameObject("VFX_Drink_Bubbles");
        ParticleSystem ps = SetupBasePS(root, bubbleMat, duration: 2.0f, loop: true);
        var main = ps.main;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.9f, 1.4f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.75f, 1.35f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.22f, 0.4f);
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.52f, 0.95f, 1f, 0.98f), new Color(1f, 0.82f, 0.95f, 0.95f));
        main.gravityModifier = -0.2f;

        var em = ps.emission;
        em.rateOverTime = 12f;

        var sh = ps.shape;
        sh.shapeType = ParticleSystemShapeType.Cone;
        sh.angle = 22f;
        sh.radius = 0.32f;
        sh.rotation = new Vector3(-90f, 0f, 0f);

        SetFadeOutColor(ps);
        SetExpandThenShrinkSize(ps, 0.45f, 1.05f, 0.8f, 0.25f);
        return root;
    }

    private static GameObject CreatePopcornWarm(Material puffMat, Material starMat)
    {
        GameObject root = new GameObject("VFX_Popcorn_Warm");

        ParticleSystem steam = SetupBasePS(root, puffMat, duration: 2.0f, loop: true);
        var main = steam.main;
        main.startLifetime = new ParticleSystem.MinMaxCurve(1.0f, 1.5f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.65f, 1.05f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.42f, 0.72f);
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.94f, 0.65f, 0.65f), new Color(1f, 0.98f, 0.86f, 0.48f));

        var em = steam.emission;
        em.rateOverTime = 8f;

        var sh = steam.shape;
        sh.shapeType = ParticleSystemShapeType.Cone;
        sh.angle = 18f;
        sh.radius = 0.3f;
        sh.rotation = new Vector3(-90f, 0f, 0f);

        SetSmoothFadeInOutColor(steam);

        GameObject sparkGo = new GameObject("PopSparkles");
        sparkGo.transform.SetParent(root.transform, false);
        ParticleSystem sparks = SetupBasePS(sparkGo, starMat, duration: 2.0f, loop: true);
        var sm = sparks.main;
        sm.startLifetime = new ParticleSystem.MinMaxCurve(0.55f, 0.9f);
        sm.startSpeed = new ParticleSystem.MinMaxCurve(1.3f, 2.2f);
        sm.startSize = new ParticleSystem.MinMaxCurve(0.2f, 0.36f);
        sm.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.88f, 0.22f, 1f), new Color(1f, 0.98f, 0.75f, 1f));
        sm.gravityModifier = 0.35f;

        var sem = sparks.emission;
        sem.rateOverTime = 10f;

        var ssh = sparks.shape;
        ssh.shapeType = ParticleSystemShapeType.Cone;
        ssh.angle = 30f;
        ssh.radius = 0.28f;
        ssh.rotation = new Vector3(-90f, 0f, 0f);

        SetFadeOutColor(sparks);
        return root;
    }

    private static GameObject CreateCinemaGoldDust(Material starMat)
    {
        GameObject root = new GameObject("VFX_Cinema_GoldDust");
        ParticleSystem ps = SetupBasePS(root, starMat, duration: 4.0f, loop: true);
        var main = ps.main;
        main.startLifetime = new ParticleSystem.MinMaxCurve(2.2f, 3.8f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.12f, 0.35f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.18f, 0.34f);
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.84f, 0.25f, 0.95f), new Color(0.95f, 0.65f, 1f, 0.85f));
        main.gravityModifier = -0.02f;

        var em = ps.emission;
        em.rateOverTime = 18f;

        var sh = ps.shape;
        sh.shapeType = ParticleSystemShapeType.Box;
        sh.scale = new Vector3(2.8f, 1.8f, 2.8f);

        SetSmoothFadeInOutColor(ps);
        return root;
    }

    private static GameObject CreateConfettiCelebrate(Material confettiMat)
    {
        GameObject root = new GameObject("VFX_Confetti_Celebrate");
        ParticleSystem ps = SetupBasePS(root, confettiMat, duration: 1.8f, loop: false);
        var main = ps.main;
        main.startLifetime = new ParticleSystem.MinMaxCurve(1.2f, 1.85f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(3.8f, 6.4f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.24f, 0.4f);
        main.startRotation3D = true;
        main.startRotationX = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.startRotationY = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.startRotationZ = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.gravityModifier = 0.85f;

        Gradient rainbow = new Gradient();
        rainbow.SetKeys(
            new[]
            {
                new GradientColorKey(new Color(1f, 0.28f, 0.34f), 0f),
                new GradientColorKey(new Color(1f, 0.84f, 0.16f), 0.25f),
                new GradientColorKey(new Color(0.2f, 0.86f, 0.42f), 0.5f),
                new GradientColorKey(new Color(0.22f, 0.68f, 1f), 0.75f),
                new GradientColorKey(new Color(0.76f, 0.4f, 1f), 1f)
            },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) }
        );
        var colorMinMax = new ParticleSystem.MinMaxGradient(rainbow);
        colorMinMax.mode = ParticleSystemGradientMode.RandomColor;
        main.startColor = colorMinMax;

        var em = ps.emission;
        em.rateOverTime = 0f;
        em.SetBursts(new[] { new ParticleSystem.Burst(0f, 55) });

        var sh = ps.shape;
        sh.shapeType = ParticleSystemShapeType.Cone;
        sh.angle = 32f;
        sh.radius = 0.2f;
        sh.rotation = new Vector3(-90f, 0f, 0f);

        var rot = ps.rotationOverLifetime;
        rot.enabled = true;
        rot.separateAxes = true;
        rot.x = new ParticleSystem.MinMaxCurve(-5f, 5f);
        rot.y = new ParticleSystem.MinMaxCurve(-5f, 5f);
        rot.z = new ParticleSystem.MinMaxCurve(-5f, 5f);

        SetFadeOutColor(ps);
        return root;
    }

    // =========================================================================
    // PARTICLE SYSTEM & ASSET HELPERS
    // =========================================================================

    private static ParticleSystem SetupBasePS(GameObject go, Material mat, float duration, bool loop)
    {
        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.duration = duration;
        main.loop = loop;
        main.playOnAwake = true;
        main.scalingMode = ParticleSystemScalingMode.Hierarchy;
        main.maxParticles = 120;

        ParticleSystemRenderer pr = go.GetComponent<ParticleSystemRenderer>();
        pr.sharedMaterial = mat;
        pr.renderMode = ParticleSystemRenderMode.Billboard;
        pr.shadowCastingMode = ShadowCastingMode.Off;
        pr.receiveShadows = false;
        return ps;
    }

    private static void SetFadeOutColor(ParticleSystem ps)
    {
        var col = ps.colorOverLifetime;
        col.enabled = true;
        Gradient g = new Gradient();
        g.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.55f), new GradientAlphaKey(0f, 1f) }
        );
        col.color = g;
    }

    private static void SetSmoothFadeInOutColor(ParticleSystem ps)
    {
        var col = ps.colorOverLifetime;
        col.enabled = true;
        Gradient g = new Gradient();
        g.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[]
            {
                new GradientAlphaKey(0f, 0f),
                new GradientAlphaKey(1f, 0.25f),
                new GradientAlphaKey(0.85f, 0.7f),
                new GradientAlphaKey(0f, 1f)
            }
        );
        col.color = g;
    }

    private static void SetShrinkSize(ParticleSystem ps)
    {
        var sz = ps.sizeOverLifetime;
        sz.enabled = true;
        AnimationCurve curve = new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(0.7f, 0.85f), new Keyframe(1f, 0f));
        sz.size = new ParticleSystem.MinMaxCurve(1f, curve);
    }

    private static void SetExpandThenShrinkSize(ParticleSystem ps, float startVal, float peakVal, float peakTime, float endVal)
    {
        var sz = ps.sizeOverLifetime;
        sz.enabled = true;
        AnimationCurve curve = new AnimationCurve(
            new Keyframe(0f, startVal),
            new Keyframe(peakTime, peakVal),
            new Keyframe(1f, endVal)
        );
        sz.size = new ParticleSystem.MinMaxCurve(1f, curve);
    }

    private static void EnsureDirectories()
    {
        if (!Directory.Exists(TEX_DIR)) Directory.CreateDirectory(TEX_DIR);
        if (!Directory.Exists(MAT_DIR)) Directory.CreateDirectory(MAT_DIR);
        if (!Directory.Exists(PREFAB_DIR)) Directory.CreateDirectory(PREFAB_DIR);
    }

    private static void SavePrefab(string name, GameObject go)
    {
        string path = $"{PREFAB_DIR}/{name}.prefab";
        PrefabUtility.SaveAsPrefabAsset(go, path);
        Object.DestroyImmediate(go);
    }

    private static Material SaveParticleMaterial(string name, Texture2D tex, bool additive)
    {
        string path = $"{MAT_DIR}/{name}.mat";
        Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (shader == null) shader = Shader.Find("Particles/Standard Unlit");

        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        bool isNew = mat == null;
        if (isNew)
        {
            mat = new Material(shader);
        }
        else if (shader != null && mat.shader != shader)
        {
            mat.shader = shader;
        }

        mat.SetFloat("_Surface", 1f); // Transparent
        mat.SetFloat("_ZWrite", 0f);
        mat.SetFloat("_Cull", 0f);
        mat.SetColor("_BaseColor", Color.white);
        mat.SetColor("_Color", Color.white);
        if (tex != null)
        {
            mat.SetTexture("_BaseMap", tex);
            mat.SetTexture("_MainTex", tex);
        }

        mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");

        if (additive)
        {
            mat.SetFloat("_Blend", 2f); // Additive in URP
            mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            mat.SetFloat("_DstBlend", (float)BlendMode.One);
            mat.EnableKeyword("_BLENDMODE_ADD");
        }
        else
        {
            mat.SetFloat("_Blend", 0f); // Alpha blend
            mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            mat.DisableKeyword("_BLENDMODE_ADD");
        }
        mat.renderQueue = (int)RenderQueue.Transparent;

        if (isNew)
            AssetDatabase.CreateAsset(mat, path);
        else
            EditorUtility.SetDirty(mat);

        return mat;
    }

    private static Texture2D SaveTexture(string name, Texture2D tex)
    {
        string path = $"{TEX_DIR}/{name}.png";
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);

        TextureImporter imp = AssetImporter.GetAtPath(path) as TextureImporter;
        if (imp != null)
        {
            imp.textureType = TextureImporterType.Default;
            imp.alphaIsTransparency = true;
            imp.mipmapEnabled = true;
            imp.filterMode = FilterMode.Bilinear;
            imp.wrapMode = TextureWrapMode.Clamp;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    // =========================================================================
    // PROCEDURAL PARTICLE TEXTURES
    // =========================================================================

    private static Texture2D GenerateSoftPuffTexture(int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        float half = size * 0.5f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = (x + 0.5f - half) / half;
                float dy = (y + 0.5f - half) / half;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Clamp01(1f - d * d);
                a = Mathf.Pow(a, 0.8f); // fuller stylized cartoon puff core with soft edge
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        }
        tex.Apply();
        return tex;
    }

    private static Texture2D GenerateStar4Texture(int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        float half = size * 0.5f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = Mathf.Abs((x + 0.5f - half) / half);
                float dy = Mathf.Abs((y + 0.5f - half) / half);
                float core = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy) * 2.1f);
                float spikeX = Mathf.Clamp01(1f - dx) * Mathf.Clamp01(1f - dy * 5.5f);
                float spikeY = Mathf.Clamp01(1f - dy) * Mathf.Clamp01(1f - dx * 5.5f);
                float a = Mathf.Clamp01(Mathf.Max(core, Mathf.Max(spikeX, spikeY)));
                a = Mathf.Pow(a, 0.85f);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        }
        tex.Apply();
        return tex;
    }

    private static Texture2D GenerateBubbleTexture(int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        float half = size * 0.5f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = (x + 0.5f - half) / half;
                float dy = (y + 0.5f - half) / half;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                if (d >= 0.96f)
                {
                    tex.SetPixel(x, y, Color.clear);
                    continue;
                }
                float edgeAA = Mathf.Clamp01((0.96f - d) * 14f);
                float rim = Mathf.Clamp01((d - 0.58f) / 0.34f);
                float specD = Mathf.Sqrt((dx + 0.32f) * (dx + 0.32f) + (dy - 0.34f) * (dy - 0.34f));
                float spec = Mathf.Clamp01(1f - specD / 0.22f);
                float a = Mathf.Clamp01(0.14f + rim * rim * 0.72f + spec * spec * 0.95f) * edgeAA;
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        }
        tex.Apply();
        return tex;
    }

    private static Texture2D GenerateConfettiTexture(int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        float half = size * 0.5f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = Mathf.Abs((x + 0.5f - half) / half);
                float dy = Mathf.Abs((y + 0.5f - half) / half);
                float a = (dx < 0.75f && dy < 0.48f) ? 1f : 0f;
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        }
        tex.Apply();
        return tex;
    }

    private static Texture2D GenerateSnowflakeTexture(int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        float half = size * 0.5f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = (x + 0.5f - half) / half;
                float dy = (y + 0.5f - half) / half;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                float ang = Mathf.Atan2(dy, dx);
                float rays = Mathf.Pow(Mathf.Abs(Mathf.Cos(ang * 3f)), 7f);
                float a = Mathf.Clamp01((1f - r) * (0.35f + 0.95f * rays));
                if (r > 0.92f) a = 0f;
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        }
        tex.Apply();
        return tex;
    }
}
