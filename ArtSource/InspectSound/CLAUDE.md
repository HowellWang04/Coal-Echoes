# ArtSource/InspectSound/

## 用途

查看物品时拿起和放回的声音，按物品材质分类，用 Freesound 上的 CC0 实录切成 `InspectSoundPlayer` 的片段。

## 内容

- `Sources/`：Freesound 的 128k mp3 试听版，都是 CC0，走 Git LFS，文件名是 `<编号>__<作者>.mp3`。`738951__Sadiquecat` 是一罐 WD-40 在小木桌上反复拿起放下，给机油壶；`198299__klankbeeld` 是管钳在手里把玩、钳口晃动，`460467__cupido-1` 是锤子放到木地板、瓷砖和地毯上（只用了前面木地板的几次），两段给断线钳；`646072__JChau067` 是钳子在手里翻动的细小咔嗒，`688725__CheesyKirah` 是小金属摆件放到木桌上，两段给撬锁工具。
- `make_inspect_sounds.py`：切片脚本，做法和 `ArtSource/CameraSound/make_camera_sounds.py` 一样：每条片段在 `FAMILIES` 里手写来源和大概起点，从第一次起音前 10 毫秒切，统一高通、按组低通、淡入淡出、按最响 50 毫秒统一电平、削平尖峰。拿起比放回轻几 dB；断线钳的放回低通压得更低，让它比锤子听着更沉。用法 `python make_inspect_sounds.py <输出目录> [试听目录]`。用 numpy、scipy，解码要 PATH 里有 ffmpeg。

## 与其他部分的关系

- 导出到 `Assets/Art Resources/Audio/Inspect/`，文件名 `Inspect_<材质>_<PickUp|PutDown>_<编号>.wav`，48 kHz 单声道，走 Git LFS；导入设置照相机音效。
- 场景对象 `Gameplay Root/Managers/InspectSoundPlayer`，`families` 每个 `InspectMaterial` 一组，拿起和放回各拖一组片段，音量也在这里调。纸类没有自己的片段，用 `Assets/Art Resources/Audio/UI/` 的 `PaperSlide` 拿起、`PaperDrop` 放回。
- 物品的材质填在场景里 `InspectableItem.material` 和背包物品资源 `BackpackItemDefinition` 的 `material` 上；物品和材质的对应表、播放时机见 `Docs/Specs/Systems/ui-sound-spec.md` 的“查看物品”一节。

## 注意

- 重新生成会覆盖 Assets 里同名的 wav，但不删多出来的旧编号；某组条数变了，要删掉多余的文件，在 `InspectSoundPlayer` 的 Inspector 里重新拖一遍。
- 值班记录本和山路图有自己的拿放声，由各自关卡的音效做，拖到物品 `InspectableItem` 的 `pickUpSound`、`putDownSound` 上，不放在这里。
- WD-40 那段底噪约 −55 dB，拿起声电平拉上来后能听到一点底噪，太明显就降 `Can_PickUp` 的电平。
- 片段只按频谱和响度挑过；哪条不对就改 `FAMILIES` 里的起点重跑。
