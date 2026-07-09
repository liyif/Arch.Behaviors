namespace Arch.Bean;

public struct Ref<T> {
    private T[] _array;
    private int _index;

    public Ref(T[] array, int index) {
        _array = array;
        _index = index;
    }

    public void Relocate(int index) {
        _index = index;
    }

    public ref T Value => ref _array[_index];
}