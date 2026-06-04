using UnityEngine;
using TMPro;

public class UIController : MonoBehaviour
{
    [Header("Stats References")]
    [SerializeField] private TextMeshProUGUI hpText;
    [SerializeField] private TextMeshProUGUI armorText;
    [SerializeField] private TextMeshProUGUI staminaText;

    private void Update()
    {
        if (GameManager.Instance.player != null)
        {
            Player p = GameManager.Instance.player;
            hpText.text = $"HP: {p.health}/{p.maxHealth}";
            armorText.text = $"Armor: {p.armor}/{p.maxArmor}";
            staminaText.text = $"Stamina: {p.stamina}/{p.maxStamina}";
        }
    }
}