using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace ProceduralGeneration
{
    [CreateAssetMenu(fileName = "GridObject")]
    public class GridObject : ScriptableObject
    {
        [Header("Rotation and Layout")]
        //Y rotation is based off of the amount of 90 degree turns going in a up, right, down, left fashion or clockwise fashion
        public int yRotation;
        public GridObjectInformation.roomLayout roomType = new GridObjectInformation.roomLayout();
        public int roomConnections;
        [Header("Possible Connections")]
        //Possible rooms that can be to the x direction of this room
        public List<GridObject> possibleUpConnections = new List<GridObject>();
        public List<GridObject> possibleRightConnections = new List<GridObject>();
        public List<GridObject> possibleDownConnections = new List<GridObject>();
        public List<GridObject> possibleLeftConnections = new List<GridObject>();

        [Header("Filled Out During Runtime")]
        public Vector2Int generationCoordinate;
        public RoomGenerationData roomGenerationDataReference;
    }

    public static class GridObjectInformation
    {
        public enum roomLayout { zeroConnection, oneConnection, twoConnectionStraight, twoConnection, threeConnection, fourConnection }
    }
}