# 煤火回声 Coal Echoes

[English](README.md) | 中文

> [!TIP]
> **▶ 完整实机流程**可以在[我的作品集](https://guanhao.me/portfolio/coal-echoes#playthrough)或 [YouTube](https://www.youtube.com/watch?v=k3aY5A1Cb9Y) 观看。

<p align="center">
  <a href="https://www.youtube.com/watch?v=k3aY5A1Cb9Y">
    <img src="https://img.youtube.com/vi/k3aY5A1Cb9Y/maxresdefault.jpg" alt="煤火回声完整实机流程 YouTube 视频" width="720">
  </a>
</p>

煤火回声是一款第一人称叙事探索游戏。主角带着已故外公的日记和一张旧合照，回到中国西北一座废弃的洗煤厂。

主角拍下过去留下的痕迹，做一本手账，坐上旧的运煤索道去到山脊。外公当年和工友约好要在那里一起看全厂的灯火，最后没能成行。

结局没有让灯火重新亮起。厂子已经安静下来，群山在月光和风里把它收了进去。这份平静并不抹去离开的人，他们来过这里。主角看见了留下来的东西，记住它，把它带回家，交给下一代。

煤火回声是一份安静的纪念，献给几十年都在这样的厂子里工作的普通人。我的外公就是其中一位。

关键词：叙事探索 · 摄影 · 手账 · 外公日记 · 煤炭工业 · 工业遗产 · 中国西北 · 家族记忆

## 打开项目

用 Unity 6000.4.6f1 打开，主场景是 `Assets/Scenes/Main Game Scene.unity`，构建列表里只有这一个场景。

## 项目结构

```diff
 ./
 ├── Assets/
 │   ├── Scenes/                    主场景
 │   ├── Scripts/
 │   │   ├── MainMenu/              报纸主菜单、照片转场、开场演出
 │   │   ├── In-Game Systems/       相机拍照、角色移动、输入、物品检视、回响、手账、提示、独白、过场文字
 │   │   ├── Player Panel/          玩家面板：相册、手账、外公日记、背包
 │   │   ├── UI Animation/          DOTween 按钮、页签、面板动效
 │   │   ├── Environment/           索道运行、沙尘、热浪、月光
 │   │   └── Terrain/               MapMagic 地形高度源与接缝处理
 │   ├── Narrative/                 游戏文字 JSON：外公日记、内心独白、任务提示、过场文字、报纸、开场文字
 │   ├── Art Resources/             模型、材质、UI、第三方素材包
 │   ├── Prefabs/                   UI 预制体和手账装饰预设
 │   ├── Settings/                  HDRP Volume、热浪与沙尘资源
 │   ├── TerrainData/               地形数据（Git LFS）
 │   └── Plugins/                   DOTween、MapMagic、TextMesh Pro
 ├── ArtSource/                     美术源文件，主要是 Blender 工程（.blend）和 Python 建模、贴图脚本
 ├── TerrainReferences/             真实地形高度图和导入记录
+├── Docs/                          人类接口：我的设计全部先写在这里，里面的内容由我全局把控
 │   ├── design.md                  设计文档：关卡、键位、系统组成、关卡流程，给人阅读
 │   ├── script.md                  剧本：按场次写玩家从打开游戏到结尾经历的事情
 │   ├── game-text.md               按出现顺序汇总游戏里的全部文字，供通读
 │   ├── art-resources.md           按关卡列要做的美术资源和用途
 │   ├── sound-effects.md           按关卡列要做的音效、环境声和用途
 │   ├── json-*.md                  外公日记、内心独白、任务提示、过场文字的可改正文，游戏用的 JSON 由它们生成
 │   ├── Specs/
 │   │   ├── Levels/                每关一份 Spec，对照设计文档列出已实现、未实现和待确认的内容
 │   │   └── Systems/               跨关卡系统的 Spec：回响、回响取景提示、月光、相机音效、UI 音效
 │   ├── ai-rules/                  给 AI 助手的规则，写明上面每份文档该怎么改；单独放，文档正文里不写给 AI 的说明
 │   ├── References/                Spec 用到的参考图
 │   └── tech-stack.*.md            引擎、插件、地形与美术工具，中英文各一份
 ├── ReadmeBackup/                  改写前的旧 README 备份
 ├── AGENTS.md                      给 AI 助手的工作规则（Codex 读取）
 ├── CLAUDE.md                      引用 AGENTS.md（供 Claude Code 读取）
+├── README.md                      中英文项目介绍，文档门户入口，供人类阅读了解本项目
 └── CONTEXT.md                     项目术语
```

## 文档

- [设计文档](Docs/design.md)：关卡、键位、系统组成、关卡流程
- [剧本](Docs/script.md)：按场次写的剧情
- [游戏文本](Docs/game-text.md)：按出现顺序汇总游戏里的全部文字
- [美术资源列表](Docs/art-resources.md)：按关卡列要做的美术资源和用途
- [音效列表](Docs/sound-effects.md)：按关卡列要做的音效和环境声
- 关卡 Spec：[开场与第一关](Docs/Specs/Levels/opening-level-one-spec.md)、[第二关](Docs/Specs/Levels/level-two-spec.md)、[第三关](Docs/Specs/Levels/level-three-spec.md)、[第四关](Docs/Specs/Levels/level-four-spec.md)
- 系统 Spec：[回响系统](Docs/Specs/Systems/echo-system-spec.md)、[回响取景提示](Docs/Specs/Systems/echo-targeting-spec.md)、[月光](Docs/Specs/Systems/moonlight-spec.md)
- [外公日记](Docs/json-grandpa-diary.md)：日记正文，日记 JSON 的来源
- [技术栈](Docs/tech-stack.zh-CN.md)
