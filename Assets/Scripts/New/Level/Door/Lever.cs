using UnityEngine;
using UnityEngine.InputSystem;

public class Lever : MonoBehaviour
{
    [Header("Setup")]
    [SerializeField] private string leverID;
    [SerializeField] private Animator animator;

    // Wiele drzwi.
    [SerializeField] private Door[] doors;

    private bool playerInRange = false;
    private bool used = false;

    private string saveKey;
    private InputAction gamepadInteract;

    private void Awake()
    {
        saveKey = "LEVER_" + leverID;

        if (animator == null)
            animator = GetComponent<Animator>();

        used = PlayerPrefs.GetInt(saveKey, 0) == 1;

        // Jeśli już użyta, ustaw animację dźwigni.
        if (used)
        {
            animator.SetBool("Used", true);
        }
    }

    private void OnEnable()
    {
        if (gamepadInteract == null)
        {
            // Kółko (PlayStation), B (Xbox).
            gamepadInteract = new InputAction("LeverInteract", InputActionType.Button,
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

    private void Update()
    {
        if (playerInRange && !used)
        {
            if (Input.GetButtonDown("Interact") || gamepadInteract.WasPressedThisFrame())
            {
                ActivateLever();
            }
        }
    }

    private void ActivateLever()
    {
        used = true;

        PlayerPrefs.SetInt(saveKey, 1);
        PlayerPrefs.Save();

        animator.SetTrigger("Pull");
    }

    // Animation Event
    public void OnLeverPulled()
    {
        // Otwieranie wszystkich drzwi.
        foreach (Door door in doors)
        {
            if (door != null)
            {
                door.OpenDoor();
            }
        }

        // Ustawienie stanu użycia.
        animator.SetBool("Used", true);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
            playerInRange = true;
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
            playerInRange = false;
    }
}
