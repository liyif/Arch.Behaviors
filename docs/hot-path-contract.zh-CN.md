# 热路径检查精简（2026-10-23）

按用户明确要求，以正确使用为前提精简性能敏感访问。此次改变调用契约，不承诺兼容旧的失效 Lease 异常行为。

## 已实施

- Lease 查询和移动直接调用 Graph，移除 GetActiveGraph、代次字段、递增和比较。归还不再跨副本去重；每次借用仅归还一次，任意副本归还后均不得再使用或归还其他副本。Dispose 清空当前变量的 Graph，默认 Dispose 仍无操作。
- ComponentRef.Value 直接返回数组槽的 ref；Binding.Entity 直接访问当前槽。移除 null/bound 的主动检查，CLR 自身数组和转换语义不变。不增加 Debug、开关或替代 checked API。
- MoveToIndex 只赋 EntityIndex；BindChunk 不再检查活动租借标志。绑定前可以赋索引，但 BindChunk 会将索引重置为 0；组件访问仍须先绑定。IsBound 保留为观察状态，不在 getter 热路径读取。
- BeginClose 已自行处理 reentry 和 disposed，移除随后重复的 EnsureAvailable。
- 外部依赖移除 IsInstanceOfType，直接 cast；类型不符由 InvalidCastException 进入既有上下文包装。可选字段只有 cast 成功后才记入已解析集合，保留 Repair 的成功集合语义。
- Lease 的只读查询/移动成员标记 readonly，避免从 using 变量调用时产生防御性结构体复制。

## 保留的边界

配置冻结、生成器/手工 descriptor 协议、对象唯一所有权、Graph 未发布查询、公开 Entity 入口身份验证、实际依赖缺失、Runtime 维护重入、取消、回滚和清理错误传播继续有效。外部字段元数据匹配仍属于每次 Graph 构造的协议验证；此次没有修改 descriptor schema 或引入新缓存。

## 验证

Release 全目标构建、199 项测试、全部示例和四个独立包消费者均通过。默认/关闭分层 JIT 完整对照各覆盖 75 个计时场景，并完成默认 JIT 的加长采样 ABBA 复测，见 [性能结果](guards-benchmark.zh-CN.md)。
