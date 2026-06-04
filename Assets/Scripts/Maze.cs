using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;

public class Maze : MonoBehaviour
{
    public GameObject winPanel;
    public TextMeshProUGUI winText;

    [SerializeField] GameObject roomPrefab;
    [SerializeField] GameObject playerPrefab;
    [SerializeField] GameObject exitPrefab;

    [Header("Spawning Settings")]
    [SerializeField] List<GameObject> enemyPrefabs;
    [SerializeField] List<GameObject> itemPrefabs;
    [Range(0, 1)][SerializeField] float spawnChance = 0.2f;

    public Room[,] rooms = null;
    int numX = 8;
    int numY = 8;
    public int NumX => numX;
    public int NumY => numY;

    float roomWidth;
    float roomHeight;

    Stack<Room> roomStack = new();

    public bool generating = false;

    private void GetRoomSize()
    {
        SpriteRenderer[] spriteRenderers = roomPrefab.GetComponentsInChildren<SpriteRenderer>();

        Vector3 minBounds = Vector3.positiveInfinity;
        Vector3 maxBounds = Vector3.negativeInfinity;

        foreach(SpriteRenderer ren in spriteRenderers)
        {
            minBounds = Vector3.Min(minBounds, ren.bounds.min);
            maxBounds = Vector3.Max(maxBounds, ren.bounds.max);
        }

        roomWidth = maxBounds.x - minBounds.x;
        roomHeight = maxBounds.y - minBounds.y;
    }

    private void Start()
    {
        GetRoomSize();

        rooms = new Room[numX, numY];

        float totalWidth = numX * roomWidth;
        float totalHeight = numY * roomHeight;

        float startX = (-totalWidth / 2f) + (roomWidth / 2f);
        float startY = (-totalHeight / 2f) + (roomHeight / 2f);

        for (int x = 0; x < numX; x++)
        {
            for (int y = 0; y < numY; y++)
            {
                Vector3 pos = new(startX + (x * roomWidth), startY + (y * roomHeight), 0f);

                GameObject roomObj = Instantiate(roomPrefab, pos, Quaternion.identity);
                roomObj.name = $"Room_{x}_{y}";

                Room room = roomObj.GetComponent<Room>();
                room.Index = new Vector2Int(x, y);
                rooms[x, y] = room;
            }
        }

        SetCamera();
    }

    private void SetCamera()
    {
        float totalWidth = numX * roomWidth;
        float totalHeight = numY * roomHeight;

        Camera.main.transform.position = new Vector3(0f, 0f, -10f);

        float screenAspect = (float)Screen.width / Screen.height;

        float safeAreaMultiplier = 1.5f;

        float requiredSizeHeight = (totalHeight / 1.5f) * 1.1f;
        float requiredSizeWidth = ((totalWidth * safeAreaMultiplier) / screenAspect) / 2f;

        Camera.main.orthographicSize = Mathf.Max(requiredSizeHeight, requiredSizeWidth);
    }

    public void ShowWinPanel()
    {
        Score.Instance?.UpdateMaxLevelScore();

        if (winText != null && Score.Instance != null)
        {
            int currentScore = Score.Instance.currentScore;
            int maxScore = Score.Instance.maxLevelScore;

            winText.text = $"You win!\n\n" +
                           $"Your score:\n{currentScore:D6}\n" +
                           $"Max score for this level:\n{maxScore:D6}\n\n" +
                           $"Write a new code and click\n" +
                           $"\"Run the code\" to try again\n" +
                           $"or generate a new maze";
        }

        winPanel.SetActive(true);
    }

    private void RemoveWall(int x, int y, Room.Directions dir)
    {
        if (dir != Room.Directions.NONE)
        {
            rooms[x, y].SetDirFlag(dir, false);
        }

        Room.Directions opp = Room.Directions.NONE;
        switch(dir)
        {
            case Room.Directions.TOP:
                if (y < numY - 1)
                {
                    opp = Room.Directions.BOTTOM;
                    y++;
                }
                break;
            case Room.Directions.RIGHT:
                if (x < numX - 1)
                {
                    opp = Room.Directions.LEFT;
                    x++;
                }
                break;
            case Room.Directions.BOTTOM:
                if (y > 0)
                {
                    opp = Room.Directions.TOP;
                    y--;
                }
                break;
            case Room.Directions.LEFT:
                if (x > 0)
                {
                    opp = Room.Directions.RIGHT;
                    x--;
                }
                break;
        }

        if (opp != Room.Directions.NONE)
        {
            rooms[x, y].SetDirFlag(opp, false);
        }
    }

    public List<Tuple<Room.Directions, Room>> GetNeighboursNotVisited(int cx, int cy)
    {
        List<Tuple<Room.Directions, Room>> neighbours = new();

        foreach (Room.Directions dir in Enum.GetValues(typeof(Room.Directions)))
        {
            int x = cx;
            int y = cy;

            switch (dir)
            {
                case Room.Directions.TOP:
                    y++;
                    if (y < numY && !rooms[x, y].Visited)
                        neighbours.Add(new Tuple<Room.Directions, Room>(dir, rooms[x, y]));
                    break;
                case Room.Directions.RIGHT:
                    x++;
                    if (x < numX && !rooms[x, y].Visited)
                        neighbours.Add(new Tuple<Room.Directions, Room>(dir, rooms[x, y]));
                    break;
                case Room.Directions.BOTTOM:
                    y--;
                    if (y >= 0 && !rooms[x, y].Visited)
                        neighbours.Add(new Tuple<Room.Directions, Room>(dir, rooms[x, y]));
                    break;
                case Room.Directions.LEFT:
                    x--;
                    if (x >= 0 && !rooms[x, y].Visited)
                        neighbours.Add(new Tuple<Room.Directions, Room>(dir, rooms[x, y]));
                    break;
            }
        }
        return neighbours;
    }

    private bool GenerateStep()
    {
        if (roomStack.Count == 0) return true;

        Room r = roomStack.Peek();
        var neighbours = GetNeighboursNotVisited(r.Index.x, r.Index.y);

        if(neighbours.Count != 0)
        {
            var index = 0;
            if (neighbours.Count > 1)
            {
                index = UnityEngine.Random.Range(0, neighbours.Count);
            }

            var item = neighbours[index];
            Room neighbour = item.Item2;
            neighbour.Visited = true;
            RemoveWall(r.Index.x, r.Index.y, item.Item1);

            roomStack.Push(neighbour);
        }
        else
        {
            roomStack.Pop();
        }

        return false;
    }

    public List<MazeObjectState> initialObjects = new();
    private Room playerStartRoom;

    public void RegisterInitialObject(Room room, GameObject prefab)
    {
        initialObjects.Add(new MazeObjectState { room = room, prefab = prefab });
    }

    public void RegisterPlayerStart(Room room)
    {
        playerStartRoom = room;
    }

    private void SpawnObjects()
    {
        initialObjects.Clear();

        // Player
        int pX = UnityEngine.Random.Range(0, numX);
        int pY = UnityEngine.Random.Range(0, numY);
        Room startRoom = rooms[pX, pY];

        GameObject playerObj = Instantiate(playerPrefab, startRoom.transform.position, Quaternion.identity, startRoom.transform);
        Player playerScript = playerObj.GetComponent<Player>();

        if (playerScript != null)
        {
            playerScript.SetInitialPosition(pX, pY, startRoom.transform.position);
            GameManager.Instance.RegisterPlayer(playerScript);
            RegisterPlayerStart(startRoom);
        }

        // Exit far from player
        int eX = 0, eY = 0;
        float maxDistance = -1f;
        for (int x = 0; x < numX; x++)
        {
            for (int y = 0; y < numY; y++)
            {
                float dist = Vector2.Distance(new Vector2(x, y), new Vector2(pX, pY));
                if (dist > maxDistance)
                {
                    maxDistance = dist;
                    eX = x; eY = y;
                }
            }
        }

        Room exitRoom = rooms[eX, eY];
        Instantiate(exitPrefab, exitRoom.transform.position, Quaternion.identity, exitRoom.transform);
        RegisterInitialObject(exitRoom, exitPrefab);

        // Enemies and items
        for (int x = 0; x < numX; x++)
        {
            for (int y = 0; y < numY; y++)
            {
                if ((x == pX && y == pY) || (x == eX && y == eY)) continue;

                if (UnityEngine.Random.value < spawnChance)
                {
                    GameObject prefabToSpawn = null;

                    if (UnityEngine.Random.value > 0.5f)
                        prefabToSpawn = enemyPrefabs[UnityEngine.Random.Range(0, enemyPrefabs.Count)];
                    else
                        prefabToSpawn = itemPrefabs[UnityEngine.Random.Range(0, itemPrefabs.Count)];

                    if (prefabToSpawn != null)
                    {
                        Instantiate(prefabToSpawn, rooms[x, y].transform.position, Quaternion.identity, rooms[x, y].transform);
                        RegisterInitialObject(rooms[x, y], prefabToSpawn);
                    }
                }
            }
        }
    }

    public void ReloadMazeState()
    {
        Score.Instance.ResetScore();
        winPanel?.SetActive(false);
        // Deleting changed objects
        string[] tagsToClear = { "Enemy", "Item", "Exit" };
        foreach (string tag in tagsToClear)
        {
            GameObject[] objects = GameObject.FindGameObjectsWithTag(tag);
            foreach (var obj in objects) Destroy(obj);
        }

        // Spawning objects in old positions
        foreach (var state in initialObjects)
        {
            Instantiate(state.prefab, state.room.transform.position, Quaternion.identity, state.room.transform);
        }

        if (playerStartRoom != null)
        {
            Player.Instance.ResetToStart(playerStartRoom);
        }
    }

    public void CreateMaze()
    { 
        if(generating) return;

        Reset();

        roomStack.Push(rooms[0, 0]);

        StartCoroutine(Coroutine_Generate());
    }

    IEnumerator Coroutine_Generate()
    {
        generating = true;
        bool flag = false;
        while(!flag)
        {
            flag = GenerateStep();
            yield return new WaitForSeconds(0.05f);
        }

        SpawnObjects();

        generating = false;
    }

    public void CreateTutorialMaze(TutorialStage stage)
    {
        Reset();

        for (int x = 0; x < numX; x++)
        {
            for (int y = 0; y < numY; y++)
            {
                if (x < stage.width && y < stage.height)
                {
                    rooms[x, y].gameObject.SetActive(true);
                    rooms[x, y].RemoveAllWalls();
                }
                else
                {
                    rooms[x, y].gameObject.SetActive(false);
                }
            }
        }

        SpawnTutorialObjects(stage);
    }

    private void SpawnTutorialObjects(TutorialStage stage)
    {
        initialObjects.Clear();

        // Player
        Room pRoom = rooms[stage.playerPos.x, stage.playerPos.y];
        GameObject pObj = Instantiate(playerPrefab, pRoom.transform.position, Quaternion.identity, pRoom.transform);
        Player pScript = pObj.GetComponent<Player>();
        if (pScript != null)
        {
            pScript.SetInitialPosition(stage.playerPos.x, stage.playerPos.y, pRoom.transform.position);
            GameManager.Instance.RegisterPlayer(pScript);
            RegisterPlayerStart(pRoom);
        }

        // Exit
        Room eRoom = rooms[stage.exitPos.x, stage.exitPos.y];
        Instantiate(exitPrefab, eRoom.transform.position, Quaternion.identity, eRoom.transform);
        RegisterInitialObject(eRoom, exitPrefab);

        // Enemies and items
        if (stage.objects != null)
        {
            foreach (var objData in stage.objects)
            {
                Room targetRoom = rooms[objData.pos.x, objData.pos.y];
                Instantiate(objData.prefab, targetRoom.transform.position, Quaternion.identity, targetRoom.transform);

                RegisterInitialObject(targetRoom, objData.prefab);
            }
        }
    }

    public void Reset()
    {
        Score.Instance.ResetScore();
        Score.Instance.maxLevelScore = 0;
        winPanel?.SetActive(false);

        for (int x = 0; x < numX; x++)
        {
            for (int y = 0; y < numY; y++)
            {
                rooms[x, y].gameObject.SetActive(true);

                foreach (Transform child in rooms[x, y].transform)
                {
                    if (child.gameObject.name.Contains("Wall") || child.gameObject.name.Contains("Corner") || child.gameObject.name.Contains("Floor")) continue;
                    Destroy(child.gameObject);
                    child.parent = null;
                }

                rooms[x, y].SetDirFlag(Room.Directions.TOP, true);
                rooms[x, y].SetDirFlag(Room.Directions.RIGHT, true);
                rooms[x, y].SetDirFlag(Room.Directions.BOTTOM, true);
                rooms[x, y].SetDirFlag(Room.Directions.LEFT, true);
                rooms[x, y].Visited = false;
                rooms[x, y].RestoreAllWalls();
            }
        }
    }

    public Room GetRoomAt(Vector2Int index)
    {
        if (index.x >= 0 && index.x < numX && index.y >= 0 && index.y < numY)
        {
            return rooms[index.x, index.y];
        }
        return null; // If coordinates out of massive
    }
}

[System.Serializable]
public class MazeObjectState
{
    public Room room;
    public GameObject prefab;
}