using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using SystemRandom = System.Random;
using UnityRandom = UnityEngine.Random;
using System;
using UnityEngine.UI;

namespace ProceduralGeneration
{
    public class GridGenerator : MonoBehaviour
    {
        //References
        [SerializeField]
        private GridPrefabs gridPrefabs;
        [SerializeField]
        private List<GameObject> levelWorldAnchors = new List<GameObject>();
        [SerializeField]
        private List<GameObject> doorLevelWorldAnchors = new List<GameObject>();
        [SerializeField]
        private CullingSystem cullingSystem;

        //UI
        //Main settings
        [SerializeField]
        private GameObject mainSettingsPanel;
        [SerializeField]
        private TMP_InputField seedInputField;
        [SerializeField]
        private TMP_Dropdown mapSizeDropdown;
        [SerializeField]
        private Toggle playerToggle;
        [SerializeField]
        private Toggle navMeshTestToggle;
        [SerializeField]
        private Slider loadingBar;
        [SerializeField]
        private GameObject loadingIcon;

        //Info panel
        [SerializeField]
        private GameObject infoPanel;
        [SerializeField]
        private TMP_Text mapSeedValue;
        [SerializeField]
        private TMP_Text mapSizeValue;
        [SerializeField]
        private TMP_Text roomsSpawnedValue;
        [SerializeField]
        private TMP_Text agentsSpawnedValue;

        //Pasue panel
        [SerializeField]
        private GameObject pausePanel;

        //Viewing systems
        [SerializeField]
        private GameObject freeCameraPrefab;
        [SerializeField]
        private GameObject mainCameraInstance;
        [SerializeField]
        private GameObject freeCameraObjectInstance;

        //General Data
        private string seed;
        private int mapNumberGeneratorSeed;
        private int gridLevelSeed;
        private int roomCoordinateSeed;
        [SerializeField]
        private int totalRoomsSpawned;
        [SerializeField]
        private List<int> roomsSpawnedInFacility = new List<int>();

        //Required rooms should not be more than the max amount of rooms that can fit on the smallest level size for each level
        //Hierarchy goes: Level 0, Level 1, Level 2, etc
        private readonly List<int> requiredMinimumRoomsInFacility = new List<int>() { 9, 16, 40 };

        //Grid Data
        //Hierarchy for gridLevelArraySizes 2d list goes: ListOfMapSizes { SmallSizedMap { (8, 8), (4, 4) }, MediumSizedMap { Level2ArraySize E.X. (10, 10), Level3ArraySize, etc } }
        private readonly List<List<Vector2Int>> gridLevelArraySizes = new List<List<Vector2Int>>() {
            new List<Vector2Int>() { new Vector2Int(3, 3), new Vector2Int(5, 5), new Vector2Int(8, 8) },
            new List<Vector2Int>() { new Vector2Int(5, 5), new Vector2Int(7, 7), new Vector2Int(10, 10) },
            new List<Vector2Int>() { new Vector2Int(8, 8), new Vector2Int(13, 13), new Vector2Int(18, 18) },
            new List<Vector2Int>() { new Vector2Int(15, 15), new Vector2Int(20, 20), new Vector2Int(30, 30) }
        };

        //Main list of all facility GridObject map data
        private List<GridObject[,]> gridArrayList = new List<GridObject[,]>();

        private Vector2Int[] offsets = new Vector2Int[]
        {
            new Vector2Int(0, 1),
            new Vector2Int(1, 0),
            new Vector2Int(0, -1),
            new Vector2Int(-1, 0),
        };

        //Main lists that apply to all levels
        [SerializeField]
        private GridObject zeroConnectionGridObject;
        [SerializeField]
        private GridObject zeroOmniConnectionGridObject; //This allows for anything that could realistically generate next to a blank to generate
        [SerializeField]
        private GridObject fourConnectionGridObject;
        [SerializeField]
        private List<GridObject> allPossibleGridObjects = new List<GridObject>(); //This should not include the zeroConnection GridObjects, that's what the vars above this one is for

        private List<List<GridObject>> generatedGridObjects = new List<List<GridObject>>();
        private List<List<GameObject>> generatedRooms = new List<List<GameObject>>();
        private List<List<GameObject>> generatedDoors = new List<List<GameObject>>();

        //Main Lists of current level being generated
        private List<Vector2Int> collapseList = new List<Vector2Int>();

        //Door system
        private List<List<Vector2Int>> doorCoordinates = new List<List<Vector2Int>>();

        //Temporary
        public void freeCameraSpawn()
        {
            mainCameraInstance.SetActive(false);
            freeCameraObjectInstance = Instantiate(freeCameraPrefab);

            //Temporary, culling system helpers
            cullingSystem.player = freeCameraObjectInstance;
            cullingSystem.isCullingSystemActive = true;
        }

        //Temporary
        public void exitViewMode()
        {
            if (freeCameraObjectInstance != null) { pausePanel.SetActive(false); Destroy(freeCameraObjectInstance); }
            mainCameraInstance.SetActive(true);

            //Temporary, culling system helpers
            cullingSystem.isCullingSystemActive = false;
            cullingSystem.player = null;
            cullingSystem.objectsToCull.Clear();
            cullingSystem.objectsToCull = new List<ObjectCuller>();

            //Reset loading bar
            loadingBar.value = 0f;
            infoPanel.SetActive(false);
            mainSettingsPanel.SetActive(true);
        }

        public void startMapGeneration()
        {
            //Temporary, UI Code, Seed must be inputed
            if (seedInputField.text == "") { return; }
            mainSettingsPanel.SetActive(false);
            infoPanel.SetActive(true);
            loadingIcon.SetActive(true);
            mapSeedValue.text = seedInputField.text;
            mapSizeValue.text = mapSizeDropdown.captionText.text;

            StartCoroutine(generateMap());
        }

        public void startDestroyMap()
        {
            StartCoroutine(destroyMap());

            //Temporary, this must be called after map is completely destroyed later on
            exitViewMode();
        }

        public IEnumerator generateMap()
        {
            //Reset loading bar
            loadingBar.value = 0f;

            seed = seedInputField.text;
            mapNumberGeneratorSeed = seed.GetHashCode();

            //Remove anything prior to a new map
            yield return StartCoroutine(destroyMap());
            loadingBar.value += 0.1f;

            //Initialize system
            yield return StartCoroutine(initializeGridArray());
            loadingBar.value += 0.1f;

            //Generate layout
            yield return StartCoroutine(collapseRoomsSystem());
            loadingBar.value += 0.3f;

            //Corrections
            yield return StartCoroutine(correctMapGridObjectsSystem());
            loadingBar.value += 0.2f;

            //Minimum required room corrections
            yield return StartCoroutine(minimumRequiredRoomCorrections());
            loadingBar.value += 0.2f;

            roomsSpawnedValue.text = totalRoomsSpawned.ToString();

            //Spawn rooms
            yield return StartCoroutine(spawnMapGridObjectPrefabs());
            loadingBar.value += 0.1f;

            yield return new WaitForSeconds(1.5f);
            loadingIcon.SetActive(false);
            //Temporary, must do this in the coroutine to prevent spawning until generation is done
            freeCameraSpawn();

            yield return null;
        }

        public void generateRandomSeed()
        {
            SystemRandom random = new SystemRandom();
            int seedLength = random.Next(10, 26);
            string localSeed = "";
            const string alphaNumeric = "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZ`~!@#$%^&*()-=[];',./_+{}:\\\"<>?abcdefghijklmnopqrstuvwxyz0123456789";

            for (int i = 0; i < seedLength; i++)
            {
                localSeed += alphaNumeric[random.Next(0, alphaNumeric.Length)];
            }

            seedInputField.text = localSeed;
        }

        public IEnumerator destroyMap()
        {
            //Destroy every room prefab in every level
            foreach (List<GameObject> level in generatedRooms)
            {
                for (int room = 0; room < level.Count; room++)
                {
                    Destroy(level[room]);
                    level[room] = null;
                }
            }
            generatedRooms.Clear();
            generatedRooms = new List<List<GameObject>>();

            //Destroy every door prefab for every level
            foreach (List<GameObject> level in generatedDoors)
            {
                for (int door = 0; door < level.Count; door++)
                {
                    Destroy(level[door]);
                    level[door] = null;
                }
            }
            generatedDoors.Clear();
            generatedDoors = new List<List<GameObject>>();

            //Clear every level's grid of GridObject entrys
            foreach (GridObject[,] gridArray in gridArrayList)
            {
                for (int column = 0; column < gridArray.GetLength(0); column++)
                {
                    for (int row = 0; row < gridArray.GetLength(1); row++)
                    {
                        ScriptableObject.Destroy(gridArray[column, row]);
                        gridArray[column, row] = null;
                    }
                }
            }

            gridArrayList.Clear();
            gridArrayList = new List<GridObject[,]>();
            generatedGridObjects.Clear();
            generatedGridObjects = new List<List<GridObject>>();

            totalRoomsSpawned = 0;
            roomsSpawnedInFacility.Clear();
            roomsSpawnedInFacility = new List<int>();

            //Clear anything from the global collapse list
            collapseList.Clear();
            collapseList = new List<Vector2Int>();

            //Clear list of door coordinates
            doorCoordinates.Clear();
            doorCoordinates = new List<List<Vector2Int>>();

            yield return null;
        }

        public IEnumerator initializeGridArray()
        {
            //Initialize the 2d GridObject array for each level based on facility size presets
            for (int i = 0; i < gridLevelArraySizes[mapSizeDropdown.value].Count; i++)
            {
                gridArrayList.Add(new GridObject[gridLevelArraySizes[mapSizeDropdown.value][i].x, gridLevelArraySizes[mapSizeDropdown.value][i].y]);

                //Initialize these for the amount of levels there are
                generatedGridObjects.Add(new List<GridObject>());
                generatedRooms.Add(new List<GameObject>());
                generatedDoors.Add(new List<GameObject>());
                doorCoordinates.Add(new List<Vector2Int>());
                roomsSpawnedInFacility.Add(0);
            }

            yield return null;
        }

        //Additional helper methods for collapse rooms system

        public bool isGridObjectWithinBounds(int level, Vector2Int coordinates)
        {
            if (coordinates.x > -1 && coordinates.x < gridLevelArraySizes[mapSizeDropdown.value][level].x && coordinates.y > -1 && coordinates.y < gridLevelArraySizes[mapSizeDropdown.value][level].y)
            {
                return true;
            }
            else
            {
                return false;
            }
        }

        public void eliminatePossibleRooms(List<GridObject> potentialObjects, List<GridObject> validObjects)
        {
            for (int i = potentialObjects.Count - 1; i > -1; i--)
            {
                if (!validObjects.Contains(potentialObjects[i]))
                {
                    potentialObjects.RemoveAt(i);
                }
            }
        }

        //Collapse rooms system helper method

        public IEnumerator collapseRoomsSystem()
        {
            //Reminder: The first level of the facility starts at 0
            for (int level = 0; level < gridArrayList.Count; level++)
            {
                gridLevelSeed = (level + mapNumberGeneratorSeed).GetHashCode();
                UnityRandom.InitState(gridLevelSeed);

                int posX = UnityRandom.Range(0, gridLevelArraySizes[mapSizeDropdown.value][level].x);
                int posY = UnityRandom.Range(0, gridLevelArraySizes[mapSizeDropdown.value][level].y);

                collapseList.Add(new Vector2Int(posX, posY));

                yield return StartCoroutine(collapseRoomsLevel(level));
            }

            yield return null;
        }

        public IEnumerator collapseRoomsLevel(int level)
        {
            while (collapseList.Count > 0)
            {
                int x = collapseList[0].x;
                int y = collapseList[0].y;

                //Get the room coordinate seed to make room selection dependent on map and coords
                roomCoordinateSeed = (new Vector2Int(x, y).GetHashCode() + level + mapNumberGeneratorSeed).GetHashCode();
                UnityRandom.InitState(roomCoordinateSeed);

                List<GridObject> potentialObjects = new List<GridObject>(allPossibleGridObjects);

                for (int i = 0; i < offsets.Length; i++)
                {
                    Vector2Int adjacentGridObjectCoordinates = new Vector2Int(x + offsets[i].x, y + offsets[i].y);

                    if (isGridObjectWithinBounds(level, adjacentGridObjectCoordinates))
                    {
                        GridObject adjacentGridObject = gridArrayList[level][adjacentGridObjectCoordinates.x, adjacentGridObjectCoordinates.y];

                        if (adjacentGridObject != null)
                        {
                            switch (i) //Check neighboring tiles and whittle down possible tiles that can be selected for the one coordinate we are trying to generate at
                            {
                                case 0:
                                    eliminatePossibleRooms(potentialObjects, gridArrayList[level][adjacentGridObjectCoordinates.x, adjacentGridObjectCoordinates.y].possibleDownConnections);
                                    break;
                                case 1:
                                    eliminatePossibleRooms(potentialObjects, gridArrayList[level][adjacentGridObjectCoordinates.x, adjacentGridObjectCoordinates.y].possibleLeftConnections);
                                    break;
                                case 2:
                                    eliminatePossibleRooms(potentialObjects, gridArrayList[level][adjacentGridObjectCoordinates.x, adjacentGridObjectCoordinates.y].possibleUpConnections);
                                    break;
                                case 3:
                                    eliminatePossibleRooms(potentialObjects, gridArrayList[level][adjacentGridObjectCoordinates.x, adjacentGridObjectCoordinates.y].possibleRightConnections);
                                    break;
                            }
                        }
                        else
                        {
                            if (!collapseList.Contains(adjacentGridObjectCoordinates)) { collapseList.Add(adjacentGridObjectCoordinates); }
                        }
                    }
                    else //We are at the edge of the map, do not generate a connection going outside bounds
                    {
                        switch (i)
                        {
                            case 0:
                                eliminatePossibleRooms(potentialObjects, zeroConnectionGridObject.possibleDownConnections);
                                break;
                            case 1:
                                eliminatePossibleRooms(potentialObjects, zeroConnectionGridObject.possibleLeftConnections);
                                break;
                            case 2:
                                eliminatePossibleRooms(potentialObjects, zeroConnectionGridObject.possibleUpConnections);
                                break;
                            case 3:
                                eliminatePossibleRooms(potentialObjects, zeroConnectionGridObject.possibleRightConnections);
                                break;
                        }
                    }
                }

                //Choose GridObject based on remaining potential GridObjects and then spawn a room later based off of the choosen GridObject layout
                if (potentialObjects.Count > 0)
                {
                    UnityRandom.InitState(roomCoordinateSeed);
                    gridArrayList[level][x, y] = ScriptableObject.Instantiate(potentialObjects[UnityRandom.Range(0, potentialObjects.Count)]);
                    GridObject currentGridObject = gridArrayList[level][x, y];
                    currentGridObject.generationCoordinate = new Vector2Int(x, y);

                    //Make sure to add to the correct level
                    generatedGridObjects[level].Add(currentGridObject);
                    //Add to the amount of roomsSpawned for this level and total in facility
                    roomsSpawnedInFacility[level]++;
                    totalRoomsSpawned++;
                }
                //If no potential GridObjects remain
                else
                {
                    //Assign blank GridObject so the algorithm doesn't keep adding this to the collapse list and will tell tiles to generate around this
                    gridArrayList[level][x, y] = ScriptableObject.Instantiate(zeroConnectionGridObject);
                    GridObject currentGridObject = gridArrayList[level][x, y];
                    currentGridObject.generationCoordinate = new Vector2Int(x, y);
                }

                collapseList.RemoveAt(0);
            }

            //Clear the collapse list so when this gets called again in another loop iteration, it's ready to be worked with
            collapseList.Clear();
            collapseList = new List<Vector2Int>();

            yield return null;
        }

        //Used for required rooms corrections, returns a collapsed GridObject based on coordinate, level and made up neighbors
        //AdjacentGridObjects Hierarchy goes: Up, Right, Down, Left
        public GridObject collapseSingleRoom(int level, Vector2Int coordinate, List<GridObject> adjacentGridObjects)
        {
            //Get the room coordinate seed to make room selection dependent on map and coords
            roomCoordinateSeed = (coordinate.GetHashCode() + level + mapNumberGeneratorSeed).GetHashCode();
            UnityRandom.InitState(roomCoordinateSeed);

            List<GridObject> potentialObjects = new List<GridObject>(allPossibleGridObjects);

            eliminatePossibleRooms(potentialObjects, adjacentGridObjects[0].possibleDownConnections);
            eliminatePossibleRooms(potentialObjects, adjacentGridObjects[1].possibleLeftConnections);
            eliminatePossibleRooms(potentialObjects, adjacentGridObjects[2].possibleUpConnections);
            eliminatePossibleRooms(potentialObjects, adjacentGridObjects[3].possibleRightConnections);

            if (potentialObjects.Count > 0)
            {
                UnityRandom.InitState(roomCoordinateSeed);
                return potentialObjects[UnityRandom.Range(0, potentialObjects.Count)];
            }
            else
            {
                return zeroConnectionGridObject;
            }
        }

        //Helper methods for modders

        public GridObject obtainGridObjectAtCoordinate(int level, Vector2Int coord)
        {
            return gridArrayList[level][coord.x, coord.y];
        }

        //Corrections system helper method

        public IEnumerator correctMapGridObjectsSystem()
        {
            for (int level = 0; level < gridArrayList.Count; level++)
            {
                yield return StartCoroutine(correctMapGridObjectsLevel(level));
            }

            yield return null;
        }

        //Corrections system

        public IEnumerator correctMapGridObjectsLevel(int level)
        {
            //Local Corrections lists
            List<GridObject> gridObjectsToCorrectOnCurrentLevel = new List<GridObject>();
            List<GridObject> currentGridObjectsIsland = new List<GridObject>();
            List<List<GridObject>> gridObjectsIslandsListForLevel = new List<List<GridObject>>();

            //Remove smallest islands corrections

            //Group all clusters of rooms into islands

            //Initialize the level specific list for this level worth of islands
            gridObjectsToCorrectOnCurrentLevel = new List<GridObject>(generatedGridObjects[level]);

            //Loop until every GridObject on this currently looped level is corrected
            while (gridObjectsToCorrectOnCurrentLevel.Count > 0)
            {
                //Initialize island to be built
                currentGridObjectsIsland.Add(gridObjectsToCorrectOnCurrentLevel[0]);

                //Loop through every GridObject on this island being currently built at the same time
                for (int objectIndex = 0; objectIndex < currentGridObjectsIsland.Count; objectIndex++)
                {
                    Vector2Int currentGridObjectCoords = currentGridObjectsIsland[objectIndex].generationCoordinate;

                    for (int i = 0; i < offsets.Length; i++)
                    {
                        Vector2Int adjacentGridObjectCoordinates = new Vector2Int(currentGridObjectCoords.x + offsets[i].x, currentGridObjectCoords.y + offsets[i].y);

                        if (isGridObjectWithinBounds(level, adjacentGridObjectCoordinates))
                        {
                            GridObject adjacentGridObject = gridArrayList[level][adjacentGridObjectCoordinates.x, adjacentGridObjectCoordinates.y];

                            //If the neighboring GridObject is a blank or actual room
                            if (adjacentGridObject.roomType != GridObjectInformation.roomLayout.zeroConnection)
                            {
                                //Add the neighboring GridObject to the end of the list to be grouped in the current island if not added already
                                if (!currentGridObjectsIsland.Contains(adjacentGridObject))
                                {
                                    currentGridObjectsIsland.Add(adjacentGridObject);
                                }
                            }
                        }
                    }
                }

                //Add the newly made island of GridObjects to the level list of islands, then loop again for the next island to be built
                gridObjectsIslandsListForLevel.Add(new List<GridObject>(currentGridObjectsIsland));

                //Loop backwards and remove the island GridObjects from the corrections list
                for (int i = gridObjectsToCorrectOnCurrentLevel.Count - 1; i >= 0; i--)
                {
                    if (currentGridObjectsIsland.Contains(gridObjectsToCorrectOnCurrentLevel[i]))
                    {
                        gridObjectsToCorrectOnCurrentLevel.RemoveAt(i);
                    }
                }

                currentGridObjectsIsland.Clear();
                currentGridObjectsIsland = new List<GridObject>();
            }

            gridObjectsToCorrectOnCurrentLevel.Clear();
            gridObjectsToCorrectOnCurrentLevel = new List<GridObject>();

            //Remove the smallest islands and only keep the largest ones for each level of the facility

            //Find the biggest island
            List<GridObject> biggestIsland = gridObjectsIslandsListForLevel[0];

            for (int island = 0; island < gridObjectsIslandsListForLevel.Count; island++)
            {
                if (gridObjectsIslandsListForLevel[island].Count > biggestIsland.Count)
                {
                    biggestIsland = gridObjectsIslandsListForLevel[island];
                }
            }

            //Remove the smaller islands for this level
            for (int island = gridObjectsIslandsListForLevel.Count - 1; island >= 0; island--)
            {
                if (gridObjectsIslandsListForLevel[island] != biggestIsland)
                {
                    //Loop and remove references
                    for (int objectInIsland = 0; objectInIsland < gridObjectsIslandsListForLevel[island].Count; objectInIsland++)
                    {
                        //Remove reference from GeneratedGridObjects
                        generatedGridObjects[level].Remove(gridObjectsIslandsListForLevel[island][objectInIsland]);
                        //Remove reference from GridArrayList and substitute blank GridObject
                        for (int column = 0; column < gridArrayList[level].GetLength(0); column++)
                        {
                            for (int row = 0; row < gridArrayList[level].GetLength(1); row++)
                            {
                                if (gridArrayList[level][column, row] == gridObjectsIslandsListForLevel[island][objectInIsland])
                                {
                                    gridArrayList[level][column, row] = ScriptableObject.Instantiate(zeroConnectionGridObject);
                                    gridArrayList[level][column, row].generationCoordinate = gridObjectsIslandsListForLevel[island][objectInIsland].generationCoordinate;
                                    //Make sure to destroy instantiated scriptable object, not just the reference to it
                                    ScriptableObject.Destroy(gridObjectsIslandsListForLevel[island][objectInIsland]);
                                    //Don't forget to remove from room total on this level and total in facility
                                    roomsSpawnedInFacility[level]--;
                                    totalRoomsSpawned--;
                                }
                            }
                        }
                    }

                    gridObjectsIslandsListForLevel.Remove(gridObjectsIslandsListForLevel[island]);
                }
            }

            //Dead end corrections

            //Loop through every GridObject in looped level
            for (int gridObject = 0; gridObject < generatedGridObjects[level].Count; gridObject++)
            {
                GridObject currentGridObject = generatedGridObjects[level][gridObject];
                int x = currentGridObject.generationCoordinate.x;
                int y = currentGridObject.generationCoordinate.y;

                //For every neighboring GridObject position
                for (int i = 0; i < offsets.Length; i++)
                {
                    int adjacentX = x + offsets[i].x;
                    int adjacentY = y + offsets[i].y;

                    //If the adjacent GridObject is within bounds
                    if (isGridObjectWithinBounds(level, new Vector2Int(adjacentX, adjacentY)))
                    {
                        GridObject adjacentGridObject = gridArrayList[level][adjacentX, adjacentY];

                        //If the adjacent GridObject is a blank GridObject or basically has no possible connections, then a dead end could spawn here
                        if (adjacentGridObject.roomType == GridObjectInformation.roomLayout.zeroConnection)
                        {
                            //Generate a dead end depending on which adjacent GridObject neighbor is currently looped on
                            switch (i)
                            {
                                //First check to see if it's possible to generate a GridObject in the offset currently looped on
                                //Secondly, find the first one connection inside its allowed connections list and generate it in the offset coordinate
                                //Do this after deleting the old room reference and then afterwards add the new reference to any reference lists and the GridArrayList
                                //Break out of the loop to prevent generating any unnecessary extra rooms
                                case 0:
                                    if (currentGridObject.possibleUpConnections.Count > 0)
                                    {
                                        foreach (GridObject gridObjConnection in currentGridObject.possibleUpConnections)
                                        {
                                            if (gridObjConnection.roomType == GridObjectInformation.roomLayout.oneConnection)
                                            {
                                                generatedGridObjects[level].Remove(adjacentGridObject);
                                                ScriptableObject.Destroy(adjacentGridObject);
                                                gridArrayList[level][adjacentX, adjacentY] = ScriptableObject.Instantiate(gridObjConnection);
                                                gridArrayList[level][adjacentX, adjacentY].generationCoordinate = new Vector2Int(adjacentX, adjacentY);
                                                generatedGridObjects[level].Add(gridArrayList[level][adjacentX, adjacentY]);
                                                //Don't forget to add to room total on this level and total in facility
                                                roomsSpawnedInFacility[level]++;
                                                totalRoomsSpawned++;
                                                break;
                                            }
                                        }
                                    }
                                    break;
                                case 1:
                                    if (currentGridObject.possibleRightConnections.Count > 0)
                                    {
                                        foreach (GridObject gridObjConnection in currentGridObject.possibleRightConnections)
                                        {
                                            if (gridObjConnection.roomType == GridObjectInformation.roomLayout.oneConnection)
                                            {
                                                generatedGridObjects[level].Remove(adjacentGridObject);
                                                ScriptableObject.Destroy(adjacentGridObject);
                                                gridArrayList[level][adjacentX, adjacentY] = ScriptableObject.Instantiate(gridObjConnection);
                                                gridArrayList[level][adjacentX, adjacentY].generationCoordinate = new Vector2Int(adjacentX, adjacentY);
                                                generatedGridObjects[level].Add(gridArrayList[level][adjacentX, adjacentY]);
                                                //Don't forget to add to room total on this level and total in facility
                                                roomsSpawnedInFacility[level]++;
                                                totalRoomsSpawned++;
                                                break;
                                            }
                                        }
                                    }
                                    break;
                                case 2:
                                    if (currentGridObject.possibleDownConnections.Count > 0)
                                    {
                                        foreach (GridObject gridObjConnection in currentGridObject.possibleDownConnections)
                                        {
                                            if (gridObjConnection.roomType == GridObjectInformation.roomLayout.oneConnection)
                                            {
                                                generatedGridObjects[level].Remove(adjacentGridObject);
                                                ScriptableObject.Destroy(adjacentGridObject);
                                                gridArrayList[level][adjacentX, adjacentY] = ScriptableObject.Instantiate(gridObjConnection);
                                                gridArrayList[level][adjacentX, adjacentY].generationCoordinate = new Vector2Int(adjacentX, adjacentY);
                                                generatedGridObjects[level].Add(gridArrayList[level][adjacentX, adjacentY]);
                                                //Don't forget to add to room total on this level and total in facility
                                                roomsSpawnedInFacility[level]++;
                                                totalRoomsSpawned++;
                                                break;
                                            }
                                        }
                                    }
                                    break;
                                case 3:
                                    if (currentGridObject.possibleLeftConnections.Count > 0)
                                    {
                                        foreach (GridObject gridObjConnection in currentGridObject.possibleLeftConnections)
                                        {
                                            if (gridObjConnection.roomType == GridObjectInformation.roomLayout.oneConnection)
                                            {
                                                generatedGridObjects[level].Remove(adjacentGridObject);
                                                ScriptableObject.Destroy(adjacentGridObject);
                                                gridArrayList[level][adjacentX, adjacentY] = ScriptableObject.Instantiate(gridObjConnection);
                                                gridArrayList[level][adjacentX, adjacentY].generationCoordinate = new Vector2Int(adjacentX, adjacentY);
                                                generatedGridObjects[level].Add(gridArrayList[level][adjacentX, adjacentY]);
                                                //Don't forget to add to room total on this level and total in facility
                                                roomsSpawnedInFacility[level]++;
                                                totalRoomsSpawned++;
                                                break;
                                            }
                                        }
                                    }
                                    break;
                            }
                        }
                    }
                }
            }

            yield return null;
        }

        public IEnumerator minimumRequiredRoomCorrections()
        {
            //Minimum required rooms corrections

            //For every level
            for (int level = 0; level < gridArrayList.Count; level++)
            {
                //Keep running collapse system if minimum required room count is not met
                while (roomsSpawnedInFacility[level] < requiredMinimumRoomsInFacility[level])
                {
                    //For infinite loop check before generation logic
                    bool maxRoomsErrorEnabled = true;

                    for (int column = 0; column < gridArrayList[level].GetLength(0); column++)
                    {
                        for (int row = 0; row < gridArrayList[level].GetLength(1); row++)
                        {
                            if (gridArrayList[level][column, row].roomType == GridObjectInformation.roomLayout.zeroConnection)
                            {
                                maxRoomsErrorEnabled = false;
                            }
                        }
                    }

                    //If a zeroConnection GridObject was not found and the minimum required rooms amount has not been met, avoid infinite looping
                    if (maxRoomsErrorEnabled)
                    {
                        //Either minimum required rooms is larger than max possible rooms for level, or additional error occurred
                        Debug.LogError("Couldn't finish adding required rooms for level " + level + ". Is it possible that minimum required rooms for this level are higher than the max that could generate? Or additional error?");
                        //Break to try correcting the next level if possible
                        break;
                    }

                    //For every GridObject on the current level
                    for (int i = 0; i < generatedGridObjects[level].Count; i++)
                    {
                        GridObject currentRoom = generatedGridObjects[level][i];
                        Vector2Int currentRoomCoords = generatedGridObjects[level][i].generationCoordinate;
                        List<GridObject> adjacentNeighborGridObjects = new List<GridObject>();
                        bool isFlaggedForAdditionalConnection = false;
                        Vector2Int collapseNeighborCoords = new Vector2Int();

                        //For checking prior connections before making the correction
                        List<List<GridObject>> currentRoomRuleset = new List<List<GridObject>>{ currentRoom.possibleUpConnections, currentRoom.possibleRightConnections, currentRoom.possibleDownConnections, currentRoom.possibleLeftConnections };

                        //Obtain neighbors for CollapseSingleRoom method
                        for (int j = 0; j < offsets.Length; j++)
                        {
                            Vector2Int adjacentGridObjectCoordinates = new Vector2Int(currentRoomCoords.x + offsets[j].x, currentRoomCoords.y + offsets[j].y);

                            if (isGridObjectWithinBounds(level, adjacentGridObjectCoordinates))
                            {
                                //Check neighboring tiles to see if there is a blank neighbor that can be turned into another connection to generate additional rooms on the current level
                                if (gridArrayList[level][adjacentGridObjectCoordinates.x, adjacentGridObjectCoordinates.y].roomType == GridObjectInformation.roomLayout.zeroConnection)
                                {
                                    //If already flagged for additional connection, if any other empty neighbors are found, do not generate anymore additional connections
                                    if (!isFlaggedForAdditionalConnection)
                                    {
                                        adjacentNeighborGridObjects.Add(fourConnectionGridObject);
                                        collapseNeighborCoords = adjacentGridObjectCoordinates;
                                        isFlaggedForAdditionalConnection = true;
                                    }
                                    else
                                    {
                                        adjacentNeighborGridObjects.Add(zeroOmniConnectionGridObject);
                                    }
                                }
                                else
                                {
                                    //Check direction that is currently looped through to see if either the connection was an existing one before the we are about to do in order to recollapse the existing connection, else simulate a zero connection
                                    //Check the current looped room's ruleset
                                    if (currentRoomRuleset[j].Count > 0)
                                    {
                                        adjacentNeighborGridObjects.Add(fourConnectionGridObject);
                                    }
                                    else
                                    {
                                        adjacentNeighborGridObjects.Add(zeroOmniConnectionGridObject);
                                    }
                                }
                            }
                            else //Out of GridArray bounds, don't generate a connection leading out of bounds
                            {
                                adjacentNeighborGridObjects.Add(zeroOmniConnectionGridObject);
                            }
                        }

                        if (isFlaggedForAdditionalConnection)
                        {
                            //Remove old GridObject references and overwrite with the new collapsed GridObject
                            ScriptableObject.Destroy(gridArrayList[level][currentRoomCoords.x, currentRoomCoords.y]);
                            GridObject collapsedGridObject = ScriptableObject.Instantiate(collapseSingleRoom(level, currentRoomCoords, adjacentNeighborGridObjects));
                            collapsedGridObject.generationCoordinate = currentRoomCoords;
                            generatedGridObjects[level][i] = collapsedGridObject;
                            gridArrayList[level][currentRoomCoords.x, currentRoomCoords.y] = collapsedGridObject;

                            //Set the neighbor coords to collapse additional room
                            Vector2Int oldCoordinates = currentRoomCoords;
                            currentRoomCoords = collapseNeighborCoords;

                            //Clear previously used neighbors
                            adjacentNeighborGridObjects.Clear();
                            adjacentNeighborGridObjects = new List<GridObject>();

                            //Check connections of the neighbor and collapse a dead end
                            for (int j = 0; j < offsets.Length; j++)
                            {
                                Vector2Int adjacentGridObjectCoordinates = new Vector2Int(currentRoomCoords.x + offsets[j].x, currentRoomCoords.y + offsets[j].y);

                                //If old coords are found, generate a connection leading back to them
                                if (adjacentGridObjectCoordinates == oldCoordinates)
                                {
                                    adjacentNeighborGridObjects.Add(fourConnectionGridObject);
                                }
                                else
                                {
                                    adjacentNeighborGridObjects.Add(zeroOmniConnectionGridObject);
                                }
                            }

                            ScriptableObject.Destroy(gridArrayList[level][currentRoomCoords.x, currentRoomCoords.y]);
                            collapsedGridObject = ScriptableObject.Instantiate(collapseSingleRoom(level, currentRoomCoords, adjacentNeighborGridObjects));
                            collapsedGridObject.generationCoordinate = currentRoomCoords;
                            generatedGridObjects[level].Add(collapsedGridObject);
                            gridArrayList[level][currentRoomCoords.x, currentRoomCoords.y] = collapsedGridObject;

                            //Don't forget to add to room total on this level and total in facility
                            roomsSpawnedInFacility[level]++;
                            totalRoomsSpawned++;
                        }

                        //Some seeds generate lots of straights, so stop generating if we've met the requirement early
                        //This improves performance anyways by reducing the amount of checks and memory used to finish the loop
                        if (roomsSpawnedInFacility[level] >= requiredMinimumRoomsInFacility[level])
                        {
                            break;
                        }
                    }
                }
            }

            yield return null;
        }

        public IEnumerator spawnMapGridObjectPrefabs()
        {
            gridPrefabs.initializeRoomsRemainingLists();

            for (int level = 0; level < gridArrayList.Count; level++)
            {
                gridLevelSeed = (level + mapNumberGeneratorSeed).GetHashCode();
                List<GridObject> currentLevelGridObjects = new List<GridObject>(generatedGridObjects[level]);

                while (currentLevelGridObjects.Count > 0)
                {
                    UnityRandom.InitState(gridLevelSeed);
                    GridObject currentGridObject = currentLevelGridObjects[UnityRandom.Range(0, currentLevelGridObjects.Count)];

                    roomCoordinateSeed = (currentGridObject.generationCoordinate.GetHashCode() + level + mapNumberGeneratorSeed).GetHashCode();
                    UnityRandom.InitState(roomCoordinateSeed);

                    int worldX = currentGridObject.generationCoordinate.x * 30;
                    int worldY = currentGridObject.generationCoordinate.y * 30;

                    //Prefab to spawn
                    GameObject roomPrefab;

                    //Check to see if required room prefabs need to be spawned
                    if (gridPrefabs.requiredRoomsRemaining[level].Count > 0)
                    {
                        //TODO
                        //Add check to see if current required room prefabs to spawn is greater than gridobjects on this level. If so, throw error.

                        //Roll a required room
                        roomPrefab = gridPrefabs.rollRequiredRoom(roomCoordinateSeed, level);

                        //Add the room to the correct level of the world
                        GameObject instantiatedRoom = Instantiate(roomPrefab, new Vector3(worldX, levelWorldAnchors[level].transform.position.y, worldY), Quaternion.Euler(0, 0, 0), levelWorldAnchors[level].transform);

                        roomCoordinateSeed = (currentGridObject.generationCoordinate.GetHashCode() + level + mapNumberGeneratorSeed).GetHashCode();
                        UnityRandom.InitState(roomCoordinateSeed);

                        //Rotate the room randomly
                        int[] rotations = { 0, 90, 180, 270 };
                        int selectedRotation = UnityRandom.Range(0, 4);
                        GameObject roomCenterPivot = instantiatedRoom.GetComponent<RoomGenerationData>().roomCenter;
                        roomCenterPivot.transform.localRotation = Quaternion.Euler(0, rotations[selectedRotation], 0);

                        //Rotate connections of room prefab to match with the selectedRotation of the gridObject
                        //Ensures the correct connections get disabled
                        instantiatedRoom.GetComponent<RoomGenerationData>().rotateConnectionsRight(selectedRotation);

                        //Loop through gridObject neighbors to check which connections need to be disabled after rotating the room as well as which connections need doors
                        for (int j = 0; j < offsets.Length; j++)
                        {
                            Vector2Int adjacentGridObjectCoordinates = new Vector2Int(currentGridObject.generationCoordinate.x + offsets[j].x, currentGridObject.generationCoordinate.y + offsets[j].y);

                            if (isGridObjectWithinBounds(level, adjacentGridObjectCoordinates))
                            {
                                if (gridArrayList[level][adjacentGridObjectCoordinates.x, adjacentGridObjectCoordinates.y].roomType != GridObjectInformation.roomLayout.zeroConnection)
                                {
                                    switch (j)
                                    {
                                        case 0:
                                            if (gridArrayList[level][adjacentGridObjectCoordinates.x, adjacentGridObjectCoordinates.y].possibleDownConnections.Count > 0)
                                            {
                                                //Spawn a door at this offset and keep this connection enabled
                                                int doorCoordSeed = (j + currentGridObject.generationCoordinate.GetHashCode() + level + mapNumberGeneratorSeed).GetHashCode();
                                                GameObject doorPrefab = gridPrefabs.rollDoor(doorCoordSeed, level);
                                                spawnDoorAtCoordinate(doorPrefab, level, worldX, worldY, j);
                                            }
                                            else { instantiatedRoom.GetComponent<RoomGenerationData>().disableConnection(j); }
                                            break;
                                        case 1:
                                            if (gridArrayList[level][adjacentGridObjectCoordinates.x, adjacentGridObjectCoordinates.y].possibleLeftConnections.Count > 0)
                                            {
                                                //Spawn a door at this offset and keep this connection enabled
                                                int doorCoordSeed = (j + currentGridObject.generationCoordinate.GetHashCode() + level + mapNumberGeneratorSeed).GetHashCode();
                                                GameObject doorPrefab = gridPrefabs.rollDoor(doorCoordSeed, level);
                                                spawnDoorAtCoordinate(doorPrefab, level, worldX, worldY, j);
                                            }
                                            else { instantiatedRoom.GetComponent<RoomGenerationData>().disableConnection(j); }
                                            break;
                                        case 2:
                                            if (gridArrayList[level][adjacentGridObjectCoordinates.x, adjacentGridObjectCoordinates.y].possibleUpConnections.Count > 0)
                                            {
                                                //Spawn a door at this offset and keep this connection enabled
                                                int doorCoordSeed = (j + currentGridObject.generationCoordinate.GetHashCode() + level + mapNumberGeneratorSeed).GetHashCode();
                                                GameObject doorPrefab = gridPrefabs.rollDoor(doorCoordSeed, level);
                                                spawnDoorAtCoordinate(doorPrefab, level, worldX, worldY, j);
                                            }
                                            else { instantiatedRoom.GetComponent<RoomGenerationData>().disableConnection(j); }
                                            break;
                                        case 3:
                                            if (gridArrayList[level][adjacentGridObjectCoordinates.x, adjacentGridObjectCoordinates.y].possibleRightConnections.Count > 0)
                                            {
                                                //Spawn a door at this offset and keep this connection enabled
                                                int doorCoordSeed = (j + currentGridObject.generationCoordinate.GetHashCode() + level + mapNumberGeneratorSeed).GetHashCode();
                                                GameObject doorPrefab = gridPrefabs.rollDoor(doorCoordSeed, level);
                                                spawnDoorAtCoordinate(doorPrefab, level, worldX, worldY, j);
                                            }
                                            else { instantiatedRoom.GetComponent<RoomGenerationData>().disableConnection(j); }
                                            break;
                                    }
                                }
                                else { instantiatedRoom.GetComponent<RoomGenerationData>().disableConnection(j); }
                            }
                            else
                            {
                                instantiatedRoom.GetComponent<RoomGenerationData>().disableConnection(j);
                            }
                        }

                        //Fill out the room generation data for use in other systems
                        RoomGenerationData generatedRoomData = instantiatedRoom.GetComponent<RoomGenerationData>();
                        generatedRoomData.roomCoordinateInLevelGrid = currentGridObject.generationCoordinate;
                        generatedRoomData.roomLevelInFacility = level;
                        generatedRoomData.roomSeed = roomCoordinateSeed;
                        generatedRoomData.roomPrefabReference = roomPrefab;
                        currentGridObject.roomGenerationDataReference = generatedRoomData;

                        //Make sure to add to the correct level
                        generatedRooms[level].Add(instantiatedRoom);
                    }
                    else
                    {
                        //Roll a normal room
                        roomPrefab = gridPrefabs.rollRoom(roomCoordinateSeed, level, currentGridObject.roomType);

                        //Add the room to the correct level of the world
                        GameObject instantiatedRoom = Instantiate(roomPrefab, new Vector3(worldX, levelWorldAnchors[level].transform.position.y, worldY), Quaternion.Euler(0, 0, 0), levelWorldAnchors[level].transform);

                        //Rotate the room based on defined orientation
                        GameObject roomCenterPivot = instantiatedRoom.GetComponent<RoomGenerationData>().roomCenter;
                        roomCenterPivot.transform.localRotation = Quaternion.Euler(0, currentGridObject.yRotation, 0);

                        //Loop through gridObject neighbors to check which connections need doors
                        for (int j = 0; j < offsets.Length; j++)
                        {
                            Vector2Int adjacentGridObjectCoordinates = new Vector2Int(currentGridObject.generationCoordinate.x + offsets[j].x, currentGridObject.generationCoordinate.y + offsets[j].y);

                            if (isGridObjectWithinBounds(level, adjacentGridObjectCoordinates))
                            {
                                if (gridArrayList[level][adjacentGridObjectCoordinates.x, adjacentGridObjectCoordinates.y].roomType != GridObjectInformation.roomLayout.zeroConnection)
                                {
                                    switch (j)
                                    {
                                        case 0:
                                            if (gridArrayList[level][adjacentGridObjectCoordinates.x, adjacentGridObjectCoordinates.y].possibleDownConnections.Count > 0)
                                            {
                                                //Spawn a door if a connection is found leading into the current gridObject in this direction
                                                int doorCoordSeed = (j + currentGridObject.generationCoordinate.GetHashCode() + level + mapNumberGeneratorSeed).GetHashCode();
                                                GameObject doorPrefab = gridPrefabs.rollDoor(doorCoordSeed, level);
                                                spawnDoorAtCoordinate(doorPrefab, level, worldX, worldY, j);
                                            }
                                            break;
                                        case 1:
                                            if (gridArrayList[level][adjacentGridObjectCoordinates.x, adjacentGridObjectCoordinates.y].possibleLeftConnections.Count > 0)
                                            {
                                                //Spawn a door if a connection is found leading into the current gridObject in this direction
                                                int doorCoordSeed = (j + currentGridObject.generationCoordinate.GetHashCode() + level + mapNumberGeneratorSeed).GetHashCode();
                                                GameObject doorPrefab = gridPrefabs.rollDoor(doorCoordSeed, level);
                                                spawnDoorAtCoordinate(doorPrefab, level, worldX, worldY, j);
                                            }
                                            break;
                                        case 2:
                                            if (gridArrayList[level][adjacentGridObjectCoordinates.x, adjacentGridObjectCoordinates.y].possibleUpConnections.Count > 0)
                                            {
                                                //Spawn a door if a connection is found leading into the current gridObject in this direction
                                                int doorCoordSeed = (j + currentGridObject.generationCoordinate.GetHashCode() + level + mapNumberGeneratorSeed).GetHashCode();
                                                GameObject doorPrefab = gridPrefabs.rollDoor(doorCoordSeed, level);
                                                spawnDoorAtCoordinate(doorPrefab, level, worldX, worldY, j);
                                            }
                                            break;
                                        case 3:
                                            if (gridArrayList[level][adjacentGridObjectCoordinates.x, adjacentGridObjectCoordinates.y].possibleRightConnections.Count > 0)
                                            {
                                                //Spawn a door if a connection is found leading into the current gridObject in this direction
                                                int doorCoordSeed = (j + currentGridObject.generationCoordinate.GetHashCode() + level + mapNumberGeneratorSeed).GetHashCode();
                                                GameObject doorPrefab = gridPrefabs.rollDoor(doorCoordSeed, level);
                                                spawnDoorAtCoordinate(doorPrefab, level, worldX, worldY, j);
                                            }
                                            break;
                                    }
                                }
                            }
                        }

                        //Fill out the room generation data for use in other systems
                        RoomGenerationData generatedRoomData = instantiatedRoom.GetComponent<RoomGenerationData>();
                        generatedRoomData.roomCoordinateInLevelGrid = currentGridObject.generationCoordinate;
                        generatedRoomData.roomLevelInFacility = level;
                        generatedRoomData.roomSeed = roomCoordinateSeed;
                        generatedRoomData.roomPrefabReference = roomPrefab;
                        currentGridObject.roomGenerationDataReference = generatedRoomData;

                        //Make sure to add to the correct level
                        generatedRooms[level].Add(instantiatedRoom);
                    }

                    //Remove currentGridObject from currentLevelGridObjects to eventually finish spawning all room prefabs
                    currentLevelGridObjects.Remove(currentGridObject);
                }
            }

            yield return null;
        }

        //Door system helper method

        //Spawns a door at the specified world coordinate with the offset direction being from 0 to 3 { 0: Up, 1: Right, 2: Down, 3: Left }
        public void spawnDoorAtCoordinate(GameObject doorPrefab, int level, int worldX, int worldY, int direction)
        {
            Vector2Int doorCoordinate;
            int yRotation;

            switch (direction)
            {
                case 0:
                    doorCoordinate = new Vector2Int(worldX + 15, worldY + 30);
                    yRotation = 0;
                    break;
                case 1:
                    doorCoordinate = new Vector2Int(worldX + 30, worldY + 15);
                    yRotation = 90;
                    break;
                case 2:
                    doorCoordinate = new Vector2Int(worldX + 15, worldY);
                    yRotation = 0;
                    break;
                case 3:
                    doorCoordinate = new Vector2Int(worldX, worldY + 15);
                    yRotation = 90;
                    break;
                default:
                    Debug.LogError("The specified door spawn direction is not between 0 and 3 for directional offset");
                    return;
            }

            //If the door coordinate doesn't exist yet, spawn a door
            if (!doorCoordinates[level].Contains(doorCoordinate))
            {
                GameObject instantiatedDoor = Instantiate(doorPrefab, new Vector3(doorCoordinate.x, doorLevelWorldAnchors[level].transform.position.y, doorCoordinate.y), Quaternion.Euler(0, yRotation, 0), doorLevelWorldAnchors[level].transform);
                generatedDoors[level].Add(instantiatedDoor);
                doorCoordinates[level].Add(doorCoordinate);
            }
        }
    }
}