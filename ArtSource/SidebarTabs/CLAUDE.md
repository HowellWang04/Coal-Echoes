# ArtSource/SidebarTabs/

## 用途

Player's Panel 左侧四个页签按钮的索引签贴图。四个签共用一张白色贴图，各自染一种低饱和的颜色，像笔记本里的彩色分隔页。

## 内容

- `Scripts/make_sidebar_tab.py`：用 Pillow 生成 `Side_Tab.png`（300 × 240），`python -I Scripts/make_sidebar_tab.py <项目根目录>` 直接写进 `Assets/Art Resources/UI/Player Panel/Scrapbook/Side Icons/`。签身近白带细纸纹，外侧两个圆角，内侧平直插进页面下面，外缘一圈灰色描边（染色后成为签色的深一档），右下方烘了一层柔和投影。

## 与其他部分的关系

- 场景 `PlayerPanelUIRoot/PanelContainer/SidebarContainer` 下四个按钮各有一个第一个子物体 `Tab`，用这张图（Sliced，Pixels Per Unit Multiplier 2），锚点和轴心都在右侧中点，是按钮的 Target Graphic；按钮自己的 Image（旧的 `Side_Btn_BG.png`）关掉不用。签的颜色写在各自 `Tab` 的 Image 颜色上，图标 `Icon` 统一染成棕色墨线。
- `PlayerPanelUIManager` 的 Sidebar Tabs 一组参数决定签的宽度：没打开的签窄，打开的签往外多伸一截，切换时宽度和图标位置一起补间；打开的签再按 `ProjectUIAnimationProfile` 的 Sidebar Active Brightness 稍微压暗一点。悬停缩放、锁定变淡、引导脉动和点不开时的抖动沿用原来的 `UIButtonTweenFeedback` 和 `PlayerPanelUIManager` 逻辑。

## 注意

- 贴图左边 14、上边 10、下边 22 像素是投影留白，签宽参数里的 Tab Shadow Margin 就是左边这段留白换算成的 UI 单位；改了留白要同步这个值和导入时的九宫格边。
- 按钮所在的 `SidebarContainer` 用 VerticalLayoutGroup 控制按钮宽度，所以签的宽度改在子物体 `Tab` 上，不要改按钮本身。
- `Icon` 必须是按钮的直接子物体且名字不变，引导脉动和抖动按名字找它。
- 投影是把签身形状平移贴到新画布上再模糊，不能用 `ImageChops.offset`：它会把贴到右边缘的签身绕回最左边，模糊后在签的外侧留一条均匀的深色竖带，打开的签压在亮背景上很显眼。
