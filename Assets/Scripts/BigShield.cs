using UnityEngine;

public class BigShield : Item
{
    private void Awake() => itemName = "BigShield";

    public override void ApplyEffect(Player player)
    {
        if (!player.HasItem(itemName))
        {
            player.maxArmor += 2;
            player.armor += 2;
            player.RegisterItem(itemName);
        }
    }
}
