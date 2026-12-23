# ArtSource/Portfolio/GameScreenshots/

## 用途

作品集里带游戏 UI 的截图：`13 Game Screenshots` 整页，`06` 页的 UI 图，`10` 页 Capture Hub 的三张和 `16` 页的报纸主菜单。都是 Play Mode 里截的整屏画面，10.3 是整个 Unity 编辑器窗口。

## 内容

- `Renders/`：文件和 Figma 节点同名，从 3840×2160 的 Game 视图截图缩小或裁切。
  - 13 页，1920×1080：13.1 第二章标题，13.2 报纸主菜单，13.3 和 13.7 厂内手持相机，13.4 全屏相机和调节面板（开网格），13.5 门卫室里拿起值班记录本，右上角是剪铁链那条提示，13.8 相册大图，13.9 门卫室老相框的未发现回响，13.10 背包里查看撬锁工具，13.11 手账（展开 Decos 分类下拉框），13.12 日记第 2 页加独白 M1.5，13.13 厂门前手持相机对准未发现回响，13.14 全屏拍下厂门回响后的 ECHO 印章和独白 M1.6，13.15 相册里的 1980 年合影。
  - 06 页：6.27 手账展开 Decos 页签的裁切，6.28 相册网格加右侧任务提示的裁切。6.29 和 6.30 是第二关 T2.4 拍山路图的全屏取景（1920×1110）：6.29 焦距 38mm，地图还没对进白色虚线，三条滑条都有橙色色带，从画面左下角裁切；6.30 焦距 128mm、光圈 20.3、对焦 1.1 m，地图对进虚线，框和虚线变黄。
  - 10 页：10.1 厂门外手持相机，屏幕里是摩托车和厂门；10.2 相册网格整屏；10.3 Play Mode 中的编辑器，Scene 视图对着厂门和宣传画，Game 视图里开着手账，Hierarchy 里 `In-Scene Objects` 下的中文对象名截图时临时换成了英文。
  - 16 页：16.1 报纸主菜单，“欢迎新职工进厂”标题下弹出游戏自带的英文翻译浮窗，1920×1080，不带鼠标。`16_Deco_Cursor.png` 是 Windows 箭头光标 128 像素一档裁掉空白的单图，箭头尖在左上角。
- `NewspaperMenu_TranslationTip_4K.png`：16.1 的 3840×2160 原图。
- `Scrapbook_OldTabs_LowerStation_4K.png`：3840×2160 原图。第三关山脚始发站里打开手账，左侧是加彩色索引签之前的方块页签，页上是外公合影、两张站里拍的照片和贴纸，顶栏正把索道吊斗贴纸拖到页面上。`Scrapbook_OldTabs_LowerStation_Typing_4K.png` 是同一页的另一版，吊斗贴纸已贴好，文本框处在输入状态，光标停在打到一半的第二行末尾（调 `ScrapBookTextBox` 私有 `EnterEditMode` 后关掉 `onFocusSelectAll` 再 `MoveTextEnd`，否则文字是全选的）。两张都没进 Figma，各有一张加了鼠标的 `_Cursor` 版（拖动版光标在吊斗贴纸中间，输入版在光标右边）。旧页签是 Play Mode 里临时换回来的（按钮自身的 `Side_Btn_BG` 底图，关掉 `Tab`，图标棕色、80 大小居中，打开的签压暗 0.85），场景里仍是彩色签。
- `Gate_Grandpa_Diary_4K.png`：3840×2160 原图，没进 Figma。第一关厂门口，按真实流程停在 T1.3：右上角是没勾的 Read the first page，日记开在第 1 页，侧栏只开了日记页签。视角不正对大门：读档朝向 227 度，往右转 12 度、往上抬 7 度，左边是摩托车，右边是门卫室的门。`Gate_Grandpa_Diary_Strong_4K.png` 是没选的一版，转 22 度、抬 10 度。选定那版在修好页签贴图左侧的阴影竖带后按同一角度重拍过，Strong 版没重拍，还带着那条竖带。`Gate_Grandpa_Diary_2K.png` 是选定那版等比缩成的 2560×1440。
- `Summit_Night_Photo_16x10.png`：2560×1600（16:10），没进 Figma。拍时把 Game 视图临时设成 3840×2400，再等比缩小；UI 按高度缩放，同比例下排版和直接用 2560×1600 拍一样。第四关月夜山头观景平台，按真实流程停在 T4.4，站在矿洞井架挪到站房西侧后的新站位（平台东侧靠前栏杆）附近，位置随机偏了约 0.4 米；焦距拉到回响允许的上限 28mm（实际 27.93，滑条 0.377，28.04 以上就超限不出黄框），朝向 145.9 度、往山下压 9.5 度，左下角调节面板停在 Camera 页签。黄框对上山脊夜景回响，显示 Undiscovered Echo；月亮出了画面，只在左上角留一片光；厂区在站台左边角外、画面中间偏右，月夜里很暗。往下压太多夜空出画，回响也判定不成。后处理滑条会写进 Volume Profile，截图时不要动。
- `add_cursor.py`：把 Windows 自带的箭头光标（`C:/Windows/Cursors/aero_arrow.cur` 的 64 像素一档）按指定坐标贴到截图上，`python -I add_cursor.py <输入> <输出> <x> <y> [尺寸]`，坐标从左上角算，指的是箭头尖。
- `repair_tab_shadow.py`：把截图里旧页签贴图左侧那条阴影竖带换成新阴影，不重拍、其余像素不动。先在 Play Mode 里把页签分别用新旧贴图、叠在纯黑和纯白背景上截 4K 图（打开面板、四个页签都解锁、切到截图里打开的那个页签），界面在线性空间混合，每个像素是背景的仿射函数，由此反推原截图竖带处的背景，再按新贴图合成。参数和缩放裁切的找法写在脚本开头；6.27、6.28 是 4K 裁切后缩到 0.625 倍，10.3 里的 Game 视图是 0.506 倍，偏移用梯度互相关找。
- `grab_editor_window.cs`：Unity MCP `execute_code` 的一次性脚本，把编辑器主窗口的各个面板逐个画进贴图拼成 10.3，不读屏幕。

## 与其他部分的关系

- Figma `13 Game Screenshots`（`800:49`）：13.1 到 13.5 是 `984:95` 到 `984:99`，13.7 是 `984:100`，13.8 是 `1092:287`，13.9 是 `984:102`，13.10 是 `1092:288`，13.11 是 `1092:289`，13.12 是 `1092:290`，13.13、13.14 是 `984:106`、`984:107`，13.15 是 `1092:291`。13.6 山路图在 `../GateCover/`。
- Figma `06 Scene Build, Night Ride and UI`（`641:651`）：6.27 是 `1092:292`，6.28 是 `1092:293`。总排版 Copy 的 07 页（`1051:708`）UI 区是 2×2：6.27 `1092:301`，6.28 `1092:306`（右侧裁到 1730 宽，不含任务提示），6.29 `3129:481`，6.30 `3130:482`。同页的 6.22 在 `../GateCover/`。
- Figma `10 Capture Hub`（`641:691`）：10.1 是 `985:112`，10.2 是 `1092:294`，10.3 是 `1092:303`。
- Figma `CE · 16 / Gameplay / The Search`（`1051:1477`）：16.1 是 `1083:164`，鼠标是单独的 `16 Deco Cursor`（`1083:165`），箭头尖对着 4K 原图的 (560, 635)。图右侧的 NOTE 文字是 `1083:162`，说明报纸用中文、悬停看英文。同页其余四张图是 13 页的副本，其中 13.5 是 `1051:1495`，13.6 是 `1051:1496`。
- 除 10.3 外截图没有脚本，是用 Unity MCP `execute_code` 在 Play Mode 里点 Continue 后调游戏自己的方法拍的。

## 注意

- 重拍前先备份 `Application.persistentDataPath` 下的六个存档目录，拍完按备份还原并删掉多出来的照片，逐个核对哈希。
- 举相机要调 `PhotoModeInputRouter` 的私有 `OnCameraTogglePerformed`，切全屏和快门同理调 `OnCameraViewTogglePerformed`、`OnShutterPerformed`；直接调 `CameraSystemManager.EnterCameraMode` 不放举起动画，相机模型停在场景里的原位，画面右边只露一角。
- 传送用 `PlayerMovementManager.TeleportTo`，俯仰角是私有字段 `pitch`；一个 `EditorApplication.update` 回调抛异常会挡住后面的回调，空引用要先排除（`InspectUIManager` 不在查看时是隐藏的，要带 `FindObjectsInactive.Include` 找）。
- 13.13 和 13.14 要厂门回响还没发现：临时把 `Echo/DiscoveredEchoes.json` 清空、`Progress.json` 的 `hintIndex` 改成 4 并去掉已播的 M1.6，按厂门回响的站位拍。其余用第一关后段的存档。
- 相册的照片列表只在启动时读一次，临时改了清单后要用反射把 `CameraPhotoAlbumUIManager.fileNames` 换成 `CameraPhotoStorage.LoadManifest()` 再 `Refresh`。13.8、13.15、6.28 和 10.2 里的相册是在厂内和厂门口新拍的五张加合影，存档里原来的照片是旧雾。
- 已播过的独白要先从 `InnerMonologueUIManager` 的私有 `playedIds` 去掉才能再播；独白要按键才收起，截完要停协程、调私有 `Release` 把控制还回去。
- Player's Panel 刚 `Open` 时会翻回日记，`ShowScrapBook` 要等打开动画后再调；Decos 页签是调 `ScrapBookUIManager` 私有 `allDecosBtn` 的 `onClick`；只展开分类下拉框（All、Stickers、Stamps、Text Boxes）是调私有 `decoCategoryBtn` 的 `onClick`。13.11 的下拉框是重拍后只把下拉框那块（4K 图上 816,324 到 1016,570）贴回原 4K 截图，背景和其余部分保持原图。
- 10.3 的英文对象名是在 Play Mode 里改的，退出 Play Mode 自动还原，场景里仍是中文名；Hierarchy 面板窄，名字要短（如 Lighting、Highway、Mine Portal），长了会被截断。
- 编辑器截图不能用 `InternalEditorUtility.ReadScreenPixel`，它读的是屏幕，Unity 被别的窗口挡住时会截到别的程序。`grab_editor_window.cs` 用的是内部的 `GUIView.GrabPixels`，Unity 版本升级后可能改名。
- 按真实流程拍某一步，就把 `Progress.json` 写成那一步刚出现时的状态：关卡号、`hintIndex` 指到该提示、`doneTasks` 空、之前的独白和使用点都记上；第四关还要 `Echo/DiscoveredEchoes.json` 带上前面拍过的回响。Continue 后各关流程管理器会把玩家放到读档点。T1.3 翻到日记第一页先出 Hmm...，点掉出 M1.5 时勾掉，T4.2 一翻到第四页就勾掉、离开这页时播 M4.2，面板打开动画放完后把 `Time.timeScale` 设成 0 就能慢慢调角度。Game 视图会接到真实鼠标的移动把视角带走，先调 `PlayerMovementManager.SetPlayerMovementControl(false, true)` 锁住，再直接设玩家朝向和 Main Camera 的俯仰。游戏里坐吊斗全程是白天，只在到站前的黑屏里切月夜，之后输入关掉，所以真实流程里拍不到月夜乘索道，月夜往山下拍只能在第四关山头。
- 查看物品的图（13.5 和 `../GateCover/` 的 13.6）：存档写到对应那一步，Continue 后传送到物品前，直接设 Main Camera 的本地俯仰（关了移动控制后私有字段 `pitch` 不再生效），再调 `InspectUIManager.StartInspect`；拿起的副本可以直接改旋转和离相机的距离。13.6 的翻译状态是调 `InspectTranslationUI` 私有的 `Begin`，等纸转正后把它的私有字段 `paper` 设成空（它的 `Update` 就不再跟真实鼠标），再按 `PaperTranslation.FindEnglish` 扫出那句话在屏幕上的位置，调 `TranslationTip.Show`。第二关读档进 207 会先播 M2.3，要先记进已播的独白，否则提示不出、独白挡在画面上。
- 截图里没有鼠标：游戏用的是系统光标，由 Windows 画在最上层，`ScreenCapture` 只截 Unity 自己渲染的画面。要鼠标就用 `add_cursor.py` 事后贴上。作品集里图缩得小，烤进图里的光标看不清时，像 16 页那样在 Figma 里单独放一层光标。
- 报纸翻译浮窗跟着真实鼠标走，编辑器里鼠标不在 Game 视图上会被隐藏。16.1 是先关掉 `NewspaperTranslationTip` 组件，再按它 `Update` 里的算法手动设 `Box` 的文字、大小、轴心和位置后截的。
- 带彩色页签的 10 张（13.8、13.10、13.11、13.12、13.15、6.27、6.28、10.2、10.3 和 `../EmotionCurve/` 的 4.4）都用 `repair_tab_shadow.py` 修过竖带，`Renders/` 和 Figma 两页里都是修过的图。
- 页码在手写字体里显示成 “/ of /”，是字体的 1 长得像斜线，不是截图问题。
