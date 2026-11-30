using System.Collections;
using DG.Tweening;
using TMPro;
using UnityEngine;

// The handwritten note on an Echo photo. Restored from a save it is simply there. Dropped on the page by the player
// it arrives in steps: the note lands with a paper sound, the tape is pressed on with a sticking sound, then the
// writing appears from top left to bottom right while a pencil writes. Interrupted, as when the panel closes or the
// page turns, it jumps to the finished note.
public sealed class EchoNoteReveal : MonoBehaviour
{
    private const float NoteDelay = .2f;
    private const float NoteDuration = .25f;
    private const float NoteStartScale = 1.08f;
    private const float TapeDelay = .35f;
    private const float TapeDuration = .2f;
    private const float TapeStartScale = 1.25f;
    private const float WritingDelay = .25f;
    private const float CharactersPerSecond = 32f;

    private CanvasGroup note;
    private RectTransform tape;
    private TMP_Text writing;
    private Coroutine routine;

    public void Init(CanvasGroup noteGroup, RectTransform tapeRect, TMP_Text text)
    {
        note = noteGroup;
        tape = tapeRect;
        writing = text;
    }

    public void Play()
    {
        if (routine != null) StopCoroutine(routine);
        routine = StartCoroutine(Reveal());
    }

    private IEnumerator Reveal()
    {
        // Hidden in the same frame it is placed, before it is first drawn.
        note.alpha = 0f;
        tape.gameObject.SetActive(false);
        writing.maxVisibleCharacters = 0;

        yield return new WaitForSecondsRealtime(NoteDelay);
        UISoundPlayer.Play(UISound.PaperSlide);
        note.DOFade(1f, NoteDuration).SetEase(Ease.OutQuad).SetUpdate(true).SetTarget(this);
        transform.localScale = Vector3.one * NoteStartScale;
        transform.DOScale(1f, NoteDuration).SetEase(Ease.OutCubic).SetUpdate(true).SetTarget(this);

        yield return new WaitForSecondsRealtime(TapeDelay);
        UISoundPlayer.Play(UISound.TapeStick);
        tape.gameObject.SetActive(true);
        tape.localScale = Vector3.one * TapeStartScale;
        tape.DOScale(1f, TapeDuration).SetEase(Ease.OutBack, 1.5f).SetUpdate(true).SetTarget(this);

        yield return new WaitForSecondsRealtime(WritingDelay);
        writing.ForceMeshUpdate();
        int total = writing.textInfo.characterCount;
        UISoundPlayer.SetLoop(UISound.PencilLong, true);
        for (float time = 0f; writing.maxVisibleCharacters < total; time += Time.unscaledDeltaTime)
        {
            writing.maxVisibleCharacters = Mathf.Min(total, Mathf.FloorToInt(time * CharactersPerSecond));
            yield return null;
        }
        UISoundPlayer.SetLoop(UISound.PencilLong, false);
        routine = null;
    }

    private void OnDisable()
    {
        if (routine == null) return;
        StopCoroutine(routine);
        routine = null;
        UISoundPlayer.SetLoop(UISound.PencilLong, false);
        DOTween.Kill(this);
        note.alpha = 1f;
        transform.localScale = Vector3.one;
        tape.gameObject.SetActive(true);
        tape.localScale = Vector3.one;
        writing.maxVisibleCharacters = int.MaxValue;
    }
}
