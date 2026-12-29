global using static Swig.typemap_c;

namespace Swig;

// REVIEW: Functions of Swig_*, SwigType_*, ParmList_*, Swig_symbol_*, Getfile, Setfile, Getline, Setline,
// Swig_diagnostic, Swig_vla_* and Swig_cparse_trim_parenthesis are not yet ported. Their names are kept.
// Their C# signatures are assumed. A literal 0 argument of C is written as null for a pointer parameter.

/* -----------------------------------------------------------------------------
 * This file is part of SWIG, which is licensed as a whole under version 3
 * (or any later version) of the GNU General Public License. Some additional
 * terms also apply to certain portions of SWIG. The full details of the SWIG
 * license and copyrights can be found in the LICENSE and COPYRIGHT files
 * included with the SWIG source code as distributed by the SWIG developers
 * and at https://www.swig.org/legal.html.
 *
 * typemap.c
 *
 * A somewhat generalized implementation of SWIG1.1 typemaps.
 * ----------------------------------------------------------------------------- */

public static partial class typemap_c {

/* #include "swig.h", "cparse.h" and <ctype.h> are imported by the project. */

/* #if 0 / #define SWIG_DEBUG / #endif: the block is not active, so SWIG_DEBUG is not defined. */

private static int typemap_search_debug = 0;
private static int typemaps_used_debug = 0;
private static int typemap_register_debug = 0;
private static int in_typemap_search_multi = 0;

/* The prototype of replace_embedded_typemap is not needed in C#. */

/* -----------------------------------------------------------------------------
 * Typemaps are stored in a collection of nested hash tables.  Something like
 * this:
 *
 * [ type ]
 *    +-------- [ name ]
 *    +-------- [ name ]
 *
 * Each hash table [ type ] or [ name ] then contains references to the
 * different typemap methods.    These are referenced by names such as
 * "tmap:in", "tmap:out", "tmap:argout", and so forth.
 *
 * The object corresponding to a specific typemap method has the following attributes:
 *
 *    "type"    -  Typemap type
 *    "pname"   -  Parameter name
 *    "code"    -  Typemap code
 *    "source"  -  Source directive (%apply or %typemap) for the typemap
 *    "locals"  -  Local variables (if any)
 *    "kwargs"  -  Typemap attributes
 *
 * Example for a typemap method named "in":
 *   %typemap(in, warning="987:my warning", noblock=1) int &my_int (int tmp) "$1 = $input;"
 *
 *    "type"    -  r.int
 *    "pname"   -  my_int
 *    "code"    -  $1 = $input;
 *    "source"  -  typemap(in) int &my_int
 *    "locals"  -  int tmp
 *    "kwargs"  -  warning="987:my typemap warning", foo=123
 *
 * ----------------------------------------------------------------------------- */

private static Hash typemaps;

/* -----------------------------------------------------------------------------
 * typemap_identifier_fix()
 *
 * Create a type that can be used as a hash key lookup independent of the various
 * ways a template parameter list can be defined. This is achieved by fully
 * resolving the template parameters.
 *
 * This is a copy and modification of feature_identifier_fix in parser.y.
 * ----------------------------------------------------------------------------- */

private static SwigType typemap_identifier_fix(SwigType s) {
  String tp = SwigType_istemplate_templateprefix(s);
  if (tp != null) {
    String ts, ta, tq, tr;
    ts = SwigType_templatesuffix(s);
    ta = SwigType_templateargs(s);
    tq = Swig_symbol_type_qualify(ta, null);
    tr = SwigType_typedef_resolve_all(ta);
    Append(tp, tr);
    Append(tp, ts);
    Delete(ts);
    Delete(ta);
    Delete(tq);
    Delete(tr);
    return tp;
  } else {
    return NewString(s);
  }
}

private static Hash get_typemap(SwigType type) {
  Hash tm = null;
  SwigType dtype = null;
  SwigType hashtype;

  if (SwigType_istemplate(type)) {
    SwigType rty = typemap_identifier_fix(type);
    String ty = Swig_symbol_template_deftype(rty, null);
    dtype = Swig_symbol_type_qualify(ty, null);
    type = dtype;
    Delete(ty);
    Delete(rty);
  }

  /* remove unary scope operator (::) prefix indicating global scope for looking up in the hashmap */
  hashtype = SwigType_remove_global_scope_prefix(type);
  tm = Getattr(typemaps, hashtype);

  Delete(dtype);
  Delete(hashtype);

  return tm;
}

private static void set_typemap(SwigType type, ref Hash tmhash) {
  SwigType hashtype = null;
  Hash new_tm = null;
  System.Diagnostics.Debug.Assert(tmhash == null);
  if (SwigType_istemplate(type)) {
    SwigType rty = typemap_identifier_fix(type);
    String ty = Swig_symbol_template_deftype(rty, null);
    String tyq = Swig_symbol_type_qualify(ty, null);
    hashtype = SwigType_remove_global_scope_prefix(tyq);
    tmhash = Getattr(typemaps, hashtype);
    Delete(rty);
    Delete(tyq);
    Delete(ty);
  } else {
    hashtype = SwigType_remove_global_scope_prefix(type);
  }

  if (tmhash == null) {
    /* this type has not been seen before even after resolving template parameter types */
    new_tm = NewHash();
    tmhash = new_tm;
  }

  /* note that the unary scope operator (::) prefix indicating global scope has been removed from the type */
  Setattr(typemaps, hashtype, tmhash);

  Delete(hashtype);
  Delete(new_tm);
}

/* -----------------------------------------------------------------------------
 * Swig_typemap_init()
 *
 * Initialize the typemap system
 * ----------------------------------------------------------------------------- */

public static void Swig_typemap_init() {
  typemaps = NewHash();
}

private static Hash typemap_method_name_names = null;

private static String typemap_method_name(Doh tmap_method) {
  String s;
  /* Due to "interesting" object-identity semantics of DOH,
     we have to make sure that we only intern strings without object
     identity into the hash table.

     (typemap_attach_kwargs calls typemap_method_name several times with
     the "same" String *tmap_method (i.e., same object identity) but differing
     string values.)

     Most other callers work around this by using char* rather than
     String *.
     -- mkoeppe, Jun 17, 2003
   */
  string method_without_object_identity = Char(tmap_method);
  if (typemap_method_name_names == null)
    typemap_method_name_names = NewHash();
  s = Getattr(typemap_method_name_names, method_without_object_identity);
  if (s != null)
    return s;
  s = NewStringf("tmap:%s", tmap_method);
  Setattr(typemap_method_name_names, method_without_object_identity, s);
  Delete(s);
  return s;
}

/* -----------------------------------------------------------------------------
 * typemap_register()
 *
 * Internal implementation for Swig_typemap_register()
 * ----------------------------------------------------------------------------- */

private static void typemap_register(Doh tmap_method, ParmList parms, Doh code, ParmList locals, ParmList kwargs,
                                     String source_directive) {
  Hash tm;
  Hash tm1;
  Hash tm2;
  Parm np;
  String tm_method;
  SwigType type;
  String pname;
  if (parms == null)
    return;

  if (typemap_register_debug != 0) {
    Printf(stdout, "Registering - %s\n", tmap_method);
    Swig_print_node(parms);
  }

  tm_method = typemap_method_name(tmap_method);

  /* Register the first type in the parameter list */

  type = Getattr(parms, "type");
  pname = Getattr(parms, "name");

  /* See if this type has been seen before */
  tm = get_typemap(type);
  if (tm == null) {
    set_typemap(type, ref tm);
  }
  if (pname != null) {
    /* See if parameter has been seen before */
    tm1 = Getattr(tm, pname);
    if (tm1 == null) {
      tm1 = NewHash();
      Setattr(tm, pname, tm1);
      Delete(tm1);
    }
    tm = tm1;
  }

  /* Now see if this typemap method has been seen before */
  tm2 = Getattr(tm, tm_method);
  if (tm2 == null) {
    tm2 = NewHash();
    Setattr(tm, tm_method, tm2);
    Delete(tm2);
  }

  /* For a multi-argument typemap, the typemap code and information
     is really only stored in the last argument.  However, to
     make this work, we perform a really neat trick using
     the typemap method name.

     For example, consider this typemap

     %typemap(in) (int foo, int *bar, char *blah[]) {
     ...
     }

     To store it, we look at typemaps for the following:

     typemap method            type-name
     ----------------------------------------------
     "in"                      int foo
     "in-int+foo:"             int *bar
     "in-int+foo:-p.int+bar:   char *blah[]

     Notice how the typemap method name expands to encode information about
     previous arguments.

   */

  np = nextSibling(parms);
  if (np != null) {
    /* Make an entirely new typemap method key */
    String multi_tmap_method = NewStringf("%s-%s+%s:", tmap_method, type, pname);

    /* Now reregister on the remaining arguments */
    typemap_register(multi_tmap_method, np, code, locals, kwargs, source_directive);

    Delete(multi_tmap_method);
  } else {
    ParmList clocals = CopyParmList(locals);
    ParmList ckwargs = CopyParmList(kwargs);

    Setfile(tm2, Getfile(code));
    Setline(tm2, Getline(code));
    Setattr(tm2, "code", code);
    Setattr(tm2, "type", type);
    Setattr(tm2, "source", source_directive);
    if (pname != null) {
      Setattr(tm2, "pname", pname);
    }
    Setattr(tm2, "locals", clocals);
    Setattr(tm2, "kwargs", ckwargs);

    Delete(clocals);
    Delete(ckwargs);
  }
}

/* -----------------------------------------------------------------------------
 * Swig_typemap_register()
 *
 * Add a new, possibly multi-argument, typemap
 * ----------------------------------------------------------------------------- */

public static void Swig_typemap_register(Doh tmap_method, ParmList parms, Doh code, ParmList locals, ParmList kwargs) {
  String parms_str = ParmList_str_multibrackets(parms);
  String source_directive = NewStringf("typemap(%s) %s", tmap_method, parms_str);

  typemap_register(tmap_method, parms, code, locals, kwargs, source_directive);

  Delete(source_directive);
  Delete(parms_str);
}

/* -----------------------------------------------------------------------------
 * typemap_get()
 *
 * Retrieve typemap information.
 * ----------------------------------------------------------------------------- */

private static Hash typemap_get(SwigType type, Doh name) {
  Hash tm, tm1;
  tm = get_typemap(type);
  if (tm == null) {
    return null;
  }
  if ((name != null) && Len(name) > 0) {
    tm1 = Getattr(tm, name);
    return tm1;
  }
  return tm;
}

/* -----------------------------------------------------------------------------
 * Swig_typemap_copy()
 *
 * Copy a typemap
 * ----------------------------------------------------------------------------- */

public static int Swig_typemap_copy(Doh tmap_method, ParmList srcparms, ParmList parms) {
  Hash tm = null;
  String tm_method;
  Parm p;
  String pname;
  SwigType ptype;
  String tm_methods, multi_tmap_method;
  if (ParmList_len(parms) != ParmList_len(srcparms))
    return -1;

  tm_method = typemap_method_name(tmap_method);
  p = srcparms;
  tm_methods = NewString(tm_method);
  while (p != null) {
    ptype = Getattr(p, "type");
    pname = Getattr(p, "name");

    /* Lookup the type */
    tm = typemap_get(ptype, pname);
    if (tm == null)
      break;

    tm = Getattr(tm, tm_methods);
    if (tm == null)
      break;

    /* Got a match.  Look for next typemap */
    multi_tmap_method = NewStringf("%s-%s+%s:", tm_methods, ptype, pname);
    Delete(tm_methods);
    tm_methods = multi_tmap_method;
    p = nextSibling(p);
  }
  Delete(tm_methods);

  if (p == null && tm != null) {
    /* Got some kind of match */
    String parms_str = ParmList_str_multibrackets(parms);
    String srcparms_str = ParmList_str_multibrackets(srcparms);
    String source_directive = NewStringf("typemap(%s) %s = %s", tmap_method, parms_str, srcparms_str);

    typemap_register(tmap_method, parms, Getattr(tm, "code"), Getattr(tm, "locals"), Getattr(tm, "kwargs"), source_directive);

    Delete(source_directive);
    Delete(srcparms_str);
    Delete(parms_str);
    return 0;
  }

  /* Not found */
  return -1;
}

/* -----------------------------------------------------------------------------
 * Swig_typemap_clear()
 *
 * Delete a multi-argument typemap
 * ----------------------------------------------------------------------------- */

public static void Swig_typemap_clear(Doh tmap_method, ParmList parms) {
  SwigType type;
  Doh name;
  Parm p;
  String multi_tmap_method;
  Hash tm = null;

  /* This might not work */
  multi_tmap_method = NewString(tmap_method);
  p = parms;
  while (p != null) {
    type = Getattr(p, "type");
    name = Getattr(p, "name");
    tm = typemap_get(type, name);
    if (tm == null)
      return;
    p = nextSibling(p);
    if (p != null)
      Printf(multi_tmap_method, "-%s+%s:", type, name);
  }
  if (tm != null) {
    tm = Getattr(tm, typemap_method_name(multi_tmap_method));
    if (tm != null) {
      Delattr(tm, "code");
      Delattr(tm, "locals");
      Delattr(tm, "kwargs");
    }
  }
  Delete(multi_tmap_method);
}

/* -----------------------------------------------------------------------------
 * Swig_typemap_apply()
 *
 * Multi-argument %apply directive.  This is pretty horrible so I sure hope
 * it works.
 *
 * Returns 1 if the source pattern has typemaps and 0 if it has none.
 * ----------------------------------------------------------------------------- */

private static int count_args(Doh s) {
  /* Count up number of arguments */
  int na = 0;
  string c = Char(s);
  for (int ci = 0; ci < c.Length; ci++) {
    if (c[ci] == '+')
      na++;
  }
  return na;
}

public static int Swig_typemap_apply(ParmList src, ParmList dest) {
  String ssig, dsig;
  Parm p, np, lastp = null, dp, lastdp = null;
  int narg = 0;
  SwigType type = null, name;
  Hash tm, sm;
  int match = 0;

  /*  Printf(stdout,"apply : %s --> %s\n", ParmList_str(src), ParmList_str(dest)); */

  /* Create type signature of source */
  ssig = NewStringEmpty();
  dsig = NewStringEmpty();
  p = src;
  dp = dest;
  lastp = null;
  while (p != null) {
    lastp = p;
    lastdp = dp;
    np = nextSibling(p);
    if (np != null) {
      Printf(ssig, "-%s+%s:", Getattr(p, "type"), Getattr(p, "name"));
      Printf(dsig, "-%s+%s:", Getattr(dp, "type"), Getattr(dp, "name"));
      narg++;
    }
    p = np;
    dp = nextSibling(dp);
  }

  /* make sure a typemap node exists for the last destination node */
  type = Getattr(lastdp, "type");
  tm = get_typemap(type);
  if (tm == null) {
    set_typemap(type, ref tm);
  }
  name = Getattr(lastdp, "name");
  if (name != null) {
    Hash tm1 = Getattr(tm, name);
    if (tm1 == null) {
      tm1 = NewHash();
      Setattr(tm, NewString(name), tm1);
      Delete(tm1);
    }
    tm = tm1;
  }

  /* This is a little nasty.  We need to go searching for all possible typemaps in the
     source and apply them to the target */

  type = Getattr(lastp, "type");
  name = Getattr(lastp, "name");

  /* See if there is a matching typemap in this scope */
  sm = typemap_get(type, name);

  /* If there is no exact match on the type, look for a typemap by resolving the type
     until/if a suitable match on the type is found, such as

     typedef unsigned long size_t;
     ...
     %apply(size_t) {my_size};  ==>  %apply(unsigned long) {my_size};
   */
  SwigType ntype = Copy(type);
  while (sm == null && ntype != null) {
    SwigType nt = ntype;
    ntype = SwigType_typedef_resolve(ntype);
    if (ntype != null) {
      sm = typemap_get(ntype, name);
    }
    Delete(nt);
  }
  Delete(ntype);

  if (sm != null) {
    /* Got a typemap.  Need to only merge attributes for methods that match our signature */
    Iterator ki;
    Hash deferred_add;

    /* Since typemap_register can modify the `sm` hash, we *cannot* call typemap_register while iterating over sm.
     * Create a temporary hash of typemaps to add immediately after. */
    deferred_add = NewHash();
    /* REVIEW: The fields key and item of Iterator are assumed, as in the C code. */
    for (ki = First(sm); ki.key != null; ki = Next(ki)) {
      /* Check for a signature match with the source signature */
      if ((count_args(ki.key) == narg) && (Strstr(ki.key, ssig) >= 0)) {
        Hash sm1 = ki.item;
        /* An entry with no code is not a typemap of the source.  It was cleared or it is for the earlier parameters of
           a multi-argument typemap. */
        if (Getattr(sm1, "code") != null) {
          String oldm;
          /* A typemap we have to copy */
          String nkey = Copy(ki.key);
          match = 1;
          Replace(nkey, ssig, dsig, DOH_REPLACE_ANY);

          /* Make sure the typemap doesn't already exist in the target map */
          oldm = Getattr(tm, nkey);
          if (oldm == null || (Getattr(tm, "code") == null)) {
            Replace(nkey, dsig, "", DOH_REPLACE_ANY);
            Replace(nkey, "tmap:", "", DOH_REPLACE_ANY);
            Setattr(deferred_add, nkey, sm1);
          }
          Delete(nkey);
        }
      }
    }

    /* After assembling the key/item pairs, add the resulting typemaps */
    for (ki = First(deferred_add); ki.key != null; ki = Next(ki)) {
      Hash sm1 = ki.item;
      String src_str = ParmList_str_multibrackets(src);
      String dest_str = ParmList_str_multibrackets(dest);
      String source_directive = NewStringf("apply %s { %s }", src_str, dest_str);

      typemap_register(ki.key, dest, Getattr(sm1, "code"), Getattr(sm1, "locals"), Getattr(sm1, "kwargs"), source_directive);

      Delete(source_directive);
      Delete(dest_str);
      Delete(src_str);
    }
    Delete(deferred_add);
  }
  Delete(ssig);
  Delete(dsig);
  return match;
}

/* -----------------------------------------------------------------------------
 * Swig_typemap_clear_apply()
 *
 * %clear directive.   Clears all typemaps for a type (in the current scope only).
 * ----------------------------------------------------------------------------- */

/* Multi-argument %clear directive */
public static void Swig_typemap_clear_apply(Parm parms) {
  String tsig;
  Parm p, np, lastp;
  int narg = 0;
  Hash tm;
  Doh name;

  /* Create a type signature of the parameters */
  tsig = NewStringEmpty();
  p = parms;
  lastp = null;
  while (p != null) {
    lastp = p;
    np = nextSibling(p);
    if (np != null) {
      Printf(tsig, "-%s+%s:", Getattr(p, "type"), Getattr(p, "name"));
      narg++;
    }
    p = np;
  }
  tm = get_typemap(Getattr(lastp, "type"));
  if (tm == null) {
    Delete(tsig);
    return;
  }
  name = Getattr(lastp, "name");
  if (name != null) {
    tm = Getattr(tm, name);
  }
  if (tm != null) {
    /* Clear typemaps that match our signature */
    Iterator ki, ki2;
    string ctsig = Char(tsig);
    for (ki = First(tm); ki.key != null; ki = Next(ki)) {
      string ckey = Char(ki.key);
      if (ckey.StartsWith("tmap:", StringComparison.Ordinal)) {
        int na = count_args(ki.key);
        if ((na == narg) && ckey.IndexOf(ctsig, StringComparison.Ordinal) >= 0) {
          Hash h = ki.item;
          for (ki2 = First(h); ki2.key != null; ki2 = Next(ki2)) {
            Delattr(h, ki2.key);
          }
        }
      }
    }
  }
  Delete(tsig);
}

/* The type the array dimensions come from, which is the array a pointer or reference is to.  A type
   with no array behind it is returned as it is, so the result is only an array when the type has one. */
private static SwigType array_dimensions_type(SwigType type) {
  SwigType t = Copy(type);
  Delete(SwigType_pop_to_array(t));
  return t;
}

/* Whether a type is an array, or a pointer or reference to one. */
private static bool has_array_dimensions(SwigType type) {
  SwigType t = array_dimensions_type(type);
  bool isarray = SwigType_isarray(t);
  Delete(t);
  return isarray;
}

/* Array dimension n of an array type, as substituted for $1_dimN and multiplied into $1_size.  It is parenthesised
   unless it is a number, a name or parenthesised already, so that a dimension such as 'LEN << 1' keeps its meaning
   inside the expression a typemap uses it in. */
private static String array_dimension_operand(SwigType type, int n) {
  String dim = SwigType_array_getdim(type, n);
  String trimmed = Swig_cparse_trim_parenthesis(dim);
  string c = Char(dim);
  int ci = 0;
  /* REVIEW: isalnum is assumed to take a char, as the libc port. */
  while (ci < c.Length && (isalnum(c[ci]) || c[ci] == '_' || c[ci] == ':'))
    ci++;
  if (ci < c.Length && trimmed == null) {
    String operand = NewStringf("(%s)", dim);
    Delete(dim);
    dim = operand;
  }
  Delete(trimmed);
  return dim;
}

/* Replace every array dimension with ANY, including behind a pointer or a reference. An unknown dimension, as in
 * 'char []', is kept, as an [ANY] typemap can rely on the array size, such as by using $1_dim0.  So is the '*' of a C99
 * variable length array, as in 'int [*][ANY]' for the 'int m[n][3]' of 'int n, int m[n][3]'. */
private static SwigType strip_arrays(SwigType type) {
  SwigType t;
  SwigType prefix;
  int ndim;
  int i;
  t = Copy(type);
  prefix = SwigType_pop_to_array(t);
  ndim = SwigType_array_ndim(t);
  for (i = 0; i < ndim; i++) {
    String dim = SwigType_array_getdim(t, i);
    if (Len(dim) > 0 && !Equal(dim, "*"))
      SwigType_array_setdim(t, i, "ANY");
    Delete(dim);
  }
  if (prefix != null) {
    SwigType_push(t, prefix);
    Delete(prefix);
  }
  return t;
}

private static void debug_search_result_display(Node tm) {
  if (tm != null)
    Printf(stdout, "  Using: %%%s\n", Getattr(tm, "source"));
  else
    Printf(stdout, "  None found\n");
}

/* -----------------------------------------------------------------------------
 * typemap_search_helper()
 *
 * Helper function for typemap_search to see if there is a type match in the typemap
 * tm. A match is sought in this order:
 * %typemap(tm_method) ctype cqualifiedname
 * %typemap(tm_method) ctype cname
 * %typemap(tm_method) ctype
 * ----------------------------------------------------------------------------- */

private static Hash typemap_search_helper(int debug_display, Hash tm, Doh tm_method, SwigType ctype, Doh cqualifiedname, Doh cname,
                                          ref Hash backup) {
  Hash result = null;
  Hash tm1;
  if (debug_display != 0 && cqualifiedname != null)
    Printf(stdout, "  Looking for: %s\n", SwigType_str(ctype, cqualifiedname));
  if (tm != null && cqualifiedname != null) {
    tm1 = Getattr(tm, cqualifiedname);
    if (tm1 != null) {
      result = Getattr(tm1, tm_method); /* See if there is a type - qualified name match */
      if (result != null && Getattr(result, "code") != null)
        goto ret_result;
      if (result != null)
        backup = result;
    }
  }
  if (debug_display != 0 && cname != null)
    Printf(stdout, "  Looking for: %s\n", SwigType_str(ctype, cname));
  if (tm != null && cname != null) {
    tm1 = Getattr(tm, cname);
    if (tm1 != null) {
      result = Getattr(tm1, tm_method); /* See if there is a type - name match */
      if (result != null && Getattr(result, "code") != null)
        goto ret_result;
      if (result != null)
        backup = result;
    }
  }
  if (debug_display != 0)
    Printf(stdout, "  Looking for: %s\n", SwigType_str(ctype, null));
  if (tm != null) {
    result = Getattr(tm, tm_method); /* See if there is simply a type without name match */
    if (result != null && Getattr(result, "code") != null)
      goto ret_result;
    if (result != null)
      backup = result;
  }
ret_result:
  return result;
}

/* The type to search for a typemap after 'ctype', which is '*ctype_unstripped' with any number of its qualifiers
 * stripped.  This is 'ctype' with one more qualifier stripped or, once none remain, '*ctype_unstripped' with a typedef
 * resolved, which also becomes the new '*ctype_unstripped'.  Return 0 if there is no typedef to resolve.  'ctype' is
 * deleted. */
private static SwigType typemap_search_next_type(SwigType ctype, ref SwigType ctype_unstripped) {
  SwigType next = SwigType_strip_single_qualifier(ctype);
  if (Equal(next, ctype)) {
    /* Once all qualifiers are stripped try resolve a typedef */
    Delete(next);
    next = SwigType_typedef_resolve(ctype_unstripped);
    Delete(ctype_unstripped);
    ctype_unstripped = Copy(next);
  }
  Delete(ctype);
  return next;
}

/* -----------------------------------------------------------------------------
 * typemap_search_vla()
 *
 * Search for a typemap written for a C99 variable length array parameter 'node' of type 'type', as in 'int [*]' for the
 * 'int a[n]' of 'int n, int a[n]'.  Each type 'type' reduces to, by stripping qualifiers and resolving typedefs as in
 * typemap_search(), is looked for as given by Swig_vla_parameter_type() and then with any other array dimensions as
 * ANY.  So 'const int a[n]' is looked for as 'const int [*]' and then 'int [*]'.  The 'int m[n][3]' of
 * 'int n, int m[n][3]' is looked for as 'int [*][3]' and then 'int [*][ANY]'.  Return the typemap found, setting
 * 'matchtype' to the type from Swig_vla_parameter_type() it was found for, or return 0 if there is none.
 * ----------------------------------------------------------------------------- */

private static Hash typemap_search_vla(int debug_display, Doh tm_method, SwigType type, Doh cqualifiedname, Doh cname, Node node,
                                       ref Hash backup, ref SwigType matchtype) {
  Hash result = null;
  Hash tm;
  SwigType ctype = Copy(type);
  SwigType ctype_unstripped = Copy(type);
  while (ctype != null && result == null) {
    SwigType vla = Swig_vla_parameter_type(ctype, node);
    if (vla != null) {
      tm = get_typemap(vla);
      result = typemap_search_helper(debug_display, tm, tm_method, vla, cqualifiedname, cname, ref backup);
      if (!(result != null && Getattr(result, "code") != null)) {
        SwigType anyarrays = strip_arrays(vla);
        result = null;
        if (!Equal(anyarrays, vla)) {
          tm = get_typemap(anyarrays);
          result = typemap_search_helper(debug_display, tm, tm_method, anyarrays, cqualifiedname, cname, ref backup);
        }
        Delete(anyarrays);
      }
      if (result != null && Getattr(result, "code") != null) {
        matchtype = vla;
        vla = null;
      } else {
        result = null;
      }
      Delete(vla);
    }
    if (result == null)
      ctype = typemap_search_next_type(ctype, ref ctype_unstripped);
  }
  Delete(ctype);
  Delete(ctype_unstripped);
  return result;
}

/* The type 'type' of 'node' with 'name' as shown in the debug output, which is the type searched for first.  For a C99
   variable length array parameter this is its type as declared or else its type with '*' as the size. */
private static String search_type_str(SwigType type, Node node, Doh name) {
  SwigType declared = Swig_vla_declared_type(type, node);
  SwigType vla = Swig_vla_parameter_type(type, node);
  String typestr;
  if (declared != null) {
    typestr = SwigType_str(declared, name);
  } else if (vla != null) {
    typestr = SwigType_str(vla, name);
  } else {
    typestr = SwigType_str(type, name);
  }
  Delete(vla);
  Delete(declared);
  return typestr;
}

/* -----------------------------------------------------------------------------
 * typemap_search()
 *
 * Search for a typemap match. This is where the typemap pattern matching rules
 * are implemented... tries to find the most specific typemap that includes a
 * 'code' attribute.
 * ----------------------------------------------------------------------------- */

private static Hash typemap_search(Doh tmap_method, SwigType type, Doh name, Doh qualifiedname, ref SwigType matchtype, Node node) {
  Hash result = null;
  Hash tm;
  Hash backup = null;
  SwigType primitive = null;
  SwigType ctype = null;
  SwigType ctype_unstripped = null;
  SwigType vla = Swig_vla_parameter_type(type, node);
  SwigType declared = Swig_vla_declared_type(type, node);
  bool isarray;
  Doh cname = null;
  Doh cqualifiedname = null;
  String tm_method = typemap_method_name(tmap_method);
  int debug_display = (in_typemap_search_multi == 0 && typemap_search_debug != 0) ? 1 : 0;

  if ((name != null) && Len(name) > 0)
    cname = name;
  if ((qualifiedname != null) && Len(qualifiedname) > 0)
    cqualifiedname = qualifiedname;

  if (debug_display != 0) {
    String typestr = search_type_str(type, node, cqualifiedname != null ? cqualifiedname : cname);
    Swig_diagnostic(Getfile(node), Getline(node), "Searching for a suitable '%s' typemap for: %s\n", tmap_method, typestr);
    Delete(typestr);
  }

  /* A C99 variable length array parameter first looks for a typemap written with its type as declared, as in
     'double values[n]', which is used as if written for a variable length array, as in 'double values[*]' */
  if (declared != null) {
    tm = get_typemap(declared);
    result = typemap_search_helper(debug_display, tm, tm_method, declared, cqualifiedname, cname, ref backup);
    if (result != null && Getattr(result, "code") != null) {
      ctype = Copy(vla != null ? vla : type);
      goto ret_result;
    }
  }

  /* A C99 variable length array parameter is an array of unknown size, but first look for a typemap written for one */
  if (vla != null) {
    result = typemap_search_vla(debug_display, tm_method, type, cqualifiedname, cname, node, ref backup, ref ctype);
    if (result != null)
      goto ret_result;
  }

  ctype = Copy(type);
  ctype_unstripped = Copy(ctype);
  while (ctype != null) {
    /* Try to get an exact type-match */
    tm = get_typemap(ctype);
    result = typemap_search_helper(debug_display, tm, tm_method, ctype, cqualifiedname, cname, ref backup);
    if (result != null && Getattr(result, "code") != null)
      goto ret_result;

    {
      /* Look for the type reduced to just the template prefix - for templated types without the template parameter list being specified */
      SwigType template_prefix = SwigType_istemplate_only_templateprefix(ctype);
      if (template_prefix != null) {
        tm = get_typemap(template_prefix);
        result = typemap_search_helper(debug_display, tm, tm_method, template_prefix, cqualifiedname, cname, ref backup);
        Delete(template_prefix);
        if (result != null && Getattr(result, "code") != null)
          goto ret_result;
      }
    }

    /* look for [ANY] arrays */
    isarray = has_array_dimensions(ctype);
    if (isarray) {
      /* If working with arrays, strip away all of the dimensions and replace with "ANY".
         See if that generates a match. An array of unknown size, such as 'int []', is unchanged, so is not searched again. */
      SwigType noarrays = strip_arrays(ctype);
      if (!Equal(noarrays, ctype)) {
        tm = get_typemap(noarrays);
        result = typemap_search_helper(debug_display, tm, tm_method, noarrays, cqualifiedname, cname, ref backup);
      }
      Delete(noarrays);
      if (result != null && Getattr(result, "code") != null)
        goto ret_result;
    }

    /* No match so far - try with a qualifier stripped (strip one qualifier at a time until none remain)
     * The order of stripping in SwigType_strip_single_qualifier is used to provide some sort of consistency
     * with the default (SWIGTYPE) typemap matching rules for the first qualifier to be stripped. */
    ctype = typemap_search_next_type(ctype, ref ctype_unstripped);
  }

  /* Hmmm. Well, no match seems to be found at all. See if there is some kind of default (SWIGTYPE) mapping */

  if (vla != null) {
    /* Again first look for a typemap written for a C99 variable length array parameter, as in 'SWIGTYPE [*]' */
    primitive = SwigType_default_create(type);
    while (primitive != null) {
      SwigType vla_primitive = Swig_vla_parameter_type(primitive, node);
      if (vla_primitive != null) {
        tm = get_typemap(vla_primitive);
        result = typemap_search_helper(debug_display, tm, tm_method, vla_primitive, cqualifiedname, cname, ref backup);
        Delete(vla_primitive);
        if (result != null && Getattr(result, "code") != null) {
          ctype = Copy(vla);
          goto ret_result;
        }
      }

      {
        SwigType nprim = SwigType_default_deduce(primitive);
        Delete(primitive);
        primitive = nprim;
      }
    }
  }

  primitive = SwigType_default_create(type);
  while (primitive != null) {
    tm = get_typemap(primitive);
    result = typemap_search_helper(debug_display, tm, tm_method, primitive, cqualifiedname, cname, ref backup);
    if (result != null && Getattr(result, "code") != null)
      goto ret_result;

    {
      SwigType nprim = SwigType_default_deduce(primitive);
      Delete(primitive);
      primitive = nprim;
    }
  }
  if (ctype != type) {
    Delete(ctype);
    ctype = null;
  }
  result = backup;

ret_result:
  Delete(primitive);
  /* REVIEW: C allows a null matchtype. A ref parameter cannot be null, so the caller must pass a variable. */
  matchtype = Copy(ctype);
  Delete(ctype);
  Delete(ctype_unstripped);
  Delete(declared);
  Delete(vla);
  return result;
}

/* -----------------------------------------------------------------------------
 * typemap_search_multi()
 *
 * Search for a multi-argument typemap.
 * ----------------------------------------------------------------------------- */

private static Hash typemap_search_multi(Doh tmap_method, ParmList parms, ref int nmatch) {
  SwigType type;
  SwigType mtype = null;
  String name;
  String multi_tmap_method;
  Hash tm;
  Hash tm1 = null;

  if (parms == null) {
    nmatch = 0;
    return null;
  }
  type = Getattr(parms, "type");
  name = Getattr(parms, "name");

  /* Try to find a match on the first type */
  tm = typemap_search(tmap_method, type, name, null, ref mtype, parms);
  if (tm != null) {
    SwigType vla = Swig_vla_parameter_type(type, parms);
    SwigType declared = Swig_vla_declared_type(type, parms);
    in_typemap_search_multi++;
    if (declared != null) {
      /* A C99 variable length array parameter first continues a multi-argument typemap written with its type as
         declared, such as '(double values[n], int m)' without 'n' */
      multi_tmap_method = NewStringf("%s-%s+%s:", tmap_method, declared, name);
      tm1 = typemap_search_multi(multi_tmap_method, nextSibling(parms), ref nmatch);
      Delete(multi_tmap_method);
      if (tm1 != null) {
        Delete(mtype);
        mtype = Copy(vla != null ? vla : type);
      }
    }
    if (vla != null && tm1 == null) {
      /* A C99 variable length array parameter first continues a multi-argument typemap written for one, such as
         '(int n, double a[*], double b[*])', then one written with an array of unknown size */
      multi_tmap_method = NewStringf("%s-%s+%s:", tmap_method, vla, name);
      tm1 = typemap_search_multi(multi_tmap_method, nextSibling(parms), ref nmatch);
      Delete(multi_tmap_method);
      if (tm1 != null) {
        Delete(mtype);
        mtype = Copy(vla);
      }
    }
    if (tm1 == null) {
      multi_tmap_method = NewStringf("%s-%s+%s:", tmap_method, type, name);
      tm1 = typemap_search_multi(multi_tmap_method, nextSibling(parms), ref nmatch);
      Delete(multi_tmap_method);
      if (tm1 != null && vla != null) {
        Delete(mtype);
        mtype = Copy(type);
      }
    }
    in_typemap_search_multi--;
    Delete(declared);
    Delete(vla);
    /* The type matched, which typemap_attach_parms() needs for an array, replacing any left by an earlier search */
    if (mtype != null && SwigType_isarray(mtype)) {
      Setattr(parms, "tmap:match", mtype);
    } else {
      Delattr(parms, "tmap:match");
    }
    Delete(mtype);
    if (tm1 != null)
      tm = tm1;
    if (Getattr(tm, "code") != null) {
      nmatch = nmatch + 1;
      if (typemap_search_debug != 0 && tm1 != null && (in_typemap_search_multi == 0)) {
        Printf(stdout, "  Multi-argument typemap found...\n");
      }
    } else {
      tm = null;
    }
  }

  if (typemap_search_debug != 0 && (in_typemap_search_multi == 0))
    debug_search_result_display(tm);
  if (typemaps_used_debug != 0 && (in_typemap_search_multi == 0) && tm != null) {
    String typestr = search_type_str(type, parms, name);
    Swig_diagnostic(Getfile(parms), Getline(parms), "Typemap for %s (%s) : %%%s\n", typestr, tmap_method, Getattr(tm, "source"));
    System.Diagnostics.Debug.Assert(Getfile(parms) != null && Len(Getfile(parms)) > 0); /* Missing file and line numbering information */
    Delete(typestr);
  }

  return tm;
}

private static int replace_with_override(Doh src, Doh token, Doh replace, int flags, Doh override_vars) {
  Doh override_replace = override_vars != null ? Getattr(override_vars, token) : null;
  if (override_replace != null)
    return Replace(src, token, override_replace, flags);
  return Replace(src, token, replace, flags);
}

/* Replace the special variable 'var' in 's' with 'rep', a type or an array dimension, which can contain a string literal,
   as in 'char [sizeof("ab")]'.  In a string literal in 's', such as "$type", 'rep' is escaped for the string literal.
   'flags' are the DOH_REPLACE flags for finding 'var'. */
private static void replace_type_variable(Doh s, Doh var, Doh rep, int flags) {
  if (Strchr(rep, '"') >= 0 || Strchr(rep, '\\') >= 0) {
    Doh escaped = NewStringf("%(escape)s", rep);
    Replace(s, var, rep, flags | DOH_REPLACE_NOQUOTE);
    Replace(s, var, escaped, flags);
    Delete(escaped);
  } else {
    Replace(s, var, rep, flags);
  }
}

private static void replace_local_types(ParmList p, Doh name, Doh replace) {
  while (p != null) {
    SwigType t = Getattr(p, "type");
    Replace(t, name, replace, DOH_REPLACE_ANY);
    p = nextSibling(p);
  }
}

/* Replace the array size variable 'var' in 's' and in the types of 'locals' with 'size', but not where 'var' is the
 * start of another variable, as '$1_dim1' is of '$1_dim10'. */
private static void replace_array_size_var(Doh s, ParmList locals, Doh var, Doh size) {
  Parm p;
  replace_type_variable(s, var, size, DOH_REPLACE_NUMBER_END);
  for (p = locals; p != null; p = nextSibling(p)) {
    Replace(Getattr(p, "type"), var, size, DOH_REPLACE_NUMBER_END);
  }
}

/* Replace the array size variables of typemap parameter 'index' in 's' and in the types of 'locals' with the sizes in
 * 'dims', the array's dimensions as C expressions: $<index>_dim<i> for dimension i and $<index>_size for all the
 * dimensions multiplied together.  For 'index' 1, $dim<i>, which $1_dim<i> supersedes, is also replaced. */
private static void replace_array_size_vars(Doh s, ParmList locals, List dims, int index) {
  String size = NewStringEmpty();
  String var;
  int i;
  for (i = 0; i < Len(dims); i++) {
    String dim = Getitem(dims, i);
    if (index == 1) {
      var = NewStringf("$dim%d", i);
      replace_array_size_var(s, locals, var, dim);
      Delete(var);
    }
    var = NewStringf("$%d_dim%d", index, i);
    replace_array_size_var(s, locals, var, dim);
    Delete(var);
    if (Len(size) != 0)
      Putc('*', size);
    Append(size, dim);
  }
  var = NewStringf("$%d_size", index);
  replace_array_size_var(s, locals, var, size);
  Delete(var);
  Delete(size);
}

private static void replace_local_names(ParmList p, Doh name, Doh replace, Hash override_vars) {
  while (p != null) {
    int replaced = 0;
    SwigType n = Getattr(p, "name");
    SwigType origname = Copy(n);
    replaced = replace_with_override(n, name, replace, DOH_REPLACE_NUMBER_END, override_vars);
    if (replaced > 0 && Getattr(p, "origname") == null)
      Setattr(p, "origname", origname);
    Delete(origname);
    p = nextSibling(p);
  }
}

private static bool check_locals_type(ParmList p, string s) {
  while (p != null) {
    string c = GetChar(p, "type");
    if (c.IndexOf(s, StringComparison.Ordinal) >= 0)
      return true;
    p = nextSibling(p);
  }
  return false;
}

/* -----------------------------------------------------------------------------
 * typemap_replace_vars()
 *
 * Replaces typemap variables in a string.  index is the $n variable.
 * type and pname are the type and parameter name.
 * override_vars are only used to replace variable names (NOT types), so is only
 * used for $n, but not the various ways of representing types: $n_ltype, $n_type etc
 * ----------------------------------------------------------------------------- */

private static int typemap_replace_vars(Doh s, ParmList locals, SwigType type, SwigType rtype, Doh pname, Doh lname, int index, Doh override_vars) {
  /* REVIEW: C 'char var[512]' is a fixed buffer. A C# string needs no size. varname is the suffix of var, as in C. */
  string var;
  string varname;
  SwigType ftype;
  SwigType basetype_source;
  int bare_substitution_count = 0;

  Replaceall(s, "$typemap", "$TYPEMAP"); /* workaround for $type substitution below */

  ftype = SwigType_typedef_resolve_all(type);
  basetype_source = type;

  if (pname == null)
    pname = lname;
  {
    int replace = 0;
    Parm p = locals;
    while (p != null) {
      /* REVIEW: C 'String *pname' shadows the parameter pname, which C# forbids. Renamed to localname. */
      Doh localname = Getattr(p, "name");
      if (Strchr(Getattr(p, "type"), '$') >= 0 || (localname != null && Strchr(localname, '$') >= 0))
        replace = 1;
      p = nextSibling(p);
    }
    if (replace == 0)
      locals = null;
  }

  var = "$" + index + "_";
  string varprefix = var;
  varname = "";

  /* If the original datatype was an array. We're going to go through and substitute
     its array dimensions */

  if (has_array_dimensions(type) || has_array_dimensions(ftype)) {
    List dims;
    SwigType adims;
    SwigType afdims;
    int ndim;
    int i;
    adims = array_dimensions_type(type);
    afdims = array_dimensions_type(ftype);
    if (SwigType_array_ndim(adims) != SwigType_array_ndim(afdims)) {
      /* A typedef hides some of the dimensions, so take them, and the element type for $1_basetype, from the resolved type.
         An array uses it for $1_type, $1_ltype and the rest as well, but a pointer or reference to one keeps its declared type. */
      if (SwigType_isarray(ftype))
        type = ftype;
      basetype_source = ftype;
      Delete(adims);
      adims = Copy(afdims);
    }
    ndim = SwigType_array_ndim(adims);
    dims = NewList();
    for (i = 0; i < ndim; i++) {
      String dim = array_dimension_operand(adims, i);
      Append(dims, dim);
      Delete(dim);
    }
    replace_array_size_vars(s, locals, dims, index);
    Delete(dims);
    Delete(adims);
    Delete(afdims);
  }

  /* Parameter name substitution */
  if (index == 1) {
    Replace(s, "$parmname", pname, DOH_REPLACE_ANY);
  }
  varname = "name";
  var = varprefix + varname;
  Replace(s, var, pname, DOH_REPLACE_ANY);

  /* Type-related stuff */
  {
    SwigType star_type, amp_type, base_type, lex_type;
    SwigType ltype, star_ltype, amp_ltype;
    String mangle, star_mangle, amp_mangle, base_mangle, base_name, base_type_str;
    String descriptor, star_descriptor, amp_descriptor;
    String ts;
    string sc;

    sc = Char(s);

    if (sc.IndexOf("type", StringComparison.Ordinal) >= 0 || check_locals_type(locals, "type")) {
      /* Given type : $type */
      ts = SwigType_str(type, null);
      if (index == 1) {
        replace_type_variable(s, "$type", ts, DOH_REPLACE_ANY);
        replace_local_types(locals, "$type", type);
      }
      varname = "type";
      var = varprefix + varname;
      replace_type_variable(s, var, ts, DOH_REPLACE_ANY);
      replace_local_types(locals, var, type);
      Delete(ts);
      sc = Char(s);
    }
    if (sc.IndexOf("ltype", StringComparison.Ordinal) >= 0 || check_locals_type(locals, "ltype")) {
      /* Local type:  $ltype */
      ltype = SwigType_ltype(type);
      ts = SwigType_str(ltype, null);
      if (index == 1) {
        replace_type_variable(s, "$ltype", ts, DOH_REPLACE_ANY);
        replace_local_types(locals, "$ltype", ltype);
      }
      varname = "ltype";
      var = varprefix + varname;
      replace_type_variable(s, var, ts, DOH_REPLACE_ANY);
      replace_local_types(locals, var, ltype);
      Delete(ts);
      Delete(ltype);
      sc = Char(s);
    }
    if (sc.IndexOf("mangle", StringComparison.Ordinal) >= 0 || sc.IndexOf("descriptor", StringComparison.Ordinal) >= 0) {
      /* Mangled type */

      mangle = SwigType_manglestr(type);
      if (index == 1)
        Replace(s, "$mangle", mangle, DOH_REPLACE_ANY);
      varname = "mangle";
      var = varprefix + varname;
      Replace(s, var, mangle, DOH_REPLACE_ANY);

      descriptor = NewStringf("SWIGTYPE%s", mangle);

      if (index == 1)
        if (Replace(s, "$descriptor", descriptor, DOH_REPLACE_ANY) != 0)
          SwigType_remember(type);

      varname = "descriptor";
      var = varprefix + varname;
      if (Replace(s, var, descriptor, DOH_REPLACE_ANY) != 0)
        SwigType_remember(type);

      Delete(descriptor);
      Delete(mangle);
    }

    /* One pointer level removed */
    /* This creates variables of the form
       $*n_type
       $*n_ltype
     */

    if (SwigType_ispointer(ftype) || (SwigType_isarray(ftype)) || (SwigType_isreference(ftype)) || (SwigType_isrvalue_reference(ftype))) {
      if (!(SwigType_isarray(type) || SwigType_ispointer(type) || SwigType_isreference(type) || SwigType_isrvalue_reference(type))) {
        star_type = Copy(ftype);
      } else {
        star_type = Copy(type);
      }
      if (!(SwigType_isreference(star_type) || SwigType_isrvalue_reference(star_type))) {
        if (SwigType_isarray(star_type)) {
          SwigType_del_element(star_type);
        } else {
          SwigType_del_pointer(star_type);
        }
        ts = SwigType_str(star_type, null);
        if (index == 1) {
          replace_type_variable(s, "$*type", ts, DOH_REPLACE_ANY);
          replace_local_types(locals, "$*type", star_type);
        }
        varname = "$*" + index + "_type";
        var = varprefix + varname;
        replace_type_variable(s, varname, ts, DOH_REPLACE_ANY);
        replace_local_types(locals, varname, star_type);
        Delete(ts);
      } else {
        SwigType_del_element(star_type);
      }
      star_ltype = SwigType_ltype(star_type);
      ts = SwigType_str(star_ltype, null);
      if (index == 1) {
        replace_type_variable(s, "$*ltype", ts, DOH_REPLACE_ANY);
        replace_local_types(locals, "$*ltype", star_ltype);
      }
      varname = "$*" + index + "_ltype";
      var = varprefix + varname;
      replace_type_variable(s, varname, ts, DOH_REPLACE_ANY);
      replace_local_types(locals, varname, star_ltype);
      Delete(ts);
      Delete(star_ltype);

      star_mangle = SwigType_manglestr(star_type);
      if (index == 1)
        Replace(s, "$*mangle", star_mangle, DOH_REPLACE_ANY);

      varname = "$*" + index + "_mangle";
      var = varprefix + varname;
      Replace(s, varname, star_mangle, DOH_REPLACE_ANY);

      star_descriptor = NewStringf("SWIGTYPE%s", star_mangle);
      if (index == 1)
        if (Replace(s, "$*descriptor", star_descriptor, DOH_REPLACE_ANY) != 0)
          SwigType_remember(star_type);
      varname = "$*" + index + "_descriptor";
      var = varprefix + varname;
      if (Replace(s, varname, star_descriptor, DOH_REPLACE_ANY) != 0)
        SwigType_remember(star_type);

      Delete(star_descriptor);
      Delete(star_mangle);
      Delete(star_type);
    } else {
      /* TODO: Signal error if one of the $* substitutions is
         requested */
    }
    /* One pointer level added */
    amp_type = Copy(type);
    SwigType_add_pointer(amp_type);
    ts = SwigType_str(amp_type, null);
    if (index == 1) {
      replace_type_variable(s, "$&type", ts, DOH_REPLACE_ANY);
      replace_local_types(locals, "$&type", amp_type);
    }
    varname = "$&" + index + "_type";
    var = varprefix + varname;
    replace_type_variable(s, varname, ts, DOH_REPLACE_ANY);
    replace_local_types(locals, varname, amp_type);
    Delete(ts);

    amp_ltype = SwigType_ltype(type);
    SwigType_add_pointer(amp_ltype);
    ts = SwigType_str(amp_ltype, null);

    if (index == 1) {
      replace_type_variable(s, "$&ltype", ts, DOH_REPLACE_ANY);
      replace_local_types(locals, "$&ltype", amp_ltype);
    }
    varname = "$&" + index + "_ltype";
    var = varprefix + varname;
    replace_type_variable(s, varname, ts, DOH_REPLACE_ANY);
    replace_local_types(locals, varname, amp_ltype);
    Delete(ts);
    Delete(amp_ltype);

    amp_mangle = SwigType_manglestr(amp_type);
    if (index == 1)
      Replace(s, "$&mangle", amp_mangle, DOH_REPLACE_ANY);
    varname = "$&" + index + "_mangle";
    var = varprefix + varname;
    Replace(s, varname, amp_mangle, DOH_REPLACE_ANY);

    amp_descriptor = NewStringf("SWIGTYPE%s", amp_mangle);
    if (index == 1)
      if (Replace(s, "$&descriptor", amp_descriptor, DOH_REPLACE_ANY) != 0)
        SwigType_remember(amp_type);
    varname = "$&" + index + "_descriptor";
    var = varprefix + varname;
    if (Replace(s, varname, amp_descriptor, DOH_REPLACE_ANY) != 0)
      SwigType_remember(amp_type);

    Delete(amp_descriptor);
    Delete(amp_mangle);
    Delete(amp_type);

    /* Base type */
    if (SwigType_isarray(basetype_source)) {
      base_type = Copy(basetype_source);
      Delete(SwigType_pop_arrays(base_type));
    } else if (SwigType_isanyreference(basetype_source) && has_array_dimensions(basetype_source)) {
      /* The element type of the array referred to, keeping any pointers in it, such as the 'int *' of a 'T (&)[4]' with
         T an 'int *', but without its top-level qualifiers, which SwigType_base() also strips */
      base_type = array_dimensions_type(basetype_source);
      Delete(SwigType_pop_arrays(base_type));
      SwigType_remove_qualifier(base_type);
    } else {
      base_type = SwigType_base(basetype_source);
    }

    base_type_str = SwigType_str(base_type, null);
    base_name = SwigType_namestr(base_type_str);
    if (index == 1) {
      replace_type_variable(s, "$basetype", base_name, DOH_REPLACE_ANY);
      replace_local_types(locals, "$basetype", base_name);
    }
    varname = "basetype";
    var = varprefix + varname;
    replace_type_variable(s, var, base_type_str, DOH_REPLACE_ANY);
    replace_local_types(locals, var, base_name);

    base_mangle = SwigType_manglestr(base_type);
    if (index == 1)
      Replace(s, "$basemangle", base_mangle, DOH_REPLACE_ANY);
    varname = "basemangle";
    var = varprefix + varname;
    Replace(s, var, base_mangle, DOH_REPLACE_ANY);
    Delete(base_mangle);
    Delete(base_name);
    Delete(base_type_str);
    Delete(base_type);

    lex_type = SwigType_base(rtype);
    if (index == 1)
      replace_type_variable(s, "$lextype", lex_type, DOH_REPLACE_ANY);
    varname = "lextype";
    var = varprefix + varname;
    replace_type_variable(s, var, lex_type, DOH_REPLACE_ANY);
    Delete(lex_type);
  }

  /* Replace variable usage $n. with (&$n)-> */
  {
    string temp;
    var = "$" + index + ".";
    temp = "(&$" + index + ")->";
    Replace(s, var, temp, DOH_REPLACE_ANY);
  }

  /* Replace the bare $n variable */
  var = "$" + index;
  bare_substitution_count = replace_with_override(s, var, lname, DOH_REPLACE_NUMBER_END, override_vars);
  replace_local_names(locals, var, lname, override_vars);

  Delete(ftype);
  return bare_substitution_count;
}


/* -----------------------------------------------------------------------------
 * static typemap_locals()
 *
 * Takes a string, a parameter list and a wrapper function argument and
 * creates the local variables.
 * ------------------------------------------------------------------------ */

private static void typemap_locals(String s, ParmList l, Wrapper f, int argnum) {
  Parm p;
  string new_name;

  p = l;
  while (p != null) {
    SwigType pt = Getattr(p, "type");
    SwigType at = SwigType_alttype(pt, 1);
    String pn = Getattr(p, "name");
    String value = Getattr(p, "value");
    if (at != null)
      pt = at;
    if (pn != null) {
      if (Len(pn) > 0) {
        String str;
        bool isglobal = false;

        str = NewStringEmpty();

        if (strncmp(Char(pn), "_global_", 8) == 0) {
          isglobal = true;
        }

        /* If the user gave us $type as the name of the local variable, we'll use
           the passed datatype instead */

        if ((argnum >= 0) && !isglobal && Getattr(p, "origname") == null) {
          Printf(str, "%s%d", pn, argnum);
        } else {
          Append(str, pn);
        }
        if (isglobal && Wrapper_check_local(f, str)) {
          p = nextSibling(p);
          Delete(str);
          if (at != null)
            Delete(at);
          continue;
        }
        if (value != null) {
          String pstr = SwigType_str(pt, str);
          new_name = Wrapper_new_localv(f, str, pstr, "=", value, NIL);
          Delete(pstr);
        } else {
          String pstr = SwigType_str(pt, str);
          new_name = Wrapper_new_localv(f, str, pstr, NIL);
          Delete(pstr);
        }
        if (!isglobal) {
          /* Substitute  */
          Replace(s, pn, new_name, DOH_REPLACE_ID | DOH_REPLACE_NOQUOTE);
        }
        Delete(str);
      }
    }
    p = nextSibling(p);
    if (at != null)
      Delete(at);
  }
}

/* -----------------------------------------------------------------------------
 * typemap_warn()
 *
 * If any warning message is attached to this parameter's "tmap:<method>:warning"
 * attribute, return the warning message (special variables will need expanding
 * before displaying the warning).
 * ----------------------------------------------------------------------------- */

private static String typemap_warn(Doh tmap_method, Parm p) {
  String temp = NewStringf("%s:warning", tmap_method);
  String w = Getattr(p, typemap_method_name(temp));
  Delete(temp);
  return w != null ? Copy(w) : null;
}

/* Issue 'warning', the expanded warning message of a typemap used for 'node', unless it has already been issued at the
   location of 'node'.  A target language module can look up or attach the same typemaps more than once, such as for
   each of the wrappers it writes for a function. */
private static Hash typemap_warning_issue_issued = null;

private static void typemap_warning_issue(Node node, Doh warning) {
  String key = NewStringf("%s:%d:%s", Getfile(node), Getline(node), warning);
  if (typemap_warning_issue_issued == null)
    typemap_warning_issue_issued = NewHash();
  if (Getattr(typemap_warning_issue_issued, key) == null) {
    Swig_warning(0, Getfile(node), Getline(node), "%s\n", warning);
    Setattr(typemap_warning_issue_issued, key, "1");
  }
  Delete(key);
}

/* -----------------------------------------------------------------------------
 * typemap_merge_fragment_kwargs()
 *
 * If multiple 'fragment' attributes are provided to a typemap, combine them by
 * concatenating with commas.
 * ----------------------------------------------------------------------------- */

private static void typemap_merge_fragment_kwargs(Parm kw) {
  Parm reattach_kw = null;
  Parm prev_kw = null;
  Parm next_kw = null;
  String fragment = null;
  while (kw != null) {
    next_kw = nextSibling(kw);
    if (Strcmp(Getattr(kw, "name"), "fragment") == 0) {
      String thisfragment = Getattr(kw, "value");
      String kwtype = Getattr(kw, "type");
      if (fragment == null) {
        /* First fragment found; it should remain in the list */
        fragment = thisfragment;
        prev_kw = kw;
      } else {
        /* Concatenate to previously found fragment */
        Printv(fragment, ",", thisfragment, NIL);
        reattach_kw = prev_kw;
      }
      if (kwtype != null) {
        String mangle = Swig_name_mangle_type(kwtype);
        Append(fragment, mangle);
        Delete(mangle);
        /* Remove 'type' from kwargs so it's not duplicated later */
        Setattr(kw, "type", null);
      }
    } else {
      /* Not a fragment */
      if (reattach_kw != null) {
        /* Update linked list to remove duplicate fragment */
        DohIncref(kw);
        set_nextSibling(reattach_kw, kw);
        set_previousSibling(kw, reattach_kw);
        Delete(reattach_kw);
        reattach_kw = null;
      }
      prev_kw = kw;
    }
    kw = next_kw;
  }
  if (reattach_kw != null) {
    /* Update linked list to remove duplicate fragment */
    set_nextSibling(reattach_kw, kw);
  }
}

/* -----------------------------------------------------------------------------
 * Swig_typemap_lookup()
 *
 * Attach one or more typemaps to a node and optionally generate the typemap contents
 * into the wrapper.
 *
 * Looks for a typemap matching the given type and name and attaches the typemap code
 * and any typemap attributes to the provided node.
 *
 * The node should contain the "type" and "name" attributes for the typemap match on.
 * input. The typemap code and typemap attribute values are attached onto the node
 * prefixed with "tmap:". For example with tmap_method="in", the typemap code can be retrieved
 * with a call to Getattr(node, "tmap:in") (this is also the string returned) and the
 * "noblock" attribute can be retrieved with a call to Getattr(node, "tmap:in:noblock").
 *
 * tmap_method - typemap method, eg "in", "out", "newfree"
 * node        - the node to attach the typemap and typemap attributes to
 * lname       - name of variable to substitute $1, $2 etc for
 * f           - wrapper code to generate into if non null
 * actioncode  - code to generate into f before the out typemap code, unless
 *              the optimal attribute is set in the out typemap in which case
 *              $1 in the out typemap will be replaced  by the code in actioncode.
 * ----------------------------------------------------------------------------- */

private static String Swig_typemap_lookup_impl(Doh tmap_method, Node node, Doh lname, Wrapper f, String actioncode) {
  SwigType type;
  SwigType mtype = null;
  String pname;
  String qpname = null;
  String noscope_pname = null;
  Hash tm = null;
  String s = null;
  String sdef = null;
  String warning = null;
  ParmList locals;
  ParmList kw;
  string temp;
  String symname;
  String cname = null;
  String clname = null;
  string cmethod = Char(tmap_method);
  bool optimal_attribute = false;
  bool optimal_substitution = false;
  bool delete_optimal_attribute = false;
  int num_substitutions = 0;
  SwigType matchtype = null;
  SwigType wrappedtype;

  type = Getattr(node, "type");
  if (type == null)
    return sdef;

  /* Special hook (hack!). Check for the 'ref' feature and add code it contains to any 'newfree' typemap code.
   * We could choose to put this hook into a number of different typemaps, not necessarily 'newfree'...
   * Rather confusingly 'newfree' is used to release memory and the 'ref' feature is used to add in memory references - yuck! */
  if (Cmp(tmap_method, "newfree") == 0) {
    String @base = SwigType_base(type);
    Node typenode = Swig_symbol_clookup(@base, null);
    if (typenode != null)
      sdef = Swig_ref_call(typenode, lname);
    Delete(@base);
  }

  pname = Getattr(node, "name");
  noscope_pname = Copy(pname);

  if (pname != null && Getattr(node, "sym:symtab") != null) {
    /* Add on a qualified name search for any symbol in the symbol table, for example:
     * struct Foo {
     *   int *foo(int bar)   ->  Foo::foo
     * };
     * Note that if node is a parameter (Parm *) then there will be no symbol table attached to the Parm *.
     */
    String qsn;
    if (Swig_scopename_check(pname)) {
      /* sometimes pname is qualified, so we remove all the scope for the lookup */
      Delete(noscope_pname);
      noscope_pname = Swig_scopename_last(pname);
      /*
      Printf(stdout, "Removed scope: %s => %s\n", pname, noscope_pname);
      */
    }
    qsn = Swig_symbol_qualified(node);
    if (qsn != null && Len(qsn) != 0) {
      qpname = NewStringf("%s::%s", qsn, noscope_pname);
      Delete(qsn);
    }
  }

  tm = typemap_search(tmap_method, type, noscope_pname, qpname, ref mtype, node);
  if (typemap_search_debug != 0)
    debug_search_result_display(tm);
  if (typemaps_used_debug != 0 && tm != null) {
    String typestr = search_type_str(type, node, qpname != null ? qpname : pname);
    Swig_diagnostic(Getfile(node), Getline(node), "Typemap for %s (%s) : %%%s\n", typestr, tmap_method, Getattr(tm, "source"));
    System.Diagnostics.Debug.Assert(Getfile(node) != null && Len(Getfile(node)) > 0); /* Missing file and line numbering information */
    Delete(typestr);
  }

  Delete(qpname);
  qpname = null;
  Delete(noscope_pname);
  noscope_pname = null;

  if (tm == null)
    return sdef;

  s = Getattr(tm, "code");
  if (s == null)
    return sdef;

  /* Empty typemap. No match */
  if (Cmp(s, "pass") == 0)
    return sdef;

  if (mtype != null)
    Swig_vla_check_size_use(tmap_method, tm, mtype, node, 1, 0);

  s = Copy(s); /* Make a local copy of the typemap code */

  /* Look in the "out" typemap for the "optimal" attribute */
  if (Cmp(cmethod, "out") == 0) {
    kw = Getattr(tm, "kwargs");
    while (kw != null) {
      if (Cmp(Getattr(kw, "name"), "optimal") == 0) {
        optimal_attribute = GetFlag(kw, "value");
        break;
      }
      kw = nextSibling(kw);
    }
  }

  if (optimal_attribute) {
    /* Note: "out" typemap is the only typemap that will have the "optimal" attribute set.
     * If f and actioncode are NULL, then the caller is just looking to attach the "out" attributes
     * ie, not use the typemap code, otherwise both f and actioncode must be non null. */
    if (actioncode != null) {
      Doh result_equals = NewStringf("%s = ", Swig_cresult_name());
      /* check that the code in the typemap can be used in this optimal way.
       * The code should be in the form "result = ...;\n". We need to extract
       * the "..." part. This may not be possible for various reasons, eg
       * code added by %exception. This optimal code generation is bit of a
       * hack and circumvents the normal requirement for a temporary variable
       * to hold the result returned from a wrapped function call.
       */
      if (Strncmp(actioncode, result_equals, Len(result_equals)) == 0 && Strchr(actioncode, ';') == Len(actioncode) - 2 &&
          Char(actioncode)[Len(actioncode) - 1] == '\n') {
        clname = NewStringWithSize(Char(actioncode).Substring(Len(result_equals)), Len(actioncode) - Len(result_equals) - 2);
        lname = clname;
        actioncode = null;
        optimal_substitution = true;
      } else {
        Swig_warning(
          WARN_TYPEMAP_OUT_OPTIMAL_IGNORED, Getfile(node), Getline(node), "Method %s usage of the optimal attribute ignored\n", Swig_name_decl(node));
        Swig_warning(WARN_TYPEMAP_OUT_OPTIMAL_IGNORED,
                     Getfile(s),
                     Getline(s),
                     "in the out typemap as the following cannot be used to generate optimal code: %s\n",
                     actioncode);
        delete_optimal_attribute = true;
      }
    } else {
      System.Diagnostics.Debug.Assert(f == null);
    }
  }

  if (actioncode != null) {
    System.Diagnostics.Debug.Assert(f != null);
    Append(f.code, actioncode);
  }

  /* emit local variables declared in typemap, eg emit declarations for aa and bb in:
   * %typemap(in) foo (int aa, int bb) "..." */
  locals = Getattr(tm, "locals");
  if (locals != null)
    locals = CopyParmList(locals);

  if (pname != null) {
    if (SwigType_istemplate(pname)) {
      cname = SwigType_namestr(pname);
      pname = cname;
    }
  }
  if (SwigType_istemplate(lname)) {
    clname = SwigType_namestr(lname);
    lname = clname;
  }

  matchtype = mtype != null && SwigType_isarray(mtype) ? mtype : type;
  wrappedtype = Swig_vla_wrapped_type(matchtype);
  num_substitutions = typemap_replace_vars(s, locals, wrappedtype != null ? wrappedtype : matchtype, type, pname, lname, 1, null);
  Delete(wrappedtype);
  if (optimal_substitution && num_substitutions > 1) {
    Swig_warning(WARN_TYPEMAP_OUT_OPTIMAL_MULTIPLE, Getfile(node), Getline(node), "Multiple calls to %s might be generated due to\n", Swig_name_decl(node));
    Swig_warning(WARN_TYPEMAP_OUT_OPTIMAL_MULTIPLE, Getfile(s), Getline(s), "optimal attribute usage in the out typemap.\n");
  }

  if (locals != null && f != null) {
    typemap_locals(s, locals, f, -1);
  }

  {
    ParmList parm_sublist = NewParmWithoutFileLineInfo(type, pname);
    Setattr(parm_sublist, "lname", lname);
    replace_embedded_typemap(s, parm_sublist, f, tm);
    Delete(parm_sublist);
  }

  /* Attach kwargs - ie the typemap attributes */
  kw = Getattr(tm, "kwargs");
  typemap_merge_fragment_kwargs(kw);
  while (kw != null) {
    String value = Copy(Getattr(kw, "value"));
    String kwtype = Getattr(kw, "type");
    string ckwname = Char(Getattr(kw, "name"));
    {
      /* Expand special variables in typemap attributes. */
      SwigType ptype = Getattr(node, "type");
      String a_pname = Getattr(node, "name");
      SwigType a_mtype = Getattr(node, "tmap:match");
      SwigType a_matchtype = a_mtype != null ? a_mtype : ptype;
      ParmList parm_sublist;
      typemap_replace_vars(value, null, a_matchtype, ptype, a_pname, lname, 1, null);

      /* Expand special variable macros (embedded typemaps) in typemap attributes. */
      parm_sublist = NewParmWithoutFileLineInfo(ptype, a_pname);
      Setattr(parm_sublist, "lname", lname);
      replace_embedded_typemap(value, parm_sublist, null, tm);
      Delete(parm_sublist);
    }
    if (kwtype != null) {
      String mangle = Swig_name_mangle_type(kwtype);
      Append(value, mangle);
      Delete(mangle);
    }
    temp = snprintf("%s:%s", cmethod, ckwname);
    Setattr(node, typemap_method_name(temp), value);
    Delete(value);
    kw = nextSibling(kw);
  }

  if (delete_optimal_attribute)
    Delattr(node, "tmap:out:optimal");

  Replace(s, "$name", pname, DOH_REPLACE_ANY);

  symname = Getattr(node, "sym:name");
  if (symname != null)
    Replace(s, "$symname", symname, DOH_REPLACE_ANY);

  Setattr(node, typemap_method_name(tmap_method), s);
  if (locals != null) {
    temp = snprintf("%s:locals", cmethod);
    Setattr(node, typemap_method_name(temp), locals);
    Delete(locals);
  }

  if (Checkattr(tm, "type", "SWIGTYPE")) {
    temp = snprintf("%s:SWIGTYPE", cmethod);
    Setattr(node, typemap_method_name(temp), "1");
  }

  /* Print warnings, if any */
  warning = typemap_warn(cmethod, node);
  if (warning != null) {
    typemap_replace_vars(warning, null, matchtype, type, pname, lname, 1, null);
    Replace(warning, "$name", pname, DOH_REPLACE_ANY);
    if (symname != null)
      Replace(warning, "$symname", symname, DOH_REPLACE_ANY);
    typemap_warning_issue(node, warning);
    Delete(warning);
  }

  /* Look for code fragments */
  {
    String fragment;
    temp = snprintf("%s:fragment", cmethod);
    fragment = Getattr(node, typemap_method_name(temp));
    if (fragment != null) {
      String fname = Copy(fragment);
      Setfile(fname, Getfile(node));
      Setline(fname, Getline(node));
      Swig_fragment_emit(fname);
      Delete(fname);
    }
  }

  Delete(cname);
  Delete(clname);
  Delete(mtype);
  if (sdef != null) { /* put 'ref' and 'newfree' codes together */
    String p = NewStringf("%s\n%s", sdef, s);
    Delete(s);
    Delete(sdef);
    s = p;
  }
  Delete(actioncode);
  return s;
}

public static String Swig_typemap_lookup_out(Doh tmap_method, Node node, Doh lname, Wrapper f, String actioncode) {
  System.Diagnostics.Debug.Assert(actioncode != null);
  System.Diagnostics.Debug.Assert(Cmp(tmap_method, "out") == 0);
  return Swig_typemap_lookup_impl(tmap_method, node, lname, f, actioncode);
}

public static String Swig_typemap_lookup(Doh tmap_method, Node node, Doh lname, Wrapper f) {
  return Swig_typemap_lookup_impl(tmap_method, node, lname, f, null);
}

/* -----------------------------------------------------------------------------
 * typemap_attach_kwargs()
 *
 * If this hash (tm) contains a linked list of parameters under its "kwargs"
 * attribute, add keys for each of those named keyword arguments to this
 * parameter for later use.
 * For example, attach the typemap attributes to firstp (first parameter in parameter list):
 * %typemap(in, foo="xyz") ...
 * A new attribute called "tmap:in:foo" with value "xyz" is attached to firstp.
 * Also expands special variables and special variable macros in the typemap attributes.
 * ----------------------------------------------------------------------------- */

private static void typemap_attach_kwargs(Hash tm, Doh tmap_method, Parm firstp, int nmatch) {
  String temp = NewStringEmpty();
  Parm kw = Getattr(tm, "kwargs");
  typemap_merge_fragment_kwargs(kw);
  while (kw != null) {
    String value = Copy(Getattr(kw, "value"));
    String type = Getattr(kw, "type");
    int i;
    Parm p = firstp;
    /* Expand special variables */
    for (i = 0; i < nmatch; i++) {
      SwigType a_type = Getattr(p, "type");
      String pname = Getattr(p, "name");
      String lname = Getattr(p, "lname");
      SwigType mtype = Getattr(p, "tmap:match");
      SwigType matchtype = mtype != null ? mtype : a_type;
      typemap_replace_vars(value, null, matchtype, a_type, pname, lname, i + 1, null);
      p = nextSibling(p);
    }

    /* Expand special variable macros (embedded typemaps).
     * Special variable are expanded first above as they might be used in the special variable macros.
     * For example: $typemap(imtype, $2_type). */
    p = firstp;
    for (i = 0; i < nmatch; i++) {
      SwigType a_type = Getattr(p, "type");
      String pname = Getattr(p, "name");
      String lname = Getattr(p, "lname");
      ParmList parm_sublist = NewParmWithoutFileLineInfo(a_type, pname);
      Setattr(parm_sublist, "lname", lname);
      replace_embedded_typemap(value, parm_sublist, null, tm);
      p = nextSibling(p);
    }
    if (type != null) {
      Hash v = NewHash();
      Setattr(v, "type", type);
      Setattr(v, "value", value);
      Delete(value);
      value = v;
    }
    Clear(temp);
    Printf(temp, "%s:%s", tmap_method, Getattr(kw, "name"));
    Setattr(firstp, typemap_method_name(temp), value);
    Delete(value);
    kw = nextSibling(kw);
  }
  Clear(temp);
  Printf(temp, "%s:match_type", tmap_method);
  Setattr(firstp, typemap_method_name(temp), Getattr(tm, "type"));
  Delete(temp);
}

private static void typemap_emit_code_fragments(Doh tmap_method, Parm p) {
  String temp = NewStringf("%s:fragment", tmap_method);
  String f = Getattr(p, typemap_method_name(temp));
  if (f != null) {
    String fname = Copy(f);
    Setfile(fname, Getfile(p));
    Setline(fname, Getline(p));
    Swig_fragment_emit(fname);
    Delete(fname);
  }
  Delete(temp);
}

private static String typemap_get_option(Hash tm, Doh name) {
  Parm kw = Getattr(tm, "kwargs");
  while (kw != null) {
    String kname = Getattr(kw, "name");
    if (Equal(kname, name)) {
      return Getattr(kw, "value");
    }
    kw = nextSibling(kw);
  }
  return null;
}

/* For a typemap written with '[*]' that matched 'p', a C99 variable length array parameter in 'parms', replace the
 * array's size variables of typemap parameter 'index' in the typemap code 's', as replace_array_size_vars() does, with
 * the sizes the array has.  The size of a dimension that is '*' in 'matchtype' is the one it has at runtime, such as
 * '(arg1)' for the 'char s[n]' of 'int n, char s[n]'.  Any other dimension has its size in 'matchtype'.  The local
 * variables of typemap 'tm' are declared before any argument is converted, so using a runtime size in one of 'locals'
 * is an error.  Nothing is done for any other match. */
private static void replace_vla_size(String s, Hash tm, ParmList locals, SwigType matchtype, Parm p, ParmList parms, int index) {
  if (SwigType_isarray_vla(matchtype)) {
    /* A typedef can give more of the dimensions, as in typemap_replace_vars() */
    SwigType ftype = SwigType_typedef_resolve_all(matchtype);
    SwigType dimtype = SwigType_array_ndim(ftype) != SwigType_array_ndim(matchtype) ? ftype : matchtype;
    List dims = NewList();
    int ndim = SwigType_array_ndim(dimtype);
    bool variable = false;
    int i;
    for (i = 0; i < ndim; i++) {
      String dim = SwigType_array_getdim(dimtype, i);
      String operand = Equal(dim, "*") ? Swig_vla_dimension_operand(p, parms, i) : null;
      if (operand != null) {
        variable = true;
      } else {
        operand = array_dimension_operand(dimtype, i);
      }
      Append(dims, operand);
      Delete(operand);
      Delete(dim);
    }
    if (variable) {
      Swig_vla_check_locals(tm, locals, dimtype, p, index);
      replace_array_size_vars(s, null, dims, index);
    }
    Delete(dims);
    Delete(ftype);
  }
}

/* -----------------------------------------------------------------------------
 * Swig_typemap_attach_parms()
 *
 * Given a parameter list, this function attaches all of the typemaps and typemap
 * attributes to the parameter for each type in the parameter list.
 *
 * This function basically provides the typemap code and typemap attribute values as
 * attributes on each parameter prefixed with "tmap:". For example with tmap_method="in", the typemap
 * code can be retrieved for the first parameter with a call to Getattr(parm, "tmap:in")
 * and the "numinputs" attribute can be retrieved with a call to Getattr(parm, "tmap:in:numinputs").
 *
 * tmap_method   - typemap method, eg "in", "out", "newfree"
 * parms         - parameter list to attach each typemap and all typemap attributes
 * f             - wrapper code to generate into if non null
 * override_vars - Hash of variables from $typemap(...) that will override special variable replacements
 * ----------------------------------------------------------------------------- */

private static void typemap_attach_parms(Doh tmap_method, ParmList parms, Wrapper f, Hash override_vars) {
  Parm p, firstp;
  Hash tm;
  int nmatch = 0;
  int i;
  String s;
  String warning = null;
  ParmList locals;
  int argnum = 0;
  string temp;
  string cmethod = Char(tmap_method);
  String kwmatch = null;
  p = parms;

#if SWIG_DEBUG
  Printf(stdout, "Swig_typemap_attach_parms:  %s\n", tmap_method);
#endif

  while (p != null) {
    argnum++;
    nmatch = 0;
#if SWIG_DEBUG
    Printf(stdout, "parms:  %s %s %s\n", tmap_method, Getattr(p, "name"), Getattr(p, "type"));
#endif
    tm = typemap_search_multi(tmap_method, p, ref nmatch);
#if SWIG_DEBUG
    if (tm != null)
      Printf(stdout, "found:  %s\n", tm);
#endif
    if (tm == null) {
      p = nextSibling(p);
      continue;
    }
    /*
       Check if the typemap requires to match the type of another
       typemap, for example:

       %typemap(in) SWIGTYPE * (int var) {...}
       %typemap(freearg,match="in") SWIGTYPE * {if (var$argnum) ...}

       here, the freearg typemap requires the "in" typemap to match,
       or the 'var$argnum' variable will not exist.
     */
    kwmatch = typemap_get_option(tm, "match");
    if (kwmatch != null) {
      String tmname = NewStringf("tmap:%s", kwmatch);
      String tmin = Getattr(p, tmname);
      Delete(tmname);
#if SWIG_DEBUG
      if (tm != null)
        Printf(stdout, "matching:  %s\n", kwmatch);
#endif
      if (tmin != null) {
        String tmninp = NewStringf("tmap:%s:numinputs", kwmatch);
        String ninp = Getattr(p, tmninp);
        Delete(tmninp);
        if (ninp != null && Equal(ninp, "0")) {
          p = nextSibling(p);
          continue;
        } else {
          SwigType typetm = Getattr(tm, "type");
          String a_temp = NewStringf("tmap:%s:match_type", kwmatch); // REVIEW: Shadows the outer a_temp.
          SwigType typein = Getattr(p, a_temp);
          Delete(a_temp);
          if (!Equal(typein, typetm)) {
            p = nextSibling(p);
            continue;
          } else {
            int nnmatch = 0;
            Hash tmapin = typemap_search_multi(kwmatch, p, ref nnmatch);
            String a_tmname = Getattr(tm, "pname"); // REVIEW: Shadows the outer a_tmname.
            String tnname = Getattr(tmapin, "pname");
            if (!(a_tmname != null && tnname != null && Equal(a_tmname, tnname)) && !(a_tmname == null && tnname == null)) {
              p = nextSibling(p);
              continue;
            }
          }
        }
      } else {
        p = nextSibling(p);
        continue;
      }
    }

    s = Getattr(tm, "code");
    if (s == null) {
      p = nextSibling(p);
      continue;
    }
#if SWIG_DEBUG
    if (s != null)
      Printf(stdout, "code:  %s\n", s);
#endif

    /* Empty typemap. No match */
    if (Cmp(s, "pass") == 0) {
      p = nextSibling(p);
      continue;
    }

    s = Copy(s);
    locals = Getattr(tm, "locals");
    if (locals != null)
      locals = CopyParmList(locals);
    firstp = p;
#if SWIG_DEBUG
    Printf(stdout, "nmatch:  %d\n", nmatch);
#endif
    for (i = 0; i < nmatch; i++) {
      SwigType type = Getattr(p, "type");
      String pname = Getattr(p, "name");
      String lname = Getattr(p, "lname");
      SwigType mtype = Getattr(p, "tmap:match");
      SwigType matchtype = mtype != null ? mtype : type;
      SwigType wrappedtype = Swig_vla_wrapped_type(matchtype);

      Swig_vla_check_size_use(tmap_method, tm, matchtype, p, i + 1, 1);
      replace_vla_size(s, tm, locals, matchtype, p, parms, i + 1);
      typemap_replace_vars(s, locals, wrappedtype != null ? wrappedtype : matchtype, type, pname, lname, i + 1, override_vars);
      Delete(wrappedtype);
      if (mtype != null)
        Delattr(p, "tmap:match");

      if (Checkattr(tm, "type", "SWIGTYPE")) {
        temp = snprintf("%s:SWIGTYPE", cmethod);
        Setattr(p, typemap_method_name(temp), "1");
      }
      p = nextSibling(p);
    }

    if (locals != null && f != null) {
      typemap_locals(s, locals, f, argnum);
    }

    replace_embedded_typemap(s, firstp, f, tm);

    /* Attach attributes to object */
#if SWIG_DEBUG
    Printf(stdout, "attach: %s %s %s\n", Getattr(firstp, "name"), typemap_method_name(tmap_method), s);
#endif
    Setattr(firstp, typemap_method_name(tmap_method), s); /* Code object */

    if (locals != null) {
      temp = snprintf("%s:locals", cmethod);
      Setattr(firstp, typemap_method_name(temp), locals);
      Delete(locals);
    }

    /* Attach a link to the next parameter.  Needed for multimaps */
    temp = snprintf("%s:next", cmethod);
    Setattr(firstp, typemap_method_name(temp), p);

    /* Attach kwargs */
    typemap_attach_kwargs(tm, tmap_method, firstp, nmatch);

    /* Replace the argument number */
    temp = snprintf("%d", argnum);
    Replace(s, "$argnum", temp, DOH_REPLACE_ANY);

    /* Print warnings, if any */
    warning = typemap_warn(tmap_method, firstp);
    if (warning != null) {
      SwigType type = Getattr(firstp, "type");
      String pname = Getattr(firstp, "name");
      String lname = Getattr(firstp, "lname");
      SwigType mtype = Getattr(firstp, "tmap:match");
      SwigType matchtype = mtype != null ? mtype : type;
      typemap_replace_vars(warning, null, matchtype, type, pname, lname, 1, override_vars);
      Replace(warning, "$argnum", temp, DOH_REPLACE_ANY);
      typemap_warning_issue(firstp, warning);
      Delete(warning);
    }

    /* Look for code fragments */
    typemap_emit_code_fragments(tmap_method, firstp);

    /* increase argnum to consider numinputs */
    argnum += nmatch - 1;
    Delete(s);
#if SWIG_DEBUG
    Printf(stdout, "res: %s %s %s\n", Getattr(firstp, "name"), typemap_method_name(tmap_method), Getattr(firstp, typemap_method_name(tmap_method)));
#endif
  }
#if SWIG_DEBUG
  Printf(stdout, "Swig_typemap_attach_parms: end\n");
#endif
}

public static void Swig_typemap_attach_parms(Doh tmap_method, ParmList parms, Wrapper f) {
  typemap_attach_parms(tmap_method, parms, f, null);
}

/* Splits the arguments of an embedded typemap */
private static List split_embedded_typemap(String s) {
  List args = null;
  int c, start;
  int level = 0;
  int angle_level = 0;
  bool leading = true;
  string text = Char(s);

  args = NewList();
  c = strchr(text, '(');
  System.Diagnostics.Debug.Assert(c >= 0);
  c++;

  start = c;
  while (At(text, c) != '\0') {
    if (At(text, c) == '\"') {
      c++;
      while (At(text, c) != '\0') {
        if (At(text, c) == '\\') {
          c++;
        } else {
          if (At(text, c) == '\"')
            break;
        }
        c++;
      }
    }
    if ((level == 0) && angle_level == 0 && ((At(text, c) == ',') || (At(text, c) == ')'))) {
      String tmp = NewStringWithSize(text.Substring(start), c - start);
      Append(args, tmp);
      Delete(tmp);
      start = c + 1;
      leading = true;
      if (At(text, c) == ')')
        break;
      c++;
      continue;
    }
    if (At(text, c) == '(')
      level++;
    if (At(text, c) == ')')
      level--;
    if (At(text, c) == '<')
      angle_level++;
    if (At(text, c) == '>' && At(text, c - 1) != '-')
      angle_level--;
    if (isspace(At(text, c)) && leading)
      start++;
    if (!isspace(At(text, c)))
      leading = false;
    c++;
  }
  return args;
}

/* -----------------------------------------------------------------------------
 * Swig_typemap_replace_embedded_typemap()
 *
 * For special variable macro $typemap(...) expansion outside of typemaps.
 * Only limited usage works as most typemap special variables ($1, $input etc)
 * are not expanded correctly outside of typemaps.
 * ----------------------------------------------------------------------------- */

public static void Swig_typemap_replace_embedded_typemap(String s, Node file_line_node) {
  Setfile(s, Getfile(file_line_node));
  Setline(s, Getline(file_line_node));
  Replaceall(s, "$typemap", "$TYPEMAP");
  replace_embedded_typemap(s, null, null, file_line_node);
}

/* -----------------------------------------------------------------------------
 * split_embedded_typemap_name_value()
 *
 * Split a name=value parameter in $typemap(...) into its name and value,
 * ignoring any whitespace either side of the '='. Returns 0 if the parameter
 * is not of this form.
 * ----------------------------------------------------------------------------- */

private static int split_embedded_typemap_name_value(String parm, ref String name, ref String value) {
  string c = Char(parm);
  int eq = strchr(c, '=');
  int name_end;
  int value_start;
  if (eq < 0)
    return 0;
  name_end = eq;
  while (name_end > 0 && isspace(At(c, name_end - 1)))
    name_end--;
  if (name_end == 0)
    return 0;
  value_start = eq + 1;
  while (isspace(At(c, value_start)))
    value_start++;
  name = NewStringWithSize(c, name_end);
  value = NewString(c.Substring(value_start));
  return 1;
}

/* -----------------------------------------------------------------------------
 * embedded_typemap_lookup()
 *
 * Look up the typemap, or typemap attribute, for tmap_method in $typemap(...).
 * Returns the typemap code or NULL if it is not found.
 * ----------------------------------------------------------------------------- */

private static String embedded_typemap_lookup(String tmap_method, ParmList to_match_parms, Wrapper f, Hash override_vars) {
  String tm;
  String attr;
  int found_colon = Strchr(tmap_method, ':');
  if (found_colon >= 0) {
    /* Substitute from a keyword argument to a typemap. Avoid emitting local variables from the attached typemap by passing NULL for the file. */
    String temp_tmap_method = NewStringWithSize(tmap_method, found_colon);
    typemap_attach_parms(temp_tmap_method, to_match_parms, null, override_vars);
    Delete(temp_tmap_method);
  } else {
    typemap_attach_parms(tmap_method, to_match_parms, f, override_vars);
  }

  /* Look for the typemap code */
  attr = NewStringf("tmap:%s", tmap_method);
  tm = Getattr(to_match_parms, attr);
  if (tm != null) {
    Printf(attr, "%s", ":next");
    /* fail if multi-argument lookup requested in $typemap(...) and the lookup failed */
    if (Getattr(to_match_parms, attr) != null)
      tm = null;
  }
  Delete(attr);
  return tm;
}

/* -----------------------------------------------------------------------------
 * replace_embedded_typemap()
 *
 * This function replaces the special variable macro $typemap(...) with typemap
 * code. The general form of $typemap is as follows:
 *
 *   $typemap(method, fallback=method, typelist, var1=value, var2=value, ...)
 *
 * where each method is a typemap method name, optionally followed by a colon and a typemap attribute name.
 * The fallback parameter is optional. Its method is used if and only if no typemap is found for the first method.
 * The varx parameters are optional and undocumented; they were initially an experiment in the first implementation of $typemap.
 * They allow one to override known special variable replacements or even add in new special variables for replacement
 * from the calling typemap to the called typemap.
 * A search is made using the typemap matching rules of form:
 *
 *   %typemap(method) typelist {...}
 *
 * and if found will substitute in the typemap contents, making appropriate variable replacements.
 *
 * For example:
 *   $typemap(in, int)                       # simple usage matching %typemap(in) int { ... }
 *   $typemap(in, int b)                     # simple usage matching %typemap(in) int b { ... } or above %typemap
 *   $typemap(in, (Foo<int, bool> a, int b)) # multi-argument typemap matching %typemap(in) (Foo<int, bool> a, int b) {...}
 *   $typemap(in:kw, fallback=in, int)       # attribute kw of %typemap(in) int, else the typemap itself
 * ----------------------------------------------------------------------------- */

private static void replace_embedded_typemap(String s, ParmList parm_sublist, Wrapper f, Node file_line_node) {
  int start = 0;
  while ((start = strstr(Char(s), "$TYPEMAP(")) >= 0) { /* note $typemap capitalisation to $TYPEMAP hack */
    string text = Char(s);

    /* Gather the parameters */
    int end = -1;
    int c;
    int level = 0;
    String dollar_typemap;
    bool syntax_error = true;
    c = start;
    while (At(text, c) != '\0') {
      if (At(text, c) == '(')
        level++;
      if (At(text, c) == ')') {
        level--;
        if (level == 0) {
          end = c + 1;
          break;
        }
      }
      c++;
    }
    if (end >= 0) {
      dollar_typemap = NewStringWithSize(text.Substring(start), end - start);
      syntax_error = false;
    } else {
      dollar_typemap = NewStringWithSize(text.Substring(start), c - start);
    }

    if (!syntax_error) {
      List l;
      String tmap_method;
      String fallback_method;
      int typepattern_index;
      Hash override_vars;
      syntax_error = true;

      /* Split apart each parameter in $typemap(...) */
      l = split_embedded_typemap(dollar_typemap);

      /* the optional fallback parameter is the second parameter, before the type pattern */
      typepattern_index = 1;
      fallback_method = null;
      if (Len(l) >= 2) {
        String name = null;
        String value = null;
        if (split_embedded_typemap_name_value(Getitem(l, 1), ref name, ref value) != 0 && Equal(name, "fallback")) {
          fallback_method = value;
          value = null;
          typepattern_index = 2;
        }
        Delete(name);
        Delete(value);
      }

      if (Len(l) > typepattern_index && (fallback_method == null || Len(fallback_method) > 0)) {
        ParmList to_match_parms;
        tmap_method = Getitem(l, 0);

        /* the type pattern parameter might contain multiple sub-parameters for multi-argument
         * typemap matching, so split these parameters apart */
        to_match_parms = Swig_cparse_parms(Getitem(l, typepattern_index), file_line_node);
        if (to_match_parms != null) {
          Parm p = to_match_parms;
          Parm sub_p = parm_sublist;
          String empty_string = NewStringEmpty();
          String lname = empty_string;
          while (p != null) {
            if (sub_p != null) {
              lname = Getattr(sub_p, "lname");
              sub_p = nextSibling(sub_p);
            }
            Setattr(p, "lname", lname);
            p = nextSibling(p);
          }
          Delete(empty_string);
        }

        /* process optional extra parameters - the override variable replacements (undocumented) */
        override_vars = NewHash();
        {
          int i, ilen;
          ilen = Len(l);
          for (i = typepattern_index + 1; i < ilen; i++) {
            String parm = Getitem(l, i);
            String name = null;
            String value = null;
            if (split_embedded_typemap_name_value(parm, ref name, ref value) != 0) {
              if (Equal(name, "fallback")) {
                to_match_parms = null; /* error - fallback must be the second parameter */
              } else {
                Insert(name, 0, "$");
                Setattr(override_vars, name, value);
              }
              Delete(name);
              Delete(value);
            } else {
              to_match_parms = null; /* error - variable replacement parameters must be of form varname=value */
            }
          }
        }

        /* Perform a typemap search */
        if (to_match_parms != null) {
          String tm;
          String used_method = tmap_method;
#if SWIG_DEBUG
          Printf(stdout, "Swig_typemap_attach_parms:  embedded\n");
#endif
          if (replace_embedded_typemap_already_substituting < 10) {
            replace_embedded_typemap_already_substituting++;
            if ((in_typemap_search_multi == 0) && typemap_search_debug != 0) {
              String dtypemap = NewString(dollar_typemap);
              Replaceall(dtypemap, "$TYPEMAP", "$typemap");
              Printf(stdout, "  Containing: %s\n", dtypemap);
              Delete(dtypemap);
            }
            tm = embedded_typemap_lookup(tmap_method, to_match_parms, f, override_vars);
            if (tm == null && fallback_method != null) {
              used_method = fallback_method;
              tm = embedded_typemap_lookup(fallback_method, to_match_parms, f, override_vars);
            }
            replace_embedded_typemap_already_substituting--;

            if (tm != null) {
              /* Replace parameter variables */
              Iterator ki;
              for (ki = First(override_vars); ki.key != null; ki = Next(ki)) {
                Replace(tm, ki.key, ki.item, DOH_REPLACE_ANY);
              }
              /* offer the target language module the chance to make special variable substitutions */
              Language_replace_special_variables(used_method, tm, to_match_parms);
              /* finish up - do the substitution */
              Replace(s, dollar_typemap, tm, DOH_REPLACE_ANY);
              Delete(tm);
            } else {
              String dtypemap = NewString(dollar_typemap); // REVIEW: Shadows the sibling dtypemap in the same block.
              Replaceall(dtypemap, "$TYPEMAP", "$typemap");
              Swig_error(Getfile(s), Getline(s), "No typemap found for %s\n", dtypemap);
              Delete(dtypemap);
            }
          } else {
            /* Simple recursive call check to prevent infinite recursion - this strategy only allows a limited
             * number of calls by a embedded typemaps to other embedded typemaps though */
            String dtypemap = NewString(dollar_typemap);
            Replaceall(dtypemap, "$TYPEMAP", "$typemap");
            Swig_error(Getfile(s), Getline(s), "Likely recursive $typemap calls containing %s. Use -debug-tmsearch to debug.\n", dtypemap);
            Delete(dtypemap);
          }
          syntax_error = false;
        }
        Delete(override_vars);
      }
      Delete(fallback_method);
      Delete(l);
    }

    if (syntax_error) {
      String dtypemap = NewString(dollar_typemap);
      Replaceall(dtypemap, "$TYPEMAP", "$typemap");
      Swig_error(Getfile(s), Getline(s), "Syntax error in: %s\n", dtypemap);
      Delete(dtypemap);
    }
    Replace(s, dollar_typemap, "<error in embedded typemap>", DOH_REPLACE_ANY);
    Delete(dollar_typemap);
  }
}

/* Recursion depth of replace_embedded_typemap(). Shared by all of its calls. */
private static int replace_embedded_typemap_already_substituting = 0;

/* -----------------------------------------------------------------------------
 * Swig_typemap_debug()
 *
 * Display all typemaps
 * ----------------------------------------------------------------------------- */

public static void Swig_typemap_debug() {
  int nesting_level = 2;
  Printf(stdout, "---[ typemaps ]--------------------------------------------------------------\n");
  Swig_print(typemaps, nesting_level);
  Printf(stdout, "-----------------------------------------------------------------------------\n");
}

/* -----------------------------------------------------------------------------
 * Swig_typemap_search_debug_set()
 *
 * Turn on typemap searching debug display
 * ----------------------------------------------------------------------------- */

public static void Swig_typemap_search_debug_set() {
  typemap_search_debug = 1;
}

/* -----------------------------------------------------------------------------
 * Swig_typemap_used_debug_set()
 *
 * Turn on typemaps used debug display
 * ----------------------------------------------------------------------------- */

public static void Swig_typemap_used_debug_set() {
  typemaps_used_debug = 1;
}

/* -----------------------------------------------------------------------------
 * Swig_typemap_register_debug_set()
 *
 * Turn on typemaps used debug display
 * ----------------------------------------------------------------------------- */

public static void Swig_typemap_register_debug_set() {
  typemap_register_debug = 1;
}

}
