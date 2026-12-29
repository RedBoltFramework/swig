global using static Swig.swig_h;

namespace Swig;

public enum ErrorMessageFormat { EMF_STANDARD, EMF_MICROSOFT }

public static class swig_h {
  public const int SWIG_OK = 1;
  public const int SWIG_ERROR = 0;
  public const int SWIG_NOWRAP = 0;
  public const string NSPACE_SEPARATOR = ".";
  // C uses 0 as a null String.
  public const string NSPACE_TODO = null;

  public const int T_BOOL = 1;
  public const int T_SCHAR = 2;
  public const int T_UCHAR = 3;
  public const int T_SHORT = 4;
  public const int T_USHORT = 5;
  public const int T_INT = 7;
  public const int T_UINT = 8;
  public const int T_LONG = 9;
  public const int T_ULONG = 10;
  public const int T_LONGLONG = 11;
  public const int T_ULONGLONG = 12;
  public const int T_FLOAT = 20;
  public const int T_DOUBLE = 21;
  public const int T_LONGDOUBLE = 22;
  public const int T_FLTCPLX = 23;
  public const int T_DBLCPLX = 24;
  public const int T_AUTO = 26;
  public const int T_COMPLEX = T_DBLCPLX;
  public const int T_CHAR = 29;
  public const int T_WCHAR = 30;
  public const int T_USER = 31;
  public const int T_VOID = 32;
  public const int T_STRING = 33;
  public const int T_POINTER = 34;
  public const int T_REFERENCE = 35;
  public const int T_ARRAY = 36;
  public const int T_FUNCTION = 37;
  public const int T_MPOINTER = 38;
  public const int T_VARARGS = 39;
  public const int T_RVALUE_REFERENCE = 40;
  public const int T_WSTRING = 41;
  public const int T_UNKNOWN = 42;

  public const int CWRAP_EXTEND = 0x01;
  public const int CWRAP_SMART_POINTER = 0x02;
  public const int CWRAP_NATURAL_VAR = 0x04;
  public const int CWRAP_DIRECTOR_ONE_CALL = 0x08;
  public const int CWRAP_DIRECTOR_TWO_CALLS = 0x10;
  public const int CWRAP_ALL_PROTECTED_ACCESS = 0x20;
  public const int CWRAP_SMART_POINTER_OVERLOAD = 0x40;
}
