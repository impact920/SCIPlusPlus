using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using System.Collections;

public class MainMenu : MonoBehaviour
{
    [Header("Gamepad UI")]
    public GameObject firstSelectedButton;

    private void OnEnable()
    {
        StartCoroutine(SelectFirstButton());
    }

    private void OnDisable()
    {
        StopAllCoroutines();
    }

    private IEnumerator SelectFirstButton()
    {
        // Poczekaj na uruchomienie UI i EventSystem.
        yield return null;

        if (EventSystem.current == null || firstSelectedButton == null)
            yield break;

        Button button = firstSelectedButton.GetComponent<Button>();
        if (button == null || !button.IsActive() || !button.IsInteractable())
            yield break;

        EventSystem.current.SetSelectedGameObject(null);
        EventSystem.current.SetSelectedGameObject(firstSelectedButton);
    }

    public void PlayGame()
    {
        string sceneToLoad = "Level"; // domyślna scena

        if (PlayerPrefs.HasKey("CheckpointScene"))
        {
            sceneToLoad = PlayerPrefs.GetString("CheckpointScene");
        }

        LoadingScreen.LoadScene(sceneToLoad);
    }

    public void QuitGame()
    {
        Application.Quit();
    }
}
