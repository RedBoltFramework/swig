global using static Swig.error_c;

namespace Swig;

public static partial class error_c {
  public static void Swig_warning(int wnum, Doh filename, int line, string fmt, params object[] ap) => throw new NotImplementedException("Swig_warning");
  public static void Swig_error(Doh filename, int line, string fmt, params object[] ap) => throw new NotImplementedException("Swig_error");
  public static int Swig_error_count() => throw new NotImplementedException("Swig_error_count");
  public static void Swig_error_silent(int s) => throw new NotImplementedException("Swig_error_silent");
  public static void Swig_warnfilter(Doh wlist, int add) => throw new NotImplementedException("Swig_warnfilter");
  public static void Swig_warnall() => throw new NotImplementedException("Swig_warnall");
  public static int Swig_warn_count() => throw new NotImplementedException("Swig_warn_count");
  public static void Swig_error_msg_format(ErrorMessageFormat format) => throw new NotImplementedException("Swig_error_msg_format");
  public static String Swig_stringify_with_location(Doh @object) => throw new NotImplementedException("Swig_stringify_with_location");
  public static void Swig_diagnostic(Doh filename, int line, string fmt, params object[] ap) => throw new NotImplementedException("Swig_diagnostic");
}
