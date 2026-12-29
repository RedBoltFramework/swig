using System.Threading;

namespace Swig;

internal static class Program {
  // The recursive functions of the parser and the type system need a large stack.
  private const int STACK_SIZE = 256 * 1024 * 1024;

  private static int Main(string[] args) {
    int status = 1;
    Thread thread = new Thread(() => status = run(args), STACK_SIZE);
    thread.Start();
    thread.Join();
    return status;
  }

  // The port of main.cxx replaces this body.
  private static int run(string[] args) {
    if (args.Length == 1 && args[0] == "-selfcheck")
      return selfcheck() ? 0 : 1;
    throw new NotImplementedException("SWIG_main");
  }

  // `==` on Doh is reference equality, also for equal text and through an alias.
  private static bool selfcheck() {
    String a = "x";
    String b = "x";
    Doh c = a;
    return !(a == b) && a != b && a == c && (String)(string)null == null;
  }
}
