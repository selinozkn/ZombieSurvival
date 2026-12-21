using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class PlayerHUD : MonoBehaviour
{
    [Header("Health Bar")]
    public Image healthFillImage;
    public Image healthIconImage;
    public TextMeshProUGUI healthCountText;

    [Header("Ammo Bar")]
    public Image ammoFillImage;
    public Image ammoIconImage;
    public TextMeshProUGUI ammoCountText;

    private PlayerController boundPlayer;

    private void Start()
    {
        UpdateHealthUI(100f, 100f);
        UpdateAmmoUI(75, 100);
    }

    private void Update()
    {
        if (boundPlayer == null)
        {
            GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
            if (playerObj != null)
            {
                boundPlayer = playerObj.GetComponent<PlayerController>();
            }
        }

        if (boundPlayer == null) return;

        UpdateHealthUI(boundPlayer.CurrentHealth, boundPlayer.maxHealth);
        UpdateAmmoUI(boundPlayer.currentAmmo, boundPlayer.maxAmmo);
    }

    public void UpdateHealthUI(float currentHealth, float maxHealth)
    {
        if (healthFillImage != null)
        {
            float ratio = maxHealth > 0f ? Mathf.Clamp01(currentHealth / maxHealth) : 0f;
            healthFillImage.fillAmount = ratio;
        }

        if (healthCountText != null)
        {
            int cur = Mathf.Max(0, Mathf.CeilToInt(currentHealth));
            int max = Mathf.Max(0, Mathf.CeilToInt(maxHealth));
            healthCountText.text = $"{cur} / {max}";
        }
    }

    public void UpdateAmmoUI(int currentAmmo, int maxAmmo)
    {
        if (ammoFillImage != null)
        {
            float ratio = maxAmmo > 0 ? Mathf.Clamp01((float)currentAmmo / maxAmmo) : 0f;
            ammoFillImage.fillAmount = ratio;
        }

        if (ammoCountText != null)
        {
            ammoCountText.text = $"{Mathf.Max(0, currentAmmo)} / {Mathf.Max(0, maxAmmo)}";
        }
    }
}