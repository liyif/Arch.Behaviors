using Arch.Core;

namespace Arch.Behaviors.Benchmarks;

// Public Arch query APIs can inline these struct callbacks without hand-written chunk loops.
public struct SimpleArchQuery : IForEach<Value> {
    public void Update(ref Value value) => value.X++;
}

public struct CompositeArchQuery : IForEach<Value, Auxiliary> {
    private readonly Options _options;
    private readonly Service _service;
    private readonly LeafBehavior _one;
    private readonly IAbsent? _optional;
    // Prepared provider-reference arrays; their lengths are read in the entity callback.
    private readonly IEffect[] _many;
    private readonly IEffect[] _all;

    internal CompositeArchQuery(Options options, Service service, LeafBehavior one, IAbsent? optional,
        IEffect[] many, IEffect[] all) {
        _options = options; _service = service; _one = one; _optional = optional;
        _many = many; _all = all;
    }

    public void Update(ref Value value, ref Auxiliary auxiliary) {
        value.X += _options.Delta + _service.Delta + _one.Step + (_optional?.Step ?? 0)
            + _many.Length + _all.Length;
        auxiliary.X++;
    }
}
