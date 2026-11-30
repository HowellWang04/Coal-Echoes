using System;
using UnityEngine;
using UnityEngine.Events;

// A spot where a backpack tool is used with F, such as the guardhouse lock (Lock Pick)
// or the gate chain (Bolt Cutter). InspectSystemManager shows the prompt while the player
// looks at one of this object's colliders and carries the required item. With no required item,
// such as the Room 207 door, only Allowed decides.
// With a save id the use is saved; on load onRestored sets the result without replaying it.
// A use (never a restore) hands useNotice, if there is one, to UseNoticeUI for the bottom-centre line.
public sealed class ItemUsePoint : MonoBehaviour
{
    [SerializeField] private BackpackItemDefinition requiredItem;
    [SerializeField] private string promptText = "Use";
    [SerializeField] private Transform promptAnchor;
    [SerializeField] private string useNotice;   // the result of the use, e.g. "Chain cut"
    [SerializeField] private string saveId;
    [SerializeField] private UnityEvent onUsed;
    [SerializeField] private UnityEvent onRestored;

    // Passes useNotice. Raised before onUsed, so a monologue line played from onUsed follows the notice.
    public static event Action<string> OnToolUsed;

    public bool Used { get; private set; }
    // Level1HintFlowManager keeps a level 1 tool locked until its hint shows.
    public bool Allowed { get; set; } = true;
    public bool IsAvailable => Allowed && !Used
        && (requiredItem == null || ItemBackpackManager.Instance.HasItem(requiredItem));
    public string PromptText => promptText;
    // Without an anchor the prompt sits on the middle of the collider: a mesh's pivot can be far from the mesh,
    // as the Room 207 door's is, at the dormitory's origin three metres away.
    public Vector3 PromptPosition => promptAnchor != null ? promptAnchor.position
        : TryGetComponent(out Collider area) ? area.bounds.center : transform.position;

    private void Start()
    {
        GameSaveManager.SavesCleared += HandleSavesCleared;
        if (string.IsNullOrEmpty(saveId) || !GameProgress.IsUsed(saveId)) return;
        Used = true;
        onRestored.Invoke();
    }

    private void OnDestroy()
    {
        GameSaveManager.SavesCleared -= HandleSavesCleared;
    }

    // What onRestored set up resets itself, such as SwingDoor closing again.
    private void HandleSavesCleared() => Used = false;

    public void Use()
    {
        if (!IsAvailable) return;
        Used = true;
        if (!string.IsNullOrEmpty(saveId)) GameProgress.MarkUsed(saveId);
        // An empty notice would still hold the bottom-centre line, and a cutscene waiting on it, for its full time.
        if (!string.IsNullOrEmpty(useNotice)) OnToolUsed?.Invoke(useNotice);
        onUsed.Invoke();
    }
}
