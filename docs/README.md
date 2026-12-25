# Arch.Behaviors 0.3.0-beta1 文档

| 目标 | 入口 |
|---|---|
| 安装、声明行为与借用 | [项目说明](../README.md) · [五个可运行示例](../Arch.Behaviors.Sample/README.md) |
| 查阅字段规则、诊断、模板和构建说明 | [英文参考文档](reference.md) |
| 从 Alpha 迁移 | [变更清单](../CHANGELOG.md) |
| 在同一 World 组合多组行为 | [分组、配置和 DI 作用域](di-groups.zh-CN.md) |
| 判断解析失败的影响与恢复方式 | [局部失败与显式恢复设计](di-redesign.zh-CN.md) |
| 了解 Lease、绑定与结构修改约束 | [借用规则](../README.md#lifetime-and-access-rules) |
| 选择默认池大小或对照 Arch | [伤害结算基准](damage-benchmark.zh-CN.md) · [复现命令](../benchmarks/README.md) |

## Beta 验证范围

运行库面向 net6.0、net8.0、net10.0。测试与示例运行在 net10.0。独立消费者使用 net8.0 和 net10.0，覆盖运行库包、单独生成器和标准 DI。net6.0 使用默认 C# 10 编译并运行 README 示例。泛型特性 `[BehaviorGroup<TGroup>]` 需要 C# 11，C# 10 可[显式传入描述符](reference.md#typed-groups-and-microsoft-di)。源码生成器面向 netstandard2.0。运行方法见[本地验证](reference.md#build-and-verify)。
