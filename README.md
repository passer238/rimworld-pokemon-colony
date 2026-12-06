# 环世界宝可梦：开拓营地 (Pokemon Colony)

RimWorld 1.6 / 1.7 大型全图鉴宝可梦模组：**1,025** 种宝可梦、**248** 个特殊形态、**849** 个招式、**314** 项特性，以及内置离线 Wiki。

## 内容概览

- **1,025** 种宝可梦，覆盖全九世代
- **248** 个特殊形态：Mega、超极巨、地区形态、传说合体、太晶等
- **849** 个招式，接入 RimWorld 原生 `AbilityDef`
- **314** 项特性实时运行时结算
- 2,618 张 512×1024 四态动画图集（Walk / Idle / Sleep / Attack）
- 129 关道馆联盟、无限对战塔、8 条传说远征
- 25 种性格、19 条环世界特色词条、11 项殖民者心情记忆

## 安装

1. 将 `PokemonColony` 文件夹放入：
   ```text
   RimWorld/Mods/PokemonColony
   ```
2. 在游戏模组列表中启用「环世界宝可梦」

Wiki 已内置在 `PokemonColony/Wiki`，无需额外安装。

## 游戏内 Wiki 入口

- **选项 → 模组设置 → 环世界宝可梦 → 打开 Wiki**
- **底部「宝可梦图鉴」页签 → 筛选栏右侧「Wiki 百科」**

入口会读取 `PokemonColony/Wiki/index.html`，用默认浏览器离线打开。

## 目录结构

```text
PokemonColony/
  About/          模组元数据、封面与图标
  AnimSheets/     512×1024 四态动画图集
  Data/           PokeWorld 骑乘/钓鱼/招式数据
  Defs/           RimWorld XML 定义
  Languages/      本地化文本
  Patches/        XML Patch
  Sounds/         叫声、SFX 与 BGM
  Source/         C# 源码
  Textures/       全量贴图
  Wiki/           内置离线 Wiki
  1.6/ 1.7/       对应版本的程序集
```

仓库提供 1.6 / 1.7 预编译 DLL；C# 源码位于 `PokemonColony/Source`。本仓库不再包含开发工具、Wiki 源工程与历史归档。

## 测试状态与反馈

本模组仍在持续开发中，**尚未完成全量实机测试**。如遇到报错、贴图缺失、描述不符或其他问题，请到 GitHub Issues 反馈：

https://github.com/passer238/rimworld-pokemon-colony/issues

## 署名与非商业声明

本模组为免费、非商业同人作品。

- 宝可梦角色名称、形象及相关设定版权归 **Nintendo / Creatures / GAME FREAK / The Pokémon Company** 所有。
- 宝可梦像素与动作素材取自 **PMDCollab / SpriteCollab**（**CC BY-NC 4.0**）。
- 道具图标与基础物种数据参考 **PokéAPI**（BSD 3-Clause）。

完整署名见 [`PokemonColony/CREDITS.md`](./PokemonColony/CREDITS.md)。