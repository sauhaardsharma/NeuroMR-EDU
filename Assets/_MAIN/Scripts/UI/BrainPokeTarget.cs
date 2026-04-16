using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

public class BrainPokeTarget : MonoBehaviour
{
    public TwoHandBrainInteractable brainInteractable;

    private void Start()
    {
        var interactable = GetComponent<XRSimpleInteractable>();
        if (interactable != null)
            interactable.selectEntered.AddListener(_ => brainInteractable.OnPoked());
    }

    private void OnMouseDown()
    {
        brainInteractable.OnPoked();
    }
}