# ArtSource/Level2Sound/

## 用途

第二关宿舍楼的一次性音效：宿舍正门、进出宿舍黑屏过场里的楼梯和门、207 桌子抽屉和山路图的纸声，用 Freesound 上的 CC0 实录切成片段。

## 内容

- `Sources/`：Freesound 的 128k mp3 试听版，都是 CC0，走 Git LFS，文件名是 `<编号>__<作者>.mp3`。`214307__lazymonk` 开关一扇大旧门；`218321__splicesound` 只录门铰链的一串吱呀；`365412__rutgermuller` 酒店楼梯间里的脚步，自带回声；`391794__alexbuk` 一组金属门闩滑动和撞上的声音；`265020__sethlind` 拿纸翻纸；`552153__quantumriver` 木抽屉拉开、推回。
- `make_level2_sounds.py`：切片脚本，做法和 `ArtSource/Level1Sound/make_level1_sounds.py` 一样，在 `SOUNDS` 里手写每条的来源、大概起点和长度，从起音前 10 毫秒切，统一滤波、淡入淡出、按最响 50 毫秒定电平。几条是多层拼的：每层先单独定电平再按偏移叠，`onset=False` 的层从给定时间原样切（门闩那段慢滑比结尾的撞声轻得多，按起音找会直接跳到撞声）。楼梯和过场里的 207 门加一段固定种子噪声做的楼道混响；后门最后那段风取自 `Assets/Art Resources/Audio/DayWind.wav`，起风后落回一个较低的量，接上游戏里一直在响的白天风。用法 `python make_level2_sounds.py <输出目录> [试听目录]`，要 numpy、scipy，PATH 里要有 ffmpeg。

## 与其他部分的关系

- 导出到 `Assets/Art Resources/Audio/Level2/`，文件名 `Level2_<名字>_<编号>.wav`，48 kHz 单声道，走 Git LFS；导入设置是加载时解压、ADPCM。
- 宿舍正门：`WorkersDormitory/Dorm Entrance Lock` 的 onUsed 依次放 `Dorm Entrance Lock Pick Sound`（复用第一关的 `Level1_LockPick_01`）和 `Dorm Entrance Door Sound`（`DormEntranceDoor`，`PropSound` 延迟接在撬锁声后面），都是 3D。
- 207 门：`207/Door/Door Leaf` 的 onUsed 放 `207/Door/Door Sound`（`Room207DoorLeave`）。
- 山路图：`207/Mountain Road Map` 的 `InspectableItem` 上 `pickUpSound`、`putDownSound` 填 `MapPickUp`、`MapPutDown`，由查看物品的 `InspectSoundPlayer` 播；`207/Mountain Road Map Sound` 挂 `MountainRoadMapSound`，第一次从抽屉里拿出来时放 `DrawerOpen`、放下时放 `DrawerClose`，查看中纸面翻到另一面时随机放一条 `MapFlip`。
- 过场：`Gameplay Root/Managers/Level2 Cutscene Sounds` 挂 `CutsceneSoundCues`，听 `CutsceneTextUI.ParagraphShown`，进宿舍第 2 段放 `StairsUp`、第 3 段放 `Room207DoorEnter`，离开宿舍第 2 段放 `StairsDown`、第 3 段放 `BackDoor`（门闩、推门、楼后的风）。段落从 0 数，延迟在 Inspector 里调。

## 注意

- 重新生成会覆盖 Assets 里同名的 wav，但不删多出来的旧编号；条数变了要删掉多余的文件，在对应组件里重新拖一遍。
- 抽屉在场景里一直半开、不能开合，拉开和推回只有声音；推回只在第一次看完放下时响，之后纸片留在桌面上，再拿起放下都没有抽屉声。
- 撬锁声归第一关，改它要去 `ArtSource/Level1Sound/`，宿舍正门的推门延迟按撬锁片段的长度定。
- 片段只按频谱和响度挑过，没有逐条在 Play Mode 里细听；哪条不对就改 `SOUNDS` 里的起点重跑。
