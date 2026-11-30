# ArtSource/Music/

## 用途

游戏里仅有的四段音乐：主菜单、第一关大门打开、坐吊斗上山、山顶结尾，都是 Freesound 上的 CC0 曲子；其余地方只有环境声。主菜单是一段慢而空的原声吉他，另外三段是 Andrewkn 的氛围曲。

## 内容

- `Sources/`：Freesound 的 128k mp3 试听版，走 Git LFS，文件名是 `<编号>__<作者>.mp3`。四条的页面上授权都是 CC0 1.0（creativecommons.org/publicdomain/zero/1.0/），不用署名，可商用。
  - `261608__txirimiri` Guitar soundtrack，txirimiri 上传，80 秒，带延音的原声吉他，慢、空，做主菜单；开头约 1 秒静音、结尾几秒余音，直接首尾相接循环，中间留一口气。查过没有鸟叫等自然声。
  - 下面三条都是 Andrewkn（freesound.org/people/Andrewkn）上传。
  - `504540` Not To Notice，149 秒，从很安静的开头慢慢起来的旋律，截 10 到 62 秒那一段做大门打开。
  - `447511` Dunes，296 秒，缓慢上升的长音，做坐吊斗上山。
  - `455855` Wandering，290 秒，钢琴加长音，最温和的一段，做山顶结尾。
- `make_music.py`：按表截取、加淡入淡出，响度统一到和风声一样的 RMS -20.5 dBFS，峰值限在 -1 dBFS，导出 Ogg Vorbis。用法 `python make_music.py`，要 numpy，PATH 里要有 ffmpeg。

## 与其他部分的关系

- 导出到 `Assets/Art Resources/Audio/Music/Music_Menu.ogg`、`Music_Gate.ogg`、`Music_RideUp.ogg`、`Music_Ending.ogg`，走 Git LFS；导入设置流式加载、Vorbis 压缩，和风声一致。
- 场景对象 `Gameplay Root/Managers/Music`：两个 2D AudioSource，加 `MusicPlayer` 和 `MusicCues`（`Assets/Scripts/In-Game Systems/Music System/`）。
  - `MusicPlayer` 在两个声源间交叉淡化，音量按淡入进度的平方走；音乐响着时把 `Day Wind`、`Night Wind` 的音量乘上 `windDuck`，在 `WindGusts` 和 `DayWind` 之后执行，不改它们。
  - `MusicCues` 只读现有状态决定放什么，不改流程脚本：报纸主菜单可点击时放主菜单，和 `Menu Ambience/Factory` 的工厂底音一起响，点 Start New Game 或 Continue 后淡出；`Chain_And_Padlock` 这个 `ItemUsePoint` 本次游戏里刚被用掉时放大门那段，不循环；`Boarding Point` 被用掉后放上山那段，`CablewayRideManager.ArrivalStarted` 时淡出，交给到站前的黑屏；第四关结尾文字开始后放结尾，循环，读档回到已读完结尾的山头也放；长按 Esc 回主菜单时跟着 `MainMenuPromptUIRoot/Fade` 一起淡掉。每段的音量、是否循环、淡入淡出时长在 `MusicCues` 的 Inspector 上调。
- 需求见 `Docs/sound-effects.md` 末尾的“音乐”一节。

## 注意

- 重新生成会覆盖导出的 ogg。
- 四段都按同一响度导出，所以 `MusicCues` 上的音量可以直接和风声 AudioSource 的音量比；主菜单的吉他拨弦峰值高，被峰值上限压住，比另外三段低约 2 dB。改素材后要重新跑脚本再比。
- `windSources` 只能放每帧被重新设音量的声源（有 `WindGusts` 的风），否则压低会一帧帧累积。
- `MusicCues` 里 `ending_read` 要和 `Level4HintFlowManager` 的结尾已读记录一致。
- 只按频谱和响度挑过，没人在游戏里听过；坐吊斗和结尾两处的触发条件没在 Play Mode 里走到，只单独试过播放和交叉淡化。
