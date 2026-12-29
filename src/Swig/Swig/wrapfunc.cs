global using static Swig.wrapfunc_c;

namespace Swig;

public sealed class Wrapper {
  public Hash localh;
  public String def;
  public String locals;
  public String code;
}

public static partial class wrapfunc_c {
  public static Wrapper NewWrapper() => throw new NotImplementedException("NewWrapper");
  public static void DelWrapper(Wrapper w) => throw new NotImplementedException("DelWrapper");
  public static void Wrapper_compact_print_mode_set(int flag) => throw new NotImplementedException("Wrapper_compact_print_mode_set");
  public static void Wrapper_pretty_print(String str, File f) => throw new NotImplementedException("Wrapper_pretty_print");
  public static void Wrapper_compact_print(String str, File f) => throw new NotImplementedException("Wrapper_compact_print");
  public static void Wrapper_print(Wrapper w, File f) => throw new NotImplementedException("Wrapper_print");
  public static int Wrapper_add_local(Wrapper w, Doh name, Doh decl) => throw new NotImplementedException("Wrapper_add_local");
  public static int Wrapper_add_localv(Wrapper w, Doh name, params object[] ap) => throw new NotImplementedException("Wrapper_add_localv");
  public static bool Wrapper_check_local(Wrapper w, Doh name) => throw new NotImplementedException("Wrapper_check_local");
  public static string Wrapper_new_local(Wrapper w, Doh name, Doh decl) => throw new NotImplementedException("Wrapper_new_local");
  public static string Wrapper_new_localv(Wrapper w, Doh name, params object[] ap) => throw new NotImplementedException("Wrapper_new_localv");
}
