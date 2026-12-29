global using static Swig.swigmod_h;

namespace Swig;

public enum Status { Disabled, Deprecated, Experimental, Supported }

public sealed class TargetLanguageModule {
  public string name;
  public Func<Language> fac;
  public string help;
  public Status status;
}

// Restores the value at the end of the scope: `using var x = new SaveValue<int>(ref field);`
public ref struct SaveValue<T> {
  private readonly T _value;
  private readonly ref T _value_ptr;

  public SaveValue(ref T value) {
    _value = value;
    _value_ptr = ref value;
  }

  public SaveValue(ref T value, T new_val) : this(ref value) {
    value = new_val;
  }

  public void Dispose() {
    _value_ptr = _value;
  }
}

public static class swigmod_h {
  public const int NOT_VIRTUAL = 0;
  public const int PLAIN_VIRTUAL = 1;
  public const int PURE_VIRTUAL = 2;

  public const string tab2 = "  ";
  public const string tab4 = "    ";
  public const string tab8 = "        ";
}
