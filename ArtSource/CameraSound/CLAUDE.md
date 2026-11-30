# ArtSource/CameraSound/

## 用途

相机拿在手上的机械声和回响的玻璃叮声，用 Freesound 上的 CC0 实录切成 `CameraSoundPlayer` 的 8 组片段。

## 内容

- `Sources/`：Freesound 的 128k mp3 试听版，都是 CC0，走 Git LFS，文件名是 `<编号>__<作者>.mp3`。`Camera/` 是 khenshom 的 Old SLR Film Camera 一组（和 UI 铅笔声同一个录音者）：`516487` 把玩相机，`516486` 和 `516489` 上弦和快门，`516482` 转光圈环，`516483` 拨自拍杆。`Flash/125326__adeluc4` 是闪光灯放电后充电；`Glass/193823__jhumbucker` 是各种玻璃叮声。
- `make_camera_sounds.py`：切片脚本，做法和 `ArtSource/UISound/make_ui_sounds.py` 一样：每条片段在 `FAMILIES` 里手写来源和大概起点，从第一次起音前 10 毫秒切，统一高通低通、淡入淡出、按最响 50 毫秒统一电平、削平尖峰。回响声 `EchoReady` 是拼出来的：玻璃叮声加一段用固定种子噪声做的混响。用法 `python make_camera_sounds.py <输出目录> [试听目录]`。用 numpy、scipy，解码要 PATH 里有 ffmpeg。

## 与其他部分的关系

- 导出到 `Assets/Art Resources/Audio/Camera/`，文件名 `Camera_<CameraSound>_<编号>.wav`，48 kHz 单声道，走 Git LFS；导入设置是加载时解压、ADPCM。
- 场景对象 `Gameplay Root/Managers/CameraSoundPlayer`，片段按文件名里的组名拖进 `families` 对应的一组，音量和最短间隔也在这里调。分组和各处调用见 `Docs/Specs/Systems/camera-sound-spec.md`。

## 注意

- 重新生成会覆盖 Assets 里同名的 wav，但不删多出来的旧编号；某组条数变了，要删掉多余的文件，在 `CameraSoundPlayer` 的 Inspector 里重新拖一遍。
- `ViewSwitch` 和 `Handle` 用的是同一段把玩录音里的几处，只是更短更轻。
- 闪光那段录音的充电啸叫一路升高，只留了放电后的一小段，再长会刺耳。
- 片段只按频谱和响度挑过，还没在 Play Mode 里听过；哪条不对就改 `FAMILIES` 里的起点重跑。
