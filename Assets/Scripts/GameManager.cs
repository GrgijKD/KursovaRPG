using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.InputSystem;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    public Player player;
    [HideInInspector]
    public Maze maze;
    [HideInInspector]
    public Pathfinding pathfinding;
    [HideInInspector]
    public TutorialManager tutorialManager;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        maze = GetComponent<Maze>();
        pathfinding = GetComponent<Pathfinding>();
        tutorialManager = GetComponent<TutorialManager>();
    }

    public void RegisterPlayer(Player p) => player = p;
}