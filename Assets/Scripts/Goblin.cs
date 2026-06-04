using UnityEngine;

public class Goblin : Enemy
{
    private void Awake()
    {
        enemyName = "Goblin";
        maxHp = 3;
        hp = maxHp;
        damage = 1;
    }

    public override void ExecuteTurn(Player player)
    {
        // If less than 50% hp
        if (hp <= maxHp * 0.5f)
        {
            BattleLogger.Instance.LogMessage($"Goblin is in rage! Strong attack with {damage * 2} damage!", Color.red);
            player.TakeDamage(damage * 2);
        }
        else
        {
            BattleLogger.Instance.LogMessage($"Goblin attacks with {damage} damage", Color.red);
            player.TakeDamage(damage);
        }
    }
}