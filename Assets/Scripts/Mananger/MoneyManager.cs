using UnityEngine;
using TMPro;

public class MoneyManager : MonoBehaviour
{
    public static MoneyManager Instance; // Cho phép các Script khác gọi dễ dàng

    [Header("UI Cài đặt")]
    public TextMeshProUGUI moneyText; // Kéo MoneyText vào đây
    
    // Biến lưu trữ tổng tiền
    public int totalMoney = 0; 

    void Awake()
    {
        // Khởi tạo Singleton
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    void Start()
    {
        UpdateUI();
    }

    // Hàm gọi khi nhặt được tiền
    public void AddMoney(int amount)
    {
        totalMoney = Mathf.Max(0, totalMoney + amount);
        if (amount > 0) DailyMissionManager.NotifyCashEarned(amount);
        UpdateUI();
    }

    // Hàm dùng cho SaveManager khi tải lại tiền đã lưu
    public void SetMoney(int amount)
    {
        totalMoney = Mathf.Max(0, amount);
        UpdateUI();
    }

    // Hàm cập nhật chữ trên màn hình
    void UpdateUI()
    {
        if (moneyText != null)
        {
            moneyText.text = "$ " + totalMoney;
        }
    }
}