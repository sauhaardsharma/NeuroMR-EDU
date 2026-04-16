using UnityEngine;
using UnityEngine.UI;
using System.Collections;

public class BrainUIManager : MonoBehaviour
{
    [Header("Brain Models")]
    public GameObject brainUnsegmented;
    public GameObject brainSegmented;

    [Header("Panels")]
    public GameObject mainBrainPanel;

    [Header("Back Button Reference")]
    public Button backButton;

    [Header("Segmented Brain")]
    public SegmentedBrainUIManager segmentedUIManager;

    [Header("References")]
    public TwoHandBrainInteractable brainInteractable;

    [Header("Info Panels")]
    public GameObject functionPanel;
    public GameObject locationPanel;
    public GameObject connectionsPanel;
    public GameObject bloodSupplyPanel;
    public GameObject clinicalPanel;
    public GameObject keyFactsPanel;

    [Header("Transition Settings")]
    public float transitionDuration = 0.3f;

    private GameObject _currentOpenPanel = null;
    private Coroutine _transitionCoroutine;
    private Coroutine _mainPanelCoroutine;

    // ── Brain clicked ─────────────────────────────────────────────
    public void OnBrainClicked()
    {
        if (_mainPanelCoroutine != null) StopCoroutine(_mainPanelCoroutine);
        _mainPanelCoroutine = StartCoroutine(FadeIn(mainBrainPanel));
        SetBackButtonState(true);
    }

    // ── Segmented brain clicked — just ensure panel is open ───────
    public void OnSegmentedBrainClicked()
    {
        if (!mainBrainPanel.activeSelf)
        {
            if (_mainPanelCoroutine != null) StopCoroutine(_mainPanelCoroutine);
            _mainPanelCoroutine = StartCoroutine(FadeIn(mainBrainPanel));
        }
    }

    // ── Back — blocked when segmented brain is active ─────────────
    public void OnMainPanelBack()
    {
        if (brainSegmented != null && brainSegmented.activeSelf) return;

        if (_mainPanelCoroutine != null) StopCoroutine(_mainPanelCoroutine);
        _mainPanelCoroutine = StartCoroutine(FadeOut(mainBrainPanel));
        if (_currentOpenPanel != null) CloseCurrentPanel();
        if (brainInteractable != null) brainInteractable.NotifyUIClosed();
    }

    // ── View Segment ──────────────────────────────────────────────
    public void OnViewSegment()
    {
        if (_currentOpenPanel != null) CloseCurrentPanel();
        if (segmentedUIManager != null) segmentedUIManager.OnViewSegmentToggle();
    }

    // ── Info buttons ──────────────────────────────────────────────
    public void OnFunctionClicked()    => OpenPanel(functionPanel);
    public void OnLocationClicked()    => OpenPanel(locationPanel);
    public void OnConnectionsClicked() => OpenPanel(connectionsPanel);
    public void OnBloodSupplyClicked() => OpenPanel(bloodSupplyPanel);
    public void OnClinicalClicked()    => OpenPanel(clinicalPanel);
    public void OnKeyFactsClicked()    => OpenPanel(keyFactsPanel);
    public void OnInfoPanelBack()      => CloseCurrentPanel();

    // ── Back button state ─────────────────────────────────────────
    public void SetBackButtonState(bool state)
    {
        if (backButton != null) backButton.interactable = state;
    }

    // ── Core ──────────────────────────────────────────────────────
    private void OpenPanel(GameObject targetPanel)
    {
        if (targetPanel == null) return;
        if (_currentOpenPanel == targetPanel) { CloseCurrentPanel(); return; }
        if (_transitionCoroutine != null) StopCoroutine(_transitionCoroutine);
        _transitionCoroutine = StartCoroutine(SwitchPanel(_currentOpenPanel, targetPanel));
        _currentOpenPanel = targetPanel;
    }

    private void CloseCurrentPanel()
    {
        if (_currentOpenPanel == null) return;
        if (_transitionCoroutine != null) StopCoroutine(_transitionCoroutine);
        _transitionCoroutine = StartCoroutine(FadeOut(_currentOpenPanel));
        _currentOpenPanel = null;
    }

    // ── Transitions ───────────────────────────────────────────────
    private IEnumerator SwitchPanel(GameObject outPanel, GameObject inPanel)
    {
        if (outPanel != null && outPanel.activeSelf)
        {
            CanvasGroup outCG = GetOrAddCanvasGroup(outPanel);
            float t = 0, dur = transitionDuration * 0.4f;
            while (t < dur)
            {
                t += Time.deltaTime;
                outCG.alpha = Mathf.Lerp(1f, 0f, t / dur);
                yield return null;
            }
            outPanel.SetActive(false);
            outCG.alpha = 1f;
        }
        if (inPanel != null) yield return StartCoroutine(FadeIn(inPanel));
    }

    private IEnumerator FadeIn(GameObject panel)
    {
        if (panel == null) yield break;
        panel.SetActive(true);
        CanvasGroup cg = GetOrAddCanvasGroup(panel);
        RectTransform rt = panel.GetComponent<RectTransform>();
        cg.alpha = 0f;
        rt.localScale = Vector3.one * 0.85f;
        Vector3 endPos = rt.localPosition, startPos = endPos + new Vector3(40f, 0, 0);
        rt.localPosition = startPos;
        float elapsed = 0;
        while (elapsed < transitionDuration)
        {
            elapsed += Time.deltaTime;
            float e = 1f - Mathf.Pow(1f - elapsed / transitionDuration, 3f);
            cg.alpha = e;
            rt.localScale    = Vector3.Lerp(Vector3.one * 0.85f, Vector3.one, e);
            rt.localPosition = Vector3.Lerp(startPos, endPos, e);
            yield return null;
        }
        cg.alpha = 1f; rt.localScale = Vector3.one; rt.localPosition = endPos;
    }

    private IEnumerator FadeOut(GameObject panel)
    {
        if (panel == null || !panel.activeSelf) yield break;
        CanvasGroup cg = GetOrAddCanvasGroup(panel);
        float elapsed = 0, dur = transitionDuration * 0.4f;
        while (elapsed < dur)
        {
            elapsed += Time.deltaTime;
            cg.alpha = Mathf.Lerp(1f, 0f, elapsed / dur);
            yield return null;
        }
        panel.SetActive(false); cg.alpha = 1f;
    }

    private CanvasGroup GetOrAddCanvasGroup(GameObject go)
    {
        var cg = go.GetComponent<CanvasGroup>();
        return cg != null ? cg : go.AddComponent<CanvasGroup>();
    }
}