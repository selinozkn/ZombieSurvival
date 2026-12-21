using UnityEngine;
using UnityEngine.UI;

public class ZombieHealthBar : MonoBehaviour
{
    [Header("Bar Referansı")]
    public Image fillImage;
    public Image backgroundImage;
    public Color fillColor = new Color(0.85f, 0.1f, 0.1f, 1f);
    public Color backgroundColor = new Color(0.12f, 0.12f, 0.12f, 0.72f);

    [Header("İnce ve Küçük Boyut (World Space)")]
    [Tooltip("Barın yatay genişliği (player barına göre küçük)")]
    public float barWidth = 0.75f;
    [Tooltip("Barın dikey kalınlığı (ince)")]
    public float barHeight = 0.085f;
    [Tooltip("Zombi pivotuna göre yukarı ofset")]
    public float heightOffset = 1.95f;

    [Header("Kamera Takibi ve Görünürlük")]
    public bool faceCamera = true;
    public bool hideWhenDead = true;

    private Camera targetCamera;
    private RectTransform rectTransform;

    private void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
        targetCamera = Camera.main;

        ApplyCompactLayout();
        ApplyColors();

        if (fillImage != null)
        {
            fillImage.type = Image.Type.Filled;
            fillImage.fillMethod = Image.FillMethod.Horizontal;
            fillImage.fillOrigin = (int)Image.OriginHorizontal.Left;
            fillImage.fillAmount = 1f;
            fillImage.raycastTarget = false;
        }

        if (backgroundImage != null)
        {
            backgroundImage.raycastTarget = false;
        }
    }

    private void ApplyCompactLayout()
    {
        if (rectTransform != null)
        {
            rectTransform.sizeDelta = new Vector2(barWidth, barHeight);
            Vector3 localPos = rectTransform.localPosition;
            rectTransform.localPosition = new Vector3(localPos.x, heightOffset, localPos.z);
        }

        if (fillImage != null)
        {
            RectTransform fillRect = fillImage.rectTransform;
            fillRect.anchorMin = Vector2.zero;
            fillRect.anchorMax = Vector2.one;
            fillRect.offsetMin = Vector2.zero;
            fillRect.offsetMax = Vector2.zero;
        }

        if (backgroundImage != null)
        {
            RectTransform bgRect = backgroundImage.rectTransform;
            bgRect.anchorMin = Vector2.zero;
            bgRect.anchorMax = Vector2.one;
            bgRect.offsetMin = Vector2.zero;
            bgRect.offsetMax = Vector2.zero;
        }
    }

    private void ApplyColors()
    {
        if (fillImage != null)
        {
            fillImage.color = fillColor;
        }

        if (backgroundImage != null)
        {
            backgroundImage.color = backgroundColor;
        }
    }

    private void LateUpdate()
    {
        if (targetCamera == null)
        {
            targetCamera = Camera.main;
        }

        if (faceCamera && targetCamera != null)
        {
            Vector3 lookDir = transform.position - targetCamera.transform.position;
            if (lookDir.sqrMagnitude > 0.0001f)
            {
                transform.rotation = Quaternion.LookRotation(lookDir);
            }
        }
    }

    public void SetHealth(float currentHealth, float maxHealth)
    {
        float ratio = maxHealth > 0f ? Mathf.Clamp01(currentHealth / maxHealth) : 0f;

        if (fillImage != null)
        {
            fillImage.fillAmount = ratio;
        }

        if (hideWhenDead && ratio <= 0f)
        {
            gameObject.SetActive(false);
        }
    }
}