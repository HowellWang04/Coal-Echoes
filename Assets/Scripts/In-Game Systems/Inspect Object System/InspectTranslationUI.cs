using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

// T translates the writing on an inspected sheet, such as the map in Room 207: the sheet turns square to the camera
// with the face in view upright and holds still, so the pointer can move over it, and the English for the words
// under the pointer shows beside it. While it lasts the T row reads as the way out and a line above the key
// hints says what the pointer does, so it is clear the sheet no longer turns. T again or putting the sheet down ends it. Lives on the inspect UI root,
// so it only runs while something is inspected.
public sealed class InspectTranslationUI : MonoBehaviour
{
    [SerializeField] private InspectUIManager inspectUI;
    [SerializeField] private PlayerInputProvider inputProvider;
    [SerializeField] private TranslationTip tip;
    [SerializeField] private GameObject translateHint;   // the T row under the item, only for sheets with a translation
    [SerializeField] private GameObject rotateHint;      // hidden while the sheet holds still
    [SerializeField] private TMP_Text translateLabel;    // the T row's label
    [SerializeField] private GameObject translatingNote; // the line above the key hints, shown while translating
    [SerializeField] private float turnDuration = 0.3f;

    private GameObject copy;
    private PaperTranslation paper;
    private InspectRotator rotator;
    private Tween turn;
    private bool translating;

    private void Update()
    {
        if (inspectUI.InspectedCopy != copy)
        {
            End();
            copy = inspectUI.InspectedCopy;
            paper = copy != null ? copy.GetComponent<PaperTranslation>() : null;
            rotator = copy != null ? copy.GetComponent<InspectRotator>() : null;
            translateHint.SetActive(paper != null);
        }
        if (paper == null) return;

        if (inputProvider.Controls.Gameplay.InspectTranslate.WasPressedThisFrame() && rotator.IsActive)
        {
            if (translating) End();
            else Begin();
        }
        if (!translating) return;

        Vector2 pointer = Mouse.current.position.ReadValue();
        string english = paper.FindEnglish(inspectUI.InspectCamera.ScreenPointToRay(pointer));
        if (english != null) tip.Show(english, pointer);
        else tip.Hide();
    }

    private void Begin()
    {
        translating = true;
        rotator.Locked = true;
        rotateHint.SetActive(false);
        translateLabel.text = "Stop Translating";
        translatingNote.SetActive(true);
        // The face's own axes line up with the camera's: it faces the camera with its writing upright.
        Transform cam = inspectUI.InspectCamera.transform;
        Transform face = paper.FaceSeenFrom(cam.position);
        turn = paper.transform.DORotateQuaternion(cam.rotation * Quaternion.Inverse(face.localRotation), turnDuration)
            .SetEase(Ease.InOutSine);
    }

    private void End()
    {
        if (!translating) return;
        translating = false;
        turn?.Kill();
        if (rotator != null) rotator.Locked = false;
        rotateHint.SetActive(true);
        translateLabel.text = "Translate";
        translatingNote.SetActive(false);
        tip.Hide();
    }

    // Putting the item down hides the inspect UI; the copy flying back is no longer turned here.
    private void OnDisable()
    {
        End();
        copy = null;
        paper = null;
        rotator = null;
        translateHint.SetActive(false);
    }
}
