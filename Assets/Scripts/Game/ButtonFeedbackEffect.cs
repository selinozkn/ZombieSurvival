using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
public class ButtonFeedbackEffect : MonoBehaviour,
    IPointerEnterHandler,
    IPointerExitHandler,
    IPointerDownHandler,
    IPointerUpHandler
{
    [Header("Scale Ayarlarý")]
    [SerializeField] private float normalScaleMultiplier = 1f;
    [SerializeField] private float hoverScaleMultiplier = 1.05f;
    [SerializeField] private float clickScaleMultiplier = 0.94f;
    [SerializeField] private float transitionSpeed = 16f;

    [Header("Çerçeve ve Yazý Vurgusu")]
    [SerializeField] private Image borderImage;
    [SerializeField] private Color normalBorderColor = new Color(0.62f, 0.11f, 0.11f, 1f);
    [SerializeField] private Color hoverBorderColor = new Color(0.95f, 0.22f, 0.22f, 1f);
    [SerializeField] private TextMeshProUGUI labelText;
    [SerializeField] private Color normalTextColor = new Color(0.95f, 0.95f, 0.95f, 1f);
    [SerializeField] private Color hoverTextColor = Color.white;

    [Header("Arka Plan Basma Rengi (Opsiyonel)")]
    [SerializeField] private Image targetImage;
    [SerializeField] private bool tintBackgroundOnClick = false;
    [SerializeField] private Color normalBgColor = new Color(0.106f, 0.118f, 0.137f, 1f);
    [SerializeField] private Color clickBgColor = new Color(0.065f, 0.072f, 0.085f, 1f);

    [Header("Ses (Tek Tetikleme Korumalý)")]
    [SerializeField] private AudioClip hoverClip;
    [SerializeField] private float hoverVolume = 0.7f;
    [SerializeField] private AudioClip clickClip;
    [SerializeField] private float clickVolume = 0.85f;
    [SerializeField] private float minClickSoundInterval = 0.08f;

    private Button button;
    private Vector3 baseScale;
    private bool isHovered;
    private bool isPressed;
    private float lastClickSoundTime = -10f;

    private void Awake()
    {
        button = GetComponent<Button>();
        baseScale = transform.localScale;

        if (borderImage == null)
        {
            Transform borderChild = transform.Find("BorderLine");
            if (borderChild != null) borderImage = borderChild.GetComponent<Image>();
        }

        if (labelText == null)
        {
            labelText = GetComponentInChildren<TextMeshProUGUI>();
        }

        if (targetImage == null)
        {
            targetImage = GetComponent<Image>();
        }

        if (tintBackgroundOnClick && targetImage != null)
        {
            targetImage.color = normalBgColor;
        }

        ApplyVisuals(instant: true);
    }

    private void OnEnable()
    {
        isHovered = false;
        isPressed = false;
        transform.localScale = baseScale * normalScaleMultiplier;
        ApplyVisuals(instant: true);
    }

    private void Update()
    {
        if (button != null && !button.interactable)
        {
            isHovered = false;
            isPressed = false;
        }

        float mult = isPressed
            ? clickScaleMultiplier
            : (isHovered ? hoverScaleMultiplier : normalScaleMultiplier);

        Vector3 targetScale = baseScale * mult;
        transform.localScale = Vector3.Lerp(
            transform.localScale,
            targetScale,
            Time.unscaledDeltaTime * transitionSpeed
        );
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (button != null && !button.interactable) return;
        if (isHovered) return;

        bool isTouch = eventData is ExtendedPointerEventData ext
                       && ext.pointerType == UIPointerType.Touch;

        isHovered = true;
        ApplyVisuals(instant: false);

        if (!isTouch && hoverClip != null && AudioManager.Instance != null)
        {
            AudioManager.Instance.PlaySFX(hoverClip, hoverVolume);
        }
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        isHovered = false;
        isPressed = false;
        ApplyVisuals(instant: false);
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left) return;
        if (button != null && !button.interactable) return;

        isPressed = true;
        ApplyVisuals(instant: false);

        float now = Time.unscaledTime;
        if (clickClip != null && AudioManager.Instance != null && now - lastClickSoundTime >= minClickSoundInterval)
        {
            lastClickSoundTime = now;
            AudioManager.Instance.PlaySFX(clickClip, clickVolume);
        }
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left) return;

        isPressed = false;
        ApplyVisuals(instant: false);
    }

    private void ApplyVisuals(bool instant)
    {
        if (borderImage != null)
        {
            borderImage.color = isHovered ? hoverBorderColor : normalBorderColor;
        }

        if (labelText != null)
        {
            labelText.color = isHovered ? hoverTextColor : normalTextColor;
        }

        if (tintBackgroundOnClick && targetImage != null)
        {
            targetImage.color = isPressed ? clickBgColor : normalBgColor;
        }

        if (instant)
        {
            float mult = isPressed
                ? clickScaleMultiplier
                : (isHovered ? hoverScaleMultiplier : normalScaleMultiplier);
            transform.localScale = baseScale * mult;
        }
    }
}
