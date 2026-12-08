using UnityEngine;

public enum FoodType
{
    // Theme 1: Nhà Hàng Burger Cổ Điển
    Burger = 0,
    Coffee = 1,

    // Theme 2: Bãi Biển
    BBQ = 2,
    IceCream = 3,
    Mocktail = 4,

    // Theme 3: Rạp Phim
    Popcorn = 5,
    Hotdog = 6,
    Cola = 7
}

/// <summary>
/// Gắn lên Prefab đồ ăn (Burger, Coffee, BBQ, IceCream, Mocktail, Popcorn, Hotdog, Cola...)
/// để phân biệt loại món khi xếp tay và giao cho bàn/quầy ở mọi Theme.
/// </summary>
public class FoodItem : MonoBehaviour
{
    public FoodType foodType = FoodType.Burger;

    [Header("Tuỳ chỉnh khoảng cách xếp chồng (Để 0 = dùng mặc định)")]
    [Tooltip("Khoảng cách trục Y giữa 2 món cùng loại khi xếp chồng trên tay/bàn/khay")]
    public float stackHeightOverride = 0f;
    [Tooltip("Nâng món đầu tiên lên khỏi mặt bàn/khay (hữu ích nếu pivot nằm giữa thân model)")]
    public float baseYOffsetOverride = 0f;

    public static bool IsTallItem(FoodType type)
    {
        return type == FoodType.Coffee
            || type == FoodType.Mocktail
            || type == FoodType.IceCream
            || type == FoodType.Cola;
    }

    public static FoodType DetectFromPrefab(GameObject prefab, FoodType fallback = FoodType.Burger)
    {
        if (prefab == null) return fallback;

        FoodItem fi = prefab.GetComponent<FoodItem>();
        if (fi != null) return fi.foodType;

        string lower = prefab.name.ToLowerInvariant();
        if (lower.Contains("coffee") || lower.Contains("coffe") || lower.Contains("cafe")) return FoodType.Coffee;
        if (lower.Contains("bbq") || lower.Contains("grill") || lower.Contains("skewer")) return FoodType.BBQ;
        if (lower.Contains("icecream") || lower.Contains("ice_cream") || lower.Contains("kem")) return FoodType.IceCream;
        if (lower.Contains("mocktail") || lower.Contains("cocktail")) return FoodType.Mocktail;
        if (lower.Contains("popcorn") || lower.Contains("bap")) return FoodType.Popcorn;
        if (lower.Contains("hotdog")) return FoodType.Hotdog;
        if (lower.Contains("cola") || lower.Contains("soda")) return FoodType.Cola;
        if (lower.Contains("burger")) return FoodType.Burger;

        return fallback;
    }
}
