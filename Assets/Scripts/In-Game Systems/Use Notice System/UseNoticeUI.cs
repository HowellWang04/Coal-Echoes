using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;

// Bottom-centre line after a backpack tool is used at an ItemUsePoint, such as "Chain cut".
// It shows where the inner monologue subtitle does, so the two take turns: a notice waits for
// the line on screen to finish, and lines played while a notice is up or waiting, such as M1.10
// from the gate chain's onUsed, wait until it has faded out. Restored use points raise nothing.
public sealed class UseNoticeUI : MonoBehaviour
{
    [SerializeField] private InnerMonologueUIManager monologue;

    [Header("UI Refs")]
    [SerializeField] private CanvasGroup noticeGroup;
    [SerializeField] private TMP_Text noticeText;

    [Header("Timing")]
    [SerializeField] private float fadeInDuration = 0.3f;
    [SerializeField] private float holdDuration = 1.6f;
    [SerializeField] private float fadeOutDuration = 0.5f;

    private readonly Queue<string> queue = new();
    private Coroutine showRoutine;
    private Tween fadeTween;

    // True while a notice is showing or waiting; inner monologue lines hold until this clears.
    public bool IsBusy => showRoutine != null;

    private void Awake()
    {
        ItemUsePoint.OnToolUsed += Show;
        noticeGroup.alpha = 0f;
        noticeGroup.gameObject.SetActive(false);
    }

    private void OnDestroy()
    {
        ItemUsePoint.OnToolUsed -= Show;
        fadeTween?.Kill();
    }

    private void Show(string text)
    {
        queue.Enqueue(text);
        showRoutine ??= StartCoroutine(ShowQueue());
    }

    private IEnumerator ShowQueue()
    {
        while (queue.Count > 0)
        {
            yield return new WaitUntil(() => !monologue.IsShowingLine);

            noticeGroup.gameObject.SetActive(true);
            noticeText.text = queue.Dequeue();
            fadeTween?.Kill();
            fadeTween = noticeGroup.DOFade(1f, fadeInDuration).SetEase(Ease.OutQuad);
            yield return new WaitForSeconds(fadeInDuration + holdDuration);

            fadeTween = noticeGroup.DOFade(0f, fadeOutDuration).SetEase(Ease.InQuad);
            yield return fadeTween.WaitForCompletion();
        }

        noticeGroup.gameObject.SetActive(false);
        showRoutine = null;
    }
}
