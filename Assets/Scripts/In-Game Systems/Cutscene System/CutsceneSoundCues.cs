using UnityEngine;

// Sounds heard under a cutscene's black screen, each lined up with one paragraph, such as the steps up the
// stairwell while the player reads about climbing it. A cue plays once its paragraph starts to fade in,
// after its delay, through a 2D AudioSource on the same object; one object per level keeps each level's cues apart.
[RequireComponent(typeof(AudioSource))]
public sealed class CutsceneSoundCues : MonoBehaviour
{
    [System.Serializable]
    private class Cue
    {
        public string cutsceneId;
        [Min(0)] public int paragraph;   // its place in that cutscene, from 0
        public AudioClip clip;
        [Range(0f, 1f)] public float volume = 1f;
        [Min(0f)] public float delay;
    }

    [SerializeField] private CutsceneTextUI cutscene;
    [SerializeField] private Cue[] cues;

    private AudioSource source;

    private void Awake()
    {
        source = GetComponent<AudioSource>();
    }

    private void OnEnable()
    {
        cutscene.ParagraphShown += HandleParagraphShown;
    }

    private void OnDisable()
    {
        cutscene.ParagraphShown -= HandleParagraphShown;
        StopAllCoroutines();
    }

    private void HandleParagraphShown(string cutsceneId, int paragraph)
    {
        foreach (Cue cue in cues)
        {
            if (cue.cutsceneId == cutsceneId && cue.paragraph == paragraph && cue.clip != null)
                StartCoroutine(PlayAfter(cue));
        }
    }

    // Unscaled, like the cutscene itself.
    private System.Collections.IEnumerator PlayAfter(Cue cue)
    {
        if (cue.delay > 0f) yield return new WaitForSecondsRealtime(cue.delay);
        source.PlayOneShot(cue.clip, cue.volume);
    }
}
