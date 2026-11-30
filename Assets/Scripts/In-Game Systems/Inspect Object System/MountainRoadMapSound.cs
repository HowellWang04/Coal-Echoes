using UnityEngine;

// The level 2 map's own sounds besides picking up and putting down, which InspectableItem's pickUpSound and
// putDownSound play: the desk drawer pulled open the first time the map is taken out of it and pushed back
// as it is put down, and the paper turning over whenever the other side comes round to face the camera.
// Sits on its own object, not on the map, because the map is copied in front of the camera while inspected.
// The map is hidden while its copy is up, which is how picking it up is noticed.
[RequireComponent(typeof(AudioSource))]
public sealed class MountainRoadMapSound : MonoBehaviour
{
    [SerializeField] private InspectableItem map;
    [SerializeField] private InspectUIManager inspectUI;
    // The quad with the route on it; which way it faces the camera tells the sides apart.
    [SerializeField] private string backChildName = "Back";

    [Header("Clips")]
    [SerializeField] private AudioClip drawerOpen;
    [SerializeField] private AudioClip drawerClose;
    [SerializeField] private AudioClip[] flips;

    [Header("Flip")]
    // The copy turns while it flies up to the camera; turning starts counting after that.
    [SerializeField] private float settleTime = 0.5f;
    // How far past edge-on the paper must turn before the other side counts as facing, so it does not chatter.
    [SerializeField, Range(0f, 1f)] private float flipThreshold = 0.2f;

    private AudioSource source;
    private bool inspecting;
    private bool fromDrawer;
    private float startTime;
    private bool? backFacing;
    private Transform back;
    private AudioClip lastFlip;

    private void Awake()
    {
        source = GetComponent<AudioSource>();
    }

    private void OnEnable()
    {
        map.onInspectEnd.AddListener(HandlePutDown);
    }

    private void OnDisable()
    {
        map.onInspectEnd.RemoveListener(HandlePutDown);
    }

    // Until it is first put down the map lies in the drawer, away from its spot on the desk.
    private void HandlePickUp()
    {
        inspecting = true;
        startTime = Time.unscaledTime;
        backFacing = null;
        back = null;
        fromDrawer = map.putBackSpot != null && map.transform.position != map.putBackSpot.position;
        if (fromDrawer) source.PlayOneShot(drawerOpen);
    }

    private void HandlePutDown()
    {
        inspecting = false;
        if (fromDrawer) source.PlayOneShot(drawerClose);
        fromDrawer = false;
    }

    private void Update()
    {
        if (!inspecting && inspectUI.IsInspecting && !map.gameObject.activeSelf) HandlePickUp();
        if (!inspecting || Time.unscaledTime - startTime < settleTime) return;
        if (back == null)
        {
            GameObject copy = inspectUI.InspectedCopy;
            if (copy == null) return;
            back = copy.transform.Find(backChildName);
            if (back == null) return;
        }

        Vector3 toBack = (back.position - inspectUI.InspectCamera.transform.position).normalized;
        float facing = Vector3.Dot(back.forward, toBack);
        bool? now = facing > flipThreshold ? true : facing < -flipThreshold ? false : backFacing;
        if (backFacing.HasValue && now != backFacing) PlayFlip();
        backFacing = now;
    }

    // Random clip, never the same one twice in a row.
    private void PlayFlip()
    {
        if (flips.Length == 0) return;
        int index = Random.Range(0, flips.Length);
        if (flips[index] == lastFlip && flips.Length > 1) index = (index + 1) % flips.Length;
        lastFlip = flips[index];
        source.PlayOneShot(lastFlip);
    }
}
