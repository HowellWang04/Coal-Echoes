using UnityEngine;

public class InspectRotator : MonoBehaviour
{
    private const float LegacyMouseAxisSensitivity = 0.1f;

    [Header("Rotation")]
    [SerializeField] private float rotateSpeed = 5f;

    [Header("Zoom")]
    [SerializeField] private float zoomSpeed = 0.15f;   // share of the distance per wheel notch; the Input System reports a notch as 1

    private Camera cam;
    private PlayerInputProvider inputProvider;
    private float currentDistance;
    private float nearestDistance;    // the item's own limit, close enough to read what is written on it
    private float farthestDistance;   // the item's own limit, or earlier where walls or furniture get in the way
    private Vector3 originPosition;
    private Vector3 localCenter;      // the middle of the meshes in the item's own space, kept on the view line
    private bool active = false;

    // Held only once it has flown up to the camera.
    public bool IsActive => active;
    // Holding the item still lets the pointer move over it, such as while translating a sheet's writing.
    public bool Locked { get; set; }

    public void Activate(Camera camera, float startDistance, float nearest, float farthest, Vector3 center,
        PlayerInputProvider provider)
    {
        cam = camera;
        localCenter = center;
        inputProvider = provider;
        currentDistance = startDistance;
        nearestDistance = nearest;
        farthestDistance = farthest;
        originPosition = transform.position;
        active = true;
    }

    public void Deactivate()
    {
        active = false;
    }

    private void Update()
    {
        if (!active || cam == null || inputProvider == null) return;

        HandleRotation();
        HandleZoom();
    }

    private void HandleRotation()
    {
        var gameplay = inputProvider.Controls.Gameplay;
        if (Locked || !gameplay.InspectRotate.IsPressed()) return;

        Vector2 mouseDelta = gameplay.Look.ReadValue<Vector2>() * LegacyMouseAxisSensitivity;
        float mouseX = mouseDelta.x * rotateSpeed;
        float mouseY = mouseDelta.y * rotateSpeed;

        // Turning about the middle keeps an item with its pivot at the base from swinging off screen.
        Vector3 center = transform.TransformPoint(localCenter);
        transform.RotateAround(center, cam.transform.up, -mouseX);
        transform.RotateAround(center, cam.transform.right, mouseY);
    }

    private void HandleZoom()
    {
        float scroll = inputProvider.Controls.Gameplay.InspectZoom.ReadValue<float>();
        if (Mathf.Abs(scroll) < 0.001f) return;

        // Each notch moves by a share of the distance, so a small item close up zooms as finely as a large one.
        currentDistance *= Mathf.Pow(1f - zoomSpeed, scroll);
        currentDistance = Mathf.Clamp(currentDistance, nearestDistance, farthestDistance);

        Vector3 newCenter = cam.transform.position + cam.transform.forward * currentDistance;
        transform.position += newCenter - transform.TransformPoint(localCenter);
    }
}
