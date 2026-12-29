global using static Swig.util_c;

namespace Swig;

public static partial class util_c {
  /* -----------------------------------------------------------------------------
   * Swig_cparse_trim_whitespace()
   *
   * Removes any leading and trailing whitespace from the string 's', in place.
   * ----------------------------------------------------------------------------- */

  public static void Swig_cparse_trim_whitespace(String s) {
    string c;
    int leading = 0;

    Chop(s);
    c = Char(s);
    while (isspace(At(s, leading))) // REVIEW: C string index replaced by At, which returns NUL at the end
      leading++;
    if (leading > 0)
      Delslice(s, 0, leading);
  }

  /* -----------------------------------------------------------------------------
   * Swig_cparse_trim_parenthesis()
   *
   * The expression 's' with the parentheses that enclose the whole of it removed,
   * so '(gp)' gives 'gp' and '((x))' gives 'x'.  Returns a new string, or 0 when
   * the expression is not parenthesised as a whole.  Neither '(a)+(b)' nor the
   * cast '(int)x' is, the first parenthesis of each being closed before the end
   * of the expression.
   * ----------------------------------------------------------------------------- */

  public static String Swig_cparse_trim_parenthesis(String s) {
    String trimmed = null;
    string text = Char(s); // REVIEW: C pointer 'text' and 'p' replaced by string and index

    while (text.Length > 0 && text[0] == '(') {
      int depth = 0;
      int p;
      for (p = 0; p < text.Length; p++) {
        if (text[p] == '(') {
          depth++;
        } else if (text[p] == ')') {
          if (--depth == 0)
            break;
        }
      }
      if (p + 1 != text.Length)
        break;
      /* 'text' points into 'trimmed' after the first pass, so copy it out before deleting 'trimmed'. */
      String inner = NewStringWithSize(text.Substring(1), p - 1);
      Delete(trimmed);
      trimmed = inner;
      Swig_cparse_trim_whitespace(trimmed);
      text = Char(trimmed);
    }
    return trimmed;
  }

  /* -----------------------------------------------------------------------------
   * Swig_cparse_replace_descriptor()
   *
   * Replaces type descriptor string $descriptor() with the SWIG type descriptor
   * string.
   * ----------------------------------------------------------------------------- */

  public static void Swig_cparse_replace_descriptor(String s) {
    char[] tmp = new char[512]; // REVIEW: C char buffer and pointer 'd' replaced by char array and index
    String arg = null;
    SwigType t;
    int c = -1; // REVIEW: C pointer 'c' replaced by index into Char(s)

    while ((c = Strstr(s, "$descriptor(")) >= 0) {
      string cs = Char(s);
      int d = 0;
      int level = 0;
      while (c < cs.Length) {
        if (cs[c] == '(')
          level++;
        if (cs[c] == ')') {
          level--;
          if (level == 0) {
            break;
          }
        }
        tmp[d] = cs[c];
        d++;
        c++;
      }
      tmp[d] = '\0';
      arg = NewString(new string(tmp, 12, d - 12));
      t = Swig_cparse_type(arg);
      Delete(arg);
      arg = null;

      if (t != null) {
        String mangle;
        String descriptor;

        mangle = SwigType_manglestr(t);
        descriptor = NewStringf("SWIGTYPE%s", mangle);
        SwigType_remember(t);
        tmp[d] = ')';
        d++;
        tmp[d] = '\0';
        Replace(s, new string(tmp, 0, d), descriptor, DOH_REPLACE_ANY);
        Delete(mangle);
        Delete(descriptor);
        Delete(t);
      } else {
        Swig_error(Getfile(s), Getline(s), "Bad $descriptor() macro.\n");
        break;
      }
    }
  }

  /* -----------------------------------------------------------------------------
   * Swig_cparse_smartptr()
   *
   * Parse the type in smartptr feature and convert into a SwigType.
   * Error out if the parsing fails as this is like a parser syntax error.
   * ----------------------------------------------------------------------------- */

  public static SwigType Swig_cparse_smartptr(Node n) {
    SwigType smart = null;
    String smartptr = Getattr(n, "feature:smartptr");
    if (smartptr != null) {
      SwigType cpt = Swig_cparse_type(smartptr);
      if (cpt != null) {
        smart = SwigType_typedef_resolve_all(cpt);
        Delete(cpt);
      } else {
        Swig_error(Getfile(n), Getline(n), "Invalid type (%s) in 'smartptr' feature for class %s.\n", smartptr, SwigType_namestr(Getattr(n, "name")));
      }
    }
    return smart;
  }

  /* -----------------------------------------------------------------------------
   * Swig_cparse_new_node()
   *
   * Create an empty parse node, setting file and line number information
   * ----------------------------------------------------------------------------- */

  public static Node Swig_cparse_new_node(Doh tag) {
    Node n = NewHash();
    set_nodeType(n, tag);
    Setfile(n, cscanner_c.cparse_file); // REVIEW: extern global defined in CParse/cscanner.c
    Setline(n, cscanner_c.cparse_line); // REVIEW: extern global defined in CParse/cscanner.c
    return n;
  }
}
