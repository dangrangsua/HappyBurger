using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Đảm bảo World-Space OrderCanvas trên đầu khách hàng / xe luôn vẽ đè lên trên
/// mọi vật thể 3D (mái chòi lá, dù bãi biển, tường...) bằng Queue=Overlay + ZTest Always.
/// </summary>
public static class WorldBubbleOverlay
{
    private static Material cachedUiOverlayMaterial;
    private static readonly Dictionary<Material, Material> cachedTmpOverlayMaterials = new Dictionary<Material, Material>();

    public static void ApplyAlwaysOnTop(GameObject orderBubbleRoot, int sortingOrder = 50)
    {
        if (orderBubbleRoot == null) return;

        Canvas canvas = orderBubbleRoot.GetComponent<Canvas>();
        if (canvas != null)
        {
            canvas.overrideSorting = true;
            if (canvas.sortingOrder < sortingOrder)
            {
                canvas.sortingOrder = sortingOrder;
            }
        }

        Material uiMat = GetOrCreateUiOverlayMaterial();
        Graphic[] graphics = orderBubbleRoot.GetComponentsInChildren<Graphic>(true);

        for (int i = 0; i < graphics.Length; i++)
        {
            Graphic g = graphics[i];
            if (g == null) continue;

            if (g is TMP_Text tmp)
            {
                ApplyTmpOverlayMaterial(tmp);
            }
            else if (uiMat != null)
            {
                g.material = uiMat;
            }
        }
    }

    private static Material GetOrCreateUiOverlayMaterial()
    {
        if (cachedUiOverlayMaterial != null) return cachedUiOverlayMaterial;

        Shader s = Shader.Find("HappyBurger/UI_AlwaysOnTop");
        if (s == null) return null;

        cachedUiOverlayMaterial = new Material(s)
        {
            name = "HappyBurger_UI_AlwaysOnTop_Runtime",
            hideFlags = HideFlags.DontSave
        };
        return cachedUiOverlayMaterial;
    }

    private static void ApplyTmpOverlayMaterial(TMP_Text tmp)
    {
        if (tmp == null) return;

        Shader overlayShader = Shader.Find("TextMeshPro/Mobile/Distance Field Overlay");
        if (overlayShader == null)
        {
            overlayShader = Shader.Find("TextMeshPro/Distance Field Overlay");
        }
        if (overlayShader == null) return;

        Material sourceMat = tmp.fontSharedMaterial != null
            ? tmp.fontSharedMaterial
            : (tmp.font != null ? tmp.font.material : null);
        if (sourceMat == null || sourceMat.shader == overlayShader) return;

        if (!cachedTmpOverlayMaterials.TryGetValue(sourceMat, out Material overlayMat) || overlayMat == null)
        {
            overlayMat = new Material(sourceMat)
            {
                name = sourceMat.name + " (Overlay)",
                shader = overlayShader,
                hideFlags = HideFlags.DontSave
            };
            cachedTmpOverlayMaterials[sourceMat] = overlayMat;
        }

        tmp.fontSharedMaterial = overlayMat;
    }
}
