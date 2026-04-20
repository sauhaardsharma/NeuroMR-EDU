using UnityEngine;

public class FollowPlayerUI : MonoBehaviour
{
    [Header("Target")]
    public Transform cameraTransform; // drag Main Camera here

    [Header("Settings")]
    public float followSpeed = 3f;

    private Vector3 _offset;

    private void Start()
    {
        // Offset from camera but only horizontal plane
        _offset = transform.position - new Vector3(
            cameraTransform.position.x,
            transform.position.y, // keep UI at its own height
            cameraTransform.position.z);
    }

    private void LateUpdate()
    {
        if (cameraTransform == null) return;

        // Follow camera XZ position only — ignore head rotation and Y
        Vector3 targetPosition = new Vector3(
            cameraTransform.position.x,
            transform.position.y,
            cameraTransform.position.z) + _offset;

        transform.position = Vector3.Lerp(
            transform.position,
            targetPosition,
            Time.deltaTime * followSpeed);
    }
}