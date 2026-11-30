# 相机音效 Spec

相机拿在手上的声音，方向是一台旧的胶片单反。相机是玩家手里的真实物件，所以用机械声，不用纸与铅笔；回响的声音是全游戏唯一既不属于纸也不属于相机的声音，用玻璃的叮声，玩家一听就知道对上了回响。按下快门不管拍没拍到回响都只有快门声，回响只靠取景框变黄时这一声提示。

UI 的纸与铅笔见 [UI 音效 Spec](ui-sound-spec.md)，全部音效清单见[音效列表](../../sound-effects.md)。

## 声音分组

| `CameraSound` | 听起来 | 什么时候响 |
| --- | --- | --- |
| `Handle` | 机身在手里挪动 | 按 1 举起或放下相机，随举起和放下的动画开始 |
| `ViewSwitch` | 更短更轻的一下机身声 | 按 V 切换手持和全屏，切换成功时 |
| `Shutter` | 机械快门 | 全屏取景时按下快门；手持时快门不响应，也不出声 |
| `Flash` | 闪光放电加一点充电啸叫 | 开着闪光灯拍照时，和快门同时 |
| `FlashSwitch` | 小拨杆的咔嗒 | 按 R 开关闪光灯 |
| `Dial` | 镜头光圈环的一格 | 拖动调参滑条时，读数每变一次响一下 |
| `Button` | 过片扳手回位的咔嗒 | 调参里切换页签、开关网格、重置 |
| `EchoReady` | 很轻的玻璃叮声，带一点混响 | 取景框对准回响、变黄的那一刻，手持和全屏都响 |

## 现状

| 项 | 状态 | 说明 |
| --- | --- | --- |
| 播放入口 | 已实现 | `CameraSoundPlayer`，场景对象 `Gameplay Root/Managers/CameraSoundPlayer`，所有相机声音都调它的静态方法，没有片段时不响 |
| 各处调用 | 已实现 | 举起放下在 `CameraRaiseAnimationHandler`；切换视角、闪光开关、快门、闪光在 `CameraSystemManager`；黄框在 `EchoTargetingUI`；调参在 `CameraTweakUIManager` |
| 片段 | 已接入，待试听 | 用 Freesound 的 CC0 实录切成，8 组都已拖进 `CameraSoundPlayer`，回响声 1 条；音量都是 1，还没在 Play Mode 里听过。来源和切片脚本见 `ArtSource/CameraSound/CLAUDE.md` |

## 注意

- 新加的相机声音从上面 8 组里选，不在相机或 UI 对象上放 AudioSource。
- 调参的三个按钮在 `In-game UI Root` 的 `UIAnimationScope.ownSoundButtons` 里，不出铅笔声，只出 `Button`；新加调参按钮也要加进去。
- `Dial` 按读数文字变化出声，不按滑条数值，所以拖得再快也只在数字跳动时响；`CameraSoundPlayer` 上 `Dial` 还有一个最短间隔，防止一帧跳好几格时连成一片。读数由 `Sync*` 方法改时（重置、退出相机）不出声。
