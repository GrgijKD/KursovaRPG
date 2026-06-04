using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.InputSystem;

public class Room : MonoBehaviour
{
    public enum Directions
    {
        TOP,
        RIGHT,
        BOTTOM,
        LEFT,
        NONE
    }

    [SerializeField] GameObject topWall;
    [SerializeField] GameObject rightWall;
    [SerializeField] GameObject bottomWall;
    [SerializeField] GameObject leftWall;

    Dictionary<Directions, GameObject> walls = new();

    public Vector2Int Index { get; set; }

    public bool Visited { get; set; } = false;

    Dictionary<Directions, bool> dirflags = new();

    public int gCost;
    public int hCost;
    public int fCost;

    public Room cameFromRoom;

    private void Awake()
    {
        walls[Directions.TOP] = topWall;
        walls[Directions.RIGHT] = rightWall;
        walls[Directions.LEFT] = leftWall;
        walls[Directions.BOTTOM] = bottomWall;
    }

    private void SetActive(Directions dir, bool flag)
    {
        walls[dir].SetActive(flag);
    }

    public void RemoveAllWalls()
    {
        topWall?.SetActive(false);
        rightWall?.SetActive(false);
        bottomWall?.SetActive(false);
        leftWall?.SetActive(false);
        SetDirFlag(Directions.TOP, false);
        SetDirFlag(Directions.BOTTOM, false);
        SetDirFlag(Directions.LEFT, false);
        SetDirFlag(Directions.RIGHT, false);
    }

    public void RestoreAllWalls()
    {
        topWall?.SetActive(true);
        rightWall?.SetActive(true);
        bottomWall?.SetActive(true);
        leftWall?.SetActive(true);
    }

    public void SetDirFlag(Directions dir, bool flag)
    {
        dirflags[dir] = flag;
        SetActive(dir, flag);
    }

    public bool HasWall(Directions dir)
    {
        if (dir == Directions.NONE || !dirflags.ContainsKey(dir)) return false;

        return dirflags[dir];
    }

    public void CalculateFCost()
    {
        fCost = gCost + hCost;
    }
}
