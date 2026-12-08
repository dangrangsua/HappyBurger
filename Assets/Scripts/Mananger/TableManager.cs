using System.Collections.Generic;
using UnityEngine;

public class TableManager : MonoBehaviour
{
    public static TableManager Instance;

    [Header("Danh sách Bàn khu chính (Theme 1: Burger | Theme 2: Biển | Theme 3: Rạp)")]
    public List<DiningTable> burgerTables = new List<DiningTable>();

    [Header("Danh sách Bàn khu phụ (Theme 1: Cafe | Theme 2: Bar | Theme 3: Bàn tròn)")]
    public List<DiningTable> cafeTables = new List<DiningTable>();

    [Header("Danh sách Bàn mở rộng (Tuỳ chọn cho Theme mới)")]
    public List<DiningTable> extraTables = new List<DiningTable>();

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
    }

    // Tìm bàn khu chính còn dư ít nhất 1 ghế (giữ tương thích Theme 1)
    public DiningTable GetBurgerTable()
    {
        return FindFirstEmptyIn(burgerTables);
    }

    // Tìm bàn khu phụ còn dư ít nhất 1 ghế (giữ tương thích Theme 1)
    public DiningTable GetCafeTable()
    {
        return FindFirstEmptyIn(cafeTables);
    }

    // Tìm bàn bất kỳ chấp nhận loại món foodType và còn ghế trống (dùng cho mọi Theme)
    public DiningTable GetTableForFood(FoodType foodType)
    {
        foreach (DiningTable table in GetAllTables())
        {
            if (table != null && table.AcceptsFood(foodType) && table.HasEmptySeat())
            {
                return table;
            }
        }
        return null;
    }

    public List<DiningTable> GetAllTables()
    {
        List<DiningTable> result = new List<DiningTable>();
        AppendUnique(result, burgerTables);
        AppendUnique(result, cafeTables);
        AppendUnique(result, extraTables);

        // Fallback nếu scene mới quên kéo bàn vào danh sách
        if (result.Count == 0)
        {
            DiningTable[] found = FindObjectsByType<DiningTable>(FindObjectsSortMode.None);
            for (int i = 0; i < found.Length; i++)
            {
                if (found[i] != null) result.Add(found[i]);
            }
        }

        return result;
    }

    private DiningTable FindFirstEmptyIn(List<DiningTable> list)
    {
        if (list == null) return null;
        for (int i = 0; i < list.Count; i++)
        {
            if (list[i] != null && list[i].HasEmptySeat())
            {
                return list[i];
            }
        }
        return null;
    }

    private void AppendUnique(List<DiningTable> target, List<DiningTable> source)
    {
        if (source == null) return;
        for (int i = 0; i < source.Count; i++)
        {
            DiningTable t = source[i];
            if (t != null && !target.Contains(t))
            {
                target.Add(t);
            }
        }
    }
}
