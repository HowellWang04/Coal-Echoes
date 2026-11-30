using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.IO;

public class CameraPhotoAlbumUIManager : MonoBehaviour
{
    [Header("UI Component Refs")]
    [SerializeField] private Transform gridParent;
    [SerializeField] private GameObject thumbPrefab;
    [SerializeField] private Button prevButton;
    [SerializeField] private Button nextButton;
    [SerializeField] private TMP_Text pageText;
    [SerializeField] private CameraPhotoPreviewUIManager cameraPhotoPreviewUIManager;
    [SerializeField] private Toggle deleteModeToggle;
    [SerializeField] private Button deleteButton;
    [SerializeField] private Button deleteAllButton;

    [Header("Context Menu")]
    [SerializeField] private AlbumPhotoContextMenu contextMenu;

    [Header("Paging")]
    [SerializeField] private int pageSize = 32;

    [Header("Thumbnail Settings")]
    [SerializeField] private int thumbMaxSize = 512; // covers the 216-unit photo slot at 4K (canvas scale 2)

    private List<string> fileNames;
    private readonly List<GameObject> spawned = new();
    private int pageIndex = 0;
    private int currentPreviewIndex = -1;
    private readonly Dictionary<string, Texture2D> thumbCache = new();

    private bool isDeleteMode = false;
    private readonly HashSet<string> selectedForDeletion = new();

    private bool initialized = false;
    private UIAnimationScope uiAnimationScope;

    private void EnsureInitialized()
    {
        if (initialized) return;
        initialized = true;

        fileNames = CameraPhotoStorage.LoadManifest();

        if (prevButton != null) prevButton.onClick.AddListener(() => TurnPage(-1));
        if (nextButton != null) nextButton.onClick.AddListener(() => TurnPage(1));

        if (deleteModeToggle != null)
        {
            deleteModeToggle.isOn = false;
            deleteModeToggle.onValueChanged.AddListener(OnDeleteModeChanged);
        }
        if (deleteButton != null)
        {
            deleteButton.gameObject.SetActive(false);
            deleteButton.onClick.AddListener(OnDeleteConfirmed);
        }
        if (deleteAllButton != null)
        {
            deleteAllButton.gameObject.SetActive(false);
            deleteAllButton.onClick.AddListener(OnDeleteAllConfirmed);
        }
    }

    private void Awake()
    {
        uiAnimationScope = GetComponentInParent<UIAnimationScope>();
        EnsureInitialized();
        Refresh();
        GameSaveManager.SavesCleared += HandleSavesCleared;
    }

    private void OnDestroy()
    {
        GameSaveManager.SavesCleared -= HandleSavesCleared;
    }

    // A new game starts with an empty album.
    private void HandleSavesCleared()
    {
        foreach (var texture in thumbCache.Values) Destroy(texture);
        thumbCache.Clear();
        fileNames = new List<string>();
        selectedForDeletion.Clear();
        pageIndex = 0;
        Refresh();
    }

    private void Start()
    {
        StartCoroutine(PrewarmThumbnails());
    }

    public IEnumerator PrewarmThumbnails()
    {
        EnsureInitialized();
        foreach (var fileName in fileNames)
        {
            if (!thumbCache.ContainsKey(fileName))
                GetOrCreateThumbnail(fileName);
            yield return null;
        }
    }

    private void OnEnable()
    {
        EnsureInitialized();
        Refresh();
    }

    public void OnPanelClosed()
    {
        if (currentPreviewIndex != -1)
        {
            if (cameraPhotoPreviewUIManager != null) cameraPhotoPreviewUIManager.ClosePreview();
            currentPreviewIndex = -1;
        }
    }

    public bool HasPhoto(string fileName)
    {
        EnsureInitialized();
        return fileNames.Contains(fileName);
    }

    // fileName is null for camera shots. Story photos pass a fixed name so they are added once;
    // their texture must have Read/Write enabled.
    public string AddPhotoFromTexture(Texture2D fullResCopy, string fileName = null)
    {
        EnsureInitialized();
        if (fileName != null && fileNames.Contains(fileName)) return null;
        return AddSavedPhoto(() => CameraPhotoStorage.SavePhotoPng(fullResCopy, fileName), null);
    }

    // For a story photo whose PNG was encoded ahead of time: the bytes are written as they are and the thumbnail
    // is made from the texture itself, so nothing is encoded or decoded on the frame the photo is picked up.
    public string AddPhotoFromPng(byte[] png, Texture2D texture, string fileName)
    {
        EnsureInitialized();
        if (fileNames.Contains(fileName)) return null;
        return AddSavedPhoto(() => CameraPhotoStorage.SavePhotoPng(png, fileName), texture);
    }

    private string AddSavedPhoto(System.Func<string> save, Texture2D thumbnailSource)
    {
        string fileName;
        try
        {
            fileName = save();
            var updated = new List<string>(fileNames);
            updated.Insert(0, fileName);
            CameraPhotoStorage.SaveManifest(updated);
            fileNames = updated;
        }
        catch (System.Exception error) when (error is IOException || error is System.UnauthorizedAccessException)
        {
            Debug.LogError($"Could not save photo: {error.Message}");
            return null;
        }

        if (thumbnailSource != null) thumbCache[fileName] = MakeThumbnail(thumbnailSource, thumbMaxSize);
        pageIndex = 0;
        Refresh();

        return fileName;
    }

    private int TotalPages => Mathf.Max(1, Mathf.CeilToInt(fileNames.Count / (float)pageSize));

    public void TurnPage(int delta)
    {
        int target = Mathf.Clamp(pageIndex + delta, 0, TotalPages - 1);
        if (target == pageIndex) return;
        pageIndex = target;
        Refresh();
        UISoundPlayer.Play(UISound.PaperSlide);
    }

    public void Refresh()
    {
        Refresh(null);
    }

    private void Refresh(Dictionary<string, Vector3> reflowPositions)
    {
        if (uiAnimationScope == null)
            uiAnimationScope = GetComponentInParent<UIAnimationScope>();

        var gridLayout = gridParent.GetComponent<GridLayoutGroup>();
        gridLayout.enabled = true;

        foreach (var go in spawned)
        {
            go.SetActive(false);
            Destroy(go);
        }
        spawned.Clear();

        int start = pageIndex * pageSize;
        int end = Mathf.Min(start + pageSize, fileNames.Count);

        for (int i = start; i < end; i++)
        {
            int capturedIndex = i;
            string fileName = fileNames[i];

            Texture2D thumbTex = GetOrCreateThumbnail(fileName);
            if (thumbTex == null) continue;

            GameObject go = Instantiate(thumbPrefab, gridParent);
            spawned.Add(go);
            uiAnimationScope.RegisterButton(go.GetComponent<Button>());

            var item = go.GetComponent<PhotoThumbItem>();
            if (item != null)
            {
                int index = capturedIndex;
                string file = fileName;
                item.MatchFrameTo(file);

                if (isDeleteMode)
                {
                    item.Bind(thumbTex, fileName: file, contextMenu: contextMenu);
                    item.SetDeleteMode(true, selected =>
                    {
                        if (selected)
                            selectedForDeletion.Add(file);
                        else
                            selectedForDeletion.Remove(file);
                    });
                    item.SetSelected(selectedForDeletion.Contains(file));
                }
                else
                {
                    item.Bind(thumbTex, () => OpenPhotoFromThumbnail(index), file, contextMenu);
                    item.SetDeleteMode(false);
                }
            }

            if (EchoPhotoStorage.Load(fileName).Count > 0)
                go.GetComponent<EchoPhotoMark>().Show();
        }

        pageText.text = $"{pageIndex + 1} of {TotalPages}"; // the handwriting font's 1 looks like a slash
        if (prevButton != null) prevButton.interactable = pageIndex > 0;
        if (nextButton != null) nextButton.interactable = pageIndex < TotalPages - 1;

        if (reflowPositions != null)
            PlayReflowAnimations(reflowPositions, gridLayout);
    }

    private void PlayReflowAnimations(
        Dictionary<string, Vector3> reflowPositions,
        GridLayoutGroup gridLayout)
    {
        LayoutRebuilder.ForceRebuildLayoutImmediate(gridParent as RectTransform);
        gridLayout.enabled = false;

        if (spawned.Count == 0)
        {
            gridLayout.enabled = true;
            return;
        }

        int remaining = spawned.Count;
        void CompleteItem()
        {
            remaining--;
            if (remaining == 0)
            {
                gridLayout.enabled = true;
                LayoutRebuilder.ForceRebuildLayoutImmediate(gridParent as RectTransform);
            }
        }

        foreach (var go in spawned)
        {
            var item = go.GetComponent<PhotoThumbItem>();
            if (reflowPositions.TryGetValue(item.FileName, out var oldWorldPosition))
            {
                item.PlayReflowAnimation(
                    uiAnimationScope.AnimationProfile,
                    oldWorldPosition,
                    CompleteItem);
            }
            else
            {
                item.PlayReflowEnterAnimation(
                    uiAnimationScope.AnimationProfile,
                    CompleteItem);
            }
        }
    }

    private void OpenPhotoFromThumbnail(int index)
    {
        // Clicking the open photo closes it without telling the album, so ask the preview.
        if (currentPreviewIndex == index && cameraPhotoPreviewUIManager != null && cameraPhotoPreviewUIManager.IsOpen)
        {
            if (cameraPhotoPreviewUIManager != null) cameraPhotoPreviewUIManager.ClosePreview();
            currentPreviewIndex = -1;
            return;
        }

        string fileName = fileNames[index];
        Texture2D tex = CameraPhotoStorage.LoadTexture(fileName);
        if (tex == null) return;

        if (cameraPhotoPreviewUIManager != null)
            cameraPhotoPreviewUIManager.ShowPreviewFromThumbnail(tex, EchoPhotoStorage.Find(fileName)?.translations,
                PhotoThumbItem.IsOldPhoto(fileName) ? thumbPrefab.GetComponent<PhotoThumbItem>().OldPhotoFrame : null);
        currentPreviewIndex = index;
    }

    private Texture2D GetOrCreateThumbnail(string fileName)
    {
        if (thumbCache.TryGetValue(fileName, out var cached))
            return cached;

        Texture2D tex = CameraPhotoStorage.LoadTexture(fileName);
        if (tex == null) return null;

        Texture2D thumb = MakeThumbnail(tex, thumbMaxSize);
        Object.Destroy(tex);
        thumbCache[fileName] = thumb;
        return thumb;
    }

    private static Texture2D MakeThumbnail(Texture2D src, int maxSize)
    {
        int w = src.width, h = src.height;
        float scale = Mathf.Min(maxSize / (float)w, maxSize / (float)h, 1f);
        int tw = Mathf.Max(1, Mathf.RoundToInt(w * scale));
        int th = Mathf.Max(1, Mathf.RoundToInt(h * scale));

        RenderTexture prev = RenderTexture.active;

        // Halve in steps: each bilinear pass then averages 2x2 pixels. One big jump skips most pixels and looks jagged.
        Texture current = src;
        RenderTexture step = null;
        int cw = w, ch = h;
        while (cw / 2 >= tw && ch / 2 >= th)
        {
            cw /= 2;
            ch /= 2;
            RenderTexture next = RenderTexture.GetTemporary(cw, ch, 0);
            next.filterMode = FilterMode.Bilinear;
            Graphics.Blit(current, next);
            if (step != null) RenderTexture.ReleaseTemporary(step);
            step = next;
            current = next;
        }

        RenderTexture rt = RenderTexture.GetTemporary(tw, th, 0);
        Graphics.Blit(current, rt);
        if (step != null) RenderTexture.ReleaseTemporary(step);

        RenderTexture.active = rt;

        // The thumbnail is drawn smaller than it is stored, so it carries mipmaps to keep its edges clean.
        Texture2D dst = new Texture2D(tw, th, TextureFormat.RGB24, true) { filterMode = FilterMode.Trilinear };
        dst.ReadPixels(new Rect(0, 0, tw, th), 0, 0, false);
        dst.Apply(true);

        RenderTexture.active = prev;
        RenderTexture.ReleaseTemporary(rt);

        return dst;
    }

    private void OnDeleteModeChanged(bool on)
    {
        isDeleteMode = on;
        if (deleteButton != null) deleteButton.gameObject.SetActive(on);
        if (deleteAllButton != null) deleteAllButton.gameObject.SetActive(on);
        if (!on) selectedForDeletion.Clear();
        Refresh();
    }

    private void OnDeleteConfirmed()
    {
        if (selectedForDeletion.Count == 0) return;

        List<PhotoThumbItem> deletingItems = GetVisibleDeletingItems(false);
        Dictionary<string, Vector3> reflowPositions = CaptureRemainingItemPositions(false);
        var deletedTextures = new List<Texture2D>();

        foreach (string fileName in selectedForDeletion)
        {
            fileNames.Remove(fileName);

            if (thumbCache.TryGetValue(fileName, out var tex))
            {
                thumbCache.Remove(fileName);
                deletedTextures.Add(tex);
            }

            string path = Path.Combine(CameraPhotoStorage.PhotosDir, fileName);
            if (File.Exists(path)) File.Delete(path);
        }

        CameraPhotoStorage.SaveManifest(fileNames);
        selectedForDeletion.Clear();

        int totalPages = Mathf.Max(1, Mathf.CeilToInt(fileNames.Count / (float)pageSize));
        if (pageIndex >= totalPages) pageIndex = totalPages - 1;

        PlayDeleteAnimations(deletingItems, deletedTextures, reflowPositions);
    }

    private void OnDeleteAllConfirmed()
    {
        if (fileNames.Count == 0) return;

        List<PhotoThumbItem> deletingItems = GetVisibleDeletingItems(true);
        Dictionary<string, Vector3> reflowPositions = CaptureRemainingItemPositions(true);
        var deletedTextures = new List<Texture2D>();

        foreach (string fileName in fileNames)
        {
            if (thumbCache.TryGetValue(fileName, out var tex))
            {
                thumbCache.Remove(fileName);
                deletedTextures.Add(tex);
            }

            string path = Path.Combine(CameraPhotoStorage.PhotosDir, fileName);
            if (File.Exists(path)) File.Delete(path);
        }

        fileNames.Clear();
        selectedForDeletion.Clear();
        CameraPhotoStorage.SaveManifest(fileNames);

        pageIndex = 0;
        PlayDeleteAnimations(deletingItems, deletedTextures, reflowPositions);
    }

    private List<PhotoThumbItem> GetVisibleDeletingItems(bool deleteAll)
    {
        var items = new List<PhotoThumbItem>();
        foreach (var go in spawned)
        {
            var item = go.GetComponent<PhotoThumbItem>();
            if (deleteAll || selectedForDeletion.Contains(item.FileName))
                items.Add(item);
        }
        return items;
    }

    private Dictionary<string, Vector3> CaptureRemainingItemPositions(bool deleteAll)
    {
        var positions = new Dictionary<string, Vector3>();
        if (deleteAll) return positions;

        foreach (var go in spawned)
        {
            var item = go.GetComponent<PhotoThumbItem>();
            if (!selectedForDeletion.Contains(item.FileName))
                positions[item.FileName] = item.transform.position;
        }
        return positions;
    }

    private void PlayDeleteAnimations(
        List<PhotoThumbItem> items,
        List<Texture2D> textures,
        Dictionary<string, Vector3> reflowPositions)
    {
        void Finish()
        {
            foreach (var texture in textures)
                Object.Destroy(texture);
            Refresh(reflowPositions);
        }

        if (items.Count == 0)
        {
            Finish();
            return;
        }

        int remaining = items.Count;
        for (int i = 0; i < items.Count; i++)
        {
            items[i].PlayDeleteAnimation(
                uiAnimationScope.AnimationProfile,
                i * uiAnimationScope.AnimationProfile.photoDeleteStagger,
                () =>
                {
                    remaining--;
                    if (remaining == 0)
                        Finish();
                });
        }
    }
}
