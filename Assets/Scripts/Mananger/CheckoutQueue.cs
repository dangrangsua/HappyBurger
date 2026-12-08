using System.Collections.Generic;
using UnityEngine;

public class CheckoutQueue : MonoBehaviour
{
    public static CheckoutQueue Instance;

    [Header("Cài đặt Hàng đợi")]
    public bool isDefaultQueue = true; // Chỉ hàng Burger chính giữ Singleton Instance mặc định
    public Transform startPoint; // Điểm đứng thanh toán (đầu hàng)
    public Vector3 queueDirection = new Vector3(0, 0, -1); // Hướng hàng kéo dài ra phía sau
    public float spacing = 1.5f; // Khoảng cách giữa 2 khách
    public int maxQueue = 10;    // Tối đa 10 người

    // Danh sách khách đang đứng trong hàng
    private List<CustomerAI> line = new List<CustomerAI>();

    private void Awake()
    {
        if (isDefaultQueue && Instance == null) Instance = this;
    }

    public bool IsFull()
    {
        line.RemoveAll(c => c == null);
        return line.Count >= maxQueue;
    }

    // AI gọi hàm này để xin vào hàng
    public void JoinLine(CustomerAI customer)
    {
        if (customer != null && !line.Contains(customer))
        {
            line.Add(customer);
            UpdateLinePositions(); // Xếp lại đội hình
        }
    }

    // AI gọi hàm này để rời hàng (khi đã có bàn)
    public void LeaveLine(CustomerAI customer)
    {
        line.RemoveAll(c => c == null);
        if (line.Contains(customer))
        {
            line.Remove(customer);
            UpdateLinePositions(); // Báo những người phía sau nhích lên
        }
    }

    // Tính toán tọa độ cho từng người
    private void UpdateLinePositions()
    {
        line.RemoveAll(c => c == null);
        if (startPoint == null) return;

        for (int i = 0; i < line.Count; i++)
        {
            // Tọa độ = Điểm đầu + (Hướng * khoảng cách * thứ tự)
            Vector3 targetPos = startPoint.position + queueDirection.normalized * (i * spacing);
            line[i].MoveToQueuePosition(targetPos, i);
        }
    }
}