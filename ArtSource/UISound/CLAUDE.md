# ArtSource/UISound/

## 用途

主菜单和游戏内 UI 的纸与铅笔音效，用 Freesound 上的 CC0 实录切成 `UISoundPlayer` 的 10 组片段。

## 内容

- `Sources/`：Freesound 的 128k mp3 试听版，都是 CC0，走 Git LFS，文件名是 `<编号>__<作者>.mp3`。`Pencil/530190__khenshom` 是铅笔在纸上写、划、点，三组铅笔声都从这里切；`Turn/271459__bdunis4` 是翻笔记本；`Slide/46631__123jorre456` 是纸在桌上滑；`Drop/464900__DoctorBambi` 后半段是一张纸从高处落下；`Stamp/160879__frank_the_noise` 是邮局盖章，盖章和按压都从这里切。
- `make_ui_sounds.py`：切片脚本。每条片段在开头的 `FAMILIES` 里手写来源和大概起点，脚本从起点后第一次到达峰值四分之一的地方往前 10 毫秒开始切；统一高通，低通压到较低的频率让声音不刺耳，淡入淡出，按最响 50 毫秒统一到该组的电平；比电平高出 `CREST` 分贝以上的尖峰用几毫秒的增益下压削平，翻页的脆响和盖章的起音不会扎耳朵。各组电平都比脚步声低很多，界面声应该贴着耳边很轻。铅笔录音底下有低频杂音，铅笔三组的高通更高；按压是盖章声加低通。`TaskDone` 和 `TapeStick` 是拼出来的：`TaskDone` 从 `TICKS` 里成对取两处铅笔划线，前一笔短而轻、停一下、后一笔长一点，像打一个勾；`TapeStick` 从 `TAPES` 里成对取一小段纸滑动和一下按压声，像胶带放下再被手指压平，手头没有真的胶带录音。用法 `python make_ui_sounds.py <输出目录> [试听目录]`，给了试听目录会每组多写一段把片段依次排开的 wav。用 numpy、scipy，解码要 PATH 里有 ffmpeg。

## 与其他部分的关系

- 导出到 `Assets/Art Resources/Audio/UI/`，文件名 `UI_<UISound>_<编号>.wav`，48 kHz 单声道，走 Git LFS；导入设置是加载时解压、ADPCM。
- 场景对象 `Gameplay Root/Managers/UISoundPlayer`，片段按文件名里的组名拖进 `families` 对应的一组，每组音量也在这里调。分组和各处调用见 `Docs/Specs/Systems/ui-sound-spec.md`。

## 注意

- Freesound 下原始 wav 要登录，这里用的是公开的 mp3 试听版；脚本的低通比 mp3 的上限低得多，换原始文件也不会更亮。以后换成原始文件，放进同一目录、改 `FAMILIES` 里的文件名重跑即可，起点不用改。
- 重新生成会覆盖 Assets 里同名的 wav，但不删多出来的旧编号；某组条数变了，要删掉多余的文件，在 `UISoundPlayer` 的 Inspector 里重新拖一遍。
- `PencilLong` 两条首尾只做短淡入淡出，循环时每 1.2 秒有一下很短的停顿，像抬笔。
- 铅笔点纸在录音里只找到 4 处干净的，所以 `PencilTap` 只有 4 条。
- 片段只按频谱和响度挑过，还没在 Play Mode 里听过；哪条不对就改 `FAMILIES` 里的起点重跑。
