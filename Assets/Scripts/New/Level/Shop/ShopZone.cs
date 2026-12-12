using UnityEngine;
using UnityEngine.InputSystem;

public class ShopZone : MonoBehaviour
{
    public GameObject shopUI;
    private bool playerInside = false;
    private bool shopOpen = false;
    private InputAction gamepadInteract;

    private void OnEnable()
    {
        if (gamepadInteract == null)
        {
            // Kółko (PlayStation), B (Xbox).
            gamepadInteract = new InputAction("ShopInteract", InputActionType.Button,
                "<Gamepad>/buttonEast");
        }

        gamepadInteract.Enable();
    }

    private void OnDisable()
    {
        gamepadInteract?.Disable();
    }

    private void OnDestroy()
    {
        gamepadInteract?.Dispose();
    }

    void Update()
    {
        // jeśli gracz w strefie LUB sklep jest otwarty
        if ((playerInside || shopOpen)
            && (Input.GetButtonDown("Interact") || gamepadInteract.WasPressedThisFrame()))
        {
            ToggleShop();
        }
    }

    void ToggleShop()
    {
        shopOpen = !shopOpen;
        shopUI.SetActive(shopOpen);
        Time.timeScale = shopOpen ? 0f : 1f;

        // Blokada pauzy pod ESC
        GameState.UIBlocking = shopOpen;

        // kursor
        Cursor.lockState = shopOpen ? CursorLockMode.None : CursorLockMode.Locked;
        Cursor.visible = shopOpen;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player")) playerInside = true;
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.CompareTag("Player")) playerInside = false;
    }
}
