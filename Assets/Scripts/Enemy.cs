using UnityEngine;

public abstract class Enemy : MonoBehaviour
{
    public string enemyName = "Enemy";
    public int hp = 5;
    public int maxHp = 5;
    public int damage = 1;

    public abstract void ExecuteTurn(Player player);

    public void TakeDamage(int amount)
    {
        hp -= amount;
        BattleLogger.Instance.LogMessage($"{enemyName} takes {amount} damage. HP: {hp}/{maxHp}", Color.yellow);
        if (hp <= 0) Die();
    }

    protected virtual void Die()
    {
        if (gameObject != null)
        {
            Destroy(gameObject);
        }
    }
}
