using UnityEngine;
using UnityEngine.InputSystem;

public class BasicFPSController : MonoBehaviour
{
    [Header("Hareket Ayarlarý")]
    [SerializeField] private float moveSpeed = 5f;
    [SerializeField] private float mouseSensitivity = 0.1f;

    private float xRotation = 0f;

    private void Start()
    {
        // Fare imlecini ekranýn ortasýna kilitler ve gizler
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    private void Update()
    {
        HandleLook();
        HandleMovement();
    }

    private void HandleLook()
    {
        if (Mouse.current == null) return;

        // Fare hareket verisini al (New Input System)
        Vector2 mouseDelta = Mouse.current.delta.ReadValue() * mouseSensitivity;

        // Yukarý / Aþaðý bakýþ (X ekseni etrafýnda dönme - kýsýtlanmýþ)
        xRotation -= mouseDelta.y;
        xRotation = Mathf.Clamp(xRotation, -90f, 90f); // Kafanýn geriye takla atmasýný önler

        // Kameranýn dönüþünü uygula
        transform.localRotation = Quaternion.Euler(xRotation, transform.localRotation.eulerAngles.y + mouseDelta.x, 0f);
    }

    private void HandleMovement()
    {
        if (Keyboard.current == null) return;

        // WASD tuþ girdilerini al
        float moveX = 0f;
        float moveZ = 0f;

        if (Keyboard.current.wKey.isPressed) moveZ += 1f;
        if (Keyboard.current.sKey.isPressed) moveZ -= 1f;
        if (Keyboard.current.dKey.isPressed) moveX += 1f;
        if (Keyboard.current.aKey.isPressed) moveX -= 1f;

        // Hareket yönünü kameranýn baktýðý açýya göre hesapla
        Vector3 moveDir = transform.right * moveX + transform.forward * moveZ;
        moveDir.y = 0f; // Düz yürüme (uçmayý önler)

        // Pozisyonu güncelle
        transform.position += moveDir.normalized * moveSpeed * Time.deltaTime;
    }
}