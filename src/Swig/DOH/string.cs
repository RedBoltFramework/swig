global using static Swig.string_c;

namespace Swig;

public sealed class DohString : Doh {
  public Doh file;
  public int line;
  public int len;
  public int hashkey = -1;
  public int sp;
  public char[] str;

  // The string that Char returns. Each change of the text sets it to null.
  public string snapshot;

  // `s` stops at the first NUL, as a C string does.
  public DohString(string s) {
    int nul = s.IndexOf('\0');
    snapshot = nul < 0 ? s : s.Substring(0, nul);
    str = snapshot.ToCharArray();
    len = str.Length;
  }

  public override string objname => "String";

  public override Doh doh_copy() => throw new NotImplementedException("CopyString");
  public override void doh_clear() => throw new NotImplementedException("String_clear");
  public override Doh doh_str() => throw new NotImplementedException("String_str");
  public override object doh_data() => throw new NotImplementedException("String_data");
  public override int doh_dump(Doh @out) => throw new NotImplementedException("String_dump");
  public override int doh_len() => throw new NotImplementedException("String_len");
  public override int doh_hashval() => throw new NotImplementedException("String_hash");
  public override int doh_cmp(Doh obj2) => throw new NotImplementedException("String_cmp");
  public override bool doh_equal(Doh obj2) => throw new NotImplementedException("String_equal");
  public override void doh_setfile(Doh file) => throw new NotImplementedException("String_setfile");
  public override Doh doh_getfile() => throw new NotImplementedException("String_getfile");
  public override void doh_setline(int line) => throw new NotImplementedException("String_setline");
  public override int doh_getline() => throw new NotImplementedException("String_getline");
  public override int doh_delitem(int index) => throw new NotImplementedException("String_delitem");
  public override int doh_insitem(int index, Doh value) => throw new NotImplementedException("String_insert");
  public override int doh_delslice(int sindex, int eindex) => throw new NotImplementedException("String_delslice");
  public override int doh_read(Span<char> buffer) => throw new NotImplementedException("String_read");
  public override int doh_write(ReadOnlySpan<char> buffer) => throw new NotImplementedException("String_write");
  public override int doh_putc(int ch) => throw new NotImplementedException("String_putc");
  public override int doh_getc() => throw new NotImplementedException("String_getc");
  public override int doh_ungetc(int ch) => throw new NotImplementedException("String_ungetc");
  public override int doh_seek(long offset, int whence) => throw new NotImplementedException("String_seek");
  public override long doh_tell() => throw new NotImplementedException("String_tell");
  public override int doh_replace(Doh token, Doh rep, int flags) => throw new NotImplementedException("String_replace");
  public override void doh_chop() => throw new NotImplementedException("String_chop");
}

public static partial class string_c {
  public static Doh NewString(Doh c) => throw new NotImplementedException("DohNewString");
  public static Doh NewString(string c) => throw new NotImplementedException("DohNewString");
  public static Doh NewStringEmpty() => throw new NotImplementedException("DohNewStringEmpty");
  public static Doh NewStringWithSize(Doh c, int len) => throw new NotImplementedException("DohNewStringWithSize");
  public static Doh NewStringf(Doh fmt, params object[] ap) => throw new NotImplementedException("DohNewStringf");
  public static Doh NewStringf(string fmt, params object[] ap) => throw new NotImplementedException("DohNewStringf");

  public static int Strcmp(Doh s1, Doh s2) => throw new NotImplementedException("DohStrcmp");
  public static int Strncmp(Doh s1, Doh s2, int n) => throw new NotImplementedException("DohStrncmp");
  // The result is an index in Char(s1), or -1 for a NULL result in C.
  public static int Strstr(Doh s1, Doh s2) => throw new NotImplementedException("DohStrstr");
  public static int Strchr(Doh s1, int ch) => throw new NotImplementedException("DohStrchr");
}
