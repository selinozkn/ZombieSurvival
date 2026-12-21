using UnityEngine;

[RequireComponent(typeof(Collider))]
public class PickupItem : MonoBehaviour
{
    public enum PickupType
    {
        Health,
        Ammo
    }

    [Header("Pickup Ayarları")]
    public PickupType pickupType = PickupType.Health;
    [Tooltip("Health için eklenecek can, Ammo için eklenecek mermi miktarı")]
    public int amount = 25;
    public string playerTag = "Player";

    private bool collected;

    private void Reset()
    {
        Collider col = GetComponent<Collider>();
        if (col != null)
        {
            col.isTrigger = true;
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (collected) return;

        PlayerController player = other.GetComponentInParent<PlayerController>();
        if (player == null && !other.CompareTag(playerTag) && !other.transform.root.CompareTag(playerTag))
        {
            return;
        }

        if (player == null)
        {
            player = other.transform.root.GetComponentInChildren<PlayerController>();
        }

        if (player == null) return;

        bool applied = false;
        if (pickupType == PickupType.Health)
        {
            applied = player.Heal(amount);
        }
        else if (pickupType == PickupType.Ammo)
        {
            applied = player.AddAmmo(amount);
        }

        if (applied)
        {
            collected = true;
            Destroy(gameObject);
        }
    }
}