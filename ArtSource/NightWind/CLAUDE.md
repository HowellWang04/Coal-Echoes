# ArtSource/NightWind/

## 用途

第四关和结尾月夜里的风声，实录风声做成的立体声循环。

## 内容

- `Sources/393567__kinoton__gale-in-the-dunes.wav`：原始录音，Freesound 上 Kinoton 的 Gale In The Dunes，丹麦西部沙丘夜里录的，CC0，走 Git LFS。
- `loop_recording.py`：把一段风声录音做成无缝循环。滤掉低频隆隆声，尾部等功率交叉淡入开头，统一响度。参数是录音路径和输出路径，要 ffmpeg、numpy 和 scipy。
- `Previous/`：之前噪声合成的风声和它的脚本，不进 git。

## 与其他部分的关系

- 导出到 `Assets/Art Resources/Audio/NightWind.wav`，走 Git LFS；导入设置是流式加载、Vorbis 压缩。
- 场景对象是 `Gameplay Root/Managers/MoonlightController/Night Wind`，2D 的循环 AudioSource，Play On Awake。`MoonlightController` 切到月夜时把这个对象打开，回到白天时关掉。
- 同一个对象上的 `WindGusts`（`Assets/Scripts/Environment/WindGusts.cs`）让风一阵一阵地来：用两层 Perlin 噪声推一个起伏的强度，同时控制音量和 `AudioLowPassFilter` 的截止频率，阵风来时更响也更亮，间隙里更轻更闷。阵风周期、间隙音量和两头的截止频率在它的 Inspector 里调；最响时的音量就是 AudioSource 自己的 Volume。
- 用途和切换时机见 `Docs/Specs/Systems/moonlight-spec.md`。

## 注意

- 重新生成会覆盖导出的 wav。
- 录音本身很平稳，没有明显的阵风起伏，时大时小全靠 `WindGusts`；它在 Awake 时记下 AudioSource 的 Volume 当作阵风最响的音量，之后每帧覆盖 Volume，要调整体音量在 Play Mode 外改 AudioSource。
- 只在 Play Mode 里能听到；编辑模式下切月夜不会出声。
- 项目里没有混音器，音量直接在 AudioSource 上调。
