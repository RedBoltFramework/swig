global using static Swig.memory_c;

namespace Swig;

public static partial class memory_c {
  public static Doh None;

  // False only for null. A C `char *` that is not a DOH object has no equivalent here.
  public static bool DohCheck(Doh ptr) => throw new NotImplementedException("DohCheck");
  public static void DohIntern(Doh obj) => throw new NotImplementedException("DohIntern");
  public static void DohMemoryDebug() => throw new NotImplementedException("DohMemoryDebug");
  public static void SetExitHandler(Action<int> new_handler) => throw new NotImplementedException("DohSetExitHandler");
  public static void Exit(int status) => throw new NotImplementedException("DohExit");
}
