# ArtSource/DayAmbience/

## 用途

第一到第三关白天的环境声：戈壁上平稳的风加上被风吹动的细沙，用 Freesound 上的 CC0 实录混成一条立体声循环。

## 内容

- `Sources/`：Freesound 的 128k mp3 试听版，都是 CC0，不用署名，走 Git LFS，文件名是 `<编号>__<作者>.mp3`。`718973__clement.bernardeau` 是 Chergui wind in Agadir，摩洛哥阿加迪尔南边轻轻吹的沙漠风，能量集中在 100 到 400 Hz，做风身；`825860__vrymaa` 是 Desert sand - Dune atmosphere，沙丘上被风吹着往下流的细沙，宽频的沙粒声，做沙沙声。
- `make_day_wind.py`：混音和循环脚本。两段录音各自跳过开头的淡入，截同样长度，沙子按 RMS 比风低 `SAND_DB`，滤掉低频隆隆声，尾部等功率交叉淡入开头，响度对齐夜风的 -20.5 dBFS，峰值限在 -1 dBFS。用法 `python make_day_wind.py <输出 wav>`，要 numpy、scipy，解码要 PATH 里有 ffmpeg。

## 与其他部分的关系

- 导出到 `Assets/Art Resources/Audio/DayWind.wav`，走 Git LFS；导入设置照 `NightWind.wav`，流式加载、Vorbis 压缩。
- 场景对象是 `Gameplay Root/Managers/MoonlightController/Day Wind`，2D 的循环 AudioSource，Play On Awake，在 `Night Wind` 旁边。`MoonlightController.SetNight` 切到月夜时把它关掉、把夜风打开，回到白天时反过来，二者不会同时响。
- 同一个对象上有 `WindGusts`（阵风起伏，和夜风同一个组件，参数单独调）和 `DayWind`（`Assets/Scripts/Environment/DayWind.cs`）。`DayWind` 在 `WindGusts` 之后把音量和低通再压一层：`GameProgress.Level` 为 1 时算厂门外，音量打折、截止频率封顶，沙沙声远一些；进第二关以后放开，沙沙声更近。玩家脚下的碰撞体属于 `indoorRoots`（现在是 `工厂大门/Guard Post` 和 `室内空间/207`）时算室内，音量和截止频率再压低，风声变闷；判定方法和脚步声相同，从玩家位置往下打一条射线。各项都在约 1 秒里过渡。
- 需求见 `Docs/sound-effects.md` 的厂门外、门卫室室内、厂区内和 207 室环境声；昼夜切换见 `Docs/Specs/Systems/moonlight-spec.md`。

## 注意

- 重新生成会覆盖导出的 wav。
- `WindGusts` 每帧覆盖 AudioSource 的 Volume，`DayWind` 再乘上去；要调整体音量在 Play Mode 外改 AudioSource 的 Volume，门外、室内的比例在 `DayWind` 上调。
- 以后加能走进去的室内，把它的根对象加进 `DayWind` 的 `indoorRoots`。
- 主菜单和开场期间这条风也在响，主菜单底音和开场天空风声做的时候要决定菜单里关不关它。
- 只按频谱和响度挑过，还没人听过；音量、门外和室内的比例待 Play Mode 里确认。
