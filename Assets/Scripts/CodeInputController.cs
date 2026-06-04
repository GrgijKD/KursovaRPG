using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;
using static Player;

public class CodeInputController : MonoBehaviour
{
    [SerializeField] private TMP_InputField inputField;

    public void OnRunButtonClicked()
    {
        GameManager.Instance.maze.ReloadMazeState();

        string rawCode = inputField.text;
        GameManager.Instance.player.combatRules.Clear();

        // Finding [else] if (condition) { action() } else { elseAction() }
        string pattern = @"(?<type>if|else\s+if)\s*\((?<cond>.*?)\)\s*\{\s*(?<act>.*?)\(\)\s*\}(?:\s*else\s*\{\s*(?<elseAct>.*?)\(\)\s*\})?";
        var matches = Regex.Matches(rawCode, pattern, RegexOptions.Singleline);

        foreach (Match m in matches)
        {
            CombatRule rule = new()
            {
                Action = m.Groups["act"].Value.Trim(),
                ElseAction = m.Groups["elseAct"].Value.Trim()
            };

            // OR
            string[] orParts = m.Groups["cond"].Value.Split(new[] { "||" }, StringSplitOptions.RemoveEmptyEntries);

            foreach (var orPart in orParts)
            {
                List<Condition> andGroup = new();

                // AND
                string[] andParts = orPart.Split(new[] { "&&" }, StringSplitOptions.RemoveEmptyEntries);
                foreach (var p in andParts)
                {
                    var cMatch = Regex.Match(p.Trim(), @"(?<l>.*?)(?<op>==|<=|>=|!=|%)(?<r>.*)");
                    if (cMatch.Success)
                    {
                        andGroup.Add(new Condition
                        {
                            Left = cMatch.Groups["l"].Value.Trim(),
                            Op = cMatch.Groups["op"].Value.Trim(),
                            Right = cMatch.Groups["r"].Value.Trim()
                        });
                    }
                }
                rule.OrGroups.Add(andGroup);
            }
            GameManager.Instance.player.combatRules.Add(rule);
        }

        // Finding moveTo (target)
        MatchCollection moveMatches = Regex.Matches(rawCode, @"moveTo\((?<target>.*?)\)");
        List<string> moveCommands = moveMatches.Cast<Match>().Select(m => m.Groups["target"].Value).ToList();

        StopAllCoroutines();
        StartCoroutine(ExecuteSequence(moveCommands));
    }

    private IEnumerator ExecuteSequence(List<string> targets)
    {
        foreach (string targetKeyword in targets)
        {
            string target = targetKeyword.ToLower().Trim();
            Room targetRoom = null;

            if (target == "exit")
                targetRoom = GameObject.FindGameObjectWithTag("Exit")?.GetComponentInParent<Room>();
            else if (target == "nearestenemy")
                targetRoom = FindNearestByPath("Enemy");
            else if (target == "nearestitem")
                targetRoom = FindNearestByPath("Item");

            if (targetRoom != null)
            {
                var path = GameManager.Instance.pathfinding.FindPath(
                    GameManager.Instance.player.GetCurrentGridPosition(),
                    targetRoom.Index
                );

                if (path != null)
                {
                    GameManager.Instance.player.StartMoving(path);

                    // Waiting for player to stop moving
                    while (GameManager.Instance.player.IsMoving)
                    {
                        yield return null;
                    }
                }
            }

            // Waiting between moveTo()
            yield return new WaitForSeconds(0.2f);
        }

        BattleLogger.Instance.LogMessage("All commands are done", Color.white);
    }

    private Room FindNearestByPath(string tag)
    {
        GameObject[] objects = GameObject.FindGameObjectsWithTag(tag);
        if (objects.Length == 0) return null;

        Vector2Int startPos = GameManager.Instance.player.GetCurrentGridPosition();
        Room bestRoom = null;
        int minSteps = int.MaxValue;

        foreach (var obj in objects)
        {
            Room targetRoom = obj.GetComponentInParent<Room>();
            if (targetRoom == null) continue;

            var path = GameManager.Instance.pathfinding.FindPath(startPos, targetRoom.Index);

            if (path != null && path.Count < minSteps)
            {
                minSteps = path.Count;
                bestRoom = targetRoom;
            }
        }
        return bestRoom;
    }
}

public class Condition
{
    public string Left;
    public string Op;
    public string Right;

    public bool IsMet(Player p, Enemy e, int turn)
    {
        float leftVal = GetVal(Left, p, e, turn);
        float rightVal = GetVal(Right, p, e, turn, Left);

        return Op switch
        {
            "==" => Mathf.Approximately(leftVal, rightVal),
            "<=" => leftVal <= rightVal,
            ">=" => leftVal >= rightVal,
            "!=" => !Mathf.Approximately(leftVal, rightVal),
            "%" => (int)rightVal != 0 && (int)leftVal % (int)rightVal == 0,
            _ => false
        };
    }

    private float GetVal(string s, Player p, Enemy e, int turn, string leftSideContext = "")
    {
        string key = s.Replace("\"", "").ToLower().Trim();

        if (key.EndsWith("%"))
        {
            if (float.TryParse(key.Replace("%", ""), out float percent))
            {
                float ratio = percent / 100f;
                if (leftSideContext.Contains("hp")) return p.maxHealth * ratio;
                if (leftSideContext.Contains("armor")) return p.maxArmor * ratio;
                if (leftSideContext.Contains("stamina")) return p.maxStamina * ratio;
                return ratio;
            }
        }

        if (key == "player.hp") return p.health;
        if (key == "player.maxhp") return p.maxHealth;
        if (key == "player.armor") return p.armor;
        if (key == "player.maxarmor") return p.maxArmor;
        if (key == "player.stamina") return p.stamina;
        if (key == "player.maxstamina") return p.maxStamina;
        if (key == "player.damage") return p.damage;
        if (key == "player.strongdamage") return p.damage * 2;
        if (key == "turn") return turn;

        if (key == "enemy.hp") return e.hp;
        if (key == "enemy.damage") return e.damage;
        if (key == "orc") return 1;
        if (key == "goblin") return 2;
        if (key == "enemy") return GetEnemyID(e.enemyName);

        if (float.TryParse(key, out float v)) return v;

        var match = System.Text.RegularExpressions.Regex.Match(key, @"^\d+");
        if (match.Success && float.TryParse(match.Value, out float result))
        {
            return result;
        }

        return 0;
    }

    private float GetEnemyID(string name)
    {
        string cleanName = name.Replace("(Clone)", "").Trim().ToLower();

        return cleanName switch
        {
            "orc" => 1,
            "goblin" => 2,
            _ => 0
        };
    }
}