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
| Reinforcement System | 必需 | 候选列表在运行时从 `RS_Core` 读取 |

## 安装

1. 把 `Bannerlord.ReinforcementTracker` 文件夹复制到游戏的 `Modules` 目录。
2. 在启动器中启用，排在 `Bannerlord.Harmony` 与 `Reinforcement System` 之后。
3. 进入战斗。

## 使用

本补丁不添加任何援军。Reinforcement System 已有候选部队时，按热键打开面板，
可以看到：

- 每个候选部队一行：序号、部队名、阵营（`进攻方` / `防守方`）、抵达倒计时
  `mm:ss`
- 最多 20 行，超出的部分汇总为 `（另有 N 条）`
- 标题显示候选总数
- 面板打开时每 0.5 秒重建一次文本

面板是只读的，不会改变谁参战、抵达延迟或 Reinforcement System 的任何设置。

### 热键

默认：`[`（`InputKey.OpenBraces`）。`Reinforcement Tracker` 分类会出现在
选项 > 按键设置 中，可在游戏内改键；面板底部始终显示当前生效的按键。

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

## 兼容性说明

候选数据通过反射读取 `RS_Core.candidateParties`；若 Reinforcement System 更新后
改名字段或移除字段，面板会显示 `读取失败` 并把原因写进日志，而不是抛出异常。

## 作者

- **Author**: yinlb (yinlb3@foxmail.com)

Last Updated: 2026-12-11
