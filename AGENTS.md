# Keywing 项目协作约定

- 方案基线：`docs/design.md`（当前 v3.8，产品名 Keywing）。实现与设计冲突时先改设计文档；`docs/tasks.md` 是唯一任务状态源。
- 任务清单自动勾选：每完成 `docs/tasks.md` 中一个任务并通过其「验收」后，立即运行 `dotnet run scripts/TaskList.cs -- done <任务ID>`（可一次传多个 ID）。脚本会把对应条目从 `[ ]` 改成 `[x]`、写入 `（完成 YYYY-MM-DD）` 并刷新进度表。撤销用 `undone <ID>`；收尾前运行 `dotnet run scripts/TaskList.cs -- verify`，必须通过。
- 禁止只提交实现而让清单停留在未完成状态；未执行的验收不得勾选。
- 阶段门禁：M0 与 M4 的质量门禁按 `docs/design.md` 3.14、16.1 执行，未通过不进入下一阶段。
- 全栈 AOT：遵守 `docs/design.md` 2.6 的矩阵与禁用清单（无反射、无 `dynamic`、无 `ResourceManager`/`GetManifestResourceStream` 等）；新增依赖必须通过 AOT 探针后才能引入。
- 语言：简体中文沟通与提交说明，技术标识符保留原文。
