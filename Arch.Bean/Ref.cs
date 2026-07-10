namespace Arch.Bean;

public struct Ref<T> {
    private T[] _array;
    private BeanContext _ctx;

    public Ref(T[] array, BeanContext ctx) {
        _array = array;
        _ctx = ctx;
    }

    public ref T Value => ref _array[_ctx.EntityIndex];
}