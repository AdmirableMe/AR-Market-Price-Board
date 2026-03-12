using UnityEngine;
using Vuforia;
using System.Collections;

public class ShowCanvasOnDetect : MonoBehaviour
{
    [Header("UI References")]
    public Canvas uiCanvas;
    public GameObject closeButton;

    [Header("Settings")]
    public float fadeDuration = 0.5f;

    private CanvasGroup canvasGroup;
    private bool isManuallyClosed = false;
    
    // We need to remember the previous status to detect "Fresh" detections
    private Status previousStatus = Status.NO_POSE; 

    void Awake()
    {
        canvasGroup = uiCanvas.GetComponent<CanvasGroup>();
        if (canvasGroup == null)
            canvasGroup = uiCanvas.gameObject.AddComponent<CanvasGroup>();

        uiCanvas.enabled = false;
        canvasGroup.alpha = 0;
    }

    void OnEnable()
    {
        var observer = GetComponent<ObserverBehaviour>();
        if (observer) observer.OnTargetStatusChanged += OnTargetStatusChanged;
    }

    void OnDisable()
    {
        var observer = GetComponent<ObserverBehaviour>();
        if (observer) observer.OnTargetStatusChanged -= OnTargetStatusChanged;
    }

    void OnTargetStatusChanged(ObserverBehaviour behaviour, TargetStatus targetStatus)
    {
        Status newStatus = targetStatus.Status;

        // Check if the target is currently being seen
        bool isTrackedNow = (newStatus == Status.TRACKED || newStatus == Status.EXTENDED_TRACKED);
        
        // Check if the target was previously NOT seen (meaning this is a fresh detection)
        bool wasNotTrackedBefore = (previousStatus != Status.TRACKED && previousStatus != Status.EXTENDED_TRACKED);

        if (isTrackedNow)
        {
            if (wasNotTrackedBefore)
            {
                // CASE 1: FRESH DETECTION
                // We just found the image. We MUST show the UI.
                // We force-reset the manual close flag because this is a new interaction.
                isManuallyClosed = false;
                FadeInUI();
            }
            else
            {
                // CASE 2: SUSTAINED TRACKING
                // We are still looking at the image (or switched to Extended).
                // Only show UI if the user hasn't manually closed it during this session.
                if (!isManuallyClosed)
                {
                    FadeInUI();
                }
            }
        }

        // Update our history for the next frame
        previousStatus = newStatus;
    }

    public void FadeInUI()
    {
        // Don't fade in if already visible or fading in
        if (uiCanvas.enabled && canvasGroup.alpha > 0.9f) return;

        uiCanvas.enabled = true;
        if (closeButton != null) closeButton.SetActive(true);

        StopAllCoroutines();
        StartCoroutine(FadeCanvas(1));
    }

    public void CloseCanvas()
    {
        // User clicked close. We remember this choice.
        isManuallyClosed = true;

        StopAllCoroutines();
        StartCoroutine(FadeCanvas(0));
    }

    IEnumerator FadeCanvas(float targetAlpha)
    {
        float startAlpha = canvasGroup.alpha;
        float time = 0f;

        while (time < fadeDuration)
        {
            time += Time.deltaTime;
            canvasGroup.alpha = Mathf.Lerp(startAlpha, targetAlpha, time / fadeDuration);
            yield return null;
        }

        canvasGroup.alpha = targetAlpha;

        if (targetAlpha == 0)
        {
            uiCanvas.enabled = false;
            if (closeButton != null) closeButton.SetActive(false);
        }
    }
}