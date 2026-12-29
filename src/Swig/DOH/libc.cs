global using static Swig.libc_h;

using System.Globalization;
using System.IO;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;

namespace Swig;

// The part of the C library that the port uses. All functions are ASCII and ordinal ("C" locale).
// A function that returns a pointer into its argument returns an index here, or -1 for NULL.
public static class libc_h {
  public const int EOF = -1;
  public const int SEEK_SET = 0;
  public const int SEEK_CUR = 1;
  public const int SEEK_END = 2;
  public const int EXIT_SUCCESS = 0;
  public const int EXIT_FAILURE = 1;
  public const int INT_MAX = int.MaxValue;

  public const int ENOENT = 2;
  public const int EACCES = 13;
  public const int ENOTDIR = 20;
  public const int EISDIR = 21;
  public const int ERANGE = 34;

  public static Doh stdout = NewFileFromFile(new BufferedStream(Console.OpenStandardOutput()));
  public static Doh stderr = NewFileFromFile(Console.OpenStandardError());

  // The code that runs a file operation sets this field from the exception.
  public static int errno;

  // C flushes the open files at each normal end of the program.
  [ModuleInitializer]
  internal static void flush_at_exit() => AppDomain.CurrentDomain.ProcessExit += (_, _) => fflush(null);

  internal static int errno_of(Exception e) => e switch {
    FileNotFoundException or DirectoryNotFoundException or ArgumentException => ENOENT,
    UnauthorizedAccessException => EACCES,
    _ => e.HResult,  // On Unix, .NET keeps the errno of an IOException here
  };

  // The text of the port has one `char` for each byte. .NET has UTF-16 text for the arguments, paths and environment.
  // shortcut: a name that is not valid UTF-8 does not survive, upgrade when a user has such a file.
  public static string from_os(string s) => s == null ? null : Encoding.Latin1.GetString(Encoding.UTF8.GetBytes(s));
  public static string to_os(string s) => Encoding.UTF8.GetString(Encoding.Latin1.GetBytes(s));

  // The part of `s` before the first NUL.
  internal static string cstr(string s) {
    int nul = s.IndexOf('\0');
    return nul < 0 ? s : s.Substring(0, nul);
  }

  public static int strcmp(string s1, string s2) => strncmp(s1, s2, INT_MAX);

  public static int strncmp(string s1, string s2, int n) {
    for (int i = 0; i < n; i++) {
      char c1 = At(s1, i);
      char c2 = At(s2, i);
      if (c1 != c2)
        return c1 - c2;
      if (c1 == '\0')
        break;
    }
    return 0;
  }

  public static int strchr(string s, int c) {
    s = cstr(s);
    return (byte)c == 0 ? s.Length : s.IndexOf((char)(byte)c);
  }

  public static int strrchr(string s, int c) {
    s = cstr(s);
    return (byte)c == 0 ? s.Length : s.LastIndexOf((char)(byte)c);
  }

  public static int strstr(string s1, string s2) => cstr(s1).IndexOf(cstr(s2), StringComparison.Ordinal);

  public static int strcspn(string s, string reject) {
    s = cstr(s);
    int i = s.AsSpan().IndexOfAny(cstr(reject));
    return i < 0 ? s.Length : i;
  }

  private static string strtok_rest;

  public static string strtok(string s, string delim) {
    string rest = s == null ? strtok_rest : cstr(s);
    rest = rest?.TrimStart(delim.ToCharArray());
    if (string.IsNullOrEmpty(rest)) {
      strtok_rest = null;
      return null;
    }
    int end = strcspn(rest, delim);
    strtok_rest = end < rest.Length ? rest.Substring(end + 1) : null;
    return rest.Substring(0, end);
  }

  public static int atoi(string s) => (int)strtol(s, out _, 10);

  // shortcut: no hexadecimal, "inf" or "nan" input, upgrade when a caller needs them.
  public static double atof(string s) {
    int i = 0;
    while (isspace(At(s, i)))
      i++;
    int start = i;
    if (At(s, i) == '-' || At(s, i) == '+')
      i++;
    int digits = 0;
    for (; isdigit(At(s, i)); i++)
      digits++;
    if (At(s, i) == '.') {
      for (i++; isdigit(At(s, i)); i++)
        digits++;
    }
    if (digits == 0)
      return 0;
    if (At(s, i) == 'e' || At(s, i) == 'E') {
      int e = i + 1;
      if (At(s, e) == '-' || At(s, e) == '+')
        e++;
      if (isdigit(At(s, e))) {
        while (isdigit(At(s, e)))
          e++;
        i = e;
      }
    }
    return double.Parse(s.AsSpan(start, i - start), NumberStyles.Float, CultureInfo.InvariantCulture);
  }

  // The C23 rules of glibc: base 0 and base 2 accept the prefix "0b".
  private static ulong parse_integer(string s, out int end, int @base, out bool negative, out bool overflow) {
    static int digit(char c) => isdigit(c) ? c - '0' : isalpha(c) ? tolower(c) - 'a' + 10 : 99;
    int i = 0;
    while (isspace(At(s, i)))
      i++;
    negative = At(s, i) == '-';
    if (negative || At(s, i) == '+')
      i++;
    if (At(s, i) == '0') {
      char prefix = tolower(At(s, i + 1));
      if (prefix == 'x' && @base is 0 or 16 && digit(At(s, i + 2)) < 16) {
        i += 2;
        @base = 16;
      } else if (prefix == 'b' && @base is 0 or 2 && digit(At(s, i + 2)) < 2) {
        i += 2;
        @base = 2;
      } else if (@base == 0) {
        @base = 8;
      }
    } else if (@base == 0) {
      @base = 10;
    }
    overflow = false;
    ulong value = 0;
    end = 0;
    for (int d; (d = digit(At(s, i))) < @base; end = ++i) {
      if (value > (ulong.MaxValue - (ulong)d) / (ulong)@base)
        overflow = true;
      value = value * (ulong)@base + (ulong)d;
    }
    return value;
  }

  // `end` is the index of the first character that is not a part of the number.
  public static long strtol(string s, out int end, int @base) {
    ulong value = parse_integer(s, out end, @base, out bool negative, out bool overflow);
    if (overflow || value > (ulong)long.MaxValue + (negative ? 1UL : 0UL)) {
      errno = ERANGE;
      return negative ? long.MinValue : long.MaxValue;
    }
    return negative ? -(long)value : (long)value;
  }

  public static ulong strtoul(string s, out int end, int @base) {
    ulong value = parse_integer(s, out end, @base, out bool negative, out bool overflow);
    if (overflow) {
      errno = ERANGE;
      return ulong.MaxValue;
    }
    return negative ? 0 - value : value;
  }

  public static ulong strtoull(string s, out int end, int @base) => strtoul(s, out end, @base);

  public static bool isalpha(int c) => c is >= 'a' and <= 'z' or >= 'A' and <= 'Z';
  public static bool isalnum(int c) => isalpha(c) || isdigit(c);
  public static bool isdigit(int c) => c is >= '0' and <= '9';
  public static bool isxdigit(int c) => c is >= '0' and <= '9' or >= 'a' and <= 'f' or >= 'A' and <= 'F';
  public static bool isspace(int c) => c is ' ' or >= '\t' and <= '\r';
  public static bool isupper(int c) => c is >= 'A' and <= 'Z';
  public static int tolower(int c) => c is >= 'A' and <= 'Z' ? c + 32 : c;
  public static int toupper(int c) => c is >= 'a' and <= 'z' ? c - 32 : c;
  public static char tolower(char c) => (char)tolower((int)c);
  public static char toupper(char c) => (char)toupper((int)c);

  // Formats one conversion. `spec` is the full specification, for example "%-10.3g".
  // All printf functions use this helper. A bool argument counts as 0 or 1.
  public static string format_arg(string spec, object arg) {
    int i = 1;
    bool left = false, plus = false, space = false, alt = false, zero = false;
    for (; At(spec, i) is '-' or '+' or ' ' or '#' or '0' or '\''; i++) {
      left |= spec[i] == '-';
      plus |= spec[i] == '+';
      space |= spec[i] == ' ';
      alt |= spec[i] == '#';
      zero |= spec[i] == '0';
    }
    int width = 0;
    for (; isdigit(At(spec, i)); i++)
      width = width * 10 + spec[i] - '0';
    int prec = -1;
    if (At(spec, i) == '.') {
      prec = 0;
      for (i++; isdigit(At(spec, i)); i++)
        prec = prec * 10 + spec[i] - '0';
    }
    string size = spec.Substring(i, spec.Length - 1 - i);

    string prefix = "";
    string body;
    char code = spec[^1];
    switch (code) {
      case 's':
        body = arg as string ?? (arg == null ? "" : Char(arg is DohString ? (Doh)arg : Str((Doh)arg)));
        body = cstr(body);
        if (prec >= 0 && prec < body.Length)
          body = body.Substring(0, prec);
        zero = false;
        break;
      case 'c':
        body = ((char)(byte)to_integer(arg)).ToString();
        zero = false;
        break;
      case 'p':
        if (arg == null) {
          body = "(nil)";
        } else {
          prefix = "0x";
          body = (arg is Doh d ? d.serial : RuntimeHelpers.GetHashCode(arg)).ToString("x");
        }
        zero = false;
        break;
      case 'd' or 'i' or 'o' or 'u' or 'x' or 'X': {
        long value = to_integer(arg);
        bool signed = code is 'd' or 'i';
        value = size switch {
          "" => signed ? (int)value : (uint)value,
          "h" => signed ? (short)value : (ushort)value,
          "hh" => signed ? (sbyte)value : (byte)value,
          _ => value,
        };
        if (signed)
          prefix = value < 0 ? "-" : plus ? "+" : space ? " " : "";
        ulong magnitude = signed && value < 0 ? 0 - (ulong)value : (ulong)value;
        body = code switch {
          'o' => Convert.ToString((long)magnitude, 8),
          'x' => magnitude.ToString("x"),
          'X' => magnitude.ToString("X"),
          _ => magnitude.ToString(CultureInfo.InvariantCulture),
        };
        if (magnitude == 0 && prec == 0)
          body = "";
        body = body.PadLeft(Math.Max(prec, 0), '0');
        if (alt && code == 'o' && !body.StartsWith('0'))
          body = "0" + body;
        if (alt && magnitude != 0 && code is ('x' or 'X'))
          prefix = "0" + code;
        zero &= prec < 0;
        break;
      }
      case 'f' or 'F' or 'e' or 'E' or 'g' or 'G': {
        double value = Convert.ToDouble(arg, CultureInfo.InvariantCulture);
        prefix = double.IsNegative(value) ? "-" : plus ? "+" : space ? " " : "";
        if (double.IsFinite(value)) {
          body = format_double(Math.Abs(value), tolower(code), prec < 0 ? 6 : prec, alt);
        } else {
          body = double.IsNaN(value) ? "nan" : "inf";
          zero = false;
        }
        if (isupper(code))
          body = body.ToUpperInvariant();
        break;
      }
      default:
        throw new NotSupportedException("printf conversion " + spec);
    }
    if (zero && !left)
      body = body.PadLeft(Math.Max(width - prefix.Length, 0), '0');
    body = prefix + body;
    return left ? body.PadRight(width) : body.PadLeft(width);
  }

  // The C type `char` has a sign on the reference platform.
  private static long to_integer(object arg) => arg switch {
    null => 0,
    ulong u => (long)u,
    char c => (sbyte)c,
    _ => Convert.ToInt64(arg, CultureInfo.InvariantCulture),
  };

  // .NET rounds a tie away from zero, but glibc rounds the exact value half to even. Thus this code uses the exact value.
  private static string format_double(double value, char code, int prec, bool alt) {
    // digits * 10^-scale is the exact value
    long bits = BitConverter.DoubleToInt64Bits(value);
    int exponent = (int)(bits >> 52);
    long mantissa = bits & 0xfffffffffffff;
    if (exponent != 0)
      mantissa |= 1L << 52;
    else
      exponent = 1;
    exponent -= 1075;
    int scale = exponent < 0 ? -exponent : 0;
    string digits = (exponent < 0 ? mantissa * BigInteger.Pow(5, scale) : (BigInteger)mantissa << exponent).ToString();

    // The first `n` digits, rounded. A carry can add one digit.
    string round(int n) {
      if (n < 0)
        return "0";
      if (n >= digits.Length)
        return digits.PadRight(n, '0');
      BigInteger head = n == 0 ? 0 : BigInteger.Parse(digits.AsSpan(0, n));
      if (digits[n] > '5' || (digits[n] == '5' && (!head.IsEven || digits.AsSpan(n + 1).ContainsAnyExcept('0'))))
        head++;
      return head.ToString();
    }

    string point(string all, int decimals) {
      all = all.PadLeft(decimals + 1, '0');
      string fraction = all.Substring(all.Length - decimals);
      return all.Substring(0, all.Length - decimals) + (decimals > 0 || alt ? "." : "") + fraction;
    }

    int x = 0;  // The decimal exponent
    string significant = null;
    if (code != 'f') {
      if (code == 'g')
        prec = Math.Max(prec, 1) - 1;
      significant = value == 0 ? new string('0', prec + 1) : round(prec + 1);
      if (value != 0)
        x = digits.Length - scale - 1;
      if (significant.Length > prec + 1) {
        significant = significant.Substring(0, prec + 1);
        x++;
      }
    }
    bool fixed_point = code == 'f' || (code == 'g' && x >= -4 && x <= prec);
    if (code == 'g' && fixed_point)
      prec -= x;
    string result = fixed_point ? point(round(digits.Length - scale + prec), prec) : point(significant, prec);
    if (code == 'g' && !alt && result.Contains('.'))
      result = result.TrimEnd('0').TrimEnd('.');
    return fixed_point ? result : result + (x < 0 ? "e-" : "e+") + Math.Abs(x).ToString("00", CultureInfo.InvariantCulture);
  }

  // Returns the text. Cut it at the call site if the C buffer can be too small.
  public static string snprintf(string format, params object[] ap) {
    int next_arg = 0;
    // A literal null as the only argument gives a null array.
    object va_arg() => ap == null ? null : ap[next_arg++];
    StringBuilder text = new StringBuilder();
    format = cstr(format);
    for (int i = 0; i < format.Length; i++) {
      if (format[i] != '%') {
        text.Append(format[i]);
        continue;
      }
      StringBuilder spec = new StringBuilder("%");
      for (i++; At(format, i) is var c && (isdigit(c) || "-+ #'.*hlLqjzt".Contains(c)); i++) {
        if (c != '*') {
          spec.Append(c);
          continue;
        }
        long value = to_integer(va_arg());
        if (value < 0 && spec[^1] == '.')
          spec.Length--;  // A negative precision counts as no precision
        else
          spec.Append(value);
      }
      if (At(format, i) == '%')
        text.Append('%');
      else
        text.Append(format_arg(spec.Append(At(format, i)).ToString(), va_arg()));
    }
    return text.ToString();
  }

  public static int printf(string format, params object[] ap) => fprintf(stdout, format, ap);

  public static int fprintf(Doh stream, string format, params object[] ap) {
    string s = snprintf(format, ap);
    return Write(stream, s, s.Length);
  }

  public static int fputs(string s, Doh stream) {
    s = cstr(s);
    return Write(stream, s, s.Length);
  }

  public static int fputc(int c, Doh stream) => Putc(c, stream);

  // A null stream selects all open files, as in C.
  public static int fflush(Doh stream) {
    if (stream == null) {
      flush_open_files();
      return fflush(stdout);
    }
    try {
      ((DohFile)stream).filep?.Flush();
      return 0;
    } catch (IOException e) {
      errno = errno_of(e);
      return EOF;
    }
  }

  public static string getenv(string name) => from_os(Environment.GetEnvironmentVariable(to_os(name)));

  public static int remove(string filename) {
    string path = to_os(filename);
    try {
      if (System.IO.File.Exists(path))
        System.IO.File.Delete(path);
      else
        Directory.Delete(path);
      return 0;
    } catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException) {
      errno = errno_of(e);
      return -1;
    }
  }

  public static string strerror(int errnum) => Marshal.GetPInvokeErrorMessage(errnum);
}
