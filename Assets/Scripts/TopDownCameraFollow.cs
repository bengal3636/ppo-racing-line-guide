using UnityEngine;

public sealed class TopDownCameraFollow : MonoBehaviour
{
    public Transform robotTransform;

    [SerializeField] private float height = 85f;

    private void LateUpdate()
    {
        if (robotTransform == null)
        {
            return;
        }

        transform.position = robotTransform.position + Vector3.up * height;
    }
}
