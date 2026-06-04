using System;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;

public class Pathfinding : MonoBehaviour
{
    Player player;
    Maze maze;

    private List<Room> openList;
    private List<Room> closedList;

    public List<Room> FindPath(Vector2Int startIndex, Vector2Int endIndex)
    {
        player = GameManager.Instance.player;
        maze = GameManager.Instance.maze;
        Room startRoom = maze.GetRoomAt(startIndex);
        Room endRoom = maze.GetRoomAt(endIndex);
        openList = new List<Room> { startRoom };
        closedList = new List<Room>();
        Vector2Int pathIndex = new();

        for (pathIndex.x = 0; pathIndex.x < maze.NumX; pathIndex.x++)
        { 
            for (pathIndex.y = 0; pathIndex.y < maze.NumY; pathIndex.y++)
            {
                Room pathRoom = maze.GetRoomAt(pathIndex);
                pathRoom.gCost = int.MaxValue;
                pathRoom.cameFromRoom = null;
            }
        }

        startRoom.gCost = 0;
        startRoom.hCost = CalculateDistance(startRoom, endRoom);
        startRoom.CalculateFCost();

        while (openList.Count > 0)
        {
            Room currentRoom = GetLowestFCostRoom(openList);
            if (currentRoom == endRoom)
            {
                // Reached destination room
                return CalculatePath(endRoom);
            }

            openList.Remove(currentRoom);
            closedList.Add(currentRoom);

            foreach (Room neighbourRoom in GetValidNeighbours(currentRoom))
            {
                if (closedList.Contains(neighbourRoom)) continue;

                int tentativeGCost = currentRoom.gCost + CalculateDistance(currentRoom, neighbourRoom);
                if (tentativeGCost < neighbourRoom.gCost)
                {
                    neighbourRoom.cameFromRoom = currentRoom;
                    neighbourRoom.gCost = tentativeGCost;
                    neighbourRoom.hCost = CalculateDistance(neighbourRoom, endRoom);
                    neighbourRoom.CalculateFCost();

                    if (!openList.Contains(neighbourRoom))
                    {
                        openList.Add(neighbourRoom);
                    }
                }
            }
        }

        // Out of open rooms (no path)
        return null;
    }

    private int CalculateDistance(Room a, Room b)
    {
        // xDistance + yDistance
        return System.Math.Abs(a.Index.x - b.Index.x) + System.Math.Abs(a.Index.y - b.Index.y);
    }

    private Room GetLowestFCostRoom(List<Room> roomList)
    {
        Room lowestFCostRoom = roomList[0];
        for (int i = 1; i < roomList.Count; i++)
        {
            if (roomList[i].fCost < lowestFCostRoom.fCost)
            {
                lowestFCostRoom = roomList[i];
            }
        }
        return lowestFCostRoom;
    }

    public List<Room> CalculatePath(Room endRoom)
    {
        List<Room> path = new() { endRoom };
        Room currentRoom = endRoom;
        while (currentRoom.cameFromRoom != null)
        {
            path.Add(currentRoom.cameFromRoom);
            currentRoom = currentRoom.cameFromRoom;
        }
        path.Reverse();
        return path;
    }

    public List<Room> GetValidNeighbours(Room currentRoom)
    {
        // Valid neighbour has no wall between it and current room
        List<Room> neighbours = new();
        Vector2Int currentIndex = currentRoom.Index;

        // TOP
        if (currentIndex.y < maze.NumY - 1 && !currentRoom.HasWall(Room.Directions.TOP))
            neighbours.Add(maze.GetRoomAt(new Vector2Int(currentIndex.x, currentIndex.y + 1)));

        // RIGHT
        if (currentIndex.x < maze.NumX - 1 && !currentRoom.HasWall(Room.Directions.RIGHT))
            neighbours.Add(maze.GetRoomAt(new Vector2Int(currentIndex.x + 1, currentIndex.y)));

        // BOTTOM
        if (currentIndex.y > 0 && !currentRoom.HasWall(Room.Directions.BOTTOM))
            neighbours.Add(maze.GetRoomAt(new Vector2Int(currentIndex.x, currentIndex.y - 1)));

        // LEFT
        if (currentIndex.x > 0 && !currentRoom.HasWall(Room.Directions.LEFT))
            neighbours.Add(maze.GetRoomAt(new Vector2Int(currentIndex.x - 1, currentIndex.y)));

        return neighbours;
    }

    private void ResetPathfindingData()
    {
        if (maze == null) maze = GameManager.Instance.maze;

        for (int x = 0; x < maze.NumX; x++)
        {
            for (int y = 0; y < maze.NumY; y++)
            {
                Room room = maze.GetRoomAt(new Vector2Int(x, y));

                if (room != null)
                {
                    room.gCost = int.MaxValue;
                    room.hCost = 0;
                    room.cameFromRoom = null;
                }
            }
        }
    }
}