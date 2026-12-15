# Coal Echoes

English | [中文](README.zh-CN.md)

> [!TIP]
> **▶ Watch the full playthrough** on [my portfolio](https://guanhao.me/portfolio/coal-echoes#playthrough) or on [YouTube](https://www.youtube.com/watch?v=k3aY5A1Cb9Y).

<p align="center">
  <a href="https://www.youtube.com/watch?v=k3aY5A1Cb9Y">
    <img src="https://img.youtube.com/vi/k3aY5A1Cb9Y/maxresdefault.jpg" alt="Coal Echoes full playthrough on YouTube" width="720">
  </a>
</p>

Coal Echoes is a narrative exploration game played in first person. Carrying their late grandfather’s diary and an old group photo, the protagonist returns to an abandoned coal washing plant in northwest China.

The protagonist photographs traces of the past, keeps a scrapbook, and rides the old coal cableway up to the ridge where the grandfather and his coworker had planned to watch the plant’s lights, a trip they never made.

The ending does not bring the lights back. The plant has gone quiet, and the mountain has taken it in under the moon and the wind. That peace does not erase the people who left. They were here. The protagonist sees what remains, remembers it, and carries it home for the next generation.

Coal Echoes is a quiet remembrance of the ordinary people who spent decades working at plants like this one. My grandfather was one of them.

Keywords: Narrative Exploration · Photography · Scrapbook · Grandfather's Diary · Coal Industry · Industrial Heritage · Northwest China · Family Memory

## Authorship, AI use and third-party assets

Coal Echoes is a solo project. I designed the levels and systems and wrote the story.

- **Writing.** I wrote the original Chinese drafts of the story and all in-game text, including the grandfather's diary, the inner monologue, the cutscene text, the ending and the scrapbook notes. For the English text in the game, AI helped turn my drafts into natural English grammar and phrasing. I then reviewed each line and went back and forth with the AI until the wording carried the tone I intended.
- **AI-assisted development.** I used Claude Code and Codex as development assistants, guided by the rules and specs I maintain in `AGENTS.md` and `Docs/`. They draft code and the Blender scripts that generate my own model designs, regenerate the game's JSON files from the text docs, and carry out edits I direct. I review every change. Commits marked `Co-Authored-By: Claude` are edits made this way.
- **AI-generated images.** The concept images for the cableway tower and the early newspaper menu, and the newsprint paper texture of the main menu, were made with an image generator. The clean dormitory textures in the main menu transition were made by editing textures from the Industrial Harbour pack with an image generator.
- **Third-party assets.** The plant and terrain use the scene asset packs, terrain textures, fonts and HDRI listed in the [tech stack](Docs/tech-stack.en.md). The four music tracks are CC0 pieces from Freesound by txirimiri and Andrewkn. Sound effects are CC0 recordings from Freesound and recordings from the Sonniss GDC bundles, cut and mixed with the scripts in `ArtSource/`.

## Opening the project

Open with Unity 6000.4.6f1. The main scene, and the only scene in the build list, is `Assets/Scenes/Main Game Scene.unity`.

## Project structure

```diff
 ./
 ├── Assets/
 │   ├── Scenes/                    Main scene
 │   ├── Scripts/
 │   │   ├── MainMenu/              Newspaper main menu, photo transition, opening sequence
 │   │   ├── In-Game Systems/       Camera and photos, movement, input, inspection, echoes, scrapbook, hints, monologue, cutscene text
 │   │   ├── Player Panel/          Player panel: album, scrapbook, grandpa's diary, backpack
 │   │   ├── UI Animation/          DOTween button, tab and panel motion
 │   │   ├── Environment/           Cableway movement, sandstorm, heat haze, moonlight
 │   │   └── Terrain/               MapMagic terrain height source and seam fix
 │   ├── Narrative/                 Game text JSON: grandpa's diary, inner monologue, hints, cutscene text, newspaper, opening
 │   ├── Art Resources/             Models, materials, UI, third-party packs
 │   ├── Prefabs/                   UI prefabs and scrapbook decoration presets
 │   ├── Settings/                  HDRP volumes, heat haze and sandstorm assets
 │   ├── TerrainData/               Terrain data (Git LFS)
 │   └── Plugins/                   DOTween, MapMagic, TextMesh Pro
 ├── ArtSource/                     Art source files, mainly Blender projects (.blend) and Python modeling and texture scripts
 ├── TerrainReferences/             Real-world heightmaps and import notes
+├── Docs/                          The human interface: I write every design here first and keep all of its contents under my control
 │   ├── design.md                  Design doc: levels, controls, systems and level flow, written for people to read
 │   ├── script.md                  Script: the story scene by scene, from opening the game to the ending
 │   ├── game-text.md               Every line of in-game text in the order it appears, for reading straight through
 │   ├── art-resources.md           Art assets to make for each level and what they are for
 │   ├── sound-effects.md           Sound effects and ambience to make for each level and what they are for
 │   ├── json-*.md                  Editable text of grandpa's diary, inner monologue, hints and cutscenes; the game's JSON is generated from these
 │   ├── Specs/
 │   │   ├── Levels/                One spec per level, checked against the design doc: what is built, what is not, what is still open
 │   │   └── Systems/               Specs for systems that span levels: echoes, echo targeting, moonlight, camera sound, UI sound
 │   ├── ai-rules/                  Rules for AI assistants on how to edit each doc above, kept apart so the docs hold no AI instructions
 │   ├── References/                Reference images for the specs
 │   └── tech-stack.*.md            Engine, plugins, terrain and art tools, in English and Chinese
 ├── ReadmeBackup/                  Backup of the README before it was rewritten
 ├── AGENTS.md                      Working rules for AI assistants (read by Codex)
 ├── CLAUDE.md                      Imports AGENTS.md for Claude Code
+├── README.md                      Project overview in English and Chinese, the entry point to the docs for people getting to know the project
 └── CONTEXT.md                     Project glossary
```

## Docs (Chinese)

- [Design doc](Docs/design.md): levels, controls, systems and level flow
- [Script](Docs/script.md): the story scene by scene
- [Game text](Docs/game-text.md): every line of in-game text in the order it appears
- [Art resource list](Docs/art-resources.md): art assets needed for each level and what they are for
- [Sound effects](Docs/sound-effects.md): sound effects and ambience for each level
- Level specs: [opening and level one](Docs/Specs/Levels/opening-level-one-spec.md), [level two](Docs/Specs/Levels/level-two-spec.md), [level three](Docs/Specs/Levels/level-three-spec.md), [level four](Docs/Specs/Levels/level-four-spec.md)
- System specs: [echo system](Docs/Specs/Systems/echo-system-spec.md), [echo targeting](Docs/Specs/Systems/echo-targeting-spec.md), [moonlight](Docs/Specs/Systems/moonlight-spec.md), [UI sound](Docs/Specs/Systems/ui-sound-spec.md)
- [Grandpa's diary](Docs/json-grandpa-diary.md): the diary text, source of the diary JSON
- [Tech stack](Docs/tech-stack.en.md)
