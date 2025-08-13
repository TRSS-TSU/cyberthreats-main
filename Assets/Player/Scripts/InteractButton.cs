using UnityEngine;
using UnityEngine.UI;

public class InteractButton : MonoBehaviour
{
    public Button interactButton;
    public IInteractable currentInteraction { get; private set; }
    // Change to interface type IInteractable
    public Image buttonImage; // Reference to change color

    private SuspicionTracker tracker;

    [SerializeField] private Color activeColor = Color.white; // Bright when clickable
    [SerializeField] private Color inactiveColor = new Color(1f, 1f, 1f, 0.5f); // Dull when inactive

    private void Awake()
    {
        if (interactButton == null)
        {
            interactButton = GetComponent<Button>();
        }

        if (buttonImage == null)
        {
            buttonImage = GetComponent<Image>();
        }

        tracker = GetComponentInParent<SuspicionTracker>();
        interactButton.onClick.AddListener(() =>
        {
            GetComponentInParent<CharacterControllerV1>()?.HandleInteractionFromButton();
        });

        SetInteractable(false, null); // Start inactive
    }

    // Now, SetInteractable accepts any IInteractable object
    public void SetInteractable(bool state, IInteractable interaction)
    {
        if (tracker != null && tracker.isEliminated)
        {
            // Player eliminated � force dim and disable
            interactButton.interactable = false;
            buttonImage.color = inactiveColor;
            currentInteraction = null;
            return;
        }

        currentInteraction = interaction;
        interactButton.interactable = state; // Enable or disable button click
        buttonImage.color = state ? activeColor : inactiveColor; // Change appearance

    }

    public void ForceDisable()
    {
        interactButton.interactable = false;
        buttonImage.color = inactiveColor;
        currentInteraction = null;
    }



}







