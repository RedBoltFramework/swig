global using static Swig.fio_c;

namespace Swig;

public static partial class fio_c {
  public static void DohEncoding(string name, Func<Doh, Doh> fn) => throw new NotImplementedException("DohEncoding");
  public static int vPrintf(Doh so, string format, object[] ap) => throw new NotImplementedException("DohvPrintf");
  public static int Printf(Doh obj, string format, params object[] ap) => throw new NotImplementedException("DohPrintf");
  // Stops at the first null argument, as C does.
  public static int Printv(Doh f, params object[] ap) => throw new NotImplementedException("DohPrintv");
  public static int Copyto(Doh @in, Doh @out) => throw new NotImplementedException("DohCopyto");
  public static Doh Split(Doh @in, char ch, int nsplits) => throw new NotImplementedException("DohSplit");
  public static Doh SplitLines(Doh @in) => throw new NotImplementedException("DohSplitLines");
  public static Doh Readline(Doh @in) => throw new NotImplementedException("DohReadline");
}
