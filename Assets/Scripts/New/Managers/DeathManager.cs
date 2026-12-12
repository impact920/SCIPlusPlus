using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class DeathManager : MonoBehaviour
{
    public GameObject deathMenuUI;
    public GameObject firstSelectedButton;
    private PlayerHealth playerHealth;

    void Start()
    {
        playerHealth = FindObjectOfType<PlayerHealth>();
        deathMenuUI.SetActive(false);
    }

    public void ShowDeathMenu()
    {
        deathMenuUI.SetActive(true);
        Time.timeScale = 0f;

        if (EventSystem.current != null)
        {
            GameObject buttonToSelect = firstSelectedButton;

            // Gdy pole jest puste lub przycisk niedostępny, znajdź pierwszy dostępny.
            Button preferred = buttonToSelect != null ? buttonToSelect.GetComponent<Button>() : null;
            if (preferred == null || !preferred.IsActive() || !preferred.IsInteractable())
            {
                buttonToSelect = null;
                foreach (Button button in deathMenuUI.GetComponentsInChildren<Button>())
                {
                    if (button.IsActive() && button.IsInteractable())
                    {
                        buttonToSelect = button.gameObject;
                        break;
                    }
                }
            }

            EventSystem.current.SetSelectedGameObject(null);
            EventSystem.current.SetSelectedGameObject(buttonToSelect);
        }
    }

    public void RespawnPlayer()
    {
        Time.timeScale = 1f;

        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(null);

        deathMenuUI.SetActive(false);

        if (playerHealth != null)
            playerHealth.Revive(); // to już samo przenosi gracza do checkpointa
    }

    public void RestartLevel()
    {
        Time.timeScale = 1f;
        LoadingScreen.LoadScene(SceneManager.GetActiveScene().name);
    }

    public void GoToMainMenu()
    {
        Time.timeScale = 1f;
        LoadingScreen.LoadScene("Main_Menu");
    }
}
