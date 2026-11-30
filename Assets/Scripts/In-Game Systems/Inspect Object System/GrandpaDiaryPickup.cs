using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Events;

// The motorcycle's storage box. One F press hands over Grandpa's Diary, the Group Photo
// (into the Photo Album) and the Lock Pick (into the backpack), and each new one gets a
// pickup notice in that order. It stays available until all three are collected, so saves
// that already had the diary can still pick up the rest.
// Encoding the Group Photo as a PNG takes about a tenth of a second, long enough to freeze the frame F is pressed
// on, so it is encoded off the main thread before the player can reach the box.
public sealed class GrandpaDiaryPickup : MonoBehaviour
{
    [SerializeField] private Transform promptAnchor;
    [SerializeField] private BackpackItemDefinition lockPick;
    [SerializeField] private Texture2D groupPhoto;   // needs Read/Write for the album to save it
    [SerializeField] private CameraPhotoAlbumUIManager photoAlbum;
    [SerializeField] private PickupNoticeUI pickupNotices;
    [SerializeField] private string diaryName = "Grandpa's Diary";
    [SerializeField] private string groupPhotoName = "Group Photo";
    [SerializeField] private UnityEvent onCollected;   // the box opening

    // Level1HintFlowManager keeps the box shut until T1.1 shows.
    public bool Allowed { get; set; } = true;
    public bool IsAvailable => Allowed && (!GrandpaDiaryProgress.HasDiary
        || !ItemBackpackManager.Instance.HasItem(lockPick)
        || !photoAlbum.HasPhoto(Level1HintFlowManager.GroupPhotoFileName));
    public Vector3 PromptPosition => promptAnchor.position;

    private Task<byte[]> groupPhotoPng;

    private void Start()
    {
        GameSaveManager.SavesCleared += EncodeGroupPhoto;
        if (!photoAlbum.HasPhoto(Level1HintFlowManager.GroupPhotoFileName)) EncodeGroupPhoto();
    }

    private void OnDestroy()
    {
        GameSaveManager.SavesCleared -= EncodeGroupPhoto;
    }

    // Also on a new game, which empties the album without reloading the scene.
    private void EncodeGroupPhoto()
    {
        byte[] pixels = groupPhoto.GetPixelData<byte>(0).ToArray();
        var format = groupPhoto.graphicsFormat;
        uint width = (uint)groupPhoto.width, height = (uint)groupPhoto.height;
        groupPhotoPng = Task.Run(() => ImageConversion.EncodeArrayToPNG(pixels, format, width, height));
    }

    // Returns true when the diary itself was new.
    public bool Collect()
    {
        onCollected.Invoke();
        bool diaryIsNew = GrandpaDiaryProgress.Acquire();
        if (diaryIsNew) pickupNotices.Show(diaryName);
        if (!photoAlbum.HasPhoto(Level1HintFlowManager.GroupPhotoFileName))
        {
            // Long finished by now; Result waits for it in the unlikely case that it has not.
            if (groupPhotoPng == null) EncodeGroupPhoto();
            if (photoAlbum.AddPhotoFromPng(groupPhotoPng.Result, groupPhoto, Level1HintFlowManager.GroupPhotoFileName) != null)
                pickupNotices.Show(groupPhotoName);
        }
        ItemBackpackManager.Instance.AddItem(lockPick);   // the notice comes through OnItemAdded
        return diaryIsNew;
    }
}
