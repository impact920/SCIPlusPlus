using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;

public class PauseManager : MonoBehaviour
{
    public GameObject pauseMenu;
    public GameObject firstSelectedButton;

    bool isPaused = false;
    private InputAction gamepadPause;
    private InputAction gamepadCancel;

    private void OnEnable()
    {
        if (gamepadPause == null)
        {
            // Options (PlayStation), Menu (Xbox), Plus (Switch).
            gamepadPause = new InputAction("Pause", InputActionType.Button,
                "<Gamepad>/start");
        }

        if (gamepadCancel == null)
        {
            // Kółko (PlayStation), B (Xbox).
            gamepadCancel = new InputAction("CancelPause", InputActionType.Button,
                "<Gamepad>/buttonEast");
        }

        gamepadPause.Enable();
        gamepadCancel.Enable();
    }

    private void OnDisable()
    {
        gamepadPause?.Disable();
        gamepadCancel?.Disable();
    }

    private void OnDestroy()
    {
        gamepadPause?.Dispose();
        gamepadCancel?.Dispose();
    }

    void Update()
    {
        // Jeśli jakieś UI blokuje grę (np. sklep), nie reaguj na pauzę.
        if (GameState.UIBlocking)
            return;

        // Kółko zamyka otwartą pauzę; nie otwiera jej podczas gry.
        if (isPaused && gamepadCancel.WasPressedThisFrame())
        {
            ResumeGame();
            return;
        }

        if (Input.GetButtonDown("Pause") || gamepadPause.WasPressedThisFrame())
        {
            if (isPaused) ResumeGame();
            else PauseGame();
        }
    }

    public void PauseGame()
    {
        pauseMenu.SetActive(true);
        Time.timeScale = 0f;
        isPaused = true;

        // Pokaż kursor.
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        // Zaznacz Continue przy każdym otwarciu pauzy.
        if (EventSystem.current != null && firstSelectedButton != null)
        {
            EventSystem.current.SetSelectedGameObject(null);
            EventSystem.current.SetSelectedGameObject(firstSelectedButton);
        }
    }

    public void ResumeGame()
    {
        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(null);

        pauseMenu.SetActive(false);
        Time.timeScale = 1f;
        isPaused = false;

        // Schowaj kursor.
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    public void GoToMainMenu()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene("Main_Menu");
    }
}
