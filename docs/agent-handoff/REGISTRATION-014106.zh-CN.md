# 0.14.106 注册故障复现与修复顺序

基线为 [0df0866](https://github.com/sxl1216/CotW-Wrath/commit/0df086674c2a43348935fb9f02c8d63fa87ff8dd)。证据来自同一次启动的 Player.log 和 GameLogFull.txt。下文只保留可搜索的消息、时间和模块标识，行号仅对应这份样本。本文是修复任务单，尚未在游戏中验证修复。

先做 R1，单独提交并验证。然后用 R2 的诊断区分 R3 和 R4 的触发条件。每项只改对应的注册路径，保留现有 GUID、存档标识和第三方蓝图。最后按文末表格复测。相关背景见[已有回归清单](BUG-REGRESSION.zh-CN.md)和[启动计时方案](STARTUP-PROFILING.zh-CN.md)。

## 先确认运行的是哪份 DLL

这次样本是原始 experimental。GameLogFull 第 16754、16820、16903 行的 CotW 调用栈都包含 `<8e25630a2a5f4d87be7c4c846a219fe2>`。同版本号的本地 fix4-ui 构建使用 `8ce23a4c6039480499d93323a662ba5e`。两包都显示 0.14.106。已核对本次涉及的注册源码与 fix4-ui 对应文件一致，未在 fix4-ui 实机复现。

建议在入口仅打印一次 `typeof(ModEntry).Assembly.ManifestModule.ModuleVersionId` 和当前程序集版本。新编译的 DLL 可能有新的 MVID。复测时记录实际值，不把以上两个值写成白名单。不要用旧包的菜单重叠截图判定新版注册结果。

| 编号 | 日志中可搜索的证据 | 已知边界 |
| --- | --- | --- |
| R1 | Player 第 333 行 `[EbonsContentMod] To skip (disabled).`，GameLogFull 第 16818–16821 行 `Registration failed: Lore Spirit`，缺少下文的 Wish GUID | 能定位到缺失的可选提供方及首次失败位置 |
| R2 | 245.4496、255.3143、777.2765 秒均出现 `Initial registration completed with pending modules` | 这些时间点仍有待处理项。现有日志没有逐项快照，不能据此推算持续运算时间或重试频率 |
| R3 | 第 16752–16755 行 `Necromancy base layout changed; original school preserved.`，堆栈进入 Undead | 复合条件中至少一项不满足。尚不知道哪一项或哪一个模组引起变化 |
| R4 | 第 16901–16903 行 `Halruaan Elder registration is only partially present.`，第 19552 行 `Registered: Halruaan Elder` | 242.2534 秒失败，255.3143 秒报告成功。需要核查成功后的引用完整性 |

## R1　先处理未启用 EbonsContentMod 的新建路径

**复现**　在测试环境禁用 EbonsContentMod，完全重启，用干净的蓝图缓存触发注册。搜索 `f2c67a37-d726-4fd7-a242-50ed1e0ff184`。当前 [LoreSpirit0118.Register](../../src/LoreSpirit0118.cs#L58) 在创建一批对象后，进入 [BuildManifestation](../../src/LoreSpirit0118.cs#L271) 强制读取 `EbonsContentModWishAbility`。根图标也在第 122 行强制读取同一对象。单改图标或只捕获第一处异常仍会失败。

1. 保留已找到根蓝图时的类型、名称检查和 Reconcile 路径。在新建分支开头、创建 PsychicAssets 之前，用 `cache.Load(BlueprintGuid.Parse(WishProviderId))` 探测一次。不要根据磁盘上有没有模组目录判断是否启用。
2. 如果结果为 null，本轮返回 false，不创建或发布任何半成品。可按缓存记录一次跳过原因。让现有 [RegisterAvailableModule](../../src/BlueprintRegistration.cs#L353) 和后续可选回调处理提供方稍后就绪的情况。两个调用点在第 197、327 行，应共用同一判断。
3. 若 GUID 已被占用，但类型、名称或变体结构不符，保留明确的兼容性错误。将通过检查的 BlueprintAbility 传入 BuildManifestation，同时用它读取图标。保留私有 Wish 克隆、变体审计和 AuditWish，避免直接授予共享根能力。
4. 如果设计要求没有提供方时也能使用 Lore Spirit，单独定义 20 级效果及图标来源后再实现。此最小修复只保证依赖缺失时安全跳过，不能把缺失效果的精魂标成注册成功。

**通过条件**　缺依赖时没有该模块异常、没有新增 pending、精魂池和次级精魂池都无残留。提供方正常时两池各有一个正确条目，20 级选择和图标可用。初次缺失、下一次可选回调可见时能补注册一次，再次回调无重复。错误类型占用 GUID 时仍有明确诊断。

## R2　先让重试能被观察，再改重试策略

沿 [ModEntry.ReconcileOptional](../../src/ModEntry.cs#L158) → Register → [RetryInitial](../../src/BlueprintRegistration.cs#L65) → [RegistrationRetry01444.Retry](../../src/RegistrationRetry01444.cs#L40) 读一次。ReconcileOptional 在检查 `optionalPasses >= 3` 之前就可能调用 Register。三次限制仅约束后面的可选扫描。ReportModule 还会合并相同状态的日志，不能用错误行数代替调用次数。

1. 在每个缓存的注册记录中增加只读诊断快照。按模块记录触发入口、尝试次数、上次失败原因、耗时和结果。只在状态变化或一次重试汇总时输出。避免逐蓝图打印、保存用户路径或增加每帧轮询。
2. 分开记录首次成功、可选依赖缺失、暂时未就绪、结构不兼容。可选缺失保留后续发现机会。对已确认的稳定结构冲突，在相同缓存和输入未变化时停止重复构建，保留一次可读诊断。未查明的异常暂时沿用现有失败记录，不要一律吞掉或一律永久停用。
3. 特别验证 `RunAvailable` 的“先异常、后返回 false”分支。目前直接返回会留下先前的 pending。若做状态转换，明确移除旧待办并避免 order 重复入队，不能调用 Complete 将缺失依赖标成成功。注意可选回调在 pending 清空后的扫描条件，验证晚到提供方仍有探测机会。
4. 用同一缓存依次模拟可选缺失、暂时失败后成功、失败后变成可选缺失、持续结构冲突。成功项不得重新发布。换新缓存时所有判断应可重新执行。保留按生产者在前的顺序重试。

**性能边界**　本次 Red Wizard 与 Spellbook recognition 两条成功记录间隔约 0.269 秒，首条注册成功至首轮结束约 21.25 秒。两项都是日志间隔。这份样本无法复现另一次反馈中的 380 秒延迟。只有记录实际模块计时和出现慢启动的同次日志后，才能评估性能影响。

## R3　分辨可兼容的追加组件和确实缺失的死灵能力

先给 [Undead 的复合校验](../../src/WizardSubschools01431.cs#L140) 增加分项诊断。逐项记录一级原特性命中数、AddSpecialSpellList 数、AddFacts 数、oldTouch 与 oldTurn 的命中位置，以及两种指定资源各自的命中数。以此确定首个失败条件。不要先把所有 `== 1` 改为 `>= 1`。

1. 用未修改的原版蓝图做对照，再用副本额外追加一个无关 AddFacts。若只因组件总数变化失败，按目标 GUID 跨组件定位，仅在所需引用可唯一确定时替换。保留组件边界、无关事实、顺序和其他模组追加的资源。核对克隆后的引用，原始对象不得被修改。
2. 再测试一个必要能力缺失、同一目标重复、必需资源缺失三种副本。存在歧义时应保留原学派并指出具体缺项。不要在部分写入共享选择池后直接返回。
3. [Register](../../src/WizardSubschools01431.cs#L51) 先构造 Undead 再构造 Prophecy，随后一起写入对立学派前置与选择池。样本在第一步退出，不能据此推断 Prophecy 自身也坏了。若拆分发布，先拆分临时资产、前置快照与回滚范围，核对 [Optional 的 UndeadToken 入口](../../src/BlueprintRegistration.cs#L292)。可单独验证预言成功后，才把它计作独立成功。

**通过条件**　原版环境两项可选且互斥规则不变。仅追加无关组件时新内容和第三方组件都保留。缺失或重复目标时没有半成品，也没有把不相关的原版事实替换掉。第二次回调不重复添加选项或前置。

## R4　先找出部分存在的资产，再决定修复方式

本次重试已报告成功。先补证据，避免直接删除 [HalruaanElder 的完整性检查](../../src/HalruaanElder.cs#L289)。

1. 只在首次发现混合状态时，按 GUID 列出已存在和缺失的资产、预期类型、实际名称与类型。比较 f.Enable() 前后的缓存命中集合，并记录重试是否走了 [existingClass 快速路径](../../src/HalruaanElder.cs#L111)。确认差异来自发布顺序、自身提前写入还是外部占用。
2. 若已有职业根，核对法术书选择、Adroit Casting、Signature Spell、Greater Spell Specialization、环法引用及进阶表是否齐全。确认 Reconcile 后的实际引用与缓存一致，避免只因根已存在就报告完整。
3. 仅在归属和引用都能确认时复用自己的对象。遇到同 GUID 的外部对象保留冲突诊断。沿用原有事务回滚，失败时恢复职业数组、普通专长两组数组及法术专精职业数组，只移除本轮新增项。

**通过条件**　空缓存、已有完整注册、缺少一个子资产、外部占用分别有可解释的结果。连续两次成功后职业与专长各出现一次，已发布引用仍指向正确对象。无法安全修复的样本保留诊断及原始缓存。

## 提交前最小交付表

| 工作项 | 应附的最小证据 | 何时停止并保留待查 |
| --- | --- | --- |
| R1 | 禁用、启用、晚到和 GUID 被占用四种结果，记录选择池数量与 pending 变化 | 缺少完整能力来源时保留跳过状态 |
| R2 | 每个状态的尝试次数、待办变化、第二次回调结果 | 缺慢启动样本时不声称提速 |
| R3 | 首个失败条件、原版对照、追加和缺失组件的结果 | 没有定位冲突项时只交诊断 |
| R4 | 失败与重试的资产差集、快速路径及引用核对结果 | 未确认资产归属时不自动补写 |

每项记录构建提交、MVID、变更文件、测试输入、预期、实际和未测部分。先将 R1 的修复与 R2 的观测分开提交，R3、R4 只在证据支持时修改行为。使用测试档副本，避免把玩家整份日志、用户名、目录或存档提交到仓库。
