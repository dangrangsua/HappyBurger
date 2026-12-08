using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Cập nhật Prefab Assets/Prefabs/Trash.prefab sang model giấy vo tròn mới (Assets/Prefabs/Trash_Model.fbx)
/// mà giữ nguyên GUID của Trash.prefab để toàn bộ bàn ăn ở cả 3 Theme tự động cập nhật ngay.
/// </summary>
public static class TrashPrefabUpdater
{
    private const string TRASH_PREFAB_PATH = "Assets/Prefabs/Trash.prefab";
    private const string TRASH_FBX_PATH = "Assets/Prefabs/Trash_Model.fbx";

    [MenuItem("HappyBurger/Prefabs/Apply New Trash Model to Trash.prefab (All 3 Themes)", false, 20)]
    public static void ApplyNewTrashModel()
    {
        AssetDatabase.ImportAsset(TRASH_FBX_PATH, ImportAssetOptions.ForceUpdate);
        GameObject fbx = AssetDatabase.LoadAssetAtPath<GameObject>(TRASH_FBX_PATH);
        if (fbx == null)
        {
            Debug.LogError($"[TrashPrefabUpdater] Không tìm thấy {TRASH_FBX_PATH}. Hãy chắc chắn file FBX đã được import.");
            return;
        }

        GameObject root = PrefabUtility.LoadPrefabContents(TRASH_PREFAB_PATH);
        if (root == null)
        {
            Debug.LogError($"[TrashPrefabUpdater] Không mở được {TRASH_PREFAB_PATH}.");
            return;
        }

        try
        {
            // Reset root scale về (1,1,1) thay cho (0.3, 0.3, 0.3) của khối Cube cũ
            root.transform.localPosition = Vector3.zero;
            root.transform.localRotation = Quaternion.identity;
            root.transform.localScale = Vector3.one;

            // Xóa MeshFilter / MeshRenderer của khối Cube mặc định cũ trên root
            MeshRenderer oldMr = root.GetComponent<MeshRenderer>();
            if (oldMr != null) Object.DestroyImmediate(oldMr);
            MeshFilter oldMf = root.GetComponent<MeshFilter>();
            if (oldMf != null) Object.DestroyImmediate(oldMf);

            // Xóa visual cũ nếu chạy lại
            for (int i = root.transform.childCount - 1; i >= 0; i--)
            {
                Object.DestroyImmediate(root.transform.GetChild(i).gameObject);
            }

            // Gắn Trash_Model.fbx làm con sạch sẽ (đáy Y = 0)
            GameObject visual = (GameObject)PrefabUtility.InstantiatePrefab(fbx, root.transform);
            visual.name = "Trash_Visual";
            visual.transform.localPosition = Vector3.zero;
            visual.transform.localRotation = Quaternion.identity;
            visual.transform.localScale = Vector3.one;

            PrefabUtility.SaveAsPrefabAsset(root, TRASH_PREFAB_PATH);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }

        // Gán dự phòng cho bất kỳ DiningTable nào trong Scene hiện tại đang bị trống trashPrefab
        GameObject updatedPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(TRASH_PREFAB_PATH);
        DiningTable[] tables = Object.FindObjectsByType<DiningTable>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        int fixedMissing = 0;
        foreach (DiningTable dt in tables)
        {
            if (dt != null && dt.trashPrefab == null)
            {
                dt.trashPrefab = updatedPrefab;
                EditorUtility.SetDirty(dt);
                fixedMissing++;
            }
        }
        if (fixedMissing > 0)
        {
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        }

        AssetDatabase.SaveAssets();
        Debug.Log($"[TrashPrefabUpdater] Đã thay xong model giấy vo tròn mới vào {TRASH_PREFAB_PATH} (áp dụng tự động cho toàn bộ bàn ăn ở cả 3 Theme; gán bổ sung {fixedMissing} bàn trống trong Scene hiện tại).");
    }
}
