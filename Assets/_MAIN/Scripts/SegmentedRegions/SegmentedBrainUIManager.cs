using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

public class SegmentedBrainUIManager : MonoBehaviour
{
    [Header("Brain Models")]
    public GameObject brainUnsegmented;
    public GameObject brainSegmented;

    [Header("References")]
    public BrainUIManager brainUIManager;

    [Header("Region Panel Sets")]
    public List<BrainRegionPanelSet> regionPanelSets = new List<BrainRegionPanelSet>();

    [Header("Isolate Effect")]
    public List<Renderer> allRegionRenderers = new List<Renderer>();
    [Range(0f, 1f)] public float dimAlpha = 0.15f;

    [Header("Reset Regions")]
    public List<Transform> regionTransforms = new List<Transform>();

    [Header("Transition")]
    public float transitionDuration = 0.3f;

    private BrainRegionPanelSet _currentPanelSet;
    private GameObject _currentOpenPanel;
    private Coroutine _transitionCoroutine;
    private Coroutine _regionMainCoroutine;
    private bool _isIsolated = false;

    private List<Vector3> _originalPositions = new List<Vector3>();
    private List<Quaternion> _originalRotations = new List<Quaternion>();
    private List<Vector3> _originalScales = new List<Vector3>();
    private Dictionary<Renderer, Color[]> _originalColors = new Dictionary<Renderer, Color[]>();

    private void Awake()
    {
        foreach (var r in allRegionRenderers)
        {
            if (r == null) continue;
            var colors = new Color[r.materials.Length];
            for (int i = 0; i < r.materials.Length; i++)
                colors[i] = r.materials[i].color;
            _originalColors[r] = colors;
        }

        foreach (var t in regionTransforms)
        {
            if (t == null) continue;
            _originalPositions.Add(t.localPosition);
            _originalRotations.Add(t.localRotation);
            _originalScales.Add(t.localScale);
        }

        foreach (var ps in regionPanelSets)
            if (ps.mainPanel != null) ps.mainPanel.SetActive(false);
    }

    // ── View Segment Toggle ───────────────────────────────────────
    public void OnViewSegmentToggle()
    {
        bool segActive = brainSegmented.activeSelf;

        if (!segActive)
        {
            brainUnsegmented.SetActive(false);
            brainSegmented.SetActive(true);
            brainUIManager.SetBackButtonState(false);
        }
        else
        {
            brainUnsegmented.SetActive(true);
            brainSegmented.SetActive(false);
            brainUIManager.SetBackButtonState(true);
            CloseCurrentInfoPanel(true);
            CloseRegionMainPanel(true);
            RestoreAllRegions();
        }
    }

    // ── Reset Regions ─────────────────────────────────────────────
    public void OnResetRegions()
    {
        for (int i = 0; i < regionTransforms.Count; i++)
        {
            if (regionTransforms[i] == null) continue;
            regionTransforms[i].localPosition = _originalPositions[i];
            regionTransforms[i].localRotation = _originalRotations[i];
            regionTransforms[i].localScale    = _originalScales[i];
        }
    }

    // ── Region Clicked ────────────────────────────────────────────
    public void OnRegionClicked(SegmentedBrainRegion region)
    {
        var panelSet = regionPanelSets.Find(r => r.region == region);
        if (panelSet == null) return;

        if (_currentPanelSet == panelSet &&
            panelSet.mainPanel != null &&
            panelSet.mainPanel.activeSelf)
        {
            CloseCurrentInfoPanel(true);
            CloseRegionMainPanel();
            return;
        }

        _currentPanelSet = panelSet;
        CloseCurrentInfoPanel(true);

        foreach (var ps in regionPanelSets)
            if (ps.mainPanel != null && ps != panelSet)
            {
                ps.mainPanel.SetActive(false);
                GetOrAddCanvasGroup(ps.mainPanel).alpha = 1f;
            }

        if (_regionMainCoroutine != null) StopCoroutine(_regionMainCoroutine);
        _regionMainCoroutine = StartCoroutine(FadeIn(panelSet.mainPanel));
    }

    // ── Info Button Callbacks ─────────────────────────────────────
    public void OnRegionFunctionClicked()    => OpenRegionInfoPanel(_currentPanelSet?.functionPanel);
    public void OnRegionLocationClicked()    => OpenRegionInfoPanel(_currentPanelSet?.locationPanel);
    public void OnRegionConnectionsClicked() => OpenRegionInfoPanel(_currentPanelSet?.connectionsPanel);
    public void OnRegionBloodSupplyClicked() => OpenRegionInfoPanel(_currentPanelSet?.bloodSupplyPanel);
    public void OnRegionClinicalClicked()    => OpenRegionInfoPanel(_currentPanelSet?.clinicalPanel);
    public void OnRegionKeyFactsClicked()    => OpenRegionInfoPanel(_currentPanelSet?.keyFactsPanel);

    public void OnViewRegionToggle()
    {
        if (_currentPanelSet == null) return;
        if (!_isIsolated) IsolateRegion(_currentPanelSet.region);
        else RestoreAllRegions();
    }

    public void OnRegionMainPanelBack()
    {
        CloseCurrentInfoPanel();
        CloseRegionMainPanel();
        RestoreAllRegions();
    }

    public void OnInfoPanelBack() => CloseCurrentInfoPanel();

    // ── Core ──────────────────────────────────────────────────────
    private void OpenRegionInfoPanel(GameObject targetPanel)
    {
        if (targetPanel == null) return;
        if (_currentOpenPanel == targetPanel) { CloseCurrentInfoPanel(); return; }
        if (_transitionCoroutine != null) StopCoroutine(_transitionCoroutine);
        _transitionCoroutine = StartCoroutine(SwitchPanel(_currentOpenPanel, targetPanel));
        _currentOpenPanel = targetPanel;
    }

    private void CloseCurrentInfoPanel(bool immediate = false)
    {
        if (_currentOpenPanel == null) return;
        if (_transitionCoroutine != null) StopCoroutine(_transitionCoroutine);
        if (immediate)
        {
            _currentOpenPanel.SetActive(false);
            GetOrAddCanvasGroup(_currentOpenPanel).alpha = 1f;
        }
        else _transitionCoroutine = StartCoroutine(FadeOut(_currentOpenPanel));
        _currentOpenPanel = null;
    }

    private void CloseRegionMainPanel(bool immediate = false)
    {
        if (_currentPanelSet?.mainPanel == null) { _currentPanelSet = null; return; }
        if (_regionMainCoroutine != null) StopCoroutine(_regionMainCoroutine);
        if (immediate)
        {
            _currentPanelSet.mainPanel.SetActive(false);
            GetOrAddCanvasGroup(_currentPanelSet.mainPanel).alpha = 1f;
        }
        else _regionMainCoroutine = StartCoroutine(FadeOut(_currentPanelSet.mainPanel));
        _currentPanelSet = null;
    }

    // ── Isolate ───────────────────────────────────────────────────
    private void IsolateRegion(SegmentedBrainRegion region)
    {
        _isIsolated = true;
        var selected = new HashSet<Renderer>(region.GetComponentsInChildren<Renderer>());
        foreach (var r in allRegionRenderers)
            SetRendererAlpha(r, selected.Contains(r) ? 1f : dimAlpha);
    }

    private void RestoreAllRegions()
    {
        _isIsolated = false;
        foreach (var kvp in _originalColors)
        {
            if (kvp.Key == null) continue;
            var mats = kvp.Key.materials;
            for (int i = 0; i < mats.Length && i < kvp.Value.Length; i++)
                mats[i].color = kvp.Value[i];
        }
    }

    private void SetRendererAlpha(Renderer r, float alpha)
    {
        foreach (var mat in r.materials)
        {
            Color c = mat.color; c.a = alpha; mat.color = c;
            if (alpha < 1f)
            {
                mat.SetFloat("_Mode", 3);
                mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                mat.SetInt("_ZWrite", 0);
                mat.EnableKeyword("_ALPHABLEND_ON");
                mat.renderQueue = 3000;
            }
            else
            {
                mat.SetFloat("_Mode", 0);
                mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.One);
                mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.Zero);
                mat.SetInt("_ZWrite", 1);
                mat.DisableKeyword("_ALPHABLEND_ON");
                mat.renderQueue = -1;
            }
        }
    }

    // ── Transitions ───────────────────────────────────────────────
    private IEnumerator SwitchPanel(GameObject outPanel, GameObject inPanel)
    {
        if (outPanel != null && outPanel.activeSelf)
        {
            var cg = GetOrAddCanvasGroup(outPanel);
            float t = 0, dur = transitionDuration * 0.4f;
            while (t < dur) { t += Time.deltaTime; cg.alpha = Mathf.Lerp(1f, 0f, t / dur); yield return null; }
            outPanel.SetActive(false); cg.alpha = 1f;
        }
        yield return StartCoroutine(FadeIn(inPanel));
    }

    private IEnumerator FadeIn(GameObject panel)
    {
        if (panel == null) yield break;
        panel.SetActive(true);
        var cg = GetOrAddCanvasGroup(panel);
        var rt = panel.GetComponent<RectTransform>();
        cg.alpha = 0f; rt.localScale = Vector3.one * 0.85f;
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
        var cg = GetOrAddCanvasGroup(panel);
        float elapsed = 0, dur = transitionDuration * 0.4f;
        while (elapsed < dur) { elapsed += Time.deltaTime; cg.alpha = Mathf.Lerp(1f, 0f, elapsed / dur); yield return null; }
        panel.SetActive(false); cg.alpha = 1f;
    }

    private CanvasGroup GetOrAddCanvasGroup(GameObject go)
    {
        var cg = go.GetComponent<CanvasGroup>();
        return cg != null ? cg : go.AddComponent<CanvasGroup>();
    }
}