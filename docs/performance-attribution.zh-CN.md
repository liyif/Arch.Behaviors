# 性能差异的理论归因（2026-10-23）

> 后续已完成 [CPU/JIT/分配实测与优化计划](performance-profile.zh-CN.md)。本文保留当时的理论推导；下文“尚未测量”的描述属于历史状态。实测确认简单快路径已内联委托和业务调用，复合结果明显依赖调用历史及集合 Count 去虚化，当前判断以新报告为准。

> 对照修正：旧复合 Arch 控制预先将业务计算折为增量 7，不能用于衡量完整等价业务的框架开销。旧 Arch 行仅保留为历史组件写入下限；当前主对照采用逐实体读取相同输入的公开 InlineQuery，见 [修正后的对照](equivalent-arch-benchmark.zh-CN.md)。

本文依据当前工作区源码及既有 [ABBA 结果](guards-benchmark.zh-CN.md)，解释成本位置；不提供单个 guard、接口调用或委托的独立耗时结论。按用户要求先做理论归因，没有继续进行消融实验或修改运行库。

## 结论与优先级

在当前 32 archetype / 4096 entity 场景中，应优先看每实体的调用与数据访问链，其次看复合业务每次重新读取的依赖，再看每 archetype 的借还与每 chunk 的绑定。对大量稀疏 archetype，后两类的相对重要性会上升。报告分配和构造阶段验证不能解释所有密集遍历差距。

稳态成本可以近似组织为：

```
每次遍历固定工作
+ archetype 数 ×（快照复制/清理、plan/pool 查询、借还、获取行为）
+ chunk 数 ×（绑定所有健康行为的组件）
+ entity 数 ×（写当前索引、调用回调、业务执行、计数）
```

这是源码频率模型，不是可直接相加的机器时间分解。JIT 内联、去虚化和循环优化可能跨越这些边界。

## 本次删检查，收益在哪里

旧代码每实体先经过 Lease.GetActiveGraph 的 null/活动状态/代次验证，再经过 MoveToIndex 的 EnsureBound；每次组件读取还经过 ComponentRef.Value 的 null/bound 验证。新实现直接写索引、直接索引组件数组。

已测 static 回调：简单业务节省约 2.496 µs/4096 实体，复合节省约 2.602 µs/4096 实体，分别折合约 0.61 和 0.64 ns/实体。绝对收益接近，与每实体公共路径被缩短的解释一致；简单业务本体短，百分比收益自然更大。此证据不能区分收益究竟有多少来自 Lease、EnsureBound、组件 getter、readonly 成员变化或它们对 JIT 的共同影响。

这些检查在正确调用时通常走稳定分支。理论成本包含状态加载、比较、控制流和可能的优化障碍，不能直接称为“每次分支预测失败”。本次删除的 BeginClose 重复验证、外部服务显式类型验证位于关闭/构造路径，不是已预热实体循环的收益来源。

## 当前逐实体的核心差距

[ForEach](../Arch.Behaviors/BehaviorRuntime.cs#L119) 的内层实际形状是：

```
Binding.EntityIndex = j;
action(behavior);       // Action<TContract>
processed++;
```

默认 callback 又调用 `IProbe.Touch()`。简单 Touch 经 [ComponentRef.Value](../Arch.Behaviors/ComponentRef.cs#L17) 读取共享 Binding.EntityIndex，再访问组件数组。

这形成了写共享可变索引 → 委托入口 → 行为接口入口 → 读取绑定索引/组件数组的路径。直接 Arch 控制得到组件 ref 后更新值，绕过这套共享绑定协议。即使没有主动 guard，索引/数组的可见性和别名关系也可能让编译器更难将它优化成连续数组循环。

上述委托和接口是源码调用层次，不代表每一层都会保留机器调用指令；具体是否内联、去虚化，CLR 数组边界检查是否消除，需要 JIT 反汇编或进一步实验。也没有证据表明当前差距主要来自 CPU cache miss；这些池化行为和 Binding 很小且反复复用。

旧简单对照只访问需要写入的 Value，却同时请求 Auxiliary；新版改成公开 InlineQuery<Value> 只请求业务实际需要的组件。旧差额不再作为优化公开 Arch API 的主对照。

## 复合业务为什么还贵

[CompositeBehavior.Touch](../benchmarks/Arch.Behaviors.Benchmarks/Behaviors.cs#L45) 每实体计算：

```
_options.Delta + _service.Delta
+ _one.Step
+ (_optional?.Step ?? 0)
+ _many.Count + _all.Count
```

随后访问两个 ComponentRef，写 Value 和 Auxiliary。它额外包含对象字段读取、可选依赖条件以及 ILeaf/IReadOnlyCollection 属性访问；Many/RequireAll 在这里读 Count，没有逐实体枚举所有 provider。

旧复合 Arch 对照在遍历外已将 delta 选择为 7，省掉逐实体依赖读取，不能满足完整等价业务的比较目标。此前根据 17.700 µs 对 3.441 µs 的差额解释框架开销的证据不足，撤回该数值归因。

修正后的主对照使用公开 World.InlineQuery 的 struct 回调，每实体读取相同 Options、Service、LeafBehavior、optional 以及准备阶段从相同 provider 引用构建的两个 IEffect[] 的长度，再更新相同 Value/Auxiliary。允许直接使用已知具体类型及 JIT 的正常内联/循环优化，不手工先算成 7，不人为添加相同的 Behavior/Binding 调用层。它符合“用优化的公开 Arch API 实现同一业务”的目标。对照对象从计时外的活动 Lease 取得，循环中不调用 Runtime 或 Graph；持有 Lease 仅保证共享依赖对象生命周期。

服务/资源解析、依赖选择和行为连接在构图时完成；这里没有每实体重新调用 IServiceProvider、反射解析或重新执行 DI。两个模板层主要是代码组织，Advance/Delta 不是虚方法；不能按继承层数直接计算额外调用成本。缓存依赖结果也必须服从业务语义，真实 service/leaf 属性未必能视为常量。

## 每 archetype / chunk 成本

[TryBorrow](../Arch.Behaviors/BehaviorRuntime.Capabilities.cs#L25) 每 archetype 读取缓存 plan、验证 World 所属、检查候选和 Ready 状态、从队列取出 Graph。ForEach 获取一次行为后遍历该 archetype 的所有实体，结束后归还；不是每实体借还，也不是每实体重新 GetBehavior。

[BindChunk](../Arch.Behaviors/BehaviorGraph.cs#L287) 每 chunk 调用所有健康行为的 BindComponents，包括该次 callback 不直接使用的其他行为。更多组件绑定行为会提高这一层成本，而不是让每实体重新绑定组件。

快照的租用/复制/清理与 archetype 数有关，报告分配每次遍历一次（当前 32 B）。密集场景可由很多实体分摊，稀疏场景无法充分分摊。实际 chunk 数需从场景读取，不能假定一个 archetype 永远只有一个 chunk。

## 不能据此得出的结论

捕获 callback 还执行 `visits++`，static callback 没有；static 计时委托又有一处遍历完成后的报告检查，捕获版本没有。因此它们不是只改变捕获形式的单变量实验。5.540→10.114 µs 等差值不能直接称为“闭包分配”或“捕获委托开销”；delegate 在遍历外创建并复用，热路径分配相同。闭包计数写入、调用形状和 JIT 都可能参与。

同理，当前没有各层独立百分比、调用指令数、cache miss 计数或内联证据。后续若做实证，应分别控制组件访问、回调/接口分发、等价复合计算与 archetype/chunk 密度；不能把多个变化的总差当作某一行代码的耗时。

## 显式满池循环

新增 `--suite warm`，将“Graph Buffer 已填满”设为可核对的前提：32 个 archetype，每个 128 个实体；每池分别预填 1/8/128 个 Graph，简单/复合各测；计时前至少预热 2 秒，每项 5 × 4096 次循环。计时仅包含反复 ForEach，外部检查没有扩池、没有新构图/provider 调用、Graph 数和可用数保持不变、ActiveLeaseCount 归零。既有 Fixture 本来已执行 Prepare；新场景将这个事实单独列为结果证据。

满池能排除启动/扩池成本，但不会免除每个 archetype 的查池/取还 Graph，以及每个 chunk 的组件重绑定；也不会改变逐实体接口、回调和组件寻址。结果见 [满池循环报告](warm-loop-benchmark.zh-CN.md)。

满池循环补充结果：简单业务仍约改善 26%–31%；复合变化约 -2.0% 至 +0.9%，本场景未确认稳定收益。这限制了之前复合 12.8% 的适用范围，不能将其推广到所有调用形状。运行库源码指纹未变；单个检查和 JIT 的独立贡献仍未验证。
