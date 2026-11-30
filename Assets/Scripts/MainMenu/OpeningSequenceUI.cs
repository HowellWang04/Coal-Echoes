using System;
using System.Collections;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering.HighDefinition;

public sealed class OpeningSequenceUI : MonoBehaviour, IPointerClickHandler
{
    [Serializable]
    private class OpeningContent
    {
        public string[] paragraphs;
    }

    private enum Phase { Idle, Transition, Typing, WaitingForClick }

    [SerializeField] private TextAsset narration;
    [SerializeField] private Camera openingCamera;
    [SerializeField] private Camera playerCamera;
    [SerializeField] private RectTransform textArea;
    [SerializeField] private CanvasGroup textGroup;
    [SerializeField] private TMP_Text bodyText;
    [SerializeField] private RectTransform continueArrow;
    [SerializeField] private UnityEngine.UI.Image backdrop;
    [SerializeField] private RectTransform topBar;
    [SerializeField] private RectTransform bottomBar;
    [SerializeField] private CanvasGroup chapterTitle;
    [SerializeField] private ChapterTitleWriter chapterTitleWriter;
    [SerializeField] private OpeningSceneState sceneState;
    [SerializeField] private MenuAmbience ambience;
    [SerializeField] private OpeningSkyMotion skyMotion;

    private const float NormalSpeed = 32f;
    private const float AcceleratedSpeed = 128f;
    private const float CameraDuration = 1.5f;
    // The menu camera sits inside a cableway tower; tilting up and to the left keeps the tower top
    // and its cable out of frame, and the sky it ends on also hides the jump to the player.
    private const float SkyPitch = -65f;
    private const float SkyYawOffset = -45f;
    private const float TextFadeDuration = 0.35f;
    private const float CinemaAspect = 2.39f;
    private const float ChapterTitleHold = 2f;
    private const float ChapterTitleFadeOut = 1f;

    private Phase phase;
    private float visibleCharacters;
    private bool accelerated;
    private bool advanceRequested;
    private Action onComplete;
    private Vector2 arrowPosition;
    private Tween cameraTween;
    private Tween textTween;
    private Tween backdropTween;
    private Tween arrowTween;
    private Tween letterboxTween;
    private Tween chapterTitleTween;

    public void Play(Action completed)
    {
        if (phase != Phase.Idle) return;

        onComplete = completed;
        phase = Phase.Transition;
        gameObject.SetActive(true);
        arrowPosition = continueArrow.anchoredPosition;
        continueArrow.gameObject.SetActive(false);
        textGroup.alpha = 0f;
        bodyText.maxVisibleCharacters = 0;
        var color = backdrop.color;
        color.a = 0f;
        backdrop.color = color;
        SetLetterboxHeight(0f);
        chapterTitle.alpha = 0f;
        StartCoroutine(PlayOpening());
    }

    private IEnumerator PlayOpening()
    {
        // The frame narrows to a cinema ratio while the camera tilts up, and widens again as control returns.
        var screen = ((RectTransform)transform).rect;
        float barHeight = Mathf.Max(0f, (screen.height - screen.width / CinemaAspect) * .5f);
        letterboxTween = TweenLetterbox(barHeight);
        var skyRotation = new Vector3(SkyPitch, openingCamera.transform.eulerAngles.y + SkyYawOffset, 0f);
        cameraTween = openingCamera.transform.DORotate(skyRotation, CameraDuration)
            .SetEase(Ease.InOutSine).SetUpdate(true);
        yield return cameraTween.WaitForCompletion(true);

        // Move between the separate menu and player locations while only sky is visible,
        // and bring back the present: the motorcycle, the closed gate and its chain.
        openingCamera.transform.position = playerCamera.transform.position;
        skyMotion.HideSand();
        sceneState.Restore();
        backdropTween = backdrop.DOFade(0.45f, TextFadeDuration).SetUpdate(true);
        var content = JsonUtility.FromJson<OpeningContent>(narration.text);
        for (int paragraphIndex = 0; paragraphIndex < content.paragraphs.Length; paragraphIndex++)
        {
            PrepareParagraph(content.paragraphs[paragraphIndex]);
            textTween = textGroup.DOFade(1f, TextFadeDuration).SetUpdate(true);
            yield return textTween.WaitForCompletion(true);
            phase = Phase.Typing;
            yield return new WaitUntil(() => advanceRequested);

            phase = Phase.Transition;
            arrowTween?.Kill();
            continueArrow.gameObject.SetActive(false);
            if (paragraphIndex == content.paragraphs.Length - 1)
                backdropTween = backdrop.DOFade(0f, TextFadeDuration).SetUpdate(true);
            textTween = textGroup.DOFade(0f, TextFadeDuration).SetUpdate(true);
            yield return textTween.WaitForCompletion(true);
        }

        openingCamera.GetComponent<HDAdditionalCameraData>().volumeLayerMask =
            playerCamera.GetComponent<HDAdditionalCameraData>().volumeLayerMask;
        ambience.Land();
        cameraTween = DOTween.Sequence()
            .Join(openingCamera.transform.DORotate(playerCamera.transform.eulerAngles, CameraDuration)
                .SetEase(Ease.InOutSine))
            .Join(openingCamera.DOFieldOfView(playerCamera.fieldOfView, CameraDuration)
                .SetEase(Ease.InOutSine))
            .Join(TweenLetterbox(0f))
            .SetUpdate(true);
        var sandTween = skyMotion.ReturnSand(CameraDuration);
        if (sandTween != null) ((Sequence)cameraTween).Join(sandTween.SetEase(Ease.InOutSine));

        // The chapter title is written in as the frame widens, holds, then fades before control returns.
        chapterTitleTween = chapterTitleWriter.Write().SetUpdate(true);
        chapterTitle.alpha = 1f;
        yield return cameraTween.WaitForCompletion(true);
        yield return chapterTitleTween.WaitForCompletion(true);
        yield return new WaitForSecondsRealtime(ChapterTitleHold);
        chapterTitleTween = chapterTitle.DOFade(0f, ChapterTitleFadeOut).SetEase(Ease.InOutSine).SetUpdate(true);
        yield return chapterTitleTween.WaitForCompletion(true);

        phase = Phase.Idle;
        var completed = onComplete;
        onComplete = null;
        completed?.Invoke();
    }

    private Tween TweenLetterbox(float height)
    {
        letterboxTween?.Kill();
        return DOTween.To(() => topBar.sizeDelta.y, SetLetterboxHeight, height, CameraDuration)
            .SetEase(Ease.InOutSine).SetUpdate(true);
    }

    private void SetLetterboxHeight(float height)
    {
        topBar.sizeDelta = new Vector2(0f, height);
        bottomBar.sizeDelta = new Vector2(0f, height);
    }

    private void PrepareParagraph(string paragraph)
    {
        phase = Phase.Transition;
        accelerated = false;
        advanceRequested = false;
        visibleCharacters = 0f;
        bodyText.text = paragraph;
        bodyText.maxVisibleCharacters = 0;
        BalancedTextWrap.Apply(bodyText);
        continueArrow.anchoredPosition = arrowPosition;
    }

    private void Update()
    {
        RevealText(Time.unscaledDeltaTime);
    }

    private void RevealText(float deltaTime)
    {
        if (phase != Phase.Typing) return;

        visibleCharacters += deltaTime * (accelerated ? AcceleratedSpeed : NormalSpeed);
        int total = bodyText.textInfo.characterCount;
        bodyText.maxVisibleCharacters = Mathf.Min(Mathf.FloorToInt(visibleCharacters), total);
        if (bodyText.maxVisibleCharacters < total) return;

        phase = Phase.WaitingForClick;
        continueArrow.gameObject.SetActive(true);
        arrowTween = continueArrow.DOAnchorPosY(arrowPosition.y - 7f, 0.6f)
            .SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo).SetUpdate(true);
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left) return;
        if (!RectTransformUtility.RectangleContainsScreenPoint(
                textArea, eventData.position, eventData.pressEventCamera)) return;

        if (phase == Phase.Typing)
            accelerated = true;
        else if (phase == Phase.WaitingForClick && !advanceRequested)
        {
            advanceRequested = true;
            UISoundPlayer.Play(UISound.PaperSlide);
        }
    }

    private void OnDisable()
    {
        StopAllCoroutines();
        cameraTween?.Kill();
        textTween?.Kill();
        backdropTween?.Kill();
        arrowTween?.Kill();
        letterboxTween?.Kill();
        chapterTitleTween?.Kill();
        // The newspaper that owns the sky motion is already off by now, so the sand is put back from here.
        skyMotion.ShowSand();
        phase = Phase.Idle;
        onComplete = null;
    }
}
