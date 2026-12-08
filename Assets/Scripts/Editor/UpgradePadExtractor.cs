using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditorInternal;
using UnityEngine;

/// <summary>
/// Tool tách riêng các ô nâng cấp (BuildingUpgrade) thành các GameObject Pad_* nằm dưới Progression_System
/// giống cấu trúc của Theme 1_v2 — dùng chung cho cả Theme 2 và Theme 3.
///
/// AN TOÀN TUYỆT ĐỐI:
/// - KHÔNG di chuyển hay reset bất kỳ vị trí bàn, máy, quầy, decor hay NavMesh nào bạn đã chỉnh.
/// - Giữ nguyên 100% cấu hình (levelCosts, levelModels, linkedDiningTable, linkedMachine...) của BuildingUpgrade.
/// - Giữ nguyên BoxCollider trigger của DiningTable / HR / Upgrade / Checkout trên object gốc.
/// </summary>
public static class UpgradePadExtractor
{
    [MenuItem("HappyBurger/Progression/Extract Upgrade Pads to Progression_System (Keep All Positions)", false, 20)]
    public static void ExtractPadsToProgressionSystem()
    {
        ProgressionManager pm = Object.FindFirstObjectByType<ProgressionManager>();
        if (pm == null)
        {
            EditorUtility.DisplayDialog(
                "Không tìm thấy Progression_System",
                "Scene hiện tại không có ProgressionManager (Progression_System). Hãy mở Theme 2 hoặc Theme 3 trước khi chạy.",
                "OK");
            return;
        }

        Transform progRoot = pm.transform;

        // Tìm tất cả BuildingUpgrade đang gắn trực tiếp trên bàn / máy / quầy (chưa nằm dưới Progression_System)
        BuildingUpgrade[] allUpgrades = Object.FindObjectsByType<BuildingUpgrade>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        List<BuildingUpgrade> toExtract = new List<BuildingUpgrade>();
        foreach (var bu in allUpgrades)
        {
            if (bu == null) continue;
            if (bu.transform.IsChildOf(progRoot)) continue; // Đã là Pad_* dưới Progression_System rồi -> bỏ qua
            toExtract.Add(bu);
        }

        if (toExtract.Count == 0)
        {
            EditorUtility.DisplayDialog(
                "Đã tách sẵn rồi!",
                "Tất cả BuildingUpgrade trong Scene hiện tại đều đã nằm dưới Progression_System.",
                "OK");
            return;
        }

        Undo.SetCurrentGroupName("Extract Upgrade Pads to Progression_System");
        int undoGroup = Undo.GetCurrentGroup();

        int extractedCount = 0;

        foreach (BuildingUpgrade oldBu in toExtract)
        {
            GameObject hostObj = oldBu.gameObject;
            string safeId = string.IsNullOrEmpty(oldBu.nodeId) ? hostObj.name : oldBu.nodeId;
            string padName = "Pad_" + safeId;

            // Tính vị trí đặt Pad phía trước/cạnh object gốc (tránh chui vào giữa thân model 3D)
            Vector3 worldPos = CalculateCleanPadWorldPosition(hostObj, oldBu);

            GameObject padObj = new GameObject(padName);
            Undo.RegisterCreatedObjectUndo(padObj, "Create " + padName);
            padObj.transform.SetParent(progRoot, true);
            padObj.transform.position = worldPos;
            padObj.transform.rotation = Quaternion.identity;
            padObj.transform.localScale = Vector3.one;

            // Copy 100% giá trị serialized của BuildingUpgrade sang Pad_*
            ComponentUtility.CopyComponent(oldBu);
            ComponentUtility.PasteComponentAsNew(padObj);

            BuildingUpgrade newBu = padObj.GetComponent<BuildingUpgrade>();
            if (newBu != null)
            {
                newBu.padLocalOffset = new Vector3(0f, 0.06f, 0f);
                newBu.upgradeCanvas = null; // Để tự tạo gọn tại tâm Pad_* khi Play
                EditorUtility.SetDirty(newBu);
            }

            // Gắn BoxCollider IsTrigger riêng cho Pad_* (khớp đúng padWorldSize)
            BoxCollider padCol = padObj.AddComponent<BoxCollider>();
            padCol.isTrigger = true;
            Vector2 padSize = (newBu != null && newBu.padWorldSize.x > 0.2f && newBu.padWorldSize.y > 0.2f)
                ? newBu.padWorldSize
                : new Vector2(1.9f, 1.9f);
            padCol.center = new Vector3(0f, 1.0f, 0f);
            padCol.size = new Vector3(padSize.x, 2.2f, padSize.y);

            // Xóa AutoUpgradePad con cũ trên hostObj (nếu có)
            Transform oldAutoPad = hostObj.transform.Find("AutoUpgradePad");
            if (oldAutoPad != null)
            {
                Undo.DestroyObjectImmediate(oldAutoPad.gameObject);
            }

            // Chỉ xóa component BuildingUpgrade cũ trên hostObj (GIỮ NGUYÊN BoxCollider của DiningTable / HR / Upgrade / Checkout!)
            Undo.DestroyObjectImmediate(oldBu);
            EditorUtility.SetDirty(hostObj);

            extractedCount++;
        }

        Undo.CollapseUndoOperations(undoGroup);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());

        Debug.Log($"[UpgradePadExtractor] Đã tách {extractedCount} ô nâng cấp thành Pad_* dưới '{progRoot.name}'! Giữ nguyên 100% vị trí các công trình.");
        EditorUtility.DisplayDialog(
            "Tách Pad thành công!",
            $"Đã tách {extractedCount} ô nâng cấp sang các GameObject Pad_* dưới '{progRoot.name}'.\n\n" +
            "- Mọi vị trí bàn, máy, quầy của bạn đều được giữ nguyên.\n" +
            "- Bây giờ bạn chỉ cần chọn từng Pad_* dưới Progression_System và kéo đi bất kỳ đâu (cả hình lẫn Collider trigger sẽ đi cùng nhau).\n" +
            "- Nhớ nhấn Ctrl + S để lưu Scene!",
            "OK");
    }

    private static Vector3 CalculateCleanPadWorldPosition(GameObject hostObj, BuildingUpgrade bu)
    {
        // Nếu padLocalOffset đã được đặt lệch ra sẵn, ưu tiên giữ đúng tọa độ world đó
        if (Mathf.Abs(bu.padLocalOffset.x) > 0.25f || Mathf.Abs(bu.padLocalOffset.z) > 0.25f)
        {
            Vector3 p = hostObj.transform.TransformPoint(bu.padLocalOffset);
            p.y = hostObj.transform.position.y;
            return p;
        }

        // Mặc định đặt lệch ra phía trước (hoặc -Z) một chút dựa theo kích thước model để không bị chui vào giữa bàn/máy
        float offsetDist = 1.65f;
        Renderer[] renderers = hostObj.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length > 0)
        {
            Bounds b = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
            {
                if (renderers[i] != null) b.Encapsulate(renderers[i].bounds);
            }
            float halfExtent = Mathf.Max(b.extents.x, b.extents.z);
            offsetDist = Mathf.Clamp(halfExtent + 0.85f, 1.35f, 2.6f);
        }

        Vector3 basePos = hostObj.transform.position;
        Vector3 dir = -Vector3.forward; // Đặt về phía trước hướng nhìn camera (-Z) cho dễ nhìn & dễ bước lên
        return new Vector3(basePos.x + dir.x * offsetDist, basePos.y, basePos.z + dir.z * offsetDist);
    }
}
