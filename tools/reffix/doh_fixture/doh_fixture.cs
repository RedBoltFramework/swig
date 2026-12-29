global using System;
global using static Swig.base_c;
global using static Swig.doh_h;
global using static Swig.file_c;
global using static Swig.fio_c;
global using static Swig.hash_c;
global using static Swig.libc_h;
global using static Swig.list_c;
global using static Swig.memory_c;
global using static Swig.string_c;

using Swig;

// The C# copy of ref/reffix/doh_fixture.c: change both files together.
internal static class doh_fixture {
  private static uint seed = 1;
  private static int rnd(int n) {
    seed = seed * 1103515245u + 12345u;
    return (int)((seed >> 16) % (uint)n);
  }

  private static int sign(int x) {
    return Math.Sign(x);
  }

  private static void show(string tag, Doh s) {
    Printf(stdout, "%s: [%s] len=%d sp=%d line=%d hash=%d\n", tag, s, Len(s), (int)Tell(s), Getline(s), Hashval(s));
  }

  // Prints text with each hexadecimal address changed to '@'.
  private static void show_masked(Doh s) {
    string c = Char(s);
    for (int i = 0; i < c.Length;) {
      if (At(c, i) == '0' && At(c, i + 1) == 'x') {
        Printf(stdout, "@");
        i += 2;
        while (isxdigit(At(c, i)))
          i++;
      } else {
        Printf(stdout, "%c", c[i++]);
      }
    }
    Printf(stdout, "\n");
  }

  private static void show_hash(string tag, Doh h) {
    DohIterator i;
    Printf(stdout, "%s: len=%d", tag, Len(h));
    for (i = First(h); i.key != null; i = Next(i))
      Printf(stdout, " %s=%s", i.key, i.item);
    Printf(stdout, "\n");
  }

  private static int by_length(Doh a, Doh b) {
    return Len(a) - Len(b);
  }

  private static void test_hash() {
    int i;
    Doh h = NewHash(), c, k, l;
    DohIterator it;
    for (i = 0; i < 700; i++) {
      Doh key = NewStringf("%s%d", i % 3 != 0 ? "sym:" : "k", i * 7 % 1000);
      Doh val = NewStringf("%d", i);
      int r = Setattr(h, key, val);
      if (r != 0)
        Printf(stdout, "replaced %s\n", key);
      if (i == 12 || i == 13 || i == 14 || i == 33 || i == 34 || i == 120 || i == 500)
        show_hash("grow", h);
    }
    show_hash("full", h);
    c = Copy(h);
    show_hash("copy", c);
    for (i = 0; i < 700; i += 2) {
      Doh key = NewStringf("%s%d", i % 3 != 0 ? "sym:" : "k", i * 7 % 1000);
      Printf(stdout, "%d", Delattr(h, key));
    }
    Printf(stdout, " %d\n", Delattr(h, "missing"));
    show_hash("deleted", h);
    for (i = 0; i < 40; i++)
      Setattr(h, NewStringf("k%d", i), "again");
    show_hash("again", h);
    // Delete the current item in the loop
    for (it = First(h); it.key != null; it = Next(it))
      if (Len(it.key) == 4)
        Delattr(h, it.key);
    show_hash("loop", h);
    Clear(h);
    show_hash("clear", h);

    // The hash uses only the first 50 bytes, thus all these keys have one chain
    h = NewHash();
    for (i = 0; i < 40; i++) {
      Doh key = NewStringf("abcdefghijabcdefghijabcdefghijabcdefghijabcdefghij%d", i);
      if (i == 0)
        Printf(stdout, "hash %d\n", Hashval(key));
      Setattr(h, key, key);
    }
    Setattr(h, "abcdefghijabcdefghijabcdefghijabcdefghijabcdefghij7", "seven");
    Setattr(h, "abcdefghijabcdefghijabcdefghijabcdefghijabcdefghij8", (Doh)null);
    show_hash("chain", h);

    h = NewHash();
    Setattr(h, "name", "caf\u00e9");
    Setattr(h, "caf\u00e9", "high");
    Setattr(h, "\u00ff\u0080", "high2");
    Setattr(h, "", "empty");
    Setattr(h, "f0", "0");
    Setattr(h, "n", "-42abc");
    Setattr(h, "d", "2.5e1x");
    SetInt(h, "int", -7);
    SetDouble(h, "double", 0.1);
    SetFlag(h, "flag");
    SetFlagAttr(h, "unset", null);
    show_hash("attrs", h);
    Setattr(h, "none", None);
    Printf(stdout, "get %s %s %s [%s]\n", Getattr(h, "name"), Getattr(h, "caf\u00e9"), Getattr(h, ""), Getattr(h, "nothing"));
    Printf(stdout, "none %d %d\n", Getattr(h, "none") == null, Checkattr(h, "name", "caf\u00e9"));
    Printf(stdout, "flags %d %d %d %d\n", GetFlag(h, "f0"), GetFlag(h, "flag"), GetFlag(h, "unset"), GetFlag(h, "missing"));
    Printf(stdout, "numbers %d %d %g %d\n", GetInt(h, "n"), GetInt(h, "int"), GetDouble(h, "d"), GetInt(h, "missing"));
    Setattr(h, "sub", NewHash());
    Setattr(Getattr(h, "sub"), "x", "y");
    Setattr(Getattr(h, "sub"), "self", h);
    l = NewList();
    Append(l, h);
    Append(l, "item");
    Append(l, l);
    Setattr(h, "list", l);
    show_masked(Str(h));
    SetMaxHashExpand(3);
    show_masked(Str(h));
    show_masked(Str(l));

    k = SortedKeys(c, null);
    show_masked(Str(k));
    k = SortedKeys(c, by_length);
    show_masked(Str(k));
    Setfile(h, null);
    Setline(h, 12);
    Printf(stdout, "file %d [%s] line %d\n", Getfile(h) != null, Getfile(h), Getline(h));
  }

  private static void test_list() {
    Doh l = NewList(), c;
    DohIterator i;
    int n;
    for (n = 0; n < 12; n++)
      Insert(l, n % 3 != 0 ? DOH_END : n / 2, NewStringf("i%d", n));
    Insert(l, 99, "last");
    Push(l, "first");
    c = Copy(l);
    Delitem(l, DOH_END);
    Delitem(l, DOH_BEGIN);
    Delitem(l, 3);
    Setitem(l, 0, "set");
    Printf(stdout, "%s %s %d %d\n%s\n", l, c, Len(l), Setitem(l, 0, null), Getitem(l, DOH_END));
    for (i = First(l); i.item != null; i = Next(i))
      Printf(stdout, "%s;", i.item);
    Printf(stdout, "%d\n", Dump(l, stdout));
    Clear(l);
    Printf(stdout, "%s|%d%d%d%d\n", l, DohIsSequence(l), DohIsMapping(l), DohIsString(l), DohIsFile(l));
  }

  private static void test_printf() {
    string[] ifmt = ["%d", "%i", "%5d|", "%-5d|", "%05d", "%+d", "% d", "%.4d", "%8.4d|", "%-8.4d|", "%x", "%X", "%#x", "%#X", "%o", "%#o", "%u", "%08x", "%hd", "%hhd", "%#.0x", "%.0d", "%c|"];
    int[] ival = [0, 1, -1, 42, -12345, 0x7fffffff, unchecked((int)0x80000000), 65];
    string[] lfmt = ["%ld", "%lu", "%lx", "%08lX", "%lld", "%llu", "%llx", "%20lld|", "%-20lld|", "%.18ld"];
    long[] lval = [0, -1, 1234567890123L, long.MinValue];
    string[] dfmt = ["%f", "%e", "%g", "%E", "%G", "%.0f", "%.1f", "%.2f", "%.3g", "%10.3f|", "%-10.2e|", "%+g", "%010.2f", "%0.17f", "%#.0f", "%.0e", "%.20g"];
    double[] dval = [0.0, -0.0, 1.0, 0.5, 1.5, 2.5, 0.125, -2.675, 0.1, 1e10, 123456.0, 1234567.0, 0.0001, 0.00001234, 9.9999999, 1e100, 1.7976931348623157e308, 4.9e-324, 999999.5];
    string[] sfmt = ["%s", "%10s|", "%-10s|", "%.2s|", "%10.2s|", "%-10.2s|", "a%%b%s", "%S"];
    string[] sval = ["", "x", "hello", "a longer text than ten", "\u00e9t\u00e9"];
    int i, j;
    string big;
    Doh s;
    double inf = 1e308 * 10;
    for (i = 0; i < ifmt.Length; i++)
      for (j = 0; j < ival.Length; j++) {
        string buf;
        int n = Printf(stdout, ifmt[i], ival[j]);
        Printf(stdout, " %d ", n);
        buf = snprintf(ifmt[i], ival[j]);
        Printf(stdout, "%s\n", buf);
      }
    for (i = 0; i < lfmt.Length; i++)
      for (j = 0; j < lval.Length; j++) {
        string buf;
        Printf(stdout, " %d\n", Printf(stdout, lfmt[i], lval[j]));
        buf = snprintf(lfmt[i], lval[j]);
        Printf(stdout, "%s\n", buf);
      }
    for (i = 0; i < dfmt.Length; i++) {
      for (j = 0; j < dval.Length; j++)
        Printf(stdout, " %d\n", Printf(stdout, dfmt[i], dval[j]));
      Printf(stdout, dfmt[i], inf);
      Printf(stdout, dfmt[i], -inf);
      Printf(stdout, "\n");
    }
    for (i = 0; i < sfmt.Length; i++)
      for (j = 0; j < sval.Length; j++) {
        Printf(stdout, " %d\n", Printf(stdout, sfmt[i], sval[j]));
        Printf(stdout, " %d\n", Printf(stdout, sfmt[i], NewString(sval[j])));
      }
    // The parser of Printf drops a character after a width
    Printf(stdout, "%10ld|%*d|%*d|%.*s|%*.*s|%-*d|\n", 5L, 6, 7, -6, 7, 2, "abc", 8, 3, "abcdef", 4, 9);
    Printf(stdout, "[%s] [%d%%] [%5%d]\n", NIL, 5, 3);
    Printf(stdout, "%d\n", Printf(stdout, "tail %"));
    Printf(stdout, "%d\n", Printf(stdout, "tail %-5"));
    big = new string('z', 699);
    s = NewStringf("%s|%600d|%-600s|%s", big, 3, "left", NewString(big));
    show("big", s);
    Printv(stdout, "a", NewString("b"), "c\n", NIL, "d");
    Printf(stdout, "%d\n", Printv(stdout, NewString("one "), "two ", NIL));
    Printf(stdout, "%d %p\n", 1, NIL);
    // A NUL in the text
    s = NewString("ab");
    Putc(0, s);
    Append(s, "cd");
    Printf(stdout, "%s %d %d\n", s, Len(s), Len(Str(s)));
  }

  private static Doh encode_upper(Doh s) {
    Doh r = NewStringEmpty();
    int c;
    while ((c = Getc(s)) != EOF)
      Putc(toupper(c), r);
    return r;
  }

  private static Doh encode_brackets(Doh s) {
    return NewStringf("<%s:%d:%s>", s, (int)Tell(s), Getfile(s));
  }

  private static void test_encoders() {
    Doh s = NewString("some Text");
    DohEncoding("upper", encode_upper);
    DohEncoding("br", encode_brackets);
    Seek(s, 3, SEEK_SET);
    Printf(stdout, "%(upper)s %(upper)s %(br)s %(none)s\n", s, "plain", s, s);
    Printf(stdout, "%(br:pre )s %(br:(x))s %(upper:a:b)s %(none:zz)s\n", s, "plain", s, s);
    Printf(stdout, "%(upper)-15s| %(upper)12s| %(upper)-12.3s| %d\n", s, s, "plain", (int)Tell(s));
  }

  private static void test_string() {
    Doh s = NewString("line1\nline2\nline3"), t;
    char[] buf = new char[32];
    int c, n;
    show("new", s);
    Seek(s, 0, SEEK_SET);
    show("seek0", s);
    while ((c = Getc(s)) != EOF && c != '2')
      ;
    show("getc", s);
    Printf(stdout, "%d\n", Ungetc(c, s));
    show("ungetc", s);
    Insert(s, 3, "A\nB");
    show("insert before", s);
    Insert(s, Len(s), "\nend");
    show("insert end", s);
    Insert(s, -9, "<");
    Insert(s, 1000, ">");
    Append(s, NewString("\nappend\n"));
    show("append", s);
    Seek(s, 0, SEEK_END);
    Append(s, "x\ny\n");
    show("append at end", s);
    Seek(s, 4, SEEK_END);
    show("seek end", s);
    Seek(s, -3, SEEK_CUR);
    show("seek cur", s);
    Putc('!', s);
    Putc('\n', s);
    show("putc", s);
    Write(s, "WRITTEN OVER THE END OF THE STRING", 34);
    show("write", s);
    Seek(s, 5, SEEK_SET);
    n = Read(s, buf, 10);
    Printf(stdout, "read %d %.*s\n", n, n, new string(buf, 0, n));
    Delslice(s, 2, 12);
    show("delslice", s);
    Delslice(s, DOH_BEGIN, 3);
    show("delslice begin", s);
    Delslice(s, 20, DOH_END);
    show("delslice end", s);
    Delitem(s, 0);
    Delitem(s, DOH_END);
    Delitem(s, 5);
    show("delitem", s);
    Append(s, " \t\r\n\v\f ");
    Seek(s, 0, SEEK_END);
    Chop(s);
    show("chop", s);
    Setfile(s, "name.i");
    Setline(s, 77);
    t = Copy(s);
    show("copy", t);
    Printf(stdout, "%s\n", Getfile(t));
    Setfile(s, null);
    Printf(stdout, "[%s] %d\n", Getfile(s), Getfile(s) != null);
    show("new from string", NewString(t));
    show("with size", NewStringWithSize("abcdef", 3));
    show("empty", NewStringEmpty());
    show("null", NewString((string)null));
    Clear(t);
    show("clear", t);
    Putc('q', t);
    show("putc empty", t);
    Printf(stdout, "%s\n", Split(NewString("  a b  c d "), ' ', -1));
    Printf(stdout, "%s\n", Split(NewString("  a b  c d "), ' ', 2));
    Printf(stdout, "%s\n", SplitLines(NewString("a\n\nb\nc")));
    t = NewString("one\r\ntwo\n");
    Seek(t, 0, SEEK_SET);
    Printf(stdout, "%s|", Readline(t));
    Printf(stdout, "%s|\n", Readline(t));
    Setmeta(t, "m", "meta");
    Printf(stdout, "%s %s\n", Getmeta(t, "m"), Getmeta(Copy(t), "m"));
    Delmeta(t, "m");
    Printf(stdout, "[%s]\n", Getmeta(t, "m"));
  }

  private static void test_compare() {
    string[] text = ["", "a", "ab", "b", "A", "\u00e9", "a\u00e9", "abcabc"];
    int i, j;
    for (i = 0; i < text.Length; i++)
      for (j = 0; j < text.Length; j++) {
        Doh a = NewString(text[i]), b = NewString(text[j]);
        int p = Strstr(a, b);
        Printf(stdout, "%d %d %d %d %d %d %d %d %d\n", sign(Cmp(a, b)), sign(Cmp(a, text[j])), sign(Strcmp(a, b)), sign(Strncmp(a, b, 1)), Equal(a, b), Equal(a, text[j]), p, (int)strcspn(text[i], text[j]), Hashval(a));
      }
    Printf(stdout, "%d %d %d %d\n", Cmp(null, (Doh)null), sign(Cmp("a", (Doh)null)), sign(Cmp(null, "a")), Equal(NewString("a"), (Doh)null));
  }

  private static readonly string[] piece = ["ab", "a", "b", "_", "1", "\"", "'", "\\", "\n", "/*", "*/", " ", "aab", "\"ab\"", "/*ab*/", "x\u00e9", "ab1", ".ab."];
  private static readonly string[] token = ["ab", "a", "aa", "b", "1", "\n", " ", "x\u00e9", "ab1"];
  private static readonly string[] repl = ["", "a", "ab", "xy", "long text", "ab ab", "\n", "_", "\"", "1"];

  private static Doh random_text(int n) {
    Doh s = NewStringEmpty();
    while (n-- > 0)
      Append(s, piece[rnd(piece.Length)]);
    return s;
  }

  private static void test_replace() {
    int[] flags = [DOH_REPLACE_ANY, DOH_REPLACE_ID, DOH_REPLACE_ID_BEGIN, DOH_REPLACE_ID_END, DOH_REPLACE_NUMBER_END, DOH_REPLACE_ANY | DOH_REPLACE_ID];
    int[] modes = [0, DOH_REPLACE_NOQUOTE, DOH_REPLACE_NOCOMMENT];
    int i;
    Doh s = NewString("a \"a\" a 'a' a");
    Printf(stdout, "%d %s\n", Replace(s, "a", "bb", DOH_REPLACE_NOQUOTE), s);
    Printf(stdout, "%d %s\n", Replace(s, "", "bb", DOH_REPLACE_ANY), s);
    Printf(stdout, "%d %s\n", Replace(s, "bb", (Doh)null, DOH_REPLACE_ANY), s);
    for (i = 0; i < 60000; i++) {
      int f = flags[rnd(flags.Length)];
      string t = token[rnd(token.Length)];
      string r = repl[rnd(repl.Length)];
      int n;
      f |= modes[rnd(modes.Length)];
      f |= rnd(4) != 0 ? 0 : DOH_REPLACE_FIRST;
      s = random_text(1 + rnd(14));
      if (Len(s) > 0)
        Seek(s, rnd(Len(s) + 1), SEEK_SET);
      n = Replace(s, t, r, f);
      Printf(stdout, "%d %x %s->%s %d ", i, f, t, r, n);
      show("replace", s);
    }
  }

  private static void test_random() {
    int i;
    Doh s = NewStringEmpty();
    for (i = 0; i < 60000; i++) {
      int op = rnd(13), r = 0, len = Len(s), a, b;
      char[] buf = new char[8];
      switch (op) {
      case 0:
        r = Append(s, random_text(rnd(4)));
        break;
      case 1:
        a = rnd(len + 3) - 1;
        r = Insert(s, a, piece[rnd(piece.Length)]);
        break;
      case 2:
        r = Putc(piece[rnd(piece.Length)][0], s);
        break;
      case 3:
        r = Getc(s);
        break;
      case 4:
        a = Tell(s) > 0 ? At(s, (int)Tell(s) - 1) : 'x';
        r = Ungetc(a, s);
        break;
      case 5:
        if (len != 0) {
          a = rnd(2 * len) - len / 2;
          r = Seek(s, a, rnd(3));
        }
        break;
      case 6:
        if (len != 0)
          r = Delitem(s, rnd(len));
        break;
      case 7:
        a = rnd(len + 1);
        b = a + rnd(len - a + 1);
        r = Delslice(s, a, b);
        break;
      case 8:
        a = rnd(piece.Length);
        r = Write(s, piece[a], piece[a].Length);
        break;
      case 9:
        a = rnd(token.Length);
        r = Replace(s, token[a], repl[rnd(repl.Length)], DOH_REPLACE_ANY);
        break;
      case 10:
        r = Read(s, buf, 5);
        if (r > 0)
          Printf(stdout, "{%.*s}", r, new string(buf, 0, r));
        break;
      case 11:
        Chop(s);
        break;
      case 12:
        s = rnd(2) != 0 ? Copy(s) : NewString(s);
        break;
      }
      Printf(stdout, "%d op%d r=%d ", i, op, r);
      show("s", s);
      if (Tell(s) < 0 || Tell(s) > Len(s) || Len(s) > 200) {
        Clear(s);
        Setline(s, 0);
      }
    }
  }

  private static void test_libc() {
    string[] num = ["", "0", "12", " -12x", "+7", "0x1F", "0x", "0b101", "0b2", "017", "089", "9223372036854775807", "9223372036854775808", "-9223372036854775808", "-9223372036854775809", "18446744073709551615", "18446744073709551616", "-1", "zz", "\t\n5"];
    int[] bases = [0, 2, 8, 10, 16, 36];
    string[] flt = ["", "1", " -1.5e3z", ".5", "5.", ".", "1e", "1e+", "1e400", "1e-400", "0.1"];
    int i, j;
    int e;
    string word;
    string tok = ",,a,b;;c,";
    for (i = 0; i < num.Length; i++) {
      for (j = 0; j < bases.Length; j++) {
        long l;
        ulong u;
        errno = 0;
        l = strtol(num[i], out e, bases[j]);
        Printf(stdout, "%ld %d %d ", l, e, errno);
        errno = 0;
        u = strtoull(num[i], out e, bases[j]);
        Printf(stdout, "%lu %d %d\n", u, e, errno);
      }
      Printf(stdout, "%d\n", atoi(num[i]));
    }
    for (i = 0; i < flt.Length; i++)
      Printf(stdout, "%g\n", atof(flt[i]));
    for (word = strtok(tok, ",;"); word != null; word = strtok(null, ",;"))
      Printf(stdout, "<%s>", word);
    for (i = 0; i < 256; i++)
      Printf(stdout, "%d%d%d%d%d%d %d %d\n", isalpha(i), isalnum(i), isdigit(i), isxdigit(i), isspace(i), isupper(i), tolower(i), toupper(i));
  }

  private static void open_error(string name, string mode) {
    Doh f = NewFile(NewString(name), mode, null);
    Printf(stdout, "open %s: %s\n", mode, f != null ? "success" : strerror(errno));
  }

  // The program runs in an empty directory.
  private static void test_file() {
    Doh names = NewList(), s, f = NewFile("caf\u00c3\u00a9.txt", "w", names);
    char[] buf = new char[64];
    int c, n;
    Printf(f, "first %d\nsecond \u00e9\n", 1);
    c = Putc(0xe9, f);
    n = Write(f, "abc", 3);
    Printf(stdout, "%d %d %d\n", c, n, (int)Tell(f));
    Delete(f);
    f = NewFile("caf\u00c3\u00a9.txt", "a", names);
    Printf(f, "more");
    Delete(f);
    Printf(stdout, "%s\n", names);
    f = NewFile("caf\u00c3\u00a9.txt", "r", null);
    c = Getc(f);
    n = Ungetc(c, f);
    Printf(stdout, "%d %d %d\n", c, n, (int)Tell(f));
    n = Read(f, buf, 7);
    Printf(stdout, "%.*s %d\n", n, new string(buf, 0, n), (int)Tell(f));
    n = Seek(f, -3, SEEK_END);
    Printf(stdout, "%d %d\n", n, Getc(f));
    c = Seek(f, -100, SEEK_CUR);
    n = Seek(f, 2, SEEK_SET);
    Printf(stdout, "%d %d %d\n", c, n, (int)Tell(f));
    s = NewStringEmpty();
    Printf(stdout, "%d\n", Copyto(f, s));
    show("file", s);
    c = Getc(f);
    Printf(stdout, "%d %d\n", c, Read(f, buf, 3));
    Seek(f, 0, SEEK_SET);
    Printf(stdout, "%s\n", SplitLines(f));
    Delete(f);
    open_error("missing", "r");
    open_error("missing/x", "w");
    open_error("caf\u00c3\u00a9.txt/x", "r");
    open_error(".", "r");
    open_error(".", "w");
    Printf(stdout, "%d\n", remove("caf\u00c3\u00a9.txt"));
    c = remove("caf\u00c3\u00a9.txt");
    Printf(stdout, "%d %s\n", c, strerror(errno));
  }

  private static int Main() {
    test_hash();
    test_list();
    test_printf();
    test_encoders();
    test_string();
    test_compare();
    test_libc();
    test_file();
    test_replace();
    test_random();
    return 0;
  }
}
