#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Unity.AI.Navigation;

/// <summary>
/// Cong cu dung khung Map + dat san 25 cong trinh/ban ghe Theme 3 (Rap Chieu Phim)
/// tu Assets/Prefabs/Theme 3/v3 (giu nguyen scale 1.0) + pho dem KennyCityPack.
/// Menu: HappyBurger -> Theme 3 (Cinema) -> Build Cinema Map.
/// </summary>
public static class Theme3CinemaMapBuilder
{
    private const string MapRootName = "--- THEME3_CINEMA_MAP ---";
    private const string Theme3ScenePath = "Assets/Scenes/Theme 3.unity";
    private const string Theme3PrefabDir = "Assets/Prefabs/Theme 3/v3";
    private const string CityPackDir = "Assets/Import/KennyCityPack";
    private const string NaturePackDir = "Assets/Import/KennyNatureKit";
    private const string MatDir = "Assets/Material/Environment_Theme3";

    private const float LoungeTopY = 0.04f;
    private const float TileSize = 4.0f;
    private const float MainRoadZ = -22.4f;

    [MenuItem("HappyBurger/Theme 3 (Cinema)/Build Cinema Map", false, 60)]
    public static void BuildCinemaMap()
    {
        // Khoa an toan: tranh bam nham khi dang mo Theme 1 hoac Theme 2
        var activeScene = EditorSceneManager.GetActiveScene();
        if (!string.Equals(activeScene.name, "Theme 3", StringComparison.OrdinalIgnoreCase))
        {
            bool openTheme3 = EditorUtility.DisplayDialog(
                "Canh bao nham Scene!",
                $"Ban dang mo Scene '{activeScene.name}', khong phai 'Theme 3'.\n\nBan co muon tu dong mo '{Theme3ScenePath}' roi dung Map Rap Phim khong?",
                "Mo Theme 3 & Dung Map",
                "Huy"
            );
            if (!openTheme3) return;

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            activeScene = EditorSceneManager.OpenScene(Theme3ScenePath, OpenSceneMode.Single);
        }

        EnsureFolder(MatDir);
        bool hasCityColormap = HasCityColormapTexture();

        // 1. Tao bo Material + Texture procedural URP cho Sanh Rap Chieu Phim buoi toi (Art Deco sang trong & thuc te)
        Texture2D texMarble = GetOrCreateLobbyMarbleTexture("Tex_T3_LobbyMarble", "#4A2A3B", "#3B2030", "#8A6C3A");
        Texture2D texCarpet = GetOrCreateLoungeCarpetTexture("Tex_T3_LoungeCarpet", "#252D52", "#323B68", "#7A633C");
        Texture2D texVelvet = GetOrCreateVelvetWallTexture("Tex_T3_WallVelvet", "#632135");
        Texture2D texPlaza = GetOrCreatePlazaPaverTexture("Tex_T3_PlazaPaver", "#4C5064");
        Texture2D cityColormap = LoadFirstCityColormapTexture();

        Material matNightGround = GetOrCreateLitMaterial("Mat_T3_NightGround", "#1B1E2E", 0.06f);
        Material matLobbyFloor = GetOrCreateTexturedLitMaterial("Mat_T3_LobbyFloor", texMarble, "#FFFFFF", 0.42f, 0.05f, new Vector2(10f, 10f));
        Material matLoungeCarpet = GetOrCreateTexturedLitMaterial("Mat_T3_LoungeCarpet", texCarpet, "#FFFFFF", 0.08f, 0f, new Vector2(8f, 10f));
        Material matWallVelvet = GetOrCreateTexturedLitMaterial("Mat_T3_WallVelvet", texVelvet, "#FFFFFF", 0.14f, 0f, new Vector2(14f, 2f));
        Material matGoldTrim = GetOrCreateLitMaterial("Mat_T3_GoldTrim", "#E8B84B", 0.62f, 0.65f);
        Material matGoldGlow = GetOrCreateEmissiveMaterial("Mat_T3_GoldMarqueeGlow", "#FFE082", "#FFB733", 2.0f);
        Material matHallDoor = GetOrCreateLitMaterial("Mat_T3_HallDoor", "#261518", 0.28f, 0.10f);
        Material matCurtainRed = GetOrCreateLitMaterial("Mat_T3_CurtainRed", "#961A24", 0.08f);
        Material matPlazaStone = GetOrCreateTexturedLitMaterial("Mat_T3_PlazaStone", texPlaza, "#FFFFFF", 0.22f, 0f, new Vector2(18f, 4f));
        Material matPlazaCurb = GetOrCreateLitMaterial("Mat_T3_PlazaCurb", "#6B6F84", 0.16f);
        Material matRoadAsphalt = cityColormap != null
            ? GetOrCreateTexturedLitMaterial("Mat_T3_RoadAsphalt_Colormap", cityColormap, "#B8BECD", 0.16f, 0f, Vector2.one)
            : GetOrCreateLitMaterial("Mat_T3_RoadAsphalt", "#2B2E38", 0.14f);
        Material matStreetMetal = GetOrCreateLitMaterial("Mat_T3_StreetMetal", "#434959", 0.35f, 0.35f);
        Material matNightLeafA = GetOrCreateLitMaterial("Mat_T3_NightLeafA", "#284D34", 0.08f);
        Material matNightLeafB = GetOrCreateLitMaterial("Mat_T3_NightLeafB", "#335C3E", 0.08f);
        Material matNightBark = GetOrCreateLitMaterial("Mat_T3_NightBark", "#3F2D21", 0.08f);

        // 2. An tam cac object cu cua Theme 1 / Theme 2 neu Scene Theme 3 duoc copy tu scene khac
        HideLegacyThemeObjects();

        // 3. Xoa ban cu (neu co) de build lai sach se (ho tro Undo)
        GameObject oldRoot = GameObject.Find(MapRootName);
        if (oldRoot != null)
        {
            Undo.DestroyObjectImmediate(oldRoot);
        }

        GameObject mapRoot = new GameObject(MapRootName);
        Undo.RegisterCreatedObjectUndo(mapRoot, "Build Theme 3 Cinema Map");

        Transform archGroup = CreateGroup("01_Cinema_Architecture_And_Floors", mapRoot.transform);
        Transform propsGroup = CreateGroup("02_Cinema_Props_Carpet_And_Posters", mapRoot.transform);
        Transform streetGroup = CreateGroup("03_Night_Street_And_Plaza", mapRoot.transform);
        Transform stationsGroup = CreateGroup("04_Theme3_Stations_And_Tables", mapRoot.transform);
        Transform lightingAndSpawns = CreateGroup("05_Cinema_Lighting_And_Spawns", mapRoot.transform);

        // 4. San sảnh, San Lounge, Tuong do nhung vien vang dong + 3 Cong Phong Chieu (Hall 1, Hall 2, VIP)
        BuildCinemaArchitecture(
            archGroup,
            matNightGround, matLobbyFloor, matLoungeCarpet, matWallVelvet,
            matGoldTrim, matGoldGlow, matHallDoor, matCurtainRed
        );

        // 5. Props Rap Phim tu v3 (scale 1.0): Tham do, Cot day nhung, Poster phim, Den tuong, Banner
        BuildCinemaProps(propsGroup);

        // 6. Pho dem phia truoc rap (KennyCityPack: duong + 3 vach sang duong + den duong + via he + bui thap)
        BuildNightStreetAndPlaza(
            streetGroup,
            hasCityColormap,
            matPlazaStone, matPlazaCurb, matRoadAsphalt, matStreetMetal
        );
        Transform streetFoliageForPalette = streetGroup.Find("Street_Foliage");
        if (streetFoliageForPalette != null)
        {
            ApplyEveningStreetFoliagePalette(streetFoliageForPalette.gameObject, matNightLeafA, matNightLeafB, matNightBark);
        }

        // 7. Dat du 25 cong trinh & ban ghe Theme 3 tu /v3 (scale 1.0 goc, LV1 hien + LV2/LV3 an)
        BuildTheme3StationsAndTables(stationsGroup);

        // 8. Den vang am trong sanh + Den duong pho dem + 3 moc Spawn khach
        BuildCinemaWarmLightsAndSpawns(lightingAndSpawns);

        // 9. Gan NavMeshModifier (Not Walkable) cho Long duong & Tuong/Cay + Bake lai NavMesh
        Transform roadOnly = streetGroup.Find("Road_NotWalkable");
        Transform streetNature = streetGroup.Find("Street_Foliage");
        ApplyNavMeshModifiers(
            roadOnly != null ? roadOnly.gameObject : null,
            streetNature != null ? streetNature.gameObject : null
        );
        RebakeAllNavMeshSurfaces();

        // 10. Ap dung anh sang buoi toi am sang cho sanh rap phim
        ApplyEveningCinemaLighting();

        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(activeScene);
        Selection.activeGameObject = mapRoot;

        Debug.Log("<color=#E8B84B>[Theme3CinemaMapBuilder]</color> Da dung xong Map Theme 3 (Rap Chieu Phim) tu Assets/Prefabs/Theme 3/v3 (scale 1.0)!");
        EditorUtility.DisplayDialog(
            "Theme 3 — Cinema Map Builder",
            "Da dung xong khung Map Rap Chieu Phim buoi toi va dat san 25 cong trinh/ban ghe tu Assets/Prefabs/Theme 3/v3 (giu nguyen scale 1.0)!\n\n" +
            "- Canh trai (Sanh Bap/Hotdog): 2 May Popcorn, May Hotdog, Quay Thanh Toan, 3 Ban Dung, 3 Ban 2, 3 Sofa doi\n" +
            "- Truc giua: Phong Upgrade, Phong HR, Quay Ve/Snack + tham do & day nhung\n" +
            "- Canh phai (Lounge & Arcade): May Cola, 7 Ban Tron, Khu Gap Thu\n" +
            "- Mat tien: Via he tham do + Pho dem KennyCityPack co vach sang duong & den duong vang am\n\n" +
            "Bam Ctrl+S de luu Scene 'Theme 3' nhe!",
            "OK"
        );
    }

    [MenuItem("HappyBurger/Theme 3 (Cinema)/Clear Cinema Map", false, 61)]
    public static void ClearCinemaMap()
    {
        GameObject oldRoot = GameObject.Find(MapRootName);
        if (oldRoot == null)
        {
            EditorUtility.DisplayDialog("Theme 3 Cinema Map Builder", "Khong tim thay " + MapRootName + " trong Scene.", "OK");
            return;
        }

        Undo.DestroyObjectImmediate(oldRoot);
        RebakeAllNavMeshSurfaces();
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
    }

    [MenuItem("HappyBurger/Theme 3 (Cinema)/Apply Evening Cinema Lighting", false, 62)]
    public static void ApplyEveningCinemaLighting()
    {
        // Nen buoi toi diu sang (tim xanh nhe ben ngoai, am vang trong sanh nho Point Lights)
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = ParseHex("#4C5482");
        RenderSettings.ambientEquatorColor = ParseHex("#755B75");
        RenderSettings.ambientGroundColor = ParseHex("#3B2B44");

        Light[] lights = UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None);
        Light dirLight = null;
        foreach (Light l in lights)
        {
            if (l.type == LightType.Directional)
            {
                dirLight = l;
                break;
            }
        }
        if (dirLight != null)
        {
            Undo.RecordObject(dirLight, "Apply Evening Directional Light");
            Undo.RecordObject(dirLight.transform, "Rotate Evening Directional Light");
            dirLight.color = ParseHex("#FFE5C8");
            dirLight.intensity = 0.85f;
            dirLight.transform.rotation = Quaternion.Euler(52f, -35f, 0f);
            dirLight.shadows = LightShadows.Soft;
            dirLight.shadowStrength = 0.50f;
        }
    }

    [MenuItem("HappyBurger/Theme 3 (Cinema)/Export Current Layout Snapshot", false, 63)]
    public static void ExportCurrentLayoutSnapshot()
    {
        var scene = EditorSceneManager.GetActiveScene();
        var sb = new System.Text.StringBuilder();
        sb.AppendLine($"SCENE: {scene.name} ({scene.path})");
        sb.AppendLine("=== THEME3_CINEMA_MAP CHILDREN (DEPTH <= 4) ===");

        GameObject mapRoot = GameObject.Find(MapRootName);
        if (mapRoot != null)
        {
            DumpTransformTree(mapRoot.transform, 0, 4, sb);
        }

        string outPath = @"C:\Users\VHC\.gemini\antigravity\brain\310e4983-9df4-4beb-9f8e-c62aee704dac\scratch\Theme3_Snapshot.txt";
        System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(outPath));
        System.IO.File.WriteAllText(outPath, sb.ToString());
        Debug.Log($"<color=#E8B84B>[Theme3CinemaMapBuilder]</color> Da xuat snapshot ra: {outPath}");
        EditorUtility.DisplayDialog("Theme 3 Snapshot Exported", "Da xuat xong thong so Theme 3!\nHay quay lai chat va bao minh de minh cap nhat script dung y het.", "OK");
    }

    private static void DumpTransformTree(Transform t, int depth, int maxDepth, System.Text.StringBuilder sb)
    {
        if (depth > 0)
        {
            string indent = new string(' ', (depth - 1) * 2);
            sb.AppendLine($"{indent}{t.name} | active={t.gameObject.activeSelf} | wPos=({t.position.x:F2},{t.position.y:F2},{t.position.z:F2}) | wRot=({t.eulerAngles.x:F1},{t.eulerAngles.y:F1},{t.eulerAngles.z:F1}) | lScale=({t.localScale.x:F2},{t.localScale.y:F2},{t.localScale.z:F2})");
        }
        if (depth >= maxDepth) return;
        for (int i = 0; i < t.childCount; i++)
        {
            DumpTransformTree(t.GetChild(i), depth + 1, maxDepth, sb);
        }
    }

    // =========================================================================
    // 1. CINEMA ARCHITECTURE: FLOORS, VELVET WALLS, GOLD TRIM & 3 HALL DOORS
    // =========================================================================
    private static void BuildCinemaArchitecture(
        Transform parent,
        Material matNightGround,
        Material matLobbyFloor,
        Material matLoungeCarpet,
        Material matWallVelvet,
        Material matGoldTrim,
        Material matGoldGlow,
        Material matHallDoor,
        Material matCurtainRed)
    {
        // Nen thanh pho ban dem phu kin tam nhin camera
        CreateBox("Night_City_OuterGround", parent, new Vector3(10f, -0.12f, -4f), new Vector3(190f, 0.12f, 165f), matNightGround, false, false);

        // San di chuyen chinh co BoxCollider (bao gom Sanh Rap + Via he mat tien tu Z=-20.4 -> +15.0)
        CreateBox("Lobby_Walkable_ColliderBase", parent, new Vector3(9.5f, -0.05f, -2.7f), new Vector3(54f, 0.10f, 35.6f), matLobbyFloor, false, true);

        // San Sanh Chinh Canh Trai (X: -16.5 -> +13.5, Z: -13.5 -> +15.0)
        CreateBox("Floor_SnackLobby_Main", parent, new Vector3(-1.5f, 0.005f, 0.75f), new Vector3(30.0f, 0.02f, 28.5f), matLobbyFloor, false, false);
        // Vien chi vang Art Deco doc ranh gioi sanh
        CreateBox("Floor_GoldInlay_Center", parent, new Vector3(13.4f, 0.015f, 0.75f), new Vector3(0.26f, 0.02f, 28.5f), matGoldTrim, false, false);

        // San Khu Lounge & Arcade Canh Phai (X: +13.5 -> +35.5, Z: -13.5 -> +15.0, nang nhe 4cm)
        CreateBox("Floor_Lounge_Carpet", parent, new Vector3(24.5f, LoungeTopY * 0.5f, 0.75f), new Vector3(22.0f, LoungeTopY, 28.5f), matLoungeCarpet, false, true);
        CreateBox("Floor_Lounge_GoldTrim_S", parent, new Vector3(24.5f, LoungeTopY * 0.5f + 0.004f, -13.45f), new Vector3(22.2f, LoungeTopY + 0.008f, 0.28f), matGoldTrim, false, false);

        // Tuong bao 3 mat (Bac +Z, Tay -X, Dong +X - mo hoan toan mat Nam de Camera nhin ro)
        Transform wallGroup = CreateGroup("Cinema_Walls", parent);
        float wallH = 3.4f;
        float wallY = wallH * 0.5f;

        // Tuong Bac (Z = +15.0, X: -16.5 -> +35.5, dai 52m)
        BuildCinemaWall("Wall_North_Main", wallGroup, new Vector3(9.5f, wallY, 15.0f), new Vector3(52.4f, wallH, 0.45f), matWallVelvet, matGoldTrim);
        // Tuong Tay (X = -16.5, Z: -13.5 -> +15.0, dai 28.5m)
        BuildCinemaWall("Wall_West_Main", wallGroup, new Vector3(-16.5f, wallY, 0.75f), new Vector3(0.45f, wallH, 28.9f), matWallVelvet, matGoldTrim);
        // Tuong Dong (X = +35.5, Z: -13.5 -> +15.0, dai 28.5m)
        BuildCinemaWall("Wall_East_Main", wallGroup, new Vector3(35.5f, wallY, 0.75f), new Vector3(0.45f, wallH, 28.9f), matWallVelvet, matGoldTrim);

        // 3 Cong Phong Chieu Phim (HALL 1, HALL 2, VIP HALL) gan tren Tuong Bac (Z = 14.7)
        Transform doorsGroup = CreateGroup("Screening_Hall_Doors", parent);
        BuildHallDoor("Hall_1_Door", doorsGroup, new Vector3(-8.5f, 0f, 14.68f), matHallDoor, matCurtainRed, matGoldTrim, matGoldGlow);
        BuildHallDoor("Hall_2_Door", doorsGroup, new Vector3(9.5f, 0f, 14.68f), matHallDoor, matCurtainRed, matGoldTrim, matGoldGlow);
        BuildHallDoor("Hall_VIP_Door", doorsGroup, new Vector3(25.5f, 0f, 14.68f), matHallDoor, matCurtainRed, matGoldTrim, matGoldGlow);
    }

    private static void BuildCinemaWall(string name, Transform parent, Vector3 pos, Vector3 size, Material matWall, Material matGold)
    {
        CreateBox(name, parent, pos, size, matWall, true, true);
        // Vien vang tren dinh tuong (Art Deco crown)
        CreateBox(name + "_GoldTop", parent, new Vector3(pos.x, size.y + 0.09f, pos.z), new Vector3(size.x + 0.14f, 0.18f, size.z + 0.14f), matGold, true, false);
        // Vien chan tuong vang mong
        CreateBox(name + "_GoldBase", parent, new Vector3(pos.x, 0.12f, pos.z), new Vector3(size.x + 0.08f, 0.24f, size.z + 0.08f), matGold, false, false);
    }

    private static void BuildHallDoor(string name, Transform parent, Vector3 basePos, Material matDoor, Material matCurtain, Material matGold, Material matGlow)
    {
        Transform g = CreateGroup(name, parent);
        // Khung cua doi + rem nhung do hai ben + bang den hieu vang phat sang tren dau cua
        CreateBox("Door_Panel", g, basePos + new Vector3(0f, 1.35f, 0f), new Vector3(3.4f, 2.7f, 0.18f), matDoor, false, false);
        CreateBox("Door_CenterSeam", g, basePos + new Vector3(0f, 1.35f, -0.10f), new Vector3(0.08f, 2.65f, 0.05f), matGold, false, false);
        CreateBox("Curtain_Left", g, basePos + new Vector3(-2.05f, 1.45f, -0.08f), new Vector3(0.75f, 2.9f, 0.28f), matCurtain, false, false);
        CreateBox("Curtain_Right", g, basePos + new Vector3(2.05f, 1.45f, -0.08f), new Vector3(0.75f, 2.9f, 0.28f), matCurtain, false, false);
        CreateBox("Marquee_Frame", g, basePos + new Vector3(0f, 3.05f, -0.14f), new Vector3(4.6f, 0.56f, 0.26f), matGold, false, false);
        CreateBox("Marquee_LightStrip", g, basePos + new Vector3(0f, 3.05f, -0.28f), new Vector3(4.1f, 0.30f, 0.06f), matGlow, false, false);
    }

    // =========================================================================
    // 2. CINEMA PROPS FROM /v3 (EXACT SCALE 1.0): CARPET, STANCHIONS, POSTERS
    // =========================================================================
    private static void BuildCinemaProps(Transform parent)
    {
        GameObject redCarpetPrefab = LoadFbx(Theme3PrefabDir + "/Prop_Red_Carpet.fbx");
        GameObject stanchionPrefab = LoadFbx(Theme3PrefabDir + "/Prop_Velvet_Stanchion.fbx");
        GameObject posterPrefab = LoadFbx(Theme3PrefabDir + "/Prop_Movie_Poster.fbx");
        GameObject bannerPrefab = LoadFbx(Theme3PrefabDir + "/Prop_Cinema_Banner.fbx");
        GameObject sconcePrefab = LoadFbx(Theme3PrefabDir + "/Prop_Wall_Sconce.fbx");

        // A. Tham do VIP (Prop_Red_Carpet) trai doc 3 loi vao tu via he mat tien vao trong sanh (scale 1.0)
        Transform carpetGroup = CreateGroup("Red_Carpets", parent);
        if (redCarpetPrefab != null)
        {
            Vector3 cSize = MeasureBoundsSize(redCarpetPrefab);
            float stepZ = Mathf.Max(1.0f, Mathf.Max(cSize.x, cSize.z));
            float rotY = cSize.x > cSize.z ? 90f : 0f;

            float[] carpetLaneXs = { -10.0f, 8.5f, 22.8f };
            for (int lane = 0; lane < carpetLaneXs.Length; lane++)
            {
                float x = carpetLaneXs[lane];
                float zEnd = lane == 2 ? -10.8f : -10.5f;
                for (float z = -19.2f; z <= zEnd; z += stepZ)
                {
                    SpawnGrounded(redCarpetPrefab, $"RedCarpet_L{lane + 1}_{z:0.0}", carpetGroup, new Vector3(x, 0.03f, z), rotY, 1.0f);
                }
            }
        }

        // B. Cot day nhung phan luong xep hang (Prop_Velvet_Stanchion) hai ben loi Quay_Thanh_Toan & Quay_Ve
        Transform stanchionGroup = CreateGroup("Velvet_Stanchions", parent);
        if (stanchionPrefab != null)
        {
            Vector3 sSize = MeasureBoundsSize(stanchionPrefab);
            float step = Mathf.Max(1.2f, Mathf.Max(sSize.x, sSize.z));

            // Hang rao nhung doc loi vao Quay Thanh Toan (X = -12.4 va -7.6)
            for (float z = -18.4f; z <= -12.2f; z += step)
            {
                SpawnGrounded(stanchionPrefab, $"Stanchion_PayL_{z:0.0}", stanchionGroup, new Vector3(-12.4f, 0.025f, z), 90f, 1.0f);
                SpawnGrounded(stanchionPrefab, $"Stanchion_PayR_{z:0.0}", stanchionGroup, new Vector3(-7.6f, 0.025f, z), 90f, 1.0f);
            }
            // Hang rao nhung doc loi vao Quay Ve / Snack Take-away (X = 6.0 va 11.0)
            for (float z = -18.4f; z <= -12.2f; z += step)
            {
                SpawnGrounded(stanchionPrefab, $"Stanchion_TicketL_{z:0.0}", stanchionGroup, new Vector3(6.0f, 0.025f, z), 90f, 1.0f);
                SpawnGrounded(stanchionPrefab, $"Stanchion_TicketR_{z:0.0}", stanchionGroup, new Vector3(11.0f, 0.025f, z), 90f, 1.0f);
            }
            // Cap cot nhung hai ben cua Lounge (X = 20.2 va 25.4)
            SpawnGrounded(stanchionPrefab, "Stanchion_LoungeL", stanchionGroup, new Vector3(20.2f, 0.025f, -15.5f), 90f, 1.0f);
            SpawnGrounded(stanchionPrefab, "Stanchion_LoungeR", stanchionGroup, new Vector3(25.4f, 0.025f, -15.5f), 90f, 1.0f);
        }

        // C. Tu den Poster phim (Prop_Movie_Poster) gan doc Tuong Bac & Tuong Tay
        Transform posterGroup = CreateGroup("Movie_Posters", parent);
        if (posterPrefab != null)
        {
            float[] northPosterXs = { -14.0f, -2.5f, 3.0f, 15.8f, 20.2f, 31.8f };
            for (int i = 0; i < northPosterXs.Length; i++)
            {
                SpawnAtHeight(posterPrefab, $"Poster_North_{i + 1}", posterGroup, new Vector3(northPosterXs[i], 0.95f, 14.55f), 180f, 1.0f);
            }
            float[] westPosterZs = { 9.5f, 3.5f, -2.5f, -8.5f };
            for (int i = 0; i < westPosterZs.Length; i++)
            {
                SpawnAtHeight(posterPrefab, $"Poster_West_{i + 1}", posterGroup, new Vector3(-16.05f, 0.95f, westPosterZs[i]), 90f, 1.0f);
            }
            float[] eastPosterZs = { 6.5f, -0.5f, -7.5f };
            for (int i = 0; i < eastPosterZs.Length; i++)
            {
                SpawnAtHeight(posterPrefab, $"Poster_East_{i + 1}", posterGroup, new Vector3(35.05f, 0.95f, eastPosterZs[i]), -90f, 1.0f);
            }
        }

        // D. Den tuong vang (Prop_Wall_Sconce) doc tuong Bac, Tay, Dong
        Transform sconceGroup = CreateGroup("Wall_Sconces", parent);
        if (sconcePrefab != null)
        {
            float[] northSconceXs = { -11.5f, -5.2f, 0.2f, 6.2f, 12.8f, 18.0f, 22.4f, 29.0f, 33.8f };
            for (int i = 0; i < northSconceXs.Length; i++)
            {
                SpawnAtHeight(sconcePrefab, $"Sconce_North_{i + 1}", sconceGroup, new Vector3(northSconceXs[i], 2.15f, 14.62f), 180f, 1.0f);
            }
            float[] sideZs = { 12.0f, 6.5f, 0.5f, -5.5f, -11.0f };
            for (int i = 0; i < sideZs.Length; i++)
            {
                SpawnAtHeight(sconcePrefab, $"Sconce_West_{i + 1}", sconceGroup, new Vector3(-16.12f, 2.15f, sideZs[i]), 90f, 1.0f);
                SpawnAtHeight(sconcePrefab, $"Sconce_East_{i + 1}", sconceGroup, new Vector3(35.12f, 2.15f, sideZs[i]), -90f, 1.0f);
            }
        }

        // E. Banner Rap Chieu Phim (Prop_Cinema_Banner) noi bat o trung tam & hai ben mat tien
        Transform bannerGroup = CreateGroup("Cinema_Banners", parent);
        if (bannerPrefab != null)
        {
            SpawnGrounded(bannerPrefab, "CinemaBanner_FrontLeft", bannerGroup, new Vector3(-15.2f, 0.02f, -14.2f), 0f, 1.0f);
            SpawnGrounded(bannerPrefab, "CinemaBanner_FrontCenter", bannerGroup, new Vector3(1.5f, 0.02f, -14.2f), 0f, 1.0f);
            SpawnGrounded(bannerPrefab, "CinemaBanner_FrontRight", bannerGroup, new Vector3(34.2f, 0.02f, -14.2f), 0f, 1.0f);
        }
    }

    // =========================================================================
    // 3. NIGHTTIME CITY STREET & PLAZA (KENNY CITY PACK + LOW EVENING FOLIAGE)
    // =========================================================================
    private static void BuildNightStreetAndPlaza(
        Transform parent,
        bool hasCityColormap,
        Material matPlazaStone,
        Material matPlazaCurb,
        Material matRoadAsphalt,
        Material matStreetMetal)
    {
        // San truoc rap & Via he mat tien rong (Z: -13.5 -> -20.4)
        CreateBox("Plaza_FrontSidewalk", parent, new Vector3(9.5f, 0.015f, -16.95f), new Vector3(54.0f, 0.03f, 6.9f), matPlazaStone, false, false);
        CreateBox("Plaza_FrontCurb", parent, new Vector3(9.5f, 0.024f, -20.38f), new Vector3(54.0f, 0.048f, 0.24f), matPlazaCurb, false, false);

        // Via he phia Nam doi dien duong pho dem (Z = -25.25)
        CreateBox("Plaza_SouthSidewalk", parent, new Vector3(9.5f, 0.015f, -25.25f), new Vector3(94.0f, 0.03f, 2.0f), matPlazaStone, false, false);

        // Duong pho chinh buoi toi (Z = -22.4, KennyCityPack Y=0 chay doc truc X!)
        Transform roadGroup = CreateGroup("Road_NotWalkable", parent);
        GameObject straightPrefab = LoadFbx(CityPackDir + "/road-straight.fbx");
        GameObject crossingPrefab = LoadFbx(CityPackDir + "/road-crossing.fbx");
        GameObject lightCurvedPrefab = LoadFbx(CityPackDir + "/light-curved.fbx");
        GameObject lightSquarePrefab = LoadFbx(CityPackDir + "/light-square.fbx");
        GameObject trafficLightPrefab = LoadFbx(CityPackDir + "/traffic-light.fbx");

        float roadScale = MeasureModelUniformScale(CityPackDir + "/road-straight.fbx", TileSize, 4.0f);
        float roadY = 0.012f;

        for (int k = -10; k <= 20; k++)
        {
            float x = -17.6f + k * TileSize;
            // 3 vach sang duong doi dien 3 cong rap phim: Snack (-9.6), Ticket (+10.4), Lounge (+22.4)
            bool isCrosswalk = (k == 2 || k == 7 || k == 10);
            GameObject prefab = (isCrosswalk && crossingPrefab != null) ? crossingPrefab : straightPrefab;
            SpawnRoadTile(prefab, isCrosswalk ? $"NightRoad_Crosswalk_{k}" : $"NightRoad_{k}", roadGroup, new Vector3(x, roadY, MainRoadZ), 0f, roadScale, matRoadAsphalt);
        }

        // Den duong doc hai ben via he pho dem + den giao thong
        Transform streetProps = CreateGroup("Street_Lamps_And_Props", parent);
        float[] northLampXs = { -15.0f, -3.5f, 15.0f, 29.0f };
        for (int i = 0; i < northLampXs.Length; i++)
        {
            SpawnProp(lightCurvedPrefab, $"NightLamp_North_{i + 1}", streetProps, new Vector3(northLampXs[i], 0.03f, -19.9f), 180f, 1.8f, hasCityColormap ? null : matStreetMetal);
        }
        float[] southLampXs = { -13.0f, 2.0f, 17.0f, 32.0f };
        for (int i = 0; i < southLampXs.Length; i++)
        {
            SpawnProp(lightCurvedPrefab, $"NightLamp_South_{i + 1}", streetProps, new Vector3(southLampXs[i], 0.03f, -24.7f), 0f, 1.8f, hasCityColormap ? null : matStreetMetal);
        }
        SpawnProp(trafficLightPrefab, "NightTrafficLight_Left", streetProps, new Vector3(-6.8f, 0.03f, -19.9f), 180f, 1.7f, hasCityColormap ? null : matStreetMetal);
        SpawnProp(trafficLightPrefab, "NightTrafficLight_Right", streetProps, new Vector3(25.2f, 0.03f, -19.9f), 180f, 1.7f, hasCityColormap ? null : matStreetMetal);
        SpawnProp(lightSquarePrefab, "PlazaLamp_West", streetProps, new Vector3(-18.2f, 0.02f, -13.0f), 90f, 1.7f, hasCityColormap ? null : matStreetMetal);
        SpawnProp(lightSquarePrefab, "PlazaLamp_East", streetProps, new Vector3(37.2f, 0.02f, -13.0f), -90f, 1.7f, hasCityColormap ? null : matStreetMetal);

        // Cay canh trang tri do thi buoi toi (chi cay cao o sau rap + phia Dong, phia Nam CHI bui thap!)
        Transform foliage = CreateGroup("Street_Foliage", parent);
        GameObject[] bushes = LoadValidFbx(NaturePackDir + "/plant_bush.fbx", NaturePackDir + "/plant_bushSmall.fbx", NaturePackDir + "/plant_bushDetailed.fbx");
        GameObject[] cityTrees = LoadValidFbx(NaturePackDir + "/tree_simple_dark.fbx", NaturePackDir + "/tree_default_dark.fbx", NaturePackDir + "/tree_oak_dark.fbx");
        System.Random rng = new System.Random(3030);

        for (float x = -18f; x <= 40f; x += 6.0f)
        {
            if (bushes.Length > 0)
                SpawnGrounded(bushes[rng.Next(bushes.Length)], $"SouthCityBush_{x:0}", foliage, new Vector3(x, 0f, -27.2f), (float)(rng.NextDouble() * 360.0), 1.35f);
            if (cityTrees.Length > 0)
                SpawnGrounded(cityTrees[rng.Next(cityTrees.Length)], $"BackCityTree_{x:0}", foliage, new Vector3(x, 0f, 18.8f), (float)(rng.NextDouble() * 360.0), 2.1f);
        }
        for (float z = -10f; z <= 14f; z += 5.5f)
        {
            if (cityTrees.Length > 0)
                SpawnGrounded(cityTrees[rng.Next(cityTrees.Length)], $"EastCityTree_{z:0}", foliage, new Vector3(39.5f, 0f, z), (float)(rng.NextDouble() * 360.0), 2.0f);
        }
    }

    // =========================================================================
    // 4. ALL 25 THEME 3 MODELS FROM /v3 (EXACT SCALE 1.0, LV1 VISIBLE + LV2/3 HIDDEN)
    // =========================================================================
    private static void BuildTheme3StationsAndTables(Transform parent)
    {
        Transform countersGroup = CreateGroup("Counters_And_Rooms", parent);
        Transform machinesGroup = CreateGroup("Machines", parent);
        Transform banDungGroup = CreateGroup("Ban_Dung_Standing (x3)", parent);
        Transform ban2Group = CreateGroup("Ban_2_Tables (x3)", parent);
        Transform sofaGroup = CreateGroup("Sofa_Double (x3)", parent);
        Transform banTronGroup = CreateGroup("Ban_Tron_Lounge (x7)", parent);

        // --- A. 5 QUAY & PHONG CHUC NANG (scale 1.0 goc cua v3; Phong_Upgrade & Phong_HR quay 270° vao sanh) ---
        SpawnSingleStation("Quay_Thanh_Toan", Theme3PrefabDir + "/Quay_Thanh_Toan.fbx", countersGroup, new Vector3(-10.0f, 0f, -9.2f), 0f, 1.0f);
        SpawnSingleStation("Phong_Upgrade", Theme3PrefabDir + "/Phong_Upgrade.fbx", countersGroup, new Vector3(9.5f, 0f, 8.2f), 270f, 1.0f);
        SpawnSingleStation("Phong_HR", Theme3PrefabDir + "/Phong_HR.fbx", countersGroup, new Vector3(9.5f, 0f, 1.2f), 270f, 1.0f);
        SpawnSingleStation("Quay_Ve", Theme3PrefabDir + "/Quay_Ve.fbx", countersGroup, new Vector3(8.5f, 0f, -9.6f), 0f, 1.0f);
        SpawnSingleStation("Khu_Gap_Thu", Theme3PrefabDir + "/Khu_Gap_Thu.fbx", countersGroup, new Vector3(30.5f, LoungeTopY, 9.6f), 180f, 1.0f);

        // --- B. 4 MAY CHE BIEN (LV1 hien, LV2 & LV3 an san, scale 1.0 goc cua v3) ---
        SpawnUpgradeableStation("May_Popcorn_1", "May_Popcorn", machinesGroup, new Vector3(-12.2f, 0f, 9.6f), 0f, 1.0f);
        SpawnUpgradeableStation("May_Popcorn_2", "May_Popcorn", machinesGroup, new Vector3(-5.0f, 0f, 9.6f), 0f, 1.0f);
        SpawnUpgradeableStation("May_Hotdog", "May_Hotdog", machinesGroup, new Vector3(-2.0f, 0f, -9.2f), 0f, 1.0f);
        SpawnUpgradeableStation("May_Cola", "May_Cola", machinesGroup, new Vector3(21.0f, LoungeTopY, 9.6f), 0f, 1.0f);

        // --- C. 3 BAN DUNG (Lv1 x2 + Lv2 x1) ---
        SpawnUpgradeableStation("Ban_Dung_1", "Ban_Dung", banDungGroup, new Vector3(-12.6f, 0f, 4.4f), 0f, 1.0f);
        SpawnUpgradeableStation("Ban_Dung_2", "Ban_Dung", banDungGroup, new Vector3(-8.4f, 0f, 4.4f), 0f, 1.0f);
        SpawnUpgradeableStation("Ban_Dung_3", "Ban_Dung", banDungGroup, new Vector3(-4.2f, 0f, 4.4f), 0f, 1.0f);

        // --- D. 3 BAN 2 (chot 3 ban!) ---
        SpawnUpgradeableStation("Ban_2_1", "Ban_2", ban2Group, new Vector3(-12.4f, 0f, -0.8f), 0f, 1.0f);
        SpawnUpgradeableStation("Ban_2_2", "Ban_2", ban2Group, new Vector3(-6.2f, 0f, -0.8f), 0f, 1.0f);
        SpawnUpgradeableStation("Ban_2_3", "Ban_2", ban2Group, new Vector3(-12.4f, 0f, -5.2f), 0f, 1.0f);

        // --- E. 3 GHE SOFA DOI - BAN 4 (chot 3 ban, truc VIP giua sanh!) ---
        SpawnUpgradeableStation("Sofa_1", "Sofa", sofaGroup, new Vector3(2.2f, 0f, 6.4f), 0f, 1.0f);
        SpawnUpgradeableStation("Sofa_2", "Sofa", sofaGroup, new Vector3(2.2f, 0f, 0.4f), 0f, 1.0f);
        SpawnUpgradeableStation("Sofa_3", "Sofa", sofaGroup, new Vector3(2.2f, 0f, -5.4f), 0f, 1.0f);

        // --- F. 7 BAN TRON (3 o Lv6 + 4 o Lv7 - tren tham xanh tim Khu Lounge) ---
        SpawnUpgradeableStation("Ban_Tron_1", "Ban_Tron", banTronGroup, new Vector3(17.6f, LoungeTopY, 3.8f), 0f, 1.0f);
        SpawnUpgradeableStation("Ban_Tron_2", "Ban_Tron", banTronGroup, new Vector3(23.8f, LoungeTopY, 3.8f), 0f, 1.0f);
        SpawnUpgradeableStation("Ban_Tron_3", "Ban_Tron", banTronGroup, new Vector3(30.0f, LoungeTopY, 3.8f), 0f, 1.0f);
        SpawnUpgradeableStation("Ban_Tron_4", "Ban_Tron", banTronGroup, new Vector3(17.6f, LoungeTopY, -2.0f), 0f, 1.0f);
        SpawnUpgradeableStation("Ban_Tron_5", "Ban_Tron", banTronGroup, new Vector3(23.8f, LoungeTopY, -2.0f), 0f, 1.0f);
        SpawnUpgradeableStation("Ban_Tron_6", "Ban_Tron", banTronGroup, new Vector3(30.0f, LoungeTopY, -2.0f), 0f, 1.0f);
        SpawnUpgradeableStation("Ban_Tron_7", "Ban_Tron", banTronGroup, new Vector3(30.0f, LoungeTopY, -7.8f), 0f, 1.0f);
    }

    // =========================================================================
    // 5. WARM GOLDEN LOBBY POINT LIGHTS + EVENING STREET GLOW + SPAWN MARKERS
    // =========================================================================
    private static void BuildCinemaWarmLightsAndSpawns(Transform parent)
    {
        Transform lightsGroup = CreateGroup("Lobby_And_Street_Lights", parent);

        // Den tran vang am chieu sang ro toan bo sanh rap (lam noi bat tham do, poster & gameplay!)
        CreatePointLight("LobbyLight_ConcessionNW", lightsGroup, new Vector3(-8.5f, 5.2f, 7.5f), ParseHex("#FFD480"), 18f, 18f);
        CreatePointLight("LobbyLight_SnackSW", lightsGroup, new Vector3(-8.5f, 5.2f, -5.5f), ParseHex("#FFD480"), 18f, 18f);
        CreatePointLight("LobbyLight_CenterVIP", lightsGroup, new Vector3(4.5f, 5.5f, 1.5f), ParseHex("#FFE09E"), 20f, 20f);
        CreatePointLight("LobbyLight_TicketZone", lightsGroup, new Vector3(8.5f, 5.0f, -9.5f), ParseHex("#FFCC66"), 16f, 16f);
        CreatePointLight("LobbyLight_LoungeCenter", lightsGroup, new Vector3(23.5f, 5.5f, 1.5f), ParseHex("#FFD896"), 20f, 19f);
        CreatePointLight("LobbyLight_ArcadeGlow", lightsGroup, new Vector3(30.5f, 4.2f, 9.6f), ParseHex("#FF77DD"), 14f, 12f);

        // Anh den duong vang diu hat xuong via he & vach sang duong buoi toi
        CreatePointLight("StreetGlow_1", lightsGroup, new Vector3(-15.0f, 4.2f, -20.5f), ParseHex("#FFD27D"), 14f, 12f);
        CreatePointLight("StreetGlow_2", lightsGroup, new Vector3(-3.5f, 4.2f, -20.5f), ParseHex("#FFD27D"), 14f, 12f);
        CreatePointLight("StreetGlow_3", lightsGroup, new Vector3(15.0f, 4.2f, -20.5f), ParseHex("#FFD27D"), 14f, 12f);
        CreatePointLight("StreetGlow_4", lightsGroup, new Vector3(29.0f, 4.2f, -20.5f), ParseHex("#FFD27D"), 14f, 12f);

        // 3 moc Spawn khach (khop 3 vach sang duong & 3 dai tham do)
        Transform spawns = CreateGroup("Customer_Spawn_Markers", parent);
        CreateMarker("Spawn_Cinema_Snack", spawns, new Vector3(-10.0f, 0.05f, -19.2f));
        CreateMarker("Spawn_Cinema_Ticket", spawns, new Vector3(8.5f, 0.05f, -19.2f));
        CreateMarker("Spawn_Cinema_Lounge", spawns, new Vector3(22.8f, 0.05f, -19.2f));
    }

    // =========================================================================
    // LEGACY CLEANUP (NON-DESTRUCTIVE DISABLE WITH UNDO)
    // =========================================================================
    private static void HideLegacyThemeObjects()
    {
        string[] legacyPrefixes =
        {
            "--- ENVIRONMENT ---",
            "--- THEME2_BEACH_MAP ---",
            "Plane Khu Burger",
            "Plane Khu Cafe",
            "Wall",
            "DriveThru_System",
            "Quay lam burger",
            "Quay giao burger",
            "Quay thanh toan",
            "Quay Cafe",
            "May_Burger",
            "May_Cafe",
            "Ban_Don",
            "Ban_2",
            "Ban_4",
            "Ban_Cafe",
            "HrTable",
            "UpgradeTable",
            "Take_Away",
            "SpawnBurger",
            "Cafe_TakeAway_System",
            "Progression_System"
        };

        var activeScene = EditorSceneManager.GetActiveScene();
        foreach (GameObject rootGo in activeScene.GetRootGameObjects())
        {
            if (rootGo == null || rootGo.name == MapRootName) continue;
            foreach (string prefix in legacyPrefixes)
            {
                if (rootGo.name.Equals(prefix, StringComparison.OrdinalIgnoreCase) ||
                    rootGo.name.StartsWith(prefix + " ", StringComparison.OrdinalIgnoreCase))
                {
                    if (rootGo.activeSelf)
                    {
                        Undo.RecordObject(rootGo, "Hide Legacy Theme Object");
                        rootGo.SetActive(false);
                    }
                    break;
                }
            }
        }
    }

    // =========================================================================
    // HELPERS
    // =========================================================================
    private static void SpawnSingleStation(string name, string fbxPath, Transform parent, Vector3 pos, float rotY, float scale)
    {
        GameObject prefab = LoadFbx(fbxPath);
        if (prefab == null)
        {
            Debug.LogWarning($"[Theme3CinemaMapBuilder] Khong tim thay model: {fbxPath}");
            return;
        }
        SpawnGrounded(prefab, name, parent, pos, rotY, scale);
    }

    private static void SpawnUpgradeableStation(string objName, string prefix, Transform parent, Vector3 pos, float rotY, float scale)
    {
        GameObject container = new GameObject(objName);
        container.transform.SetParent(parent, false);
        container.transform.position = pos;
        container.transform.rotation = Quaternion.Euler(0f, rotY, 0f);

        for (int lv = 1; lv <= 3; lv++)
        {
            string path = $"{Theme3PrefabDir}/{prefix}_LV{lv}.fbx";
            GameObject prefab = LoadFbx(path);
            if (prefab == null) continue;

            GameObject child = SpawnGrounded(prefab, $"LV{lv}", container.transform, pos, rotY, scale);
            if (child != null && lv > 1)
            {
                child.SetActive(false);
            }
        }
    }

    private static GameObject SpawnGrounded(GameObject prefab, string name, Transform parent, Vector3 groundPos, float rotY, float scale)
    {
        if (prefab == null) return null;

        GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        go.name = name;
        go.transform.position = groundPos;
        go.transform.rotation = Quaternion.Euler(0f, rotY, 0f);
        go.transform.localScale = Vector3.one * scale;

        MeshRenderer[] mrs = go.GetComponentsInChildren<MeshRenderer>(true);
        if (mrs.Length > 0)
        {
            Bounds b = mrs[0].bounds;
            for (int i = 1; i < mrs.Length; i++) b.Encapsulate(mrs[i].bounds);
            float deltaY = groundPos.y - b.min.y;
            go.transform.position += new Vector3(0f, deltaY, 0f);
        }
        return go;
    }

    private static GameObject SpawnAtHeight(GameObject prefab, string name, Transform parent, Vector3 pos, float rotY, float scale)
    {
        if (prefab == null) return null;
        GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        go.name = name;
        go.transform.position = pos;
        go.transform.rotation = Quaternion.Euler(0f, rotY, 0f);
        go.transform.localScale = Vector3.one * scale;
        return go;
    }

    private static GameObject SpawnRoadTile(GameObject prefab, string name, Transform parent, Vector3 pos, float rotY, float scale, Material fallbackMat)
    {
        if (prefab == null)
        {
            return CreateBox(name, parent, pos + new Vector3(0f, 0.01f, 0f), new Vector3(TileSize, 0.02f, TileSize), fallbackMat, false, false);
        }

        GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        go.name = name;
        go.transform.position = pos;
        go.transform.rotation = Quaternion.Euler(0f, rotY, 0f);
        go.transform.localScale = Vector3.one * scale;

        MeshRenderer[] mrs = go.GetComponentsInChildren<MeshRenderer>(true);
        foreach (MeshRenderer mr in mrs)
        {
            mr.shadowCastingMode = ShadowCastingMode.Off;
            if (fallbackMat != null) mr.sharedMaterial = fallbackMat;
        }
        return go;
    }

    private static GameObject SpawnProp(GameObject prefab, string name, Transform parent, Vector3 pos, float rotY, float scale, Material fallbackMat)
    {
        if (prefab == null) return null;
        GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        go.name = name;
        go.transform.position = pos;
        go.transform.rotation = Quaternion.Euler(0f, rotY, 0f);
        go.transform.localScale = Vector3.one * scale;

        if (fallbackMat != null)
        {
            MeshRenderer[] mrs = go.GetComponentsInChildren<MeshRenderer>(true);
            foreach (MeshRenderer mr in mrs) mr.sharedMaterial = fallbackMat;
        }
        return go;
    }

    private static Vector3 MeasureBoundsSize(GameObject prefab)
    {
        if (prefab == null) return Vector3.one;
        GameObject probe = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        probe.transform.position = Vector3.zero;
        probe.transform.rotation = Quaternion.identity;
        probe.transform.localScale = Vector3.one;

        Vector3 size = Vector3.one;
        MeshRenderer[] mrs = probe.GetComponentsInChildren<MeshRenderer>(true);
        if (mrs.Length > 0)
        {
            Bounds b = mrs[0].bounds;
            for (int i = 1; i < mrs.Length; i++) b.Encapsulate(mrs[i].bounds);
            size = b.size;
        }
        UnityEngine.Object.DestroyImmediate(probe);
        return size;
    }

    private static float MeasureModelUniformScale(string assetPath, float desiredHorizontalSize, float defaultScale)
    {
        GameObject prefab = LoadFbx(assetPath);
        if (prefab == null) return defaultScale;
        Vector3 size = MeasureBoundsSize(prefab);
        float measured = Mathf.Max(size.x, size.z);
        return measured > 0.01f ? desiredHorizontalSize / measured : defaultScale;
    }

    private static void CreatePointLight(string name, Transform parent, Vector3 pos, Color col, float range, float intensity)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        Light l = go.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = col;
        l.range = range;
        l.intensity = intensity;
        l.shadows = LightShadows.None;
    }

    private static Transform CreateGroup(string name, Transform parent)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        return go.transform;
    }

    private static void CreateMarker(string name, Transform parent, Vector3 pos)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
    }

    private static GameObject CreateBox(string name, Transform parent, Vector3 pos, Vector3 scale, Material mat, bool castShadows, bool keepCollider)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        go.transform.localScale = scale;

        if (!keepCollider)
        {
            Collider col = go.GetComponent<Collider>();
            if (col != null) UnityEngine.Object.DestroyImmediate(col);
        }

        MeshRenderer mr = go.GetComponent<MeshRenderer>();
        if (mr != null)
        {
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
        }
        return go;
    }

    private static void ApplyNavMeshModifiers(params GameObject[] notWalkableRoots)
    {
        foreach (GameObject root in notWalkableRoots)
        {
            if (root == null) continue;
            NavMeshModifier mod = root.GetComponent<NavMeshModifier>();
            if (mod == null) mod = root.AddComponent<NavMeshModifier>();
            mod.overrideArea = true;
            mod.area = 1;
            mod.applyToChildren = true;
        }
    }

    private static void RebakeAllNavMeshSurfaces()
    {
        NavMeshSurface[] surfaces = UnityEngine.Object.FindObjectsByType<NavMeshSurface>(FindObjectsSortMode.None);
        foreach (NavMeshSurface s in surfaces)
        {
            if (s != null && s.isActiveAndEnabled) s.BuildNavMesh();
        }
    }

    private static bool HasCityColormapTexture()
    {
        string[] guids = AssetDatabase.FindAssets("colormap t:Texture2D", new[] { CityPackDir });
        return guids != null && guids.Length > 0;
    }

    private static Texture2D LoadFirstCityColormapTexture()
    {
        string[] guids = AssetDatabase.FindAssets("colormap t:Texture2D", new[] { CityPackDir });
        if (guids == null || guids.Length == 0) return null;
        return AssetDatabase.LoadAssetAtPath<Texture2D>(AssetDatabase.GUIDToAssetPath(guids[0]));
    }

    private static void ApplyEveningStreetFoliagePalette(GameObject foliageRoot, Material leafA, Material leafB, Material bark)
    {
        if (foliageRoot == null) return;
        foreach (MeshRenderer mr in foliageRoot.GetComponentsInChildren<MeshRenderer>(true))
        {
            if (mr == null) continue;
            Material[] shared = mr.sharedMaterials;
            if (shared == null || shared.Length == 0) continue;

            Material[] next = new Material[shared.Length];
            bool changed = false;
            Material chosenLeaf = (Mathf.Abs(mr.gameObject.name.GetHashCode()) % 2 == 0) ? leafA : leafB;

            for (int i = 0; i < shared.Length; i++)
            {
                Material src = shared[i];
                next[i] = src;
                if (src == null) continue;
                string slot = src.name.ToLowerInvariant();
                if (slot.Contains("wood") || slot.Contains("bark") || slot.Contains("nightbark"))
                {
                    if (next[i] != bark) { next[i] = bark; changed = true; }
                }
                else if (slot.Contains("leaf") || slot.Contains("grass") || slot.Contains("nightleaf"))
                {
                    if (next[i] != chosenLeaf) { next[i] = chosenLeaf; changed = true; }
                }
            }
            if (changed)
            {
                Undo.RecordObject(mr, "Style Evening Cinema Foliage");
                mr.sharedMaterials = next;
            }
        }
    }

    private static Texture2D GetOrCreateLobbyMarbleTexture(string texName, string hexA, string hexB, string hexGoldGrout)
    {
        const int size = 256;
        const int half = size / 2;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, true, false);
        Color colA = ParseHex(hexA);
        Color colB = ParseHex(hexB);
        Color colGrout = ParseHex(hexGoldGrout);

        for (int y = 0; y < size; y++)
        {
            bool top = y >= half;
            bool seamY = (y % half) < 2;
            for (int x = 0; x < size; x++)
            {
                bool right = x >= half;
                bool seamX = (x % half) < 2;
                if (seamX || seamY)
                {
                    tex.SetPixel(x, y, colGrout);
                }
                else
                {
                    float vein = 0.96f + 0.08f * Mathf.Sin((x * 0.06f) + Mathf.Sin(y * 0.045f) * 2.2f);
                    Color c = ((top == right) ? colA : colB) * vein;
                    c.a = 1f;
                    tex.SetPixel(x, y, c);
                }
            }
        }
        tex.Apply();
        return SaveAndImportProceduralTexture(texName, tex);
    }

    private static Texture2D GetOrCreateLoungeCarpetTexture(string texName, string baseHex, string patternHex, string goldAccentHex)
    {
        const int size = 256;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, true, false);
        Color baseCol = ParseHex(baseHex);
        Color patCol = ParseHex(patternHex);
        Color goldCol = ParseHex(goldAccentHex);

        for (int y = 0; y < size; y++)
        {
            int dy = Mathf.Abs((y % 64) - 32);
            for (int x = 0; x < size; x++)
            {
                int dx = Mathf.Abs((x % 64) - 32);
                int manhattan = dx + dy;
                float weave = 0.97f + 0.05f * (((x + y) & 1) == 0 ? 1f : 0f);
                Color c;
                if (Mathf.Abs(manhattan - 24) <= 1) c = goldCol;
                else if (manhattan < 22) c = patCol * weave;
                else c = baseCol * weave;
                c.a = 1f;
                tex.SetPixel(x, y, c);
            }
        }
        tex.Apply();
        return SaveAndImportProceduralTexture(texName, tex);
    }

    private static Texture2D GetOrCreateVelvetWallTexture(string texName, string baseHex)
    {
        const int size = 256;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, true, false);
        Color baseCol = ParseHex(baseHex);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                // Acoustic fluted velvet wall ribs
                float rib = 0.90f + 0.14f * Mathf.Abs(Mathf.Sin((x / 32f) * Mathf.PI));
                Color c = baseCol * rib;
                c.a = 1f;
                tex.SetPixel(x, y, c);
            }
        }
        tex.Apply();
        return SaveAndImportProceduralTexture(texName, tex);
    }

    private static Texture2D GetOrCreatePlazaPaverTexture(string texName, string baseHex)
    {
        const int size = 256;
        const int tile = 64;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, true, false);
        Color baseCol = ParseHex(baseHex);
        Color grout = baseCol * 0.72f;
        grout.a = 1f;

        for (int y = 0; y < size; y++)
        {
            int row = y / tile;
            bool seamY = (y % tile) < 2;
            int shiftX = (row % 2 == 0) ? 0 : tile / 2;
            for (int x = 0; x < size; x++)
            {
                int sx = (x + shiftX) % size;
                bool seamX = (sx % tile) < 2;
                if (seamX || seamY)
                {
                    tex.SetPixel(x, y, grout);
                }
                else
                {
                    int colIdx = sx / tile;
                    float tone = 0.95f + (((row * 7 + colIdx * 13) & 3) * 0.03f);
                    Color c = baseCol * tone;
                    c.a = 1f;
                    tex.SetPixel(x, y, c);
                }
            }
        }
        tex.Apply();
        return SaveAndImportProceduralTexture(texName, tex);
    }

    private static Texture2D SaveAndImportProceduralTexture(string texName, Texture2D sourceTex)
    {
        EnsureFolder(MatDir);
        string assetPath = $"{MatDir}/{texName}.png";
        string fullPath = System.IO.Path.GetFullPath(assetPath);
        System.IO.File.WriteAllBytes(fullPath, sourceTex.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(sourceTex);

        AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
        TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (importer != null)
        {
            importer.textureType = TextureImporterType.Default;
            importer.sRGBTexture = true;
            importer.wrapMode = TextureWrapMode.Repeat;
            importer.filterMode = FilterMode.Bilinear;
            importer.mipmapEnabled = true;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
    }

    private static Material GetOrCreateTexturedLitMaterial(string matName, Texture2D baseMap, string hexColor, float smoothness, float metallic, Vector2 tiling)
    {
        string path = $"{MatDir}/{matName}.mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");

        if (mat == null)
        {
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, path);
        }
        else if (mat.shader != shader && shader != null)
        {
            mat.shader = shader;
        }

        Color col = ParseHex(hexColor);
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", col);
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", col);
        if (mat.HasProperty("_BaseMap"))
        {
            mat.SetTexture("_BaseMap", baseMap);
            mat.SetTextureScale("_BaseMap", tiling);
        }
        if (mat.HasProperty("_MainTex"))
        {
            mat.SetTexture("_MainTex", baseMap);
            mat.SetTextureScale("_MainTex", tiling);
        }
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
        if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);

        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static GameObject LoadFbx(string assetPath)
    {
        return AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
    }

    private static GameObject[] LoadValidFbx(params string[] paths)
    {
        List<GameObject> list = new List<GameObject>();
        foreach (string p in paths)
        {
            GameObject go = LoadFbx(p);
            if (go != null) list.Add(go);
        }
        return list.ToArray();
    }

    private static Material GetOrCreateLitMaterial(string matName, string hexColor, float smoothness, float metallic = 0f)
    {
        string path = $"{MatDir}/{matName}.mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");

        if (mat == null)
        {
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, path);
        }
        else if (mat.shader != shader && shader != null)
        {
            mat.shader = shader;
        }

        Color col = ParseHex(hexColor);
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", col);
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", col);
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
        if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);

        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static Material GetOrCreateEmissiveMaterial(string matName, string baseHex, string emissiveHex, float emissiveIntensity)
    {
        Material mat = GetOrCreateLitMaterial(matName, baseHex, 0.2f);
        mat.EnableKeyword("_EMISSION");
        Color em = ParseHex(emissiveHex) * emissiveIntensity;
        if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", em);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static void EnsureFolder(string folderPath)
    {
        if (AssetDatabase.IsValidFolder(folderPath)) return;
        string[] parts = folderPath.Split('/');
        string current = parts[0];
        for (int i = 1; i < parts.Length; i++)
        {
            string next = current + "/" + parts[i];
            if (!AssetDatabase.IsValidFolder(next)) AssetDatabase.CreateFolder(current, parts[i]);
            current = next;
        }
    }

    private static Color ParseHex(string hex)
    {
        ColorUtility.TryParseHtmlString(hex, out Color c);
        return c;
    }
}
#endif
