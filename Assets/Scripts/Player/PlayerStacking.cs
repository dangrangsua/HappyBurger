using System.Collections.Generic;
using UnityEngine;

public class PlayerStacking : MonoBehaviour
{
    [Header("Cài đặt Xếp chồng")]
    public Transform stackPoint;        // Kéo thả StackPoint vừa tạo vào đây
    public float itemHeight = 0.5f;     // Khoảng cách trục Y giữa 2 cái Burger
    public float coffeeItemHeight = 0.55f; // Khoảng cách trục Y giữa 2 cốc Coffee
    public int maxCapacity = 3;         // Sức chứa tối đa (Sau này dùng tiền nâng cấp)

    // Dùng Stack để quản lý danh sách đồ ăn trên tay (chỉ cầm 1 loại món mỗi lượt)
    private Stack<GameObject> stackedItems = new Stack<GameObject>();
    private FoodType currentFoodType = FoodType.Burger;

    public FoodType CurrentFoodType => currentFoodType;
    public int ItemCount => stackedItems.Count;

    // Kiểm tra xem tay còn chỗ trống nói chung
    public bool CanStack()
    {
        return stackedItems.Count < maxCapacity;
    }

    // Kiểm tra xem tay có thể nhặt thêm món loại foodType hay không (chỉ cầm 1 loại mỗi lượt)
    public bool CanStack(FoodType foodType)
    {
        if (stackedItems.Count >= maxCapacity) return false;
        return stackedItems.Count == 0 || currentFoodType == foodType;
    }

    // Kiểm tra xem trên tay có đồ không
    public bool HasItems()
    {
        return stackedItems.Count > 0;
    }

    // Kiểm tra trên tay có đúng loại món cần thiết không
    public bool HasItems(FoodType foodType)
    {
        return stackedItems.Count > 0 && currentFoodType == foodType;
    }

    // Hàm Nhặt đồ (tự nhận diện FoodItem hoặc tên Prefab)
    public void AddItem(GameObject itemPrefab)
    {
        FoodType detectedType = DetectFoodType(itemPrefab);
        AddItem(itemPrefab, detectedType);
    }

    // Hàm Nhặt đồ có chỉ định rõ loại món
    public void AddItem(GameObject itemPrefab, FoodType foodType)
    {
        if (itemPrefab == null) return;

        if (!CanStack(foodType))
        {
            Debug.Log("Tay đã đầy hoặc đang cầm loại món khác!");
            return;
        }

        if (stackedItems.Count == 0)
        {
            currentFoodType = foodType;
        }

        // Sinh ra cục đồ ăn mới
        GameObject newItem = Instantiate(itemPrefab, stackPoint);

        // Tính toán vị trí xếp chồng (ưu tiên stackHeightOverride trên FoodItem nếu có)
        FoodItem fi = newItem.GetComponent<FoodItem>();
        float stepHeight = (fi != null && fi.stackHeightOverride > 0f)
            ? fi.stackHeightOverride
            : (FoodItem.IsTallItem(foodType) ? coffeeItemHeight : itemHeight);
        float yOffset = stackedItems.Count * stepHeight;

        // Set vị trí tương đối (Local) so với StackPoint
        newItem.transform.localPosition = new Vector3(0, yOffset, 0);
        newItem.transform.localRotation = Quaternion.identity;

        // Đưa vào danh sách quản lý
        stackedItems.Push(newItem);
    }

    // Hàm Giao đồ bất kỳ trên cùng
    public GameObject RemoveItem()
    {
        if (HasItems())
        {
            return stackedItems.Pop();
        }
        return null;
    }

    // Hàm Giao đúng loại món cần thiết
    public GameObject RemoveItem(FoodType foodType)
    {
        if (HasItems(foodType))
        {
            return stackedItems.Pop();
        }
        return null;
    }

    private FoodType DetectFoodType(GameObject prefab)
    {
        return FoodItem.DetectFromPrefab(prefab, FoodType.Burger);
    }
}