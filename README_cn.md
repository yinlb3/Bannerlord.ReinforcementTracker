# Bannerlord.ReinforcementTracker

<p align="center" style="font-size: 24px; border: none;">
  <a href="README.md">English</a> | <strong>中文</strong>
</p>

《骑马与砍杀2：霸主》模组 Reinforcement System 的配套补丁，在战斗中列出已排队的
援军候选部队。

## 依赖

| 模块 | 是否必需 | 原因 |
|---|---|---|
| Mount & Blade II: Bannerlord | 必需 | 仅单人模式 |
| Bannerlord.Harmony | 必需 | 补丁修改了选项界面，使其列出本模组的键位分类 |
| Bannerlord.MBOptionScreen | 必需 | 提供设置界面 |
| Reinforcement System | 必需 | 候选列表在运行时从 `RS_Core` 读取 |

## 安装

1. 把 `Bannerlord.ReinforcementTracker` 文件夹复制到游戏的 `Modules` 目录。
2. 在启动器中启用，并排在 `Bannerlord.Harmony` 与 `Reinforcement System` 之后。
   这个顺序是必需的：候选列表在运行时从 `Reinforcement System` 读取，简体中文的
   覆盖词条也靠 RT 后加载才能生效。
3. 进入战斗。

## 使用

本补丁不添加任何援军。在 Reinforcement System 会运行的战斗中，面板默认自动以
紧凑视图显示（`自动显示`）。紧凑视图只列出推演为会增援的候选；没有这样的候选时，
退回列出最前面的几行。按热键在紧凑视图和完整表格之间切换（`自动显示` 关闭时，
按热键显示面板）；完整表格列出当前所有候选，按抵达时间由近到远排成表格：

| 列 | 含义 |
|---|---|
| `#` | 序号 |
| `阵营` | 从玩家视角看：家族（蓝）、友方（绿）、敌方（红） |
| `家族` | 部队所属家族名 |
| `部队` | 部队名 |
| `类型` | 领主、巡逻队、村民、民兵、商队、盗匪；其他类型显示为“部队” |
| `人数` | 部队人数 |
| `距离` | 与你在地图上的距离 |
| `倒计时` | 距离抵达剩余的时间 |
| `增援状态` | 按 RS 规则推演这支部队是否会增援 |

`增援状态`按 Reinforcement System 自己的判定推演：按到达顺序逐支判断，假定期间无阵亡，
判「增援」的部队先把战力计入，再判断下一支。显示为「增援」或「不增援」。平衡门和
所有评分函数都直接调用 Reinforcement System 本身，只有它的评分常量需要从程序集里读回；
如果读取失败，表头会带 `*`，底部说明使用内置常量，避免把降级值当成实时值。

面板是纯叠加图层，不接管鼠标，角色和视角始终可操作。完整表格每页 20 行，用两个
可改键翻页（默认 PageUp/PageDown）：最后一页的下一页回到第一页，第一页的上一页
回到最后一页。底部显示当前按键和页码。表格只列出当前候选；部队到达后
Reinforcement System 会把它从候选中移除，所以不再显示“已加入/已放弃”。

面板是只读的，不会改变谁参战、抵达延迟或 Reinforcement System 的任何设置。

## 设置

- **列**：`人数`、`距离`、`倒计时` 各有三种显示方式：数值、等级、隐藏。
  等级分别是 大/中/小、近/中/远、即将/接近/较远。
- `显示增援状态` 控制是否显示这一列，不影响推演。
- `紧凑行数`（1–20，默认 5）：紧凑视图显示的行数。
- `自动显示`（默认开）：战斗开始时自动显示紧凑视图。
- **阵营** 组过滤行：全部、家族、友方、敌方；勾选“全部阵营”会同时选中下面三项。
- **类型** 组过滤行：全部、领主、巡逻队、村民、民兵、商队、盗匪、其他；勾选
  “全部类型”会同时选中所有类型。
- **面板**：`水平位置`（Left/Center/Right，默认 Right）、`垂直位置`
  （Top/Center/Bottom，默认 Top）、`水平偏移`、`垂直偏移`（0–600，默认 40）、
  `背景不透明度`（0–100，默认 40）。
- **高级**：`日志级别`，Off（默认）、Brief、Full。Brief 每场战斗写首批候选；
  Full 写每支候选和完整评分字段。

### 热键

默认：`[`（展开/收起）、`PageUp` / `PageDown`（上一页/下一页）。三个键都在
选项 > 按键设置 的 `Reinforcement Tracker` 分类里，可在游戏内改键。

### 面板无法绘制时

Gauntlet prefab 加载失败时，按热键改为把同样的内容输出到信息栏（左上角消息），
并在下一场战斗中重新尝试加载 prefab。

### 日志

`%USERPROFILE%\Documents\Mount and Blade II Bannerlord\Configs\ModLogs\ReinforcementTracker_yyyyMMdd_HHmmss.log`：
每次启动新建一个文件，记录时间戳、绑定的 `RS_Core` 类型、解析到的倒计时成员，
每个会话最多记录 30 条错误。

## 构建

只需要 .NET SDK：游戏程序集来自 NuGet 的 `Bannerlord.ReferenceAssemblies.Core` 与
`Bannerlord.ReferenceAssemblies.Native`（版本见 csproj 的 `BannerlordReferenceVersion`，
仅编译期引用，不随模块发布），`net472` 引用程序集由
`Microsoft.NETFramework.ReferenceAssemblies` 提供，Harmony 从 NuGet 取
（`Lib.Harmony`，仅编译期），所以没装游戏的机器也能构建。

```
dotnet build -c Release
```

`dist\` 即模块根目录：构建把 `SubModule.xml`（其中 `$version$` 取自项目 `<Version>`）、
`bin\Win64_Shipping_Client`、`GUI\Prefabs`、`ModuleData` 组装进去。

加 `-p:DeployToGame=true` 会把组装好的模块再复制到 `<GameFolder>\Modules`。
`GameFolder` 依次回落到 `BANNERLORD_GAME_DIR` 环境变量与默认 Steam 路径，只影响
部署；也可以用 `-p:GameFolder=...` 或 `-p:DeployRoot=...` 指定：

```
dotnet build -c Release -p:DeployToGame=true -p:GameFolder="D:\Games\Mount & Blade II Bannerlord"
```

## 本地化

- `ModuleData\Languages\CNs`：简体中文
- `ModuleData\Languages\CNt`：繁体中文
- 其他语言没有随模组发布译文；英文文本写在 `src\Texts.cs` 中，作为缺少词条时的回退
- `ModuleData\Languages\CNs\LOC-rs-cns.xml`：Reinforcement System 的简体中文
  文本（复制自 RS V3.0.9）。RS 未部署自己的 `LOC-cns.xml` 时，战斗播报仍能
  显示中文；RT 在 RS 之后加载，这些词条会优先生效。升级 RS 后请对照新版本
  同步本文件。

## 兼容性说明

候选数据通过反射读取 `RS_Core.candidateParties`；若 Reinforcement System 更新后
改名字段或移除字段，面板会显示 `读取失败` 并把原因写进日志，而不是抛出异常。

## 作者

- **Author**: yinlb (yinlb3@foxmail.com)

Last Updated: 2026-12-21
