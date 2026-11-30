using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public sealed class CameraPhotoPreviewUIManager : MonoBehaviour
{
    private enum PreviewMode { None, Capture, Thumbnail }

    [Header("Preview UI")]
    [SerializeField] private Image photoDisplayArea;
    [SerializeField] private GameObject photoFrame;
    [SerializeField] private Button photoClickArea;
    [SerializeField] private Image frameOverlay;
    [SerializeField] private GameObject albumDim;   // darkens the whole screen behind a photo opened from the album
    [SerializeField] private CanvasGroup frameGroup; // on photoFrame; fades a photo opened from the album in and out together with albumDim
    [SerializeField] private float albumFadeDuration = 0.2f;

    [Header("Animation")]
    [SerializeField] private Animator photoFadingAnimation;
    [SerializeField] private string fadeAnimStateName = "PhotoFadeAnimation";

    [Header("Translation")]
    // Hovering writing in an album photo of a sheet, such as the map in Room 207, shows its English.
    [SerializeField] private TranslationTip translationTip;

    private PreviewMode currentMode = PreviewMode.None;
    public bool IsOpen => currentMode != PreviewMode.None;
    private List<PhotoTranslationSpot> translations;
    private Sprite printFrame;
    private Tween fadeTween;

    private void Awake()
    {
        if (frameOverlay != null) printFrame = frameOverlay.sprite;
        HidePreviewImmediate();
        if (photoClickArea != null)
            photoClickArea.onClick.AddListener(OnPhotoClicked);
    }

    public void ShowCapturedPreview(Texture2D texture)
    {
        currentMode = PreviewMode.Capture;
        ApplyTexture(texture);
        SetFrame(null, false);
        SetPreviewVisible(true);

        if (photoFadingAnimation != null && !string.IsNullOrEmpty(fadeAnimStateName))
            photoFadingAnimation.Play(fadeAnimStateName);
    }

    // frame is null for the player's own photos, which keep the modern print.
    public void ShowPreviewFromThumbnail(Texture2D texture, List<PhotoTranslationSpot> photoTranslations = null, Sprite frame = null)
    {
        currentMode = PreviewMode.Thumbnail;
        translations = photoTranslations;
        ApplyTexture(texture);
        SetFrame(frame, true);
        SetPreviewVisible(true);
        FadeFrame(0f, 1f);
    }

    private void SetFrame(Sprite frame, bool dimAlbum)
    {
        if (frameOverlay != null) frameOverlay.sprite = frame != null ? frame : printFrame;
        if (albumDim != null) albumDim.SetActive(dimAlbum);
        if (dimAlbum && albumDim != null) CoverScreen();
    }

    // Like inspecting an item, the dim covers the whole screen, tabs and panel edges included.
    private void CoverScreen()
    {
        var dim = (RectTransform)albumDim.transform;
        var parent = (RectTransform)dim.parent;
        var corners = new Vector3[4];
        ((RectTransform)dim.GetComponentInParent<Canvas>().rootCanvas.transform).GetWorldCorners(corners);
        Vector2 min = parent.InverseTransformPoint(corners[0]);
        Vector2 max = parent.InverseTransformPoint(corners[2]);
        dim.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, max.x - min.x);
        dim.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, max.y - min.y);
        dim.localPosition = min + Vector2.Scale(max - min, dim.pivot);
    }

    // The dim sits inside the photo's button, which shrinks a little while pressed, so it is refitted after the tween.
    private void LateUpdate()
    {
        if (albumDim != null && albumDim.activeSelf) CoverScreen();
    }

    private void Update()
    {
        if (currentMode != PreviewMode.Thumbnail || translations == null || translations.Count == 0) return;

        // The photo fills the display area, so the pointer's place in that rect is its place in the photo.
        Vector2 pointer = Mouse.current.position.ReadValue();
        RectTransform area = photoDisplayArea.rectTransform;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(area, pointer, null, out Vector2 local);
        Rect rect = area.rect;
        Vector2 inPhoto = (local - rect.min) / rect.size;
        foreach (var spot in translations)
        {
            if (!PaperTranslation.Contains(spot.corners, inPhoto)) continue;
            translationTip.Show(spot.english, pointer);
            return;
        }
        translationTip.Hide();
    }

    public void ClosePreview()
    {
        if (currentMode == PreviewMode.None) return;
        if (currentMode != PreviewMode.Thumbnail || frameGroup == null)
        {
            HidePreviewImmediate();
            return;
        }

        currentMode = PreviewMode.None;
        translations = null;
        translationTip.Hide();
        FadeFrame(1f, 0f).OnComplete(() => SetPreviewVisible(false));
    }
    private void OnPhotoClicked()
    {
        if (currentMode == PreviewMode.Thumbnail)
            ClosePreview();
    }
    public void HidePreviewImmediate()
    {
        currentMode = PreviewMode.None;
        translations = null;
        translationTip.Hide();
        SetPreviewVisible(false);
    }

    // Unscaled, so it still runs while the panel has the game paused.
    private Tween FadeFrame(float from, float to)
    {
        fadeTween?.Kill();
        if (frameGroup == null) return null;
        frameGroup.alpha = from;
        frameGroup.blocksRaycasts = to > 0f;   // a fading-out photo lets clicks through to the thumbnails
        fadeTween = frameGroup.DOFade(to, albumFadeDuration).SetEase(Ease.OutSine).SetUpdate(true);
        return fadeTween;
    }

    private void ApplyTexture(Texture2D texture)
    {
        if (photoDisplayArea == null || texture == null) return;

        var sprite = Sprite.Create(
            texture,
            new Rect(0, 0, texture.width, texture.height),
            new Vector2(0.5f, 0.5f),
            100f
        );
        photoDisplayArea.sprite = sprite;
    }

    private void SetPreviewVisible(bool on)
    {
        if (!on || currentMode == PreviewMode.Capture)
        {
            fadeTween?.Kill();
            if (frameGroup != null) { frameGroup.alpha = 1f; frameGroup.blocksRaycasts = true; }
        }
        gameObject.SetActive(on);
        if (photoFrame != null) photoFrame.SetActive(on);
    }
}
