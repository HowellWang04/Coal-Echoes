# ArtSource/Level1Sound/

## 用途

第一关工厂大门的一次性音效：铁链碰门、摩托车储物箱、撬锁、门卫室门、值班记录本拿放、拿起 Bolt Cutter、剪断铁链、大门打开，用 Freesound 上的 CC0 实录切片或拼成。

## 内容

- `Sources/`：Freesound 的 128k mp3 试听版，都是 CC0，不用署名，走 Git LFS，文件名是 `<编号>__<作者>.mp3`。`345070__metrostock99` 铁丝网上的锁和铁链；`394673__ihitokage` 生锈的旧铁门吱呀；`238289__loafdv` 低沉的金属长吱呀；`393800__howardv` 老木门开关的吱呀；`595660__savreese` 用发卡撬锁；`160215__qubodup` 开门锁；`516591__jameswrowles` 大号断线钳剪螺栓；`263619__zaneclampett` 铁链落在水泥地上；`532137__j1987` 工具箱里拿放金属工具；`584867__kawgrim` 皮面大书拿起和翻页；`836521__valerie-vivegnis` 皮面书落在木桌上；`570484__nox_sound` 金属箱开合。
- `make_level1_sounds.py`：切片脚本，做法照 `ArtSource/CameraSound/make_camera_sounds.py`。`SOUNDS` 里每个声音列出片段，每个片段由一层或几层组成，每层写来源、大概起点、长度、在片段里的偏移、增益和播放速度（小于 1 变慢变低，旧铁件听起来更沉）。撬锁是两下拨锁加锁舌弹开，剪链是断线钳咬断、铁链落地、挂锁落地，两扇大门各拼一条不同的吱呀，储物箱是开盖再合盖。脚本会打印锁舌弹开的时刻，门卫室门的延迟按它定。用法 `python make_level1_sounds.py <输出目录> [试听目录]`，要 numpy、scipy，解码要 PATH 里有 ffmpeg。

## 与其他部分的关系

- 导出到 `Assets/Art Resources/Audio/Level1/`，文件名 `Level1_<声音>_<编号>.wav`，48 kHz 单声道，走 Git LFS；导入设置是加载时解压、ADPCM。
- 场景里每个声音是一个带 AudioSource（3D，对数衰减）和 `PropSound`（`Assets/Scripts/Environment/PropSound.cs`）的对象，放在发声物体旁边，不放在会被关掉的物体下面：
  - `摩托车/Storage Box Sound`：`GrandpaDiaryPickup` 的 onCollected 调。
  - `Guard Post/Lock Pick Sound`：门卫室使用点 `Door_Hinge_Game` 的 onUsed 调；`Guard Post/Guardhouse Door Sound` 由门上 `SwingDoor` 的 swingSound 在门开始转时播，门的 delay 是 1 秒，等锁舌弹开再开。
  - `FactoryGate/Chain Cut Sound`：铁链使用点的 onUsed 调；`FactoryGate/Left Gate Sound`、`Right Gate Sound` 由两扇门扇的 `SwingDoor` 在门开始转时播，delay 0.7 秒，等铁链落地再开。
  - `FactoryGate/Chain_And_Padlock/Chain Rattle`：`ChainRattle`（`Assets/Scripts/Environment/ChainRattle.cs`）每隔几秒随机放一条铁链碰门，跟着铁链对象一起关掉，剪断后和菜单里藏起铁链时都不再响。
- 值班记录本和 Bolt Cutter 的声音走查看物品会话的 `InspectSoundPlayer`：片段填在它们 `InspectableItem` 的 pickUpSound、putDownSound 上，不另加播放代码。
- 撬锁片段第二关撬宿舍入口也用，接法由第二关的音效来定。需求见 `Docs/sound-effects.md` 第一关一节。

## 注意

- 重新生成会覆盖 Assets 里同名的 wav，但不删多出来的旧编号。
- 改了撬锁或剪链片段的时长，要按脚本打印的时刻重新对 `SwingDoor` 的 delay；读档恢复开门走 `SetOpen`，不播声音也不等。
- 393800 里 6.4 秒和 8.2 秒两段吱呀结尾带关门撞击，只能用 4.8 秒那段；394673 在 7.9 秒以后是很尖的高音，没有用。
- 片段只按包络、频谱挑过；Play Mode 里核对过各声的触发时刻和门的转动对得上，音量和音色还没人听过。
