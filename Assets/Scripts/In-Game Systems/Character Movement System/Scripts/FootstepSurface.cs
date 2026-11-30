using UnityEngine;

public enum FootstepSurfaceType
{
    Dirt,
    SoftSand,
    Concrete,
    Wood
}

// Says which footsteps the player hears on this ground. Goes on a collider or any parent of one;
// ground without it, the terrain included, uses PlayerFootstepAudio's default surface.
public class FootstepSurface : MonoBehaviour
{
    [SerializeField] private FootstepSurfaceType surface;

    public FootstepSurfaceType Surface => surface;
}
