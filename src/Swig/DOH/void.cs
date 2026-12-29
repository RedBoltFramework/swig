global using static Swig.void_c;

namespace Swig;

public sealed class DohVoid : Doh {
  public object ptr;
  public Action<object> del;

  public override string objname => "VoidObj";

  public override Doh doh_copy() => NewVoid(ptr, null);
  public override object doh_data() => ptr;
}

public static partial class void_c {
  public static Doh NewVoid(object ptr, Action<object> del) => new DohVoid { ptr = ptr, del = del };
}
