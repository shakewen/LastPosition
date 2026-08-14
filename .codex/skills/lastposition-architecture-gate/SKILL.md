---
name: lastposition-architecture-gate
description: Use when adding, changing, moving, or reviewing production C#, asmdef, Unity scene composition, Prefab factories, UI, persistence, or tests in LastPosition.
---

# LastPosition 架构门禁

新增或修改正式代码前，先用此门禁；它优先于便利性、旧灰盒写法和临时兼容实现。

## 强制边界

- `LastPosition.Domain` 只包含纯 C# 规则/状态，不引用 Unity 或其他项目程序集。
- `LastPosition.Application` 只引用 Domain，拥有 Command、Query、DTO、Port 与 Feature Controller。
- `LastPosition.Runtime` 实现 Unity 输入、物理、Prefab Factory、场景与持久化 Adapter；可引用 Application、Domain。
- `LastPosition.Presentation` 只消费 Application DTO/Snapshot/Port，不直接依赖 Runtime concrete type。
- `LastPosition.Bootstrap` 是唯一跨层 Composition Root；每个 gameplay scene 只有一个 Scene Root。

## 禁止绕过

- Production Feature 不得使用 `FindObjectOfType`、`FindFirstObjectByType`、`GameObject.Find*`、`Resources.Load`、可变静态单例、Service Locator 或全局 EventBus。
- 不得用 `AddComponent`、`new GameObject` 或临时 HUD 拼装玩法/UI；实体只能经显式绑定或已配置 Prefab Factory 创建。
- 不得保留新旧两条正式 Feature 路径。替代路径通过测试与场景审计后删除旧路径。

## LastPosition 目标模式覆盖

活动目标明确为“LastPosition 目标模式”时，以 Decision Log 的 `D-031` 为授权来源：可自动使用 Unity MCP 修改代码、测试、程序集、Scene、Prefab、ScriptableObject、Project Settings、Packages、资源引用与文档；验证后可删除已替代路径、commit 和 push，无需恢复旧的逐批手工授权。

- 该授权不削弱本门禁：Unity 序列化资源仍只能通过 Unity Editor/MCP API 修改、保存并回读；每次代码改动仍须重编译，测试结果必须真实读取。
- 仅当产品规则无法从权威链消除、外部权限失败或存在不可恢复风险时暂停。

## 变更门

1. 标明所属层、唯一状态所有者、依赖 Port 和 Composition Root 注入点。
2. 确定性规则遵循 TDD：先写 Domain/Application 测试，先获得真实 Red，再写最小实现并获得 Green。
3. Unity Adapter 按风险补充 EditMode、PlayMode 或集成测试；不得为纯 Camera、Animation、VFX 适配虚构 Domain 抽象。
4. 修改 `.cs`/`.asmdef` 后通过 MCP 重编译；每个里程碑执行全量 EditMode 与 PlayMode。
5. 新增 Production 文件目标约 200 行；超过 300 行时在变更说明中写明不可拆分原因。

运行 `scripts/validate-skill.ps1` 验证本门禁未被删减。
