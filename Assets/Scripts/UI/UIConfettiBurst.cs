using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Hiệu ứng pháo giấy UI (Image / RectTransform) bắn bung trực tiếp lên trên cùng của UICanvas.
/// - Không bị Popup hoặc lớp nền tối che khuất.
/// - Dùng Time.unscaledDeltaTime nên chạy mượt ngay cả khi game pause.
/// - Tắt raycastTarget nên không bao giờ chặn click nút CLAIM / X.
/// </summary>
public class UIConfettiBurst : MonoBehaviour
{
    private struct Piece
    {
        public RectTransform rect;
        public Image img;
        public Vector2 velocity;
        public float rotSpeed;
        public float flutterPhase;
        public float flutterSpeed;
        public float age;
        public float lifetime;
        public Color baseColor;
    }

    private static readonly Color[] Palette =
    {
        new Color(1f, 0.28f, 0.34f, 1f), // Coral Red
        new Color(1f, 0.84f, 0.14f, 1f), // Sunny Yellow
        new Color(0.18f, 0.86f, 0.42f, 1f), // Emerald Green
        new Color(0.20f, 0.70f, 1f, 1f), // Sky Blue
        new Color(0.75f, 0.38f, 1f, 1f), // Violet
        new Color(1f, 0.48f, 0.76f, 1f), // Hot Pink
        new Color(1f, 0.56f, 0.14f, 1f), // Tangerine
        new Color(1f, 0.98f, 0.92f, 1f)  // Warm White
    };

    private readonly List<Piece> pieces = new List<Piece>();
    private const float Gravity = -1950f;
    private const float AirDrag = 1.6f;

    public static void Spawn(Transform canvasTransform, int count = 78)
    {
        if (canvasTransform == null) return;

        Canvas rootCanvas = canvasTransform.GetComponentInParent<Canvas>();
        Transform parent = rootCanvas != null ? rootCanvas.transform : canvasTransform;

        GameObject host = new GameObject("UI_Confetti_Overlay", typeof(RectTransform));
        host.transform.SetParent(parent, false);
        host.transform.SetAsLastSibling();

        RectTransform rt = host.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        UIConfettiBurst burst = host.AddComponent<UIConfettiBurst>();
        burst.Init(rt, count);
    }

    private void Init(RectTransform container, int count)
    {
        Vector2 size = container.rect.size;
        float w = size.x > 100f ? size.x : 1080f;
        float h = size.y > 100f ? size.y : 1920f;

        // 3 điểm bắn: pháo trái, pháo phải (cạnh popup) và chùm trung tâm
        Vector2 leftOrigin = new Vector2(-Mathf.Min(w * 0.34f, 420f), -h * 0.14f);
        Vector2 rightOrigin = new Vector2(Mathf.Min(w * 0.34f, 420f), -h * 0.14f);
        Vector2 centerOrigin = new Vector2(0f, h * 0.06f);

        for (int i = 0; i < count; i++)
        {
            GameObject go = new GameObject($"C_{i}", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(container, false);

            RectTransform prt = go.GetComponent<RectTransform>();
            prt.anchorMin = new Vector2(0.5f, 0.5f);
            prt.anchorMax = new Vector2(0.5f, 0.5f);

            bool isRibbon = (i % 4 != 0);
            float pw = isRibbon ? Random.Range(14f, 26f) : Random.Range(16f, 24f);
            float ph = isRibbon ? Random.Range(28f, 48f) : pw;
            prt.sizeDelta = new Vector2(pw, ph);

            Vector2 origin;
            Vector2 vel;
            int mode = i % 3;
            if (mode == 0)
            {
                // Pháo trái bắn chéo sang phải-trên
                origin = leftOrigin + new Vector2(Random.Range(-40f, 40f), Random.Range(-40f, 40f));
                vel = new Vector2(Random.Range(260f, 920f), Random.Range(950f, 1750f));
            }
            else if (mode == 1)
            {
                // Pháo phải bắn chéo sang trái-trên
                origin = rightOrigin + new Vector2(Random.Range(-40f, 40f), Random.Range(-40f, 40f));
                vel = new Vector2(Random.Range(-920f, -260f), Random.Range(950f, 1750f));
            }
            else
            {
                // Chùm giữa bung tròn quanh chữ LEVEL UP
                origin = centerOrigin + new Vector2(Random.Range(-140f, 140f), Random.Range(-60f, 80f));
                float ang = Random.Range(20f, 160f) * Mathf.Deg2Rad;
                float spd = Random.Range(650f, 1550f);
                vel = new Vector2(Mathf.Cos(ang) * spd, Mathf.Sin(ang) * spd);
            }

            prt.anchoredPosition = origin;
            prt.localRotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));

            Image img = go.GetComponent<Image>();
            Color col = Palette[Random.Range(0, Palette.Length)];
            img.color = col;
            img.raycastTarget = false;

            pieces.Add(new Piece
            {
                rect = prt,
                img = img,
                velocity = vel,
                rotSpeed = Random.Range(-480f, 480f),
                flutterPhase = Random.Range(0f, Mathf.PI * 2f),
                flutterSpeed = Random.Range(8f, 16f),
                age = 0f,
                lifetime = Random.Range(1.75f, 2.55f),
                baseColor = col
            });
        }
    }

    private void Update()
    {
        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
        int alive = 0;

        for (int i = 0; i < pieces.Count; i++)
        {
            Piece p = pieces[i];
            if (p.rect == null) continue;

            p.age += dt;
            if (p.age >= p.lifetime)
            {
                p.rect.gameObject.SetActive(false);
                pieces[i] = p;
                continue;
            }

            alive++;
            // Gravity + air drag + subtle horizontal sway
            p.velocity.y += Gravity * dt;
            p.velocity *= Mathf.Max(0f, 1f - AirDrag * dt);
            float sway = Mathf.Sin(p.flutterPhase + p.age * p.flutterSpeed * 0.6f) * 90f;

            Vector2 pos = p.rect.anchoredPosition;
            pos.x += (p.velocity.x + sway) * dt;
            pos.y += p.velocity.y * dt;
            p.rect.anchoredPosition = pos;

            // Spin + paper-tumbling 3D illusion via Y-scale oscillation
            p.rect.Rotate(0f, 0f, p.rotSpeed * dt);
            float tumble = Mathf.Cos(p.flutterPhase + p.age * p.flutterSpeed);
            p.rect.localScale = new Vector3(1f, Mathf.Sign(tumble) * Mathf.Max(0.22f, Mathf.Abs(tumble)), 1f);

            // Fade out cleanly during final 30% of lifetime
            float t = p.age / p.lifetime;
            if (t > 0.7f && p.img != null)
            {
                Color c = p.baseColor;
                c.a = Mathf.Clamp01(1f - (t - 0.7f) / 0.3f);
                p.img.color = c;
            }

            pieces[i] = p;
        }

        if (alive == 0)
        {
            Destroy(gameObject);
        }
    }
}
