using UnityEngine;
using UnityEngine.Events;

public class InteractableZone : MonoBehaviour
{
    [Header("Settings")]
    public float requiredTime = 1f; // Thời gian cần đứng yên để kích hoạt
    public bool isInstant = false;  // Lấy đồ ăn thì ngay lập tức, nâng cấp thì cần chờ

    [Header("Events")]
    public UnityEvent OnInteract;   // Sự kiện kích hoạt khi chạy xong thanh tiến trình

    private bool isPlayerInside = false;
    private float timer = 0f;

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            isPlayerInside = true;
            if (isInstant) ExecuteAction();
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            isPlayerInside = false;
            timer = 0f; // Hủy tiến trình nếu bước ra ngoài
        }
    }

    private void Update()
    {
        if (!isPlayerInside || isInstant) return;

        // Nếu đứng trong vùng, tăng thời gian lên
        timer += Time.deltaTime;
        
        // TODO: Update UI vòng tròn fill amount tại đây (Sẽ làm ở bước sau)

        if (timer >= requiredTime)
        {
            ExecuteAction();
            timer = 0f; // Reset để có thể tương tác lại nếu cần
        }
    }

    private void ExecuteAction()
    {
        // Gọi tất cả các hàm được kéo vào trong Inspector
        OnInteract.Invoke();
    }
}