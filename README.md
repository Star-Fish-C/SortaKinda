# SortaKinda 中文版

SortaKinda 是一个用于 XIVLauncher/Dalamud 的背包整理插件。

这个分支基于 [MidoriKami/SortaKinda](https://github.com/MidoriKami/SortaKinda) 修改，主要目标是提供中文界面，并在后续加入个人使用习惯相关的 UI 和功能调整。

## 功能简介

SortaKinda 可以让你按自己的习惯整理背包，不再依赖游戏内 `/isort` 的固定排序方式。

你可以定义不同的规则集，决定：

- 哪些物品可以进入某一组槽位
- 这些物品按什么顺序排列
- 匹配规则的物品应该放到背包里的哪些位置
- 未分配槽位如何排序
- 是否在物品变化、切换职业、切换地图、登录等事件后自动整理

每个规则集通常由两部分组成：

- **过滤规则**：判断某个物品是否属于这组规则
- **排序规则**：决定匹配物品之间的排列顺序

![image](https://github.com/MidoriKami/SortaKinda/assets/9083275/0e5dc299-bd9c-41f3-b967-4613c617c8b9)

## 过滤规则

过滤规则用于决定哪些物品可以进入某个规则集。

当前插件中包含多种过滤方式，例如：

- 任意物品
- 名称/正则匹配
- 武器
- 防具
- 高品质
- 可染色
- 可修理
- 不可交易
- 唯一物品
- 装备等级
- 物品品级
- 物品 ID
- 商店售价
- 稀有度
- 物品 UI 分类

名称过滤支持正则表达式。比如输入 `Prism` 可以匹配 `Clear Prism` 和 `Glamour Prism`。你也可以使用更复杂的正则来匹配特定物品。

![image](https://github.com/MidoriKami/SortaKinda/assets/9083275/7b314475-3f25-4cf8-bc33-0db678472488)

## 排序规则

排序规则用于决定匹配物品的排列顺序。

当前插件中包含多种排序方式，例如：

- 名称
- 装备等级
- 物品品级
- 物品 ID
- 商店售价
- 稀有度
- 品质
- 数量
- 套装物品
- 物品 UI 分类

每个排序规则都可以切换正向/反向。例如物品品级可以从低到高，也可以从高到低。

多个排序规则同时存在时，后面的规则会作为前面规则排序相同情况下的进一步比较。

## 槽位集

槽位集用于决定匹配某个规则集的物品应该放到背包中的哪些格子。

你可以在配置界面中选择背包槽位，插件会记住槽位选择顺序。整理时，物品会按规则集和槽位顺序填入对应位置。

![image](https://github.com/MidoriKami/SortaKinda/assets/9083275/96def8a1-8966-443e-9ea0-cff03f4ea8cb)

## 当前修改内容

- 增加中文本地化入口 `SortaKinda/Localization/Loc.cs`
- 汉化主配置窗口、标签页、按钮和提示文本
- 汉化规则集与槽位集配置界面
- 汉化过滤规则和排序规则名称
- 汉化规则配置弹窗中的主要文本
- 汉化插件简介和命令帮助文本

## 构建说明

构建此插件需要：

- .NET SDK
- 可访问 NuGet 和 Dalamud NuGet 源
- 本机存在 Dalamud 开发文件目录

如果使用代理，可以在 PowerShell 中设置：

```powershell
$env:HTTP_PROXY="http://127.0.0.1:7890"
$env:HTTPS_PROXY="http://127.0.0.1:7890"
```

然后执行：

```powershell
dotnet restore
dotnet build SortaKinda.sln -c Release
```

如果出现类似下面的错误：

```text
Dalamud installation not found at ...\XIVLauncher\addon\Hooks\dev\
```

说明当前电脑缺少 Dalamud 开发文件。需要在安装并运行过 XIVLauncher/Dalamud 的电脑上构建，或通过 `DALAMUD_HOME` 指定包含 `Dalamud.dll` 的目录。

## 上游项目

原项目地址：

<https://github.com/MidoriKami/SortaKinda>

本项目为个人修改版，主要用于中文界面和个人功能调整。
