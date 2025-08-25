using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace ProceduralGeneration
{
    public class RoomGenerationData : MonoBehaviour
    {
        //Room center must be assigned before generation
        [Header("Must be assigned before runtime")]
        public GameObject roomCenter;

        [Header("Room Data")]
        public Vector2Int roomCoordinateInLevelGrid;
        public int roomLevelInFacility;
        public int roomSeed;
        public GameObject roomPrefabReference;

        [Header("Room Data for required rooms")]
        public List<GameObject> connections = new List<GameObject>();
        public event EventHandler<int> onConnectionDisabled;

        //Rotates connection references of this gridObject by 90 degree increments to the right
        public void rotateConnectionsRight(int shiftAmount)
        {
            for (int i = 0; i < shiftAmount; i++)
            {
                GameObject lastConnection = connections[connections.Count - 1];
                connections.Insert(0, lastConnection);
                connections.RemoveAt(connections.Count - 1);
            }
        }

        public void disableConnection(int direction)
        {
            connections[direction].SetActive(false);
            onConnectionDisabled?.Invoke(this, direction);
        }
    }
}