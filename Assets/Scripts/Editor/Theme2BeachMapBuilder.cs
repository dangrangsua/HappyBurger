#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Unity.AI.Navigation;

/// <summary>
/// Cong cu dung khung Map + dat san 26 model Theme 2 (Bai Bien) vao dung toa do trong Assets/Scenes/Theme 2.unity.
/// Menu: HappyBurger -> Theme 2 (Beach) -> Build Beach Map.
/// Tu dong an cac object cu cua Theme 1 (khong xoa cung, co ho tro Undo) va tu canh day model sat mat cat/san go.
/// </summary>
public static class Theme2BeachMapBuilder
{
    private const string MapRootName = "--- THEME2_BEACH_MAP ---";
    private const string Theme2ScenePath = "Assets/Scenes/Theme 2.unity";
    private const string Theme2PrefabDir = "Assets/Prefabs/Theme 2/v3";
    private const string NaturePackDir = "Assets/Import/KennyNatureKit";
    private const string MatDir = "Assets/Material/Environment_Theme2";
    private const string OceanShaderName = "HappyBurger/TropicalOceanURP";
    private const string LowPolyOceanShaderName = "HappyBurger/LowPolyOceanURP";

    private const float DeckTopY = 0.08f;

    [MenuItem("HappyBurger/Theme 2 (Beach)/Build Beach Map", false, 50)]
    public static void BuildBeachMap()
    {
        // Khoa an toan: tranh bam nham khi dang mo Theme 1!
        var activeScene = EditorSceneManager.GetActiveScene();
        if (!string.Equals(activeScene.name, "Theme 2", StringComparison.OrdinalIgnoreCase))
        {
            bool openTheme2 = EditorUtility.DisplayDialog(
                "Canh bao nham Scene!",
                $"Ban dang mo Scene '{activeScene.name}', khong phai 'Theme 2'.\n\nBan co muon tu dong mo '{Theme2ScenePath}' roi dung Map Bai Bien khong?",
                "Mo Theme 2 & Dung Map",
                "Huy"
            );
            if (!openTheme2) return;

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            activeScene = EditorSceneManager.OpenScene(Theme2ScenePath, OpenSceneMode.Single);
        }

        EnsureFolder(MatDir);

        // 1. Tao bo Material + Texture procedural URP cho Bai Bien (Option A: Trua nang nhiet doi ruc ro & nuoc dong)
        Texture2D texSand = GetOrCreateSandTexture("Tex_T2_Sand", "#ECD5A3");
        Texture2D texWetSand = GetOrCreateWetSandTexture("Tex_T2_WetSand", "#C2985F");
        Texture2D texTeakWood = GetOrCreateTeakWoodTexture("Tex_T2_BarDeckWood", "#AD7444");

        Material matSand = GetOrCreateTexturedLitMaterial("Mat_T2_Sand", texSand, "#FFFFFF", 0.06f, 0f, new Vector2(16f, 10f));
        Material matSandOuter = GetOrCreateTexturedLitMaterial("Mat_T2_SandOuter", texSand, "#FFFFFF", 0.05f, 0f, new Vector2(36f, 22f));
        Material matWetSand = GetOrCreateTexturedLitMaterial("Mat_T2_WetSand", texWetSand, "#FFFFFF", 0.34f, 0f, new Vector2(38f, 3f));
        Material matFoam = GetOrCreateLitMaterial("Mat_T2_WaveFoam", "#F4FCFF", 0.14f);
        Material matOceanAnimated = GetOrCreateAnimatedOceanMaterial("Mat_T2_AnimatedOcean");
        Material matOceanSeabed = GetOrCreateLitMaterial("Mat_T2_OceanSeabed", "#0A5A7A", 0.04f);
        Material matDeckWood = GetOrCreateTexturedLitMaterial("Mat_T2_BarDeckWood", texTeakWood, "#FFFFFF", 0.24f, 0f, new Vector2(8f, 9f));
        Material matDeckTrim = GetOrCreateLitMaterial("Mat_T2_BarDeckTrim", "#724623", 0.26f);
        Material matBoardwalkBase = GetOrCreateLitMaterial("Mat_T2_BoardwalkBase", "#8F5E34", 0.14f);
        Material matPalmLeafA = GetOrCreateLitMaterial("Mat_T2_PalmFoliageA", "#3A8A3E", 0.12f);
        Material matPalmLeafB = GetOrCreateLitMaterial("Mat_T2_PalmFoliageB", "#4EA147", 0.12f);
        Material matPalmTrunk = GetOrCreateLitMaterial("Mat_T2_PalmTrunk", "#7A5438", 0.08f);
        Material matCoastalRock = GetOrCreateLitMaterial("Mat_T2_CoastalRock", "#8A857C", 0.14f);

        // 2. An tam cac object map cu cua Theme 1 (neu Scene Theme 2 duoc nhan ban tu Theme 1)
        HideLegacyTheme1Objects();

        // 3. Xoa ban cu (neu co) de build lai sach se (co ho tro Undo)
        GameObject oldRoot = GameObject.Find(MapRootName);
        if (oldRoot != null)
        {
            Undo.DestroyObjectImmediate(oldRoot);
        }

        GameObject mapRoot = new GameObject(MapRootName);
        Undo.RegisterCreatedObjectUndo(mapRoot, "Build Theme 2 Beach Map");

        Transform terrainGroup = CreateGroup("01_Beach_Terrain_And_Ocean", mapRoot.transform);
        Transform decorGroup = CreateGroup("02_Boardwalk_Fences_And_Decor", mapRoot.transform);
        Transform natureGroup = CreateGroup("03_Tropical_Nature", mapRoot.transform);
        Transform stationsGroup = CreateGroup("04_Theme2_Stations_And_Tables", mapRoot.transform);
        Transform spawnsGroup = CreateGroup("05_Customer_Spawn_Markers", mapRoot.transform);

        // 4. Dung nen Cat van min + Cat uot + Mat bien dong 3D (Shader URP) + San go tech Beach Bar
        BuildBeachTerrainAndOcean(
            terrainGroup,
            matSand, matSandOuter, matWetSand, matOceanAnimated, matOceanSeabed, matDeckWood, matDeckTrim
        );

        // 5. Dung Boardwalk mat tien, Hang rao tre, Day den, Van luot song, Phao, Thuyen Canoe
        BuildBoardwalkFencesAndDecor(decorGroup, matBoardwalkBase);

        // 6. Xep Rung dua, Da bo bien, Cu lao cat ngoai khoi, Hoa co nhiet doi + to mau nhiet doi tuoi
        BuildTropicalNature(natureGroup, matSand, matFoam);
        ApplyBeachNaturePalette(natureGroup.gameObject, matPalmLeafA, matPalmLeafB, matPalmTrunk, matCoastalRock);

        // 7. Dat du 26 cong trinh & ban ghe Theme 2/v3 vao dung toa do & goc xoay snapshot (scale 1,1,1)
        BuildTheme2StationsAndTables(stationsGroup);

        // 8. Tao 3 moc Spawn khach (BBQ/Kem, TakeAway, BeachBar) de sau noi CustomerSpawner
        CreateSpawnMarkers(spawnsGroup);

        // 9. Gan NavMeshModifier (Not Walkable) cho Bien & Cay coi + Bake lai NavMesh
        Transform oceanOnly = terrainGroup.Find("Ocean_NotWalkable");
        ApplyNavMeshModifiers(oceanOnly != null ? oceanOnly.gameObject : null, natureGroup.gameObject);
        RebakeAllNavMeshSurfaces();

        // 10. Ap dung anh sang nang bien nhiet doi tuoi sang (Option A)
        ApplyTropicalBeachLighting();

        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(activeScene);
        Selection.activeGameObject = mapRoot;

        Debug.Log("<color=#35CFE6>[Theme2BeachMapBuilder]</color> Da dung xong Map Theme 2 (v3 prefabs + Shader bien song dong + Texture cat/go + Snapshot transforms)!");
        EditorUtility.DisplayDialog(
            "Theme 2 — Beach Map Builder (v3)",
            "Da dung xong Map Bai Bien voi bo prefab Theme 2/v3!\n\n" +
            "- Mat bien chuyen dong 3D + bot song vo bo + caustics + anh nang lap lanh (HappyBurgerTropicalOcean.shader)\n" +
            "- Cat vang kem min, cat uot ven song, san go tech Beach Bar, la dua xanh nhiet doi tuoi tan\n" +
            "- Dong bo dung vi tri & goc xoay Phong_Upgrade/Phong_HR (270°), Sand_Walkable_Base (Z=40), scale (1,1,1)\n\n" +
            "Bam Ctrl+S de luu Scene 'Theme 2' nhe! (Nho bat 'Always Refresh' tren thanh Scene View neu muon xem song chuyen dong khi chua bam Play)",
            "OK"
        );
    }

    [MenuItem("HappyBurger/Theme 2 (Beach)/Clear Beach Map", false, 51)]
    public static void ClearBeachMap()
    {
        GameObject oldRoot = GameObject.Find(MapRootName);
        if (oldRoot == null)
        {
            EditorUtility.DisplayDialog("Theme 2 Beach Map Builder", "Khong tim thay " + MapRootName + " trong Scene.", "OK");
            return;
        }

        Undo.DestroyObjectImmediate(oldRoot);
        RebakeAllNavMeshSurfaces();
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
    }

    [MenuItem("HappyBurger/Theme 2 (Beach)/Apply Tropical Beach Lighting", false, 52)]
    public static void ApplyTropicalBeachLighting()
    {
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = ParseHex("#BFE7FF");
        RenderSettings.ambientEquatorColor = ParseHex("#F7EBD2");
        RenderSettings.ambientGroundColor = ParseHex("#C7A676");

        Light[] lights = UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None);
        foreach (Light l in lights)
        {
            if (l.type == LightType.Directional)
            {
                Undo.RecordObject(l, "Apply Tropical Directional Light");
                Undo.RecordObject(l.transform, "Rotate Tropical Directional Light");
                l.color = ParseHex("#FFF6DE");
                l.intensity = 1.12f;
                l.transform.rotation = Quaternion.Euler(52f, -32f, 0f);
                l.shadows = LightShadows.Soft;
                l.shadowStrength = 0.52f;
                break;
            }
        }
    }

    [MenuItem("HappyBurger/Theme 2 (Beach)/Ocean Style -> Smooth Tropical (Original)", false, 54)]
    public static void SwitchOceanToSmoothTropical()
    {
        SwitchOceanStyle(useLowPoly: false);
    }

    [MenuItem("HappyBurger/Theme 2 (Beach)/Ocean Style -> Low-Poly Faceted (New)", false, 55)]
    public static void SwitchOceanToLowPoly()
    {
        SwitchOceanStyle(useLowPoly: true);
    }

    private static void SwitchOceanStyle(bool useLowPoly)
    {
        EnsureFolder(MatDir);
        GameObject oceanGo = GameObject.Find("Ocean_Animated_Surface");
        if (oceanGo == null)
        {
            EditorUtility.DisplayDialog("Theme 2 Ocean Style", "Khong tim thay 'Ocean_Animated_Surface' trong Scene. Hay chay 'Build Beach Map' truoc nhe!", "OK");
            return;
        }

        MeshFilter mf = oceanGo.GetComponent<MeshFilter>();
        MeshRenderer mr = oceanGo.GetComponent<MeshRenderer>();
        if (mf == null || mr == null) return;

        Mesh targetMesh = useLowPoly
            ? GetOrCreateOceanSurfaceMesh("Mesh_T2_OceanLowPoly", 190f, 78f, 46, 20, alternateDiagonals: true)
            : GetOrCreateOceanSurfaceMesh("Mesh_T2_OceanSurface", 190f, 78f, 112, 44, alternateDiagonals: false);

        Material targetMat = useLowPoly
            ? GetOrCreateLowPolyOceanMaterial("Mat_T2_LowPolyOcean")
            : GetOrCreateAnimatedOceanMaterial("Mat_T2_AnimatedOcean");

        Undo.RecordObject(mf, "Switch Ocean Mesh");
        Undo.RecordObject(mr, "Switch Ocean Material");
        mf.sharedMesh = targetMesh;
        mr.sharedMaterial = targetMat;

        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        string label = useLowPoly ? "Low-Poly Faceted (HappyBurgerLowPolyOcean.shader)" : "Smooth Tropical (HappyBurgerTropicalOcean.shader)";
        Debug.Log($"<color=#35CFE6>[Theme2BeachMapBuilder]</color> Da chuyen mat bien sang: {label}");
    }

    [MenuItem("HappyBurger/Theme 2 (Beach)/Export Current Layout Snapshot", false, 58)]
    public static void ExportCurrentLayoutSnapshot()
    {
        var scene = EditorSceneManager.GetActiveScene();
        var sb = new System.Text.StringBuilder();
        sb.AppendLine($"SCENE: {scene.name} ({scene.path})");
        sb.AppendLine("=== THEME2_BEACH_MAP CHILDREN (DEPTH <= 4) ===");

        GameObject mapRoot = GameObject.Find(MapRootName);
        if (mapRoot != null)
        {
            DumpTransformTree(mapRoot.transform, 0, 4, sb);
        }

        string outPath = @"C:\Users\VHC\.gemini\antigravity\brain\310e4983-9df4-4beb-9f8e-c62aee704dac\scratch\Theme2_Snapshot.txt";
        System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(outPath));
        System.IO.File.WriteAllText(outPath, sb.ToString());
        Debug.Log($"<color=#35CFE6>[Theme2BeachMapBuilder]</color> Da xuat snapshot ra: {outPath}");
        EditorUtility.DisplayDialog("Theme 2 Snapshot Exported", "Da xuat xong thong so Theme 2!\nHay quay lai chat va bao minh de minh cap nhat script dung y het.", "OK");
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
    // 1. BEACH TERRAIN, OCEAN (NORTH +Z) & BAR WOODEN DECK
    // =========================================================================
    private static void BuildBeachTerrainAndOcean(
        Transform parent,
        Material matSand,
        Material matSandOuter,
        Material matWetSand,
        Material matOceanAnimated,
        Material matOceanSeabed,
        Material matDeckWood,
        Material matDeckTrim)
    {
        // San cat chinh co BoxCollider de Player & NavMesh di chuyen muot (Y mat tren = 0.00) -> Z = 40 theo Theme2_Snapshot
        CreateBox("Sand_Walkable_Base", parent, new Vector3(9f, -0.05f, -2.5f), new Vector3(68f, 0.10f, 40f), matSand, false, true);

        // Nen cat mo rong phia Nam / Tay / Dong de camera khong thay khoang xam
        CreateBox("Sand_Outer_Backdrop", parent, new Vector3(9f, -0.10f, -15f), new Vector3(190f, 0.10f, 95f), matSandOuter, false, false);

        // Cum Bo Bien & Dai Duong phia Bac (+Z, canh tren man hinh) -> danh dau Not Walkable
        Transform oceanGroup = CreateGroup("Ocean_NotWalkable", parent);

        // Cat uot bong nhe keo dai xuong duoi mep nuoc nong (Z: 14.2 -> 24.2) de thay cat uot duoi song trong veo
        CreateBox("Shore_WetSand", oceanGroup, new Vector3(9f, -0.025f, 19.2f), new Vector3(190f, 0.05f, 10.0f), matWetSand, false, false);

        // Day bien sau ben duoi lop nuoc ban trong suot
        CreateBox("Ocean_Seabed", oceanGroup, new Vector3(9f, -0.18f, 59.0f), new Vector3(190f, 0.10f, 76.0f), matOceanSeabed, false, false);

        // Mat nuoc bien 3D chia luoi min (112x44) dung Shader song dong, bot vo bo, caustics & anh nang lap lanh
        Mesh oceanMesh = GetOrCreateOceanSurfaceMesh(190f, 78f, 112, 44);
        GameObject oceanGo = new GameObject("Ocean_Animated_Surface");
        oceanGo.transform.SetParent(oceanGroup, false);
        oceanGo.transform.position = new Vector3(9.0f, 0.035f, 55.5f);
        MeshFilter mf = oceanGo.AddComponent<MeshFilter>();
        mf.sharedMesh = oceanMesh;
        MeshRenderer mr = oceanGo.AddComponent<MeshRenderer>();
        mr.sharedMaterial = matOceanAnimated;
        mr.shadowCastingMode = ShadowCastingMode.Off;
        mr.receiveShadows = true;

        // San go tech nang nhe cho Khu Beach Bar (Canh Phai: X: 14.0 -> 35.0, Z: -11.4 -> +11.4)
        CreateBox("BarDeck_MainSurface", parent, new Vector3(24.5f, DeckTopY * 0.5f, 0.0f), new Vector3(21.0f, DeckTopY, 22.8f), matDeckWood, false, true);
        CreateBox("BarDeck_Trim_North", parent, new Vector3(24.5f, DeckTopY * 0.5f + 0.005f, 11.45f), new Vector3(21.4f, DeckTopY + 0.01f, 0.35f), matDeckTrim, false, false);
        CreateBox("BarDeck_Trim_South", parent, new Vector3(24.5f, DeckTopY * 0.5f + 0.005f, -11.45f), new Vector3(21.4f, DeckTopY + 0.01f, 0.35f), matDeckTrim, false, false);
        CreateBox("BarDeck_Trim_West", parent, new Vector3(13.95f, DeckTopY * 0.5f + 0.005f, 0.0f), new Vector3(0.35f, DeckTopY + 0.01f, 22.8f), matDeckTrim, false, false);
        CreateBox("BarDeck_Trim_East", parent, new Vector3(35.05f, DeckTopY * 0.5f + 0.005f, 0.0f), new Vector3(0.35f, DeckTopY + 0.01f, 22.8f), matDeckTrim, false, false);
    }

    // =========================================================================
    // 2. BOARDWALK PROMENADE, BAMBOO FENCES, STRING LIGHTS & BEACH PROPS
    // =========================================================================
    private static void BuildBoardwalkFencesAndDecor(Transform parent, Material matBoardwalkBase)
    {
        GameObject boardwalkPrefab = LoadFbx(Theme2PrefabDir + "/Prop_Boardwalk_Tile.fbx");
        GameObject bambooFencePrefab = LoadFbx(Theme2PrefabDir + "/Prop_Bamboo_Fence.fbx");
        GameObject stringLightsPrefab = LoadFbx(Theme2PrefabDir + "/Prop_String_Lights.fbx");
        GameObject surfboardPrefab = LoadFbx(Theme2PrefabDir + "/Prop_Surfboard_Sand.fbx");
        GameObject lifebuoyPrefab = LoadFbx(Theme2PrefabDir + "/Prop_Lifebuoy.fbx");
        GameObject canoePrefab = LoadFbx(NaturePackDir + "/canoe.fbx");
        GameObject paddlePrefab = LoadFbx(NaturePackDir + "/canoe_paddle.fbx");
        GameObject campfirePrefab = LoadFbx(NaturePackDir + "/campfire_stones.fbx");

        // A. Loi di bo lat go Boardwalk mat tien (chay ngang Z = -13.6 tu X = -20 -> +38)
        Transform bwGroup = CreateGroup("Front_Boardwalk", parent);
        CreateBox("Boardwalk_UnderBase", bwGroup, new Vector3(9.0f, 0.012f, -13.6f), new Vector3(60f, 0.024f, 3.4f), matBoardwalkBase, false, false);

        if (boardwalkPrefab != null)
        {
            Vector3 tileSize = MeasureBoundsSize(boardwalkPrefab);
            float stepX = Mathf.Max(0.8f, Mathf.Max(tileSize.x, tileSize.z));
            for (float x = -18.5f; x <= 36.5f; x += stepX)
            {
                SpawnGrounded(boardwalkPrefab, $"Boardwalk_Tile_{x:0.0}", bwGroup, new Vector3(x, 0.02f, -13.6f), 0f, 1.0f);
            }
        }

        // B. Hang rao tre bo nhe hai ben canh quan & mat tien (giu nguyen scale 1.0 cua v2!)
        Transform fenceGroup = CreateGroup("Bamboo_Fences", parent);
        if (bambooFencePrefab != null)
        {
            Vector3 fSize = MeasureBoundsSize(bambooFencePrefab);
            float step = Mathf.Max(0.8f, Mathf.Max(fSize.x, fSize.z));

            // Canh Tay (X = -16.8, Z: -11 -> +12)
            for (float z = -10.5f; z <= 11.5f; z += step)
            {
                SpawnGrounded(bambooFencePrefab, $"Fence_West_{z:0.0}", fenceGroup, new Vector3(-16.8f, 0f, z), 90f, 1.0f);
            }
            // Canh Dong (X = 36.2, Z: -11 -> +10)
            for (float z = -10.5f; z <= 9.5f; z += step)
            {
                SpawnGrounded(bambooFencePrefab, $"Fence_East_{z:0.0}", fenceGroup, new Vector3(36.2f, 0f, z), 90f, 1.0f);
            }
            // Mat tien phia Nam Boardwalk (Z = -15.6): chia doan ngan trang tri, mo rong 3 cong!
            float[] frontFenceXs = { -16.0f, -13.4f, -4.5f, -1.9f, 3.0f, 14.0f, 16.6f, 28.5f, 31.1f, 33.7f };
            for (int i = 0; i < frontFenceXs.Length; i++)
            {
                SpawnGrounded(bambooFencePrefab, $"Fence_Front_{i + 1}", fenceGroup, new Vector3(frontFenceXs[i], 0f, -15.6f), 0f, 1.0f);
            }
        }

        // C. Day den giang tiec bien (Prop_String_Lights) giu nguyen scale 1.0 cua v2
        Transform lightsGroup = CreateGroup("String_Lights", parent);
        if (stringLightsPrefab != null)
        {
            SpawnGrounded(stringLightsPrefab, "StringLights_Party_1", lightsGroup, new Vector3(2.2f, 0f, 3.6f), 0f, 1.0f);
            SpawnGrounded(stringLightsPrefab, "StringLights_Party_2", lightsGroup, new Vector3(2.2f, 0f, -2.4f), 0f, 1.0f);
            SpawnGrounded(stringLightsPrefab, "StringLights_Bar_1", lightsGroup, new Vector3(24.0f, DeckTopY, 6.4f), 0f, 1.0f);
            SpawnGrounded(stringLightsPrefab, "StringLights_Bar_2", lightsGroup, new Vector3(24.0f, DeckTopY, 0.6f), 0f, 1.0f);
            SpawnGrounded(stringLightsPrefab, "StringLights_Bar_3", lightsGroup, new Vector3(24.0f, DeckTopY, -5.2f), 0f, 1.0f);
        }

        // D. Van luot song cam cat, Phao cuu sinh (giu nguyen scale 1.0 cua v2), Thuyen Canoe, Lua trai
        Transform beachProps = CreateGroup("Shoreline_Decor", parent);
        SpawnGrounded(surfboardPrefab, "Surfboard_NearRental_1", beachProps, new Vector3(34.2f, 0f, 13.4f), -20f, 1.0f);
        SpawnGrounded(surfboardPrefab, "Surfboard_NearRental_2", beachProps, new Vector3(25.0f, 0f, 13.8f), 15f, 1.0f);
        SpawnGrounded(surfboardPrefab, "Surfboard_WestShore", beachProps, new Vector3(-15.2f, 0f, 13.4f), 28f, 1.0f);

        SpawnGrounded(lifebuoyPrefab, "Lifebuoy_Shore_1", beachProps, new Vector3(27.0f, 0f, 14.8f), 12f, 1.0f);
        SpawnGrounded(lifebuoyPrefab, "Lifebuoy_Shore_2", beachProps, new Vector3(-7.0f, 0f, 14.4f), -35f, 1.0f);
        SpawnGrounded(lifebuoyPrefab, "Lifebuoy_Entrance", beachProps, new Vector3(-15.5f, 0f, -12.0f), 0f, 1.0f);

        if (canoePrefab != null)
        {
            SpawnGrounded(canoePrefab, "Beach_Canoe_Center", beachProps, new Vector3(4.5f, 0f, 16.0f), 32f, 2.2f);
            SpawnGrounded(canoePrefab, "Beach_Canoe_East", beachProps, new Vector3(34.5f, 0f, 16.2f), -48f, 2.2f);
        }
        if (paddlePrefab != null)
        {
            SpawnGrounded(paddlePrefab, "Beach_Paddle_1", beachProps, new Vector3(5.6f, 0f, 15.1f), 65f, 2.0f);
        }
        if (campfirePrefab != null)
        {
            SpawnGrounded(campfirePrefab, "Beach_Campfire_NW", beachProps, new Vector3(-15.2f, 0f, 11.8f), 0f, 1.8f);
        }
    }

    // =========================================================================
    // 3. TROPICAL PALMS, COASTAL ROCKS & ISLAND BACKDROP (KENNY NATURE KIT)
    // =========================================================================
    private static void BuildTropicalNature(Transform parent, Material matSand, Material matFoam)
    {
        System.Random rng = new System.Random(2027);

        GameObject[] palms = LoadValidFbx(
            NaturePackDir + "/tree_palm.fbx",
            NaturePackDir + "/tree_palmBend.fbx",
            NaturePackDir + "/tree_palmTall.fbx",
            NaturePackDir + "/tree_palmShort.fbx",
            NaturePackDir + "/tree_palmDetailedTall.fbx",
            NaturePackDir + "/tree_palmDetailedShort.fbx"
        );
        GameObject[] rocks = LoadValidFbx(
            NaturePackDir + "/rock_smallA.fbx",
            NaturePackDir + "/rock_smallB.fbx",
            NaturePackDir + "/rock_smallC.fbx",
            NaturePackDir + "/rock_smallD.fbx",
            NaturePackDir + "/rock_smallFlatA.fbx"
        );
        GameObject[] largeRocks = LoadValidFbx(
            NaturePackDir + "/rock_largeA.fbx",
            NaturePackDir + "/rock_largeB.fbx",
            NaturePackDir + "/rock_largeC.fbx",
            NaturePackDir + "/rock_tallA.fbx"
        );
        GameObject[] bushes = LoadValidFbx(
            NaturePackDir + "/plant_bush.fbx",
            NaturePackDir + "/plant_bushSmall.fbx",
            NaturePackDir + "/plant_bushDetailed.fbx"
        );
        GameObject[] flowers = LoadValidFbx(
            NaturePackDir + "/flower_yellowA.fbx",
            NaturePackDir + "/flower_redA.fbx",
            NaturePackDir + "/flower_purpleA.fbx"
        );

        Transform eastPalms = CreateGroup("Palms_East_And_NW", parent);
        Transform oceanIslets = CreateGroup("Ocean_Scenic_Islets", parent);
        Transform lowFoliage = CreateGroup("Foreground_Low_Tropical", parent);

        // A. Cum dua cao ben Dong (sau Beach Bar, X: 39 -> 51, Z: -12 -> +15) -> khong che Camera!
        for (float z = -10f; z <= 14f; z += 5.2f)
        {
            for (int col = 0; col < 2; col++)
            {
                float x = 39.5f + col * 5.2f + (float)(rng.NextDouble() * 2.0);
                float jz = (float)(rng.NextDouble() * 1.8 - 0.9);
                if (palms.Length > 0)
                    SpawnGrounded(palms[rng.Next(palms.Length)], $"EastPalm_{z:0}_{col}", eastPalms, new Vector3(x, 0f, z + jz), (float)(rng.NextDouble() * 360.0), 2.5f + (float)rng.NextDouble() * 0.9f);
                if (bushes.Length > 0 && rng.NextDouble() < 0.6)
                    SpawnGrounded(bushes[rng.Next(bushes.Length)], $"EastBush_{z:0}_{col}", eastPalms, new Vector3(x - 1.2f, 0f, z + jz - 1.0f), (float)(rng.NextDouble() * 360.0), 1.6f);
            }
        }

        // B. Cum dua + da bo bien goc Tay-Bac (X: -26 -> -19, Z: +4 -> +15) -> tao khung bien dep
        for (float z = 4f; z <= 15f; z += 4.2f)
        {
            float x = -19.8f - (float)(rng.NextDouble() * 4.5);
            if (palms.Length > 0)
                SpawnGrounded(palms[rng.Next(palms.Length)], $"NWPalm_{z:0}", eastPalms, new Vector3(x, 0f, z), (float)(rng.NextDouble() * 360.0), 2.4f + (float)rng.NextDouble() * 0.7f);
            if (rocks.Length > 0)
                SpawnGrounded(rocks[rng.Next(rocks.Length)], $"NWRock_{z:0}", eastPalms, new Vector3(x + 1.5f, 0f, z + 0.8f), (float)(rng.NextDouble() * 360.0), 2.0f);
        }

        // C. 2 cu lao cat + da tron 360 do (rock_largeA/B/C) + dua ngoai khoi phia Bac (Z = 28..31)
        // Dung rock_large 360 do + go cat tron thay vi cliff_large_rock (von la vach 1 mat de bi lo mat cat khi xoay)
        Vector3[] isletCenters = { new Vector3(-16f, 0f, 28.5f), new Vector3(36f, 0f, 30.0f) };
        for (int idx = 0; idx < isletCenters.Length; idx++)
        {
            Vector3 c = isletCenters[idx];
            Transform islet = CreateGroup($"Ocean_Islet_{idx + 1}", oceanIslets);

            // Go cat tron nho len khoi song bien (bot song ven cu lao do Shader HappyBurger/TropicalOceanURP ve dong)
            CreateCylinder($"Islet_Foam_{idx + 1}", islet, new Vector3(c.x, -0.025f, c.z), new Vector3(9.6f, 0.02f, 7.8f), matFoam, false);
            CreateCylinder($"Islet_Sand_{idx + 1}", islet, new Vector3(c.x, 0.05f, c.z), new Vector3(8.8f, 0.22f, 7.0f), matSand, false);

            // Cum tang da tron 360 do nam dung truc Y (rotX=0, rotZ=0) cam chac xuong nuoc
            if (largeRocks.Length > 0)
            {
                SpawnGrounded(largeRocks[0 % largeRocks.Length], $"Islet_Rock_{idx + 1}A", islet, new Vector3(c.x - 2.3f, -0.10f, c.z + 1.1f), 15f + idx * 40f, 3.0f);
                SpawnGrounded(largeRocks[1 % largeRocks.Length], $"Islet_Rock_{idx + 1}B", islet, new Vector3(c.x + 2.4f, -0.10f, c.z - 0.8f), 110f + idx * 35f, 2.5f);
                SpawnGrounded(largeRocks[2 % largeRocks.Length], $"Islet_Rock_{idx + 1}C", islet, new Vector3(c.x + 0.4f, -0.10f, c.z + 2.1f), 220f, 2.2f);
            }

            if (palms.Length > 0)
            {
                SpawnGrounded(palms[rng.Next(palms.Length)], $"Islet_Palm_{idx + 1}A", islet, new Vector3(c.x - 0.8f, 0.14f, c.z - 0.3f), 35f, 2.6f);
                SpawnGrounded(palms[rng.Next(palms.Length)], $"Islet_Palm_{idx + 1}B", islet, new Vector3(c.x + 1.1f, 0.14f, c.z + 0.4f), 205f, 2.1f);
            }
            if (bushes.Length > 0)
            {
                SpawnGrounded(bushes[rng.Next(bushes.Length)], $"Islet_Bush_{idx + 1}", islet, new Vector3(c.x + 0.1f, 0.14f, c.z - 1.2f), 80f, 1.7f);
            }
        }

        // D. Canh Nam & Tay-Nam gan Camera (Z < -17 va X < -19, Z < 3): CHI dat da nho, bui thap, hoa (KHONG che cam!)
        for (int i = 0; i < 24; i++)
        {
            float x = -22f + i * 2.7f + (float)(rng.NextDouble() * 1.2 - 0.6);
            float z = -17.5f - (float)(rng.NextDouble() * 6.5);
            if (bushes.Length > 0 && i % 3 == 0)
                SpawnGrounded(bushes[rng.Next(bushes.Length)], $"SouthBush_{i}", lowFoliage, new Vector3(x, 0f, z), (float)(rng.NextDouble() * 360.0), 1.3f);
            if (flowers.Length > 0)
                SpawnGrounded(flowers[rng.Next(flowers.Length)], $"SouthFlower_{i}", lowFoliage, new Vector3(x + 0.8f, 0f, z + 0.6f), (float)(rng.NextDouble() * 360.0), 1.8f);
            if (rocks.Length > 0 && i % 4 == 0)
                SpawnGrounded(rocks[rng.Next(rocks.Length)], $"SouthRock_{i}", lowFoliage, new Vector3(x - 0.6f, 0f, z - 0.8f), (float)(rng.NextDouble() * 360.0), 1.5f);
        }
        for (float z = -14f; z <= 2f; z += 4.2f)
        {
            float x = -19.5f - (float)(rng.NextDouble() * 4.5);
            if (bushes.Length > 0)
                SpawnGrounded(bushes[rng.Next(bushes.Length)], $"WestLowBush_{z:0}", lowFoliage, new Vector3(x, 0f, z), (float)(rng.NextDouble() * 360.0), 1.35f);
            if (rocks.Length > 0)
                SpawnGrounded(rocks[rng.Next(rocks.Length)], $"WestLowRock_{z:0}", lowFoliage, new Vector3(x + 1.0f, 0f, z - 0.7f), (float)(rng.NextDouble() * 360.0), 1.4f);
        }
    }

    // =========================================================================
    // 4. ALL 26 THEME 2 MODELS (SCALE 1.0 TU Theme 2/v3, DONG BO Theme2_Snapshot)
    // =========================================================================
    private static void BuildTheme2StationsAndTables(Transform parent)
    {
        Transform countersGroup = CreateGroup("Counters_And_Rooms", parent);
        Transform machinesGroup = CreateGroup("Machines", parent);
        Transform sunbedsGroup = CreateGroup("Sunbeds_Lv1 (x3)", parent);
        Transform ban2Group = CreateGroup("Ban_2_Umbrella (x4)", parent);
        Transform banTiecGroup = CreateGroup("Ban_Tiec_Party (x3)", parent);
        Transform banBarGroup = CreateGroup("Ban_Bar_Deck (x7)", parent);

        // --- A. 5 QUAY & PHONG CHUC NANG (scale 1.0 cua v3 + goc xoay theo snapshot) ---
        SpawnSingleStation("Quay_Thanh_Toan", Theme2PrefabDir + "/Quay_Thanh_Toan.fbx", countersGroup, new Vector3(-10.2f, 0f, -9.6f), 0f, 1.0f);
        SpawnSingleStation("Phong_Upgrade", Theme2PrefabDir + "/Phong_Upgrade.fbx", countersGroup, new Vector3(9.4f, 0f, 8.2f), 270f, 1.0f);
        SpawnSingleStation("Phong_HR", Theme2PrefabDir + "/Phong_HR.fbx", countersGroup, new Vector3(9.4f, 0f, 1.0f), 270f, 1.0f);
        SpawnSingleStation("Quay_TakeAway", Theme2PrefabDir + "/Quay_TakeAway.fbx", countersGroup, new Vector3(8.5f, 0f, -9.8f), 0f, 1.0f);
        SpawnSingleStation("Quay_Van_Luot_Song", Theme2PrefabDir + "/Quay_Van_Luot_Song.fbx", countersGroup, new Vector3(30.0f, 0f, 13.0f), 180f, 1.0f);

        // --- B. 4 MAY CHE BIEN (LV1 hien, LV2 & LV3 an san, scale 1.0 goc cua v2) ---
        SpawnUpgradeableStation("May_BBQ_1", "May_BBQ", machinesGroup, new Vector3(-12.2f, 0f, 9.8f), 0f, 1.0f);
        SpawnUpgradeableStation("May_BBQ_2", "May_BBQ", machinesGroup, new Vector3(-5.0f, 0f, 9.8f), 0f, 1.0f);
        SpawnUpgradeableStation("May_Kem", "May_Kem", machinesGroup, new Vector3(-2.2f, 0f, -9.6f), 0f, 1.0f); // Chay cheo tu BBQ #1!
        SpawnUpgradeableStation("May_Mocktail", "May_Mocktail", machinesGroup, new Vector3(21.0f, DeckTopY, 8.8f), 0f, 1.0f);

        // --- C. 3 GHE SUNBED (Lv1 - sat bo cat huong ra bien) ---
        SpawnUpgradeableStation("Sunbed_1", "Sunbed", sunbedsGroup, new Vector3(-12.8f, 0f, 4.6f), 180f, 1.0f);
        SpawnUpgradeableStation("Sunbed_2", "Sunbed", sunbedsGroup, new Vector3(-8.6f, 0f, 4.6f), 180f, 1.0f);
        SpawnUpgradeableStation("Sunbed_3", "Sunbed", sunbedsGroup, new Vector3(-4.4f, 0f, 4.6f), 180f, 1.0f);

        // --- D. 4 BAN 2 - O CHE NANG (2 o Lv2 + 2 o Lv4) ---
        SpawnUpgradeableStation("Ban_2_1", "Ban_2", ban2Group, new Vector3(-12.4f, 0f, -0.4f), 0f, 1.0f);
        SpawnUpgradeableStation("Ban_2_2", "Ban_2", ban2Group, new Vector3(-6.2f, 0f, -0.4f), 0f, 1.0f);
        SpawnUpgradeableStation("Ban_2_3", "Ban_2", ban2Group, new Vector3(-12.4f, 0f, -5.2f), 0f, 1.0f);
        SpawnUpgradeableStation("Ban_2_4", "Ban_2", ban2Group, new Vector3(-6.2f, 0f, -5.2f), 0f, 1.0f);

        // --- E. 3 BAN TIEC - BAN 4 (1 o Lv3 + 2 o Lv7 - san giua duoi day den) ---
        SpawnUpgradeableStation("Ban_Tiec_1", "Ban_Tiec", banTiecGroup, new Vector3(2.2f, 0f, 6.4f), 0f, 1.0f);
        SpawnUpgradeableStation("Ban_Tiec_2", "Ban_Tiec", banTiecGroup, new Vector3(2.2f, 0f, 0.4f), 0f, 1.0f);
        SpawnUpgradeableStation("Ban_Tiec_3", "Ban_Tiec", banTiecGroup, new Vector3(2.2f, 0f, -5.6f), 0f, 1.0f);

        // --- F. 7 BAN BAR (3 o Lv6 + 4 o Lv7 - tren San Go Deck canh phai) ---
        SpawnUpgradeableStation("Ban_Bar_1", "Ban_Bar", banBarGroup, new Vector3(17.8f, DeckTopY, 3.8f), 0f, 1.0f);
        SpawnUpgradeableStation("Ban_Bar_2", "Ban_Bar", banBarGroup, new Vector3(24.0f, DeckTopY, 3.8f), 0f, 1.0f);
        SpawnUpgradeableStation("Ban_Bar_3", "Ban_Bar", banBarGroup, new Vector3(30.2f, DeckTopY, 3.8f), 0f, 1.0f);
        SpawnUpgradeableStation("Ban_Bar_4", "Ban_Bar", banBarGroup, new Vector3(17.8f, DeckTopY, -2.0f), 0f, 1.0f);
        SpawnUpgradeableStation("Ban_Bar_5", "Ban_Bar", banBarGroup, new Vector3(24.0f, DeckTopY, -2.0f), 0f, 1.0f);
        SpawnUpgradeableStation("Ban_Bar_6", "Ban_Bar", banBarGroup, new Vector3(30.2f, DeckTopY, -2.0f), 0f, 1.0f);
        SpawnUpgradeableStation("Ban_Bar_7", "Ban_Bar", banBarGroup, new Vector3(30.2f, DeckTopY, -7.8f), 0f, 1.0f);
    }

    private static void CreateSpawnMarkers(Transform parent)
    {
        CreateMarker("Spawn_BBQ_Kem", parent, new Vector3(-9.5f, 0.05f, -15.2f));
        CreateMarker("Spawn_TakeAway", parent, new Vector3(8.5f, 0.05f, -15.2f));
        CreateMarker("Spawn_BeachBar", parent, new Vector3(22.5f, 0.05f, -15.2f));
    }

    // =========================================================================
    // LEGACY THEME 1 CLEANUP (NON-DESTRUCTIVE DISABLE WITH UNDO)
    // =========================================================================
    private static void HideLegacyTheme1Objects()
    {
        string[] legacyPrefixes =
        {
            "--- ENVIRONMENT ---",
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
                        Undo.RecordObject(rootGo, "Hide Legacy Theme 1 Object");
                        rootGo.SetActive(false);
                    }
                    break;
                }
            }
        }
    }

    // =========================================================================
    // HELPERS (AUTO-GROUNDING, PREFAB INSTANTIATION, NAVMESH, MATERIALS)
    // =========================================================================
    private static void SpawnSingleStation(string name, string fbxPath, Transform parent, Vector3 pos, float rotY, float scale)
    {
        GameObject prefab = LoadFbx(fbxPath);
        if (prefab == null)
        {
            Debug.LogWarning($"[Theme2BeachMapBuilder] Khong tim thay model: {fbxPath}");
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
            string path = $"{Theme2PrefabDir}/{prefix}_LV{lv}.fbx";
            GameObject prefab = LoadFbx(path);
            if (prefab == null) continue;

            GameObject child = SpawnGrounded(prefab, $"LV{lv}", container.transform, pos, rotY, scale);
            if (child != null && lv > 1)
            {
                child.SetActive(false); // Hien LV1, an san LV2/LV3 cho BuildingUpgrade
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

        // Tu canh day MeshRenderer nam dung tai groundPos.y (khong bi lun cat hay lo lung!)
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

    private static GameObject CreateCylinder(string name, Transform parent, Vector3 pos, Vector3 scale, Material mat, bool castShadows)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        go.transform.localScale = scale;

        Collider col = go.GetComponent<Collider>();
        if (col != null) UnityEngine.Object.DestroyImmediate(col);

        MeshRenderer mr = go.GetComponent<MeshRenderer>();
        if (mr != null)
        {
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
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
            mod.area = 1; // Not Walkable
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

    private static void ApplyBeachNaturePalette(
        GameObject natureRoot,
        Material matPalmLeafA,
        Material matPalmLeafB,
        Material matPalmTrunk,
        Material matCoastalRock)
    {
        if (natureRoot == null) return;
        foreach (MeshRenderer mr in natureRoot.GetComponentsInChildren<MeshRenderer>(true))
        {
            if (mr == null) continue;
            string goName = mr.gameObject.name;
            string lowerGo = goName.ToLowerInvariant();
            if (lowerGo.Contains("islet_foam") || lowerGo.Contains("islet_sand") || lowerGo.Contains("flower")) continue;

            bool isRock = lowerGo.Contains("rock");
            Material[] shared = mr.sharedMaterials;
            if (shared == null || shared.Length == 0) continue;

            Material[] next = new Material[shared.Length];
            bool changed = false;
            Material leafMat = (Mathf.Abs(goName.GetHashCode()) % 2 == 0) ? matPalmLeafA : matPalmLeafB;

            for (int i = 0; i < shared.Length; i++)
            {
                Material src = shared[i];
                next[i] = src;
                if (src == null) continue;

                string slot = src.name.ToLowerInvariant();
                if (isRock && (slot.Contains("dirt") || slot.Contains("coastalrock")))
                {
                    if (next[i] != matCoastalRock) { next[i] = matCoastalRock; changed = true; }
                }
                else if (slot.Contains("wood") || slot.Contains("bark") || slot.Contains("palmtrunk"))
                {
                    if (next[i] != matPalmTrunk) { next[i] = matPalmTrunk; changed = true; }
                }
                else if (slot.Contains("leaf") || slot.Contains("grass") || slot.Contains("palmfoliage"))
                {
                    if (next[i] != leafMat) { next[i] = leafMat; changed = true; }
                }
            }

            if (changed)
            {
                Undo.RecordObject(mr, "Apply Tropical Nature Palette");
                mr.sharedMaterials = next;
            }
        }
    }

    private static Mesh GetOrCreateOceanSurfaceMesh(float width, float depth, int segX, int segZ)
    {
        return GetOrCreateOceanSurfaceMesh("Mesh_T2_OceanSurface", width, depth, segX, segZ, alternateDiagonals: false);
    }

    private static Mesh GetOrCreateOceanSurfaceMesh(string meshName, float width, float depth, int segX, int segZ, bool alternateDiagonals)
    {
        EnsureFolder(MatDir);
        string meshPath = $"{MatDir}/{meshName}.asset";
        Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
        if (mesh == null)
        {
            mesh = new Mesh();
            mesh.name = meshName;
            AssetDatabase.CreateAsset(mesh, meshPath);
        }

        int vCountX = segX + 1;
        int vCountZ = segZ + 1;
        Vector3[] verts = new Vector3[vCountX * vCountZ];
        Vector3[] norms = new Vector3[verts.Length];
        Vector2[] uvs = new Vector2[verts.Length];
        int[] tris = new int[segX * segZ * 6];

        for (int z = 0; z < vCountZ; z++)
        {
            float tz = (float)z / segZ;
            float pz = (tz - 0.5f) * depth;
            for (int x = 0; x < vCountX; x++)
            {
                float tx = (float)x / segX;
                float px = (tx - 0.5f) * width;
                int idx = z * vCountX + x;
                verts[idx] = new Vector3(px, 0f, pz);
                norms[idx] = Vector3.up;
                uvs[idx] = new Vector2(tx, tz);
            }
        }

        int ti = 0;
        for (int z = 0; z < segZ; z++)
        {
            for (int x = 0; x < segX; x++)
            {
                int i0 = z * vCountX + x;
                int i1 = i0 + 1;
                int i2 = i0 + vCountX;
                int i3 = i2 + 1;

                if (alternateDiagonals && ((x + z) % 2 == 1))
                {
                    tris[ti++] = i0; tris[ti++] = i2; tris[ti++] = i3;
                    tris[ti++] = i0; tris[ti++] = i3; tris[ti++] = i1;
                }
                else
                {
                    tris[ti++] = i0; tris[ti++] = i2; tris[ti++] = i1;
                    tris[ti++] = i1; tris[ti++] = i2; tris[ti++] = i3;
                }
            }
        }

        mesh.Clear();
        mesh.vertices = verts;
        mesh.normals = norms;
        mesh.uv = uvs;
        mesh.triangles = tris;
        mesh.RecalculateBounds();
        EditorUtility.SetDirty(mesh);
        return mesh;
    }

    private static Material GetOrCreateLowPolyOceanMaterial(string matName)
    {
        string path = $"{MatDir}/{matName}.mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        Shader shader = Shader.Find(LowPolyOceanShaderName) ?? Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");

        if (mat == null)
        {
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, path);
        }
        else if (mat.shader != shader && shader != null)
        {
            mat.shader = shader;
        }

        if (mat.HasProperty("_ShallowColor")) mat.SetColor("_ShallowColor", ParseHex("#4AE6EE"));
        if (mat.HasProperty("_MidColor")) mat.SetColor("_MidColor", ParseHex("#1BBAD8"));
        if (mat.HasProperty("_DeepColor")) mat.SetColor("_DeepColor", ParseHex("#0D6F9F"));
        if (mat.HasProperty("_FoamColor")) mat.SetColor("_FoamColor", ParseHex("#F7FEFF"));
        if (mat.HasProperty("_ShoreZ")) mat.SetFloat("_ShoreZ", 17.4f);
        if (mat.HasProperty("_DepthFade")) mat.SetFloat("_DepthFade", 24.0f);
        if (mat.HasProperty("_WaveAmplitude")) mat.SetFloat("_WaveAmplitude", 0.22f);
        if (mat.HasProperty("_WaveSpeed")) mat.SetFloat("_WaveSpeed", 1.25f);
        if (mat.HasProperty("_ShoreSurgeAmp")) mat.SetFloat("_ShoreSurgeAmp", 0.65f);
        if (mat.HasProperty("_ShoreSurgeSpeed")) mat.SetFloat("_ShoreSurgeSpeed", 1.15f);
        if (mat.HasProperty("_FacetContrast")) mat.SetFloat("_FacetContrast", 0.55f);
        if (mat.HasProperty("_Opacity")) mat.SetFloat("_Opacity", 0.94f);
        if (mat.HasProperty("_Islet1")) mat.SetVector("_Islet1", new Vector4(-16.0f, 28.5f, 4.4f, 0f));
        if (mat.HasProperty("_Islet2")) mat.SetVector("_Islet2", new Vector4(36.0f, 30.0f, 4.4f, 0f));

        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static Material GetOrCreateAnimatedOceanMaterial(string matName)
    {
        string path = $"{MatDir}/{matName}.mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        Shader shader = Shader.Find(OceanShaderName) ?? Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");

        if (mat == null)
        {
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, path);
        }
        else if (mat.shader != shader && shader != null)
        {
            mat.shader = shader;
        }

        if (mat.HasProperty("_ShallowColor")) mat.SetColor("_ShallowColor", ParseHex("#3BE0EB"));
        if (mat.HasProperty("_MidColor")) mat.SetColor("_MidColor", ParseHex("#15B6D9"));
        if (mat.HasProperty("_DeepColor")) mat.SetColor("_DeepColor", ParseHex("#0A6996"));
        if (mat.HasProperty("_FoamColor")) mat.SetColor("_FoamColor", ParseHex("#F5FDFF"));
        if (mat.HasProperty("_CausticsColor")) mat.SetColor("_CausticsColor", ParseHex("#B8FFFF"));
        if (mat.HasProperty("_ShoreZ")) mat.SetFloat("_ShoreZ", 17.4f);
        if (mat.HasProperty("_DepthFade")) mat.SetFloat("_DepthFade", 24.0f);
        if (mat.HasProperty("_WaveAmplitude")) mat.SetFloat("_WaveAmplitude", 0.11f);
        if (mat.HasProperty("_WaveSpeed")) mat.SetFloat("_WaveSpeed", 1.35f);
        if (mat.HasProperty("_ShoreSurgeAmp")) mat.SetFloat("_ShoreSurgeAmp", 0.70f);
        if (mat.HasProperty("_ShoreSurgeSpeed")) mat.SetFloat("_ShoreSurgeSpeed", 1.20f);
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.86f);
        if (mat.HasProperty("_Opacity")) mat.SetFloat("_Opacity", 0.92f);
        if (mat.HasProperty("_Islet1")) mat.SetVector("_Islet1", new Vector4(-16.0f, 28.5f, 4.4f, 0f));
        if (mat.HasProperty("_Islet2")) mat.SetVector("_Islet2", new Vector4(36.0f, 30.0f, 4.4f, 0f));

        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static Texture2D GetOrCreateSandTexture(string texName, string baseHex)
    {
        const int size = 256;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, true, false);
        Color baseCol = ParseHex(baseHex);
        float twoPi = Mathf.PI * 2f;

        for (int y = 0; y < size; y++)
        {
            float v = (float)y / size;
            for (int x = 0; x < size; x++)
            {
                float u = (float)x / size;
                float ripple = Mathf.Sin((v * 4f + 0.12f * Mathf.Sin(u * twoPi * 2f)) * twoPi) * 0.022f;
                float n1 = Mathf.PerlinNoise((u * 6f) % 6f + 1.3f, (v * 6f) % 6f + 2.7f);
                float grain = (((x * 37 + y * 91) ^ (x * y)) & 15) / 15f - 0.5f;
                float shade = 1.0f + ripple + (n1 - 0.5f) * 0.045f + grain * 0.022f;
                Color c = baseCol * shade;
                c.a = 1f;
                tex.SetPixel(x, y, c);
            }
        }
        tex.Apply();
        return SaveAndImportProceduralTexture(texName, tex);
    }

    private static Texture2D GetOrCreateWetSandTexture(string texName, string baseHex)
    {
        const int size = 256;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, true, false);
        Color baseCol = ParseHex(baseHex);
        float twoPi = Mathf.PI * 2f;

        for (int y = 0; y < size; y++)
        {
            float v = (float)y / size;
            for (int x = 0; x < size; x++)
            {
                float u = (float)x / size;
                float tidalStreak = Mathf.Sin((v * 3f + 0.08f * Mathf.Cos(u * twoPi)) * twoPi) * 0.032f;
                float sheen = (((x * 23 + y * 57) & 7) / 7f - 0.5f) * 0.015f;
                Color c = baseCol * (1.0f + tidalStreak + sheen);
                c.a = 1f;
                tex.SetPixel(x, y, c);
            }
        }
        tex.Apply();
        return SaveAndImportProceduralTexture(texName, tex);
    }

    private static Texture2D GetOrCreateTeakWoodTexture(string texName, string baseHex)
    {
        const int size = 256;
        const int plankRows = 4;
        const int rowHeight = size / plankRows;

        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, true, false);
        Color baseCol = ParseHex(baseHex);
        Color seamCol = baseCol * 0.72f;
        seamCol.a = 1f;

        Color[] rowTones = { baseCol, baseCol * 0.94f, baseCol * 1.05f, baseCol * 0.97f };

        for (int y = 0; y < size; y++)
        {
            int row = y / rowHeight;
            int localY = y % rowHeight;
            bool hSeam = localY < 2;
            int vertJointA = (row % 2 == 0) ? 128 : 64;
            int vertJointB = (row % 2 == 0) ? 0 : 192;

            Color plankBase = rowTones[row % rowTones.Length];
            plankBase.a = 1f;

            for (int x = 0; x < size; x++)
            {
                bool vSeam = Mathf.Abs(x - vertJointA) < 2 || Mathf.Abs(x - vertJointB) < 2;
                if (hSeam || vSeam)
                {
                    tex.SetPixel(x, y, seamCol);
                }
                else
                {
                    float grain = 0.98f + 0.04f * Mathf.Sin((y * 0.42f) + (x * 0.09f));
                    Color c = plankBase * grain;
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

    private static Material GetOrCreateLitMaterial(string matName, string hexColor, float smoothness)
    {
        return GetOrCreateTexturedLitMaterial(matName, null, hexColor, smoothness, 0f, Vector2.one);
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
