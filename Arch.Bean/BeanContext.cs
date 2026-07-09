#region

using Arch.Core;

#endregion

namespace Arch.Bean;

public class BeanContext {
    public ref readonly Entity Entity => ref Archetype.GetChunk(ChunkIndex).Entity(EntityIndex);
    public World World { get; internal set; }
    public Archetype Archetype { get; internal set; }
    public int ChunkIndex { get; internal set; }
    public int EntityIndex { get; internal set; }
}