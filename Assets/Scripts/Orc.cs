using UnityEngine;

public class Orc : Enemy
{
    private int turnCounter = 0;

    private void Awake()
    {
        enemyName = "Orc";
        maxHp = 5;
        hp = maxHp;
        damage = 1;
    }

    public override void ExecuteTurn(Player player)
    {
        turnCounter++;

        // Every second turn Orc use strong attack
        if (turnCounter % 2 == 0)
        {
            BattleLogger.Instance.LogMessage($"Orc swings his club with force! {damage * 2} damage!", Color.red);
            player.TakeDamage(damage * 2);
        }
        else
        {
            BattleLogger.Instance.LogMessage($"Orc swings his club for {damage} damage", Color.red);
            player.TakeDamage(damage);
        }
    }
}