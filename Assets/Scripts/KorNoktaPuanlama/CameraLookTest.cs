
using UnityEngine;
using UnityEngine.InputSystem;

public class CameraLookTest : MonoBehaviour
{
    public float sensitivity = 2f;

    private float rotationX;
    private float rotationY;

    void Update()
    {
        if (Mouse.current == null)
            return;

        // Sað fare tuþuna basýlý tutulduðunda kamerayý döndür
        if (Mouse.current.rightButton.isPressed)
        {
            Vector2 mouseDelta = Mouse.current.delta.ReadValue();

            rotationY += mouseDelta.x * sensitivity * 0.1f;
            rotationX -= mouseDelta.y * sensitivity * 0.1f;

            rotationX = Mathf.Clamp(rotationX, -60f, 60f);

            transform.localRotation =
                Quaternion.Euler(rotationX, rotationY, 0f);
        }
    }
}


