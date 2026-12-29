global using static Swig.fio_c;

using System.Text;

namespace Swig;

public static partial class fio_c {
  private const string fmt_codes = "dioxXucsSfeEgGpn";

  private static Doh encodings;

  private static int Writen(Doh @out, ReadOnlySpan<char> buffer) {
    int len = buffer.Length;
    while (buffer.Length > 0) {
      int ret = Write(@out, buffer, buffer.Length);
      if (ret < 0)
        return -1;
      buffer = buffer.Slice(ret);
    }
    return len;
  }

  public static void DohEncoding(string name, Func<Doh, Doh> fn) {
    encodings ??= NewHash();
    Setattr(encodings, name, NewVoid(fn, null));
  }

  private static Doh encode(string name, Doh s) {
    int cfmt = strchr(name, ':');
    Doh tmp = null;
    if (cfmt >= 0) {
      tmp = NewString(name.Substring(cfmt + 1));
      Append(tmp, s);
      Setfile(tmp, Getfile(s));
      Setline(tmp, Getline(s));
      name = name.Substring(0, cfmt);
    }
    Doh handle = encodings == null ? null : Getattr(encodings, name);
    if (handle == null)
      return Copy(s);
    if (tmp != null)
      s = tmp;
    long pos = Tell(s);
    Seek(s, 0, SEEK_SET);
    Doh ns = ((Func<Doh, Doh>)Data(handle))(s);
    Seek(s, pos, SEEK_SET);
    return ns;
  }

  // The states and their numbers are the ones of C. The width and precision variables of C only set the buffer size.
  public static int vPrintf(Doh so, string format, object[] ap) {
    int state = 0;
    int nbytes = 0;
    int plevel = 0;
    int next_arg = 0;
    // Not static: an encoder calls Printf again.
    StringBuilder newformat = null;
    StringBuilder encoder = null;

    // A literal null as the only argument gives a null array.
    object va_arg() => ap == null ? null : ap[next_arg++];

    format = cstr(format);
    for (int i = 0; i < format.Length; i++) {
      char p = format[i];
      bool is_code = fmt_codes.Contains(p);
      switch (state) {
        case 0: // Ordinary text
          if (p != '%') {
            int end = format.IndexOf('%', i);
            if (end < 0)
              end = format.Length;
            ReadOnlySpan<char> run = format.AsSpan(i, end - i);
            if (so is DohString ds) {
              ds.putrun(run);
            } else {
              foreach (char c in run)
                Putc(c, so);
            }
            nbytes += run.Length;
            i = end - 1;
          } else if (i + 1 < format.Length && format[i + 1] == 's' && next_arg < ap?.Length && ap[next_arg] is string or DohString) {
            // Fast path for a plain "%s": the text to the first NUL, without a new string.
            object a = va_arg();
            ReadOnlySpan<char> text = a is DohString s ? s.str.AsSpan(0, s.len) : (string)a;
            int nul = text.IndexOf('\0');
            if (nul >= 0)
              text = text.Slice(0, nul);
            nbytes += text.Length;
            if (Writen(so, text) < 0)
              return -1;
            i++;
          } else {
            (newformat ??= new StringBuilder()).Clear().Append(p);
            encoder?.Clear();
            state = 10;
          }
          break;
        case 10: // Look for a width and precision
          if (isdigit(p) && p != '0') {
            newformat.Append(p);
            state = 20;
          } else if (is_code) {
            i--;
            state = 100;
          } else if (p == '*') {
            newformat.Append(format_arg("%d", va_arg()));
            state = 30;
          } else if (p == '%') {
            Putc(p, so);
            nbytes++;
            state = 0;
          } else if (p == '(') {
            ++plevel;
            (encoder ??= new StringBuilder()).Clear();
            state = 60;
          } else {
            newformat.Append(p);
          }
          break;
        case 20: // In a width field
        case 30: // After a width from an argument
          if (state == 20 && isdigit(p)) {
            newformat.Append(p);
          } else if (is_code) {
            i--;
            state = 100;
          } else if (p == '.') {
            newformat.Append(p);
            state = 40;
          } else {
            // C drops this character, for example the `l` of "%10ld".
            state = 50;
          }
          break;
        case 40: // Start of the precision
          if (isdigit(p) && p != '0') {
            newformat.Append(p);
            state = 41;
          } else if (p == '*') {
            newformat.Append(format_arg("%d", va_arg()));
            state = 50;
          } else if (is_code) {
            i--;
            state = 100;
          } else {
            newformat.Append(p);
            state = 50;
          }
          break;
        case 41:
          if (isdigit(p)) {
            newformat.Append(p);
          } else if (is_code) {
            i--;
            state = 100;
          } else {
            newformat.Append(p);
            state = 50;
          }
          break;
        case 50: // Wait for the format specifier
          if (is_code) {
            i--;
            state = 100;
          } else {
            newformat.Append(p);
          }
          break;
        case 60: // An encoding header
          if (p == '(')
            ++plevel;
          else if (p == ')')
            --plevel;
          if (p == ')' && plevel <= 0)
            state = 10;
          else
            encoder.Append(p);
          break;
        case 100: { // A formatting code
          object arg = p == 'n' ? null : va_arg();
          string text = "";
          if (p == 's' || p == 'S') {
            if (encoder?.Length > 0) {
              Doh s = arg as Doh;
              if (s == null) {
                s = NewString((string)arg);
                Seek(s, 0, SEEK_SET);
              } else if (!DohIsString(s)) {
                s = Str(s);
              }
              arg = encode(encoder.ToString(), s);
            }
            text = format_arg(newformat.Append('s').ToString(), arg);
            if (p == 'S')
              Delete(arg as Doh);
          } else if (p != 'n') {
            text = format_arg(newformat.Append(p).ToString(), arg);
          }
          nbytes += text.Length;
          if (Writen(so, cstr(text)) < 0)
            return -1;
          state = 0;
          break;
        }
      }
    }
    return nbytes;
  }

  public static int Printf(Doh obj, string format, params object[] ap) => vPrintf(obj, format, ap);

  // Stops at the first null argument, as C does.
  public static int Printv(Doh f, params object[] ap) {
    int ret = 0;
    foreach (object obj in ap ?? []) {
      if (obj == null || obj == None)
        break;
      if (obj is Doh d) {
        ret += Dump(d, f);
      } else {
        string s = cstr((string)obj);
        ret += Write(f, s, s.Length);
      }
    }
    return ret;
  }

  public static int Copyto(Doh @in, Doh @out) {
    int nbytes = 0;
    char[] buffer = new char[16384];
    if (@in == null || @out == null)
      return 0;
    int ret;
    while ((ret = Read(@in, buffer, buffer.Length)) > 0) {
      if (Writen(@out, buffer.AsSpan(0, ret)) < 0)
        nbytes = -1;
      nbytes += ret;
    }
    return nbytes;
  }

  public static Doh Split(Doh @in, char ch, int nsplits) {
    Doh list = NewList();
    if (DohIsString(@in))
      Seek(@in, 0, SEEK_SET);
    while (true) {
      Doh str = NewStringEmpty();
      int c;
      do {
        c = Getc(@in);
      } while (c != EOF && c == ch);
      if (c != EOF) {
        Putc(c, str);
        while (true) {
          c = Getc(@in);
          if (c == EOF || (c == ch && nsplits != 0))
            break;
          Putc(c, str);
        }
        nsplits--;
      }
      Append(list, str);
      if (c == EOF)
        break;
    }
    return list;
  }

  public static Doh SplitLines(Doh @in) {
    Doh list = NewList();
    if (DohIsString(@in))
      Seek(@in, 0, SEEK_SET);
    int c = 0;
    while (c != EOF) {
      Doh str = NewStringEmpty();
      while ((c = Getc(@in)) != '\n' && c != EOF)
        Putc(c, str);
      Append(list, str);
    }
    return list;
  }

  // C tests only for a negative count, and thus does not stop at the end of the input.
  public static Doh Readline(Doh @in) {
    int c;
    int n = 0;
    Doh s = NewStringEmpty();
    while ((c = Getc(@in)) != '\n') {
      if (c == EOF)
        return n == 0 ? null : s;
      if (c == '\r')
        continue;
      Putc(c, s);
      n++;
    }
    return s;
  }
}
