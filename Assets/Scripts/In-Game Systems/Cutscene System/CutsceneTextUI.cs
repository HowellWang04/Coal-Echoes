using System;
using System.Collections;
using System.Collections.Generic;
using Controller.FinalCharacterController;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Black-screen cutscene text between places, such as going into Room 207 and out again.
// Play(id) fades the screen to black, calls onBlack once so the caller can move the player,
// then shows the cutscene's paragraphs from the JSON in the middle of the screen, read like the opening:
// typing out, a click speeds it up, a click moves on, no skipping. After the last one the screen
// fades back in and onFinished is called. Input is locked throughout the way the main menu locks it,
// and put back as it was before. Given several ids, their paragraphs are read on one after another
// in the same black screen, such as leaving the dormitory straight into level 3's opening.
// PlayUnderSky shows a cutscene over the scene instead, such as the ending on the ridge: the view tilts up to the sky
// the way the opening's does, a dim veil stands in for the black, and the view comes back down as the veil lifts.
public sealed class CutsceneTextUI : MonoBehaviour, IPointerClickHandler
{
    [Serializable]
    private class CutsceneData
    {
        public string id;
        public string[] paragraphs;
    }

    [Serializable]
    private class CutsceneContent
    {
        public CutsceneData[] cutscenes;
    }

    private enum Phase { Idle, Transition, Typing, WaitingForClick }

    [Header("Content")]
    [SerializeField] private TextAsset cutsceneJson;

    [Header("Object Refs")]
    [SerializeField] private PlayerInputProvider inputProvider;
    [SerializeField] private PlayerMovementManager playerMovement;
    [SerializeField] private UseNoticeUI useNotice;
    [SerializeField] private InnerMonologueUIManager monologue;

    [Header("UI Refs")]
    [SerializeField] private Image backdrop;
    [SerializeField] private RectTransform textArea;
    [SerializeField] private CanvasGroup textGroup;
    [SerializeField] private TMP_Text bodyText;
    [SerializeField] private RectTransform continueArrow;

    [Header("Timing")]
    [SerializeField] private float screenFadeDuration = 1f;

    // Reading speeds and the paragraph fade are the opening's, so both read the same.
    private const float NormalSpeed = 32f;
    private const float AcceleratedSpeed = 128f;
    private const float TextFadeDuration = 0.35f;
    // The opening's tilt to the sky and the veil its text sits on.
    private const float SkyPitch = -65f;
    private const float SkyTiltDuration = 1.5f;
    private const float SkyVeilAlpha = 0.45f;

    private Phase phase;
    private float visibleCharacters;
    private bool accelerated;
    private bool advanceRequested;
    private Vector2 arrowPosition;
    private Tween backdropTween;
    private Tween textTween;
    private Tween arrowTween;
    private Tween tiltTween;
    private bool underSky;

    private bool previousAllowControl;
    private bool previousGameplayEnabled;
    private CursorLockMode previousCursorLock;
    private bool previousCursorVisible;

    // The hint popup holds its next hint until this clears.
    public bool IsPlaying => phase != Phase.Idle;
    // Each paragraph as it starts to fade in: its cutscene's id and its place in that cutscene, from 0.
    // Sounds under the black screen, such as steps on the stairs, are lined up with it by CutsceneSoundCues.
    public event Action<string, int> ParagraphShown;

    private void Awake()
    {
        arrowPosition = continueArrow.anchoredPosition;
        backdrop.gameObject.SetActive(false);
        textGroup.gameObject.SetActive(false);
    }

    // Only the fade to black and back, with no text, for a jump within one place, such as the first skip on the
    // cableway ride.
    public void Blink(Action onBlack, Action onFinished)
    {
        if (phase != Phase.Idle) return;
        phase = Phase.Transition;
        LockInput();
        StartCoroutine(PlayCutscene(Array.Empty<string>(), Array.Empty<(string, int)>(), onBlack, onFinished));
    }

    public void Play(string cutsceneId, Action onBlack, Action onFinished) =>
        Play(new[] { cutsceneId }, onBlack, onFinished);

    public void PlayUnderSky(string cutsceneId, Action onFinished) =>
        Play(new[] { cutsceneId }, null, onFinished, true);

    public void Play(string[] cutsceneIds, Action onBlack, Action onFinished) =>
        Play(cutsceneIds, onBlack, onFinished, false);

    private void Play(string[] cutsceneIds, Action onBlack, Action onFinished, bool skyView)
    {
        if (phase != Phase.Idle) return;

        var cutscenes = JsonUtility.FromJson<CutsceneContent>(cutsceneJson.text).cutscenes;
        var paragraphs = new List<string>();
        var sources = new List<(string id, int index)>();
        foreach (string cutsceneId in cutsceneIds)
        {
            var cutscene = Array.Find(cutscenes, data => data.id == cutsceneId);
            if (cutscene == null)
            {
                Debug.LogWarning($"[Cutscene] No cutscene with id {cutsceneId} in {cutsceneJson.name}.");
                return;
            }
            paragraphs.AddRange(cutscene.paragraphs);
            for (int i = 0; i < cutscene.paragraphs.Length; i++) sources.Add((cutsceneId, i));
        }

        phase = Phase.Transition;
        underSky = skyView;
        LockInput();
        StartCoroutine(PlayCutscene(paragraphs.ToArray(), sources.ToArray(), onBlack, onFinished));
    }

    private IEnumerator PlayCutscene(string[] paragraphs, (string id, int index)[] sources,
        Action onBlack, Action onFinished)
    {
        // Bottom-centre text still going, such as the "Dormitory unlocked" notice, finishes before the screen goes dark.
        yield return new WaitUntil(() => !useNotice.IsBusy && !monologue.IsBusy);

        backdrop.gameObject.SetActive(true);
        SetBackdropAlpha(0f);
        float returnPitch = playerMovement.Pitch;
        if (underSky)
        {
            backdropTween = backdrop.DOFade(SkyVeilAlpha, SkyTiltDuration).SetEase(Ease.InOutSine).SetUpdate(true);
            tiltTween = playerMovement.TweenPitch(SkyPitch, SkyTiltDuration).SetEase(Ease.InOutSine).SetUpdate(true);
            yield return tiltTween.WaitForCompletion(true);
        }
        else
        {
            backdropTween = backdrop.DOFade(1f, screenFadeDuration).SetEase(Ease.InOutSine).SetUpdate(true);
            yield return backdropTween.WaitForCompletion(true);
        }
        onBlack?.Invoke();

        // The cursor is free only on the black screen, to click the text.
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        textGroup.gameObject.SetActive(true);
        textGroup.alpha = 0f;
        continueArrow.gameObject.SetActive(false);
        for (int p = 0; p < paragraphs.Length; p++)
        {
            PrepareParagraph(paragraphs[p]);
            ParagraphShown?.Invoke(sources[p].id, sources[p].index);
            textTween = textGroup.DOFade(1f, TextFadeDuration).SetUpdate(true);
            yield return textTween.WaitForCompletion(true);
            phase = Phase.Typing;
            yield return new WaitUntil(() => advanceRequested);

            phase = Phase.Transition;
            arrowTween?.Kill();
            continueArrow.gameObject.SetActive(false);
            textTween = textGroup.DOFade(0f, TextFadeDuration).SetUpdate(true);
            yield return textTween.WaitForCompletion(true);
        }
        textGroup.gameObject.SetActive(false);
        Cursor.lockState = previousCursorLock;
        Cursor.visible = previousCursorVisible;

        if (underSky)
        {
            backdropTween = backdrop.DOFade(0f, SkyTiltDuration).SetEase(Ease.InOutSine).SetUpdate(true);
            tiltTween = playerMovement.TweenPitch(returnPitch, SkyTiltDuration).SetEase(Ease.InOutSine).SetUpdate(true);
            yield return tiltTween.WaitForCompletion(true);
        }
        else
        {
            backdropTween = backdrop.DOFade(0f, screenFadeDuration).SetEase(Ease.InOutSine).SetUpdate(true);
            yield return backdropTween.WaitForCompletion(true);
        }
        backdrop.gameObject.SetActive(false);

        phase = Phase.Idle;
        RestoreInput();
        onFinished?.Invoke();
    }

    // Like MainMenuUIManager: no gameplay actions or movement until the cutscene is over.
    private void LockInput()
    {
        previousAllowControl = playerMovement.AllowControl;
        previousGameplayEnabled = inputProvider.Controls.Gameplay.enabled;
        previousCursorLock = Cursor.lockState;
        previousCursorVisible = Cursor.visible;

        inputProvider.Controls.Gameplay.Disable();
        playerMovement.SetPlayerMovementControl(false);
        EventSystem.current.SetSelectedGameObject(null);
    }

    private void RestoreInput()
    {
        playerMovement.SetPlayerMovementControl(previousAllowControl);
        if (previousGameplayEnabled) inputProvider.Controls.Gameplay.Enable();
    }

    private void SetBackdropAlpha(float alpha)
    {
        var color = backdrop.color;
        color.a = alpha;
        backdrop.color = color;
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
        backdropTween?.Kill();
        textTween?.Kill();
        arrowTween?.Kill();
        tiltTween?.Kill();
        phase = Phase.Idle;
    }
}
