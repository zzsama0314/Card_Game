# 2047 项目导读与完整游戏路线图

## 1. 先给结论

这个项目已经不是空工程，而是一个可运行的三路线卡牌战斗原型：

- 有探索场景：点击移动、NPC 追逐、进入战斗、领取奖励。
- 有完整的基础战斗回合：抽牌、出牌、敌方 AI、路线结算、胜负判断。
- 有卡组编辑入口：背包、收藏、卡组上限和同类卡数量限制。
- 有规则层单元测试：目前有 68 个 EditMode 测试、2 个 PlayMode 测试。

但如果目标是“一款可以发布给玩家玩的完整小游戏”，当前仍然是原型，而不是成品。核心战斗完成度较高，产品层还缺主菜单、关卡结构、存档、失败处理、内容管理、音频、教学、设置、发布流程和足够的内容量。

建议把“完整游戏”定义为：

> PC 平台、离线单机、30 至 60 分钟流程、三路线卡牌战斗、3 至 5 个敌人或关卡、可编辑卡组、战斗奖励、存档、主菜单、胜负结算、可打包运行。

先完成这个规模，再考虑联网、商业化或长期养成。

## 2. 如何运行和体验

Unity 版本：`2022.3.62f3c1`

构建场景顺序：

1. `Assets/Scenes/SampleScene.unity`
2. `Assets/Scenes/BattleScene.unity`

构建会从探索场景开始。进入战斗时加载 `BattleScene`，战斗结束或投降后返回 `SampleScene`。开发时也从 `SampleScene` 开始体验完整流程。

基本操作：

- 探索场景：鼠标左键点击地面移动。
- 靠近 NPC 后会触发追逐和对话。
- 点击对话中的 Yes 进入战斗。
- 战斗场景：点击手牌，再点击一个路线进行部署。
- 点击结束回合，等待敌方 MCTS 搜索和战斗结算。
- 空格键也可以结束玩家回合。
- 探索场景按 B 打开背包。
- 胜利后回到探索场景，靠近奖励 NPC 按 E 领取奖励。

## 3. 项目地图

### 场景

`SampleScene` 是探索和养成场景：

- `Node07_Reconstruction`：节点 07 的悬空遗迹场景、外围岚港、深档案库、观测台、灯光、碰撞与装饰层。
- `GameManager`：挂载 `CollectionManager`，保存收藏和当前卡组。
- `Player`：挂载 `ClickToMove` 和 `NavMeshAgent`。
- `Main Camera`：挂载 `CameraFollow`。
- `NPC1`：挂载 `NpcController` 和 `BattleNpcInteraction`，负责追逐、对话和加载战斗。
- `RewardNPC`：核对胜利标记并发放奖励。
- `BackPackCanvas`：挂载 `BackpackUI`，负责收藏和卡组编辑。

`BattleScene` 是战斗场景：

- `BattleManager`：战斗流程总控。
- `BattleCanvas`：挂载 `UIManager`。
- `BattlePresentation`：运行时自动挂载到战斗 Canvas，负责视觉层、提示动画和阶段反馈。
- `CardPrefab`、`CardSlot`、`CretureIcon`：手牌、卡槽和场上生物显示。

### 脚本目录

`Assets/Script` 按职责分层，命名空间与目录一致：

| 目录 | 命名空间 | 内容 |
| --- | --- | --- |
| `Core/` | `Game.Core` | 卡牌数据与资产、玩家/战斗状态 |
| `Battle/` | `Game.Battle` | 规则、战斗流程、MCTS、隐藏信息、战斗表现 |
| `Progress/` | `Game.Progress` | 收藏/卡组/奖励状态、剧情内容与播放 |
| `World/` | `Game.World` | 点击移动、摄像机、NPC、场景氛围、奖励 NPC |
| `UI/` | `Game.UI` | 战斗 UI、背包、卡牌悬停 |

### 核心脚本

| 文件 | 职责 |
| --- | --- |
| `Assets/Script/Core/CardData.cs` | 运行时卡牌快照、效果枚举和稳定 `cardId` |
| `Assets/Script/Core/CardDefinition.cs` | 单张卡牌的 ScriptableObject 数据资产 |
| `Assets/Script/Core/CardLibrary.cs` | 卡牌注册表、默认卡组和资产校验 |
| `Assets/Script/Core/CardCatalog.cs` | 通过 Resources 加载 CardLibrary 的运行时入口 |
| `Assets/Script/Core/PlayerData.cs` | 玩家牌库、手牌、弃牌堆、路线生物和能量 |
| `Assets/Script/Core/BattleState.cs` | 一局战斗的完整状态和深拷贝 |
| `Assets/Script/Core/BattleLogEntry.cs` | 规则层结构化效果日志条目 |
| `Assets/Script/Core/TestCardFactory.cs` | 兼容门面，转发到 CardCatalog |
| `Assets/Script/Battle/BattleRules.cs` | 纯规则层，处理合法动作、出牌、战斗、死亡、胜负 |
| `Assets/Script/Battle/BattleManager.cs` | Unity 层流程控制、回合协程、敌方 AI 调用、UI 刷新 |
| `Assets/Script/Battle/HiddenInformationSampler.cs` | 给敌方 AI 生成不泄漏玩家隐藏手牌的观察状态 |
| `Assets/Script/Battle/MCTSAI.cs` | 蒙特卡洛树搜索，输出带 `cardId` 的行动计划 |
| `Assets/Script/Progress/CollectionManager.cs` | 收藏、卡组、奖励、跨场景持久（委托 CollectionState） |
| `Assets/Script/Progress/CollectionState.cs` | 与场景对象分离的玩家进度数据 |
| `Assets/Script/UI/UIManager.cs` | 战斗 UI 绑定、手牌、生物、详情、按钮 |
| `Assets/Script/Battle/BattlePresentation.cs` | 战斗视觉风格、阶段提示、动画和反馈 |
| `Assets/Script/UI/BackpackUI.cs` | 背包和卡组编辑 |
| `Assets/Script/World/NpcController.cs` | 探索 NPC 的巡逻、追逐、交互冷却和朝向 |
| `Assets/Script/World/BattleNpcInteraction.cs` | NPC 对话选项、剧情标记和加载战斗场景 |
| `Assets/Script/World/NpcProfile.cs` | NPC 参数配置（ScriptableObject） |
| `Assets/Script/World/RewardNPC.cs` | 奖励预览和领取（数据由 CollectionManager 提供） |

### 测试

`Assets/Tests/EditMode` 当前共 68 个测试：

- `BattleRulesTests.cs`（10）：回合结算时机、法术统一入口、隐藏信息、MCTS 合法计划（按 cardId 校验）、双路胜负、守护溢出、占点判定、同力量中立、亡语。
- `BattleRulesBaselineTests.cs`（6）：路线伤害平均分摊与余数、支援目标、冲锋先手、系统重置双向回手、能量法术、狂暴的战斗/占控差异。
- `CardLibraryTests.cs`（7）：库资产校验、唯一 ID/名称、默认卡组 24 张、定义字段往返、重复/空 ID、未知默认卡组引用、运行时 CardCatalog 加载。
- `SceneIntegrityTests.cs`（4）：两个场景无 Missing Script、BattleScene 序列化引用完整、构建首场景为 SampleScene。
- `Node07SceneTests.cs`（1）：节点 07 碰撞、路线与 NavMesh 连通性。
- `NpcArchitectureTests.cs`（2）：岚的配置与战斗 NPC 预制体结构。
- `StoryContentTests.cs`（3）：剧情序列完整性、选项和标记唯一性。
- `BattleOutcomeTests.cs`（5）：胜负枚举映射、胜利解锁奖励、失败清除奖励、平局清除标记、未结束战斗不改动进度。
- `BattleRuleLimitsTests.cs`（10）：手牌上限烧牌、回手溢出、单路 5 生物上限、超时判定（路线数、总力量、平局）、有限时间结束、效果日志与模拟不记录日志。
- `CardRuleCoverageTests.cs`（20）：由 CardLibrary 驱动的逐卡规则测试，20 张卡每张至少一条行为断言；新增卡牌未补场景会失败。

`Assets/Tests/PlayMode/ClickToMovePlayModeTests.cs`（1）：加载 SampleScene 后点击移动沿 NavMesh 生效。

`Assets/Tests/PlayMode/CollectionRewardPlayModeTests.cs`（1）：SampleScene 中收藏初始化、奖励预览与领取一致。

批处理运行注意：本机 Unity 在测试完成后偶尔不会自行退出，需要手动结束 `Unity.exe`；测试结果在 `-testResults` 指定的 XML 中已完整生成。

## 4. 当前完整流程

```text
启动游戏
  |
  v
探索场景
  |-- 点击地面移动
  |-- 按 B 编辑卡组
  |-- 靠近 NPC
        |
        v
      对话确认
        |
        v
      加载 BattleScene
        |
        v
      BattleManager 读取 CollectionManager 当前卡组
        |
        v
      玩家回合：抽牌、选卡、选路线、结束回合
        |
        v
      敌方回合：隐藏信息采样、MCTS、执行计划
        |
        v
      路线结算：召唤、冲锋、战斗、死亡、占领判断
        |
        +---- 未结束 ----> 下一回合
        |
        +---- 玩家胜利 ----> 标记奖励可用
        |
        +---- 敌方胜利 ----> 战斗结束
                              |
                              v
                         返回探索场景
                              |
                              v
                         奖励 NPC 领取卡牌
```

## 5. 战斗规则流程

### 开局

`BattleRules.StartFirstRound` 会：

1. 双方各抽 3 张起始手牌。
2. 双方再各抽 1 张回合牌。
3. 第一回合能量为 1。
4. 玩家先行动。

因此双方开局手牌实际是 4 张。

### 玩家出牌

1. `UIManager` 记录被选中的手牌。
2. 玩家点击一条路线。
3. `BattleManager.PlayerDeployCard` 检查阶段、能量、手牌归属和法术目标。
4. `BattleRules.FindLegalAction` 从合法动作列表中找到实际动作。
5. `BattleRules.ApplyAction` 扣除能量并移出手牌。
6. 生物进入部署区，等回合末统一召唤。
7. 法术立即结算并进入弃牌堆。

### 敌方回合

1. 玩家结束回合后，状态切换到敌方行动方。
2. `HiddenInformationSampler` 克隆真实状态。
3. 玩家真实手牌和牌库被随机公共卡牌替换。
4. `MCTSAI` 在后台线程中模拟多个未来回合。
5. MCTS 返回最多 12 个合法行动。
6. `BattleManager` 把计划重新映射到真实敌方手牌并逐个执行。
7. 敌方结束行动后进入路线结算。

### 路线结算

1. 双方本回合部署的生物进入各自路线。
2. 支援效果给同路已有友方生物加属性。
3. 冲锋生物先对同路敌方造成一次伤害。
4. 双方路线同时按总力量互相造成伤害。
5. 伤害优先生命值大于 0 的守护生物。
6. 不屈生物第一次致命伤害后保留 1 点生命。
7. 死亡生物进入弃牌堆，并触发出生时配置的亡语。
8. 如果一条路线只有一方有生物，则该路线归该方；如果双方都有生物，则战后剩余总力量更高的一方控制该路线，力量相同则中立。
9. 先控制两条路线的一方获胜。
10. 未分胜负时回合数加 1，双方能量重置并抽牌。
11. 第 30 回合结束仍未分胜负时进入超时判定：控制路线多者胜，其次比较场上总力量，完全相同则平局。

### 能量和牌库

- 每回合最大能量等于当前回合数，最多 10。
- 每回合开始能量回满。
- 牌库抽空后，弃牌堆会洗回牌库。
- 最大手牌数为 10；抽牌、回手或亡语抽牌时若手牌已满，牌会烧进弃牌堆。
- 每条路线最多 5 个生物（含本回合待召唤的部署）。
- 没有疲劳伤害（游戏没有玩家生命值），改用第 30 回合的超时判定保证对局结束。
- 规则层把出牌、召唤、支援、突袭、伤害、死亡、法术、路线归属和胜负写入 `BattleState.log`；MCTS 克隆状态默认关闭日志。

## 6. 卡牌系统现状

当前共有 20 张卡牌定义资产：

- 单卡资产：`Assets/Data/Cards/Card_<cardId>.asset`
- 注册表：`Assets/Resources/CardLibrary.asset`
- 默认卡组：`CardLibrary` 的 `defaultDeck` 字段（8 种卡 × 3 张 = 24 张）

每张卡都有稳定的 `cardId`（例如 `infiltrator`、`system_reset`），AI 计划和存档使用 ID，显示名只用于 UI。`CardData` 是运行时快照，`CardDefinition` 是编辑期资产，两者通过 `ToCardData()` 转换。

运行时读取链：

```text
CardLibrary.asset (Resources)
  -> CardCatalog.Library
  -> TestCardFactory.CreateAllCards / CreateTestDeck (兼容门面)
  -> 战斗、收藏、奖励、AI 隐藏信息采样
```

增删卡牌不再需要修改 UI 或战斗代码：

1. 在 Unity 中创建 `2047/Card Definition` 资产，填写唯一 `cardId`。
2. 把它加入 `CardLibrary` 的 `cards` 列表。
3. 需要进入默认卡组时，在 `defaultDeck` 中增加对应条目。
4. 运行 EditMode 测试，`CardLibraryTests` 会检查空 ID、重复 ID、未知默认卡组引用。

已实现的卡牌机制：

- `Tenacious`：首次致命伤害后保留 1 点生命。
- `Guard`：伤害优先分配给守护生物。
- `Deathrattle`：死亡时抽牌。
- `Support`：进场时给同路友方生物加攻击或生命。
- `Charge`：进场时立即攻击同路敌人。
- `Frenzy`：战斗结算时临时增加攻击。
- 法术：单体伤害、获得能量、消灭低力量路线、回手、群体伤害、消灭、抽牌、放逐最高力量生物。

设计上要注意：

- 默认卡组 24 张全部是生物，不含法术。
- 玩家需要在背包中主动删除生物并加入法术。
- 这是当前最容易让第一次试玩体验不完整的地方。
- `CardAssetBuilder` 只用于旧硬编码数据迁移；重新运行会覆盖资产内容，日常改卡请直接编辑资产。

## 7. 当前主要风险

### P0：影响完整流程

1. 没有存档。收藏、卡组和奖励只存在内存中，退出游戏就丢失。
2. 没有主菜单。构建后直接从探索场景开始，缺少开始、继续、设置和退出。
3. 只有一个 NPC 和一场战斗，没有关卡、难度或流程推进。
4. 失败没有任何成本或重试流程，只能重新加载。
5. 默认卡组没有法术，第一次试玩无法完整展示卡牌系统。
6. 游戏可能长时间僵持。没有疲劳、回合上限或平局处理。（2026-11-28 已解决：第 30 回合超时判定，依次比较控制路线数与总力量，仍相同则平局；见第 15 节。）
7. `Task.Run` 启动的 MCTS 没有取消机制。中途离开场景时后台任务仍可能继续运行。

### P1：影响内容扩展和稳定性

1. 卡牌是硬编码数据，不是独立的数据资产。（2026-11-28 已解决：改为 CardDefinition + CardLibrary + 稳定 cardId。）
2. `UIManager`、`BattleManager` 和 `BattlePresentation` 体积较大，职责还会继续膨胀。
3. 所有类型在全局命名空间，项目扩大后容易命名冲突。（2026-11-28 已解决：按 Game.Core/Battle/Progress/World/UI 分层。）
4. 路线伤害平均分配的规则缺少清晰反馈；现有测试已覆盖分摊与余数，但战斗表现仍只显示总结数字。
5. 没有手牌上限、场上上限或重复召唤限制。（2026-11-28 已解决：手牌上限 10、单路生物上限 5；同回合重复召唤仍受能量与路线上限约束。）
6. 敌方观察从所有卡牌中随机采样，没有利用玩家可能构筑的卡组信息。
7. 奖励预览和实际领取逻辑在 `RewardNPC` 中重复实现，未统一走 `CollectionManager.ClaimReward`。（2026-11-28 已解决：预览与领取均走 CollectionManager，NPC 只负责展示。）

### P2：体验和发布质量

1. 没有音频、音乐、卡牌动画音效和战斗节奏配置。
2. 没有新手教学、规则说明、卡牌关键词提示页。
3. 没有设置、分辨率、音量、全屏和键位配置。
4. 没有本地化系统，中文和英文文本混在代码及场景中。
5. 没有针对不同分辨率的 UI 验收。
6. 没有构建流水线、版本号、发布配置或崩溃日志收集。

## 8. 建议的代码阅读顺序

第一遍只理解数据，不改代码：

1. `Assets/Script/Core/CardData.cs`
2. `Assets/Script/Core/CardDefinition.cs`
3. `Assets/Script/Core/CardLibrary.cs`
4. `Assets/Script/Core/PlayerData.cs`
5. `Assets/Script/Core/BattleState.cs`
6. `Assets/Script/Core/CardCatalog.cs`（再看 `Assets/Resources/CardLibrary.asset` 的实际配置）

第二遍理解规则（`Assets/Script/Battle/BattleRules.cs`）：

1. `BattleRules.StartFirstRound`
2. `BattleRules.GetLegalActions`
3. `BattleRules.ApplyAction`
4. `BattleRules.ResolveCombatTurn`
5. `BattleRules.ResolveCombat`
6. `BattleRules.ApplyDamage`
7. `BattleRules.CleanupDeaths`
8. `BattleRules.UpdateLaneOwnership`
9. `BattleRules.CheckWinner`

第三遍理解 Unity 流程：

1. `Assets/Script/Battle/BattleManager.cs` → `Start`
2. `BattleManager.PlayerDeployCard`
3. `BattleManager.ResolveEnemyTurnRoutine`
4. `Assets/Script/Battle/HiddenInformationSampler.cs` → `CreateEnemyObservation`
5. `Assets/Script/Battle/MCTSAI.cs` → `FindBestTurn`
6. `Assets/Script/UI/UIManager.cs` → `RefreshAll`
7. `Assets/Script/Battle/BattlePresentation.cs` → `ApplyBattlePhase`

最后理解跨场景流程：

1. `Assets/Script/Progress/CollectionManager.cs`
2. `Assets/Script/Progress/CollectionState.cs`
3. `Assets/Script/World/NpcController.cs` + `BattleNpcInteraction.cs`
4. `Assets/Script/UI/UIManager.cs` → `OnReturnClicked`
5. `Assets/Script/World/RewardNPC.cs`
6. `Assets/Script/UI/BackpackUI.cs`

## 9. 做成完整游戏的阶段计划

### 阶段 0：建立基线

目标：

- 让 Unity Test Runner 可稳定运行。
- 确认两个场景都能进入且没有 Missing Script。
- 修复构建首场景和返回流程。
- 记录当前所有规则行为，作为改造基线。

验收：

- EditMode 测试全部通过。
- 从探索场景能进入战斗、获胜、返回并领取奖励。
- 从失败和投降都能正确返回探索场景。

### 阶段 1：数据与架构（2026-11-28 已完成）

目标：

- 用 ScriptableObject 保存卡牌。✅
- 用卡牌 ID 而不是显示名称关联卡牌和 AI 计划。✅
- 把收藏、卡组、奖励和存档数据从场景对象中分离。✅ `CollectionState`
- 给代码加入命名空间和目录分层。✅ `Game.Core/Battle/Progress/World/UI`

验收：

- 增删一张卡牌不需要修改 UI 或战斗代码。✅ 编辑 `CardDefinition` 资产并更新 `CardLibrary`
- 卡牌重复、缺失、错误 ID 能被测试发现。✅ `CardLibraryTests`

验证记录见第 13 节。

### 阶段 2：规则补全（2026-11-28 已完成）

目标：

- 决定最大手牌、最大场上生物、疲劳和回合上限。
- 写完所有关键词和法术的测试。
- 增加卡牌效果日志，便于调试和复盘。
- 给 AI 和玩家使用完全相同的规则入口。

验收：

- 每张卡至少有一个规则测试。
- 每局一定能在有限时间内结束。
- MCTS 计划能逐条重放且全部合法。

### 阶段 3：战斗体验

目标：

- 清晰显示选卡、选路、费用不足和无效目标。
- 增加部署预览、伤害数字、死亡动画和路线占领导演。
- 把敌方行动展示为玩家能理解的节奏，而不是瞬间批量执行。
- 完成不同分辨率的 UI 验收。

验收：

- 新玩家不看说明也能完成第一场战斗。
- 所有关键状态变化都有视觉或文字反馈。

### 阶段 4：AI 和难度

目标：

- 增加简单、普通、困难三档 AI。
- 不同难度改变搜索预算、随机性或策略权重。
- 做固定种子对局和回归测试，避免 AI 改动悄悄破坏平衡。

验收：

- 简单 AI 可被新玩家击败。
- 困难 AI 不会稳定卡死或超时。

### 阶段 5：游戏循环

目标：

- 增加主菜单、关卡选择或地图节点。
- 做 3 至 5 个敌人，每个敌人有独立卡组和规则修正。
- 把胜利、奖励、失败、重试和继续连接成完整循环。
- 完成首次启动、继续游戏和退出流程。

验收：

- 玩家能从主菜单开始，连续完成全部关卡并看到通关结算。
- 失败后可以重试，不需要关闭游戏。

### 阶段 6：养成与存档

目标：

- 保存收藏、当前卡组、已完成关卡和当前进度。
- 增加明确的奖励获得反馈和卡组推荐入口。
- 至少有 30 至 40 张可用卡牌和 3 套可玩的构筑方向。

验收：

- 退出并重新进入后进度完整恢复。
- 三套构筑都能击败至少一个关卡。

### 阶段 7：表现与内容

目标：

- 添加音乐、音效、过场和战斗音画反馈。
- 统一中英文、字体、术语和卡牌描述。
- 增加教程和关键词帮助。
- 完成设置、暂停、音量、全屏和分辨率。

### 阶段 8：发布

目标：

- 锁定内容，修复严重问题。
- 完成性能、内存、分辨率和长时间运行测试。
- 配置版本号、发布场景、图标、安装包和发行说明。
- 保存可复现的最终构建。

验收：

- 从干净机器启动安装包，可以完成整个游戏流程。
- 没有阻塞流程的报错、丢档或无法结束的战斗。

## 10. 第一课练习

先不要改代码，完成三个观察任务：

1. 打开 `SampleScene` 运行，走到 NPC 身边，记录从追逐开始到进入战斗的每个状态变化。
2. 在战斗中玩两个回合，说明为什么玩家第一次结束回合时不会立即结算伤害。
3. 查看 Console 中的 `[Battle]` 日志，记录一次完整的敌方 MCTS 计划摘要和路线状态。

下一课从“阶段 0：建立基线”开始。先稳定运行和测试，再改架构，避免还没理解规则就开始大范围重构。

## 11. 阶段 0 验证记录（2026-11-28）

### 环境与命令

- Unity：`D:\UNITY\2022.3.62f3c1\Editor\Unity.exe`
- EditMode：26/26 通过（阶段 0 当时）；阶段 1 新增 CardLibraryTests 后为 33/33。
- PlayMode：1/1 通过。
- 批处理命令：

```powershell
Unity.exe -batchmode -nographics -projectPath "D:\UNITY\2047" `
  -runTests -testPlatform EditMode `
  -testResults "D:\UNITY\2047\Logs\EditModeTests.xml" `
  -logFile "D:\UNITY\2047\Logs\EditModeTests.log"
```

- 两套测试均未出现编译错误、Missing Script 或 NullReference；日志中只有 licensing IPC 的非致命异常。
- 本机 Unity 在测试结束后可能停留在 `Unity.exe` 进程，需要手动结束；测试结果 XML 在退出前已经写出。

### 本轮修复

- 构建首场景从 `BattleScene` 改为 `SampleScene`，并新增 `SceneIntegrityTests.BuildSettingsStartFromSampleScene` 防回归。
- 修复本文档中仍引用已删除 `SimpleNPCInteraction.cs` 的偏差，更新为 `NpcController`、`BattleNpcInteraction`、`NpcProfile`。
- 新增 `SceneIntegrityTests`：扫描两个场景的 Missing Script，检查 `BattleScene` 的 `BattleManager`/`UIManager` 关键引用。
- 新增 `BattleRulesBaselineTests`：锁定伤害分摊、支援、冲锋、回手、能量和狂暴的当前行为，作为后续重构基线。

### 已确认

- EditMode 测试可以稳定批量运行。
- 两个场景都能在编辑器中加载，且没有 Missing Script。
- SampleScene 的节点 07 碰撞、路线和 NavMesh 连通性通过测试。
- PlayMode 下 SampleScene 可以加载，玩家点击移动沿 NavMesh 生效。
- 构建首场景已修正为 `SampleScene`。

### 尚未自动验证（需要手动试玩）

- 从探索场景走到岚、完成对话、进入战斗、获胜、返回探索场景并领取奖励的完整链路。
- 战败与投降的返回流程。投降当前只加载 `SampleScene`，不会写入 `StoryFlags.BattleLost`，与战败的剧情反馈不一致（见第 12 节 P0-2）。（2026-11-28 已修复：投降改为走 `BattleManager.Surrender()`，按失败结算，见第 14 节。）

## 12. 代码阅读补充发现（2026-11-28）

以下问题是逐文件阅读代码后新增的记录，与第 7 节重复的条目会标注。严重度沿用 P0/P1/P2。

### P0：会直接破坏流程或奖励

1. **胜负判定依赖中文字符串。** `BattleManager.GameOver` 用 `message.Contains("玩家获胜")` 决定是否写入胜利标记和发放奖励（`BattleManager.cs:249`）。任何文案改动都会静默切断奖励流程。建议直接读取 `state.winner`，或把结算结果做成枚举。（2026-11-28 已修复：新增 `BattleOutcome` 枚举与 `BattleRules.GetOutcome`，进度结算与战斗表现都只读枚举，见第 14 节。）
2. **投降不写失败标记。** `UIManager.OnSurrenderClicked` 只调用 `SceneManager.LoadScene("SampleScene")`（`UIManager.cs:617-621`），没有设置 `StoryFlags.BattleLost`。因此主动投降与战败的返回体验不一致，也不会播放失败回响。阶段 0 的“失败和投降都能正确返回”验收需要按当前行为记录或统一。（2026-11-28 已修复：`UIManager.OnSurrenderClicked` 先调用 `BattleManager.Surrender()`，投降与战败共用同一结算入口并写入 `BattleLost`。）
3. **构建首场景仍是战斗场景。** `EditorBuildSettings.asset` 中 `BattleScene` 排在 `SampleScene` 之前。构建版本会跳过探索和剧情，直接进入一场没有前因的战斗。（2026-11-28 已修复：`SampleScene` 已调到第一位，并新增 `SceneIntegrityTests.BuildSettingsStartFromSampleScene` 防回归。）

### P1：结构债和可测试性

1. **AI 计划按卡名回映射。** `BattleManager.cs:173` 用 `state.enemy.hand.FirstOrDefault(card => card.cardName == planned.cardName)` 找牌。同名卡有多张时只能匹配第一张，且 `CardData` 没有唯一 ID。（2026-11-28 已修复：`CardData.cardId`、`BattleAction.cardId`，MCTS 计划携带 ID，按 ID 映射；`BattleRulesTests` 断言计划必须是稳定 ID。）
2. **`FindLegalAction` 依赖引用相等。** `BattleRules.cs:91` 用 `== card` 比较手牌对象。当前 UI 传入的正是同一引用所以可用，但任何“复制卡牌再出牌”的调用都会静默失败。接口应改为按索引或稳定 ID 查找。（2026-11-28 已修复：优先按 `cardId` 查找手牌索引，空 ID 时保留引用匹配兼容测试/旧数据。）
3. **法术结算后路线归属可能短暂过期。** 法术的 `ApplyAction` 只调用 `InvalidateLaneOwners`（`BattleRules.cs:159`），它仅在“当前归属方的该路已空”时清零；如果法术改变了双方力量但没有清空路线，`laneOwner` 会保留旧值，直到下次战斗结算才由 `UpdateLaneOwnership` 重算。UI 在法术回合可能显示陈旧的控制状态。
4. **“收藏”实际上是全卡目录，不是已拥有卡牌。** `CollectionManager.InitializeCollection` 一开始就把全部 20 张卡各 3 份放进 `collection`（`CollectionManager.cs:38-49`）。奖励只是再添加一张副本，玩家从未真正“缺少”某张卡。这与 README 中“领取奖励加入收藏”的成长感不一致，也让奖励预览失去意义。
5. **奖励逻辑存在两条路径。** `RewardNPC.ClaimReward` 直接操作 `collection` 和 `hasUnclaimedReward`（`RewardNPC.cs:129-143`），没有走 `CollectionManager.ClaimReward`。预览和实际领取各自 `Random.Range`，无种子、不可复现、无法单测。（2026-11-28 已修复：`CollectionManager.RollRewardPreview` + `ClaimPendingReward` 统一预览与领取，NPC 只负责展示。）
6. **运行时 UI 依赖场景现有元素。** `StoryDirector.BuildUI` 用 `FindObjectsOfType<Text/Image>` 推断字体和圆角精灵（`StoryDirector.cs:356-366`），`BattlePresentation` 依赖 `UIManager` 已序列化的字段做二次排版。换场景或删掉示例 UI 会静默退化。建议把字体/精灵做成显式引用或资源。

### P2：体验和维护性

1. **大量运行时 `new GameObject` 与 `Instantiate`。** `BattlePresentation` 每次进入战斗都重建网格、扫描线、横幅等；`UIManager.RefreshAll` 每次刷新都会销毁并重建手牌、生物图标和 ghost 卡。手牌/场面变大后会有明显 GC 和布局开销。
2. **全局 `Time.timeScale` 与 `FindObjectOfType`。** `StoryDirector.BeginModal` 用全局时间缩放暂停游戏，并 `FindObjectOfType<ClickToMove>()` 查找玩家（`StoryDirector.cs:263-272`）；`BackpackUI` 也直接改 `Time.timeScale`。多个模态 UI 叠加时可能互相覆盖缓存的缩放值。
3. **MCTS 对象分配量大。** 每次模拟都 `BattleState.Clone()` 深拷贝双方牌库、手牌、路线和部署；隐藏信息采样再创建 20 张卡。搜索预算只有 360ms，实际迭代数会受分配影响。后续可考虑结构共享或轻量状态表示。
4. **路线伤害平均分配缺少可视化。** `ApplyDamageToGroup` 把伤害平均分给同组生物（`BattleRules.cs:349-361`），并把余数给第一个目标。（2026-11-28 已补充规则测试，覆盖多目标平均分摊和余数归属；战斗表现仍只显示总结数字。）

### 文档偏差（已在本次修复）

1. 第 3 节核心脚本表仍列 `SimpleNPCInteraction.cs`，该文件已被删除，实际由 `NpcController.cs` + `BattleNpcInteraction.cs` + `NpcProfile.cs` 承担。该表已更新。
2. README 的“尚未完成”列表仍准确，不需要改动。

## 13. 阶段 1 验证记录（2026-11-28）

### 已完成

- **卡牌资产化**：新增 `CardDefinition`（每张卡的 ScriptableObject）和 `CardLibrary`（注册表 + 默认卡组）。
- **资产位置**：`Assets/Data/Cards/Card_<cardId>.asset`，注册表 `Assets/Resources/CardLibrary.asset`。
- **稳定 ID**：`CardData.cardId`；`BattleAction.cardId`；MCTS 计划按 ID 回映射；`FindLegalAction` 优先按 ID 查找。
- **数据分离**：`CollectionState` 保存收藏、卡组、奖励待领取 ID 和剧情标记；`CollectionManager` 只做 Unity 生命周期与操作入口。
- **奖励统一**：`CollectionManager.RollRewardPreview` / `ClaimPendingReward`；`RewardNPC` 不再直接改收藏。
- **命名空间与目录**：
  - `Assets/Script/Core` → `Game.Core`
  - `Assets/Script/Battle` → `Game.Battle`
  - `Assets/Script/Progress` → `Game.Progress`
  - `Assets/Script/World` → `Game.World`
  - `Assets/Script/UI` → `Game.UI`
  - `Assets/Editor` → `Game.EditorTools`
- **迁移工具**：`Assets/Editor/CardAssetBuilder.cs` 生成 20 张卡和默认卡组（菜单 `2047/Rebuild Card Library`）。它用于一次性迁移，重复运行会覆盖资产内容。

### 验证结果

- 卡牌资产生成成功：20 张 `CardDefinition`，默认卡组 24 张。
- EditMode：33/33 通过。
- PlayMode：1/1 通过。
- 新增 `CardLibraryTests`（7 个）：库校验、唯一 ID/名称、默认卡组、字段往返、重复/空 ID、未知默认卡组引用、运行时加载。
- 场景与预制体没有 Missing Script；脚本移动后 GUID 保持不变，场景引用正常。

### 验收对照

| 验收项 | 结果 |
| --- | --- |
| 增删卡牌不改 UI/战斗代码 | 通过：编辑 CardDefinition + CardLibrary |
| 重复/缺失/错误 ID 可被测试发现 | 通过：CardLibraryTests |
| 收藏/卡组/奖励数据从场景对象分离 | 通过：CollectionState |
| 命名空间与目录分层 | 通过：5 个运行时命名空间 + Editor |

### 后续注意

- “收藏”仍然初始包含全部卡牌各 3 份，奖励会在其上追加副本；真正的“拥有/未拥有”模型留给阶段 6。
- 尚未做存档；`CollectionState` 已按可序列化的列表结构组织，后续可以直接接入。
- `CardAssetBuilder` 会覆盖手改内容；日常内容制作应直接编辑资产，或后续改成“只创建缺失资产”的工具。

## 14. P0 修复验证记录（2026-11-28）

### 本轮修复

1. **胜负判定去字符串。** 新增 `Assets/Script/Core/BattleOutcome.cs`（`None / PlayerVictory / EnemyVictory`）与 `BattleRules.GetOutcome(state)`。`BattleManager.GameOver` 改为接收 `BattleOutcome`，进度写入和 `BattlePresentation` 的胜利/失败表现都只读枚举，不再调用 `message.Contains(...)`。
2. **投降按失败结算。** `BattleManager` 新增公开 `Surrender()`，走与战败相同的 `GameOver(BattleOutcome.EnemyVictory, ...)`；`UIManager.OnSurrenderClicked` 先调用它再加载 `SampleScene`，因此投降会写入 `StoryFlags.BattleLost` 并触发失败回响。
3. **进度结算下沉到数据层。** `CollectionState.ApplyBattleOutcome(outcome)` 负责标记与奖励状态，`CollectionManager` 仅转发；不依赖场景即可测试。
4. **回归测试。** 新增 `Assets/Tests/EditMode/BattleOutcomeTests.cs`（4 个）：胜利写入 `BattleWon` 并开启奖励、失败写入 `BattleLost` 并清除奖励、未结束不改动进度、`BattleRules.GetOutcome` 的 winner 映射（含 null）。

### 验证结果

- EditMode：37/37 通过（原 33 + 新增 4）。
- PlayMode：2/2 通过。
- 批处理命令与第 11 节相同，本次均正常退出。

### 仍需手动验证

- 在 BattleScene 中主动投降后返回 SampleScene，确认失败回响播放一次、奖励不可领取。
- 正常战败与胜利的返回流程仍需按第 11 节清单试玩一次。

## 15. 阶段 2 验证记录（2026-11-28）

### 规则决策

| 项 | 决定 | 理由 |
| --- | --- | --- |
| 最大手牌 | 10 | 控制 UI 与手牌数量；抽牌/回手/亡语溢出统一烧进弃牌堆。 |
| 单路生物上限 | 5 | 避免单路无限堆叠；判定时计入本回合待召唤部署。 |
| 疲劳 | 不做 | 游戏没有玩家生命值，疲劳伤害没有落点。 |
| 回合上限 | 30 | 牌库可无限循环，必须有时间上限；超时按路线数 → 总力量 → 平局判定。 |

### 本轮改动

1. **统一出牌入口。** `BattleRules.TryPlayCard` 负责校验（`CanPlayCard`）→ 合法动作 → `ApplyAction`；玩家（`BattleManager.PlayerDeployCard`）与敌方 AI 计划执行都改走该入口。
2. **手牌与路线限制。** `MaxHandSize`、`MaxCreaturesPerLane`；`AddCardToHand` 统一处理烧牌，`IsLaneFull` 同时用于 `GetLegalActions`、`CanPlayCard` 与 `ApplyAction` 防御。
3. **超时与平局。** `MaxRounds`；`CheckWinner` 在回合上限执行判定，新增 `winner = 3`、`BattleOutcome.Draw`，进度层平局时清除胜负标记与奖励，表现层显示 `STALEMATE`。
4. **结构化效果日志。** 新增 `BattleLogEntry` 与 `BattleState.log`；出牌、召唤、支援、突袭、伤害、不屈、死亡、法术、路线归属、回合与胜负都会记录。`BattleState.Clone()` 默认关闭日志，MCTS 模拟不受影响。`BattleManager.EffectLog` 暴露完整日志，并在控制台增量输出。
5. **测试补齐。** `BattleRuleLimitsTests`（10）覆盖限制与超时；`CardRuleCoverageTests`（20）由 CardLibrary 驱动，20 张卡每张至少一条规则断言。

### 验证结果

- EditMode：68/68 通过。
- PlayMode：2/2 通过。
- 已知批处理现象：EditMode 运行结束后 Unity 进程可能不退出，结果 XML 已完整写出，需手动结束进程。

### 验收对照

| 验收项 | 结果 |
| --- | --- |
| 每张卡至少有一个规则测试 | 通过：`CardRuleCoverageTests` 由 CardLibrary 自动枚举 |
| 每局一定能在有限时间内结束 | 通过：`MaxRounds` + `EmptyBattleAlwaysTerminatesWithinRoundLimit` |
| MCTS 计划逐条重放且全部合法 | 通过：现有 `MctsProducesLegalPlanOnBackgroundThread` 持续复验 |

### 后续注意

- 手牌上限、路线满员与烧牌目前只在规则层生效，UI 还没有对应提示（阶段 3 处理）。
- 平局没有独立的剧情反馈，返回探索场景后可以再次挑战 NPC；是否需要专门的平局分支留待阶段 5。
- 超时判定的 30 回合是常量，后续做难度时可按关卡覆盖。
