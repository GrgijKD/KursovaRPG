using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class Player : MonoBehaviour
{
    public int health = 10;
    public int maxHealth = 10;
    public int armor = 0;
    public int maxArmor = 0;
    public int stamina = 10;
    public int maxStamina = 10;
    public int damage = 1;

    private bool isBlocking = false;

    public bool IsMoving { get; private set; } = false;

    private HashSet<string> acquiredItems = new();
    public bool HasItem(string name) => acquiredItems.Contains(name);
    public void RegisterItem(string name) => acquiredItems.Add(name);

    public Vector2Int GridCoordinates { get; set; }

    public List<CombatRule> combatRules = new();

    public static Player Instance;
    private void Awake() => Instance = this;

    // Get spawn coordinates
    public void SetInitialPosition(int x, int y, Vector3 worldPos)
    {
        GridCoordinates = new Vector2Int(x, y);
        transform.position = worldPos;
    }
    
    public Vector2Int GetCurrentGridPosition()
    {
        return GridCoordinates;
    }

    public void UpdateGridPosition(int newX, int newY)
    {
        GridCoordinates = new Vector2Int(newX, newY);
    }

    public void StartMoving(List<Room> path)
    {
        if (path == null || path.Count == 0 || IsMoving) return;

        StartCoroutine(MoveRoutine(path));
    }

    private IEnumerator MoveRoutine(List<Room> path)
    {
        IsMoving = true;

        yield return null;

        for (int i = 1; i < path.Count; i++)
        {
            Room nextRoom = path[i];

            // Jump to next room
            transform.position = nextRoom.transform.position;
            UpdateGridPosition(nextRoom.Index.x, nextRoom.Index.y);
            Score.Instance.AddScore(-10);

            yield return StartCoroutine(CheckForInteractions(nextRoom));

            // 0.15 seconds between jumps
            yield return new WaitForSeconds(0.15f);
        }

        IsMoving = false;
    }

    private IEnumerator CheckForInteractions(Room room)
    {
        Transform exitTransform = FindChildWithTag(room.transform, "Exit");
        if (exitTransform != null)
        {
            if (GameManager.Instance.tutorialManager != null && GameManager.Instance.tutorialManager.IsTutorialActive)
            {
                BattleLogger.Instance.LogMessage("You win!", Color.green);
            }
            else
            {
                StopAllCoroutines();
                IsMoving = false;
                GameManager.Instance.maze.ShowWinPanel();
                yield break;
            }
        }

        // If there is item in the room
        Transform itemTransform = FindChildWithTag(room.transform, "Item");
        if (itemTransform != null)
        {
            Item item = itemTransform.GetComponent<Item>();
            if (item != null)
            {
                item.Collect(this);
            }
        }

        // If there is enemy in the room
        Transform enemyTransform = FindChildWithTag(room.transform, "Enemy");
        if (enemyTransform != null)
        {
            Enemy enemy = enemyTransform.GetComponent<Enemy>();
            if (enemy != null)
            {
                yield return StartCoroutine(BattleRoutine(enemy));
            }
        }
    }

    private IEnumerator BattleRoutine(Enemy enemy)
    {
        BattleLogger.Instance.LogMessage($"- Battle against {enemy.enemyName} -", Color.white);
        int turnCounter = 0;

        while (enemy.hp > 0 && this.health > 0)
        {
            turnCounter++;
            string action = DecideBattleAction(enemy, turnCounter);

            if (string.IsNullOrEmpty(action))
            {
                BattleLogger.Instance.LogMessage("No battle actions decided! Write something...", Color.white);
            }
            else
            {
                ExecuteBattleAction(action, enemy);
            }

            if (enemy.hp <= 0) break; // Enemy defeated
            yield return new WaitForSeconds(0.6f); // Some waiting for log reading

            enemy.ExecuteTurn(this);
            yield return new WaitForSeconds(0.6f);
            stamina = Mathf.Min(stamina + 1, maxStamina); // Stamina regen
        }

        if (this.health > 0)
        {
            BattleLogger.Instance.LogMessage($"- Player defeated {enemy.enemyName} -", Color.white);
            Score.Instance.AddScore(50 * enemy.maxHp);
            this.armor = maxArmor;
            this.stamina = maxStamina;
            this.isBlocking = false;
        }
    }

    private void ExecuteBattleAction(string action, Enemy enemy)
    {
        switch (action.ToLower())
        {
            case "attack": Attack(enemy); break;
            case "strongattack": StrongAttack(enemy); break;
            case "block": Block(); break;
            default: BattleLogger.Instance.LogMessage($"Unknown command: {action}", Color.white); break;
        }
    }

    public string DecideBattleAction(Enemy enemy, int turn)
    {
        string fallbackAction = "";

        foreach (var rule in combatRules)
        {
            bool ruleResult = false;
            foreach (var andGroup in rule.OrGroups)
            {
                bool groupResult = true;
                foreach (var cond in andGroup)
                {
                    if (!cond.IsMet(this, enemy, turn))
                    {
                        groupResult = false;
                        break;
                    }
                }

                if (groupResult)
                {
                    ruleResult = true;
                    break;
                }
            }

            if (ruleResult) return rule.Action; // If action
            if (!string.IsNullOrEmpty(rule.ElseAction)) fallbackAction = rule.ElseAction; // Else action
        }

        return fallbackAction; // Else action or ""
    }

    private Transform FindChildWithTag(Transform parent, string tag)
    {
        foreach (Transform child in parent)
        {
            if (child.CompareTag(tag)) return child;
        }
        return null;
    }

    public void TakeDamage(int incomingDamage)
    {
        if (isBlocking && stamina >= incomingDamage)
        {
            stamina -= incomingDamage;
            BattleLogger.Instance.LogMessage($"Blocked! Lost {incomingDamage} stamina instead of HP", Color.green);
            isBlocking = false;
            return;
        }
        else if (isBlocking && stamina < incomingDamage)
        {
            BattleLogger.Instance.LogMessage($"Not enough stamina for block!", Color.gray);
        }
        if (armor > 0)
        {
            int damageToArmor = Mathf.Min(armor, incomingDamage);
            armor -= damageToArmor;
            incomingDamage -= damageToArmor;
        }

        if (incomingDamage > 0)
        {
            health -= incomingDamage;
            Score.Instance.AddScore(-10 * incomingDamage);
        }

        if (health <= 0) Die();
    }

    public void Attack(Enemy target)
    {
        if (stamina >= 1)
        {
            stamina -= 1;
            BattleLogger.Instance.LogMessage($"Player attacks!", Color.yellow);
            target.TakeDamage(damage);
        }
        else BattleLogger.Instance.LogMessage("Not enough stamina for attack!", Color.gray);
    }

    public void StrongAttack(Enemy target)
    {
        if (stamina >= 2)
        {
            stamina -= 2;
            BattleLogger.Instance.LogMessage($"Player attacks with force!", Color.yellow);
            target.TakeDamage(damage * 2);
        }
        else BattleLogger.Instance.LogMessage("Not enough stamina for strong attack!", Color.gray);
    }

    public void Block() => isBlocking = true;

    public void SkipTurn() => BattleLogger.Instance.LogMessage("Player skipped turn", Color.gray);

    private void Die()
    {
        BattleLogger.Instance.LogMessage("Player died at room " + GridCoordinates, Color.white);
        BattleLogger.Instance.LogMessage("You should generate a new maze", Color.white);
        Destroy(gameObject);
    }

    public void ResetToStart(Room startRoom)
    {
        StopAllCoroutines();

        transform.position = startRoom.transform.position;
        GridCoordinates = startRoom.Index;
        IsMoving = false;

        maxHealth = 10;
        health = maxHealth;
        maxStamina = 10;
        stamina = maxStamina;
        maxArmor = 0;
        armor = maxArmor;
        damage = 1;
        isBlocking = false;

        acquiredItems.Clear();

        BattleLogger.Instance.LogMessage("Maze was reset for new commands", Color.gray);
    }
}

public class CombatRule
{
    // May be (Cond1 && Cond2) || (Cond3 && Cond4)
    public List<List<Condition>> OrGroups = new();
    public string Action;
    public string ElseAction;
}