using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class ShowTextOnEnter : MonoBehaviour
{
    public GameObject textObject;
    public float fadeDuration = 1f;

    [Header("Minimalny czas w strefie przed pokazaniem tekstu")]
    [Min(0f)] public float minTimeInZone = 0.3f;

    [Header("Czas wyświetlania (0 = dopóki gracz stoi)")]
    public float displayTime = 0f;

    [Header("Opcjonalny limit")]
    public int maxDisplays = 0;

    [Header("Zapis (opcjonalny)")]
    public string triggerID;

    private int currentDisplays = 0;
    private CanvasGroup canvasGroup;
    private readonly HashSet<Collider2D> playerColliders = new HashSet<Collider2D>();
    private bool waitingToShow;
    private float enteredAt;

    // Wspólny stan dla wszystkich triggerów z tym skryptem.
    // activeText zarządza przejściem, visibleText to aktualnie widoczny tekst.
    private static ShowTextOnEnter activeText;
    private static ShowTextOnEnter visibleText;

    void Start()
    {
        if (textObject == null)
        {
            Debug.LogWarning("TextObject nie jest przypisany!");
            return;
        }

        textObject.SetActive(true);
        canvasGroup = textObject.GetComponent<CanvasGroup>();
        if (canvasGroup == null)
            canvasGroup = textObject.AddComponent<CanvasGroup>();

        canvasGroup.alpha = 0f;

        if (!string.IsNullOrEmpty(triggerID))
            currentDisplays = PlayerPrefs.GetInt(triggerID, 0);
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (!collision.CompareTag("Player")) return;
        if (canvasGroup == null || textObject == null) return;
        if (!playerColliders.Add(collision) || playerColliders.Count > 1) return;
        if (maxDisplays > 0 && currentDisplays >= maxDisplays) return;

        enteredAt = Time.time;
        waitingToShow = true;
    }

    private void Update()
    {
        if (!waitingToShow || playerColliders.Count == 0) return;
        if (Time.time - enteredAt < minTimeInZone) return;

        waitingToShow = false;
        BeginDisplay();
    }

    private void BeginDisplay()
    {
        if (canvasGroup == null || textObject == null) return;
        if (maxDisplays > 0 && currentDisplays >= maxDisplays) return;

        // Dopiero po wymaganym czasie zużyj limit i zastąp poprzedni tekst.
        currentDisplays++;
        if (!string.IsNullOrEmpty(triggerID))
        {
            PlayerPrefs.SetInt(triggerID, currentDisplays);
            PlayerPrefs.Save();
        }

        // Przerwij także oczekujący tekst i jego licznik automatycznego ukrycia.
        if (activeText != null)
            activeText.StopAllCoroutines();

        StopAllCoroutines();
        activeText = this;
        StartCoroutine(ShowExclusive());
    }

    private void OnTriggerExit2D(Collider2D collision)
    {
        if (!playerColliders.Remove(collision)) return;
        if (playerColliders.Count > 0) return;

        waitingToShow = false;
        if (canvasGroup == null || textObject == null) return;
        if (displayTime > 0f) return;

        // Wyjście ze starego triggera nie może ukryć nowszego tekstu.
        if (activeText != this) return;

        StopAllCoroutines();
        StartCoroutine(HideVisibleText());
    }

    private IEnumerator ShowExclusive()
    {
        ShowTextOnEnter previousText = visibleText;

        if (previousText != null && previousText != this)
        {
            yield return FadeTo(previousText.canvasGroup, 0f, previousText.fadeDuration);
            if (visibleText == previousText)
                visibleText = null;
        }

        if (activeText != this || canvasGroup == null || textObject == null)
            yield break;

        textObject.SetActive(true);
        visibleText = this;
        yield return FadeTo(canvasGroup, 1f, fadeDuration);

        if (displayTime > 0f)
        {
            // Czas czytania liczymy od pełnego pojawienia się nowego tekstu.
            yield return new WaitForSeconds(displayTime);
            yield return HideVisibleText();
        }
    }

    private IEnumerator HideVisibleText()
    {
        ShowTextOnEnter textToHide = visibleText;
        if (textToHide != null)
        {
            yield return FadeTo(textToHide.canvasGroup, 0f, textToHide.fadeDuration);
            if (visibleText == textToHide)
                visibleText = null;
        }

        if (activeText == this)
            activeText = null;
    }

    private static IEnumerator FadeTo(CanvasGroup group, float targetAlpha, float duration)
    {
        if (group == null) yield break;

        if (duration <= 0f)
        {
            group.alpha = targetAlpha;
            yield break;
        }

        // Zaczynamy od bieżącej przezroczystości, także po przerwaniu animacji.
        float startAlpha = group.alpha;
        float time = 0f;
        while (time < duration)
        {
            if (group == null) yield break;

            time += Time.deltaTime;
            group.alpha = Mathf.Lerp(startAlpha, targetAlpha, time / duration);
            yield return null;
        }

        if (group != null)
            group.alpha = targetAlpha;
    }

    private void OnDisable()
    {
        StopAllCoroutines();
        waitingToShow = false;
        playerColliders.Clear();

        // Wyłączenie obiektu zarządzającego przejściem nie zostawia starego tekstu.
        if (activeText == this)
        {
            if (visibleText != null && visibleText.canvasGroup != null)
                visibleText.canvasGroup.alpha = 0f;

            visibleText = null;
            activeText = null;
        }

        if (visibleText == this)
            visibleText = null;

        if (canvasGroup != null)
            canvasGroup.alpha = 0f;
    }
}
