using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Floating Virtual Joystick cho Mobile (chuẩn style Burger Please!).
/// Chạm giữ ở bất kỳ vùng trống nào trên màn hình sẽ hiện vòng tròn Joystick và kéo di chuyển.
/// Đặt object chứa script này làm con ĐẦU TIÊN trong UICanvas để không che các nút Setting/Upgrade/HR.
/// </summary>
public class FloatingJoystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
{
    [Header("Thành phần UI Joystick")]
    public RectTransform joystickBackground;
    public RectTransform joystickHandle;

    [Header("Cài đặt độ nhạy")]
    public float handleRange = 65f;
    public float deadZone = 0.08f;

    public Vector2 Direction { get; private set; }

    private RectTransform touchArea;
    private Canvas parentCanvas;
    private Camera uiCamera;
    private Vector2 pointerStartLocalPos;

    private void Awake()
    {
        touchArea = GetComponent<RectTransform>();
        parentCanvas = GetComponentInParent<Canvas>();
        if (parentCanvas != null && parentCanvas.renderMode != RenderMode.ScreenSpaceOverlay)
        {
            uiCamera = parentCanvas.worldCamera;
        }

        HideJoystick();
    }

    private void OnDisable()
    {
        HideJoystick();
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (Time.timeScale <= 0f || touchArea == null) return;

        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(touchArea, eventData.position, uiCamera, out Vector2 localPos))
        {
            pointerStartLocalPos = localPos;
            if (joystickBackground != null)
            {
                joystickBackground.anchoredPosition = localPos;
                joystickBackground.gameObject.SetActive(true);
            }
            if (joystickHandle != null)
            {
                joystickHandle.anchoredPosition = Vector2.zero;
            }
            Direction = Vector2.zero;
        }
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (Time.timeScale <= 0f || touchArea == null)
        {
            HideJoystick();
            return;
        }

        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(touchArea, eventData.position, uiCamera, out Vector2 currentLocalPos))
        {
            Vector2 delta = currentLocalPos - pointerStartLocalPos;
            float safeRange = Mathf.Max(10f, handleRange);
            Vector2 clamped = Vector2.ClampMagnitude(delta, safeRange);

            if (joystickHandle != null)
            {
                joystickHandle.anchoredPosition = clamped;
            }

            Vector2 normalized = clamped / safeRange;
            Direction = normalized.magnitude >= deadZone ? normalized : Vector2.zero;
        }
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        HideJoystick();
    }

    public void HideJoystick()
    {
        Direction = Vector2.zero;
        if (joystickHandle != null)
        {
            joystickHandle.anchoredPosition = Vector2.zero;
        }
        if (joystickBackground != null)
        {
            joystickBackground.gameObject.SetActive(false);
        }
    }
}
