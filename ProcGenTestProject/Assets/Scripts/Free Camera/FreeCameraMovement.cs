using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class FreeCameraMovement : MonoBehaviour
{
    //UI
    private GameObject pausePanel;

    //Transform
    [SerializeField]
    private Transform cameraTransform;
    private float mouseLookY = 0;
    private float mouseLookX = 0;
    private bool pausedMovement = false;

    private void Start()
    {
        Cursor.lockState = CursorLockMode.Locked;
        pausePanel = FindObjectOfType<PausePanel>().pauseObject;
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            pausedMovement = !pausedMovement;
            pausePanel.SetActive(pausedMovement);
            if (pausedMovement) { Cursor.lockState = CursorLockMode.None; } else { Cursor.lockState = CursorLockMode.Locked; }
        }

        if (pausedMovement) { return; }

        float xMovement = Input.GetAxis("Vertical");
        float yMovement = Input.GetAxis("Horizontal");
        float verticalMovement = 0;
        float mouseX = Input.GetAxis("Mouse X");
        float mouseY = Input.GetAxis("Mouse Y");

        if (Input.GetKey(KeyCode.E))
        {
            verticalMovement = 1;
        }
        else if (Input.GetKey(KeyCode.Q))
        {
            verticalMovement = -1;
        }

        mouseLookY -= mouseY;
        mouseLookX += mouseX;
        cameraTransform.localRotation = Quaternion.Euler(mouseLookY, mouseLookX, 0f);

        if (Input.GetKey(KeyCode.LeftShift))
        {
            cameraTransform.Translate(new Vector3(yMovement * Time.deltaTime * 20, verticalMovement * Time.deltaTime * 20, xMovement * Time.deltaTime * 20));
        }
        else
        {
            cameraTransform.Translate(new Vector3(yMovement * Time.deltaTime * 8, verticalMovement * Time.deltaTime * 8, xMovement * Time.deltaTime * 8));
        }
    }

    private void OnDestroy()
    {
        Cursor.lockState = CursorLockMode.None;
    }
}
