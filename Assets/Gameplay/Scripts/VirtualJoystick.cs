using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public class VirtualJoystick : MonoBehaviour, IDragHandler, IPointerUpHandler, IPointerDownHandler
{
    public RectTransform joystickBackground; // Background Image
    public RectTransform joystickHandle;    // Handle Image
    public float joystickRadius = 35f;      // Max movement range

    private Vector2 inputDirection = Vector2.zero;
    private Vector2 joystickStartPosition; // Store initial position of the joystick

    public Vector2 GetDirection() => inputDirection; // Get joystick movement direction

    void Start()
    {
        joystickStartPosition = joystickHandle.anchoredPosition; // Store default handle position
    }

    public void OnDrag(PointerEventData eventData)
    {
        Vector2 position;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(joystickBackground, eventData.position, eventData.pressEventCamera, out position);

        inputDirection = Vector2.ClampMagnitude(position / joystickRadius, 1.0f);
        joystickHandle.anchoredPosition = inputDirection * joystickRadius;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        OnDrag(eventData); // Start movement
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        inputDirection = Vector2.zero;
        joystickHandle.anchoredPosition = joystickStartPosition; // Reset position correctly
    }
}





