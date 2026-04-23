using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

[RequireComponent(typeof(Rigidbody))]
public class TwoHandSegmentedBrainInteractable : XRGrabInteractable
{
    [Header("Scale Settings")]
    public float minScale = 50f;
    public float maxScale = 300f;

    [Header("Rotation Settings")]
    public float rotationSpeed = 2.0f;

    [Header("Bounding Box")]
    public BoxCollider boundingBox;

    [Header("UI")]
    public BrainUIManager uiManager;

    public bool UIIsOpen { get; set; } = false;

    private List<IXRSelectInteractor> _grabbers = new List<IXRSelectInteractor>();
    private Quaternion _previousHandRotation;
    private float _previousHandDistance;
    private Vector3 _previousHandMidpoint;
    private Vector3 _previousHandDirection;
    private bool _twoHandActive = false;

    protected override void OnSelectEntered(SelectEnterEventArgs args)
    {
        if (!_grabbers.Contains(args.interactorObject))
            _grabbers.Add(args.interactorObject);

        if (_grabbers.Count == 1)
        {
            trackPosition = false;
            trackRotation = false;
            _previousHandRotation = args.interactorObject
                .GetAttachTransform(this).rotation;

            // Opens SegmentedMainPanel, not MainBrainPanel
            if (uiManager != null && !UIIsOpen)
            {
                uiManager.OnSegmentedBrainClicked();
                UIIsOpen = true;
            }

            base.OnSelectEntered(args);
        }
        else if (_grabbers.Count == 2)
        {
            _twoHandActive = true;
            trackPosition = false;
            trackRotation = false;
            InitTwoHandState();
        }
    }

    protected override void OnSelectExited(SelectExitEventArgs args)
    {
        _grabbers.Remove(args.interactorObject);
        _twoHandActive = false;

        if (_grabbers.Count == 1)
        {
            trackPosition = false;
            trackRotation = false;
            _previousHandRotation = _grabbers[0]
                .GetAttachTransform(this).rotation;
        }

        base.OnSelectExited(args);
    }

    public void NotifyUIClosed()
    {
        UIIsOpen = false;
    }

    public override void ProcessInteractable(XRInteractionUpdateOrder.UpdatePhase updatePhase)
    {
        if (_grabbers.Count == 0) return;
        if (updatePhase != XRInteractionUpdateOrder.UpdatePhase.Dynamic) return;

        if (_grabbers.Count == 1)
            HandleOneHandInteraction();
        else if (_grabbers.Count == 2 && _twoHandActive)
            HandleTwoHandInteraction();

        ClampToBounds();
    }

    private void HandleOneHandInteraction()
    {
        Quaternion currentHandRotation = _grabbers[0]
            .GetAttachTransform(this).rotation;
        Quaternion rotationDelta = currentHandRotation
                                 * Quaternion.Inverse(_previousHandRotation);
        rotationDelta.ToAngleAxis(out float angle, out Vector3 axis);
        if (angle > 180f) angle -= 360f;
        if (Mathf.Abs(angle) > 0.1f)
            transform.Rotate(axis, angle * rotationSpeed, Space.World);
        _previousHandRotation = currentHandRotation;
    }

    private void HandleTwoHandInteraction()
    {
        Vector3 posA = GetInteractorPosition(0);
        Vector3 posB = GetInteractorPosition(1);
        Vector3 currentMidpoint = (posA + posB) / 2f;
        float currentDistance = Vector3.Distance(posA, posB);

        Vector3 delta = currentMidpoint - _previousHandMidpoint;
        if (delta.magnitude > 0.0005f)
            transform.position += delta;

        float distanceDelta = currentDistance - _previousHandDistance;
        if (Mathf.Abs(distanceDelta) > 0.0005f)
        {
            float newScale = Mathf.Clamp(
                transform.localScale.x + (distanceDelta * 80f),
                minScale, maxScale);
            transform.localScale = Vector3.one * newScale;
        }

        _previousHandDistance = currentDistance;
        _previousHandMidpoint = currentMidpoint;
        _previousHandDirection = (posB - posA).normalized;
    }

    private void InitTwoHandState()
    {
        Vector3 posA = GetInteractorPosition(0);
        Vector3 posB = GetInteractorPosition(1);
        _previousHandDistance = Vector3.Distance(posA, posB);
        _previousHandMidpoint = (posA + posB) / 2f;
        _previousHandDirection = (posB - posA).normalized;
    }

    private void ClampToBounds()
    {
        if (boundingBox == null) return;
        Bounds b = boundingBox.bounds;
        transform.position = new Vector3(
            Mathf.Clamp(transform.position.x, b.min.x, b.max.x),
            Mathf.Clamp(transform.position.y, b.min.y, b.max.y),
            Mathf.Clamp(transform.position.z, b.min.z, b.max.z));
    }

    private void OnMouseDown()
    {
        if (uiManager != null && !UIIsOpen)
        {
            uiManager.OnSegmentedBrainClicked();
            UIIsOpen = true;
        }
    }

    private Vector3 GetInteractorPosition(int index)
    {
        return _grabbers[index].GetAttachTransform(this).position;
    }

    public void SetRegionMode(bool regionModeActive)
    {
    // Disable this interactable so regions can receive input
    this.enabled = !regionModeActive;
    }
}