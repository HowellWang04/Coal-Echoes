using UnityEngine;

[DefaultExecutionOrder(1000)]
public class EchoTargetDetector : MonoBehaviour
{
    [SerializeField] private Camera photoCamera;
    [SerializeField] private Camera handheldCamera;
    [SerializeField] private CameraSystemManager cameraSystemManager;
    [SerializeField] private PlayerPanelUIManager playerPanel;
    [SerializeField] private CameraTweakUIManager cameraTweaks;
    [SerializeField] private Transform playerRoot;
    [SerializeField] private LayerMask occlusionMask = ~0;

    [SerializeField, Min(0f)] private float maxDistance = 3f;
    [SerializeField, Range(0f, .5f)] private float centerTolerance = .1f;
    [SerializeField, Range(0f, 1f)] private float minimumScreenSize = .1f;
    [SerializeField, Range(0f, .5f)] private float exitMargin = .1f;
    // Widest blur circle a target that needs focus may have, as a share of the frame height.
    [SerializeField, Range(0f, .05f)] private float maxFocusBlur = .003f;
    // The smallest a stand-point echo's dashed outline is drawn, by the same short-side share as minimumScreenSize,
    // so one with no real size limit, such as the wide night view from the ridge, still gets a frame the player sees.
    [SerializeField, Range(0f, 1f)] private float minimumAimGuideSize = .08f;

    // The viewfinder frame covers the middle 40 percent of the view on each axis.
    private const float FrameHalfSize = .2f;

    public EchoTrigger CurrentTarget { get; private set; }
    // Framed well enough to count but out of focus, or, for a slanted sheet, with the aperture still too wide to
    // keep its corners sharp; the viewfinder says so and level 2's hints tick on it.
    public EchoTrigger OutOfFocusTarget { get; private set; }
    public bool IsTakingAim => cameraSystemManager.CurrentState == CameraModeState.Active
        && !cameraSystemManager.IsViewTransitioning && !playerPanel.IsOpen;

    private readonly RaycastHit[] hits = new RaycastHit[32];
    private readonly Vector2[] sheetOutline = new Vector2[4];
    private Camera AimCamera => cameraSystemManager.CurrentViewMode == CameraViewMode.Handheld
        ? handheldCamera : photoCamera;

    private void LateUpdate()
    {
        if (!IsTakingAim || !GrandpaDiaryProgress.HasDiary) { ClearTarget(); return; }

        EchoTrigger best = null;
        EchoTrigger blurred = null;
        float bestScore = float.PositiveInfinity;
        foreach (var target in EchoTrigger.Active)
        {
            if (target.gameObject.scene != gameObject.scene) continue;
            bool retaining = target == CurrentTarget || target == OutOfFocusTarget;
            if (!Qualifies(target, retaining, out float score)) continue;
            if (!IsInFocus(target, target == CurrentTarget)) { blurred = target; continue; }
            if (score < bestScore)
            {
                best = target;
                bestScore = score;
            }
        }
        CurrentTarget = best;
        OutOfFocusTarget = best == null ? blurred : null;
    }

    public void ClearTarget()
    {
        CurrentTarget = null;
        OutOfFocusTarget = null;
    }

    // The shutter uses the same target that produced the last displayed yellow frame.
    public EchoTrigger CaptureTarget() => IsTakingAim && GrandpaDiaryProgress.HasDiary ? CurrentTarget : null;

    public bool Qualifies(EchoTrigger target, bool retaining, out float score)
    {
        score = float.PositiveInfinity;
        if (!target.isActiveAndEnabled || !target.TryGetBounds(out Bounds bounds)) return false;

        Camera camera = AimCamera;
        Vector3 center = target.transform.TransformPoint(bounds.center);
        Vector3 toCamera = camera.transform.position - center;
        float slack = retaining ? 1f + exitMargin : 1f;
        float distanceLimit = target.MaxDistanceOverride > 0f ? target.MaxDistanceOverride : maxDistance;
        if (toCamera.sqrMagnitude > distanceLimit * distanceLimit * slack * slack) return false;
        if (toCamera.sqrMagnitude < target.MinDistance * target.MinDistance / (slack * slack)) return false;
        if (target.FrontOnly && Vector3.Dot(target.transform.forward, toCamera) <= 0f) return false;
        if (!target.IsStandingIn(camera.transform)) return false;
        if (target.MaxFocalLength > 0f && camera.focalLength > target.MaxFocalLength) return false;

        Vector3 viewportCenter = camera.WorldToViewportPoint(center);
        if (viewportCenter.z <= camera.nearClipPlane) return false;
        Vector2 offset = new Vector2(viewportCenter.x - .5f, viewportCenter.y - .5f);
        if (target.FillFrame)
        {
            if (!TryGetFrameCover(camera, target, bounds, sheetOutline, out float zoomNeeded)) return false;
            if (zoomNeeded > slack || zoomNeeded * target.MaxFrameZoom < 1f / slack) return false;
        }
        else
        {
            // A stand point already fixes the aim, so its target need not sit in the middle.
            if (!target.HasStandPoint
                && (Mathf.Abs(offset.x) > centerTolerance * slack || Mathf.Abs(offset.y) > centerTolerance * slack))
                return false;

            if (!TryGetShortSide(camera, target, bounds, out float shortSide)) return false;
            if (shortSide < SizeLimit(target) / slack) return false;
        }

        // Always require a clear center. Four automatic interior samples allow a little edge occlusion.
        if (!IsClear(target, center)) return false;
        int visible = 0;
        Vector3 sampleExtents = bounds.extents * .6f;
        for (int i = 0; i < 4; i++)
        {
            Vector3 sample = bounds.center + new Vector3(
                (i & 1) == 0 ? -sampleExtents.x : sampleExtents.x,
                (i & 2) == 0 ? -sampleExtents.y : sampleExtents.y, 0f);
            if (IsClear(target, target.transform.TransformPoint(sample))) visible++;
        }
        if (visible < 3) return false;
        score = offset.sqrMagnitude;
        return true;
    }

    private float SizeLimit(EchoTrigger target) =>
        target.MinScreenSizeOverride > 0f ? target.MinScreenSizeOverride : minimumScreenSize;

    // How much of the frame's short side the target's box covers.
    private static bool TryGetShortSide(Camera camera, EchoTrigger target, Bounds bounds, out float shortSide)
    {
        shortSide = 0f;
        if (!TryGetViewportRect(camera, target, bounds, out Vector2 min, out Vector2 max)) return false;
        shortSide = ShortSide(max - min, camera.aspect);
        return true;
    }

    // A viewport-unit rect's narrower side as a share of the frame's short side.
    private static float ShortSide(Vector2 size, float aspect) =>
        Mathf.Min(size.x * aspect, size.y) / Mathf.Min(aspect, 1f);

    // How many times the focal length must grow from here for the sheet to cover the whole viewfinder frame;
    // 1 or less means it already does. Offsets from the middle of the view grow in step with the focal length,
    // so a sheet over the middle scales about it, and each frame corner must end up inside every edge of the sheet.
    // outline receives the sheet's four corners as they are now, as offsets from the middle of the view.
    private static bool TryGetFrameCover(Camera camera, EchoTrigger target, Bounds bounds, Vector2[] outline,
        out float zoomNeeded)
    {
        zoomNeeded = 0f;
        return TryProjectSheet(camera, target, bounds, outline) && TryGetCoverZoom(outline, out zoomNeeded);
    }

    private static bool TryProjectSheet(Camera camera, EchoTrigger target, Bounds bounds, Vector2[] outline)
    {
        for (int i = 0; i < 4; i++)
        {
            Vector3 projected = camera.WorldToViewportPoint(target.transform.TransformPoint(SheetCorner(bounds, i)));
            if (projected.z <= camera.nearClipPlane) return false;
            outline[i] = new Vector2(projected.x - .5f, projected.y - .5f);
        }
        return true;
    }

    // The item is a flat sheet: its outline is the box's four corners around its thinnest axis, in order round it.
    private static Vector3 SheetCorner(Bounds bounds, int i)
    {
        Vector3 size = bounds.size;
        int thin = size.x <= size.y && size.x <= size.z ? 0 : size.y <= size.z ? 1 : 2;
        int u = (thin + 1) % 3, v = (thin + 2) % 3;
        Vector3 local = bounds.center;
        local[u] += (i == 1 || i == 2 ? 1f : -1f) * bounds.extents[u];
        local[v] += (i >= 2 ? 1f : -1f) * bounds.extents[v];
        return local;
    }

    // How many times an outline has to grow about the middle of the view to take in all four frame corners.
    private static bool TryGetCoverZoom(Vector2[] outline, out float zoomNeeded)
    {
        zoomNeeded = 0f;
        float turn = 0f;
        for (int i = 0; i < 4; i++) turn += Cross(outline[i], outline[(i + 1) % 4]);
        float side = Mathf.Sign(turn);
        for (int i = 0; i < 4; i++)
        {
            Vector2 a = outline[i];
            Vector2 edge = outline[(i + 1) % 4] - a;
            float middle = side * Cross(edge, -a);
            if (middle <= 0f) return false; // The middle of the view is off the sheet.
            for (int c = 0; c < 4; c++)
            {
                var corner = new Vector2(c % 2 == 0 ? -FrameHalfSize : FrameHalfSize, c < 2 ? -FrameHalfSize : FrameHalfSize);
                zoomNeeded = Mathf.Max(zoomNeeded, side * Cross(edge, -corner) / middle);
            }
        }
        return true;
    }

    private static float Cross(Vector2 a, Vector2 b) => a.x * b.y - a.y * b.x;

    private static bool TryGetViewportRect(Camera camera, EchoTrigger target, Bounds bounds, out Vector2 min, out Vector2 max)
    {
        min = new Vector2(float.PositiveInfinity, float.PositiveInfinity);
        max = new Vector2(float.NegativeInfinity, float.NegativeInfinity);
        for (int i = 0; i < 8; i++)
        {
            Vector3 local = bounds.center + Vector3.Scale(bounds.extents,
                new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
            Vector3 projected = camera.WorldToViewportPoint(target.transform.TransformPoint(local));
            if (projected.z <= camera.nearClipPlane) return false;
            min = Vector2.Min(min, projected);
            max = Vector2.Max(max, projected);
        }
        return true;
    }

    // Sharp enough to count: the focus distance is on the target and, for a slanted sheet, the aperture is closed
    // far enough for its corners.
    private bool IsInFocus(EchoTrigger target, bool retaining)
    {
        if (!target.RequireFocus) return true;
        float slack = retaining ? 1f + exitMargin : 1f;
        return IsOnFocusDistance(target, retaining) && AimCamera.aperture * slack >= ApertureNeeded(target);
    }

    // The focus distance alone; level 2's hints tick on it before the map's aperture is right. It is within the
    // target's tolerance, or else judged by the blur circle the depth of field draws at the target's depth, by the
    // same thin-lens sums HDRP uses with the physical camera: a smaller aperture leaves more room either side.
    public bool IsOnFocusDistance(EchoTrigger target, bool retaining = false)
    {
        target.TryGetBounds(out Bounds bounds);
        Camera camera = AimCamera;
        float depth = TargetDepth(camera, target, bounds);
        float focus = cameraTweaks.FocusDistance;
        float slack = retaining ? 1f + exitMargin : 1f;
        if (target.FocusTolerance > 0f) return Mathf.Abs(depth - focus) <= target.FocusTolerance * slack;
        float focal = camera.focalLength / 1000f;
        float blur = focal / camera.aperture * focal * Mathf.Abs(depth - focus) / (depth * Mathf.Max(focus - focal, 1e-6f));
        return blur / (camera.sensorSize.y / 1000f) <= maxFocusBlur * slack;
    }

    // The f-number that keeps a slanted sheet's corners within its blur limit once the lens sits on its middle,
    // where focus assist puts it, by the same thin-lens sums; 0 for a target that sets no limit. Kept a little
    // short of the aperture slider's end, so it can always be met and its guide band always has some width.
    public float ApertureNeeded(EchoTrigger target)
    {
        if (target.MaxCornerBlur <= 0f || !target.TryGetBounds(out Bounds bounds)) return 0f;
        Camera camera = AimCamera;
        float focus = TargetDepth(camera, target, bounds);
        float offFocus = 0f;
        for (int i = 0; i < 4; i++)
        {
            float depth = Vector3.Dot(target.transform.TransformPoint(SheetCorner(bounds, i)) - camera.transform.position,
                camera.transform.forward);
            offFocus = Mathf.Max(offFocus, Mathf.Abs(depth - focus) / Mathf.Max(depth, 1e-3f));
        }
        float focal = camera.focalLength / 1000f;
        float fNumber = focal * focal * offFocus
            / (Mathf.Max(focus - focal, 1e-6f) * target.MaxCornerBlur * camera.sensorSize.y / 1000f);
        return Mathf.Min(fNumber, cameraTweaks.MaxAperture * .9f);
    }

    private static float TargetDepth(Camera camera, EchoTrigger target, Bounds bounds) =>
        Vector3.Dot(target.transform.TransformPoint(bounds.center) - camera.transform.position, camera.transform.forward);

    // For focus assist: the target's depth whenever its middle is in the frame. Unlike TryGetLensRange this ignores
    // whether the echo is still switched on, so the lens keeps settling on the Room 207 map after its photo is taken.
    public bool TryGetFocusDepth(EchoTrigger target, out float depth)
    {
        depth = 0f;
        if (!IsTakingAim || !target.TryGetBounds(out Bounds bounds)) return false;
        Camera camera = AimCamera;
        Vector3 viewport = camera.WorldToViewportPoint(target.transform.TransformPoint(bounds.center));
        if (viewport.z <= camera.nearClipPlane || viewport.x < 0f || viewport.x > 1f || viewport.y < 0f || viewport.y > 1f)
            return false;
        depth = TargetDepth(camera, target, bounds);
        return true;
    }

    // For the camera tweak sliders' guide bands, while a guide target is roughly in the middle of the frame:
    // the focal lengths that frame it big enough yet still in the middle (or, for a fill-frame target, from where
    // the sheet just covers the viewfinder frame to maxFrameZoom times that), and the focus distances that leave it sharp. Size and offset both grow in step with the
    // focal length; the focus window is the item's depth plus or minus its focus tolerance, or else solves
    // IsInFocus's blur sum for the focus distance at the current lens and aperture. Both use the strict limits,
    // without the slack a held target gets, so a setting inside the bands always counts.
    // A stand-point target, such as the two photos from the ridge, is given while the camera is on its spot, and
    // judged as the view will be once the camera faces the way the stand point does, like its dashed outline, so
    // the bands hold still while the player turns to find the subject. Nothing keeps it in the middle, so only its
    // focal length limit, if it has one, caps the lens. A target that needs no focus leaves the focus window empty.
    public bool TryGetLensRange(EchoTrigger target, out float minFocal, out float maxFocal,
        out float nearFocus, out float farFocus)
    {
        minFocal = maxFocal = nearFocus = farFocus = 0f;
        if (!IsTakingAim || !GrandpaDiaryProgress.HasDiary) return false;
        if (!target.isActiveAndEnabled || !target.TryGetBounds(out Bounds bounds)) return false;

        Camera camera = AimCamera;
        float focal = camera.focalLength;
        float depth;
        if (target.HasStandPoint)
        {
            Vector3 eye = camera.transform.position;
            Vector3 center = target.transform.TransformPoint(bounds.center);
            if (!target.IsOnStandPoint(eye) || !IsWithinDistances(camera, target, center)) return false;
            Quaternion toView = Quaternion.Inverse(Quaternion.LookRotation(target.StandForward, Vector3.up));
            if (!TryGetSeenRect(camera, eye, toView, target, bounds, out Vector2 min, out Vector2 max)) return false;
            float shortSide = ShortSide(max - min, camera.aspect);
            if (shortSide <= 0f) return false;
            minFocal = focal * SizeLimit(target) / shortSide;
            maxFocal = float.PositiveInfinity;
            depth = (toView * (center - eye)).z;
        }
        else
        {
            if (!IsRoughlyFramed(camera, target, bounds, out float offset)) return false;
            if (target.FillFrame)
            {
                if (!TryGetFrameCover(camera, target, bounds, sheetOutline, out float zoomNeeded) || zoomNeeded <= 0f) return false;
                minFocal = focal * zoomNeeded;
                maxFocal = minFocal * target.MaxFrameZoom;
            }
            else
            {
                if (!TryGetShortSide(camera, target, bounds, out float shortSide) || shortSide <= 0f) return false;
                minFocal = focal * SizeLimit(target) / shortSide;
                maxFocal = offset > 0f ? focal * centerTolerance / offset : float.PositiveInfinity;
            }
            depth = TargetDepth(camera, target, bounds);
        }
        if (target.MaxFocalLength > 0f) maxFocal = Mathf.Min(maxFocal, target.MaxFocalLength);
        if (!target.RequireFocus) return true;

        if (target.FocusTolerance > 0f)
        {
            nearFocus = depth - target.FocusTolerance;
            farFocus = depth + target.FocusTolerance;
            return true;
        }
        float f = focal / 1000f;
        float cN = maxFocusBlur * camera.sensorSize.y / 1000f * camera.aperture;
        nearFocus = depth * f * (f + cN) / (f * f + cN * depth);
        farFocus = f * f > cN * depth ? depth * f * (f - cN) / (f * f - cN * depth) : float.PositiveInfinity;
        return true;
    }

    // Within the target's distances with its middle near the middle of the view, which is when the guides show.
    private bool IsRoughlyFramed(Camera camera, EchoTrigger target, Bounds bounds, out float offset)
    {
        offset = 0f;
        Vector3 center = target.transform.TransformPoint(bounds.center);
        if (!IsWithinDistances(camera, target, center)) return false;
        Vector3 viewportCenter = camera.WorldToViewportPoint(center);
        if (viewportCenter.z <= camera.nearClipPlane) return false;
        offset = Mathf.Max(Mathf.Abs(viewportCenter.x - .5f), Mathf.Abs(viewportCenter.y - .5f));
        bool held = target == CurrentTarget || target == OutOfFocusTarget;
        return held || offset <= (target.FillFrame ? FrameHalfSize : centerTolerance);
    }

    private bool IsWithinDistances(Camera camera, EchoTrigger target, Vector3 center)
    {
        float distanceLimit = target.MaxDistanceOverride > 0f ? target.MaxDistanceOverride : maxDistance;
        float sqrDistance = (camera.transform.position - center).sqrMagnitude;
        return sqrDistance <= distanceLimit * distanceLimit && sqrDistance >= target.MinDistance * target.MinDistance;
    }

    // For the viewfinder's dashed outline for a fill-frame target, such as the Room 207 map: where the sheet belongs.
    // The outline is the sheet as it will look from here once the camera faces it, at the size the lens gives it
    // now, so it stays in the middle of the view wherever the sheet is, and grows and shrinks with the sheet. The
    // corners are offsets from the middle of the view in viewport units. Given whenever the sheet's middle is in
    // the view and the camera is within its distances.
    public bool TryGetSheetPlacement(EchoTrigger target, Vector2[] outline)
    {
        if (!IsTakingAim || !GrandpaDiaryProgress.HasDiary) return false;
        if (!target.isActiveAndEnabled || !target.FillFrame || !target.TryGetBounds(out Bounds bounds)) return false;

        Camera camera = AimCamera;
        Vector3 center = target.transform.TransformPoint(bounds.center);
        if (!IsWithinDistances(camera, target, center)) return false;
        Vector3 viewportCenter = camera.WorldToViewportPoint(center);
        if (viewportCenter.z <= camera.nearClipPlane || viewportCenter.x < 0f || viewportCenter.x > 1f
            || viewportCenter.y < 0f || viewportCenter.y > 1f) return false;

        // The view turned to face the sheet's middle, keeping the camera's own tilt.
        Vector3 eye = camera.transform.position;
        Quaternion toView = Quaternion.Inverse(Quaternion.LookRotation(center - eye, camera.transform.up));
        // Scaled by the projection matrix, which already has the sensor's gate fit in it; fieldOfView does not.
        Matrix4x4 projection = camera.projectionMatrix;
        for (int i = 0; i < 4; i++)
        {
            Vector3 seen = toView * (target.transform.TransformPoint(SheetCorner(bounds, i)) - eye);
            if (seen.z <= camera.nearClipPlane) return false;
            outline[i] = new Vector2(seen.x / seen.z * projection.m00, seen.y / seen.z * projection.m11) * .5f;
        }
        return true;
    }

    // For the viewfinder's dashed outline for a stand-point echo with an aim guide, such as the two photos from
    // the ridge: where its subject belongs. The outline is the box round the subject as it will look once the
    // camera faces the way the stand point does, so it stays put while the player turns the view and the subject
    // moves into it. A stand point that looks above its subject, as the night view's does to take in the sky, puts
    // the outline low in the view. Like the map's outline it grows with the focal length, but a subject 900 metres
    // off would be a speck at a wide angle, so while the subject is smaller in the view than the echo's size limit
    // (or minimumAimGuideSize, if that is more) the box is drawn larger than it, by less and less as the lens gets
    // longer: the subject grows faster than its outline and fills it just as it gets big enough, and from there on
    // the outline is the subject's own size. A subject with four marked
    // points gets the four-sided outline through them instead, the shape of the plant buildings as seen from the
    // ridge. The corners are offsets from the middle of the view in viewport units. Given while the camera is on
    // the spot.
    // With asSeen the outline is where the subject is in the view right now instead, the same shape and size, so
    // it moves as the player turns and lies exactly on the first once the camera faces the way the stand point does.
    public bool TryGetAimPlacement(EchoTrigger target, Vector2[] outline, bool asSeen = false)
    {
        if (!IsTakingAim || !GrandpaDiaryProgress.HasDiary) return false;
        if (!target.isActiveAndEnabled || !target.AimGuide) return false;
        EchoTrigger subject = target.AimGuideSubject;
        if (!subject.TryGetBounds(out Bounds bounds)) return false;

        Camera camera = AimCamera;
        Vector3 eye = camera.transform.position;
        if (!target.IsOnStandPoint(eye)) return false;

        Quaternion toView = Quaternion.Inverse(asSeen
            ? camera.transform.rotation : Quaternion.LookRotation(target.StandForward, Vector3.up));
        Matrix4x4 projection = camera.projectionMatrix;
        if (!TryGetSeenRect(camera, eye, toView, subject, bounds, out Vector2 min, out Vector2 max)) return false;
        float shortSide = ShortSide(max - min, camera.aspect);
        float wanted = Mathf.Max(SizeLimit(target), minimumAimGuideSize);
        // Halfway, on the lens's own scale, between the size it is and the size wanted: bigger with every step of
        // the focal length, and the subject's true size just as it gets big enough.
        float grow = shortSide > 0f && shortSide < wanted ? Mathf.Sqrt(wanted / shortSide) : 1f;
        Vector2 middle = (min + max) * .5f;
        min = middle + (min - middle) * grow;
        max = middle + (max - middle) * grow;
        outline[0] = min;
        outline[1] = new Vector2(max.x, min.y);
        outline[2] = max;
        outline[3] = new Vector2(min.x, max.y);

        // Marked points round what is seen there take the box's place, seen and grown the same way.
        Transform[] marked = subject.AimGuideOutline;
        if (marked == null || marked.Length != outline.Length) return true;
        for (int i = 0; i < marked.Length; i++)
        {
            Vector3 seen = toView * (marked[i].position - eye);
            if (seen.z <= camera.nearClipPlane) return false;
            var point = new Vector2(seen.x / seen.z * projection.m00, seen.y / seen.z * projection.m11) * .5f;
            outline[i] = middle + (point - middle) * grow;
        }
        return true;
    }

    // The box round a target as a view at eye turned by toView sees it, as offsets from the middle of the view in
    // viewport units. Scaled by the projection matrix, which already has the sensor's gate fit in it.
    private static bool TryGetSeenRect(Camera camera, Vector3 eye, Quaternion toView, EchoTrigger target, Bounds bounds,
        out Vector2 min, out Vector2 max)
    {
        Matrix4x4 projection = camera.projectionMatrix;
        min = new Vector2(float.PositiveInfinity, float.PositiveInfinity);
        max = new Vector2(float.NegativeInfinity, float.NegativeInfinity);
        for (int i = 0; i < 8; i++)
        {
            Vector3 local = bounds.center + Vector3.Scale(bounds.extents,
                new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
            Vector3 seen = toView * (target.transform.TransformPoint(local) - eye);
            if (seen.z <= camera.nearClipPlane) return false;
            var point = new Vector2(seen.x / seen.z * projection.m00, seen.y / seen.z * projection.m11) * .5f;
            min = Vector2.Min(min, point);
            max = Vector2.Max(max, point);
        }
        return true;
    }

    private bool IsClear(EchoTrigger target, Vector3 point)
    {
        Vector3 delta = point - AimCamera.transform.position;
        int count = Physics.RaycastNonAlloc(AimCamera.transform.position, delta.normalized, hits,
            delta.magnitude, occlusionMask, QueryTriggerInteraction.Ignore);
        // A saturated buffer may have omitted an occluder, so don't claim visibility.
        if (count == hits.Length) return false;
        for (int i = 0; i < count; i++)
        {
            Transform hit = hits[i].transform;
            if (hit.IsChildOf(target.transform) || (playerRoot != null && hit.IsChildOf(playerRoot))) continue;
            return false;
        }
        return true;
    }
}
