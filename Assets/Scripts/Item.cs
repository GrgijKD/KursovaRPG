using UnityEngine;

public abstract class Item : MonoBehaviour
{
    public string itemName;
    public int scoreValue = 150;

    public abstract void ApplyEffect(Player player);

    public void Collect(Player player)
    {
        Destroy(gameObject);
        BattleLogger.Instance.LogMessage($"Player got item {itemName}", Color.green);
        Score.Instance.AddScore(scoreValue);
        ApplyEffect(player);
    }
}
