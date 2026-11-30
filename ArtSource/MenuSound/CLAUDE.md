# ArtSource/MenuSound/

## 用途

主菜单和开场的环境声：报纸主菜单期间远处洗煤厂运转的底音，点开始后几十年过去、运转声退远只剩越来越大的风，开场镜头对着天空时高处的风，镜头降到厂门外时交给第一关的白天风声。素材是 Freesound 上 CC0 的实录。

## 内容

- `Sources/`：Freesound 的 mp3 试听版，都是 CC0，不用署名，走 Git LFS，文件名是 `<编号>__<作者>.mp3`。工厂底音用四条室内录音，听不到鸟和其他户外的声音：`519027__Kinoton` 是工业传送带，做平稳的机器底子；`870510__CHallSmith` 是厂房里机器的低频轰鸣；`463999__Garuda1982` 是装配线，压闷当中间那层忙碌声，里面有一下很响的远处撞击；`482781__craigsmith` 是带工人的传送带或大机器，出机械的磕碰。没有单独的人声和索道层，找到的户外人声和缆车录音都有鸟叫或滑轮的尖啸。天空风用 `454092__kyles`，瑞士阿尔卑斯山上带强阵风的风，能量在 300 到 3000 Hz，比白天风声薄、高；从约 56 秒起有 4.2 kHz 的鸟叫，只用前 54 秒。
- `make_menu_sound.py`：混音和循环脚本，出两条立体声循环。工厂底音是四条各截同样长度，按 RMS 相对传送带定好比例，单声道的左右摆开，装配线和磕碰加低通推远，响度拉到目标后把超过 -1 dBFS 的峰在几毫秒里压下去，不让那一下撞击把整条压小；天空风只取开头一段，滤掉低频，再用一个慢增益把阵风的强弱差压掉一部分。两条都把尾部等功率交叉淡入开头，响度对齐白天和夜里的风。用法 `python make_menu_sound.py <输出目录>`，要 numpy、scipy，解码要 PATH 里有 ffmpeg。
- `check_birds.py`：鸟叫检查。在 2.5 到 8 kHz 之间找比该频点自身长期中值高 15 dB、又比左右邻近频点高 12 dB、音高稳定、持续 30 到 1500 毫秒的音调声，列出时间、时长和音高。持续 60 毫秒以上的才算可疑，更短的多是压缩的毛刺。用法 `python check_birds.py <音频> [...] [--start 秒 --length 秒]`。
- `render_preview.py`：按游戏里的时间线和 Inspector 参数离线渲一段试听，菜单、点开始、时间流逝、天空、交叉淡化到厂门外。白天风声取平均阵风，不含界面纸声和音乐。用法 `python render_preview.py <输出 mp3>`。
- `Preview/menu-opening-preview.mp3`：上面脚本出的试听。

鸟叫检查结果（持续 60 毫秒以上的个数）：用上的 `482781`、`870510` 为 0，`519027` 为 1（79 秒处，截取段只用到 62 秒），`463999` 为 0，`454092` 全长 11 处、都在 56 秒以后；导出的 `MenuFactory.wav`、`SkyWind.wav`、首尾相接两遍的工厂循环和试听都是 0。换下来的 `838015`、`690703`、`451347`、`849371`，以及试过没用的 `213558`、`439402` 各有 4 到 54 处，已删。参照的 `DayWind.wav`、`NightWind.wav` 为 0。

## 与其他部分的关系

- 导出到 `Assets/Art Resources/Audio/Menu/` 的 `MenuFactory.wav` 和 `SkyWind.wav`，走 Git LFS；导入设置照 `NightWind.wav`，流式加载、Vorbis 压缩。
- 场景对象是 `Gameplay Root/Managers/Menu Ambience`，挂 `MenuAmbience`（`Assets/Scripts/MainMenu/MenuAmbience.cs`），子对象 `Factory` 和 `Sky Wind` 各是一个 2D 循环 AudioSource 加 AudioLowPassFilter，不 Play On Awake。Inspector 上的 Volume 是满音量，平时由脚本按进度乘上去。
- 调用时机：`MainMenuUIManager.Start` 显示报纸后调 `PlayMenu`，工厂底音淡入；点 Start New Game 时调 `PassTime`，时长取 `NewspaperMenuUI.TimeLapseDuration`（停顿、放大、消退之和，沙丘、天空、宿舍楼和年份共用这段），工厂声音量和低通一起往下走，天空风同时放大、变亮；`OpeningSequenceUI` 在最后一段文字淡出、镜头开始往厂门降时调 `Land`，天空风和第一关的风等功率交叉淡化；`MainMenuUIManager.OnDisable` 调 `Close`，Continue 或跳过开场时把还在响的声音在约 1 秒里换成关卡的风，已经交接完就不动。
- `levelWinds` 指 `MoonlightController` 下的 `Day Wind` 和 `Night Wind`。它们的音量每帧由 `WindGusts`、`DayWind` 重写，`MenuAmbience` 执行顺序排在后面，在 LateUpdate 里再乘一层，从主菜单起压到 0，交接时升回 1，之后一直乘 1，不改它们本身。只乘正在运行的那条：关着的风没人每帧重写音量，乘了会一直留着，`WindGusts` 打开时把它记成满音量。
- 需求见 `Docs/sound-effects.md` 的“主菜单与开场”；菜单按钮和报纸转场的纸声归 `UISoundPlayer`，见 `Docs/Specs/Systems/ui-sound-spec.md`。

## 注意

- 重新生成会覆盖导出的 wav；改了 Inspector 的音量、截止频率或转场时长，要同步 `render_preview.py` 顶上的常量再出试听。
- 菜单期间的音乐另有会话负责，底音音量给音乐留了空间；两者一起响的比例没在 Play Mode 里听过。
- 天空风比厂门外的白天风大约响 3 到 5 dB，交叉淡化 3 秒里慢慢落下，是有意的，高处的风更空、更大。
- 换素材或改截取段后，素材和导出的循环都要跑一遍 `check_birds.py`，持续 60 毫秒以上的音调声要为 0。检查只认音调，听不出的别的户外声音（狗叫、车声）还得靠人听。
