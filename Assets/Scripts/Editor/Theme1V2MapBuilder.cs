#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Unity.AI.Navigation;

/// <summary>
/// Cong cu nang cap Theme 1 len bo Asset v2 (Assets/Prefabs/Theme 1_v2/v2):
/// - Giu nguyen 100% vi tri, Collider, Trigger va toan bo logic Gameplay (DiningTable, BuildingUpgrade, DriveThru, ProgressionManager...).
/// - Thay in-place visual cua LV1/LV2/LV3, cac Quay, Phong HR/Upgrade, WC bang model v2 (giu nguyen world scale 1,1,1).
/// - Giu nguyen May_Cafe cu; Quay Cafe dung tam Quay_Thanh_Toan.fbx.
/// - Dung lai Environment (duong Drive-Thru, duong chinh Z=-22.4, via he, cay coi) + bo sung 5 Prop Diner v2 moi.
/// - Khong sua doi file HappyBurgerMapBuilder.cs goc.
/// </summary>
public static class Theme1V2MapBuilder
{
    private const string EnvRootName = "--- ENVIRONMENT ---";
    private const string V2ModelTagName = "V2_Model";
    private const string Theme1ScenePath = "Assets/Scenes/Theme 1_v2.unity";
    private const string Theme1V2Dir = "Assets/Prefabs/Theme 1_v2/v2";
    private const string Theme1V4Dir = "Assets/Prefabs/Theme 1_v2/v4";
    private const string CityPackDir = "Assets/Import/KennyCityPack";
    private const string NaturePackDir = "Assets/Import/KennyNatureKit";
    private const string MatDir = "Assets/Mat/Theme 1_v2";

    private const float TileSize = 4.0f;
    private const float DriveThruWestX = -17.6f;
    private const float DriveThruNorthZ = 17.6f;
    private const float MainRoadZ = -22.4f;

    [MenuItem("HappyBurger/Theme 1 (v2)/Rebuild Map & Swap v2 Assets", false, 20)]
    public static void RebuildMapAndSwapV2()
    {
        if (!EnsureTheme1SceneOpen()) return;

        int swapped = SwapAllTheme1AssetsInPlace();
        BuildTheme1V2Environment();
        RebakeAllNavMeshSurfaces();
        ApplyWarmToonLighting();

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log($"<color=#4CE04C>[Theme1V2MapBuilder]</color> Hoan tat! Da thay {swapped} model v4 (May_Burger giu v2, May_Cafe giu cu, scale (1,1,1)) + dung lai Environment.");
        EditorUtility.DisplayDialog(
            "Theme 1 (v2) — Map & Asset Builder",
            $"Hoan tat cap nhat Theme 1_v2 bang bo asset v4!\n\n" +
            $"- Da thay in-place {swapped} model tu Assets/Prefabs/Theme 1_v2/v4 (giu nguyen vi tri, scale (1,1,1) va toan bo logic gameplay).\n" +
            $"- Giu nguyen May_Burger (v2) & May_Cafe cu; Quay Cafe dung tam v4/Quay_Thanh_Toan.fbx.\n\n" +
            $"Bam Ctrl+S de luu Scene 'Theme 1_v2'.",
            "OK"
        );
    }

    [MenuItem("HappyBurger/Theme 1 (v2)/Swap v2 Assets Only (Keep Current Map)", false, 21)]
    public static void SwapV2AssetsOnly()
    {
        if (!EnsureTheme1SceneOpen()) return;
        RemoveExistingDinerProps();
        int swapped = SwapAllTheme1AssetsInPlace();
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorUtility.DisplayDialog("Theme 1 (v2) Swap -> v4", $"Da thay in-place {swapped} model v4 (May_Burger giu v2, May_Cafe giu cu, scale 1,1,1)!", "OK");
    }

    [MenuItem("HappyBurger/Theme 1 (v2)/Rebuild Environment + v2 Props Only", false, 22)]
    public static void RebuildEnvOnly()
    {
        if (!EnsureTheme1SceneOpen()) return;
        BuildTheme1V2Environment();
        RebakeAllNavMeshSurfaces();
        ApplyWarmToonLighting();
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorUtility.DisplayDialog("Theme 1 (v2) Environment", "Da dung lai --- ENVIRONMENT --- + cap nhat material & lighting Classic American Burger Diner!", "OK");
    }

    [MenuItem("HappyBurger/Theme 1 (v2)/Apply Diner Materials & Lighting Only", false, 23)]
    public static void ApplyDinerMaterialsAndLightingOnly()
    {
        if (!EnsureTheme1SceneOpen()) return;

        DinerMaterialSet mats = BuildOrUpdateDinerMaterialSet();
        int updatedRenderers = ApplyDinerMaterialsInPlace(mats);
        ApplyWarmToonLighting();

        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log($"<color=#4CE04C>[Theme1V2MapBuilder]</color> Da cap nhat {updatedRenderers} Renderer, tao material tai {MatDir} va can bang URP Lighting (khong thay doi vi tri/gameplay/NavMesh).");
        EditorUtility.DisplayDialog(
            "Theme 1 (v2) — Materials & Lighting Applied",
            $"Hoan tat nang cap mau sac & anh sang Classic Diner!\n\n" +
            $"- Da cap nhat {updatedRenderers} Renderer (san checkered, san go Cafe, tuong kem/vien do, co xanh diu, nhua duong, cay coi).\n" +
            $"- Material & Texture da luu tai: {MatDir}\n" +
            $"- Khong thay doi vi tri, kich thuoc, TableManager, NavMesh hay script gameplay.\n\n" +
            $"Bam Ctrl+S de luu Scene 'Theme 1_v2'.",
            "OK"
        );
    }

    [MenuItem("HappyBurger/Theme 1 (v2)/Export Current Layout Snapshot", false, 30)]
    public static void ExportCurrentLayoutSnapshot()
    {
        var scene = EditorSceneManager.GetActiveScene();
        var sb = new System.Text.StringBuilder();
        sb.AppendLine($"SCENE: {scene.name} ({scene.path})");
        sb.AppendLine("=== V2_MODEL TRANSFORMS ===");

        foreach (Transform t in CollectAllSceneTransforms())
        {
            if (t == null || t.name != V2ModelTagName) continue;
            string pPath = t.parent != null ? GetTransformPath(t.parent) : "ROOT";
            sb.AppendLine($"{pPath} | wPos=({t.position.x:F2},{t.position.y:F2},{t.position.z:F2}) | wRot=({t.eulerAngles.x:F1},{t.eulerAngles.y:F1},{t.eulerAngles.z:F1}) | wScale=({t.lossyScale.x:F2},{t.lossyScale.y:F2},{t.lossyScale.z:F2})");
        }

        sb.AppendLine("=== ENVIRONMENT CHILDREN (DEPTH <= 3) ===");
        GameObject env = GameObject.Find(EnvRootName);
        if (env != null)
        {
            DumpEnvTree(env.transform, 0, sb);
        }

        string outPath = @"C:\Users\VHC\.gemini\antigravity\brain\310e4983-9df4-4beb-9f8e-c62aee704dac\scratch\Theme1_v2_Snapshot.txt";
        System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(outPath));
        System.IO.File.WriteAllText(outPath, sb.ToString());
        Debug.Log($"<color=#4CE04C>[Theme1V2MapBuilder]</color> Da xuat snapshot ra: {outPath}");
        EditorUtility.DisplayDialog("Snapshot Exported", "Da xuat xong thong so Scene hien tai!\nHay quay lai chat va bao minh de minh cap nhat script dung y het.", "OK");
    }

    private static string GetTransformPath(Transform t)
    {
        string path = t.name;
        while (t.parent != null)
        {
            t = t.parent;
            path = t.name + "/" + path;
        }
        return path;
    }

    private static void DumpEnvTree(Transform t, int depth, System.Text.StringBuilder sb)
    {
        if (depth > 0)
        {
            string indent = new string(' ', (depth - 1) * 2);
            sb.AppendLine($"{indent}{t.name} | active={t.gameObject.activeSelf} | wPos=({t.position.x:F2},{t.position.y:F2},{t.position.z:F2}) | wRot=({t.eulerAngles.x:F1},{t.eulerAngles.y:F1},{t.eulerAngles.z:F1}) | lScale=({t.localScale.x:F2},{t.localScale.y:F2},{t.localScale.z:F2})");
        }
        if (depth >= 3) return;
        for (int i = 0; i < t.childCount; i++)
        {
            DumpEnvTree(t.GetChild(i), depth + 1, sb);
        }
    }

    [MenuItem("HappyBurger/Theme 1 (v2)/Restore Old Theme 1 Visuals", false, 35)]
    public static void RestoreOldVisuals()
    {
        if (!EnsureTheme1SceneOpen()) return;
        int restored = RestoreOldTheme1VisualsInternal();
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorUtility.DisplayDialog("Theme 1 Restore", $"Da xoa {restored} V2_Model va bat lai visual cu cua Theme 1.", "OK");
    }

    // =========================================================================
    // 1. IN-PLACE ASSET SWAPPING (PRESERVES ALL POSITIONS, SCRIPTS & REFS)
    // =========================================================================
    private static int SwapAllTheme1AssetsInPlace()
    {
        int count = 0;
        List<Transform> allTransforms = CollectAllSceneTransforms();

        // A. Cac Ban & May co LV1 / LV2 / LV3 (BO QUA May_Cafe theo yeu cau!)
        foreach (Transform t in allTransforms)
        {
            if (t == null) continue;
            if (IsInsideEnvironment(t)) continue;

            // Chi xu ly cac object thuc su chua con LV1 / LV2 / LV3
            Transform lv1 = t.Find("LV1");
            Transform lv2 = t.Find("LV2");
            Transform lv3 = t.Find("LV3");
            if (lv1 == null && lv2 == null && lv3 == null) continue;

            string prefix = ResolveUpgradeablePrefix(t.name);
            if (string.IsNullOrEmpty(prefix)) continue; // May_Cafe tra ve null -> giu nguyen!

            // May_Burger giu nguyen v2 (xoay +180 do); cac ban & quay con lai dung v4 (Ban_4 xoay +90 do)
            bool isBurgerMachine = string.Equals(prefix, "May_Burger", StringComparison.OrdinalIgnoreCase);
            string modelDir = isBurgerMachine ? Theme1V2Dir : Theme1V4Dir;
            float lvYawOffset = 0f;
            if (isBurgerMachine) lvYawOffset = 180f;
            else if (string.Equals(prefix, "Ban_4", StringComparison.OrdinalIgnoreCase)) lvYawOffset = 90f;

            if (lv1 != null && SwapLevelVisual(lv1, $"{modelDir}/{prefix}_LV1.fbx", lvYawOffset)) count++;
            if (lv2 != null && SwapLevelVisual(lv2, $"{modelDir}/{prefix}_LV2.fbx", lvYawOffset)) count++;
            if (lv3 != null && SwapLevelVisual(lv3, $"{modelDir}/{prefix}_LV3.fbx", lvYawOffset)) count++;
        }

        // B. Cac Quay, Phong HR/Upgrade, TakeAway, Drive-Thru, WC (1 cap) dung v4 + goc xoay hien tai + scale (1,1,1)
        Dictionary<string, (string path, float yawOffset, Vector3 worldScale)> singleAssetMap = new Dictionary<string, (string, float, Vector3)>(StringComparer.OrdinalIgnoreCase)
        {
            { "Quay thanh toan",  ($"{Theme1V4Dir}/Quay_Thanh_Toan.fbx",   180f, Vector3.one) },
            { "Quay Cafe",        ($"{Theme1V4Dir}/Quay_Thanh_Toan.fbx",   180f, Vector3.one) }, // Dung tam Quay_Thanh_Toan
            { "Quay lam burger",  ($"{Theme1V4Dir}/DriveThru_Counter.fbx", 180f, Vector3.one) },
            { "Quay giao burger", ($"{Theme1V4Dir}/DriveThru_Window.fbx",  180f, Vector3.one) },
            { "Take_Away",        ($"{Theme1V4Dir}/Quay_TakeAway.fbx",     180f, Vector3.one) },
            { "HrTable",          ($"{Theme1V4Dir}/Phong_HR.fbx",          -90f, Vector3.one) },
            { "UpgradeTable",     ($"{Theme1V4Dir}/Phong_Upgrade.fbx",     -90f, Vector3.one) },
            { "WC_Visual",        ($"{Theme1V4Dir}/Nha_Ve_Sinh.fbx",       180f, Vector3.one) },
        };

        foreach (Transform t in allTransforms)
        {
            if (t == null || IsInsideEnvironment(t)) continue;
            if (!singleAssetMap.TryGetValue(t.name, out var cfg)) continue;

            if (SwapSingleStationVisual(t, cfg.path, cfg.yawOffset, cfg.worldScale))
            {
                count++;
            }
        }

        return count;
    }

    private static string ResolveUpgradeablePrefix(string objName)
    {
        if (objName.StartsWith("Ban_Don", StringComparison.OrdinalIgnoreCase)) return "Ban_Don";
        if (objName.StartsWith("Ban_2", StringComparison.OrdinalIgnoreCase)) return "Ban_2";
        if (objName.StartsWith("Ban_4", StringComparison.OrdinalIgnoreCase)) return "Ban_4";
        if (objName.StartsWith("Ban_Cafe", StringComparison.OrdinalIgnoreCase)) return "Ban_Cafe";
        if (objName.StartsWith("May_Burger", StringComparison.OrdinalIgnoreCase)) return "May_Burger";
        // May_Cafe -> giu nguyen model cu!
        return null;
    }

    private static bool SwapLevelVisual(Transform lvNode, string fbxPath, float yawOffset)
    {
        GameObject prefab = LoadFbx(fbxPath);
        if (prefab == null)
        {
            Debug.LogWarning($"[Theme1V2MapBuilder] Khong tim thay model: {fbxPath}");
            return false;
        }

        // Xoa V2_Model cu neu chay lai script
        RemoveExistingV2Child(lvNode);

        // Tat MeshRenderer truc tiep tren LVx (neu co) va an cac con visual cu
        MeshRenderer selfMr = lvNode.GetComponent<MeshRenderer>();
        if (selfMr != null && selfMr.enabled)
        {
            Undo.RecordObject(selfMr, "Disable Old LV MeshRenderer");
            selfMr.enabled = false;
        }

        for (int i = 0; i < lvNode.childCount; i++)
        {
            GameObject child = lvNode.GetChild(i).gameObject;
            if (child.name == V2ModelTagName) continue;
            if (IsGameplayAnchorName(child.name)) continue;

            if (child.activeSelf)
            {
                Undo.RecordObject(child, "Hide Old LV Child");
                child.SetActive(false);
            }
        }

        // Instantiate o world root voi world scale CHUAN (1,1,1), canh day sat Y = 0, roi SetParent(..., true)
        // -> Tu dong khu non-uniform scale cua cha (vd Ban_Don (1,1,2), Ban_4 (1.5,1,1), May_Burger (1.5,1.5,1.5))!
        Vector3 groundWorldPos = new Vector3(lvNode.position.x, 0f, lvNode.position.z);
        Quaternion worldRot = lvNode.rotation * Quaternion.Euler(0f, yawOffset, 0f);
        AttachGroundedV2Model(prefab, lvNode, groundWorldPos, worldRot, Vector3.one);
        return true;
    }

    private static bool SwapSingleStationVisual(Transform target, string fbxPath, float yawOffset, Vector3 worldScale)
    {
        GameObject prefab = LoadFbx(fbxPath);
        if (prefab == null)
        {
            Debug.LogWarning($"[Theme1V2MapBuilder] Khong tim thay model: {fbxPath}");
            return false;
        }

        RemoveExistingV2Child(target);

        // Tat MeshRenderer primitive tren chinh object do (giu nguyen BoxCollider/Trigger va Script!)
        MeshRenderer selfMr = target.GetComponent<MeshRenderer>();
        if (selfMr != null && selfMr.enabled)
        {
            Undo.RecordObject(selfMr, "Disable Old Counter MeshRenderer");
            selfMr.enabled = false;
        }

        // An cac mesh con cu (khong dung vao StartPoint, Food Placement Point, Canvas, Trigger...)
        for (int i = 0; i < target.childCount; i++)
        {
            Transform ch = target.GetChild(i);
            if (ch.name == V2ModelTagName) continue;
            if (IsGameplayAnchorName(ch.name)) continue;

            bool hasVisualMesh = ch.GetComponentInChildren<MeshRenderer>(true) != null;
            bool hasScript = HasCustomGameplayComponent(ch.gameObject);
            if (hasVisualMesh && !hasScript && ch.gameObject.activeSelf)
            {
                Undo.RecordObject(ch.gameObject, "Hide Old Station Visual Child");
                ch.gameObject.SetActive(false);
            }
        }

        // Instantiate o world scale chuan sat mat san Y = 0 roi SetParent(..., true)
        Vector3 groundWorldPos = new Vector3(target.position.x, 0f, target.position.z);
        Quaternion worldRot = target.rotation * Quaternion.Euler(0f, yawOffset, 0f);
        AttachGroundedV2Model(prefab, target, groundWorldPos, worldRot, worldScale);
        return true;
    }

    private static void AttachGroundedV2Model(GameObject prefab, Transform parent, Vector3 groundWorldPos, Quaternion worldRot, Vector3 worldScale)
    {
        GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        go.name = V2ModelTagName;
        go.transform.position = groundWorldPos;
        go.transform.rotation = worldRot;
        go.transform.localScale = worldScale;

        // Canh day model nam dung tai Y = groundWorldPos.y (khong lun san, khong lo lung)
        MeshRenderer[] mrs = go.GetComponentsInChildren<MeshRenderer>(true);
        if (mrs.Length > 0)
        {
            Bounds b = mrs[0].bounds;
            for (int i = 1; i < mrs.Length; i++) b.Encapsulate(mrs[i].bounds);
            float deltaY = groundWorldPos.y - b.min.y;
            go.transform.position += new Vector3(0f, deltaY, 0f);
        }

        go.transform.SetParent(parent, true);
        Undo.RegisterCreatedObjectUndo(go, "Attach Theme 1 v2 Visual");
    }

    private static int RestoreOldTheme1VisualsInternal()
    {
        int removed = 0;
        List<Transform> allTransforms = CollectAllSceneTransforms();
        List<GameObject> toDestroy = new List<GameObject>();

        foreach (Transform t in allTransforms)
        {
            if (t == null || IsInsideEnvironment(t)) continue;
            if (t.name == V2ModelTagName)
            {
                Transform parent = t.parent;
                toDestroy.Add(t.gameObject);

                if (parent != null)
                {
                    MeshRenderer mr = parent.GetComponent<MeshRenderer>();
                    if (mr != null && !mr.enabled)
                    {
                        Undo.RecordObject(mr, "Restore Old MeshRenderer");
                        mr.enabled = true;
                    }
                    for (int i = 0; i < parent.childCount; i++)
                    {
                        GameObject ch = parent.GetChild(i).gameObject;
                        if (ch.name == V2ModelTagName) continue;
                        if (!ch.activeSelf && !IsGameplayAnchorName(ch.name))
                        {
                            Undo.RecordObject(ch, "Restore Old Visual Child");
                            ch.SetActive(true);
                        }
                    }
                }
            }
        }

        foreach (GameObject go in toDestroy)
        {
            if (go != null)
            {
                Undo.DestroyObjectImmediate(go);
                removed++;
            }
        }
        return removed;
    }

    // =========================================================================
    // 2. THEME 1 V2 ENVIRONMENT + CLASSIC DINER MATERIALS & LIGHTING
    // =========================================================================
    private sealed class DinerMaterialSet
    {
        public Material grass;
        public Material burgerFloor;
        public Material kitchenFloor;
        public Material officeFloor;
        public Material cafeFloor;
        public Material wallBody;
        public Material wallTrim;
        public Material windowFrame;
        public Material sidewalk;
        public Material sidewalkCurb;
        public Material roadAsphalt;
        public Material roadAsphaltColormap;
        public Material roadLineWhite;
        public Material roadLineYellow;
        public Material streetMetal;
        public Material dumpster;
        public Material coneOrange;
        public Material foliageForest;
        public Material foliageOlive;
        public Material treeTrunk;
    }

    private static DinerMaterialSet BuildOrUpdateDinerMaterialSet()
    {
        EnsureFolder(MatDir);

        Texture2D burgerCheckerTex = GetOrCreateCheckeredTileTexture(
            "Tex_BurgerCheckeredTile",
            "#CFC7BA",
            "#B5ACA0",
            "#ABA195"
        );
        Texture2D cafeWoodTex = GetOrCreateCafeWoodPlankTexture(
            "Tex_CafeWoodPlank",
            "#8F6D52"
        );
        Texture2D cityColormap = LoadFirstCityColormapTexture();

        DinerMaterialSet set = new DinerMaterialSet
        {
            grass = GetOrCreateLitMaterial("Mat_Env_Grass", "#5C8F4B", 0.08f, 0f),
            burgerFloor = GetOrCreateTexturedLitMaterial("Mat_Burger_Floor_Checkered", burgerCheckerTex, "#FFFFFF", 0.28f, 0f, new Vector2(12f, 12f)),
            kitchenFloor = GetOrCreateLitMaterial("Mat_Kitchen_Floor_Slate", "#AEB6BF", 0.26f, 0f),
            officeFloor = GetOrCreateLitMaterial("Mat_Office_Floor_Stone", "#BEB6AA", 0.20f, 0f),
            cafeFloor = GetOrCreateTexturedLitMaterial("Mat_Cafe_Floor_Wood", cafeWoodTex, "#FFFFFF", 0.22f, 0f, new Vector2(7f, 10f)),
            wallBody = GetOrCreateLitMaterial("Mat_Diner_Wall_Body", "#EAE0D0", 0.15f, 0f),
            wallTrim = GetOrCreateLitMaterial("Mat_Diner_Wall_Trim", "#A82926", 0.30f, 0f),
            windowFrame = GetOrCreateLitMaterial("Mat_Diner_WindowFrame", "#F2EFE9", 0.20f, 0f),
            sidewalk = GetOrCreateLitMaterial("Mat_Env_Sidewalk", "#B2B6BC", 0.15f, 0f),
            sidewalkCurb = GetOrCreateLitMaterial("Mat_Env_SidewalkCurb", "#9BA0A7", 0.15f, 0f),
            roadAsphalt = GetOrCreateLitMaterial("Mat_Env_RoadAsphalt", "#3B4048", 0.12f, 0f),
            roadAsphaltColormap = cityColormap != null
                ? GetOrCreateTexturedLitMaterial("Mat_Env_RoadAsphalt_Colormap", cityColormap, "#D5DAE0", 0.12f, 0f, Vector2.one)
                : null,
            roadLineWhite = GetOrCreateLitMaterial("Mat_Env_RoadLineWhite", "#F2EFE9", 0.10f, 0f),
            roadLineYellow = GetOrCreateLitMaterial("Mat_Env_RoadLineYellow", "#E6B832", 0.12f, 0f),
            streetMetal = GetOrCreateLitMaterial("Mat_Env_StreetMetal", "#4A505A", 0.25f, 0.2f),
            dumpster = GetOrCreateLitMaterial("Mat_Env_Dumpster", "#366B4B", 0.18f, 0f),
            coneOrange = GetOrCreateLitMaterial("Mat_Env_ConeOrange", "#E86A24", 0.18f, 0f),
            foliageForest = GetOrCreateLitMaterial("Mat_Env_TreeFoliage_Forest", "#3E7338", 0.08f, 0f),
            foliageOlive = GetOrCreateLitMaterial("Mat_Env_TreeFoliage_Olive", "#528744", 0.08f, 0f),
            treeTrunk = GetOrCreateLitMaterial("Mat_Env_TreeTrunk", "#593B25", 0.10f, 0f),
        };
        return set;
    }

    private static void BuildTheme1V2Environment()
    {
        bool hasCityColormap = HasCityColormapTexture();
        DinerMaterialSet mats = BuildOrUpdateDinerMaterialSet();

        GameObject oldRoot = GameObject.Find(EnvRootName);
        if (oldRoot != null) Undo.DestroyObjectImmediate(oldRoot);

        GameObject envRoot = new GameObject(EnvRootName);
        Undo.RegisterCreatedObjectUndo(envRoot, "Build Theme 1 v2 Environment");

        Transform groundGroup = CreateGroup("01_Ground_And_Building", envRoot.transform);
        Transform roadsGroup = CreateGroup("02_Roads_DriveThru", envRoot.transform);
        Transform sidewalksGroup = CreateGroup("03_Sidewalks_And_V2_Props", envRoot.transform);
        Transform natureGroup = CreateGroup("04_Nature_Trees", envRoot.transform);

        // 1. Nen co, san quan, vien tuong
        BuildGroundAndWalls(groundGroup, mats);

        // 2. Duong Drive-Thru + Duong chinh Z = -22.4 (da fix goc xoay 0/90 chuan!)
        float roadScale = MeasureModelUniformScale(CityPackDir + "/road-straight.fbx", TileSize, 4.0f);
        Material roadMat = hasCityColormap && mats.roadAsphaltColormap != null ? mats.roadAsphaltColormap : mats.roadAsphalt;
        BuildRoadsAndDriveThru(roadsGroup, roadScale, hasCityColormap, roadMat, mats.roadLineWhite, mats.roadLineYellow, mats.streetMetal, mats.coneOrange);

        // 3. Via he mat tien rong 6.9m + Den duong + Thung rac sau bep
        BuildSidewalksAndV2DinerProps(sidewalksGroup, hasCityColormap, mats.sidewalk, mats.sidewalkCurb, mats.streetMetal, mats.dumpster);

        // 4. Rung cay phia Bac & Dong + San vuon Cafe + Bui thap phia Nam (chong che Camera)
        BuildNatureAndGarden(natureGroup);
        ApplyNaturePaletteToRoot(natureGroup.gameObject, mats);

        ApplyNavMeshModifiers(roadsGroup.gameObject, natureGroup.gameObject);
        AssetDatabase.SaveAssets();
    }

    private static void BuildGroundAndWalls(Transform parent, DinerMaterialSet mats)
    {
        CreateBox("Grass_Outer_Backdrop", parent, new Vector3(10f, -0.11f, 0f), new Vector3(180f, 0.10f, 160f), mats.grass, false, false);
        // Plane Khu Burger (50x60) & Plane Khu Cafe (30x60) tran ra ngoai san -> giu co xanh diu, con san noi that dung Floor_Burger_Main / Floor_Cafe_Main o Y=0.006
        ApplyMaterialToNamedObject("Plane Khu Burger", mats.grass);
        ApplyMaterialToNamedObject("Plane Khu Cafe", mats.grass);

        CreateBox("Floor_Burger_Main", parent, new Vector3(0f, 0.006f, -0.11f), new Vector3(30.0f, 0.02f, 30.0f), mats.burgerFloor, false, false);
        CreateBox("Floor_Kitchen_Zone", parent, new Vector3(-7.4f, 0.012f, 10.6f), new Vector3(15.0f, 0.02f, 8.6f), mats.kitchenFloor, false, false);
        CreateBox("Floor_Office_HR_Upgrade", parent, new Vector3(12.5f, 0.012f, 7.0f), new Vector3(4.9f, 0.02f, 15.8f), mats.officeFloor, false, false);
        CreateBox("Floor_Cafe_Main", parent, new Vector3(25.0f, 0.006f, -0.08f), new Vector3(20.0f, 0.02f, 30.0f), mats.cafeFloor, false, false);

        Transform trimParent = CreateGroup("Wall_TopTrims", parent);
        Transform baseTrimParent = CreateGroup("Wall_BaseTrims", parent);
        MeshRenderer[] allRenderers = UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None);
        int wallCount = 0;
        foreach (MeshRenderer mr in allRenderers)
        {
            if (mr == null) continue;
            if (mr.transform.IsChildOf(parent) || IsInsideV2Model(mr.transform)) continue;

            if (IsArchitectureWindowRenderer(mr))
            {
                Undo.RecordObject(mr, "Style Diner Window Frame");
                mr.sharedMaterial = mats.windowFrame;
                continue;
            }

            if (!mr.gameObject.name.StartsWith("Wall", StringComparison.OrdinalIgnoreCase)) continue;

            Undo.RecordObject(mr, "Style Restaurant Wall");
            mr.sharedMaterial = mats.wallBody;

            Bounds b = mr.bounds;
            if (b.size.y >= 1.2f && (b.size.x >= 0.8f || b.size.z >= 0.8f))
            {
                wallCount++;
                CreateBox($"WallTrim_{wallCount}", trimParent, new Vector3(b.center.x, b.max.y + 0.06f, b.center.z), new Vector3(b.size.x + 0.08f, 0.14f, b.size.z + 0.08f), mats.wallTrim, true, false);
                CreateBox($"WallBaseTrim_{wallCount}", baseTrimParent, new Vector3(b.center.x, b.min.y + 0.07f, b.center.z), new Vector3(b.size.x + 0.06f, 0.14f, b.size.z + 0.06f), mats.wallTrim, false, false);
            }
        }
    }

    private static int ApplyDinerMaterialsInPlace(DinerMaterialSet mats)
    {
        int updated = 0;

        bool hasBurgerOverlay = GameObject.Find("Floor_Burger_Main") != null;
        bool hasCafeOverlay = GameObject.Find("Floor_Cafe_Main") != null;
        updated += ApplyMaterialToNamedObjectCounted("Plane Khu Burger", hasBurgerOverlay ? mats.grass : mats.burgerFloor);
        updated += ApplyMaterialToNamedObjectCounted("Plane Khu Cafe", hasCafeOverlay ? mats.grass : mats.cafeFloor);

        GameObject envRoot = GameObject.Find(EnvRootName);
        if (envRoot != null)
        {
            Transform roadTiles = envRoot.transform.Find("02_Roads_DriveThru/Road_Tiles");
            Transform roadMarkings = envRoot.transform.Find("02_Roads_DriveThru/Road_Markings");
            bool hasProceduralStripes = roadMarkings != null && roadMarkings.Find("MainRoad_Dash_1") != null;

            foreach (MeshRenderer mr in envRoot.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (mr == null) continue;
                string n = mr.gameObject.name;

                if (n == "Grass_Outer_Backdrop") { AssignSingleMaterial(mr, mats.grass); updated++; }
                else if (n == "Floor_Burger_Main") { AssignSingleMaterial(mr, mats.burgerFloor); updated++; }
                else if (n == "Floor_Cafe_Main") { AssignSingleMaterial(mr, mats.cafeFloor); updated++; }
                else if (n == "Floor_Kitchen_Zone") { AssignSingleMaterial(mr, mats.kitchenFloor); updated++; }
                else if (n == "Floor_Office_HR_Upgrade") { AssignSingleMaterial(mr, mats.officeFloor); updated++; }
                else if (n == "Sidewalk_FrontMain" || n == "Sidewalk_SouthStrip") { AssignSingleMaterial(mr, mats.sidewalk); updated++; }
                else if (n == "Sidewalk_FrontCurb") { AssignSingleMaterial(mr, mats.sidewalkCurb); updated++; }
                else if (n.StartsWith("WallTrim_", StringComparison.OrdinalIgnoreCase) || n.StartsWith("WallBaseTrim_", StringComparison.OrdinalIgnoreCase))
                {
                    AssignSingleMaterial(mr, mats.wallTrim);
                    updated++;
                }
                else if (n.StartsWith("DT_Window_StopLine_", StringComparison.OrdinalIgnoreCase))
                {
                    AssignSingleMaterial(mr, mats.roadLineYellow);
                    updated++;
                }
                else if (n.StartsWith("CrossStripe_", StringComparison.OrdinalIgnoreCase) || n.StartsWith("MainRoad_Dash_", StringComparison.OrdinalIgnoreCase) || n.StartsWith("DT_NorthDash_", StringComparison.OrdinalIgnoreCase) || n.StartsWith("DT_WestDash_", StringComparison.OrdinalIgnoreCase))
                {
                    AssignSingleMaterial(mr, mats.roadLineWhite);
                    updated++;
                }
                else if (roadTiles != null && mr.transform.IsChildOf(roadTiles))
                {
                    bool usesColormap = mr.sharedMaterial != null && mr.sharedMaterial.HasProperty("_BaseMap") && mr.sharedMaterial.GetTexture("_BaseMap") != null;
                    Material targetRoad = (!hasProceduralStripes && usesColormap && mats.roadAsphaltColormap != null)
                        ? mats.roadAsphaltColormap
                        : mats.roadAsphalt;
                    AssignSingleMaterial(mr, targetRoad);
                    updated++;
                }
            }

            Transform natureRoot = envRoot.transform.Find("04_Nature_Trees");
            if (natureRoot != null)
            {
                updated += ApplyNaturePaletteToRoot(natureRoot.gameObject, mats);
            }
        }

        // Tuong & cua so ben ngoai Environment (khong dong vao furniture V2_Model!)
        foreach (MeshRenderer mr in UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
        {
            if (mr == null) continue;
            if (IsInsideEnvironment(mr.transform) || IsInsideV2Model(mr.transform)) continue;

            if (IsArchitectureWindowRenderer(mr))
            {
                AssignSingleMaterial(mr, mats.windowFrame);
                updated++;
            }
            else if (mr.gameObject.name.StartsWith("Wall", StringComparison.OrdinalIgnoreCase))
            {
                AssignSingleMaterial(mr, mats.wallBody);
                updated++;
            }
        }

        return updated;
    }

    private static int ApplyNaturePaletteToRoot(GameObject natureRoot, DinerMaterialSet mats)
    {
        if (natureRoot == null) return 0;
        int count = 0;

        foreach (MeshRenderer mr in natureRoot.GetComponentsInChildren<MeshRenderer>(true))
        {
            if (mr == null) continue;
            string goName = mr.gameObject.name;
            string lowerGo = goName.ToLowerInvariant();
            bool isTree = lowerGo.Contains("tree");
            bool isFlower = lowerGo.Contains("flower");
            bool isRockOrFence = lowerGo.Contains("rock") || lowerGo.Contains("fence") || lowerGo.Contains("stonepath");
            if (isRockOrFence) continue;

            Material[] shared = mr.sharedMaterials;
            if (shared == null || shared.Length == 0) continue;

            Material[] next = new Material[shared.Length];
            bool changed = false;
            Material chosenLeafMat = (Mathf.Abs(goName.GetHashCode()) % 2 == 0) ? mats.foliageForest : mats.foliageOlive;

            for (int i = 0; i < shared.Length; i++)
            {
                Material src = shared[i];
                next[i] = src;
                if (src == null) continue;

                string slot = src.name.ToLowerInvariant();
                if (isTree && (slot.Contains("wood") || slot.Contains("bark") || slot.Contains("birch") || slot.Contains("trunk")))
                {
                    if (next[i] != mats.treeTrunk)
                    {
                        next[i] = mats.treeTrunk;
                        changed = true;
                    }
                }
                else if (!isFlower && (slot.Contains("leaf") || slot.Contains("foliage") || slot.Contains("grass") || slot.Contains("bush")))
                {
                    if (next[i] != chosenLeafMat)
                    {
                        next[i] = chosenLeafMat;
                        changed = true;
                    }
                }
                else if (isFlower && (slot.Contains("leaf") || slot.Contains("grass")))
                {
                    if (next[i] != chosenLeafMat)
                    {
                        next[i] = chosenLeafMat;
                        changed = true;
                    }
                }
            }

            if (changed)
            {
                Undo.RecordObject(mr, "Style Nature Palette");
                mr.sharedMaterials = next;
                count++;
            }
        }

        return count;
    }

    private static void BuildRoadsAndDriveThru(
        Transform parent, float roadScale, bool hasCityColormap,
        Material matRoadAsphalt, Material matLineWhite, Material matLineYellow,
        Material matStreetMetal, Material matConeOrange)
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

        SpawnRoadTile(bendPrefab, "DT_Corner_NW", tileGroup, new Vector3(DriveThruWestX, roadY, DriveThruNorthZ), 90f, roadScale, matRoadAsphalt);

        for (int i = 1; i <= 14; i++)
        {
            float x = DriveThruWestX + i * TileSize;
            SpawnRoadTile(straightPrefab, $"DT_North_{i:00}", tileGroup, new Vector3(x, roadY, DriveThruNorthZ), 0f, roadScale, matRoadAsphalt);
            if (!hasCityColormap) CreateBox($"DT_NorthDash_{i:00}", markGroup, new Vector3(x, 0.042f, DriveThruNorthZ), new Vector3(1.5f, 0.01f, 0.22f), matLineWhite, false, false);
        }

        for (int i = 1; i <= 9; i++)
        {
            float z = DriveThruNorthZ - i * TileSize;
            SpawnRoadTile(straightPrefab, $"DT_West_{i:00}", tileGroup, new Vector3(DriveThruWestX, roadY, z), 90f, roadScale, matRoadAsphalt);
            if (!hasCityColormap && Mathf.Abs(z - 9.01f) > 2.2f) CreateBox($"DT_WestDash_{i:00}", markGroup, new Vector3(DriveThruWestX, 0.042f, z), new Vector3(0.22f, 0.01f, 1.5f), matLineWhite, false, false);
        }

        // Khung vang dung xe truoc cua so Drive-Thru
        CreateBox("DT_Window_StopLine_Top", markGroup, new Vector3(DriveThruWestX, 0.05f, 10.9f), new Vector3(2.8f, 0.01f, 0.28f), matLineYellow, false, false);
        CreateBox("DT_Window_StopLine_Bot", markGroup, new Vector3(DriveThruWestX, 0.05f, 7.1f), new Vector3(2.8f, 0.01f, 0.28f), matLineYellow, false, false);
        CreateBox("DT_Window_StopLine_Left", markGroup, new Vector3(DriveThruWestX - 1.3f, 0.05f, 9.0f), new Vector3(0.24f, 0.01f, 3.8f), matLineYellow, false, false);
        CreateBox("DT_Window_StopLine_Right", markGroup, new Vector3(DriveThruWestX + 1.3f, 0.05f, 9.0f), new Vector3(0.24f, 0.01f, 3.8f), matLineYellow, false, false);

        SpawnRoadTile(intersectPrefab, "MainRoad_TJunction", tileGroup, new Vector3(DriveThruWestX, roadY, MainRoadZ), 0f, roadScale, matRoadAsphalt);

        for (int k = -8; k <= 20; k++)
        {
            if (k == 0) continue;
            float x = DriveThruWestX + k * TileSize;
            bool isCrosswalk = (k == 2 || k == 7 || k == 10);
            GameObject prefab = isCrosswalk && crossingPrefab != null ? crossingPrefab : straightPrefab;
            SpawnRoadTile(prefab, isCrosswalk ? $"MainRoad_Crosswalk_{k}" : $"MainRoad_{k}", tileGroup, new Vector3(x, roadY, MainRoadZ), 0f, roadScale, matRoadAsphalt);

            if (!hasCityColormap)
            {
                if (isCrosswalk)
                {
                    for (int s = -2; s <= 2; s++) CreateBox($"CrossStripe_{k}_{s}", markGroup, new Vector3(x + s * 0.62f, 0.042f, MainRoadZ), new Vector3(0.32f, 0.01f, 3.1f), matLineWhite, false, false);
                }
                else
                {
                    CreateBox($"MainRoad_Dash_{k}", markGroup, new Vector3(x, 0.042f, MainRoadZ), new Vector3(1.6f, 0.01f, 0.24f), matLineWhite, false, false);
                }
            }
        }

        SpawnProp(signWarnPrefab, "Sign_DriveThru_Entry", parent, new Vector3(14.5f, 0.01f, 15.3f), 180f, 1.6f, hasCityColormap ? null : matConeOrange);
        SpawnProp(signStopPrefab, "Sign_DriveThru_Window", parent, new Vector3(-15.5f, 0.01f, 6.2f), -90f, 1.6f, hasCityColormap ? null : matConeOrange);
        SpawnProp(conePrefab, "Cone_DT_1", parent, new Vector3(-15.4f, 0.01f, 15.3f), 0f, 1.4f, hasCityColormap ? null : matConeOrange);
        SpawnProp(conePrefab, "Cone_DT_2", parent, new Vector3(-15.4f, 0.01f, 13.8f), 20f, 1.4f, hasCityColormap ? null : matConeOrange);
        SpawnProp(trafficLightPrefab, "TrafficLight_TJunction", parent, new Vector3(-14.9f, 0.01f, -19.8f), 180f, 1.7f, hasCityColormap ? null : matStreetMetal);
    }

    private static void BuildSidewalksAndV2DinerProps(
        Transform parent, bool hasCityColormap,
        Material matSidewalk, Material matSidewalkCurb, Material matStreetMetal, Material matDumpster)
    {
        // San hien + Via he mat tien tu cua Z=-15.0 -> bo via Z=-20.4
        CreateBox("Sidewalk_FrontMain", parent, new Vector3(10.5f, 0.022f, -17.70f), new Vector3(51.4f, 0.044f, 5.41f), matSidewalk, false, false);
        CreateBox("Sidewalk_FrontCurb", parent, new Vector3(10.5f, 0.028f, -20.38f), new Vector3(51.4f, 0.056f, 0.24f), matSidewalkCurb, false, false);
        CreateBox("Sidewalk_SouthStrip", parent, new Vector3(10.5f, 0.022f, -25.25f), new Vector3(88f, 0.044f, 1.8f), matSidewalk, false, false);

        // Loi da buoc dao vao cua Cafe
        GameObject stonePathPrefab = LoadFbx(NaturePackDir + "/path_stone.fbx");
        if (stonePathPrefab != null)
        {
            for (int i = 0; i < 4; i++)
            {
                SpawnProp(stonePathPrefab, $"Cafe_StonePath_{i + 1}", parent, new Vector3(21.6f, 0.05f, -15.2f - i * 1.35f), i * 35f, 1.5f, null);
            }
        }

        // Den duong, thung rac cong nghiep & cot dien sau quan
        GameObject lightCurvedPrefab = LoadFbx(CityPackDir + "/light-curved.fbx");
        GameObject lightSquarePrefab = LoadFbx(CityPackDir + "/light-square.fbx");
        GameObject dumpsterPrefab = LoadFbx(CityPackDir + "/dumpster.fbx");
        GameObject elecPolePrefab = LoadFbx(CityPackDir + "/electricity-pole.fbx");

        float[] frontLampXs = { -6.0f, 6.0f, 18.0f, 30.0f };
        for (int i = 0; i < frontLampXs.Length; i++)
            SpawnProp(lightCurvedPrefab, $"StreetLamp_Front_{i + 1}", parent, new Vector3(frontLampXs[i], 0.04f, -20.0f), 180f, 1.75f, hasCityColormap ? null : matStreetMetal);

        float[] southLampXs = { -12.0f, 2.0f, 16.0f, 32.0f };
        for (int i = 0; i < southLampXs.Length; i++)
            SpawnProp(lightCurvedPrefab, $"StreetLamp_South_{i + 1}", parent, new Vector3(southLampXs[i], 0.04f, -24.6f), 0f, 1.75f, hasCityColormap ? null : matStreetMetal);

        SpawnProp(lightSquarePrefab, "CafeLamp_1", parent, new Vector3(36.2f, 0.02f, -12.0f), -90f, 1.6f, hasCityColormap ? null : matStreetMetal);
        SpawnProp(lightSquarePrefab, "CafeLamp_2", parent, new Vector3(36.2f, 0.02f, 4.0f), -90f, 1.6f, hasCityColormap ? null : matStreetMetal);

        SpawnProp(dumpsterPrefab, "Back_Dumpster_1", parent, new Vector3(36.8f, 0.01f, 12.8f), 90f, 1.7f, hasCityColormap ? null : matDumpster);
        SpawnProp(dumpsterPrefab, "Back_Dumpster_2", parent, new Vector3(36.8f, 0.01f, 10.6f), 90f, 1.7f, hasCityColormap ? null : matDumpster);
        SpawnProp(elecPolePrefab, "Back_ElectricityPole_1", parent, new Vector3(37.5f, 0.01f, 20.5f), 0f, 1.8f, hasCityColormap ? null : matStreetMetal);
        SpawnProp(elecPolePrefab, "Back_ElectricityPole_2", parent, new Vector3(12.0f, 0.01f, 20.5f), 0f, 1.8f, hasCityColormap ? null : matStreetMetal);
    }

    private static void BuildNatureAndGarden(Transform parent)
    {
        System.Random rng = new System.Random(2026);
        GameObject[] tallTrees = LoadValidFbx(NaturePackDir + "/tree_oak.fbx", NaturePackDir + "/tree_detailed.fbx", NaturePackDir + "/tree_default.fbx", NaturePackDir + "/tree_pineRoundA.fbx", NaturePackDir + "/tree_pineRoundB.fbx", NaturePackDir + "/tree_simple.fbx");
        GameObject[] autumnTrees = LoadValidFbx(NaturePackDir + "/tree_default_fall.fbx", NaturePackDir + "/tree_oak_fall.fbx", NaturePackDir + "/tree_simple_fall.fbx");
        GameObject[] bushes = LoadValidFbx(NaturePackDir + "/plant_bush.fbx", NaturePackDir + "/plant_bushSmall.fbx", NaturePackDir + "/plant_bushDetailed.fbx", NaturePackDir + "/plant_bushLarge.fbx");
        GameObject[] grasses = LoadValidFbx(NaturePackDir + "/grass.fbx", NaturePackDir + "/grass_large.fbx", NaturePackDir + "/grass_leafs.fbx");
        GameObject[] flowers = LoadValidFbx(NaturePackDir + "/flower_yellowA.fbx", NaturePackDir + "/flower_yellowB.fbx", NaturePackDir + "/flower_redA.fbx", NaturePackDir + "/flower_redB.fbx", NaturePackDir + "/flower_purpleA.fbx");
        GameObject[] rocks = LoadValidFbx(NaturePackDir + "/rock_smallA.fbx", NaturePackDir + "/rock_smallB.fbx", NaturePackDir + "/rock_smallC.fbx", NaturePackDir + "/rock_smallFlatA.fbx");
        GameObject fencePlanks = LoadFbx(NaturePackDir + "/fence_planks.fbx");
        GameObject fenceLow = LoadFbx(NaturePackDir + "/fence_simpleLow.fbx");

        Transform backWoods = CreateGroup("Trees_North_And_East", parent);
        Transform cafeGarden = CreateGroup("Cafe_Side_Garden", parent);
        Transform foregroundLow = CreateGroup("Foreground_Low_Foliage", parent);

        for (float x = -25f; x <= 49f; x += 5.2f)
        {
            for (int row = 0; row < 2; row++)
            {
                float jx = (float)(rng.NextDouble() * 2.2 - 1.1);
                float z = 22.0f + row * 5.2f + (float)(rng.NextDouble() * 1.8);
                GameObject tp = (rng.NextDouble() < 0.22 && autumnTrees.Length > 0) ? autumnTrees[rng.Next(autumnTrees.Length)] : (tallTrees.Length > 0 ? tallTrees[rng.Next(tallTrees.Length)] : null);
                SpawnProp(tp, $"NorthTree_{x:0}_{row}", backWoods, new Vector3(x + jx, 0f, z), (float)(rng.NextDouble() * 360.0), 2.1f + (float)rng.NextDouble() * 0.85f, null);
                if (bushes.Length > 0 && rng.NextDouble() < 0.65)
                    SpawnProp(bushes[rng.Next(bushes.Length)], $"NorthBush_{x:0}_{row}", backWoods, new Vector3(x + jx + 1.4f, 0f, z - 1.4f), (float)(rng.NextDouble() * 360.0), 1.6f + (float)rng.NextDouble() * 0.6f, null);
            }
        }
        for (float z = -12f; z <= 14f; z += 4.8f)
        {
            for (int col = 0; col < 2; col++)
            {
                float x = 42.0f + col * 5.0f + (float)(rng.NextDouble() * 1.8);
                float jz = (float)(rng.NextDouble() * 1.8 - 0.9);
                GameObject tp = (rng.NextDouble() < 0.25 && autumnTrees.Length > 0) ? autumnTrees[rng.Next(autumnTrees.Length)] : (tallTrees.Length > 0 ? tallTrees[rng.Next(tallTrees.Length)] : null);
                SpawnProp(tp, $"EastTree_{z:0}_{col}", backWoods, new Vector3(x, 0f, z + jz), (float)(rng.NextDouble() * 360.0), 2.0f + (float)rng.NextDouble() * 0.8f, null);
            }
        }
        if (fencePlanks != null)
        {
            for (float z = -11f; z <= 6f; z += 2.2f)
                SpawnProp(fencePlanks, $"CafeFence_E_{z:0}", cafeGarden, new Vector3(40.2f, 0f, z), 90f, 2.2f, null);
        }
        for (int i = 0; i < 10; i++)
        {
            float fx = 36.4f + (float)(rng.NextDouble() * 3.0);
            float fz = -11.0f + i * 1.7f;
            if (flowers.Length > 0) SpawnProp(flowers[rng.Next(flowers.Length)], $"CafeFlower_{i}", cafeGarden, new Vector3(fx, 0f, fz), (float)(rng.NextDouble() * 360.0), 1.9f, null);
            if (bushes.Length > 0 && i % 2 == 0) SpawnProp(bushes[rng.Next(bushes.Length)], $"CafeBush_{i}", cafeGarden, new Vector3(38.8f, 0f, fz), (float)(rng.NextDouble() * 360.0), 1.4f, null);
        }
        if (fenceLow != null)
        {
            for (float x = -14f; x <= 38f; x += 4.4f)
                SpawnProp(fenceLow, $"SouthFence_{x:0}", foregroundLow, new Vector3(x, 0f, -27.0f), 0f, 2.1f, null);
        }
        for (int i = 0; i < 28; i++)
        {
            float x = -28f + i * 2.7f + (float)(rng.NextDouble() * 1.4 - 0.7);
            float z = -28.2f - (float)(rng.NextDouble() * 5.5);
            if (bushes.Length > 0 && i % 3 == 0) SpawnProp(bushes[rng.Next(bushes.Length)], $"SouthBush_{i}", foregroundLow, new Vector3(x, 0f, z), (float)(rng.NextDouble() * 360.0), 1.35f + (float)rng.NextDouble() * 0.4f, null);
            if (flowers.Length > 0) SpawnProp(flowers[rng.Next(flowers.Length)], $"SouthFlower_{i}", foregroundLow, new Vector3(x + 0.9f, 0f, z + 0.6f), (float)(rng.NextDouble() * 360.0), 1.8f, null);
            if (grasses.Length > 0 && i % 2 == 0) SpawnProp(grasses[rng.Next(grasses.Length)], $"SouthGrass_{i}", foregroundLow, new Vector3(x - 0.7f, 0f, z - 0.5f), (float)(rng.NextDouble() * 360.0), 1.7f, null);
            if (rocks.Length > 0 && i % 5 == 0) SpawnProp(rocks[rng.Next(rocks.Length)], $"SouthRock_{i}", foregroundLow, new Vector3(x + 0.4f, 0f, z - 1.1f), (float)(rng.NextDouble() * 360.0), 1.4f, null);
        }
        for (float z = -16f; z <= 18f; z += 3.6f)
        {
            float x = -22.2f - (float)(rng.NextDouble() * 4.5);
            if (z > 8f && tallTrees.Length > 0) SpawnProp(tallTrees[rng.Next(tallTrees.Length)], $"WestNorthTree_{z:0}", backWoods, new Vector3(x - 2.0f, 0f, z), (float)(rng.NextDouble() * 360.0), 2.1f, null);
            if (bushes.Length > 0) SpawnProp(bushes[rng.Next(bushes.Length)], $"WestBush_{z:0}", foregroundLow, new Vector3(x, 0f, z), (float)(rng.NextDouble() * 360.0), 1.45f, null);
            if (flowers.Length > 0) SpawnProp(flowers[rng.Next(flowers.Length)], $"WestFlower_{z:0}", foregroundLow, new Vector3(x + 1.1f, 0f, z + 0.8f), (float)(rng.NextDouble() * 360.0), 1.8f, null);
        }
    }

    // =========================================================================
    // SAFETY & UTILITY HELPERS
    // =========================================================================
    private static bool EnsureTheme1SceneOpen()
    {
        var activeScene = EditorSceneManager.GetActiveScene();
        if (string.Equals(activeScene.name, "Theme 1_v2", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        bool openTheme1 = EditorUtility.DisplayDialog(
            "Canh bao nham Scene!",
            $"Ban dang mo Scene '{activeScene.name}', khong phai 'Theme 1_v2'.\n\nBan co muon tu dong mo '{Theme1ScenePath}' roi chay Theme 1 (v2) khong?",
            "Mo Theme 1_v2 & Chay",
            "Huy"
        );
        if (!openTheme1) return false;

        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return false;
        EditorSceneManager.OpenScene(Theme1ScenePath, OpenSceneMode.Single);
        return true;
    }

    private static List<Transform> CollectAllSceneTransforms()
    {
        List<Transform> list = new List<Transform>();
        var activeScene = EditorSceneManager.GetActiveScene();
        foreach (GameObject root in activeScene.GetRootGameObjects())
        {
            if (root == null) continue;
            list.AddRange(root.GetComponentsInChildren<Transform>(true));
        }
        return list;
    }

    private static bool IsInsideEnvironment(Transform t)
    {
        Transform cur = t;
        while (cur != null)
        {
            if (cur.name == EnvRootName) return true;
            cur = cur.parent;
        }
        return false;
    }

    private static bool IsGameplayAnchorName(string name)
    {
        string lower = name.ToLowerInvariant();
        return lower.Contains("point") || lower.Contains("canvas") || lower.Contains("zone")
            || lower.Contains("pad_") || lower.Contains("trigger") || lower.Contains("spawn")
            || lower.Contains("queue") || lower.Contains("collider");
    }

    private static bool HasCustomGameplayComponent(GameObject go)
    {
        MonoBehaviour[] scripts = go.GetComponentsInChildren<MonoBehaviour>(true);
        return scripts != null && scripts.Length > 0;
    }

    private static void RemoveExistingV2Child(Transform parent)
    {
        List<GameObject> oldModels = new List<GameObject>();
        for (int i = 0; i < parent.childCount; i++)
        {
            Transform ch = parent.GetChild(i);
            if (ch.name == V2ModelTagName) oldModels.Add(ch.gameObject);
        }
        foreach (GameObject go in oldModels) Undo.DestroyObjectImmediate(go);
    }

    private static void RemoveExistingDinerProps()
    {
        GameObject oldProps = GameObject.Find("Theme1_V2_DinerProps");
        if (oldProps != null)
        {
            Undo.DestroyObjectImmediate(oldProps);
        }
    }

    private static void ApplyWarmToonLighting()
    {
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = ParseHex("#DCE8F5");
        RenderSettings.ambientEquatorColor = ParseHex("#D6CFC5");
        RenderSettings.ambientGroundColor = ParseHex("#8C8278");

        Light[] lights = UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None);
        foreach (Light l in lights)
        {
            if (l.type == LightType.Directional)
            {
                Undo.RecordObject(l, "Apply Classic Diner Directional Light");
                Undo.RecordObject(l.transform, "Rotate Classic Diner Directional Light");
                l.color = ParseHex("#FFF4E0");
                l.intensity = 1.08f;
                l.transform.rotation = Quaternion.Euler(50f, -35f, 0f);
                l.shadows = LightShadows.Soft;
                l.shadowStrength = 0.60f;
                break;
            }
        }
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
            go.transform.position += new Vector3(0f, groundPos.y - b.min.y, 0f);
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
        if (prefab == null) return CreateBox(name, parent, pos + new Vector3(0f, 0.01f, 0f), new Vector3(TileSize, 0.02f, TileSize), fallbackMat, false, false);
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

    private static float MeasureModelUniformScale(string assetPath, float desiredHorizontalSize, float defaultScale)
    {
        GameObject prefab = LoadFbx(assetPath);
        if (prefab == null) return defaultScale;

        GameObject probe = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        probe.transform.position = Vector3.zero;
        probe.transform.rotation = Quaternion.identity;
        probe.transform.localScale = Vector3.one;

        float scale = defaultScale;
        MeshRenderer[] mrs = probe.GetComponentsInChildren<MeshRenderer>(true);
        if (mrs.Length > 0)
        {
            Bounds b = mrs[0].bounds;
            for (int i = 1; i < mrs.Length; i++) b.Encapsulate(mrs[i].bounds);
            float measured = Mathf.Max(b.size.x, b.size.z);
            if (measured > 0.01f) scale = desiredHorizontalSize / measured;
        }
        UnityEngine.Object.DestroyImmediate(probe);
        return scale;
    }

    private static GameObject LoadFbx(string assetPath) => AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);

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

    private static Texture2D LoadFirstCityColormapTexture()
    {
        string[] guids = AssetDatabase.FindAssets("colormap t:Texture2D", new[] { CityPackDir });
        if (guids == null || guids.Length == 0) return null;
        string texPath = AssetDatabase.GUIDToAssetPath(guids[0]);
        return AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
    }

    private static bool IsInsideV2Model(Transform t)
    {
        Transform cur = t;
        while (cur != null)
        {
            if (cur.name == V2ModelTagName) return true;
            cur = cur.parent;
        }
        return false;
    }

    private static bool IsArchitectureWindowRenderer(MeshRenderer mr)
    {
        if (mr == null) return false;
        string lower = mr.gameObject.name.ToLowerInvariant();
        if (lower.Contains("drivethru") || lower.Contains("quay giao")) return false;
        return lower.Contains("windowframe") || lower.Contains("window_frame")
            || (lower.Contains("window") && mr.transform.parent != null && mr.transform.parent.name.StartsWith("Wall", StringComparison.OrdinalIgnoreCase));
    }

    private static void AssignSingleMaterial(MeshRenderer mr, Material mat)
    {
        if (mr == null || mat == null) return;
        Undo.RecordObject(mr, "Update Diner Material");
        mr.sharedMaterial = mat;
    }

    private static void ApplyMaterialToNamedObject(string objName, Material mat)
    {
        ApplyMaterialToNamedObjectCounted(objName, mat);
    }

    private static int ApplyMaterialToNamedObjectCounted(string objName, Material mat)
    {
        GameObject go = GameObject.Find(objName);
        if (go == null) return 0;
        MeshRenderer mr = go.GetComponent<MeshRenderer>();
        if (mr != null)
        {
            AssignSingleMaterial(mr, mat);
            return 1;
        }
        return 0;
    }

    private static Texture2D GetOrCreateCheckeredTileTexture(string texName, string hexA, string hexB, string hexGrout)
    {
        const int size = 256;
        const int half = size / 2;
        const int groutWidth = 2;

        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, true, false);
        Color colA = ParseHex(hexA);
        Color colB = ParseHex(hexB);
        Color colGrout = ParseHex(hexGrout);

        for (int y = 0; y < size; y++)
        {
            bool top = y >= half;
            bool seamY = (y % half) < groutWidth;
            for (int x = 0; x < size; x++)
            {
                bool right = x >= half;
                bool seamX = (x % half) < groutWidth;
                if (seamX || seamY)
                {
                    tex.SetPixel(x, y, colGrout);
                }
                else
                {
                    tex.SetPixel(x, y, (top == right) ? colA : colB);
                }
            }
        }
        tex.Apply();
        return SaveAndImportProceduralTexture(texName, tex);
    }

    private static Texture2D GetOrCreateCafeWoodPlankTexture(string texName, string baseHex)
    {
        const int size = 256;
        const int plankRows = 4;
        const int rowHeight = size / plankRows;

        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, true, false);
        Color baseCol = ParseHex(baseHex);
        Color seamCol = baseCol * 0.80f;
        seamCol.a = 1f;

        Color[] rowTones =
        {
            baseCol,
            baseCol * 0.95f,
            baseCol * 1.04f,
            baseCol * 0.97f
        };

        for (int y = 0; y < size; y++)
        {
            int row = y / rowHeight;
            int localY = y % rowHeight;
            bool hSeam = localY < 2;
            int vertJointX = (row % 2 == 0) ? 128 : 64;
            int vertJointX2 = (row % 2 == 0) ? 0 : 192;

            Color plankBase = rowTones[row % rowTones.Length];
            plankBase.a = 1f;

            for (int x = 0; x < size; x++)
            {
                bool vSeam = Mathf.Abs(x - vertJointX) < 2 || Mathf.Abs(x - vertJointX2) < 2;
                if (hSeam || vSeam)
                {
                    tex.SetPixel(x, y, seamCol);
                }
                else
                {
                    float grain = 0.985f + 0.03f * Mathf.Sin((y * 0.45f) + (x * 0.08f));
                    Color px = plankBase * grain;
                    px.a = 1f;
                    tex.SetPixel(x, y, px);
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

    private static Material GetOrCreateLitMaterial(string matName, string hexColor, float smoothness, float metallic = 0f)
    {
        return GetOrCreateTexturedLitMaterial(matName, null, hexColor, smoothness, metallic, Vector2.one);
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
