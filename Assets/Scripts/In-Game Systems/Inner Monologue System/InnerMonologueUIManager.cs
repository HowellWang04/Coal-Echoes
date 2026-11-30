using System;
using System.Collections;
using System.Collections.Generic;
using Controller.FinalCharacterController;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

[Serializable]
public class MonologueLineData
{
    public string id;
    public string text;
}

[Serializable]
public class MonologueContent
{
    public MonologueLineData[] lines;
}

// Inner monologue subtitle at the bottom of the screen. Play(id) queues a line from the JSON;
// each id plays once per save (GameProgress). Read like the cutscene text: the line types out, a left click
// speeds it up, and once it is all there an arrow bobs after it and a click moves on to the next line, or puts
// the last one away. Nothing moves on by itself. From the moment a line shows until the last one is clicked away
// the player is held: no moving, looking or other actions, and clicks never reach the Player's Panel.
// Lines that arrive while one is showing wait their turn.
// A tool's use notice (UseNoticeUI) shows in the same spot and goes before any line still waiting.
public sealed class InnerMonologueUIManager : MonoBehaviour
{
    [Header("Content")]
    [SerializeField] private TextAsset monologueJson;
    [SerializeField] private UseNoticeUI useNotice;

    [Header("Object Refs")]
    [SerializeField] private PlayerInputProvider inputProvider;
    [SerializeField] private PlayerMovementManager playerMovement;

    [Header("UI Refs")]
    [SerializeField] private CanvasGroup subtitleGroup;
    [SerializeField] private TMP_Text bodyText;
    [SerializeField] private RectTransform thoughtIcon;
    [SerializeField] private RectTransform band;
    [SerializeField] private RectTransform continueArrow;
    [SerializeField] private GameObject clickBlocker;   // full screen, on only while the player is held

    [Header("Timing")]
    [SerializeField] private float charactersPerSecond = 55f;
    [SerializeField] private float acceleratedCharactersPerSecond = 220f;
    [SerializeField] private float fadeInDuration = 0.3f;
    [SerializeField] private float fadeOutDuration = 0.6f;

    [Header("Layout")]
    [SerializeField] private float iconGap = 14f;
    [SerializeField] private float arrowGap = 16f;
    [SerializeField] private Vector2 bandPadding = new(220f, 34f);

    private readonly Dictionary<string, string> textsById = new();
    private readonly HashSet<string> playedIds = new();
    private readonly Queue<string> queue = new();
    private readonly List<InputAction> heldActions = new();
    private Coroutine playRoutine;
    private Tween fadeTween;
    private Tween arrowTween;
    private bool holding;
    private bool previousAllowControl;

    // True while a line is showing or waiting; the hint popup holds its next hint until this clears.
    public bool IsBusy => playRoutine != null;
    // True only while a line is on screen; a use notice waits for this to clear.
    public bool IsShowingLine { get; private set; }
    // The id of the line on screen, or null; lets a level flow tick a task as a given line comes up.
    public string ShowingLineId { get; private set; }

    private void Awake()
    {
        foreach (var line in JsonUtility.FromJson<MonologueContent>(monologueJson.text).lines)
            textsById[line.id] = line.text;
        playedIds.UnionWith(GameProgress.PlayedMonologues);
        GameSaveManager.SavesCleared += playedIds.Clear;

        subtitleGroup.alpha = 0f;
        subtitleGroup.gameObject.SetActive(false);
        continueArrow.gameObject.SetActive(false);
        clickBlocker.SetActive(false);
    }

    private void OnDestroy()
    {
        GameSaveManager.SavesCleared -= playedIds.Clear;
        fadeTween?.Kill();
        arrowTween?.Kill();
    }

    // Safe to call every frame or from a UnityEvent: lines already played are ignored.
    public void Play(string id)
    {
        if (!textsById.ContainsKey(id))
        {
            Debug.LogWarning($"[InnerMonologue] No line with id {id} in {monologueJson.name}.");
            return;
        }
        if (!playedIds.Add(id)) return;
        GameProgress.MarkPlayed(id);

        queue.Enqueue(id);
        playRoutine ??= StartCoroutine(PlayQueue());
    }

    private IEnumerator PlayQueue()
    {
        while (queue.Count > 0)
        {
            yield return new WaitUntil(() => !useNotice.IsBusy);
            ShowingLineId = queue.Dequeue();
            yield return ShowLine(textsById[ShowingLineId]);
            ShowingLineId = null;
        }

        subtitleGroup.gameObject.SetActive(false);
        playRoutine = null;
    }

    private IEnumerator ShowLine(string text)
    {
        IsShowingLine = true;
        Hold();
        subtitleGroup.gameObject.SetActive(true);
        bodyText.text = text;
        bodyText.maxVisibleCharacters = int.MaxValue;
        BalancedTextWrap.Apply(bodyText);
        PlaceIconArrowAndBand();
        float arrowY = continueArrow.anchoredPosition.y;

        int total = bodyText.textInfo.characterCount;
        bodyText.maxVisibleCharacters = 0;
        fadeTween?.Kill();
        fadeTween = subtitleGroup.DOFade(1f, fadeInDuration).SetEase(Ease.OutQuad);

        // Clicks count from the next frame on, so the click that set the line off is not read here;
        // the typing loop also ends a frame after its last click, so that click does not move the line on.
        var advance = inputProvider.Controls.Monologue.Advance;
        yield return null;
        bool accelerated = false;
        float visible = 0f;
        while (visible < total)
        {
            if (advance.WasPressedThisFrame()) accelerated = true;
            visible += (accelerated ? acceleratedCharactersPerSecond : charactersPerSecond) * Time.deltaTime;
            bodyText.maxVisibleCharacters = Mathf.Min(total, Mathf.FloorToInt(visible));
            yield return null;
        }

        continueArrow.gameObject.SetActive(true);
        arrowTween = continueArrow.DOAnchorPosY(arrowY - 7f, 0.6f).SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo);
        yield return new WaitUntil(() => advance.WasPressedThisFrame());
        // The arrow stops where it is and fades out with the line; the next line places it again.
        arrowTween.Kill();

        // The player gets control back as the last line goes, not after it has faded.
        if (queue.Count == 0) Release();
        fadeTween?.Kill();
        fadeTween = subtitleGroup.DOFade(0f, fadeOutDuration).SetEase(Ease.InQuad);
        yield return fadeTween.WaitForCompletion();
        continueArrow.gameObject.SetActive(false);
        IsShowingLine = false;
    }

    // Each gameplay action that is on goes off, and only those come back on afterwards: the backpack
    // inspect view keeps a few of its own off, and turning the whole map back on would wake them.
    private void Hold()
    {
        if (holding) return;
        holding = true;
        previousAllowControl = playerMovement.AllowControl;
        playerMovement.SetPlayerMovementControl(false);
        foreach (var action in inputProvider.Controls.Gameplay.Get())
        {
            if (!action.enabled) continue;
            action.Disable();
            heldActions.Add(action);
        }
        clickBlocker.SetActive(true);
    }

    private void Release()
    {
        if (!holding) return;
        holding = false;
        playerMovement.SetPlayerMovementControl(previousAllowControl);
        foreach (var action in heldActions) action.Enable();
        heldActions.Clear();
        clickBlocker.SetActive(false);
    }

    // The icon sits left of the first line, the arrow right of the last, and the band covers the whole
    // text block; all are measured on the fully laid out text so they do not move while it types out.
    private void PlaceIconArrowAndBand()
    {
        var textInfo = bodyText.textInfo;
        var firstLine = textInfo.lineInfo[0];
        float left = textInfo.characterInfo[firstLine.firstCharacterIndex].bottomLeft.x;
        float middle = (firstLine.ascender + firstLine.descender) * 0.5f;
        float iconX = left - iconGap - thoughtIcon.rect.width * 0.5f;
        thoughtIcon.position = bodyText.rectTransform.TransformPoint(new Vector3(iconX, middle, 0f));

        var lastLine = textInfo.lineInfo[textInfo.lineCount - 1];
        float right = textInfo.characterInfo[lastLine.lastVisibleCharacterIndex].topRight.x;
        float lastMiddle = (lastLine.ascender + lastLine.descender) * 0.5f;
        float arrowX = right + arrowGap + continueArrow.rect.width * 0.5f;
        continueArrow.position = bodyText.rectTransform.TransformPoint(new Vector3(arrowX, lastMiddle, 0f));

        var bounds = bodyText.textBounds;
        band.position = bodyText.rectTransform.TransformPoint(bounds.center);
        band.sizeDelta = new Vector2(bounds.size.x + bandPadding.x * 2f, bounds.size.y + bandPadding.y * 2f);
    }
}
