global using static Swig.naming_c;

namespace Swig;

/* -----------------------------------------------------------------------------
 * This file is part of SWIG, which is licensed as a whole under version 3
 * (or any later version) of the GNU General Public License. Some additional
 * terms also apply to certain portions of SWIG. The full details of the SWIG
 * license and copyrights can be found in the LICENSE and COPYRIGHT files
 * included with the SWIG source code as distributed by the SWIG developers
 * and at https://www.swig.org/legal.html.
 *
 * naming.c
 *
 * Functions for generating various kinds of names during code generation.
 *
 * Swig_name_register is used to register a format string for generating names.
 * The format string makes use of the following format specifiers:
 *
 * %c - class name is substituted
 * %f - function name is substituted
 * %m - member name is substituted
 * %n - namespace is substituted
 * %v - variable name is substituted
 * ----------------------------------------------------------------------------- */

// REVIEW: Not in src/Swig yet: SwigType_*, Swig_symbol_*, Swig_scopename_*, Swig_vla_declared_decl, Constraint_match_str, nodeType, checkAttribute, nextSibling, Swig_storage_isstatic, NSPACE_SEPARATOR. Signatures are assumed.
// REVIEW: SWIG_DEBUG is 0 in the C source. The debug Printf blocks are not converted.
public static partial class naming_c {

/* Hash table containing naming data */

private static Hash naming_hash = null;

/* -----------------------------------------------------------------------------
 * Swig_name_register()
 *
 * Register a new naming format.
 * ----------------------------------------------------------------------------- */

public static void Swig_name_register(Doh method, Doh format) {
  if (naming_hash == null)
    naming_hash = NewHash();
  Setattr(naming_hash, method, format);
}

public static void Swig_name_unregister(Doh method) {
  if (naming_hash != null) {
    Delattr(naming_hash, method);
  }
}

/* Return naming format for the specified method or the default format if none was explicitly registered */
private static Doh get_naming_format_for(string method, string def_format) {
  Doh f = naming_hash != null ? Getattr(naming_hash, method) : null;

  return f != null ? Copy(f) : NewString(def_format);
}

private static bool name_mangle(Doh r) {
  bool special = false;
  Replaceall(r, "::", "_");
  // REVIEW: The C code writes through Char(r). A char[] is written back into r.
  char[] c = Char(r).ToCharArray();
  for (int i = 0; i < c.Length; i++) {
    if (!isalnum(c[i]) && (c[i] != '_')) {
      special = true;
      switch (c[i]) {
      case '+': c[i] = 'a'; break;
      case '-': c[i] = 's'; break;
      case '*': c[i] = 'm'; break;
      case '/': c[i] = 'd'; break;
      case '<': c[i] = 'l'; break;
      case '>': c[i] = 'g'; break;
      case '=': c[i] = 'e'; break;
      case ',': c[i] = 'c'; break;
      case '(': c[i] = 'p'; break;
      case ')': c[i] = 'P'; break;
      case '[': c[i] = 'b'; break;
      case ']': c[i] = 'B'; break;
      case '^': c[i] = 'x'; break;
      case '&': c[i] = 'A'; break;
      case '|': c[i] = 'o'; break;
      case '~': c[i] = 'n'; break;
      case '!': c[i] = 'N'; break;
      case '%': c[i] = 'M'; break;
      case '.': c[i] = 'f'; break;
      case '?': c[i] = 'q'; break;
      default: c[i] = '_'; break;
      }
    }
  }
  Clear(r);
  Append(r, new string(c));
  if (special)
    Append(r, "___");
  return special;
}

/* -----------------------------------------------------------------------------
 * replace_nspace()
 *
 * Mangles in the namespace from nspace by replacing %n in name if nspace feature required.
 * ----------------------------------------------------------------------------- */

private static void replace_nspace(Doh name, Doh nspace) {
  if (nspace != null) {
    Doh namspace = NewStringf("%s_", nspace);
    // REVIEW: NSPACE_SEPARATOR is a macro in swig.h. Its value is assumed to be a string.
    Replaceall(namspace, NSPACE_SEPARATOR, "_");
    Replace(name, "%n", namspace, DOH_REPLACE_ANY);
    Delete(namspace);
  } else {
    Replace(name, "%n", "", DOH_REPLACE_ANY);
  }
}

/* -----------------------------------------------------------------------------
 * Swig_name_mangle_type()
 *
 * Same as Swig_name_mangle_string, but converting internal SwigType * to a human
 * readable string of the type (for templates). Simplifies a type that is a
 * template to the default template if possible.
 * ----------------------------------------------------------------------------- */

public static Doh Swig_name_mangle_type(SwigType s) {
  Doh mangled = null;
  Doh b = Copy(s);
  if (SwigType_istemplate(b)) {
    Doh st = Swig_symbol_template_deftype(b, null);
    Doh sq = Swig_symbol_type_qualify(st, null);
    Doh t = SwigType_namestr(sq);
    Delete(st);
    Delete(sq);
    Delete(b);
    b = t;
  }
  mangled = Swig_name_mangle_string(b);
  Delete(b);
  return mangled;
}

/* -----------------------------------------------------------------------------
 * Swig_name_type()
 *
 * Returns the name of a type.
 * ----------------------------------------------------------------------------- */

public static Doh Swig_name_type(Doh tname) {
  Doh r, s;
  Doh f = naming_hash != null ? Getattr(naming_hash, "type") : null;

  /* Don't bother doing anything else if there is no special naming format. */
  if (f != null) {
    s = Copy(f);
    Replace(s, "%c", tname, DOH_REPLACE_ANY);
  } else {
    s = tname;
  }

  r = Swig_name_mangle_string(s);

  if (s != tname)
    Delete(s);

  return r;
}

/* -----------------------------------------------------------------------------
 * Swig_name_mangle_string()
 *
 * Take a string and mangle it by stripping all non-valid C identifier
 * characters.
 *
 * This routine skips unnecessary blank spaces, therefore mangling
 * 'char *' and 'char*', 'std::pair<int, int >' and
 * 'std::pair<int,int>', produce the same result.
 *
 * However, note that 'long long' and 'long_long' produce different
 * mangled strings.
 *
 * The mangling method still is not 'perfect', for example std::pair and
 * std_pair return the same mangling. This is just a little better
 * than before, but it seems to be enough for most of the purposes.
 *
 * Having a perfect mangling will break some examples and code which
 * assume, for example, that A::get_value will be mangled as
 * A_get_value.
 * ----------------------------------------------------------------------------- */

public static Doh Swig_name_mangle_string(Doh s) {
  Doh result = NewStringEmpty();
  int space = 0;
  int state = 0;
  int pc, cb;

  string src = Char(s);
  pc = cb = 0;
  while (At(src, pc) != '\0') {
    char c = At(src, pc);
    if (isalnum(c) || (c == '_')) {
      state = 1;
      if (space != 0 && (space == state)) {
        Append(result, "_SS_");
      }
      space = 0;
      Printf(result, "%c", (int)c);

    } else {
      if (isspace(c)) {
        space = state;
        ++pc;
        continue;
      } else {
        state = 3;
        space = 0;
      }
      switch (c) {
      case '.':
        if ((cb != pc) && (At(src, pc - 1) == 'p')) {
          Append(result, "_");
          ++pc;
          continue;
        } else {
          c = 'f';
        }
        break;
      case ':':
        if (At(src, pc + 1) == ':') {
          Append(result, "_");
          ++pc;
          ++pc;
          continue;
        }
        break;
      case '*':
        c = 'm';
        break;
      case '&':
        c = 'A';
        break;
      case '<':
        c = 'l';
        break;
      case '>':
        c = 'g';
        break;
      case '=':
        c = 'e';
        break;
      case ',':
        c = 'c';
        break;
      case '(':
        c = 'p';
        break;
      case ')':
        c = 'P';
        break;
      case '[':
        c = 'b';
        break;
      case ']':
        c = 'B';
        break;
      case '^':
        c = 'x';
        break;
      case '|':
        c = 'o';
        break;
      case '~':
        c = 'n';
        break;
      case '!':
        c = 'N';
        break;
      case '%':
        c = 'M';
        break;
      case '?':
        c = 'q';
        break;
      case '+':
        c = 'a';
        break;
      case '-':
        c = 's';
        break;
      case '/':
        c = 'd';
        break;
      default:
        break;
      }
      if (isalpha(c)) {
        Printf(result, "_S%c_", (int)c);
      } else {
        Printf(result, "_S%02X_", (int)c);
      }
    }
    ++pc;
  }
  return result;
}

/* -----------------------------------------------------------------------------
 * Swig_name_wrapper()
 *
 * Returns the name of a wrapper function.
 * ----------------------------------------------------------------------------- */

public static Doh Swig_name_wrapper(Doh fname) {
  Doh r = get_naming_format_for("wrapper", "_wrap_%f");

  Replace(r, "%f", fname, DOH_REPLACE_ANY);
  name_mangle(r);
  return r;
}

/* -----------------------------------------------------------------------------
 * Swig_name_member()
 *
 * Returns the name of a class method.
 * ----------------------------------------------------------------------------- */

public static Doh Swig_name_member(Doh nspace, Doh classname, Doh membername) {
  Doh r;
  Doh rclassname;
  Doh rmembername;
  string cname;

  rclassname = SwigType_namestr(classname);
  rmembername = SwigType_namestr(membername);
  r = get_naming_format_for("member", "%n%c_%m");
  cname = Char(rclassname);
  if (SwigType_isclasskey(rclassname)) {
    // REVIEW: strchr returns -1 when there is no space. C would read past the NULL.
    cname = cname.Substring(strchr(cname, ' ') + 1);
  }
  replace_nspace(r, nspace);
  Replace(r, "%c", cname, DOH_REPLACE_ANY);
  Replace(r, "%m", rmembername, DOH_REPLACE_ANY);
  /*  name_mangle(r); */
  Delete(rclassname);
  Delete(rmembername);
  return r;
}

/* -----------------------------------------------------------------------------
 * Swig_name_get()
 *
 * Returns the name of the accessor function used to get a variable.
 * ----------------------------------------------------------------------------- */

public static Doh Swig_name_get(Doh nspace, Doh vname) {
  Doh r = get_naming_format_for("get", "%n%v_get");

#if SWIG_DEBUG
  Printf(stdout, "Swig_name_get:  '%s'\n", vname);
#endif

  replace_nspace(r, nspace);
  Replace(r, "%v", vname, DOH_REPLACE_ANY);
  /* name_mangle(r); */
  return r;
}

/* -----------------------------------------------------------------------------
 * Swig_name_set()
 *
 * Returns the name of the accessor function used to set a variable.
 * ----------------------------------------------------------------------------- */

public static Doh Swig_name_set(Doh nspace, Doh vname) {
  Doh r = get_naming_format_for("set", "%n%v_set");

  replace_nspace(r, nspace);
  Replace(r, "%v", vname, DOH_REPLACE_ANY);
  /* name_mangle(r); */
  return r;
}

/* Common implementation of all Swig_name_<special-method>() functions below. */
private static Doh make_full_name_for(string method, string def_format, Doh nspace, Doh classname) {
  Doh r;
  Doh rclassname;
  string cname;

  rclassname = SwigType_namestr(classname);
  r = get_naming_format_for(method, def_format);

  cname = Char(rclassname);
  if (SwigType_isclasskey(rclassname)) {
    // REVIEW: strchr returns -1 when there is no space. C would read past the NULL.
    cname = cname.Substring(strchr(cname, ' ') + 1);
  }

  replace_nspace(r, nspace);
  Replace(r, "%c", cname, DOH_REPLACE_ANY);
  Delete(rclassname);
  return r;
}

/* -----------------------------------------------------------------------------
 * Swig_name_construct()
 *
 * Returns the name of the accessor function used to create an object.
 * ----------------------------------------------------------------------------- */

public static Doh Swig_name_construct(Doh nspace, Doh classname) {
  return make_full_name_for("construct", "new_%n%c", nspace, classname);
}

/* -----------------------------------------------------------------------------
 * Swig_name_copyconstructor()
 *
 * Returns the name of the accessor function used to copy an object.
 * ----------------------------------------------------------------------------- */

public static Doh Swig_name_copyconstructor(Doh nspace, Doh classname) {
  return make_full_name_for("copy", "copy_%n%c", nspace, classname);
}

/* -----------------------------------------------------------------------------
 * Swig_name_destroy()
 *
 * Returns the name of the accessor function used to destroy an object.
 * ----------------------------------------------------------------------------- */

public static Doh Swig_name_destroy(Doh nspace, Doh classname) {
  return make_full_name_for("destroy", "delete_%n%c", nspace, classname);
}

/* -----------------------------------------------------------------------------
 * Swig_name_disown()
 *
 * Returns the name of the accessor function used to disown an object.
 * ----------------------------------------------------------------------------- */

public static Doh Swig_name_disown(Doh nspace, Doh classname) {
  return make_full_name_for("disown", "disown_%n%c", nspace, classname);
}

/* -----------------------------------------------------------------------------
 * Swig_name_object_set()
 *
 * Sets an object associated with a name and optional declarators.
 * ----------------------------------------------------------------------------- */

public static void Swig_name_object_set(Hash namehash, Doh name, SwigType decl, Doh @object) {
  Doh n;

#if SWIG_DEBUG
  Printf(stdout, "Swig_name_object_set:  '%s', '%s'\n", name, decl);
#endif
  n = Getattr(namehash, name);
  if (n == null) {
    n = NewHash();
    Setattr(namehash, name, n);
    Delete(n);
  }
  /* Add an object based on the declarator value */
  if (decl == null) {
    Setattr(n, "start", @object);
  } else {
    SwigType cd = Copy(decl);
    Setattr(n, cd, @object);
    Delete(cd);
  }
}

/* -----------------------------------------------------------------------------
 * Swig_name_object_get()
 *
 * Return an object associated with an optional class prefix, name, and
 * declarator.   This function operates according to name matching rules
 * described for the %rename directive in the SWIG manual.
 * ----------------------------------------------------------------------------- */

private static Doh get_object(Hash n, Doh decl) {
  Doh rn = null;
  if (n == null)
    return null;
  if (decl != null) {
    rn = Getattr(n, decl);
  } else {
    rn = Getattr(n, "start");
  }
  return rn;
}

private static Doh name_object_get(Hash namehash, Doh tname, SwigType decl, SwigType ncdecl) {
  Doh rn = null;
  Hash n = Getattr(namehash, tname);
  if (n != null) {
    rn = get_object(n, decl);
    if (rn == null && ncdecl != null)
      rn = get_object(n, ncdecl);
    if (rn == null)
      rn = get_object(n, null);
  }
  return rn;
}

/* Lookup for Swig_name_object_get(), where 'ncdecl', if not 0, is a less specific declarator tried after 'decl' and
 * before the name alone. */
private static Doh name_object_get_decls(Hash namehash, Doh prefix, Doh name, SwigType decl, SwigType ncdecl) {
  Doh tname = NewStringEmpty();
  Doh rn = null;

  if (namehash == null)
    return null;

#if SWIG_DEBUG
  Printf(stdout, "Swig_name_object_get:  '%s' '%s', '%s'\n", prefix, name, decl);
#endif

  /* Perform a class-based lookup (if class prefix supplied) */
  if (prefix != null) {
    if (Len(prefix) != 0) {
      Printf(tname, "%s::%s", prefix, name);
      rn = name_object_get(namehash, tname, decl, ncdecl);
      if (rn == null) {
        Doh cls = Swig_scopename_last(prefix);
        if (!Equal(cls, prefix)) {
          Clear(tname);
          Printf(tname, "*::%s::%s", cls, name);
          rn = name_object_get(namehash, tname, decl, ncdecl);
        }
        Delete(cls);
      }
      /* Lookup a name within a templated-based class */
      if (rn == null) {
        Doh t_name = SwigType_istemplate_templateprefix(prefix);
        if (t_name != null) {
          Clear(tname);
          Printf(tname, "%s::%s", t_name, name);
          rn = name_object_get(namehash, tname, decl, ncdecl);
          Delete(t_name);
        }
      }
      /* Lookup a template-based name within a class */
      if (rn == null) {
        Doh t_name = SwigType_istemplate_templateprefix(name);
        if (t_name != null)
          rn = name_object_get_decls(namehash, prefix, t_name, decl, ncdecl);
        Delete(t_name);
      }
    }
    /* A wildcard-based class lookup */
    if (rn == null) {
      Clear(tname);
      Printf(tname, "*::%s", name);
      rn = name_object_get(namehash, tname, decl, ncdecl);
    }
  } else {
    /* Lookup in the global namespace only */
    Clear(tname);
    Printf(tname, "::%s", name);
    rn = name_object_get(namehash, tname, decl, ncdecl);
  }
  /* Catch-all */
  if (rn == null) {
    rn = name_object_get(namehash, name, decl, ncdecl);
  }
  if (rn == null && Swig_scopename_check(name)) {
    Doh nprefix = null;
    Doh nlast = null;
    // REVIEW: Swig_scopename_split fills two out parameters. Ref is used to keep the C order.
    Swig_scopename_split(name, out nprefix, out nlast);
    rn = name_object_get(namehash, nlast, decl, ncdecl);
    Delete(nlast);
    Delete(nprefix);
  }

  Delete(tname);

#if SWIG_DEBUG
  Printf(stdout, "Swig_name_object_get:  found %d\n", rn != null ? 1 : 0);
#endif

  return rn;
}

public static Doh Swig_name_object_get(Hash namehash, Doh prefix, Doh name, SwigType decl) {
  return name_object_get_decls(namehash, prefix, name, decl, null);
}

/* -----------------------------------------------------------------------------
 * Swig_name_constrained_decl()
 *
 * Return declarator 'decl' keyed on requires-clause 'constraint' and the type-constraints on
 * 'templateparms' as well, for a %rename, %ignore or %feature that names a function template
 * with a requires-clause, such as:
 *
 *   %ignore classify(T) requires IsInt<T>;
 *
 * Returns 0 when there is no constraint.
 * ----------------------------------------------------------------------------- */

public static SwigType Swig_name_constrained_decl(SwigType decl, Node constraint, ParmList templateparms) {
  Doh match = Constraint_match_str(constraint, templateparms);
  SwigType constrained = match != null ? NewStringf("%srequires(%s).", decl, match) : null;
  Delete(match);
  return constrained;
}

/* The declarator of function template 'n' keyed on its constraints, or 0 if it has none or is not a template. */
private static SwigType node_constrained_decl(Node n, SwigType decl) {
  if (n == null || decl == null || !Equal(nodeType(n), "template"))
    return null;
  return Swig_name_constrained_decl(decl, Getattr(n, "constraint"), Getattr(n, "templateparms"));
}

/* Swig_name_object_get() for node 'n', whose constraints, if it is a constrained function template, are matched
 * before its declarator alone.  A function with a C99 variable length array parameter is also matched by its
 * declarator with the array sizes as declared, see Swig_vla_declared_decl(). */
private static Doh node_object_get(Hash namehash, Node n, Doh prefix, Doh name, SwigType decl) {
  SwigType constrained = node_constrained_decl(n, decl);
  Doh rn;
  if (constrained != null) {
    rn = name_object_get_decls(namehash, prefix, name, constrained, decl);
  } else {
    SwigType declared = Swig_vla_declared_decl(n, decl);
    rn = name_object_get_decls(namehash, prefix, name, decl, declared);
    Delete(declared);
  }
  Delete(constrained);
  return rn;
}

/* -----------------------------------------------------------------------------
 * Swig_name_object_inherit()
 *
 * Implements name-based inheritance scheme.
 * ----------------------------------------------------------------------------- */

public static void Swig_name_object_inherit(Hash namehash, Doh @base, Doh derived) {
  Iterator ki;
  Hash derh;
  Doh bprefix;
  Doh dprefix;
  string cbprefix;
  int plen;

  if (namehash == null)
    return;

  /* Temporary hash holding all the entries we add while we iterate over
     namehash itself as we can't modify the latter while iterating over it. */
  derh = null;
  bprefix = NewStringf("%s::", @base);
  dprefix = NewStringf("%s::", derived);
  cbprefix = Char(bprefix);
  plen = cbprefix.Length;
  for (ki = First(namehash); ki.key != null; ki = Next(ki)) {
    string k = Char(ki.key);
    if (strncmp(k, cbprefix, plen) == 0) {
      /* Copy, adjusting name, this element to the derived hash. */
      Iterator oi;
      Doh nkey = NewStringf("%s%s", dprefix, k.Substring(plen));
      Hash n = ki.item;
      Hash newh;

      /* Don't overwrite an existing value for the derived class, if any. */
      newh = Getattr(namehash, nkey);
      if (newh == null) {
        if (derh == null)
          derh = NewHash();

        newh = NewHash();
        Setattr(derh, nkey, newh);
        Delete(newh);
      }
      for (oi = First(n); oi.key != null; oi = Next(oi)) {
        if (Getattr(newh, oi.key) == null) {
          Doh ci = Copy(oi.item);
          Setattr(newh, oi.key, ci);
          Delete(ci);
        }
      }
      Delete(nkey);
    }
  }

  /* Merge the contents of derived hash into the main hash. */
  if (derh != null) {
    for (ki = First(derh); ki.key != null; ki = Next(ki)) {
      Setattr(namehash, ki.key, ki.item);
    }
  }

  Delete(bprefix);
  Delete(dprefix);
  Delete(derh);
}

/* -----------------------------------------------------------------------------
 * merge_features()
 *
 * Given a hash, this function merges the features in the hash into the node.
 * ----------------------------------------------------------------------------- */

private static void merge_features(Hash features, Node n) {
  Iterator ki;

  if (features == null)
    return;
  for (ki = First(features); ki.key != null; ki = Next(ki)) {
    Doh ci = Copy(ki.item);
    Setattr(n, ki.key, ci);
    Delete(ci);
  }
}

/* -----------------------------------------------------------------------------
 * Swig_features_get()
 *
 * Attaches any features in the features hash to the node that matches
 * the declaration, decl.
 * ----------------------------------------------------------------------------- */

private static void features_get(Hash features, Doh tname, SwigType decl, SwigType ncdecl, Node node) {
  Node n = Getattr(features, tname);
#if SWIG_DEBUG
  Printf(stdout, "  features_get: %s\n", tname);
#endif
  if (n != null) {
    merge_features(get_object(n, null), node);
    if (ncdecl != null)
      merge_features(get_object(n, ncdecl), node);
    merge_features(get_object(n, decl), node);
  }
}

public static void Swig_features_get(Hash features, Doh prefix, Doh name, SwigType decl, Node node) {
  SwigType plain_decl = null;
  SwigType constrained = null;
  SwigType declared = null;
  Doh rdecl = null;
  Doh rname = null;
  if (features == null)
    return;

  /* very specific hack for template constructors/destructors */
  if (name != null && SwigType_istemplate(name)) {
    Doh nodetype = nodeType(node);
    if (nodetype != null && (Equal(nodetype, "constructor") || Equal(nodetype, "destructor"))) {
      Doh nprefix = null;
      Doh nlast = null;
      Swig_scopename_split(name, out nprefix, out nlast);
      Doh tprefix = SwigType_templateprefix(nlast);
      Delete(nlast);
      if (Len(nprefix) != 0) {
        Append(nprefix, "::");
        Append(nprefix, tprefix);
        Delete(tprefix);
        rname = nprefix;
      } else {
        rname = tprefix;
        Delete(nprefix);
      }
      rdecl = Copy(decl);
      Replaceall(rdecl, name, rname);
      decl = rdecl;
      name = rname;
    }
  }

  /* For a constrained function template, features for its declarator with constraints override those for 'plain_decl' */
  constrained = node_constrained_decl(node, decl);
  if (constrained != null) {
    plain_decl = decl;
    decl = constrained;
  } else {
    /* Features for a function with a C99 variable length array parameter given with the array sizes as declared */
    declared = Swig_vla_declared_decl(node, decl);
    plain_decl = declared;
  }

#if SWIG_DEBUG
  Printf(stdout, "Swig_features_get: '%s' '%s' '%s'\n", prefix, name, decl);
#endif

  /* Global features */
  features_get(features, "", null, null, node);
  if (name != null) {
    Doh tname = NewStringEmpty();
    /* add features for 'root' template */
    Doh dname = SwigType_istemplate_templateprefix(name);
    if (dname != null) {
      features_get(features, dname, decl, plain_decl, node);
    }
    /* Catch-all */
    features_get(features, name, decl, plain_decl, node);
    /* Perform a class-based lookup (if class prefix supplied) */
    if (prefix != null) {
      /* A class-generic feature */
      if (Len(prefix) != 0) {
        Printf(tname, "%s::", prefix);
        features_get(features, tname, decl, plain_decl, node);
      }
      /* A wildcard-based class lookup */
      Clear(tname);
      Printf(tname, "*::%s", name);
      features_get(features, tname, decl, plain_decl, node);
      /* A specific class lookup */
      if (Len(prefix) != 0) {
        /* A template-based class lookup */
        Doh tprefix = SwigType_istemplate_templateprefix(prefix);
        if (tprefix != null) {
          Clear(tname);
          Printf(tname, "%s::%s", tprefix, name);
          features_get(features, tname, decl, plain_decl, node);
        }
        Clear(tname);
        Printf(tname, "%s::%s", prefix, name);
        features_get(features, tname, decl, plain_decl, node);
        Delete(tprefix);
      }
    } else {
      /* Lookup in the global namespace only */
      Clear(tname);
      Printf(tname, "::%s", name);
      features_get(features, tname, decl, plain_decl, node);
    }
    Delete(tname);
    Delete(dname);
  }
  if (name != null && SwigType_istemplate(name)) {
    /* add features for complete template type */
    Doh dname = Swig_symbol_template_deftype(name, null);
    if (!Equal(dname, name)) {
      Swig_features_get(features, prefix, dname, constrained != null ? plain_decl : decl, node);
    }
    Delete(dname);
  }

  if (rname != null)
    Delete(rname);
  if (rdecl != null)
    Delete(rdecl);
  Delete(constrained);
  Delete(declared);
}

/* -----------------------------------------------------------------------------
 * Swig_feature_set()
 *
 * Sets a feature name and value. Also sets optional feature attributes as
 * passed in by featureattribs. Optional feature attributes are given a full name
 * concatenating the feature name plus ':' plus the attribute name.
 * ----------------------------------------------------------------------------- */

public static void Swig_feature_set(Hash features, Doh name, SwigType decl, Doh featurename, Doh value, Hash featureattribs) {
  Hash n;
  Hash fhash;

  n = Getattr(features, name);
  if (n == null) {
    n = NewHash();
    Setattr(features, name, n);
    Delete(n);
  }
  if (decl == null) {
    fhash = Getattr(n, "start");
    if (fhash == null) {
      fhash = NewHash();
      Setattr(n, "start", fhash);
      Delete(fhash);
    }
  } else {
    fhash = Getattr(n, decl);
    if (fhash == null) {
      Doh cdecl_ = Copy(decl);
      fhash = NewHash();
      Setattr(n, cdecl_, fhash);
      Delete(cdecl_);
      Delete(fhash);
    }
  }
  if (value != null) {
    Setattr(fhash, featurename, value);
  } else {
    Delattr(fhash, featurename);
  }

  {
    /* Add in the optional feature attributes */
    Hash attribs = featureattribs;
    while (attribs != null) {
      Doh attribname = Getattr(attribs, "name");
      Doh featureattribname = NewStringf("%s:%s", featurename, attribname);
      if (value != null) {
        Doh attribvalue = Getattr(attribs, "value");
        Setattr(fhash, featureattribname, attribvalue);
      } else {
        Delattr(fhash, featureattribname);
      }
      attribs = nextSibling(attribs);
      Delete(featureattribname);
    }
  }

  if (name != null && SwigType_istemplate(name)) {
    Doh dname = Swig_symbol_template_deftype(name, null);
    if (Strcmp(dname, name) != 0) {
      Swig_feature_set(features, dname, decl, featurename, value, featureattribs);
    }
    Delete(dname);
  }
}

/* -----------------------------------------------------------------------------
 * The rename/namewarn engine
 *
 * Code below was in parser.y for a while
 * ----------------------------------------------------------------------------- */

private static Hash namewarn_hash = null;
private static Hash name_namewarn_hash() {
  if (namewarn_hash == null)
    namewarn_hash = NewHash();
  return namewarn_hash;
}

private static Hash rename_hash = null;
private static Hash name_rename_hash() {
  if (rename_hash == null)
    rename_hash = NewHash();
  return rename_hash;
}

private static List namewarn_list = null;
private static List name_namewarn_list() {
  if (namewarn_list == null)
    namewarn_list = NewList();
  return namewarn_list;
}

private static List rename_list = null;
private static List name_rename_list() {
  if (rename_list == null)
    rename_list = NewList();
  return rename_list;
}

/* -----------------------------------------------------------------------------
 * int need_name_warning(Node *n)
 *
 * Detects if a node needs name warnings
 *
 * ----------------------------------------------------------------------------- */

private static bool need_name_warning(Node n) {
  bool need = true;
  /*
     We don't use name warnings for:
     - class forwards, no symbol is generated at the target language.
     - template declarations, only for real instances using %template(name).
     - typedefs, have no effect at the target language.
     - using declarations and using directives, have no effect at the target language.
   */
  if (checkAttribute(n, "nodeType", "classforward")) {
    need = false;
  } else if (checkAttribute(n, "nodeType", "using")) {
    need = false;
  } else if (checkAttribute(n, "storage", "typedef")) {
    need = false;
  } else if (Getattr(n, "hidden") != null) {
    need = false;
  } else if (Getattr(n, "ignore") != null) {
    need = false;
  } else if (Getattr(n, "templatetype") != null) {
    need = false;
  } else if (GetFlag(n, "parsing_template_declaration")) {
    need = false;
  }
  return need;
}

/* -----------------------------------------------------------------------------
 * int Swig_need_redefined_warn()
 *
 * Detects when a redefined object needs a warning
 *
 * ----------------------------------------------------------------------------- */

private static bool nodes_are_equivalent(Node a, Node b, int a_inclass) {
  /* they must have the same type */
  Doh ta = nodeType(a);
  Doh tb = nodeType(b);
  if (!Equal(ta, tb)) {
    if (!(Equal(ta, "using") && Equal(tb, "cdecl"))) {
      return false;
    }
  }

  if (Equal(ta, "cdecl") || Equal(ta, "constructor")) {
    /* both cdecl or constructor case */
    /* typedef */
    Doh a_storage = Getattr(a, "storage");
    Doh b_storage = Getattr(b, "storage");

    if ((Cmp(a_storage, "typedef") == 0) || (Cmp(b_storage, "typedef") == 0)) {
      if (Cmp(a_storage, b_storage) == 0) {
        Doh a_type = Getattr(a, "type");
        Doh b_type = Getattr(b, "type");
        if (Cmp(a_type, b_type) == 0)
          return true;
      }
      return false;
    }

    /* static functions */
    if (Swig_storage_isstatic(a) || Swig_storage_isstatic(b)) {
      if (Cmp(a_storage, b_storage) != 0)
        return false;
    }

    /* friend methods */

    if (a_inclass == 0 || Strstr(a_storage, "friend") >= 0) {
      /* check declaration */

      Doh a_decl = Getattr(a, "decl");
      Doh b_decl = Getattr(b, "decl");
      if (Cmp(a_decl, b_decl) == 0) {
        /* check return type */
        Doh a_type = Getattr(a, "type");
        Doh b_type = Getattr(b, "type");
        if (Cmp(a_type, b_type) == 0) {
          /* check parameters */
          Parm ap = Getattr(a, "parms");
          Parm bp = Getattr(b, "parms");
          while (ap != null && bp != null) {
            SwigType at = Getattr(ap, "type");
            SwigType bt = Getattr(bp, "type");
            if (Cmp(at, bt) != 0)
              return false;
            ap = nextSibling(ap);
            bp = nextSibling(bp);
          }
          if (ap != null || bp != null) {
            return false;
          } else {
            Node a_template = Getattr(a, "template");
            Node b_template = Getattr(b, "template");
            /* Not equivalent if one is a template instantiation (via %template) and the other is a non-templated function */
            if ((a_template != null && b_template == null) || (a_template == null && b_template != null))
              return false;
          }
          return true;
        }
      }
    }
  } else if (Equal(ta, "using")) {
    /* using and cdecl case */
    Doh b_storage = Getattr(b, "storage");
    if (Equal(b_storage, "typedef")) {
      Doh a_name = Getattr(a, "name");
      Doh b_name = Getattr(b, "name");
      if (Equal(a_name, b_name))
        return true;
    }
  } else {
    /* both %constant case */
    Doh a_storage = Getattr(a, "storage");
    Doh b_storage = Getattr(b, "storage");
    if ((Cmp(a_storage, "%constant") == 0) || (Cmp(b_storage, "%constant") == 0)) {
      if (Cmp(a_storage, b_storage) == 0) {
        Doh a_type = Getattr(a, "type");
        Doh b_type = Getattr(b, "type");
        if ((Cmp(a_type, b_type) == 0) && (Cmp(Getattr(a, "value"), Getattr(b, "value")) == 0))
          return true;
      }
      return false;
    }
    if (Equal(ta, "template") && Equal(tb, "template")) {
      if (Strstr(a_storage, "friend") >= 0 || Strstr(b_storage, "friend") >= 0)
        return true;
    }
  }
  return false;
}


/* -----------------------------------------------------------------------------
 * int Swig_need_redefined_warn()
 * ----------------------------------------------------------------------------- */

// REVIEW: nodes_are_equivalent is in part 1. Its C# return type is not known here. Check it.
public static bool Swig_need_redefined_warn(Node a, Node b, int InClass) {
  String a_name = Getattr(a, "name");
  String b_name = Getattr(b, "name");
  String a_symname = Getattr(a, "sym:name");
  String b_symname = Getattr(b, "sym:name");
  /* always send a warning if a 'rename' is involved */
  if ((a_symname != null && !Equal(a_symname, a_name)) || (b_symname != null && !Equal(b_symname, b_name))) {
    if (!Equal(a_name, b_name)) {
      return true;
    }
  }

  return !nodes_are_equivalent(a, b, InClass);
}

/* -----------------------------------------------------------------------------
 * int Swig_need_protected(Node* n)
 *
 * Detects when we need to fully register the protected member.
 * This is basically any protected members when the allprotected mode is set.
 * Otherwise we take just the protected virtual methods and non-static methods
 * (potentially virtual methods) as well as constructors/destructors.
 * Also any "using" statements in a class may potentially be virtual.
 * ----------------------------------------------------------------------------- */

// REVIEW: nodeType, checkAttribute, Swig_director_mode, Swig_director_protected_mode, Swig_all_protected_mode and SwigType_isfunction are not in src/Swig/DOH. Check their owner classes and signatures.
public static bool Swig_need_protected(Node n) {
  String nodetype = nodeType(n);
  if (checkAttribute(n, "access", "protected")) {
    if ((Equal(nodetype, "cdecl"))) {
      if (Swig_director_mode() && Swig_director_protected_mode() && Swig_all_protected_mode()) {
        return true;
      }
      if (SwigType_isfunction(Getattr(n, "decl"))) {
        String storage = Getattr(n, "storage");
        /* The function is declared virtual, or it has no storage. This eliminates typedef, static etc. */
        return storage == null || Equal(storage, "virtual");
      }
    } else if (Equal(nodetype, "constructor") || Equal(nodetype, "destructor")) {
      return true;
    } else if (Equal(nodetype, "using") && Getattr(n, "namespace") == null) {
      return true;
    }
  }
  return false;
}

/* -----------------------------------------------------------------------------
 * void name_nameobj_add()
 *
 * Add nameobj (rename/namewarn)
 *
 * ----------------------------------------------------------------------------- */

static List make_attrlist(string ckey) {
  List list = NewList();
  int cattr = ckey.IndexOf('$');
  if (cattr >= 0) {
    String nattr;
    int rattr = ckey.IndexOf('$', ++cattr);
    while (rattr >= 0) {
      nattr = NewStringWithSize(ckey.Substring(cattr, rattr - cattr), rattr - cattr);
      Append(list, nattr);
      Delete(nattr);
      cattr = rattr + 1;
      rattr = ckey.IndexOf('$', cattr);
    }
    nattr = NewString(ckey.Substring(cattr));
    Append(list, nattr);
    Delete(nattr);
  } else {
    Append(list, "nodeType");
  }
  return list;
}

// REVIEW: removeNode and nextSibling are not in src/Swig/DOH. Check their owner classes. The C keys array ends with a 0 sentinel. The C# array has no sentinel, so the loop uses foreach.
static void name_object_attach_keys(string[] keys, Hash nameobj) {
  Node kw = nextSibling(nameobj);
  List matchlist = null;
  while (kw != null) {
    Node next = nextSibling(kw);
    String kname = Getattr(kw, "name");
    string ckey = kname != null ? Char(kname) : null;
    if (ckey != null) {
      bool isnotmatch = false;
      bool isregexmatch = false;
      if (ckey.StartsWith("match", StringComparison.Ordinal) || (isnotmatch = ckey.StartsWith("notmatch", StringComparison.Ordinal)) || (isregexmatch = ckey.StartsWith("regexmatch", StringComparison.Ordinal)) ||
          (isnotmatch = isregexmatch = ckey.StartsWith("notregexmatch", StringComparison.Ordinal))) {
        Hash mi = NewHash();
        List attrlist = make_attrlist(ckey);
        if (matchlist == null)
          matchlist = NewList();
        Setattr(mi, "value", Getattr(kw, "value"));
        Setattr(mi, "attrlist", attrlist);
        if (isnotmatch)
          SetFlag(mi, "notmatch");
        if (isregexmatch)
          SetFlag(mi, "regexmatch");
        Delete(attrlist);
        Append(matchlist, mi);
        Delete(mi);
        removeNode(kw);
      } else {
        foreach (string rkey in keys) {
          if (ckey == rkey) {
            Setattr(nameobj, rkey, Getattr(kw, "value"));
            removeNode(kw);
          }
        }
      }
    }
    kw = next;
  }
  if (matchlist != null) {
    Setattr(nameobj, "matchlist", matchlist);
    Delete(matchlist);
  }
}

// REVIEW: Swig_name_object_set is not in src/Swig/DOH. Check its owner class and signature.
static void name_nameobj_add(Hash name_hash, List name_list, String prefix, String name, SwigType decl, Hash nameobj) {
  String nname = null;
  if (name != null && Len(name) != 0) {
    String target_fmt = Getattr(nameobj, "targetfmt");
    nname = prefix != null ? NewStringf("%s::%s", prefix, name) : NewString(name);
    if (target_fmt != null) {
      String tmp = NewStringf(target_fmt, nname);
      Delete(nname);
      nname = tmp;
    }
  }

  if (nname == null || Len(nname) == 0 || Getattr(nameobj, "fullname") != null || /* any of these options trigger a 'list' nameobj */
      Getattr(nameobj, "sourcefmt") != null || Getattr(nameobj, "matchlist") != null || Getattr(nameobj, "regextarget") != null) {
    if (decl != null)
      Setattr(nameobj, "decl", decl);
    if (nname != null && Len(nname) != 0)
      Setattr(nameobj, "targetname", nname);
    /* put the new nameobj at the beginning of the list, such that the
       last inserted rule take precedence */
    Insert(name_list, 0, nameobj);
  } else {
    /* here we add an old 'hash' nameobj, simple and fast */
    Swig_name_object_set(name_hash, nname, decl, nameobj);
  }
  Delete(nname);
}

/* -----------------------------------------------------------------------------
 * int name_match_nameobj()
 *
 * Apply and check the nameobj's math list to the node
 *
 * ----------------------------------------------------------------------------- */

static DOH get_lattr(Node n, List lattr) {
  DOH res = null;
  int ilen = Len(lattr);
  int i;
  for (i = 0; n != null && (i < ilen); ++i) {
    String nattr = Getitem(lattr, i);
    res = Getattr(n, nattr);
#if SWIG_DEBUG
    if (res == null) {
      Printf(stdout, "missing %s %s %s\n", nattr, Getattr(n, "name"), Getattr(n, "member"));
    } else {
      Printf(stdout, "lattr %d %s %s\n", i, nattr, DohIsString(res) ? res : Getattr(res, "name"));
    }
#endif
    n = res;
  }
  return res;
}

static bool name_regexmatch_value(Node n, String pattern, String s) {
  try {
    return System.Text.RegularExpressions.Regex.IsMatch(Char(s), Char(pattern));
  } catch (System.Text.RegularExpressions.RegexParseException e) {
    Swig_error("SWIG", Getline(n), "Invalid regex \"%s\": compilation failed at %d: %s\n", Char(pattern), e.Offset, e.Message);
    Exit(EXIT_FAILURE);
    return false;
  }
}

static bool name_match_value(String mvalue, String value) {
#if SWIG_USE_SIMPLE_MATCHOR
  bool match = false;
  string cvalue = Char(value);
  string cmvalue = Char(mvalue);
  // REVIEW: C moves the char pointer past each '|'. The C# port uses Substring on the copy. The value is the same.
  int sep = cmvalue.IndexOf('|');
  while (sep >= 0 && !match) {
    match = string.CompareOrdinal(cvalue, 0, cmvalue, 0, sep) == 0;
#if SWIG_DEBUG
    Printf(stdout, "match_value: %s %s %d\n", cvalue, cmvalue, match);
#endif
    cmvalue = cmvalue.Substring(sep + 1);
    sep = cmvalue.IndexOf('|');
  }
  if (!match) {
    match = string.CompareOrdinal(cvalue, cmvalue) == 0;
#if SWIG_DEBUG
    Printf(stdout, "match_value: %s %s %d\n", cvalue, cmvalue, match);
#endif
  }
  return match;
#else
  return Equal(mvalue, value);
#endif
}

static bool name_match_nameobj(Hash rn, Node n) {
  bool match = true;
  List matchlist = Getattr(rn, "matchlist");
#if SWIG_DEBUG
  Printf(stdout, "name_match_nameobj: %s\n", Getattr(n, "name"));
#endif
  if (matchlist != null) {
    int ilen = Len(matchlist);
    int i;
    for (i = 0; match && (i < ilen); ++i) {
      Node mi = Getitem(matchlist, i);
      List lattr = Getattr(mi, "attrlist");
      String nval = get_lattr(n, lattr);
      bool notmatch = GetFlag(mi, "notmatch");
      bool regexmatch = GetFlag(mi, "regexmatch");
      match = false;
      if (nval != null) {
        String kwval = Getattr(mi, "value");
        match = regexmatch ? name_regexmatch_value(n, kwval, nval) : name_match_value(kwval, nval);
#if SWIG_DEBUG
        Printf(stdout, "val %s %s %d %d \n", nval, kwval, match, ilen);
#endif
      }
      if (notmatch)
        match = !match;
    }
  }
#if SWIG_DEBUG
  Printf(stdout, "name_match_nameobj: %d\n", match);
#endif
  return match;
}

/* -----------------------------------------------------------------------------
 * Hash *name_nameobj_lget()
 *
 * Get a nameobj (rename/namewarn) from the list of filters
 *
 * ----------------------------------------------------------------------------- */

// REVIEW: need_name_warning, node_constrained_decl and node_object_get are not in src/Swig/DOH. Check their owner classes and signatures.
static Hash name_nameobj_lget(List namelist, Node n, String prefix, String name, String decl) {
  Hash res = null;
  if (namelist != null) {
    int len = Len(namelist);
    int i;
    bool match = false;
    SwigType constrained = node_constrained_decl(n, decl);
    for (i = 0; !match && (i < len); i++) {
      Hash rn = Getitem(namelist, i);
      String rdecl = Getattr(rn, "decl");
      if (rdecl != null && (decl == null || !(Equal(rdecl, decl) || (constrained != null && Equal(rdecl, constrained))))) {
        continue;
      } else if (name_match_nameobj(rn, n)) {
        String tname = Getattr(rn, "targetname");
        if (tname != null) {
          String sfmt = Getattr(rn, "sourcefmt");
          String sname = null;
          bool fullname = GetFlag(rn, "fullname");
          bool regextarget = GetFlag(rn, "regextarget");
          if (sfmt != null) {
            if (fullname && prefix != null) {
              String pname = NewStringf("%s::%s", prefix, name);
              sname = NewStringf(sfmt, pname);
              Delete(pname);
            } else {
              sname = NewStringf(sfmt, name);
            }
          } else {
            if (fullname && prefix != null) {
              sname = NewStringf("%s::%s", prefix, name);
            } else {
              sname = name;
              DohIncref(name);
            }
          }
          match = regextarget ? name_regexmatch_value(n, tname, sname) : name_match_value(tname, sname);
          Delete(sname);
        } else {
          /* Applying the renaming rule may fail if it contains a %(regex)s expression that doesn't match the given name. */
          String sname = NewStringf(Getattr(rn, "name"), name);
          if (sname != null) {
            if (Len(sname) != 0)
              match = true;
            Delete(sname);
          }
        }
      }
      if (match) {
        res = rn;
        break;
      }
    }
    Delete(constrained);
  }
  return res;
}

/* -----------------------------------------------------------------------------
 * Swig_name_namewarn_add
 *
 * Add a namewarn objects
 *
 * ----------------------------------------------------------------------------- */

public static void Swig_name_namewarn_add(String prefix, String name, SwigType decl, Hash namewrn) {
  // REVIEW: the C key array ends with a 0 sentinel. The C# array has no sentinel.
  string[] namewrn_keys = { "rename", "error", "fullname", "sourcefmt", "targetfmt" };
  name_object_attach_keys(namewrn_keys, namewrn);
  name_nameobj_add(name_namewarn_hash(), name_namewarn_list(), prefix, name, decl, namewrn);
}

/* -----------------------------------------------------------------------------
 * Hash *name_namewarn_get()
 *
 * Return the namewarn object, if there is one.
 *
 * ----------------------------------------------------------------------------- */

// REVIEW: namewarn_hash, namewarn_list, cparse_file, cparse_line, Swig_error and name_namewarn_hash/list are not in src/Swig/DOH. Check their owner classes.
static Hash name_namewarn_get(Node n, String prefix, String name, SwigType decl) {
  if (namewarn_hash == null && namewarn_list == null)
    return null;
  if (n != null) {
    /* Return in the obvious cases */
    if (name == null || !need_name_warning(n)) {
      return null;
    } else {
      String access = Getattr(n, "access");
      bool is_public = access == null || Equal(access, "public");
      if (!is_public && !Swig_need_protected(n)) {
        return null;
      }
    }
  }
  if (name != null) {
    /* Check to see if the name is in the hash */
    Hash wrn = node_object_get(name_namewarn_hash(), n, prefix, name, decl);
    if (wrn != null && !name_match_nameobj(wrn, n))
      wrn = null;
    if (wrn == null) {
      wrn = name_nameobj_lget(name_namewarn_list(), n, prefix, name, decl);
    }
    if (wrn != null && Getattr(wrn, "error") != null) {
      if (n != null) {
        Swig_error(Getfile(n), Getline(n), "%s\n", Getattr(wrn, "name"));
      } else {
        Swig_error(cparse_file, cparse_line, "%s\n", Getattr(wrn, "name"));
      }
    }
    return wrn;
  } else {
    return null;
  }
}

/* -----------------------------------------------------------------------------
 * String *Swig_name_warning()
 *
 * Return the name warning, if there is one.
 *
 * ----------------------------------------------------------------------------- */

public static String Swig_name_warning(Node n, String prefix, String name, SwigType decl) {
  Hash wrn = name_namewarn_get(n, prefix, name, decl);
  return (name != null && wrn != null) ? Getattr(wrn, "name") : null;
}

/* -----------------------------------------------------------------------------
 * Swig_name_rename_add()
 *
 * Manage the rename objects
 *
 * ----------------------------------------------------------------------------- */

static void single_rename_add(String prefix, String name, SwigType decl, Hash newname) {
  name_nameobj_add(name_rename_hash(), name_rename_list(), prefix, name, decl, newname);
}

/* Add a new rename. Works much like new_feature including default argument handling. */
// REVIEW: ParmList_has_defaultargs, ParmList_len, CopyParmListMax and SwigType_replace_function_parms are not in src/Swig/DOH. Check their owner classes and signatures.
public static void Swig_name_rename_add(String prefix, String name, SwigType decl, Hash newname, ParmList declaratorparms) {

  ParmList declparms = declaratorparms;

  // REVIEW: the C key array ends with a 0 sentinel. The C# array has no sentinel.
  string[] rename_keys = { "fullname", "sourcefmt", "targetfmt", "continue", "regextarget" };
  name_object_attach_keys(rename_keys, newname);

  /* Add the name */
  single_rename_add(prefix, name, decl, newname);

  /* Add extra names if there are default parameters in the parameter list */
  if (decl != null) {
    while (declparms != null) {
      if (ParmList_has_defaultargs(declparms)) {

        /* Create a parameter list for the new rename by copying all
           but the last (defaulted) parameter */
        ParmList newparms = CopyParmListMax(declparms, ParmList_len(declparms) - 1);

        /* Create new declaration - with the last parameter removed */
        SwigType newdecl = SwigType_replace_function_parms(Copy(decl), newparms);

        single_rename_add(prefix, name, newdecl, newname);
        declparms = newparms;
        Delete(newdecl);
      } else {
        declparms = null;
      }
    }
  }
}

/* Create a name for the given node applying rename/namewarn if needed */
// REVIEW: the flag fullname is a bool in C# because its callers pass GetFlag. The C int is not kept. SwigType_istemplate_templateprefix is not in src/Swig/DOH.
static String apply_rename(Node n, String newname, bool fullname, String prefix, String name) {
  String result = null;
  if (newname != null && Len(newname) != 0) {
    if (Strcmp(newname, "$ignore") == 0) {
      /* $ignore doesn't apply to parameters and while it's rare to explicitly write %ignore directives for them they could be caught by a wildcard ignore using
         regex match, just ignore the attempt to ignore them in this case */
      if (!Equal(nodeType(n), "parm"))
        result = Copy(newname);
    } else {
      string cnewname = Char(newname);
      if (cnewname != null) {
        bool destructor = name != null && At(name, 0) == '~';
        String fmt = newname;
        /* use name as a fmt, but avoid C++ "%" and "%=" operators */
        if (Len(newname) > 1 && cnewname.IndexOf('%') >= 0 && !(cnewname == "%=")) {
          /* Strip template parameters incase a template is used with %s, such as: %rename("myprefix_%s") func<int>;
             Not when parsing a template declaration though, as a class template's parameters are all that distinguish
             its partial specializations, which would otherwise collide under a wildcard rename. */
          String template_name = GetFlag(n, "parsing_template_declaration") ? null : SwigType_istemplate_templateprefix(name);
          String name_simple = template_name != null ? template_name : name;
          if (fullname && prefix != null) {
            result = NewStringf(fmt, prefix, name_simple);
          } else {
            result = NewStringf(fmt, name_simple);
          }
          Delete(template_name);
        } else {
          result = Copy(newname);
        }
        if (destructor && result != null && At(result, 0) != '~') {
          Insert(result, 0, "~");
        }
      }
    }
  }

  return result;
}

/* -----------------------------------------------------------------------------
 * String *Swig_name_make()
 *
 * Make a name after applying all the rename/namewarn objects
 *
 * ----------------------------------------------------------------------------- */

// REVIEW: SwigType_istemplate, Swig_scopename_split, SwigType_templateprefix, Replaceall, node_object_get, Getmeta, Setmeta, Swig_warning, SWIG_WARN_NODE_BEGIN and SWIG_WARN_NODE_END are not in src/Swig/DOH. Check their owner classes and signatures. The macros have no C# form.
public static String Swig_name_make(Node n, String prefix, String cname, SwigType decl, String oldname) {
  String nname = null;
  String result = null;
  String name = NewString(cname);
  Hash wrn = null;
  String rdecl = null;
  String rname = null;

  /* very specific hack for template constructors/destructors */
#if SWIG_DEBUG
  Printf(stdout, "Swig_name_make: looking for '%s' '%s' '%s' '%s'\n", prefix, name, decl, oldname);
#endif

  if (name != null && n != null && SwigType_istemplate(name)) {
    String nodetype = nodeType(n);
    if (nodetype != null && (Equal(nodetype, "constructor") || Equal(nodetype, "destructor"))) {
      String nprefix = null;
      String nlast = null;
      String tprefix;
      Swig_scopename_split(name, out nprefix, out nlast);
      tprefix = SwigType_templateprefix(nlast);
      Delete(nlast);
      if (Len(nprefix) != 0) {
        Append(nprefix, "::");
        Append(nprefix, tprefix);
        Delete(tprefix);
        rname = nprefix;
      } else {
        rname = tprefix;
        Delete(nprefix);
      }
      rdecl = Copy(decl);
      Replaceall(rdecl, name, rname);
#if SWIG_DEBUG
      Printf(stdout, "SWIG_name_make: use new name %s %s : %s %s\n", name, decl, rname, rdecl);
#endif
      decl = rdecl;
      Delete(name);
      name = rname;
    }
  }

  if (rename_hash != null || rename_list != null || namewarn_hash != null || namewarn_list != null) {
    Hash rn = node_object_get(name_rename_hash(), n, prefix, name, decl);
    if (rn == null || !name_match_nameobj(rn, n)) {
      rn = name_nameobj_lget(name_rename_list(), n, prefix, name, decl);
      if (rn != null) {
        String sfmt = Getattr(rn, "sourcefmt");
        bool fullname = GetFlag(rn, "fullname");
        if (fullname && prefix != null) {
          String sname = NewStringf("%s::%s", prefix, name);
          Delete(name);
          name = sname;
          prefix = null;
        }
        if (sfmt != null) {
          String sname = NewStringf(sfmt, name);
          Delete(name);
          name = sname;
        }
      }
    }
    if (rn != null) {
      String newname = Getattr(rn, "name");
      bool fullname = GetFlag(rn, "fullname");
      result = apply_rename(n, newname, fullname, prefix, name);
    }
    if (result != null && !Equal(result, name)) {
      /* operators in C++ allow aliases, we look for them */
      string cresult = Char(result);
      if (cresult != null && cresult.StartsWith("operator ", StringComparison.Ordinal)) {
        String nresult = Swig_name_make(n, prefix, result, decl, oldname);
        if (!Equal(nresult, result)) {
          Delete(result);
          result = nresult;
        } else {
          Delete(nresult);
        }
      }
    }
    nname = result != null ? result : name;
    wrn = name_namewarn_get(n, prefix, nname, decl);
    if (wrn != null) {
      String rename = Getattr(wrn, "rename");
      if (rename != null) {
        String msg = Getattr(wrn, "name");
        bool fullname = GetFlag(wrn, "fullname");
        String replaced = result;
        result = apply_rename(n, rename, fullname, prefix, name);
        if ((msg != null) && (Len(msg) != 0)) {
          if (Getmeta(nname, "already_warned") == null) {
            String suffix = null;
            if (Strcmp(result, "$ignore") == 0) {
              suffix = NewStringf(": ignoring '%s'\n", name);
            } else if (Strcmp(result, name) != 0) {
              suffix = NewStringf(", renaming to '%s'\n", result);
            } else {
              /* No rename was performed */
              suffix = NewString("\n");
            }
            if (n != null) {
              /* Parameter renaming is not fully implemented. Mainly because there is no C/C++ syntax to
               * for %rename to fully qualify a function's parameter name from outside the function. Hence it
               * is not possible to implemented targeted warning suppression on one parameter in one function. */
              bool suppress_parameter_rename_warning = Equal(nodeType(n), "parm");
              if (!suppress_parameter_rename_warning) {
                SWIG_WARN_NODE_BEGIN(n);
                Swig_warning(0, Getfile(n), Getline(n), "%s%s", msg, suffix);
                SWIG_WARN_NODE_END(n);
              }
            } else {
              Swig_warning(0, Getfile(name), Getline(name), "%s%s", msg, suffix);
            }
            Setmeta(nname, "already_warned", "1");
            Delete(suffix);
          }
        }
        Delete(replaced);
      }
    }
  }
  if (result == null || Len(result) == 0) {
    if (result != null)
      Delete(result);
    if (oldname != null) {
      result = NewString(oldname);
    } else {
      result = NewString(cname);
    }
  }
  Delete(name);

#if SWIG_DEBUG
  Printf(stdout, "Swig_name_make: result  '%s' '%s'\n", cname, result);
#endif

  return result;
}

/* -----------------------------------------------------------------------------
 * void Swig_name_inherit()
 *
 * Inherit namewarn, rename, and feature objects
 *
 * ----------------------------------------------------------------------------- */

// REVIEW: Swig_cparse_features is not in src/Swig/DOH. Check its owner class and signature. The parameter base is a C# keyword, so it is written @base.
public static void Swig_name_inherit(String @base, String derived) {
  /*  Printf(stdout,"base = '%s', derived = '%s'\n", base, derived); */
  Swig_name_object_inherit(name_rename_hash(), @base, derived);
  Swig_name_object_inherit(name_namewarn_hash(), @base, derived);
  Swig_name_object_inherit(Swig_cparse_features(), @base, derived);
}

/* -----------------------------------------------------------------------------
 * Swig_inherit_base_symbols()
 * ----------------------------------------------------------------------------- */

// REVIEW: Swig_symbol_inherit, Setfile on a Symtab, and the DohIterator member item are not in src/Swig/DOH. Check their owner classes and signatures.
public static void Swig_inherit_base_symbols(List bases) {
  if (bases != null) {
    Iterator s;
    for (s = First(bases); s.item != null; s = Next(s)) {
      Symtab st = Getattr(s.item, "symtab");
      if (st != null) {
        Setfile(st, Getfile(s.item));
        Setline(st, Getline(s.item));
        Swig_symbol_inherit(st);
      }
    }
    Delete(bases);
  }
}

/* -----------------------------------------------------------------------------
 * Swig_make_inherit_list()
 * ----------------------------------------------------------------------------- */

// REVIEW: Swig_symbol_clookup_resolve_typedef, Swig_symbol_qualified and nodeType are not in src/Swig/DOH. Check their owner classes and signatures. The C literal 0 for a Node is written null.
public static List Swig_make_inherit_list(String clsname, List names, String Namespaceprefix) {
  int i, ilen;
  String derived;
  List bases = NewList();

  if (Namespaceprefix != null)
    derived = NewStringf("%s::%s", Namespaceprefix, clsname);
  else
    derived = NewString(clsname);

  ilen = Len(names);
  for (i = 0; i < ilen; i++) {
    String @base;
    String n = Getitem(names, i);
    /* Try to figure out where this symbol is, resolving any typedefs to the base class/template */
    Node s = Swig_symbol_clookup_resolve_typedef(n, null);
    if (s != null && ((Strcmp(nodeType(s), "class") == 0) || (Strcmp(nodeType(s), "template") == 0))) {
      String q = Swig_symbol_qualified(s);
      Append(bases, s);
      if (q != null) {
        @base = NewStringf("%s::%s", q, Getattr(s, "name"));
        Delete(q);
      } else {
        @base = NewString(Getattr(s, "name"));
      }
    } else {
      @base = NewString(n);
    }
    if (@base != null) {
      Swig_name_inherit(@base, derived);
      Delete(@base);
    }
  }
  return bases;
}

/* -----------------------------------------------------------------------------
 * Swig_name_str()
 *
 * Return a stringified version of a C/C++ symbol from a node.
 * The node passed in is expected to be a function, constructor, destructor or
 * variable. Some example return values:
 *   "MyNameSpace::MyTemplate< MyNameSpace::ABC >::~MyTemplate"
 *   "MyNameSpace::ABC::ABC"
 *   "MyNameSpace::ABC::constmethod"
 *   "MyNameSpace::ABC::variablename"
 *
 * ----------------------------------------------------------------------------- */

// REVIEW: Swig_scopename_last, SwigType_namestr, SwigType_str and SwigType_istemplate are not in src/Swig/DOH. Check their owner classes and signatures.
public static String Swig_name_str(Node n) {
  String qname;
  String qualifier = Swig_symbol_qualified(n);
  String name = Swig_scopename_last(Getattr(n, "name"));
  if (qualifier != null)
    qualifier = SwigType_namestr(qualifier);

  /* Very specific hack for template constructors/destructors */
  if (SwigType_istemplate(name)) {
    String nodetype = nodeType(n);
    if (nodetype != null && (Equal(nodetype, "constructor") || Equal(nodetype, "destructor"))) {
      String nprefix = null;
      String nlast = null;
      String tprefix;
      Swig_scopename_split(name, out nprefix, out nlast);
      tprefix = SwigType_templateprefix(nlast);
      Delete(nlast);
      Delete(nprefix);
      Delete(name);
      name = tprefix;
    }
  }

  qname = NewString("");
  if (qualifier != null && Len(qualifier) > 0)
    Printf(qname, "%s::", qualifier);
  Printf(qname, "%s", SwigType_str(name, null));

  Delete(name);
  Delete(qualifier);

  return qname;
}

/* Append the exception specification of the function n, if it has one, to declarator, as in ' noexcept', ' noexcept(false)' or ' throw(int)'. */
// REVIEW: ParmList_str is not in src/Swig/DOH. Check its owner class and signature.
static void append_exception_specification(String declarator, Node n) {
  String nexcept = Getattr(n, "noexcept");
  ParmList throws = Getattr(n, "throws");
  if (nexcept != null) {
    if (Equal(nexcept, "true")) {
      Append(declarator, " noexcept");
    } else {
      String expression = SwigType_namestr(nexcept);
      Printf(declarator, " noexcept(%s)", expression);
      Delete(expression);
    }
  } else if (throws != null || Getattr(n, "throw") != null) {
    String throws_str = ParmList_str(throws);
    Printf(declarator, " throw(%s)", throws_str);
    Delete(throws_str);
  }
}

/* -----------------------------------------------------------------------------
 * Swig_name_decl()
 *
 * Return a stringified version of a C/C++ declaration without the return type.
 * The node passed in is usually a function, constructor, destructor.
 * Other nodes result in a simple fully qualified string of the symbol.
 * Some example return values:
 *   "MyNameSpace::MyTemplate< MyNameSpace::ABC >::~MyTemplate()"
 *   "MyNameSpace::ABC::ABC(int,double)"
 *   "MyNameSpace::ABC::constmethod(int) const"
 *   "MyNameSpace::ABC::refqualifiermethod(int) const &"
 *   "MyNameSpace::ABC::noexceptmethod(int) const noexcept"
 *   "MyNameSpace::ABC::funcptrmethod(int)"
 *   "MyNameSpace::ABC::variablename"
 *   "MyNameSpace::ABC::MyClass"
 * ----------------------------------------------------------------------------- */

// REVIEW: SwigType_isfunction, SwigType_pop_function_qualifiers, ParmList_errorstr, Printv NIL and SwigType_str are not in src/Swig/DOH. Check their owner classes and signatures.
public static String Swig_name_decl(Node n) {
  String qname;
  String decl;
  String nodetype = nodeType(n);

  qname = Swig_name_str(n);
  decl = NewStringf("%s", qname);

  if (nodetype != null && (Equal(nodetype, "constructor") || Equal(nodetype, "destructor") || Equal(nodetype, "cdecl"))) {
    String d = Getattr(n, "decl");
    if (SwigType_isfunction(d)) {
      SwigType decl_temp = Copy(d);
      SwigType qualifiers = SwigType_pop_function_qualifiers(decl_temp);
      Printv(decl, "(", ParmList_errorstr(Getattr(n, "parms")), ")", NIL);
      if (qualifiers != null) {
        String qualifiers_string = SwigType_str(qualifiers, null);
        Printv(decl, " ", qualifiers_string, NIL);
        Delete(qualifiers_string);
      }
      append_exception_specification(decl, n);
      Delete(decl_temp);
    }
  }

  Delete(qname);

  return decl;
}

/* A copy of type, the type of n, for Swig_name_fulldecl(), with an unnamed enum as just 'enum'.  An unnamed enum is otherwise
 * 'enum ' in the type of its enumerators and has the name made up for it, such as 'enum $unnamed1$', in the type of its variables. */
// REVIEW: SwigType_base and SwigType_prefix are not in src/Swig/DOH. Check their owner classes and signatures.
static SwigType fulldecl_type(Node n, SwigType type) {
  String unnamed = Getattr(n, "unnamed");
  String unnamed_enum = NewStringf("enum %s", unnamed != null ? unnamed : "");
  SwigType @base = SwigType_base(type);
  SwigType result;
  if (Equal(@base, unnamed_enum)) {
    result = SwigType_prefix(type);
    Append(result, "enum");
  } else {
    result = Copy(type);
  }
  Delete(@base);
  Delete(unnamed_enum);
  return result;
}

/* -----------------------------------------------------------------------------
 * Swig_name_fulldecl()
 *
 * Return a stringified version of a C/C++ declaration including the return type.
 * The node passed in is expected to be a function, constructor, destructor or variable.
 * The return type is put around the declaration from Swig_name_decl() as in C/C++ code, so that the declaration goes
 * inside a function pointer return type. A constructor, destructor or conversion operator has no return type in its
 * declaration. A variable gives the declaration of the variable for both its get and set wrappers, which replace the
 * type of the node with their own return type and keep the type of the variable in "wrap:vartype".
 * Some example return values:
 *   "MyNameSpace::MyTemplate< MyNameSpace::ABC >::~MyTemplate()"
 *   "MyNameSpace::ABC::ABC(int,double)"
 *   "MyNameSpace::ABC::operator int() const"
 *   "int *MyNameSpace::ABC::constmethod(int) const"
 *   "int (*MyNameSpace::ABC::funcptrmethod(int))(int,int)"
 *   "int (*MyNameSpace::ABC::noexceptfuncptrmethod(int) noexcept)(int,int)"
 *   "int (*MyNameSpace::ABC::funcptrvariable)(int)"
 *   "enum MyNameSpace::ABC::unnamedenumvariable"
 *
 * ----------------------------------------------------------------------------- */

public static String Swig_name_fulldecl(Node n) {
  String decl = Swig_name_decl(n);
  String vartype = Getattr(n, "wrap:vartype");
  String type = vartype != null ? vartype : Getattr(n, "type");
  String nodetype = nodeType(n);
  String fulldecl;
  /* add on the return type */
  if ((nodetype != null && (Equal(nodetype, "constructor") || Equal(nodetype, "destructor"))) || GetFlag(n, "conversion_operator")) {
    fulldecl = decl;
  } else {
    SwigType decl_type = fulldecl_type(n, type);
    fulldecl = SwigType_str(decl_type, decl);
    Delete(decl_type);
    Delete(decl);
  }
  return fulldecl;
}

/* -----------------------------------------------------------------------------
 * Swig_name_extern_decl()
 *
 * Return the declaration of the function n that the -addextern option adds, where type is the type of n including the
 * return type, such as 'f(int).p.f(double).int'.  The exception specification of n goes after the parameter list of the
 * declared function, which is inside the parentheses of the declarator of a function returning a pointer to a function.
 * Some example return values:
 *   "int f(int) noexcept(false)"
 *   "int (*f(int) noexcept)(double)"
 *   "int (&f() throw(int))[3]"
 * ----------------------------------------------------------------------------- */

// REVIEW: SwigType_pop_function is not in src/Swig/DOH. Check its owner class and signature.
public static String Swig_name_extern_decl(Node n, SwigType type) {
  SwigType return_type = Copy(type);
  SwigType function = SwigType_pop_function(return_type);
  String declarator = SwigType_str(function, Getattr(n, "name"));
  String declaration;
  append_exception_specification(declarator, n);
  declaration = SwigType_str(return_type, declarator);
  Delete(declarator);
  Delete(function);
  Delete(return_type);
  return declaration;
}

}
