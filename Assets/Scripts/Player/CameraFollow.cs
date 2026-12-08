using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    [Header("Mục tiêu đi theo")]
    public Transform target;

    [Header("Độ mượt (Càng nhỏ càng mượt, lùi về sau)")]
    public float smoothSpeed = 10f;

    // Khoảng cách cố định từ Camera đến Player
    private Vector3 offset;

    void Start()
    {
        // Khi bắt đầu game, tự động lấy khoảng cách hiện tại giữa Cam và Player làm chuẩn
        if (target != null)
        {
            offset = transform.position - target.position;
        }
    }

    // Luôn dùng LateUpdate cho Camera để tránh giật lag khi Player di chuyển trong Update
    void LateUpdate()
    {
        if (target == null) return;

        // Tính toán vị trí Camera cần bay tới
        Vector3 desiredPosition = target.position + offset;
        
        // Làm mượt chuyển động bằng Lerp
        transform.position = Vector3.Lerp(transform.position, desiredPosition, smoothSpeed * Time.deltaTime);
    }
}