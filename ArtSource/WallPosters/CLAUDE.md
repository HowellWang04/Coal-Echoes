# ArtSource/WallPosters/

## 用途

厂门外围墙上的两张旧宣传画：把 `WallMurals` 的男检修工和女化验员合成进带纸边和标语的海报，四边撕裂做旧，用贴花贴到砖墙上。

## 内容

- `make_wall_posters.py`：用固定种子生成两张 1536 × 2048 的带透明通道海报，写到 `Assets/Art Resources/Environment/WallMurals/`，同时在 `Previews/` 存一份垫砖色的小图。布局、标语和底色在开头的 `POSTERS`。
- `PlacePosters.cs`：Unity MCP execute_code 的一次性脚本，照原贴图设导入，生成 `_Poster` 材质，把场景里的两个贴花换材质、改尺寸、挪到位；不保存场景。
- `Previews/`：海报预览。

## 与其他部分的关系

- 人物来自 `Assets/Art Resources/Environment/WallMurals/` 的 `*_Faded.png`，原图不动。海报贴图和材质在同一目录，名字把 `_Faded` 换成 `_Poster`。
- 场景对象 `In-Scene Objects/工厂围墙/Gate Wall Murals/` 下两个贴花，在从厂外看大门左边、柱子和门柱之间的短墙上，左边检修工，右边化验员。它们还是原 `_Faded_Decal` 预制体的实例，材质、尺寸、透明度和位置是场景里的覆盖。

## 注意

- 字体用系统的华文中宋和黑体，换机器重新生成前要确认字体在。
- 贴花只影响颜色，砖缝的凹凸从纸面透出来，这是想要的效果。
- 标语行不生成孔洞，保证读得出来。
