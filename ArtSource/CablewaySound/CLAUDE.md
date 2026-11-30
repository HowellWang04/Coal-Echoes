# ArtSource/CablewaySound/

## 用途

第三、四关索道的音效：下站静止吊斗的吱嘎、索道启动、爬进吊斗、乘坐、经过塔架、山顶站停下和夜里风吹缆绳的哨声。素材是 Freesound 上 CC0 的试听版 mp3，不用署名。

## 内容

- `Sources/`：原始录音，文件名是 `<Freesound 编号>__<作者>.mp3`，走 Git LFS。207993 生锈铁件的吱嘎，263134 坐吊椅缆车的实录，360376 机器通电转起来又停下（三遍），445775 三下沉的金属闷响，519459 吊椅经过塔架压过滚轮，592378 坐滑雪缆车（开头压过滚轮），862594 风吹缆绳的哨声。
- `make_cableway_sounds.py`：把素材切、叠、做循环，输出八个 wav 到 `Assets/Art Resources/Audio/Cableway/`；加第二个参数时把每段前 12 秒连起来写成一条试听。每段用了哪条录音的哪几秒写在脚本里。循环照 `ArtSource/NightWind/loop_recording.py` 等功率交叉淡化、按 RMS 定响度；一次性的按最响的 50 毫秒定响度。

| 输出 | 做法 |
| --- | --- |
| `Cableway_BucketIdle` | 207993 整条做循环，单声道，下站 3D 播 |
| `Cableway_Start` | 360376 第二遍通电转起来那段，叠一下闷响和 207993 一段吱嘎 |
| `Cableway_BucketClimb` | 445775 第三下闷响 |
| `Cableway_BucketRide` | 263134 中段做循环，底下垫一层很轻的 207993 吱嘎 |
| `Cableway_TowerPass_01`、`_02` | 519459 和 592378 压过滚轮的那几秒 |
| `Cableway_Stop` | 360376 第三遍停下来那段，叠闷响和一段带音高的吱嘎 |
| `Cableway_CableWhistle` | 862594 去掉 500 Hz 以下做循环 |

## 与其他部分的关系

- 播放由 `Assets/Scripts/Environment/CablewaySound.cs` 负责，场景对象 `Gameplay Root/Managers/CablewaySound`，子物体是各个 AudioSource：`Idle Bucket` 放在下站门口那只吊斗 `塔架/CablewayTower_02/CoalBucket (1)` 的开局位置，`Drive Motor` 放在驱动电机处，两个都是 3D；`Ride`、`One Shots`、`Cable Whistle` 是 2D。
- 它不被别的脚本调用，每帧看 `CablewayMovementManager.IsMoving` 和 `CablewayRideManager.CurrentStage`、`RidingBucket`：索道没动过时吊斗吱嘎；`IsMoving` 变真时播启动；进入乘坐时播爬进吊斗并开运行循环；乘坐中吊斗沿行进方向越过 `CablewayTower_01` 到 `_08` 时各响一声；黑屏过场期间运行声淡出，淡入后接着响，停车（转身前）播停下并收掉运行声。
- 风不另做循环：乘坐时把 `Day Wind` 的音量乘 `rideWindBoost`，黑屏淡出时压到 0；`MoonlightController.SetNight` 在全黑时打开 `Night Wind`，这里让它在约 6 秒里从 0 淡入。夜风开着时缆绳哨声跟着响，音量是夜风当前音量的一定比例，跟着 `WindGusts` 的阵风起落。脚本 `DefaultExecutionOrder(100)`，排在 `DayWind` 之后再乘。
- “长按跳过”的铅笔声是界面音效，`SkipPromptUI` 已经调 `UISoundPlayer.SetLoop(UISound.PencilLong)`，这里不管。

## 注意

- 素材只靠频谱和响度挑选和切段，改了切点要重跑脚本再在游戏里听。
- 360376 不确定是电机还是别的机器，作品里当作驱动轮的启停；如果听着不像，换素材后只改脚本里 `POWER` 的切点。
- 改了塔架的数量或名字，要重新填 `CablewaySound` 的 `towers`。
- 只在 `CablewayRideManager` 的阶段上判断，读档、新游戏都不用另外复位；结尾回主菜单重载场景。
