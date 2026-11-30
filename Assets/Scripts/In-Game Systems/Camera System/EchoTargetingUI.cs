using TMPro;
using UnityEngine;
using DG.Tweening;

[DefaultExecutionOrder(1100)]
public class EchoTargetingUI : MonoBehaviour
{
    [SerializeField] private CameraSystemManager cameraSystemManager;
    [SerializeField] private EchoTargetDetector detector;
    [SerializeField] private EchoViewfinderGraphic fullscreenFrame;
    [SerializeField] private EchoViewfinderGraphic handheldFrame;
    // The dashed outline that shows where to put a sheet that must fill the frame, while one is in view, or the
    // subject of a stand-point echo with an aim guide, while the camera is on its spot.
    [SerializeField] private EchoFrameGuideGraphic frameGuide;
    // A second outline for a stand-point echo, round its subject where it is in the view right now. It moves as the
    // player turns, and lying on the first one is the aim; the far plant from the ridge is hard to see at night.
    [SerializeField] private EchoFrameGuideGraphic subjectGuide;
    [SerializeField] private float guideFadeDuration = .25f;
    // The moving outline sticks to the fixed one once every corner is within this share of the outline's short
    // side of its place, and the two read as one line; it comes unstuck only past the larger share, so the aim
    // has to pull away to break it. It jumps across with a little overshoot and the fixed outline swells as it
    // lands; coming unstuck, it springs out a little past where the subject really is and settles.
    [SerializeField] private float guideSnapDistance = .25f;
    [SerializeField] private float guideReleaseDistance = .45f;
    [SerializeField] private float guideSnapDuration = .22f;
    [SerializeField] private float guideReleaseDuration = .3f;
    [SerializeField] private float guideSnapSwell = .05f;
    [SerializeField] private Camera playerCamera;
    [SerializeField] private Transform handheldScreen;
    [SerializeField] private TMP_Text statusText;
    // Under the frame while a target that needs focus is framed but blurred, such as the map in Room 207.
    [SerializeField] private TMP_Text focusText;
    [SerializeField] private Color readyColor = new Color(1f, .8f, .2f, 1f);
    [SerializeField] private float discoveryExpansion = .06f;
    [SerializeField] private float expansionDuration = .18f;
    [SerializeField] private float statusFontHeightRatio = .05f;
    [SerializeField] private float statusTopMarginRatio = .025f;
    [SerializeField] private float focusFontHeightRatio = .035f;
    [Tooltip("An Echo dings again only after it has been out of the frame this long, so aim drifting over the frame edge stays quiet.")]
    [SerializeField] private float dingRearmDelay = 2f;

    private EchoTrigger dingTarget;
    private float dingTargetLastSeen = float.NegativeInfinity;
    private float discoveryProgress;
    private Sequence statusEntrance;
    private EchoTrigger shownTarget;
    private bool shownDiscovered;
    private float statusDrop;
    private float statusOpacity;
    private float statusRoll;
    private readonly Vector2[] guideOutline = new Vector2[4];
    private readonly Vector2[] subjectOutline = new Vector2[4];
    private float guideOpacity;
    private bool guideReady;
    private bool guideSnapped;
    // 0 while the moving outline is where the subject is, 1 once it lies on the fixed one.
    private float guideSnap;
    private float guideSwell;
    private Sequence guideSnapMotion;

    private void Awake() => HideImmediate();
    private void OnDisable() => HideImmediate();

    private void LateUpdate()
    {
        if (!detector.IsTakingAim) { HideImmediate(); return; }
        bool handheld = cameraSystemManager.CurrentViewMode == CameraViewMode.Handheld;
        EchoTrigger target = detector.CurrentTarget;
        discoveryProgress = Mathf.MoveTowards(discoveryProgress, target != null ? 1f : 0f,
            Time.unscaledDeltaTime / expansionDuration);
        float expansion = 1f + discoveryExpansion * (1f - Mathf.Pow(1f - discoveryProgress, 3f));
        fullscreenFrame.SetExpansion(expansion);
        handheldFrame.SetExpansion(expansion);
        if (handheld) handheldFrame.ProjectOntoScreen(playerCamera, handheldScreen);
        fullscreenFrame.gameObject.SetActive(!handheld);
        handheldFrame.gameObject.SetActive(handheld);
        Color frameColor = target != null ? readyColor : Color.white;
        fullscreenFrame.color = frameColor;
        handheldFrame.color = frameColor;
        UpdateFrameGuide(handheld);
        if (target != null)
        {
            bool discovered = EchoDiscoveryStorage.IsDiscovered(target);
            if (target != dingTarget || Time.unscaledTime - dingTargetLastSeen > dingRearmDelay)
                CameraSoundPlayer.Play(CameraSound.EchoReady);
            dingTarget = target;
            dingTargetLastSeen = Time.unscaledTime;
            if (shownTarget != target || shownDiscovered != discovered || !statusText.gameObject.activeSelf)
                ShowStatus(target, discovered);
            UpdateLabelLayout(statusText, handheld, statusTopMarginRatio + .05f - statusDrop, statusRoll, statusFontHeightRatio);
            Color textColor = readyColor;
            textColor.a *= statusOpacity;
            statusText.color = textColor;
        }
        else HideStatus();

        // The frame covers the middle 40 percent, so its bottom edge is 70 percent of the way down.
        bool blurred = detector.OutOfFocusTarget != null;
        focusText.gameObject.SetActive(blurred);
        if (blurred) UpdateLabelLayout(focusText, handheld, .7f + statusTopMarginRatio + .05f, 0f, focusFontHeightRatio);
    }

    // While a sheet that has to fill the frame, such as the Room 207 map, is in view: a dashed outline in the middle
    // of the frame shows where to put it. The outline is the size the sheet is in the view right now and does not
    // move with it, so the player brings the sheet into the outline. It turns yellow with the frame. Fullscreen
    // only, where the shutter works. A stand-point echo with an aim guide, such as the two photos from the ridge,
    // gets the same outline round its subject, where the stand point's aim puts it.
    private void UpdateFrameGuide(bool handheld)
    {
        bool show = false, showSubject = false;
        if (!handheld)
            foreach (var sheet in EchoTrigger.Active)
            {
                if (!detector.TryGetSheetPlacement(sheet, guideOutline)
                    && !detector.TryGetAimPlacement(sheet, guideOutline)) continue;
                guideReady = sheet == detector.CurrentTarget;
                show = true;
                showSubject = detector.TryGetAimPlacement(sheet, subjectOutline, true);
                if (showSubject) SnapSubjectGuide();
                frameGuide.SetOutline(guideOutline);
                if (showSubject) subjectGuide.SetOutline(subjectOutline);
                break;
            }
        if (!showSubject) ResetGuideSnap();
        guideOpacity = Mathf.MoveTowards(guideOpacity, show ? 1f : 0f, Time.unscaledDeltaTime / guideFadeDuration);
        frameGuide.gameObject.SetActive(guideOpacity > 0f);
        subjectGuide.gameObject.SetActive(showSubject && guideOpacity > 0f);
        Color guideColor = guideReady ? readyColor : Color.white;
        guideColor.a *= guideOpacity;
        frameGuide.color = guideColor;
        // Lying on the fixed outline, the moving one is not drawn: the two have become one line.
        guideColor.a *= 1f - Mathf.Clamp01(guideSnap);
        subjectGuide.color = guideColor;
    }

    // Sticks the moving outline to the fixed one while the aim is close, and lets go when it pulls away. Both
    // outlines are moved here to where they are drawn: the moving one part of the way across, the fixed one swollen.
    private void SnapSubjectGuide()
    {
        Vector2 view = ((RectTransform)transform).rect.size;
        var min = new Vector2(float.PositiveInfinity, float.PositiveInfinity);
        var max = new Vector2(float.NegativeInfinity, float.NegativeInfinity);
        Vector2 middle = Vector2.zero;
        float apart = 0f;
        for (int i = 0; i < 4; i++)
        {
            Vector2 corner = Vector2.Scale(guideOutline[i], view);
            min = Vector2.Min(min, corner);
            max = Vector2.Max(max, corner);
            middle += guideOutline[i] * .25f;
            apart = Mathf.Max(apart, Vector2.Scale(subjectOutline[i] - guideOutline[i], view).magnitude);
        }
        float reach = Mathf.Min(max.x - min.x, max.y - min.y) * (guideSnapped ? guideReleaseDistance : guideSnapDistance);
        if ((apart <= reach) != guideSnapped)
        {
            guideSnapped = !guideSnapped;
            guideSnapMotion?.Kill();
            guideSwell = 0f;
            guideSnapMotion = DOTween.Sequence().SetUpdate(true);
            if (guideSnapped)
                guideSnapMotion
                    .Append(DOTween.To(() => guideSnap, value => guideSnap = value, 1f, guideSnapDuration).SetEase(Ease.OutBack, 2f))
                    .Insert(guideSnapDuration * .5f, DOTween.To(() => guideSwell, value => guideSwell = value, guideSnapSwell, guideSnapDuration * .5f).SetEase(Ease.OutQuad))
                    .Append(DOTween.To(() => guideSwell, value => guideSwell = value, 0f, guideSnapDuration * 1.2f).SetEase(Ease.OutBack, 2.5f));
            else
                guideSnapMotion
                    .Append(DOTween.To(() => guideSnap, value => guideSnap = value, 0f, guideReleaseDuration).SetEase(Ease.OutBack, 3f));
        }
        for (int i = 0; i < 4; i++)
        {
            subjectOutline[i] = Vector2.LerpUnclamped(subjectOutline[i], guideOutline[i], guideSnap);
            guideOutline[i] = middle + (guideOutline[i] - middle) * (1f + guideSwell);
        }
    }

    private void ResetGuideSnap()
    {
        guideSnapMotion?.Kill();
        guideSnapMotion = null;
        guideSnapped = false;
        guideSnap = 0f;
        guideSwell = 0f;
    }

    private void ShowStatus(EchoTrigger target, bool discovered)
    {
        statusEntrance?.Kill();
        shownTarget = target;
        shownDiscovered = discovered;
        statusText.text = discovered ? "Discovered Echo" : "Undiscovered Echo";
        statusText.gameObject.SetActive(true);
        statusDrop = .05f;
        statusOpacity = 0f;
        statusRoll = -1.5f;
        // Position settles with a small overshoot; the softer rotation finishes a moment later.
        statusEntrance = DOTween.Sequence()
            .Join(DOTween.To(() => statusDrop, value => statusDrop = value, 0f, .42f).SetEase(Ease.OutBack, 1.25f))
            .Join(DOTween.To(() => statusOpacity, value => statusOpacity = value, 1f, .16f).SetEase(Ease.OutQuad))
            .Join(DOTween.To(() => statusRoll, value => statusRoll = value, 0f, .48f).SetEase(Ease.OutBack, 1.4f))
            .SetUpdate(true)
            .OnComplete(() => statusEntrance = null);
    }

    // Places a label fromTop of the view's height below its top edge.
    private void UpdateLabelLayout(TMP_Text text, bool handheld, float fromTop, float roll, float fontHeightRatio)
    {
        RectTransform area = (RectTransform)transform;
        Vector2 top = new Vector2(area.rect.center.x, area.rect.yMax);
        Vector2 down = Vector2.down;
        float width = area.rect.width;
        float height = area.rect.height;
        float angle = 0f;
        if (handheld)
        {
            top = ProjectScreenPoint(new Vector3(0, .5f, 0), area);
            Vector2 bottom = ProjectScreenPoint(new Vector3(0, -.5f, 0), area);
            Vector2 left = ProjectScreenPoint(new Vector3(-.5f, .5f, 0), area);
            Vector2 right = ProjectScreenPoint(new Vector3(.5f, .5f, 0), area);
            down = (bottom - top).normalized;
            height = Vector2.Distance(top, bottom);
            width = Vector2.Distance(left, right);
            angle = Mathf.Atan2(right.y - left.y, right.x - left.x) * Mathf.Rad2Deg;
        }
        RectTransform label = text.rectTransform;
        label.anchoredPosition = top + down * height * fromTop;
        label.sizeDelta = new Vector2(width * .9f, height * .1f);
        label.localRotation = Quaternion.Euler(0, 0, angle + roll);
        text.fontSize = height * fontHeightRatio;
    }

    private Vector2 ProjectScreenPoint(Vector3 point, RectTransform area)
    {
        Vector3 pixel = playerCamera.WorldToScreenPoint(handheldScreen.TransformPoint(point));
        RectTransformUtility.ScreenPointToLocalPointInRectangle(area, pixel, null, out Vector2 local);
        return local;
    }

    private void HideStatus()
    {
        statusEntrance?.Kill();
        statusEntrance = null;
        shownTarget = null;
        if (statusText != null) statusText.gameObject.SetActive(false);
    }

    public void HideImmediate()
    {
        discoveryProgress = 0f;
        guideOpacity = 0f;
        ResetGuideSnap();
        if (frameGuide != null) frameGuide.gameObject.SetActive(false);
        if (subjectGuide != null) subjectGuide.gameObject.SetActive(false);
        if (fullscreenFrame != null) fullscreenFrame.gameObject.SetActive(false);
        if (handheldFrame != null) handheldFrame.gameObject.SetActive(false);
        if (focusText != null) focusText.gameObject.SetActive(false);
        HideStatus();
    }
}
