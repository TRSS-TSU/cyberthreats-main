using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
using TMPro;

public class ComputerInteraction : MonoBehaviour, IInteractable
{
    public Canvas sceneCanvas;
    public Dictionary<Button, GameObject> buttonObjectMap = new Dictionary<Button, GameObject>(); // Change to GameObject
    public Button button1;
    public GameObject object1; // Change Image to GameObject

    public TextMeshProUGUI logText; //Message log of a Device


    private void Start()
    {
        if (sceneCanvas != null)
        {
            sceneCanvas.gameObject.SetActive(false);
        }

        // Initialize dictionary manually
        buttonObjectMap.Add(button1, object1);

        // Make sure all objects are initially disabled
        foreach (var obj in buttonObjectMap.Values)
        {
            obj.SetActive(false);
        }

        // Add event listeners for buttons
        button1.onClick.AddListener(() => ShowObject(button1));
    }

    public void CloseCanvas()
    {
        sceneCanvas.gameObject.SetActive(false);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            InteractButton playerButton = other.GetComponentInChildren<InteractButton>();
            if (playerButton != null)
            {
                playerButton.SetInteractable(true, this);
            }
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            InteractButton playerButton = other.GetComponentInChildren<InteractButton>();
            if (playerButton != null)
            {
                playerButton.SetInteractable(false, null);
            }
        }
    }

    public void HandleInteraction(GameObject playerObject)
    {
        if (sceneCanvas != null)
        {
            sceneCanvas.gameObject.SetActive(true);
        }

        if (TryGetComponent(out DeviceBase device))
        {

            if (logText != null)
            {
                string output = $"Recent Activity:\n";
                foreach (var entry in device.GetInteractionLog())
                {
                    output += $"{entry.playerName} - {entry.cardName}\n";
                }
                logText.text = output;
            }
        }
    }


    public void ShowObject(Button button)
    {
        if (buttonObjectMap.TryGetValue(button, out GameObject targetObject))
        {
            // Disable all other objects
            foreach (var obj in buttonObjectMap.Values)
            {
                obj.SetActive(false);
            }

            // Enable the selected object
            targetObject.SetActive(true);
        }
    }



}

