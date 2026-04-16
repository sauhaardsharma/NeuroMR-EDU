using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

[RequireComponent(typeof(XRSimpleInteractable))]
public class SegmentedBrainRegion : MonoBehaviour
{
    public Material regionMaterial;
    public SegmentedBrainUIManager segmentedUIManager;

    private void Start()
    {
        if (regionMaterial == null)
        {
            var r = GetComponentInChildren<Renderer>();
            if (r != null) regionMaterial = r.sharedMaterial;
        }

        var interactable = GetComponent<XRSimpleInteractable>();
        if (interactable != null)
        {
            interactable.selectEntered.AddListener(_ => segmentedUIManager.OnRegionClicked(this));
            interactable.activated.AddListener(_ => segmentedUIManager.OnRegionClicked(this));
        }
    }

    private void OnMouseDown() => segmentedUIManager?.OnRegionClicked(this);
}