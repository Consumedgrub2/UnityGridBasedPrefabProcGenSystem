using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityRandom = UnityEngine.Random;

namespace ProceduralGeneration
{
    public class GridPrefabs : MonoBehaviour
    {
        //Room Prefabs

        //Levels start from the bottom of the facility and go to the top

        //(Unity cannot serialize 2d collections so...)
        //(And I also don't want arrays so...)
        //Fuck unity, it also keeps resetting scriptable object data which sometimes causes rooms to not spawn

        //Level 1
        [Header("Level 1 Rooms")]
        public List<GameObject> level_1_oneConnection = new List<GameObject>();
        public List<GameObject> level_1_twoConnectionStraight = new List<GameObject>();
        public List<GameObject> level_1_twoConnection = new List<GameObject>();
        public List<GameObject> level_1_threeConnection = new List<GameObject>();
        public List<GameObject> level_1_fourConnection = new List<GameObject>();

        //Level 2
        [Header("Level 2 Rooms")]
        public List<GameObject> level_2_oneConnection = new List<GameObject>();
        public List<GameObject> level_2_twoConnectionStraight = new List<GameObject>();
        public List<GameObject> level_2_twoConnection = new List<GameObject>();
        public List<GameObject> level_2_threeConnection = new List<GameObject>();
        public List<GameObject> level_2_fourConnection = new List<GameObject>();

        //Level 3
        [Header("Level 3 Rooms")]
        public List<GameObject> level_3_oneConnection = new List<GameObject>();
        public List<GameObject> level_3_twoConnectionStraight = new List<GameObject>();
        public List<GameObject> level_3_twoConnection = new List<GameObject>();
        public List<GameObject> level_3_threeConnection = new List<GameObject>();
        public List<GameObject> level_3_fourConnection = new List<GameObject>();

        //Required Room Prefabs
        [Header("Level 1 Required Rooms")]
        public List<GameObject> level_1_requiredRooms = new List<GameObject>();
        [Header("Level 2 Required Rooms")]
        public List<GameObject> level_2_requiredRooms = new List<GameObject>();
        [Header("Level 3 Required Rooms")]
        public List<GameObject> level_3_requiredRooms = new List<GameObject>();

        //To keep track of what required rooms are left
        public List<List<GameObject>> requiredRoomsRemaining = new List<List<GameObject>>() {
            new List<GameObject>(),
            new List<GameObject>(),
            new List<GameObject>()
        };

        //Door Prefabs
        [Header("Level 1 Doors")]
        public List<GameObject> level_1_doors = new List<GameObject>();
        [Header("Level 2 Doors")]
        public List<GameObject> level_2_doors = new List<GameObject>();
        [Header("Level 3 Doors")]
        public List<GameObject> level_3_doors = new List<GameObject>();

        //Selects a random room based on seed, level and connections
        public GameObject rollRoom(int roomCoordSeed, int level, GridObjectInformation.roomLayout roomLayout)
        {
            UnityRandom.InitState(roomCoordSeed);

            //Remember, levels of the facility start at 0
            switch (level)
            {
                case 0:
                    switch (roomLayout)
                    {
                        case GridObjectInformation.roomLayout.oneConnection:
                            return level_1_oneConnection[UnityRandom.Range(0, level_1_oneConnection.Count)];
                        case GridObjectInformation.roomLayout.twoConnectionStraight:
                            return level_1_twoConnectionStraight[UnityRandom.Range(0, level_1_twoConnectionStraight.Count)];
                        case GridObjectInformation.roomLayout.twoConnection:
                            return level_1_twoConnection[UnityRandom.Range(0, level_1_twoConnection.Count)];
                        case GridObjectInformation.roomLayout.threeConnection:
                            return level_1_threeConnection[UnityRandom.Range(0, level_1_threeConnection.Count)];
                        case GridObjectInformation.roomLayout.fourConnection:
                            return level_1_fourConnection[UnityRandom.Range(0, level_1_fourConnection.Count)];
                        default:
                            Debug.LogError("No prefab returned for rollRoom() method! Is it possible that the RoomLayout Enum field is not specified correctly in the GridObject data?");
                            return null;
                    }
                case 1:
                    switch (roomLayout)
                    {
                        case GridObjectInformation.roomLayout.oneConnection:
                            return level_2_oneConnection[UnityRandom.Range(0, level_2_oneConnection.Count)];
                        case GridObjectInformation.roomLayout.twoConnectionStraight:
                            return level_2_twoConnectionStraight[UnityRandom.Range(0, level_2_twoConnectionStraight.Count)];
                        case GridObjectInformation.roomLayout.twoConnection:
                            return level_2_twoConnection[UnityRandom.Range(0, level_2_twoConnection.Count)];
                        case GridObjectInformation.roomLayout.threeConnection:
                            return level_2_threeConnection[UnityRandom.Range(0, level_2_threeConnection.Count)];
                        case GridObjectInformation.roomLayout.fourConnection:
                            return level_2_fourConnection[UnityRandom.Range(0, level_2_fourConnection.Count)];
                        default:
                            Debug.LogError("No prefab returned for rollRoom() method! Is it possible that the RoomLayout Enum field is not specified correctly in the GridObject data?");
                            return null;
                    }
                case 2:
                    switch (roomLayout)
                    {
                        case GridObjectInformation.roomLayout.oneConnection:
                            return level_3_oneConnection[UnityRandom.Range(0, level_3_oneConnection.Count)];
                        case GridObjectInformation.roomLayout.twoConnectionStraight:
                            return level_3_twoConnectionStraight[UnityRandom.Range(0, level_3_twoConnectionStraight.Count)];
                        case GridObjectInformation.roomLayout.twoConnection:
                            return level_3_twoConnection[UnityRandom.Range(0, level_3_twoConnection.Count)];
                        case GridObjectInformation.roomLayout.threeConnection:
                            return level_3_threeConnection[UnityRandom.Range(0, level_3_threeConnection.Count)];
                        case GridObjectInformation.roomLayout.fourConnection:
                            return level_3_fourConnection[UnityRandom.Range(0, level_3_fourConnection.Count)];
                        default:
                            Debug.LogError("No prefab returned for rollRoom() method! Is it possible that the RoomLayout Enum field is not specified correctly in the GridObject data?");
                            return null;
                    }
                default:
                    switch (roomLayout)
                    {
                        case GridObjectInformation.roomLayout.oneConnection:
                            return level_1_oneConnection[UnityRandom.Range(0, level_1_oneConnection.Count)];
                        case GridObjectInformation.roomLayout.twoConnectionStraight:
                            return level_1_twoConnectionStraight[UnityRandom.Range(0, level_1_twoConnectionStraight.Count)];
                        case GridObjectInformation.roomLayout.twoConnection:
                            return level_1_twoConnection[UnityRandom.Range(0, level_1_twoConnection.Count)];
                        case GridObjectInformation.roomLayout.threeConnection:
                            return level_1_threeConnection[UnityRandom.Range(0, level_1_threeConnection.Count)];
                        case GridObjectInformation.roomLayout.fourConnection:
                            return level_1_fourConnection[UnityRandom.Range(0, level_1_fourConnection.Count)];
                        default:
                            Debug.LogError("No prefab returned for rollRoom() method! Is it possible that the RoomLayout Enum field is not specified correctly in the GridObject data?");
                            return null;
                    }
            }
        }

        //This should be initialized once since multiple times would reset the remaining required room amount
        //Must be called before calling rollRequiredRoom method
        public void initializeRoomsRemainingLists()
        {
            requiredRoomsRemaining[0] = new List<GameObject>(level_1_requiredRooms);
            requiredRoomsRemaining[1] = new List<GameObject>(level_2_requiredRooms);
            requiredRoomsRemaining[2] = new List<GameObject>(level_3_requiredRooms);
        }

        //Selects a random required room from the required room list of the specified level and then removes the selected one from the selected level so it doesn't generate again
        public GameObject rollRequiredRoom(int roomCoordSeed, int level)
        {
            UnityRandom.InitState(roomCoordSeed);

            if (requiredRoomsRemaining[level].Count > 0)
            {
                int selectedRoom = UnityRandom.Range(0, requiredRoomsRemaining[level].Count);
                GameObject roomPrefab = requiredRoomsRemaining[level][selectedRoom];
                requiredRoomsRemaining[level].RemoveAt(selectedRoom);
                return roomPrefab;
            }
            else { Debug.LogError("No more remaining required rooms to spawn for level " + level); return null; }
        }

        //Selects a random door based on seed and level of facility
        public GameObject rollDoor(int doorCoordSeed, int level)
        {
            UnityRandom.InitState(doorCoordSeed);

            switch (level)
            {
                case 0:
                    return level_1_doors[UnityRandom.Range(0, level_1_doors.Count)];
                case 1:
                    return level_2_doors[UnityRandom.Range(0, level_2_doors.Count)];
                case 2:
                    return level_3_doors[UnityRandom.Range(0, level_3_doors.Count)];
                default:
                    return level_1_doors[UnityRandom.Range(0, level_1_doors.Count)];
            }
        }
    }
}