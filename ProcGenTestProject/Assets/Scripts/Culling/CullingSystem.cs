using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CullingSystem : MonoBehaviour
{
    //References
    public GameObject player;
    public List<ObjectCuller> objectsToCull = new List<ObjectCuller>();
    public List<ObjectCuller> nearByObjects = new List<ObjectCuller>();

    //Data
    public int simulationDistance;

    //Logic
    public bool isCullingSystemActive = false;

    public void setSimulationDistanceValue(int value)
    {
        switch (value)
        {
            case 0:
                simulationDistance = 60;
                break;
            case 1:
                simulationDistance = 120;
                break;
            case 2:
                simulationDistance = 200;
                break;
            case 3:
                simulationDistance = 350;
                break;
            case 4:
                simulationDistance = 1000000;
                break;
            default:
                simulationDistance = 60;
                break;
        }
    }

    private void Update()
    {
        if (!isCullingSystemActive) { return; }

        foreach (ObjectCuller objectReference in objectsToCull)
        {
            float distanceDifference = Vector3.Distance(objectReference.transform.position, player.transform.position);

            if (distanceDifference <= simulationDistance)
            {
                if (!nearByObjects.Contains(objectReference)) { nearByObjects.Add(objectReference); }
                objectReference.toggleGameObjectCulling(false);
                objectReference.toggleMeshRendererCulling(false);
                objectReference.toggleColliderCulling(false);
            }
            else if (distanceDifference > simulationDistance)
            {
                if (nearByObjects.Contains(objectReference)) { nearByObjects.Remove(objectReference); }
                objectReference.toggleGameObjectCulling(true);
                objectReference.toggleMeshRendererCulling(true);
                objectReference.toggleColliderCulling(true);
            }
        }
    }
}