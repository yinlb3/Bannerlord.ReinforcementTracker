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

本补丁不添加任何援军。Reinforcement System 已有候选部队时，按热键打开面板，
候选按抵达时间由近到远排成表格：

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
| `占比` | 该部队加入后其所属阵营的战力占比 |
| `判定` | 该部队加入可能性的估算 |

`占比`不是自己编的概率，而是按 Reinforcement System 的加入规则
（`RS_Calculate_Join`）算出来的：已经通过个人评定的候选，只有在加入后本阵营
战力占比不高于系统门槛时才会真正参战，野战门槛 40%，攻城 35%。占比低于门槛
显示绿色，超过门槛显示红色。实际判定是按整侧部队一次性进行的，所以单支部队
的占比是参考值，不是保证。

`判定`直接调用 Reinforcement System 的评分函数（平衡、关系、性格、MCM 倾向值
和双方战力），和它保持同一套数据；随机 0~10% 的部分无法提前知道，按平均值
代替。`很可能`、`可能`、`边缘`、`不太可能`只表示部队到达时被判定的倾向。

面板是纯叠加图层，不接管鼠标，角色和视角始终可操作。用两个可改键翻页（默认
PageUp/PageDown），底部显示当前按键和页码。表格只列出当前候选；部队到达后
Reinforcement System 会把它从候选中移除，所以不再显示“已加入/已放弃”。

面板是只读的，不会改变谁参战、抵达延迟或 Reinforcement System 的任何设置。

## 设置

`部队` 之后的几列可以在 选项 > 模组设置 > 援军追踪 里关掉。

### 热键

默认：`[`（开关）、`PageUp` / `PageDown`（上一页/下一页）。三个键都在
选项 > 按键设置 的 `Reinforcement Tracker` 分类里，可在游戏内改键。

### 面板无法绘制时

Gauntlet prefab 加载失败时，按热键改为把同样的内容输出到信息栏（左上角消息），
并在下一场战斗中重新尝试加载 prefab。

### 日志

`%USERPROFILE%\Documents\ReinforcementTracker.log`：记录时间戳、绑定的
`RS_Core` 类型、解析到的倒计时成员，每个会话最多记录 30 条错误。

## 构建

只需要 .NET SDK：`net472` 引用程序集由 `Microsoft.NETFramework.ReferenceAssemblies`
包提供，Harmony 从 NuGet 取（`Lib.Harmony`，仅编译期），所以没装游戏的机器也能构建。

游戏安装根目录是 `GameFolder`，依次回落到 `BANNERLORD_GAME_DIR` 环境变量与默认
Steam 路径：

```
dotnet build -c Release
dotnet build -c Release -p:GameFolder="D:\Games\Mount & Blade II Bannerlord"
```

`dist\` 即模块根目录：构建把 `SubModule.xml`（其中 `$version$` 取自项目 `<Version>`）、
`bin\Win64_Shipping_Client`、`GUI\Prefabs`、`ModuleData` 组装进去。

加 `-p:DeployToGame=true` 会把组装好的模块再复制到 `<GameFolder>\Modules`；
改 `DeployRoot` 可把复制目标指到别处做测试。

## 本地化

- `ModuleData\Languages\CNs`：简体中文
- `ModuleData\Languages\CNt`：繁体中文
- 英文文本写在 `src\Texts.cs` 中，作为当前语言缺少词条时的回退
- `ModuleData\Languages\CNs\LOC-rs-cns.xml`：Reinforcement System 的简体中文
  文本（复制自 RS V3.0.9）。RS 未部署自己的 `LOC-cns.xml` 时，战斗播报仍能
  显示中文；RT 在 RS 之后加载，这些词条会优先生效。升级 RS 后请对照新版本
  同步本文件。

## 兼容性说明

候选数据通过反射读取 `RS_Core.candidateParties`；若 Reinforcement System 更新后
改名字段或移除字段，面板会显示 `读取失败` 并把原因写进日志，而不是抛出异常。

## 作者

- **Author**: yinlb (yinlb3@foxmail.com)

Last Updated: 2026-12-13
