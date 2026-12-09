# RimPoke 边缘宝可梦

**English documentation:** [README.en.md](./README.en.md)

RimWorld 1.6 / 1.7 大型全图鉴宝可梦模组：**1,025** 种宝可梦、**248** 个特殊形态、**849** 个招式、**314** 项特性，以及内置离线 Wiki。

当前版本：**v6.10.0**

**语言支持：** 内置简体中文与英文。将 RimWorld 语言切换为 **English** 即可使用英文名称、描述与界面；原文中文保持不变。

## 内容概览

- **1,025** 种宝可梦，覆盖全九世代
- **248** 个特殊形态：Mega、超极巨、地区形态、传说合体、太晶等
- **849** 个招式，接入 RimWorld 原生 `AbilityDef`
- **314** 项特性实时运行时结算
- 2,618 张 512×1024 四态动画图集（Walk / Idle / Sleep / Attack）
- 129 关道馆联盟、无限对战塔、8 条传说远征
- 25 种性格、19 条环世界特色词条、11 项殖民者心情记忆

## 技能与特效的环世界化改造

- 849 个招式全部使用 RimWorld 原生 `AbilityDef`：射程环、AOE 预览、冷却、施法读条与目标合法性判断，可直接接入原版征召、掩体、视线与 AI 逻辑。
- 按即时战斗重新分类：单体 / 直线 / 扇形 / 环形 AOE、近战突进、远程弹道、蓄力大招、场地陷阱、团队强化、异常控制与濒死保护，冷却与威力按 RimWorld tick 节奏标定。
- 314 项特性由运行时结算，直接参与移动、命中、伤害、冷却与状态系统；升级领悟、TM 自选传授、进化继承全部招式。
- 18 属性独立的多帧施法 / 命中 / 近战 / AOE 特效，弹道带属性拖尾与异形飞行旋转；场地陷阱、天气、强化与异常状态拥有独立地面 / 角色叠加层。
- 所有特效贴图为 POT 二值透明 PNG，图集按实际宽度自适应 512×1024 / 1024×2048 切格，适配 1.7 并行渲染与显存预算。

## 安装

1. 将 `RimPoke` 文件夹放入：
   ```text
   RimWorld/Mods/RimPoke
   ```
2. 在游戏模组列表中启用「RimPoke 边缘宝可梦」

Wiki 已内置在 `RimPoke/Wiki`，无需额外安装。

## 游戏内 Wiki 入口

- **选项 → 模组设置 → RimPoke 边缘宝可梦 → 打开 Wiki**
- **底部「宝可梦图鉴」页签 → 筛选栏右侧「Wiki 百科」**

入口会读取 `RimPoke/Wiki/index.html`，用默认浏览器离线打开。

## 目录结构

```text
RimPoke/
  About/          模组元数据、封面与图标
  AnimSheets/     512×1024 四态动画图集
  Defs/           RimWorld XML 定义
  Languages/      本地化文本
  Patches/        XML Patch
  Sounds/         叫声、SFX 与 BGM
  Source/         C# 源码
  Textures/       全量贴图
  Wiki/           内置离线 Wiki
  1.6/ 1.7/       对应版本的程序集
```

仓库提供 1.6 / 1.7 预编译 DLL；C# 源码位于 `RimPoke/Source`。

## 测试状态与反馈

本模组仍在持续开发中，**尚未完成全量实机测试**。如遇到报错、贴图缺失、描述不符或其他问题，请到 GitHub Issues 反馈：

https://github.com/passer238/rimworld-rimpoke/issues

## 署名与非商业声明

本模组为免费、非商业同人作品。

- 宝可梦角色名称、形象及相关设定版权归 **Nintendo / Creatures / GAME FREAK / The Pokémon Company** 所有。
- 宝可梦像素与动作素材取自 **PMDCollab / SpriteCollab**（**CC BY-NC 4.0**）。
- 道具图标与基础物种数据参考 **PokéAPI**（BSD 3-Clause）。

完整署名见 [`RimPoke/CREDITS.md`](./RimPoke/CREDITS.md)。
