global using static Swig.fragment_c;

namespace Swig;

/* -----------------------------------------------------------------------------
 * This file is part of SWIG, which is licensed as a whole under version 3
 * (or any later version) of the GNU General Public License. Some additional
 * terms also apply to certain portions of SWIG. The full details of the SWIG
 * license and copyrights can be found in the LICENSE and COPYRIGHT files
 * included with the SWIG source code as distributed by the SWIG developers
 * and at https://www.swig.org/legal.html.
 *
 * fragment.c
 *
 * This file manages named code fragments.  Code fragments are typically
 * used to hold helper-code that may or may not be included in the wrapper
 * file (depending on what features are actually used in the interface).
 *
 * By using fragments, it's possible to greatly reduce the amount of
 * wrapper code and to generate cleaner wrapper files.
 * ----------------------------------------------------------------------------- */

// REVIEW: nextSibling, Delattr, SwigType_typedef_resolve_all, Swig_name_mangle_type, Swig_cparse_replace_descriptor, Swig_filebyname, Swig_error, Swig_warning and WARN_FRAGMENT_NOT_FOUND are not in src/Swig/DOH. Check their owner and signature.
public static partial class fragment_c {

private static Hash fragments = null;
private static Hash looking_fragments = null;
private static int debug = 0;

/* -----------------------------------------------------------------------------
 * Swig_fragment_register()
 *
 * Add a fragment. Use the original Node*, so, if something needs to be
 * changed, lang.cxx doesn't need to be touched again.
 * ----------------------------------------------------------------------------- */

public static void Swig_fragment_register(Node fragment) {
  if (Getattr(fragment, "emitonly") != null) {
    Swig_fragment_emit(fragment);
    return;
  } else {
    String name = Copy(Getattr(fragment, "value"));
    String type = Getattr(fragment, "type");
    if (type != null) {
      SwigType rtype = SwigType_typedef_resolve_all(type);
      String mangle = Swig_name_mangle_type(type);
      Append(name, mangle);
      Delete(mangle);
      Delete(rtype);
      if (debug != 0)
        Printf(stdout, "register fragment %s %s\n", name, type);
    }
    if (fragments == null) {
      fragments = NewHash();
    }
    if (Getattr(fragments, name) == null) {
      String section = Copy(Getattr(fragment, "section"));
      String ccode = Copy(Getattr(fragment, "code"));
      Hash kwargs = Getattr(fragment, "kwargs");
      Setmeta(ccode, "section", section);
      if (kwargs != null) {
        Setmeta(ccode, "kwargs", kwargs);
      }
      Setfile(ccode, Getfile(fragment));
      Setline(ccode, Getline(fragment));
      /* Replace $descriptor() macros */
      Swig_cparse_replace_descriptor(ccode);
      Setattr(fragments, name, ccode);
      if (debug != 0)
        Printf(stdout, "registering fragment %s %s\n", name, section);
      Delete(section);
      Delete(ccode);
    }
    Delete(name);
  }
}

/* -----------------------------------------------------------------------------
 * Swig_fragment_emit()
 *
 * Emit a fragment
 * ----------------------------------------------------------------------------- */

// REVIEW: char_index returns an index, not a pointer. Swig_fragment_emit cuts the text at each comma by index, not by writing NUL.
private static int char_index(string str, char c) {
  int i = 0;
  while (At(str, i) != '\0' && (c != At(str, i)))
    ++i;
  return (c == At(str, i)) ? i : -1;
}

public static void Swig_fragment_emit(Node n) {
  String code;
  int pc;
  string rest;
  string tok;
  String t;
  String mangle = null;
  String name = null;
  String type = null;

  name = Getattr(n, "value");
  if (name == null) {
    name = n;
  }

  if (fragments == null) {
    Swig_warning(WARN_FRAGMENT_NOT_FOUND, Getfile(n), Getline(n), "Fragment '%s' not found.\n", name);
    return;
  }

  type = Getattr(n, "type");
  if (type != null) {
    mangle = Swig_name_mangle_type(type);
  }

  if (debug != 0)
    Printf(stdout, "looking fragment %s %s\n", name, type);
  t = Copy(name);
  rest = Char(t);
  pc = char_index(rest, ',');
  tok = pc >= 0 ? rest.Substring(0, pc) : rest;
  while (tok != null) {
    String fname = NewString(tok);
    if (mangle != null)
      Append(fname, mangle);
    if (looking_fragments != null && Getattr(looking_fragments, fname) != null) {
      return;
    }
    code = Getattr(fragments, fname);
    if (debug != 0)
      Printf(stdout, "looking subfragment %s\n", fname);
    if (code != null && Strcmp(code, "ignore") != 0) {
      String section = Getmeta(code, "section");
      Hash nn = Getmeta(code, "kwargs");
      if (looking_fragments == null)
        looking_fragments = NewHash();
      Setattr(looking_fragments, fname, "1");
      while (nn != null) {
        if (Equal(Getattr(nn, "name"), "fragment")) {
          if (debug != 0)
            Printf(stdout, "emitting fragment %s %s\n", nn, type);
          Setfile(nn, Getfile(n));
          Setline(nn, Getline(n));
          Swig_fragment_emit(nn);
        }
        nn = nextSibling(nn);
      }
      if (section != null) {
        File f = Swig_filebyname(section);
        if (f == null) {
          Swig_error(Getfile(code), Getline(code), "Bad section '%s' in %%fragment declaration for code fragment '%s'\n", section, fname);
        } else {
          if (debug != 0)
            Printf(stdout, "emitting subfragment %s %s\n", fname, section);
          if (debug != 0)
            Printf(f, "/* begin fragment %s */\n", fname);
          Printf(f, "%s\n", code);
          if (debug != 0)
            Printf(f, "/* end fragment %s */\n\n", fname);
          Setattr(fragments, fname, "ignore");
          Delattr(looking_fragments, fname);
        }
      }
    } else if (code == null && type != null) {
      SwigType rtype = SwigType_typedef_resolve_all(type);
      if (!Equal(type, rtype)) {
        String ename = Copy(Getattr(n, "value"));
        String emangle = Swig_name_mangle_type(type);
        Append(ename, emangle);
        Setfile(ename, Getfile(n));
        Setline(ename, Getline(n));
        Swig_fragment_emit(ename);
        Delete(emangle);
        Delete(ename);
      }
      Delete(rtype);
    }

    if (code == null) {
      Swig_warning(WARN_FRAGMENT_NOT_FOUND, Getfile(n), Getline(n), "Fragment '%s' not found.\n", fname);
    }
    rest = pc >= 0 ? rest.Substring(pc + 1) : null;
    if (rest != null) {
      pc = char_index(rest, ',');
      tok = pc >= 0 ? rest.Substring(0, pc) : rest;
    } else {
      tok = null;
    }
    Delete(fname);
  }
  Delete(t);
}

}
