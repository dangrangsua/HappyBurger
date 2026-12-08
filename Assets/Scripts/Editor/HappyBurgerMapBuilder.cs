#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using Unity.AI.Navigation;

/// <summary>
/// Cong cu dung Environment Map tu dong cho HappyBurger tu KennyCityPack & KennyNatureKit.
/// Chay trong Unity Menu: HappyBurger -> Build Environment Map.
/// An toan 100%: khong di chuyen Wall, DriveThru_Waypoints, DiningTable hay Progression_System.
/// </summary>
public static class HappyBurgerMapBuilder
{
    private const string EnvRootName = "--- ENVIRONMENT ---";
    private const string CityPackDir = "Assets/Import/KennyCityPack";
    private const string NaturePackDir = "Assets/Import/KennyNatureKit";
    private const string MatDir = "Assets/Material/Environment";

    // Kich thuoc 1 o duong (khop lan xe Drive-Thru ~4m va carSpacing = 3.5f)
    private const float TileSize = 4.0f;
    private const float DriveThruWestX = -17.6f;
    private const float DriveThruNorthZ = 17.6f;
    private const float MainRoadZ = -22.4f; // Dich ra ngoai them 1 o (4m) de chua khong gian mat tien / cua quan

    [MenuItem("HappyBurger/Theme 1 (Classic)/Build Environment Map", false, 10)]
    public static void BuildFullEnvironmentMap()
    {
        EnsureFolder(MatDir);
        bool hasCityColormap = HasCityColormapTexture();

        // 1. Tao / cap nhat bo Material URP phang am (style Burger Please!, khong bi choi trang)
        Material matGrass = GetOrCreateLitMaterial("Mat_Env_Grass", "#6EC44E", 0.04f);
        Material matBurgerFloor = GetOrCreateLitMaterial("Mat_Env_BurgerFloor", "#F2D29B", 0.06f);
        Material matKitchenFloor = GetOrCreateLitMaterial("Mat_Env_KitchenFloor", "#E5B975", 0.08f);
        Material matOfficeFloor = GetOrCreateLitMaterial("Mat_Env_OfficeFloor", "#ECC58A", 0.06f);
        Material matCafeFloor = GetOrCreateLitMaterial("Mat_Env_CafeFloor", "#DDA970", 0.10f);
        Material matWallBody = GetOrCreateLitMaterial("Mat_Env_WallBody", "#F2C47E", 0.05f);
        Material matWallTrim = GetOrCreateLitMaterial("Mat_Env_WallTrim", "#E04826", 0.08f);
        Material matSidewalk = GetOrCreateLitMaterial("Mat_Env_Sidewalk", "#CFC5B4", 0.05f);
        Material matSidewalkCurb = GetOrCreateLitMaterial("Mat_Env_SidewalkCurb", "#B5AA98", 0.05f);
        Material matRoadAsphalt = GetOrCreateLitMaterial("Mat_Env_RoadAsphalt", "#3E424B", 0.06f);
        Material matRoadLineWhite = GetOrCreateLitMaterial("Mat_Env_RoadLineWhite", "#F7F7F7", 0.05f);
        Material matRoadLineYellow = GetOrCreateLitMaterial("Mat_Env_RoadLineYellow", "#FFC933", 0.08f);
        Material matStreetMetal = GetOrCreateLitMaterial("Mat_Env_StreetMetal", "#565E6B", 0.25f);
        Material matDumpster = GetOrCreateLitMaterial("Mat_Env_Dumpster", "#2E7D4F", 0.15f);
        Material matConeOrange = GetOrCreateLitMaterial("Mat_Env_ConeOrange", "#FF6B1A", 0.12f);

        // 2. Xoa ban cu (neu co) de build lai sach se (ho tro Undo)
        GameObject oldRoot = GameObject.Find(EnvRootName);
        if (oldRoot != null)
        {
            Undo.DestroyObjectImmediate(oldRoot);
        }

        GameObject envRoot = new GameObject(EnvRootName);
        Undo.RegisterCreatedObjectUndo(envRoot, "Build HappyBurger Environment Map");

        Transform groundGroup = CreateGroup("01_Ground_And_Building", envRoot.transform);
        Transform roadsGroup = CreateGroup("02_Roads_DriveThru", envRoot.transform);
        Transform sidewalksGroup = CreateGroup("03_Sidewalks_Props", envRoot.transform);
        Transform natureGroup = CreateGroup("04_Nature_Trees", envRoot.transform);

        // 3. Bo tri Nen co + San trong quan + Vien dinh tuong
        BuildGroundAndBuildingStyling(
            groundGroup,
            matGrass, matBurgerFloor, matKitchenFloor, matOfficeFloor, matCafeFloor,
            matWallBody, matWallTrim
        );

        // 4. Do kich thuoc thuc cua tile duong KenneyCityPack va trai duong Drive-Thru + Duong chinh
        float cityRoadScale = MeasureModelUniformScale(CityPackDir + "/road-straight.fbx", TileSize, 4.0f);
        BuildRoadsAndDriveThru(
            roadsGroup,
            cityRoadScale,
            hasCityColormap,
            matRoadAsphalt, matRoadLineWhite, matRoadLineYellow,
            matStreetMetal, matDumpster, matConeOrange
        );

        // 5. Trai Via he mat tien, Loi vao Cafe, Den duong, Chau cay
        BuildSidewalksAndProps(
            sidewalksGroup,
            hasCityColormap,
            matSidewalk, matSidewalkCurb, matStreetMetal, matDumpster, matConeOrange
        );

        // 6. Xep Cay coi, Bui co, Hoa, Hang rao tu KennyNatureKit (chong che Camera Tay-Nam)
        BuildNatureAndGarden(natureGroup);

        // 7. Gan NavMeshModifier (Not Walkable) cho Long duong & Cay coi + Bake lai NavMesh
        ApplyNavMeshModifiers(roadsGroup.gameObject, natureGroup.gameObject);
        RebakeAllNavMeshSurfaces();

        // 8. Ap dung Lighting am ap kieu Burger Please!
        ApplyWarmToonLighting();

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Selection.activeGameObject = envRoot;

        string colormapHint = hasCityColormap
            ? "Da phat hien colormap.png trong KennyCityPack -> giu nguyen texture goc."
            : "Luu y: Chua thay Assets/Import/KennyCityPack/Textures/colormap.png nen da gan tam Material nhua duong & vach ke. Copy them colormap.png vao thu muc do roi chay lai neu muon dung texture goc cua Kenney!";

        Debug.Log($"<color=#4CE04C>[HappyBurgerMapBuilder]</color> Da dung xong Environment Map! {colormapHint}");
        EditorUtility.DisplayDialog(
            "HappyBurger Map Builder",
            "Da xep xong map (Nen co, San quan, Vien tuong, Duong Drive-Thru, Duong chinh, Via he, Cay coi & Lighting)!\n\n" +
            colormapHint +
            "\n\nBan co the bam Ctrl+S de luu Scene hoac vao HappyBurger -> Clear Environment Map de xoa.",
            "OK"
        );
    }

    [MenuItem("HappyBurger/Theme 1 (Classic)/Clear Environment Map", false, 11)]
    public static void ClearEnvironmentMap()
    {
        GameObject oldRoot = GameObject.Find(EnvRootName);
        if (oldRoot == null)
        {
            EditorUtility.DisplayDialog("HappyBurger Map Builder", "Khong tim thay " + EnvRootName + " trong Scene.", "OK");
            return;
        }

        Undo.DestroyObjectImmediate(oldRoot);
        RebakeAllNavMeshSurfaces();
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("<color=#FFC933>[HappyBurgerMapBuilder]</color> Da xoa --- ENVIRONMENT --- khoi Scene.");
    }

    [MenuItem("HappyBurger/Theme 1 (Classic)/Apply Warm Toon Lighting Only", false, 12)]
    public static void ApplyWarmToonLighting()
    {
        // Gradient Ambient am ap -> bong do khong bi den xam
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = ParseHex("#DCEEFF");
        RenderSettings.ambientEquatorColor = ParseHex("#FFE8C2");
        RenderSettings.ambientGroundColor = ParseHex("#D4A373");

        Light[] lights = UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None);
        foreach (Light l in lights)
        {
            if (l.type == LightType.Directional)
            {
                Undo.RecordObject(l, "Apply Warm Directional Light");
                Undo.RecordObject(l.transform, "Rotate Warm Directional Light");
                l.color = ParseHex("#FFF5DF");
                l.intensity = 0.95f;
                l.transform.rotation = Quaternion.Euler(50f, -35f, 0f);
                l.shadows = LightShadows.Soft;
                l.shadowStrength = 0.55f;
                break;
            }
        }
    }

    // =========================================================================
    // 1. GROUND, FLOOR & WALL STYLING
    // =========================================================================
    private static void BuildGroundAndBuildingStyling(
        Transform parent,
        Material matGrass,
        Material matBurgerFloor,
        Material matKitchenFloor,
        Material matOfficeFloor,
        Material matCafeFloor,
        Material matWallBody,
        Material matWallTrim)
    {
        // Nen co rong lon phu kin tam nhin camera (Y = -0.06)
        CreateBox("Grass_Outer_Backdrop", parent, new Vector3(10f, -0.11f, 0f), new Vector3(180f, 0.10f, 160f), matGrass, false, false);

        // Chuyen 2 Plane goc sang mau co de phan ria thua ngoai tuong hoa vao co,
        // giu nguyen Collider & NavMesh cua scene goc!
        ApplyMaterialToNamedObject("Plane Khu Burger", matGrass);
        ApplyMaterialToNamedObject("Plane Khu Cafe", matGrass);

        // San trong nha hang (Y = 0.01, khong gay Z-fighting, khong Collider de khong can NavMesh/Physics)
        CreateBox("Floor_Burger_Main", parent, new Vector3(0f, 0.006f, 0.75f), new Vector3(30.0f, 0.02f, 28.5f), matBurgerFloor, false, false);
        CreateBox("Floor_Kitchen_Zone", parent, new Vector3(-7.4f, 0.012f, 10.6f), new Vector3(15.0f, 0.02f, 8.6f), matKitchenFloor, false, false);
        CreateBox("Floor_Office_HR_Upgrade", parent, new Vector3(12.5f, 0.012f, 7.0f), new Vector3(4.9f, 0.02f, 15.8f), matOfficeFloor, false, false);
        CreateBox("Floor_Cafe_Main", parent, new Vector3(25.0f, 0.006f, 0.75f), new Vector3(20.0f, 0.02f, 28.5f), matCafeFloor, false, false);

        // Style toan bo Wall trong scene + them thanh vien do-cam tren noc tuong
        Transform trimParent = CreateGroup("Wall_TopTrims", parent);
        MeshRenderer[] allRenderers = UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None);
        int wallCount = 0;
        foreach (MeshRenderer mr in allRenderers)
        {
            if (mr == null) continue;
            string n = mr.gameObject.name;
            if (!n.StartsWith("Wall", StringComparison.OrdinalIgnoreCase)) continue;
            if (mr.transform.IsChildOf(parent)) continue;

            Undo.RecordObject(mr, "Style Restaurant Wall");
            mr.sharedMaterial = matWallBody;

            Bounds b = mr.bounds;
            if (b.size.y >= 1.2f && (b.size.x >= 0.8f || b.size.z >= 0.8f))
            {
                Vector3 capPos = new Vector3(b.center.x, b.max.y + 0.06f, b.center.z);
                Vector3 capSize = new Vector3(b.size.x + 0.08f, 0.14f, b.size.z + 0.08f);
                CreateBox($"WallTrim_{++wallCount}", trimParent, capPos, capSize, matWallTrim, true, false);
            }
        }
    }

    // =========================================================================
    // 2. ROADS & DRIVE-THRU LANE (KENNY CITY PACK)
    // =========================================================================
    private static void BuildRoadsAndDriveThru(
        Transform parent,
        float roadScale,
        bool hasCityColormap,
        Material matRoadAsphalt,
        Material matLineWhite,
        Material matLineYellow,
        Material matStreetMetal,
        Material matDumpster,
        Material matConeOrange)
    {
        GameObject straightPrefab = LoadFbx(CityPackDir + "/road-straight.fbx");
        GameObject bendPrefab = LoadFbx(CityPackDir + "/road-bend.fbx");
        GameObject intersectPrefab = LoadFbx(CityPackDir + "/road-intersection.fbx");
        GameObject crossingPrefab = LoadFbx(CityPackDir + "/road-crossing.fbx");
        GameObject signWarnPrefab = LoadFbx(CityPackDir + "/road-sign-warning.fbx");
        GameObject signStopPrefab = LoadFbx(CityPackDir + "/road-sign-stop.fbx");
        GameObject conePrefab = LoadFbx(CityPackDir + "/construction-cone.fbx");
        GameObject trafficLightPrefab = LoadFbx(CityPackDir + "/traffic-light.fbx");

        Transform tileGroup = CreateGroup("Road_Tiles", parent);
        Transform markGroup = CreateGroup("Road_Markings", parent);

        float roadY = 0.015f;

        // A. Goc cua 90 do Tay-Bac (-17.6, +17.6): noi nhanh Bac (+X) voi nhanh Tay (-Z)
        SpawnRoadTile(bendPrefab, "DT_Corner_NW", tileGroup, new Vector3(DriveThruWestX, roadY, DriveThruNorthZ), 90f, roadScale, hasCityColormap ? null : matRoadAsphalt);

        // B. Nhanh Drive-Thru Bac (chay doc truc X tai Z = +17.6 -> Kenney road-straight chay truc X o Y=0)
        for (int i = 1; i <= 14; i++)
        {
            float x = DriveThruWestX + i * TileSize;
            SpawnRoadTile(straightPrefab, $"DT_North_{i:00}", tileGroup, new Vector3(x, roadY, DriveThruNorthZ), 0f, roadScale, hasCityColormap ? null : matRoadAsphalt);

            if (!hasCityColormap)
            {
                CreateBox($"DT_NorthDash_{i:00}", markGroup, new Vector3(x, 0.042f, DriveThruNorthZ), new Vector3(1.5f, 0.01f, 0.22f), matLineWhite, false, false);
            }
        }

        // C. Nhanh Drive-Thru Tay (chay doc truc Z tai X = -17.6 -> xoay Y=90, keo dai xuong Z = -18.4 de noi vao nga ba Z = -22.4)
        for (int i = 1; i <= 9; i++)
        {
            float z = DriveThruNorthZ - i * TileSize;
            SpawnRoadTile(straightPrefab, $"DT_West_{i:00}", tileGroup, new Vector3(DriveThruWestX, roadY, z), 90f, roadScale, hasCityColormap ? null : matRoadAsphalt);

            if (!hasCityColormap && Mathf.Abs(z - 9.01f) > 2.2f)
            {
                CreateBox($"DT_WestDash_{i:00}", markGroup, new Vector3(DriveThruWestX, 0.042f, z), new Vector3(0.22f, 0.01f, 1.5f), matLineWhite, false, false);
            }
        }

        // Khung vang dung xe truoc cua so DriveThru_WindowZone (X = -17.6, Z = 9.01)
        CreateBox("DT_Window_StopLine_Top", markGroup, new Vector3(DriveThruWestX, 0.05f, 10.9f), new Vector3(2.8f, 0.01f, 0.28f), matLineYellow, false, false);
        CreateBox("DT_Window_StopLine_Bot", markGroup, new Vector3(DriveThruWestX, 0.05f, 7.1f), new Vector3(2.8f, 0.01f, 0.28f), matLineYellow, false, false);
        CreateBox("DT_Window_StopLine_Left", markGroup, new Vector3(DriveThruWestX - 1.3f, 0.05f, 9.0f), new Vector3(0.24f, 0.01f, 3.8f), matLineYellow, false, false);
        CreateBox("DT_Window_StopLine_Right", markGroup, new Vector3(DriveThruWestX + 1.3f, 0.05f, 9.0f), new Vector3(0.24f, 0.01f, 3.8f), matLineYellow, false, false);

        // D. Nga ba chu T tai (-17.6, -18.4) noi Drive-Thru ra Duong Chinh (Y=0 mo -X, +X, +Z)
        SpawnRoadTile(intersectPrefab, "MainRoad_TJunction", tileGroup, new Vector3(DriveThruWestX, roadY, MainRoadZ), 0f, roadScale, hasCityColormap ? null : matRoadAsphalt);

        // E. Duong Chinh mat tien (chay doc truc X tai Z = -18.4 -> Y=0)
        for (int k = -8; k <= 20; k++)
        {
            if (k == 0) continue; // Da dat T-Junction
            float x = DriveThruWestX + k * TileSize;

            // Dat vach qua duong (road-crossing) truoc cua Burger (k=2 -> -9.6), TakeAway (k=7 -> +10.4), Cafe (k=10 -> +22.4)
            bool isCrosswalk = (k == 2 || k == 7 || k == 10);
            GameObject prefab = isCrosswalk && crossingPrefab != null ? crossingPrefab : straightPrefab;
            SpawnRoadTile(prefab, isCrosswalk ? $"MainRoad_Crosswalk_{k}" : $"MainRoad_{k}", tileGroup, new Vector3(x, roadY, MainRoadZ), 0f, roadScale, hasCityColormap ? null : matRoadAsphalt);

            if (!hasCityColormap)
            {
                if (isCrosswalk)
                {
                    for (int s = -2; s <= 2; s++)
                    {
                        CreateBox($"CrossStripe_{k}_{s}", markGroup, new Vector3(x + s * 0.62f, 0.042f, MainRoadZ), new Vector3(0.32f, 0.01f, 3.1f), matLineWhite, false, false);
                    }
                }
                else
                {
                    CreateBox($"MainRoad_Dash_{k}", markGroup, new Vector3(x, 0.042f, MainRoadZ), new Vector3(1.6f, 0.01f, 0.24f), matLineWhite, false, false);
                }
            }
        }

        // Bien bao + Coc tieu + Den giao thong quanh Drive-Thru & Nga ba
        float propScale = 1.6f;
        SpawnProp(signWarnPrefab, "Sign_DriveThru_Entry", parent, new Vector3(14.5f, 0.01f, 15.3f), 180f, propScale, hasCityColormap ? null : matConeOrange);
        SpawnProp(signStopPrefab, "Sign_DriveThru_Window", parent, new Vector3(-15.5f, 0.01f, 6.2f), -90f, propScale, hasCityColormap ? null : matConeOrange);
        SpawnProp(conePrefab, "Cone_DT_1", parent, new Vector3(-15.4f, 0.01f, 15.3f), 0f, 1.4f, hasCityColormap ? null : matConeOrange);
        SpawnProp(conePrefab, "Cone_DT_2", parent, new Vector3(-15.4f, 0.01f, 13.8f), 20f, 1.4f, hasCityColormap ? null : matConeOrange);
        SpawnProp(trafficLightPrefab, "TrafficLight_TJunction", parent, new Vector3(-14.9f, 0.01f, -19.8f), 180f, 1.7f, hasCityColormap ? null : matStreetMetal);
    }

    // =========================================================================
    // 3. SIDEWALKS, STREET LAMPS & SERVICE PROPS
    // =========================================================================
    private static void BuildSidewalksAndProps(
        Transform parent,
        bool hasCityColormap,
        Material matSidewalk,
        Material matSidewalkCurb,
        Material matStreetMetal,
        Material matDumpster,
        Material matConeOrange)
    {
        // San hien + Via he mat tien rong (tu Z = -13.5 ra toi mep duong Z = -20.4 -> du 6.9m de sau them tuong/cua/mai hien!)
        // Khong gan Collider de tranh gay vap chan AI (AI di tren NavMesh cua Plane goc)
        CreateBox("Sidewalk_FrontMain", parent, new Vector3(10.5f, 0.022f, -16.95f), new Vector3(51.4f, 0.044f, 6.9f), matSidewalk, false, false);
        CreateBox("Sidewalk_FrontCurb", parent, new Vector3(10.5f, 0.028f, -20.38f), new Vector3(51.4f, 0.056f, 0.24f), matSidewalkCurb, false, false);

        // Dai via he doi dien phia Nam duong chinh (Z = -25.25)
        CreateBox("Sidewalk_SouthStrip", parent, new Vector3(10.5f, 0.022f, -25.25f), new Vector3(88f, 0.044f, 1.8f), matSidewalk, false, false);

        // Loi da buoc dao (path_stone) tu cua Khu Cafe ra vach qua duong
        GameObject stonePathPrefab = LoadFbx(NaturePackDir + "/path_stone.fbx");
        if (stonePathPrefab != null)
        {
            for (int i = 0; i < 4; i++)
            {
                SpawnProp(stonePathPrefab, $"Cafe_StonePath_{i + 1}", parent, new Vector3(21.6f, 0.05f, -15.2f - i * 1.35f), i * 35f, 1.5f, null);
            }
        }

        // Den duong doc via he mat tien & Drive-Thru
        GameObject lightCurvedPrefab = LoadFbx(CityPackDir + "/light-curved.fbx");
        GameObject lightSquarePrefab = LoadFbx(CityPackDir + "/light-square.fbx");
        GameObject dumpsterPrefab = LoadFbx(CityPackDir + "/dumpster.fbx");
        GameObject elecPolePrefab = LoadFbx(CityPackDir + "/electricity-pole.fbx");

        float[] frontLampXs = { -6.0f, 6.0f, 18.0f, 30.0f };
        for (int i = 0; i < frontLampXs.Length; i++)
        {
            SpawnProp(lightCurvedPrefab, $"StreetLamp_Front_{i + 1}", parent, new Vector3(frontLampXs[i], 0.04f, -20.0f), 180f, 1.75f, hasCityColormap ? null : matStreetMetal);
        }

        // Den duong ben phia Nam (quay vao trong duong, khong che tam nhin)
        float[] southLampXs = { -12.0f, 2.0f, 16.0f, 32.0f };
        for (int i = 0; i < southLampXs.Length; i++)
        {
            SpawnProp(lightCurvedPrefab, $"StreetLamp_South_{i + 1}", parent, new Vector3(southLampXs[i], 0.04f, -24.6f), 0f, 1.75f, hasCityColormap ? null : matStreetMetal);
        }

        // Den vuong goc san vuon Cafe
        SpawnProp(lightSquarePrefab, "CafeLamp_1", parent, new Vector3(36.2f, 0.02f, -12.0f), -90f, 1.6f, hasCityColormap ? null : matStreetMetal);
        SpawnProp(lightSquarePrefab, "CafeLamp_2", parent, new Vector3(36.2f, 0.02f, 4.0f), -90f, 1.6f, hasCityColormap ? null : matStreetMetal);

        // Goc ky thuat sau lung quan (Dong-Bac): Thung rac cong nghiep + Cot dien
        SpawnProp(dumpsterPrefab, "Back_Dumpster_1", parent, new Vector3(36.8f, 0.01f, 12.8f), 90f, 1.7f, hasCityColormap ? null : matDumpster);
        SpawnProp(dumpsterPrefab, "Back_Dumpster_2", parent, new Vector3(36.8f, 0.01f, 10.6f), 90f, 1.7f, hasCityColormap ? null : matDumpster);
        SpawnProp(elecPolePrefab, "Back_ElectricityPole_1", parent, new Vector3(37.5f, 0.01f, 20.5f), 0f, 1.8f, hasCityColormap ? null : matStreetMetal);
        SpawnProp(elecPolePrefab, "Back_ElectricityPole_2", parent, new Vector3(12.0f, 0.01f, 20.5f), 0f, 1.8f, hasCityColormap ? null : matStreetMetal);

        // Tan dung chau cay / chau hoa co san trong project dat hai ben cua quan (chua rong cho cua mat tien)
        GameObject flowerPot = LoadFbx("Assets/Import/Stylized Low Poly Coffee Shop Props Pack – Free/Prefabs/Flower_Pot.prefab");
        GameObject plant05 = LoadFbx("Assets/Import/ithappy/Cute_Furniture_Free/Prefabs/Plants/Plants_05.prefab");
        if (flowerPot != null)
        {
            SpawnProp(flowerPot, "Entrance_FlowerPot_BurgerL", parent, new Vector3(-13.8f, 0.04f, -15.4f), 0f, 1.1f, null);
            SpawnProp(flowerPot, "Entrance_FlowerPot_BurgerR", parent, new Vector3(-9.2f, 0.04f, -15.4f), 25f, 1.1f, null);
            SpawnProp(flowerPot, "Entrance_FlowerPot_CafeL", parent, new Vector3(19.2f, 0.04f, -15.4f), 10f, 1.1f, null);
            SpawnProp(flowerPot, "Entrance_FlowerPot_CafeR", parent, new Vector3(24.0f, 0.04f, -15.4f), -15f, 1.1f, null);
        }
        if (plant05 != null)
        {
            SpawnProp(plant05, "Entrance_Plant_TakeAway", parent, new Vector3(13.6f, 0.04f, -15.4f), 0f, 1.0f, null);
        }
    }

    // =========================================================================
    // 4. TREES, BUSHES, FLOWERS & FENCES (KENNY NATURE KIT)
    // =========================================================================
    private static void BuildNatureAndGarden(Transform parent)
    {
        System.Random rng = new System.Random(2026);

        GameObject[] tallTrees = LoadValidFbx(
            NaturePackDir + "/tree_oak.fbx",
            NaturePackDir + "/tree_detailed.fbx",
            NaturePackDir + "/tree_default.fbx",
            NaturePackDir + "/tree_pineRoundA.fbx",
            NaturePackDir + "/tree_pineRoundB.fbx",
            NaturePackDir + "/tree_simple.fbx"
        );
        GameObject[] autumnTrees = LoadValidFbx(
            NaturePackDir + "/tree_default_fall.fbx",
            NaturePackDir + "/tree_oak_fall.fbx",
            NaturePackDir + "/tree_simple_fall.fbx"
        );
        GameObject[] bushes = LoadValidFbx(
            NaturePackDir + "/plant_bush.fbx",
            NaturePackDir + "/plant_bushSmall.fbx",
            NaturePackDir + "/plant_bushDetailed.fbx",
            NaturePackDir + "/plant_bushLarge.fbx"
        );
        GameObject[] grasses = LoadValidFbx(
            NaturePackDir + "/grass.fbx",
            NaturePackDir + "/grass_large.fbx",
            NaturePackDir + "/grass_leafs.fbx"
        );
        GameObject[] flowers = LoadValidFbx(
            NaturePackDir + "/flower_yellowA.fbx",
            NaturePackDir + "/flower_yellowB.fbx",
            NaturePackDir + "/flower_redA.fbx",
            NaturePackDir + "/flower_redB.fbx",
            NaturePackDir + "/flower_purpleA.fbx"
        );
        GameObject[] rocks = LoadValidFbx(
            NaturePackDir + "/rock_smallA.fbx",
            NaturePackDir + "/rock_smallB.fbx",
            NaturePackDir + "/rock_smallC.fbx",
            NaturePackDir + "/rock_smallFlatA.fbx"
        );
        GameObject fencePlanks = LoadFbx(NaturePackDir + "/fence_planks.fbx");
        GameObject fenceLow = LoadFbx(NaturePackDir + "/fence_simpleLow.fbx");

        Transform backWoods = CreateGroup("Trees_North_And_East", parent);
        Transform cafeGarden = CreateGroup("Cafe_Side_Garden", parent);
        Transform foregroundLow = CreateGroup("Foreground_Low_Foliage", parent);

        // A. Rung cay cao phia Bac (sau lan Drive-Thru, Z: 21.5 -> 33, X: -26 -> +50) - KHONG che Camera!
        for (float x = -25f; x <= 49f; x += 5.2f)
        {
            for (int row = 0; row < 2; row++)
            {
                float jitterX = (float)(rng.NextDouble() * 2.2 - 1.1);
                float z = 22.0f + row * 5.2f + (float)(rng.NextDouble() * 1.8);
                GameObject treePrefab = (rng.NextDouble() < 0.22 && autumnTrees.Length > 0)
                    ? autumnTrees[rng.Next(autumnTrees.Length)]
                    : (tallTrees.Length > 0 ? tallTrees[rng.Next(tallTrees.Length)] : null);
                float scale = 2.1f + (float)rng.NextDouble() * 0.85f;
                SpawnProp(treePrefab, $"NorthTree_{x:0}_{row}", backWoods, new Vector3(x + jitterX, 0f, z), (float)(rng.NextDouble() * 360.0), scale, null);

                // Bui cay & co duoi tan
                if (bushes.Length > 0 && rng.NextDouble() < 0.65)
                {
                    SpawnProp(bushes[rng.Next(bushes.Length)], $"NorthBush_{x:0}_{row}", backWoods, new Vector3(x + jitterX + 1.4f, 0f, z - 1.4f), (float)(rng.NextDouble() * 360.0), 1.6f + (float)rng.NextDouble() * 0.6f, null);
                }
            }
        }

        // B. Rung cay ben Dong (sau khu Cafe, X: 40.5 -> 52, Z: -13 -> +15)
        for (float z = -12f; z <= 14f; z += 4.8f)
        {
            for (int col = 0; col < 2; col++)
            {
                float x = 42.0f + col * 5.0f + (float)(rng.NextDouble() * 1.8);
                float jitterZ = (float)(rng.NextDouble() * 1.8 - 0.9);
                GameObject treePrefab = (rng.NextDouble() < 0.25 && autumnTrees.Length > 0)
                    ? autumnTrees[rng.Next(autumnTrees.Length)]
                    : (tallTrees.Length > 0 ? tallTrees[rng.Next(tallTrees.Length)] : null);
                float scale = 2.0f + (float)rng.NextDouble() * 0.8f;
                SpawnProp(treePrefab, $"EastTree_{z:0}_{col}", backWoods, new Vector3(x, 0f, z + jitterZ), (float)(rng.NextDouble() * 360.0), scale, null);
            }
        }

        // C. Goc san vuon Cafe (X: 36 -> 40, Z: -12 -> +6): Hang rao go + hoa + 2 cay vua
        if (fencePlanks != null)
        {
            for (float z = -11f; z <= 6f; z += 2.2f)
            {
                SpawnProp(fencePlanks, $"CafeFence_E_{z:0}", cafeGarden, new Vector3(40.2f, 0f, z), 90f, 2.2f, null);
            }
        }
        for (int i = 0; i < 10; i++)
        {
            float fx = 36.4f + (float)(rng.NextDouble() * 3.0);
            float fz = -11.0f + i * 1.7f;
            if (flowers.Length > 0)
                SpawnProp(flowers[rng.Next(flowers.Length)], $"CafeFlower_{i}", cafeGarden, new Vector3(fx, 0f, fz), (float)(rng.NextDouble() * 360.0), 1.9f, null);
            if (bushes.Length > 0 && i % 2 == 0)
                SpawnProp(bushes[rng.Next(bushes.Length)], $"CafeBush_{i}", cafeGarden, new Vector3(38.8f, 0f, fz), (float)(rng.NextDouble() * 360.0), 1.4f, null);
        }

        // D. Mat tien & phia Tay gan Camera (Z < -26.5 va X < -21.5): CHI dung do thap (khong che Camera!)
        if (fenceLow != null)
        {
            for (float x = -14f; x <= 38f; x += 4.4f)
            {
                SpawnProp(fenceLow, $"SouthFence_{x:0}", foregroundLow, new Vector3(x, 0f, -27.0f), 0f, 2.1f, null);
            }
        }

        // Bui co, hoa, da nho doc bo Nam duong chinh (Z: -28 -> -35)
        for (int i = 0; i < 28; i++)
        {
            float x = -28f + i * 2.7f + (float)(rng.NextDouble() * 1.4 - 0.7);
            float z = -28.2f - (float)(rng.NextDouble() * 5.5);
            if (bushes.Length > 0 && i % 3 == 0)
                SpawnProp(bushes[rng.Next(bushes.Length)], $"SouthBush_{i}", foregroundLow, new Vector3(x, 0f, z), (float)(rng.NextDouble() * 360.0), 1.35f + (float)rng.NextDouble() * 0.4f, null);
            if (flowers.Length > 0)
                SpawnProp(flowers[rng.Next(flowers.Length)], $"SouthFlower_{i}", foregroundLow, new Vector3(x + 0.9f, 0f, z + 0.6f), (float)(rng.NextDouble() * 360.0), 1.8f, null);
            if (grasses.Length > 0 && i % 2 == 0)
                SpawnProp(grasses[rng.Next(grasses.Length)], $"SouthGrass_{i}", foregroundLow, new Vector3(x - 0.7f, 0f, z - 0.5f), (float)(rng.NextDouble() * 360.0), 1.7f, null);
            if (rocks.Length > 0 && i % 5 == 0)
                SpawnProp(rocks[rng.Next(rocks.Length)], $"SouthRock_{i}", foregroundLow, new Vector3(x + 0.4f, 0f, z - 1.1f), (float)(rng.NextDouble() * 360.0), 1.4f, null);
        }

        // Bo Tay ngoai lan Drive-Thru (X: -22 -> -30, Z: -16 -> +18): chi bui + hoa + cay nho o phia Bac (Z > 8)
        for (float z = -16f; z <= 18f; z += 3.6f)
        {
            float x = -22.2f - (float)(rng.NextDouble() * 4.5);
            if (z > 8f && tallTrees.Length > 0)
            {
                // Phia xa Camera (Bac-Tay) dat vai cay cao tao khung
                SpawnProp(tallTrees[rng.Next(tallTrees.Length)], $"WestNorthTree_{z:0}", backWoods, new Vector3(x - 2.0f, 0f, z), (float)(rng.NextDouble() * 360.0), 2.1f, null);
            }
            if (bushes.Length > 0)
                SpawnProp(bushes[rng.Next(bushes.Length)], $"WestBush_{z:0}", foregroundLow, new Vector3(x, 0f, z), (float)(rng.NextDouble() * 360.0), 1.45f, null);
            if (flowers.Length > 0)
                SpawnProp(flowers[rng.Next(flowers.Length)], $"WestFlower_{z:0}", foregroundLow, new Vector3(x + 1.1f, 0f, z + 0.8f), (float)(rng.NextDouble() * 360.0), 1.8f, null);
        }
    }

    // =========================================================================
    // 5. NAVMESH HELPERS
    // =========================================================================
    private static void ApplyNavMeshModifiers(params GameObject[] notWalkableRoots)
    {
        foreach (GameObject root in notWalkableRoots)
        {
            if (root == null) continue;
            NavMeshModifier mod = root.GetComponent<NavMeshModifier>();
            if (mod == null) mod = root.AddComponent<NavMeshModifier>();
            mod.overrideArea = true;
            mod.area = 1; // 1 = Not Walkable
            mod.applyToChildren = true;
        }
    }

    private static void RebakeAllNavMeshSurfaces()
    {
        NavMeshSurface[] surfaces = UnityEngine.Object.FindObjectsByType<NavMeshSurface>(FindObjectsSortMode.None);
        foreach (NavMeshSurface s in surfaces)
        {
            if (s != null && s.isActiveAndEnabled)
            {
                s.BuildNavMesh();
            }
        }
    }

    // =========================================================================
    // UTILITY HELPERS
    // =========================================================================
    private static Transform CreateGroup(string name, Transform parent)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        return go.transform;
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
            if (fallbackMat != null)
            {
                mr.sharedMaterial = fallbackMat;
            }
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
            foreach (MeshRenderer mr in mrs)
            {
                mr.sharedMaterial = fallbackMat;
            }
        }
        return go;
    }

    private static float MeasureModelUniformScale(string assetPath, float desiredHorizontalSize, float defaultScale)
    {
        GameObject prefab = LoadFbx(assetPath);
        if (prefab == null) return defaultScale;

        GameObject probe = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        probe.transform.position = Vector3.zero;
        probe.transform.rotation = Quaternion.identity;
        probe.transform.localScale = Vector3.one;

        MeshRenderer[] mrs = probe.GetComponentsInChildren<MeshRenderer>(true);
        float scale = defaultScale;
        if (mrs.Length > 0)
        {
            Bounds b = mrs[0].bounds;
            for (int i = 1; i < mrs.Length; i++) b.Encapsulate(mrs[i].bounds);
            float measured = Mathf.Max(b.size.x, b.size.z);
            if (measured > 0.01f)
            {
                scale = desiredHorizontalSize / measured;
            }
        }

        UnityEngine.Object.DestroyImmediate(probe);
        return scale;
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

    private static bool HasCityColormapTexture()
    {
        string[] guids = AssetDatabase.FindAssets("colormap t:Texture2D", new[] { CityPackDir });
        return guids != null && guids.Length > 0;
    }

    private static void ApplyMaterialToNamedObject(string objName, Material mat)
    {
        GameObject go = GameObject.Find(objName);
        if (go == null) return;
        MeshRenderer mr = go.GetComponent<MeshRenderer>();
        if (mr != null)
        {
            Undo.RecordObject(mr, "Update Floor Material");
            mr.sharedMaterial = mat;
        }
    }

    private static Material GetOrCreateLitMaterial(string matName, string hexColor, float smoothness)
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
        if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0f);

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
            if (!AssetDatabase.IsValidFolder(next))
            {
                AssetDatabase.CreateFolder(current, parts[i]);
            }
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
