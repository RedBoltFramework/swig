global using static Swig.doh_h;

namespace Swig;

// The constants and the function macros of doh.h.
public static class doh_h {
  public const int DOH_BEGIN = -1;
  public const int DOH_END = -2;
  public const int DOH_CUR = -3;
  public const int DOH_CURRENT = -3;

  public const int DOH_REPLACE_ANY = 0x01;
  public const int DOH_REPLACE_NOQUOTE = 0x02;
  public const int DOH_REPLACE_NOCOMMENT = 0x04;
  public const int DOH_REPLACE_ID = 0x08;
  public const int DOH_REPLACE_FIRST = 0x10;
  public const int DOH_REPLACE_ID_BEGIN = 0x20;
  public const int DOH_REPLACE_ID_END = 0x40;
  public const int DOH_REPLACE_NUMBER_END = 0x80;

  // The type is string, thus NIL does not become the full `params` array.
  public const string NIL = null;

  public static int Append(Doh s, Doh x) => Insert(s, DOH_END, x);
  public static int Append(Doh s, string x) => Insert(s, DOH_END, x);
  public static int Push(Doh s, Doh x) => Insert(s, DOH_BEGIN, x);
  public static int Push(Doh s, string x) => Insert(s, DOH_BEGIN, x);

  public static int Replaceall(Doh s, Doh t, Doh r) => Replace(s, t, r, DOH_REPLACE_ANY);
  public static int Replaceall(Doh s, string t, Doh r) => Replace(s, t, r, DOH_REPLACE_ANY);
  public static int Replaceall(Doh s, string t, string r) => Replace(s, t, r, DOH_REPLACE_ANY);
  public static int Replaceid(Doh s, Doh t, Doh r) => Replace(s, t, r, DOH_REPLACE_ID);
  public static int Replaceid(Doh s, string t, Doh r) => Replace(s, t, r, DOH_REPLACE_ID);
  public static int Replaceid(Doh s, string t, string r) => Replace(s, t, r, DOH_REPLACE_ID);

  public static int SetChar(Doh obj, Doh name, Doh value) => Setattr(obj, name, value);
  public static void UnsetFlag(Doh o, Doh n) => SetFlagAttr(o, n, null);
  public static void ClearFlag(Doh o, Doh n) => SetFlagAttr(o, n, "");

  // A snapshot of the text. It does not follow a later change of the DohString.
  public static string Char(Doh x) => Data(x) as string;

  // Not in doh.h: s[i] with the terminating NUL. The Doh form does not make a snapshot.
  public static char At(string s, int i) => i < s.Length ? s[i] : '\0';
  [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
  public static char At(ReadOnlySpan<char> s, int i) => i < s.Length ? s[i] : '\0';
  public static char At(Doh s, int i) => At(((DohString)s).text, i);
}
