# 本地化文本导出 / 合并流程（QuickLocalization 汉化）

> 适用：`CallOfTheWildWrathPrototype` 新增模块/能力后，把**新增英文显示文本**补进 master 和玩家汉化文件。
> 最后整理：2026-11-19。一键脚本：`.workbuddy-ai/update_localization.py`。

## 一、背景：为什么必须进游戏导出

英文原文来自 `PsychicAssets.Strings`（私有静态字典），由 `Text(token, suffix, value)` 填充，key 形如
`cotw-wrath.psychic.full.<token>.<suffix>`。

- **静态源码提取覆盖不全**：很多文本是运行时拼接的（如 `"Elemental Manipulation: " + energy`）或克隆蓝图带出来的，正则扫源码拿不到完整 key 集。
- **唯一可靠来源**：在真实游戏进程里反射 dump `PsychicAssets.Strings`——只有游戏环境能构造全部原生蓝图。
- 代价是 dump 里混有**不需要汉化**的内容，必须过滤（见第三节）。

## 二、完整流程

### 前置：开启导出开关

文件 `src/GameLocalizationDumper.cs`：

```csharp
internal const bool Enabled = true;   // 改为 true
```

`ModEntry.cs` 中两处 `GameLocalizationDumper.TryDump(modification);` 调用保留不动。

### 步骤 1 — 进游戏生成导出文件

重新打包并让游戏加载 mod。导出器在注册完成后自动写文件到 mod 目录：

```
C:\Users\Administrator\AppData\LocalLow\Owlcat Games\Pathfinder Wrath Of The Righteous\Modifications\CallOfTheWildWrathPrototype\authored-strings-export.json
```

> 导出器只在 `Strings` 条目数增长时重写，所以进一次游戏、触发完模块注册即可。
> 看到日志 `LOCALIZATION EXPORT: wrote N entries (... authored) to ...` 即为成功。

### 步骤 2 — 关闭导出开关（重要）

**立刻**把 `Enabled` 改回 `false`：

```csharp
internal const bool Enabled = false;
```

原因：开关打开时玩家进游戏会持续往 mod 目录写导出文件。日常保持关闭。

### 步骤 3 — dry-run 预览（不写文件）

```bash
cd D:\clew\code\wotr
python .workbuddy-ai/update_localization.py --verify-source
```

输出各分类计数、`KEEP` 条数、按 token 分布、源码佐证比例，并写报告
`package/Localization-QL/CallOfTheWildWrathPrototypeLocalized.json.update-report.txt`。

**核对要点：**
- `KEEP` 数应该等于本次新增的模块文本量级（2026-11-19 首次是 2543）。
- `cjk_written_back` / `guid_prefix_clone` / `guid_inside_instance` 应是垃圾，不应出现在 KEEP。
- Top tokens 里应能看到本次新模块的 token。
- 源码佐证比例只是参考；**没有源码佐证 ≠ 垃圾**（运行时拼接的文本找不到字面量是正常的）。

### 步骤 4 — 正式写入

```bash
python .workbuddy-ai/update_localization.py --apply
```

脚本会自动备份 master 和汉化文件（`.bak.<时间戳>`），然后：
1. 把 KEEP 条目**追加到 master 末尾**；
2. 把同样的新 key **追加到玩家汉化文件末尾**，已有译文原样保留；
3. 写后自校验：两文件 key 集合一致、新条目在末尾、无 BOM。

脚本**默认不删除**任何已有条目（`--prune-stale` 才会删 master 已没有的旧 key）。

## 三、过滤规则（脚本已固化，无需手动判断）

对导出中每条，相对 master 新增后按以下**互斥顺序**判定：

| 判定 | 结果 | 原因 |
|---|---|---|
| key 已在 master | 丢弃 | 已有，避免重复 |
| value 为空 | 丢弃 | description 为空，无意义 |
| value 含中文 | 丢弃 | QL/原版中文写回，不是英文原文 |
| value 是纯标识符（驼峰无空格） | 丢弃 | 蓝图内部名，如 `ShamanHexBeckoningChillAbility` |
| value 非可读英文（无空格/标点） | 丢弃 | 非显示文本 |
| token 以 32 位 GUID 开头 | 丢弃 | 克隆原版资源，如 `2196e093...Hex1 / Crashing Waves`；原版已有中文 |
| token 内含 24+ 位 GUID | 丢弃 | 动态实例，如 `AmnesiacRecall<guid>01464`，含 `[unknown key: ...]` 脏文本 |
| 以上都不命中 | **保留** | 我们手写的英文显示文本 |

2026-11-19 实测：导出 16718 条，相对旧 master 新增 10132 条，其中 KEEP 2543，其余 7589 全是上述垃圾。

## 四、注意事项

1. **导出前不必关掉 QuickLocalization 汉化**——过滤规则会把中文写回的条目丢掉。
2. **导出开关务必用完就关**（步骤 2），否则打包出去玩家也会写导出文件。
3. **新增永远放末尾**，脚本不会重排已有条目——这是为了方便你按顺序翻译，不要手动改成字母序。
4. **已有译文零改动**：脚本只追加，不覆盖。你翻好的条目即使 enGB 是旧文本也不会被动。
5. **master 必须是英文原文**：不要拿汉化文件去覆盖 master，否则下次过滤会把中文当基准。
6. **验证脚本正确性**：用旧 master 备份跑 dry-run 应重现已知 KEEP 数；用当前 master 跑应得 `KEEP=0`（不会重复追加）。
7. **规则失效的信号**：若某次 KEEP 里出现 GUID 前缀 token，或新模块文本没进 KEEP，说明 token 命名形态变了，需要调整 `classify()` 并重新验证。
8. **步骤 3 只是预览**：不加 `--apply` 绝不写文件，可放心反复跑。
9. 本流程只产出文本，不打包、不 commit、不 push（除非你明确要求）。

## 五、相关文件

| 文件 | 作用 |
|---|---|
| `.workbuddy-ai/update_localization.py` | 一键过滤 + 合并脚本（本文主角） |
| `.workbuddy-ai/sync_ql_localization.py` | 早期同步脚本；一键脚本已内联同等逻辑 |
| `src/GameLocalizationDumper.cs` | 游戏内导出器，`Enabled` 开关 |
| `src/ModEntry.cs` | 两处 `TryDump` 调用（保留） |
| `src/PsychicAssets.cs` | `Strings` 字典与 `Text()` / `Key()` 定义 |
| `package/Localization-QL/CallOfTheWildWrathPrototypeLocalized.json` | 英文 master（9283 条，2026-11-19） |
| `<游戏>/Mods/QuickLocalization/Localization/CallOfTheWildWrathPrototypeLocalized.json` | 玩家汉化文件（9283 条） |
