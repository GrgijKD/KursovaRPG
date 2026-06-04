using UnityEngine;

public class SilverSword : Item
{
    private void Awake() => itemName = "SilverSword";

    public override void ApplyEffect(Player player)
    {
        if (!player.HasItem(itemName))
        {
            player.damage += 1;
            player.RegisterItem(itemName);
        }
    }
}
