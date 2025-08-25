using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ObjectCuller : MonoBehaviour
{
    //Objects to cull
    public List<GameObject> gameObjects = new List<GameObject>();
    public List<MeshRenderer> meshRenderers = new List<MeshRenderer>();
    public List<Collider> colliders = new List<Collider>();

    private void Start()
    {
        toggleAllCulling(true);
        FindObjectOfType<CullingSystem>().objectsToCull.Add(this);
    }

    public void toggleAllCulling(bool boolean)
    {
        toggleGameObjectCulling(boolean);
        toggleMeshRendererCulling(boolean);
        toggleColliderCulling(boolean);
    }

    public void toggleGameObjectCulling(bool boolean)
    {
        if (boolean)
        {
            for (int i = 0; i < gameObjects.Count; i++)
            {
                gameObjects[i].SetActive(false);
            }
        }
        else
        {
            for (int i = 0; i < gameObjects.Count; i++)
            {
                gameObjects[i].SetActive(true);
            }
        }
    }

    public void toggleMeshRendererCulling(bool boolean)
    {
        if (boolean)
        {
            for (int i = 0; i < meshRenderers.Count; i++)
            {
                meshRenderers[i].enabled = false;
            }
        }
        else
        {
            for (int i = 0; i < meshRenderers.Count; i++)
            {
                meshRenderers[i].enabled = true;
            }
        }
    }

    public void toggleColliderCulling(bool boolean)
    {
        if (boolean)
        {
            for (int i = 0; i < colliders.Count; i++)
            {
                colliders[i].enabled = false;
            }
        }
        else
        {
            for (int i = 0; i < colliders.Count; i++)
            {
                colliders[i].enabled = true;
            }
        }
    }
}