using UnityEngine;
using UnityEngine.Events;

public class InspectableItem : MonoBehaviour
{
    [Header("Info")]
    public string itemName = "Unknown Item";
    [TextArea(2, 4)]
    public string itemDescription = "";
    [TextArea(6, 16)]
    public string readText = "";           // 物品上写的字，例如值班记录本的内容；查看时显示在旁边，留空不显示

    [Header("Inspect Settings")]
    public float inspectDistance = 0.5f;   // 物品在相机前多远
    public float inspectMinDistance = 0.25f;  // 滚轮最多拉到多近，带字的物品要近到看得清字
    public float inspectMaxDistance = 1f;     // 滚轮最多推到多远，小物品不能远到看不清
    public float inspectScale = 1f;        // 展示时的缩放倍数
    public Vector3 inspectRotationOffset;  // 初始旋转偏移，相对相机

    [Header("Backpack")]
    public BackpackItemDefinition backpackItem;  // 留空则只查看，不进背包

    [Header("Put Back")]
    public Transform putBackSpot;          // 放下时放到这里而不是原处，之后一直留在这里，例如山路图看过一次后摆到桌面上方便拍照；留空放回原处

    [Header("Sound")]
    public InspectMaterial material = InspectMaterial.Paper;   // 拿起和放回的声音按材质分类
    public AudioClip pickUpSound;          // 物品自己的拿起声，例如值班记录本、山路图；留空用材质那一类
    public AudioClip putDownSound;         // 物品自己的放回声；留空用材质那一类

    [Header("Events")]
    public UnityEvent onInspectEnd;       // 查看结束时触发，例如看完值班记录本播 M1.8

    // 关卡流程管理器在对应的任务提示出现前关掉，例如 Bolt Cutter 等到 T1.10；关掉时不出提示，也拿不起来
    public bool Allowed { get; set; } = true;

    private Vector3 homePosition;
    private Quaternion homeRotation;

    private void Awake()
    {
        homePosition = transform.position;
        homeRotation = transform.rotation;
    }

    // 读档时关卡流程管理器也调它，把已经看过的物品摆回 putBackSpot
    public void MoveToPutBackSpot()
    {
        if (transform.position != putBackSpot.position)
            transform.SetPositionAndRotation(putBackSpot.position, putBackSpot.rotation);
    }

    private void Start()
    {
        GameSaveManager.SavesCleared += HandleSavesCleared;
        // 读档后已经在背包里的物品不再留在场景中
        if (ItemBackpackManager.Instance != null && ItemBackpackManager.Instance.HasItem(backpackItem))
            gameObject.SetActive(false);
    }

    private void OnDestroy()
    {
        GameSaveManager.SavesCleared -= HandleSavesCleared;
    }

    // 新游戏时把读档藏起来的道具放回场景，挪到 putBackSpot 的物品放回原处
    private void HandleSavesCleared()
    {
        if (backpackItem != null) gameObject.SetActive(true);
        if (putBackSpot != null) transform.SetPositionAndRotation(homePosition, homeRotation);
    }
}