global using static Swig.string_c;

using System.Runtime.CompilerServices;

namespace Swig;

public sealed class DohString : Doh {
  public Doh file;
  public int line;
  public int len;
  public int hashkey = -1;
  public int sp;
  // The length of the array is more than `len`, and `str[len]` is NUL.
  // Null until the first change: `snapshot` then holds the text. Read through `text`.
  public char[] str;

  internal ReadOnlySpan<char> text {
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    get => str != null ? str.AsSpan(0, len) : snapshot;
  }

  // The string that Char returns. Each change of the text sets it to null.
  public string snapshot;

  // `s` stops at the first NUL, as a C string does.
  public DohString(string s) {
    snapshot = cstr(s);
    len = sp = snapshot.Length;
  }

  private DohString() { }

  // Shares all characters of a snapshot, also NUL.
  internal static DohString share(string s) => new() { snapshot = s, len = s.Length, sp = s.Length };

  // Copies all characters, also NUL.
  internal DohString(ReadOnlySpan<char> s) {
    len = sp = s.Length;
    str = new char[len + 1];
    s.CopyTo(str);
  }

  public override string objname => "String";

  // Each function that changes the text calls this.
  private void changed() {
    materialize();
    hashkey = -1;
    snapshot = null;
  }

  private void materialize() {
    if (str != null)
      return;
    str = new char[len + 1];
    snapshot.CopyTo(str);
  }

  // Makes sure that the array holds `length` characters and the NUL.
  private void reserve(int length) {
    if (length >= str.Length)
      Array.Resize(ref str, Math.Max(2 * str.Length, length + 1));
  }

  private static int count_newlines(ReadOnlySpan<char> s) => s.Count('\n');

  public override Doh doh_copy() {
    DohString s = snapshot != null ? share(snapshot) : new DohString(text);
    s.hashkey = hashkey;
    s.sp = sp;
    s.line = line;
    s.file = file;
    return s;
  }

  public override void doh_clear() {
    changed();
    len = 0;
    str[0] = '\0';
    sp = 0;
  }

  public override Doh doh_str() => new DohString((string)doh_data());
  public override object doh_data() => snapshot ??= new string(str, 0, len);  // `str` is not null without a snapshot
  public override int doh_dump(Doh @out) {
    int nsent = 0;
    while (nsent < len) {
      int ret = Write(@out, text.Slice(nsent), len - nsent);
      if (ret < 0)
        return ret;
      nsent += ret;
    }
    return nsent;
  }

  public override int doh_len() => len;

  // The C type `char` has a sign on the reference platform.
  public override int doh_hashval() {
    if (hashkey < 0) {
      uint h = 0;
      foreach (char c in text.Slice(0, Math.Min(len, 50)))
        h = h * 33 + (uint)(sbyte)c;
      hashkey = (int)(h & 0x7fffffff);
    }
    return hashkey;
  }

  public override int doh_cmp(Doh obj2) {
    DohString s2 = (DohString)obj2;
    ReadOnlySpan<char> a = text, b = s2.text;
    int i = a.CommonPrefixLength(b);
    if (i < len && i < s2.len)
      return (sbyte)a[i] < (sbyte)b[i] ? -1 : 1;
    return len.CompareTo(s2.len);
  }

  public override bool doh_equal(Doh obj2) {
    DohString s2 = (DohString)obj2;
    return text.SequenceEqual(s2.text);
  }

  // C makes an empty string from a null file name.
  public override void doh_setfile(Doh file) => this.file = file ?? NewString((string)null);
  public override Doh doh_getfile() => file;
  public override void doh_setline(int line) => this.line = line;
  public override int doh_getline() => line;

  public override int doh_delitem(int index) {
    changed();
    if (index == DOH_END)
      index = len - 1;
    if (index == DOH_BEGIN)
      index = 0;
    if (len == 0)
      return 0;
    if (sp > index) {
      sp--;
      if (str[index] == '\n')
        line--;
    }
    Array.Copy(str, index + 1, str, index, len - 1 - index);
    str[--len] = '\0';
    return 0;
  }

  public override int doh_insitem(int index, Doh value) {
    if (value == null)
      return 0;
    DohString s = (DohString)value;
    // The insert moves the text of this object. Thus an insert of the object in itself needs a copy.
    return insert(index, s == this ? (string)s.doh_data() : s.text);
  }

  internal int insert(int pos, ReadOnlySpan<char> data) {
    changed();
    bool append = pos == DOH_END;
    pos = append ? len : Math.Clamp(pos, 0, len);
    reserve(len + data.Length);
    Array.Copy(str, pos, str, pos + data.Length, len - pos);
    data.CopyTo(str.AsSpan(pos));
    len += data.Length;
    str[len] = '\0';
    if (append) {
      if (sp >= pos) {
        if (sp < len)
          line += count_newlines(str.AsSpan(sp, len - sp));
        sp = len;
      }
    } else if (sp >= pos) {
      line += count_newlines(data);
      sp += data.Length;
    }
    return 0;
  }

  public override int doh_delslice(int sindex, int eindex) {
    if (len == 0)
      return 0;
    changed();
    if (eindex == DOH_END)
      eindex = len;
    if (sindex == DOH_BEGIN)
      sindex = 0;
    int size = eindex - sindex;
    if (sp > sindex) {
      int end;
      if (sp > eindex) {
        end = eindex;
        sp -= size;
      } else {
        end = sp;
        sp = sindex;
      }
      for (int i = sindex; i < end; i++) {
        if (str[i] == '\n')
          line--;
      }
    }
    Array.Copy(str, eindex, str, sindex, len - eindex);
    len -= size;
    str[len] = '\0';
    return 0;
  }

  // The result is 0 at the end of the text.
  public override int doh_read(Span<char> buffer) {
    int reallen = Math.Min(buffer.Length, len - sp);
    if (reallen > 0) {
      text.Slice(sp, reallen).CopyTo(buffer);
      sp += reallen;
    }
    return reallen;
  }

  public override int doh_write(ReadOnlySpan<char> buffer) {
    changed();
    if (sp > len)
      sp = len;
    reserve(sp + buffer.Length);
    buffer.CopyTo(str.AsSpan(sp));
    sp += buffer.Length;
    if (sp > len)
      len = sp;
    str[len] = '\0';
    return buffer.Length;
  }

  public override int doh_putc(int ch) {
    changed();
    if (sp >= len) {
      reserve(sp + 1);
      str[sp] = (char)(byte)ch;
      len = ++sp;
      str[len] = '\0';
    } else {
      str[sp++] = (char)(byte)ch;
    }
    if (ch == '\n')
      line++;
    return ch;
  }

  // The same result as doh_putc for each character of `s`, also for a character above 0xFF.
  internal void putrun(ReadOnlySpan<char> s) {
    if (s.IsEmpty)
      return;
    changed();
    reserve(sp + s.Length);
    Span<char> dst = str.AsSpan(sp, s.Length);
    s.CopyTo(dst);
    if (s.ContainsAnyExceptInRange('\0', '\u00ff')) {
      for (int i = 0; i < s.Length; i++)
        dst[i] = (char)(byte)s[i];
    }
    line += count_newlines(s);
    sp += s.Length;
    if (sp > len) {
      len = sp;
      str[len] = '\0';
    }
  }

  public override int doh_getc() {
    if (sp >= len)
      return EOF;
    // Replace can make `sp` negative. C then reads before its buffer.
    int c = sp < 0 ? 0 : text[sp];
    sp++;
    if (c == '\n')
      line++;
    return c;
  }

  public override int doh_ungetc(int ch) {
    if (ch == EOF)
      return ch;
    if (sp <= 0)
      return EOF;
    sp--;
    if (ch == '\n')
      line--;
    return ch;
  }

  // As in C, SEEK_END subtracts the offset, and a forward seek counts the characters after each step.
  public override int doh_seek(long offset, int whence) {
    int pos = whence switch {
      SEEK_SET => 0,
      SEEK_END => len,
      _ => sp,
    };
    if (whence == SEEK_END)
      offset = -offset;
    int nsp = Math.Max((int)(pos + offset), 0);
    if (len > 0 && nsp > len)
      nsp = len;
    if (nsp > sp) {
      while (sp != nsp) {
        if (is_newline(++sp))
          ++line;
      }
    } else {
      while (sp != nsp) {
        if (is_newline(--sp))
          --line;
      }
    }
    return 0;
  }

  // The position can be out of the text. C then reads memory that is not a part of the text.
  private bool is_newline(int i) => i >= 0 && i < len && text[i] == '\n';

  public override long doh_tell() => sp;

  public override int doh_replace(Doh token, Doh rep, int flags) => replace(Char(token), Char(rep), flags);

  internal int replace(string token, string rep, int flags) {
    token = cstr(token);
    rep = cstr(rep);
    if (token.Length == 0)
      return 0;
    // No array for a text without the token.
    if (text.IndexOf(token) < 0)
      return 0;
    materialize();
    return new replace_simple(this, token, rep, flags).run();
  }

  public override void doh_chop() {
    changed();
    while (len > 0 && isspace(str[len - 1])) {
      if (sp >= len) {
        sp--;
        if (str[len - 1] == '\n')
          line--;
      }
      len--;
    }
    str[len] = '\0';
  }

  // The C function replace_simple with its four copies of the quote and comment search in one function.
  // All pointers are indexes in `text`, and -1 is NULL.
  private ref struct replace_simple {
    private readonly DohString s;
    private readonly char[] text;
    private readonly int nul;  // The C string functions stop here
    private readonly string token;
    private readonly string rep;
    private readonly int flags;
    private bool noquote;
    private bool nocomment;

    public replace_simple(DohString s, string token, string rep, int flags) {
      this.s = s;
      text = s.str;
      nul = Array.IndexOf(text, '\0');
      this.token = token;
      this.rep = rep;
      this.flags = flags;
      noquote = (flags & DOH_REPLACE_NOQUOTE) != 0;
      nocomment = (flags & DOH_REPLACE_NOCOMMENT) != 0;
    }

    private int find(int from, string what) {
      int i = text.AsSpan(from, nul - from).IndexOf(what);
      return i < 0 ? -1 : from + i;
    }

    private int find_quote(int from) {
      int i = text.AsSpan(from, nul - from).IndexOfAny('"', '\'');
      return i < 0 ? -1 : from + i;
    }

    private static bool is_id(char c) => isalnum(c) || c == '_';

    private int match(int from) {
      // The C order of the tests.
      bool number_end = false, id_begin = false, id_end = false;
      if ((flags & DOH_REPLACE_ID_END) != 0)
        id_end = true;
      else if ((flags & DOH_REPLACE_ID_BEGIN) != 0)
        id_begin = true;
      else if ((flags & DOH_REPLACE_ID) != 0)
        id_begin = id_end = true;
      else if ((flags & DOH_REPLACE_NUMBER_END) != 0)
        number_end = true;

      while (true) {
        int m = find(from, token);
        if (m < 0)
          return -1;
        char after = text[m + token.Length];
        if ((id_begin && m > 0 && is_id(text[m - 1])) || (id_end && is_id(after)) || (number_end && isdigit(after)))
          from = m + 1;
        else
          return m;
      }
    }

    private int end_quote(int from) {
      int qs = from;
      char qc = text[from];
      while (true) {
        int q = find_quote(from + 1);
        int nl = find(from + 1, "\n");
        if (nl >= 0 && nl < q) {
          // A new line is before the end of the string
          if (text[nl - 1] == '\\') {
            from = nl + 1;
            continue;
          }
          return qs;
        }
        if (q < 0)
          return nl >= 0 ? qs : -1;
        if (text[q] == qc && text[q - 1] != '\\')
          return q;
        from = q;
      }
    }

    private int end_comment(int from) {
      int end = find(from, "*/");
      return end < 0 ? -1 : end + 1;
    }

    // Moves the match `c` out of quotes and comments. The search for them starts at `from`.
    // The first pass of `expand` stops at the last quote or comment, but does not clear the flag.
    private int skip(int from, int c, bool counting = false) {
      if (noquote) {
        int q = find_quote(from);
        if (q < 0) {
          if (counting)
            return -1;
          noquote = false;
        }
        while (q >= 0 && q < c) {
          int q2 = end_quote(q);
          if (q2 < 0)
            return -1;
          if (q2 > c) {
            c = match(q2 + 1);
            if (c < 0)
              return -1;
          }
          q = find_quote(q2 + 1);
          if (q < 0)
            noquote = false;
        }
      }
      if (nocomment) {
        int q = find(from, "/*");
        if (q < 0) {
          if (counting)
            return -1;
          nocomment = false;
        }
        while (q >= 0 && q < c) {
          int q2 = end_comment(q);
          if (q2 < 0)
            return -1;
          if (q2 > c) {
            c = match(q2 + 1);
            if (c < 0)
              return -1;
          }
          q = find(q2 + 1, "/*");
          if (q < 0)
            nocomment = false;
        }
      }
      return c;
    }

    public int run() {
      int from = match(0);
      if (from < 0)
        return 0;
      s.changed();
      from = skip(0, from);
      if (from < 0)
        return 0;
      int count = (flags & DOH_REPLACE_FIRST) != 0 ? 1 : -1;
      return rep.Length <= token.Length ? shrink(from, count) : expand(from, count);
    }

    // The text becomes shorter or keeps its length. The replacement is in place.
    // The test of the character before a match can thus see the new text, as in C.
    private int shrink(int from, int count) {
      int delta = rep.Length - token.Length;
      int rcount = 0;
      int t = from;
      while (true) {
        rep.CopyTo(text.AsSpan(t));
        t += rep.Length;
        rcount++;
        from += token.Length;
        int c = --count == 0 ? -1 : skip(from, match(from));
        int end = c >= 0 ? c : s.len + 1;
        Array.Copy(text, from, text, t, end - from);
        t += end - from;
        if (c < 0)
          break;
        from = c;
      }
      s.len += delta * rcount;
      text[s.len] = '\0';
      if (s.sp >= s.len)
        s.sp += delta * rcount;
      return rcount;
    }

    private int expand(int first, int count) {
      // C counts first and then copies. The two passes can find different matches,
      // because the first pass can clear `noquote` and `nocomment` for the second pass.
      int rcount = 1;
      int from = first + token.Length;
      for (int ic = count - 1; ic != 0; ic--) {
        int c = match(from);
        if (c >= 0)
          c = skip(from, c, true);
        if (c < 0)
          break;
        rcount++;
        from = c + token.Length;
      }

      int growth = (rep.Length - token.Length) * rcount;
      char[] ns = new char[Math.Max(text.Length, s.len + growth + 1)];
      Array.Copy(text, ns, first);
      int t = first;
      from = first;
      for (int i = 0; i < rcount; i++) {
        rep.CopyTo(ns.AsSpan(t));
        t += rep.Length;
        from += token.Length;
        int c = i < rcount - 1 ? skip(from, match(from)) : s.len;
        Array.Copy(text, from, ns, t, c - from);
        t += c - from;
        from = c;
      }
      s.str = ns;
      if (s.sp >= s.len)
        s.sp += growth;
      s.len += growth;
      ns[s.len] = '\0';
      return rcount;
    }
  }
}

public static partial class string_c {
  public static Doh NewString(Doh c) =>
    c is null ? NewStringEmpty() : copy_text((DohString)c);
  private static DohString copy_text(DohString c) {
    DohString s = c.snapshot != null ? DohString.share(c.snapshot) : new DohString(c.text);
    s.hashkey = c.hashkey;
    return s;
  }
  public static Doh NewString(string c) => new DohString(c ?? "");
  public static Doh NewStringEmpty() => new DohString("");

  // All characters of `s`, without a string or a DohString for the source.
  public static Doh NewStringSpan(ReadOnlySpan<char> s) => DohString.share(new string(s));

  public static Doh NewStringWithSize(Doh c, int len) {
    if (c == null)
      return NewStringEmpty();
    DohString s = (DohString)c;
    if (len <= s.len)
      return new DohString(s.text.Slice(0, len));
    // A longer result has NUL after the text.
    char[] padded = new char[len];
    s.text.CopyTo(padded);
    return new DohString(padded.AsSpan());
  }

  public static Doh NewStringf(Doh fmt, params object[] ap) => NewStringf(Char(fmt), ap);
  public static Doh NewStringf(string fmt, params object[] ap) {
    Doh r = NewStringEmpty();
    vPrintf(r, fmt, ap);
    return r;
  }

  public static int Strcmp(Doh s1, Doh s2) => strcmp(Char(s1), Char(s2));
  // The overloads with a string do not make a DohString from it.
  public static int Strcmp(Doh s1, string s2) => strcmp(Char(s1), s2);
  public static int Strncmp(Doh s1, string s2, int n) => strncmp(Char(s1), s2, n);
  public static int Strstr(Doh s1, string s2) {
    string p1 = Char(s1);
    return p1 == null ? -1 : s2 == null ? 0 : strstr(p1, s2);
  }
  public static int Strncmp(Doh s1, Doh s2, int n) => strncmp(Char(s1), Char(s2), n);
  // The result is an index in Char(s1), or -1 for a NULL result in C.
  public static int Strstr(Doh s1, Doh s2) {
    string p1 = Char(s1);
    string p2 = Char(s2);
    return p1 == null ? -1 : p2 == null ? 0 : strstr(p1, p2);
  }
  public static int Strchr(Doh s1, int ch) => strchr(Char(s1), ch);
}
