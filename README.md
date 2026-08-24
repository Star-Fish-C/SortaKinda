# SortaKinda 4.0 中文版

SortaKinda 是一个用于 Final Fantasy XIV / Dalamud 的自动背包整理插件。本分支以重构前的经典界面为产品基线，并移植主库 3.x 的规则、配置迁移和排序改进。

## 主要特点

- 四个主背包页面以 2×2 方式同时显示。
- 选择左侧规则后，直接单击或矩形拖选背包格子。
- 右键清除，`Ctrl+Z` / `Ctrl+Y` 撤销和重做。
- 支持主背包与兵装库，不开放鞍囊和雇员库存。
- 支持名称、分类、稀有度、职业、装备套装、品质、等级、价格等完整过滤和多级排序。
- 规则全角色共享，槽位布局按角色保存。
- 自动迁移 3.x 配置，并兼容 2.x 备份码和旧配置文件。
- 简体中文与英文可切换。
- 不依赖 KamiLib、KamiToolKit 或 Git 子模块。

## 构建

要求 .NET 10、`Dalamud.NET.Sdk/15.0.0` 以及一份 API15 Dalamud 运行时。不要把本机 Dalamud 绝对路径提交到仓库。

```powershell
./build-local.ps1 -DalamudHome "F:\FF14\dalamud" -NuGetPackages "C:\Users\Administrator\.nuget\packages"
```

也可以预先设置 `DALAMUD_HOME` 和 `NUGET_PACKAGES`，然后不带路径参数运行脚本。

## 测试状态

本仓库可以在没有游戏本体的电脑上完成构建和纯逻辑测试。涉及库存原生结构、游戏 Addon 和原生整理菜单的功能，必须按 [游戏内验收清单](docs/GAME_TEST_CHECKLIST.md) 在安装了 FF14 的电脑上验证后才能作为稳定版发布。

## 许可

保留原项目许可证与版权信息。主库参考来源和取舍记录见 [上游对照记录](docs/UPSTREAM_NOTES.md)。
