global using static Swig.libc_h;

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

  public static Doh stdout;
  public static Doh stderr;

  // The code that runs a file operation sets this field from the exception.
  public static int errno;

  public static int strcmp(string s1, string s2) => throw new NotImplementedException("strcmp");
  public static int strncmp(string s1, string s2, int n) => throw new NotImplementedException("strncmp");
  public static int strchr(string s, int c) => throw new NotImplementedException("strchr");
  public static int strrchr(string s, int c) => throw new NotImplementedException("strrchr");
  public static int strstr(string s1, string s2) => throw new NotImplementedException("strstr");
  public static int strcspn(string s, string reject) => throw new NotImplementedException("strcspn");
  public static string strtok(string s, string delim) => throw new NotImplementedException("strtok");

  public static int atoi(string s) => throw new NotImplementedException("atoi");
  public static double atof(string s) => throw new NotImplementedException("atof");
  // `end` is the index of the first character that is not a part of the number.
  public static long strtol(string s, out int end, int @base) => throw new NotImplementedException("strtol");
  public static ulong strtoul(string s, out int end, int @base) => throw new NotImplementedException("strtoul");
  public static ulong strtoull(string s, out int end, int @base) => throw new NotImplementedException("strtoull");

  public static bool isalpha(int c) => throw new NotImplementedException("isalpha");
  public static bool isalnum(int c) => throw new NotImplementedException("isalnum");
  public static bool isdigit(int c) => throw new NotImplementedException("isdigit");
  public static bool isxdigit(int c) => throw new NotImplementedException("isxdigit");
  public static bool isspace(int c) => throw new NotImplementedException("isspace");
  public static bool isupper(int c) => throw new NotImplementedException("isupper");
  public static int tolower(int c) => throw new NotImplementedException("tolower");
  public static int toupper(int c) => throw new NotImplementedException("toupper");
  public static char tolower(char c) => throw new NotImplementedException("tolower");
  public static char toupper(char c) => throw new NotImplementedException("toupper");

  // Formats one conversion. `spec` is the full specification, for example "%-10.3g".
  // All printf functions use this helper. A bool argument counts as 0 or 1.
  public static string format_arg(string spec, object arg) => throw new NotImplementedException("format_arg");
  // Returns the text. Cut it at the call site if the C buffer can be too small.
  public static string snprintf(string format, params object[] ap) => throw new NotImplementedException("snprintf");
  public static int printf(string format, params object[] ap) => throw new NotImplementedException("printf");
  public static int fprintf(Doh stream, string format, params object[] ap) => throw new NotImplementedException("fprintf");
  public static int fputs(string s, Doh stream) => throw new NotImplementedException("fputs");
  public static int fputc(int c, Doh stream) => throw new NotImplementedException("fputc");
  public static int fflush(Doh stream) => throw new NotImplementedException("fflush");

  public static string getenv(string name) => throw new NotImplementedException("getenv");
  public static int remove(string filename) => throw new NotImplementedException("remove");
  public static string strerror(int errnum) => throw new NotImplementedException("strerror");
}
