using DG.Tweening;
using TMPro;
using UnityEngine;

// In-game chapter title in the middle of the screen, a small chapter line over the level name,
// styled after the opening's title. Show writes it in, holds and fades it out; the player keeps control.
public sealed class ChapterTitleUI : MonoBehaviour
{
    [Header("UI Refs")]
    [SerializeField] private CanvasGroup titleGroup;
    [SerializeField] private ChapterTitleWriter writer;
    [SerializeField] private TMP_Text chapterLabel;
    [SerializeField] private TMP_Text titleText;

    [Header("Timing")]
    [SerializeField] private float holdDuration = 2f;
    [SerializeField] private float fadeOutDuration = 1f;

    private Sequence showSequence;

    public bool IsShowing => showSequence != null;

    private void Awake()
    {
        titleGroup.alpha = 0f;
        titleGroup.gameObject.SetActive(false);
    }

    private void OnDestroy()
    {
        showSequence?.Kill();
    }

    public void Show(string chapter, string title)
    {
        chapterLabel.text = chapter;
        titleText.text = title;
        titleGroup.gameObject.SetActive(true);

        showSequence?.Kill();
        titleGroup.alpha = 1f;
        showSequence = DOTween.Sequence()
            .Append(writer.Write())
            .AppendInterval(holdDuration)
            .Append(titleGroup.DOFade(0f, fadeOutDuration).SetEase(Ease.InOutSine))
            .OnComplete(() =>
            {
                titleGroup.gameObject.SetActive(false);
                showSequence = null;
            });
    }
}
