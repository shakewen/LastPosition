# AGENTS.md

<!-- Funplay Unity MCP managed project skills -->
<!-- Funplay Unity MCP project skill versions: unity-mcp-workflow@1.0.2 -->

# Funplay Unity MCP Project Guidance

This section is managed by Funplay MCP for Unity. Everything between the begin and end markers is regenerated on each sync; edit outside this block.

## Installed project skills

- `funplay-unity-mcp-workflow` v1.0.2 - Efficient workflow for using Unity MCP to edit, import, compile, inspect, and test Unity projects.

## Codex workflow rules

- Prefer project-local Funplay skills under `.codex/skills/`.
- Use `execute_code` as the primary Unity automation tool. For new snippets, include `using Funplay.Editor.Tools.Scripting;`, implement `IFunplayCommand`, and use `ctx.RegisterObjectCreation` / `RegisterObjectModification` / `DestroyObject` so changes participate in Undo automatically.
- Confirm the Unity project root, active scene, and real object/prefab/asset path before edits. Treat user-provided object names as hints, not paths.
- Inspect Unity objects through MCP before changing user-named scene or prefab targets. Carry the returned `instanceId` into follow-up calls (`find_method=by_id`) instead of re-resolving by name.
- Tool returns are structured JSON (`{success, message, data}` / `{success: false, code, error, data}`). Branch on `code`, not free-form text.
- Set component fields with `set_component_property(ies)` — it picks up `[SerializeField] private` fields and accepts Object references as `{"fileID": <instanceId>}` or `{"assetPath": "Assets/..."}`.
- For field-only prefab asset edits, use `set_prefab_property(ies)` with a verified `Assets/**/*.prefab` path. If it reports duplicate paths or components, retry only with an index from that response; use Prefab Mode for structural edits.
- Read editor state through dedicated tools (`get_selection`, `get_prefab_stage`, `get_tags`, `get_layers`, `get_build_settings`); use `execute_menu_item` before falling back to ad-hoc `execute_code`.
- Never edit `.unity`, `.prefab`, or `.asset` files with shell text tools or patches; use Unity MCP / Editor APIs for scenes, prefabs, and ScriptableObject assets.
- Save only the scene or prefab assets intentionally modified, then read back exact values.
- With default `core` exposure, use the focused workflow tools. With default `full` exposure, prefer specific MCP tools for simple editor operations.
- `execute_code` refreshes the asset database and waits for compilation before running. For other tools that depend on freshly compiled code, still call `request_recompile` after external script edits.
- In `execute_code`, null-guard every lookup and return explicit missing path/object/component messages; do not run self-healing fallback loops.
- For Unity object references, do not use `??=` for lazy rebinding; use explicit `if (field == null) field = Resolve();`.
- After code or resource edits, exit Play Mode if needed, call `request_recompile`, `wait_for_compilation`, then read compilation or console errors.
- `request_recompile` is rejected while Unity is in Play Mode. Call `exit_play_mode` first, then retry.
- After `enter_play_mode`, the HTTP server briefly drops while Unity reloads the domain. Poll `tools/list` or `get_reload_recovery_status` until it responds again before issuing the next tool call.
- If recompilation triggers a domain reload or interrupts a request, treat the result as unknown until `get_reload_recovery_status`, compilation checks, and MCP readback confirm it.
- Avoid changing `Library/`, `Temp/`, `Logs/`, or `obj/`.

## Project

- Project root: `F:\WorkAPP\Unity\Unity\CodexProjects\LastPosition`
- Product name: `LastPosition`

## Notes

- Re-run `Funplay > Project Skills` after changing selected skills or platforms.
<!-- /Funplay Unity MCP managed project skills -->

## LastPosition 架构第一准则

`docs/technical-design/architecture-v3.md` 是本项目所有新代码和重构的最高技术规则；`.codex/skills/lastposition-architecture-gate/` 必须在新增、移动或修改 Production C#、`.asmdef`、Scene Composition、Prefab Factory、UI、持久化或测试前使用。

- 用 `.asmdef` 强制 `Domain → Application → Runtime/Presentation → Bootstrap`；禁止反向、循环与 Runtime/Presentation 横向依赖。
- `Domain` 不引用 Unity 或其他项目程序集；`Application` 只引用 Domain；只有 Bootstrap 可同时认识 Runtime、Presentation 与 Application concrete type。
- 每个 gameplay scene 仅有一个 Scene Composition Root；业务状态只有一个 Feature 所有者；不得保留新旧双路径。
- 禁止 Production Feature 使用 `Find*`、`GameObject.Find*`、`Resources.Load`、可变静态单例、Service Locator、全局 EventBus、热路径依赖解析，或用 `AddComponent`/`new GameObject` 补齐玩法/UI。
- Runtime 实体只能经显式注入或完整配置的 Prefab Factory 创建；正式 UI 只经 View/Presenter 与 Application DTO、Snapshot、Port 协作。
- 新增或修改的确定性业务规则必须先有真实 Red 的 Domain/Application 测试，再写最小实现并得到 Green；Unity Adapter 按风险补充 EditMode、PlayMode 或集成测试。
- 新增 Production 文件目标约 200 行；超过 300 行必须在变更说明中解释职责无法拆分的原因。脚本只保留简短中文顶部职责注释。
- 修改 `.cs` 或 `.asmdef` 后使用 MCP 重编译；每个架构里程碑运行全量 EditMode 与 PlayMode。未实际运行的验证不得宣称通过。

### 目标模式覆盖

当活动目标明确写为“LastPosition 目标模式”时，该目标的 MCP、Scene/Prefab/资源、删除、commit 与 push 授权覆盖本项目旧的逐批手工授权规则；仍必须遵循 Unity 序列化资源只能通过 MCP/Editor API 修改、修改后回读和真实验证的安全规则。
