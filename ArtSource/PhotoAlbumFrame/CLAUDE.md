# ArtSource/PhotoAlbumFrame/

## 用途

相册、手账和拍照后飞入手账的照片相框贴图。玩家用现代相机拍的照片配奶油色冲印相纸，外公 1980 年的合影配泛黄老相纸，两种都带一张柔和投影。

## 内容

- `Scripts/make_album_frames.py`：用 Pillow 生成三张图，`python -I Scripts/make_album_frames.py <项目根目录>` 直接写进 `Assets/Art Resources/UI/Player Panel/Photo Album/`。
  - `Photo_Album_Print_Frame_16x9.png`（1672 × 941）：奶油色相纸，细纸纹和斜向微光，外缘一圈深一档的边，中间透明，透明区外一圈细深色描边。
  - `Photo_Album_Old_Frame_16x9.png`（1672 × 941）：由同目录 `Photo_Album_Thumbnail_Frame_16x9.png` 裁掉外圈暗边、提亮后挖出同样的透明区。
  - `Photo_Album_Print_Shadow.png`（256 × 256）：暖黑色模糊矩形，导入时 Sprite 九宫格边 96。

## 与其他部分的关系

- `Assets/Prefabs/Photo_Thumbnail_Prefab.prefab`：`PhotoFrameOverlay` 用冲印相纸，颜色白色；第一个子物体 `Shadow` 是投影（Sliced，Pixels Per Unit Multiplier 6，向右下偏）。`PhotoThumbItem` 的 Old Photo Frame 填老相纸，`MatchFrameTo` 按文件名给 `GroupPhoto_1980.png` 换上；相册网格、手账顶栏和手账画布都调用它。
- 场景 `In-game UI Root/PhotoPreviewUIRoot/Photo FrameBG`：`PhotoFrameOverlay` 用冲印相纸，`Shadow` 是投影（Multiplier 2），`AlbumDim` 是从相册打开大图时压暗相册页的暖黑半透明层，由 `CameraPhotoPreviewUIManager` 只在相册打开时显示，和大图一起靠 `Photo FrameBG` 上的 CanvasGroup 淡入淡出，拍照后的预览不压暗也不走这个渐变；从相册打开 1980 年合影时大图也换成老相纸。
- 场景里 `ScrapbookFlyFeedback` 的 Frame Sprite 是冲印相纸，颜色白色。
- 回响照片的略暖相框由 `EchoPhotoMark` 给 `PhotoFrameOverlay` 乘一层颜色，见 `ArtSource/EchoPhotoMark/CLAUDE.md`。

## 注意

- 透明区固定在 (84, 47) 到 (1588, 894)，即四周各 5%，对应缩略图里照片的内缩（240 × 135 里左右 12、上下 7）和大图里照片的内缩（1280 × 720 里 64、36）。改透明区要同时改这两处，以及 `ScrapBookPhotoVisual` 里照片的内缩比例。
- 相纸颜色在贴图里，Image 颜色保持白色；回响的变暖颜色是相对白色的倍数，改了相纸颜色要回头看回响照片的效果。
- 相册页 `AlbumTab` 的宽度随屏幕比例变，`AlbumDim` 每次打开大图时由 `CameraPhotoPreviewUIManager` 按 `albumPage` 引用的相册页对齐，场景里写的大小只是 16:9 下的初值。
- 原来的圆角相框 `Photo_Album_Thumbnail_Frame_16x9_Overlay_Rounded.png` 已不再引用，文件保留。
