# ArtSource/Portfolio/NewspaperPrint/

## 用途

作品集里讲主菜单报纸照片怎么从实时画面变成报纸印刷的图：同一帧按纸墨 shader 一步步打开，每一步一张，到菜单上显示的样子为止，近景对着宿舍楼和围墙里的厂房。

## 内容

- `render_print_stages.cs`：Unity MCP `execute_code` 的一次性脚本，在 Play Mode 停在报纸主菜单时跑，不点 Continue 也不点 Start New Game。用 MainMenuCamera 的临时副本拍一帧，再用运行材质的副本按 Figma 卡片的顺序先打开油墨，再一起打开纸纹和磨损，每一步存 1920 × 1080 和 3840 × 2160 两张到 `Frames/`，不改场景。
- `make_closeups.py`：从 3840 的图里裁同一块宿舍楼和厂房的近景，按 Figma 节点名写进 `Renders/`，裁完删掉 3840 的图；要重裁先重跑 Unity 脚本。
- `Frames/`：三张 1920 × 1080 整帧，不放进 Figma。`1_camera` 相机原图，`2_ink_tone` 只有灰度、对比和洇墨，`3_paper_and_worn_ink` 加纸纹和磨损，即菜单上的照片。
- `Renders/`：Figma 用的三张近景，`8.1_Stage_1_Camera`、`8.2_Stage_2_Ink_Tone`、`8.3_Stage_3_Paper_and_Worn_Ink`，和整帧一一对应。

## 与其他部分的关系

- shader 是 `Assets/Scripts/MainMenu/NewspaperHalftone.shader`，运行材质 `Assets/Art Resources/UI/NewspaperMenu/Halftone/NewspaperSpread.mat`，运行方式见 `../../NewspaperMenu/Spread/Runtime/CLAUDE.md`。
- 作品集 Figma 文件“王冠豪-总排版”第一页的 `08 Newspaper Print Pipeline`（节点 `863:133`），由 `07 Group Photo Pipeline` 复制改成，排在它正下方。三张卡片对应三张近景，编号一致，近景是 `994:121`、`994:122`、`994:124`，前两张左边上下叠放，最终效果放大放在右边；卡片下方的 `Shader credit` 写明 shader 里的网点改自上游，但菜单大小时不显示，三张图都没用到，只在点 Start New Game 后照片放大的开场转场里淡淡出现。

## 注意

- 纸纹和磨损不能拆成两步：单开纸纹强度时这块偏暗的画面平均只变约 1.4 级灰度，看不出来；颗粒、纤维和斑驳是乘在磨损强度上的，要和磨损一起才显出来。
- 卡片是每张多打开一项的累加展示，不是 shader 里的计算顺序；shader 里是先灰度对比，再网点、磨损，最后叠纸纹。
- 只展示到菜单上的样子，不展示点 Start New Game 后的放大和纸墨消退；那段过渡里沙尘、天空和宿舍老化也在同时推进，单用这一帧拍不出来。
- 不能在编辑模式下照 `BakeMenuPhoto.cs` 的做法渲：`OpeningSkyMotion.Prepare` 在编辑模式下清不掉全局雾，谷底是一片橙色沙尘，和菜单上 1980 年的晴天对不上。
- 网点算法改自 Daniel Ilett 的 shaders-halftone（MIT），作品集里引用要保留出处。
