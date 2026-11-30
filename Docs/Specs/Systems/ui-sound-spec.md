# UI 音效 Spec

主菜单和游戏内 UI 的声音，方向是纸与铅笔。界面本来就是报纸、手账和铅笔涂的任务框，所以只用这些东西发出的声音，不用合成提示音。声音要短、轻、少，主菜单和游戏内共用同一组片段。

玩家、相机、关卡物件和环境声不归这里管，清单见[音效列表](../../sound-effects.md)。

## 声音分组

| `UISound` | 听起来 | 用途 |
| --- | --- | --- |
| `PencilTap` | 笔尖点纸 | 新任务提示、手账写字 |
| `PencilStroke` | 一小笔划线 | 按钮点击、任务勾选、拾取物品 |
| `PencilLong` | 约 1 秒的连续书写 | 章节标题每行一声；长按提示的下划线填满时循环，松手即停；回响便签的文字写出时循环，写完即停；所以片段要能无缝循环 |
| `PaperTurn` | 翻一页 | 切换页签、日记翻页、手账翻页 |
| `PaperSlide` | 纸滑动 | 打开面板、相册翻页、照片加进手账、手账拿起和删除、过场换段、报纸转场 |
| `PaperDrop` | 纸落下 | 关闭面板、手账放下 |
| `Press` | 手指压纸的闷响 | 点锁住的页签、点置灰的 Continue、手账放不下 |
| `Stamp` | 橡皮章压在纸上 | ECHO 印章盖下 |
| `TapeStick` | 纸胶带贴上，先一下纸的轻擦，紧跟着手指压平的闷响 | 回响便签放进手账、胶带按上时 |
| `TaskDone` | 铅笔打一个勾，先短短往下一笔、停一下、再长一点往上一笔，比一小笔划线略响 | 一条任务提示全部打勾、最后一格涂满时；读档恢复的不响 |

两类声音故意不进这张表。相机调参的按键和刻度保持机械声，因为相机是手上的真实物件；回响的提示和尾音是全游戏唯一不属于纸的声音，这样玩家一听就知道对上了回响。这两类都归[相机音效 Spec](camera-sound-spec.md)。

## 现状

| 项 | 状态 | 说明 |
| --- | --- | --- |
| 播放入口 | 已实现 | `UISoundPlayer`，场景对象 `Gameplay Root/Managers/UISoundPlayer`，所有 UI 声音都调它的静态方法，没有片段时不响 |
| 按钮 | 已实现 | `UIButtonTweenFeedback` 统一处理点击，悬停不出声；侧边栏页签只在锁住时响，翻页声由切换页签发出 |
| 手账写字 | 已实现 | `ScrapBookTextBox` 打字时出 `PencilTap`，两声之间至少隔 0.25 秒，连着打字时不会每个字都响 |
| 不出点击声的按钮 | 已实现 | `In-game UI Root` 的 `UIAnimationScope` 上的 `ownSoundButtons`，放动作自带声音的按钮和相机调参的按钮；新增这类按钮要加进去 |
| 各处调用 | 已实现 | 面板、页签、翻页、手账、任务、拾取、章节标题、长按提示、过场换段、报纸转场、印章 |
| 片段 | 已接入，待试听 | 用 Freesound 的 CC0 实录切成，10 组都已拖进 `UISoundPlayer`，`PencilTap` 4 条、`PencilLong` 2 条、`TaskDone` 和 `TapeStick` 各 3 条，其余各 5 条；音量是初值，还没在 Play Mode 里听过。来源和切片脚本见 `ArtSource/UISound/CLAUDE.md` |
| 查看物品 | 已接入，待试听 | 不走 `UISoundPlayer`，按物品材质另有一组拿起和放回声，见下面“查看物品” |
| 主菜单底音和时间流逝 | 已实现 | 属于环境声，不走这里，由 `MenuAmbience` 播放，见 `ArtSource/MenuSound/CLAUDE.md` |

## 查看物品

查看物品是手上的真实物件，声音按材质分，不用纸与铅笔，只有纸做的物品才用纸声。播放入口是 `InspectSoundPlayer`，场景对象 `Gameplay Root/Managers/InspectSoundPlayer`，调用只在 `InspectUIManager`：开始查看时播拿起声；场景里的物品飞回原处落定时播放回声；背包里点开的物品和刚收进背包的工具没有飞回去的动画，关掉查看时立刻播放回声。Backpack 一行点开物品时不再出铅笔的点击声，由拿起声代替。

| `InspectMaterial` | 听起来 | 物品 |
| --- | --- | --- |
| `Paper` | 复用 UI 的 `PaperSlide` 拿起、`PaperDrop` 放回 | 值班记录本（门卫室）、山路图（207 室） |
| `HeavyMetal` | 钳口晃动的金属声，放回是沉的金属磕木头 | 断线钳（门卫室，背包里打开和收起；在门卫室拿起时用第一关自己的拿起声） |
| `LightMetal` | 细小的金属咔嗒，放回是小件轻磕桌面 | 撬锁工具（只在背包里打开） |
| `Can` | 铁罐离开桌面的轻响，放回是空心的罐底磕木头 | 机油壶（山脚站，场景里拿起和背包里打开） |

场景物品的材质填在 `InspectableItem.material`，背包物品填在 `BackpackItemDefinition` 的 `material`，同一件工具两处都要填。物品可以带自己的片段：`InspectableItem` 的 `pickUpSound`、`putDownSound` 填了就播它，留空才用材质那一类。值班记录本和山路图在[音效列表](../../sound-effects.md)里各有自己的拿放声，由各自关卡做好后拖到这两个字段上，没拖之前按纸出声；断线钳只填了拿起声，放回仍走材质声。

片段来源和切片脚本见 `ArtSource/InspectSound/CLAUDE.md`。

## 片段要求

每组 3 到 5 条，`PencilLong` 除外。同一类声音来自同一段录音，铅笔三组共用一段，盖章和按压共用一段，再用同一个脚本切片、统一响度、统一滤波。脚本是 `ArtSource/UISound/make_ui_sounds.py`，导出到 `Assets/Art Resources/Audio/UI/`。

`UISoundPlayer` 只随机片段和音量，不随机音高：所有声音共用一个 AudioSource，改音高会带到还在响的声音上，所以听感的变化靠多录几条。

## 注意

- 新加的 UI 声音从上面 8 组里选，不新增分组，也不在 UI 对象上放 AudioSource。面板和提示会被关掉，挂在上面的声音会被切断。
- 读档恢复的任务和提示不出声，`HintTaskRow.SetDone` 的 `animate` 和 `HintPopupUIManager.ShowHint` 的 `savedTasks` 已区分。
- 打开面板的声音放在 `SetOpen`，不要放进 `ApplyOpenState`，它在 Awake 里也会跑。
