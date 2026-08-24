# 主库 3.x 对照记录

参考仓库：`https://github.com/MidoriKami/SortaKinda`

## 已采用

- `InventoryTypeExtensions`：统一可视槽位与 ItemOrder 槽位映射。
- 独立过滤器与排序器：支持主库 3.x 的全部规则类型。
- `CodeGenerator`：为多态规则生成 JSON 类型映射，并继续读取 3.x 判别符以保证配置兼容。
- `LegacyPresetMigrator`：读取 2.x 备份码并生成稳定 GUID。
- `PresetManager`：3.x 规则导入导出框架。

## 改造后采用

- `SortingController`：框架线程创建不可变库存快照，后台线程只运行纯托管规划器，回到框架线程复核物品 ID、数量、品质和来源槽位后才交换 ItemOrder；失效计划最多重算两次。
- `InventorySortPlanner`：以稳定目标映射替换旧版冒泡式交换，具体规则优先于宽泛规则，名称、物品 ID 和原位置作为稳定兜底。
- 请求调度：移除 `Parallel.ForEach` 原生访问，100 次连续请求最多保留当前轮和一轮补充整理。
- `FileHelpers`：改为按文件串行、临时文件写入和原子替换，读取失败不覆盖原文件。
- `InventoryRenderer`：保留物品图标和通用映射，重写为旧版四背包 2×2 视图及直接矩形选区。
- `RuleSet` / `SlotSet`：仅作为内部模型，配置 UI 不向用户暴露 SlotSet。
- 原生整理菜单接管：保留为默认关闭的实验选项，无法识别事件时放行游戏原操作。

## 明确不采用

- 主背包逐页切换。
- 用户手动创建和管理 SlotSet。
- 后台线程读取或交换 FFXIV 原生库存数据。
- 无条件替换游戏原生整理菜单。
- 首轮开放鞍囊、雇员或其他未经游戏内验证的库存。

## 兼容性说明

3.x 使用类名作为 JSON 多态判别符。V4 暂时继续读取和写出这些判别符，以避免破坏现有 3.x 配置；重命名规则类型时必须同时提供迁移映射，不能直接改名。
