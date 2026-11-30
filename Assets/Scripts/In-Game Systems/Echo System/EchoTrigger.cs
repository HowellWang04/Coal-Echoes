using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Serialization;
using System.Collections.Generic;

public class EchoTrigger : MonoBehaviour
{
    public static readonly HashSet<EchoTrigger> Active = new();

    [SerializeField] private string echoId;
    [SerializeField, Min(0f)] private float maxDistanceOverride;
    // A small item, such as the map in the Room 207 drawer, may count while it fills less of the frame.
    [SerializeField, Range(0f, 1f)] private float minScreenSizeOverride;
    // Writing on the item, such as the map's pencil lines, only counts once the depth of field leaves it sharp.
    [SerializeField] private bool requireFocus;
    // With focus required, the focus distance must be within this many metres of the item's depth;
    // 0 judges by the blur circle instead, which narrows sharply at long focal lengths.
    [SerializeField, Min(0f)] private float focusTolerance;
    // A sheet seen at a slant, such as the map lying on the desk, has its near and far edges off the plane the
    // lens is focused on. With focus required, the aperture must be closed far enough that the blur circle at its
    // corners is no wider than this share of the frame height; 0 leaves the aperture out of it.
    [SerializeField, Range(0f, .05f)] private float maxCornerBlur;
    // The camera must be at least this far from the item; 0 sets no lower limit.
    [SerializeField, Min(0f)] private float minDistance;
    // Close work on a flat sheet, such as the map: the sheet must cover the whole viewfinder frame, zoomed in
    // no more than maxFrameZoom times past the focal length where it just does. This replaces keeping it in the
    // middle and the screen size limit.
    [SerializeField] private bool fillFrame;
    [SerializeField, Min(1f)] private float maxFrameZoom = 1.3f;
    // A wide view, such as the plant under the stars from the ridge, only counts while the lens is no longer
    // than this; 0 leaves the focal length free.
    [SerializeField, Min(0f)] private float maxFocalLength;
    [SerializeField] private bool frontOnly;
    // A scene recreated from an old photo, such as the Group Photo at the gate, only counts
    // while the camera stands within this radius of the marked spot and looks within this angle
    // of its forward. That aim replaces keeping the target in the middle of the frame.
    [SerializeField] private Transform standPoint;
    [SerializeField, Min(0f)] private float standRadius = 1.2f;
    [SerializeField, Range(0f, 90f)] private float standAngle = 10f;
    // With a stand point, the viewfinder may show where the subject belongs in the view, as it does for the map:
    // a dashed outline the shape of this echo's model, or of another echo's when the model worth pointing at
    // carries a different echo, as the dormitory does for the night view hung on the flagpole in front of it.
    [SerializeField] private bool aimGuide;
    [SerializeField] private EchoTrigger aimGuideSubject;
    // Four points in the scene, in order round what the player actually sees there, such as the block of plant
    // buildings round the dormitory from the ridge; the outline is drawn through them instead of round the
    // model's box, which from far off looks nothing like the view.
    [SerializeField] private Transform[] aimGuideOutline;
    // A structure too big to judge by its whole model, such as the mine headframe, whose lower half is out of sight
    // from the lookout, names the part to aim at instead: a box in this object's local space that takes the place
    // of the model's own. Left at zero size, the model's box is used.
    [SerializeField] private Bounds boundsOverride;
    // Raised for every saved photo of this echo, not only the first; main-story echoes advance the level here.
    [SerializeField] private UnityEvent onCaptured;

    [TextArea(3, 6)]
    [FormerlySerializedAs("diaryContent")]
    public string scrapbookContent;

    public EchoNoteLayout noteLayout = new();

    public string EchoId => echoId;
    public float MaxDistanceOverride => maxDistanceOverride;
    public float MinScreenSizeOverride => minScreenSizeOverride;
    public bool RequireFocus => requireFocus;
    public float FocusTolerance => focusTolerance;
    public float MaxCornerBlur => maxCornerBlur;
    public float MinDistance => minDistance;
    public bool FillFrame => fillFrame;
    public float MaxFrameZoom => maxFrameZoom;
    public float MaxFocalLength => maxFocalLength;
    public bool FrontOnly => frontOnly;
    public bool AimGuide => aimGuide && standPoint != null;
    public EchoTrigger AimGuideSubject => aimGuideSubject != null ? aimGuideSubject : this;
    public Transform[] AimGuideOutline => aimGuideOutline;
    public Vector3 StandForward => standPoint.forward;

    private Renderer[] targetRenderers;
    // Not kept through a script reload, which would hand back an empty list in place of one never filled.
    [System.NonSerialized] private bool renderersFound;
    private readonly HashSet<Renderer> lowerLodRenderers = new();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetRegistry() => Active.Clear();

    private void OnValidate()
    {
        if (string.IsNullOrEmpty(echoId)) echoId = System.Guid.NewGuid().ToString("N");
    }

    private void OnEnable()
    {
        FindRenderers();
        Active.Add(this);
    }

    private void FindRenderers()
    {
        renderersFound = true;
        targetRenderers = GetComponentsInChildren<Renderer>(true);
        lowerLodRenderers.Clear();
        foreach (var group in GetComponentsInChildren<LODGroup>(true))
        {
            var lods = group.GetLODs();
            for (int i = 1; i < lods.Length; i++)
                foreach (var renderer in lods[i].renderers)
                    lowerLodRenderers.Add(renderer);
        }
    }

    private void OnDisable() => Active.Remove(this);

    public bool HasStandPoint => standPoint != null;

    public bool IsStandingIn(Transform view)
    {
        if (standPoint == null) return true;
        return IsOnStandPoint(view.position) && Vector3.Angle(view.forward, standPoint.forward) <= standAngle;
    }

    // On the marked spot, whichever way the camera looks.
    public bool IsOnStandPoint(Vector3 position)
    {
        Vector3 offset = position - standPoint.position;
        offset.y = 0f;
        return offset.sqrMagnitude <= standRadius * standRadius;
    }

    public void NotifyCaptured() => onCaptured.Invoke();

    // Combine the object's own geometry in its local space, not a world-axis box.
    public bool TryGetBounds(out Bounds bounds)
    {
        bounds = boundsOverride;
        if (bounds.size != Vector3.zero) return true;
        bool found = false;
        // An echo that has been off since the scene loaded is still asked for its shape as another's aim guide.
        if (!renderersFound) FindRenderers();
        foreach (var renderer in targetRenderers)
        {
            if (renderer == null || !renderer.enabled || !renderer.gameObject.activeInHierarchy
                || lowerLodRenderers.Contains(renderer)) continue;
            if (renderer.GetComponentInParent<EchoTrigger>() != this) continue;
            Bounds local = renderer.localBounds;
            Matrix4x4 matrix = transform.worldToLocalMatrix * renderer.localToWorldMatrix;
            for (int i = 0; i < 8; i++)
            {
                Vector3 corner = local.center + Vector3.Scale(local.extents,
                    new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                Vector3 point = matrix.MultiplyPoint3x4(corner);
                if (!found) { bounds = new Bounds(point, Vector3.zero); found = true; }
                else bounds.Encapsulate(point);
            }
        }
        return found;
    }
}
