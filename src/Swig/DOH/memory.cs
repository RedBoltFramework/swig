global using static Swig.memory_c;

namespace Swig;

public static partial class memory_c {
  public static Doh None = new DohVoid { flag_intern = true };

  private static Action<int> doh_exit_handler;

  // False only for null. A C `char *` that is not a DOH object has no equivalent here.
  public static bool DohCheck(Doh ptr) => ptr != null;
  public static void DohIntern(Doh obj) => obj.flag_intern = true;
  // The port has no object pools. Thus only the total number of objects is known.
  public static void DohMemoryDebug() => printf("Memory statistics:\n\n    Objects created: %d\n", new DohVoid().serial - 1);
  public static void SetExitHandler(Action<int> new_handler) => doh_exit_handler = new_handler;

  public static void Exit(int status) {
    Shard.AtExit();
    if (doh_exit_handler != null) {
      Action<int> handler = doh_exit_handler;
      // The handler can call Exit.
      doh_exit_handler = null;
      handler(status);
    }
    Environment.Exit(status);
  }
}
