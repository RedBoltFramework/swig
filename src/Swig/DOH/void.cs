global using static Swig.void_c;

namespace Swig;

public sealed class DohVoid : Doh {
  public object ptr;
  public Action<object> del;

  public override string objname => "VoidObj";

  public override Doh doh_copy() => throw new NotImplementedException("Void_copy");
  public override object doh_data() => throw new NotImplementedException("Void_data");
}

public static partial class void_c {
  public static Doh NewVoid(object ptr, Action<object> del) => throw new NotImplementedException("DohNewVoid");
}
