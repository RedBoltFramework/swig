global using static Swig.cwrap_c;

namespace Swig;

/* -----------------------------------------------------------------------------
 * This file is part of SWIG, which is licensed as a whole under version 3
 * (or any later version) of the GNU General Public License. Some additional
 * terms also apply to certain portions of SWIG. The full details of the SWIG
 * license and copyrights can be found in the LICENSE and COPYRIGHT files
 * included with the SWIG source code as distributed by the SWIG developers
 * and at https://www.swig.org/legal.html.
 *
 * cwrap.c
 *
 * This file defines a variety of wrapping rules for C/C++ handling including
 * the naming of local variables, calling conventions, and so forth.
 * ----------------------------------------------------------------------------- */

// REVIEW: SwigType_*, Swig_*, cparse_* flags, Wrapper_add_localv, ParmList_is_compactdefargs, Swig_vla_is_size_parm, nextSibling, NIL, T_* type codes, Wrapper, DohIterator.item and Swig_name_decl are not in src/Swig/DOH. Check their owner classes and signatures.
public static partial class cwrap_c {

// extern int UseWrapperSuffix; // REVIEW: extern global defined in another file. Not declared here.

private static string cresult_variable_name = "result";

private static Parm nonvoid_parms(Parm p) {
  if (p != null) {
    SwigType t = Getattr(p, "type");
    if (SwigType_type(t) == T_VOID)
      return null;
  }
  return p;
}

/* -----------------------------------------------------------------------------
 * Swig_cresult_name_set()
 *
 * Change the name of the variable used to hold the return value from C/C++ wrapper functions
 * from the default "result".
 * ----------------------------------------------------------------------------- */

public static void Swig_cresult_name_set(string new_name) {
  cresult_variable_name = new_name;
}

/* -----------------------------------------------------------------------------
 * Swig_cresult_name()
 *
 * Get the name of the variable used to hold the return value from C/C++ wrapper functions
 * ----------------------------------------------------------------------------- */

public static string Swig_cresult_name() {
  return cresult_variable_name;
}

/* -----------------------------------------------------------------------------
 * Swig_cparm_name()
 *
 * Generates a name for the ith argument in an argument list
 * ----------------------------------------------------------------------------- */

public static String Swig_cparm_name(Parm p, int i) {
  String name = NewStringf("arg%d", i + 1);
  if (p != null) {
    Setattr(p, "lname", name);
  }

  return name;
}

/* -----------------------------------------------------------------------------
 * Swig_clocal()
 *
 * Creates a string that declares a C local variable type.  Converts references
 * and user defined types to pointers.
 * ----------------------------------------------------------------------------- */

private static String Swig_clocal(SwigType t, Doh name, Doh value) {
  String decl;

  decl = NewStringEmpty();

  switch (SwigType_type(t)) {
  case T_REFERENCE:
    if (value != null) {
      String lstrname = SwigType_lstr(t, name);
      String lstr = SwigType_lstr(t, null);
      Printf(decl, "%s = (%s) &%s_defvalue", lstrname, lstr, name);
      Delete(lstrname);
      Delete(lstr);
    } else {
      String lstrname = SwigType_lstr(t, name);
      Printf(decl, "%s = 0", lstrname);
      Delete(lstrname);
    }
    break;
  case T_RVALUE_REFERENCE:
    if (value != null) {
      String lstrname = SwigType_lstr(t, name);
      String lstr = SwigType_lstr(t, null);
      Printf(decl, "%s = (%s) &%s_defrvalue", lstrname, lstr, name);
      Delete(lstrname);
      Delete(lstr);
    } else {
      String lstrname = SwigType_lstr(t, name);
      Printf(decl, "%s = 0", lstrname);
      Delete(lstrname);
    }
    break;
  case T_VOID:
    break;
  case T_VARARGS:
    Printf(decl, "void *%s = 0", name);
    break;

  default:
    if (value != null) {
      String lcaststr = SwigType_lcaststr(t, value);
      String lstrn = SwigType_lstr(t, name);
      Printf(decl, "%s = %s", lstrn, lcaststr);
      Delete(lcaststr);
      Delete(lstrn);
    } else {
      String lstrname = SwigType_lstr(t, name);
      Append(decl, lstrname);
      Delete(lstrname);
    }
    break;
  }
  return decl;
}

/* -----------------------------------------------------------------------------
 * Swig_full_type()
 *
 * Returns the full type of the declaration node n, that is its "type" with the
 * declarator in its "decl" applied, so 'p.int' for 'int *p' and
 * 'q(const).f(int).p.int' for 'int *f(int) const'.
 * A node without a "type", such as a constructor, gives its "decl" alone.
 * ----------------------------------------------------------------------------- */

public static SwigType Swig_full_type(Node n) {
  SwigType type = NewString(Getattr(n, "type"));
  SwigType_push(type, Getattr(n, "decl"));
  return type;
}

/* -----------------------------------------------------------------------------
 * Swig_function_return_type()
 *
 * Returns the full return type of the function node n, that is its
 * Swig_full_type() but for the function itself and any cv or ref-qualifier
 * on a member function, so 'p.int' for 'int *f(int) const'.
 * ----------------------------------------------------------------------------- */

public static SwigType Swig_function_return_type(Node n) {
  SwigType type = Swig_full_type(n);
  Delete(SwigType_pop_function(type));
  return type;
}

/* -----------------------------------------------------------------------------
 * Swig_wrapped_var_convert()
 *
 * Converts a member variable for use in the get and set wrapper methods.
 * This function only converts user defined types to pointers.
 * ----------------------------------------------------------------------------- */

public static String Swig_wrapped_var_type(SwigType t, int varcref) {
  SwigType ty;

  if (Strstr(t, "enum $unnamed") < 0) {
    ty = Copy(t);
  } else {
    /* Change the type for unnamed enum instance variables */
    ty = NewString("int");
  }

  if (SwigType_isclass(t)) {
    if (varcref != 0) {
      if (cparse_cplusplus != 0) {
        if (!SwigType_isconst(ty))
          SwigType_add_qualifier(ty, "const");
        SwigType_add_reference(ty);
      } else {
        return Copy(ty);
      }
    } else {
      SwigType_add_pointer(ty);
    }
  }
  return ty;
}

private static String Swig_wrapped_member_var_type(SwigType t, int varcref) {
  SwigType ty;

  if (Strstr(t, "enum $unnamed") < 0) {
    ty = Copy(t);
  } else {
    /* Change the type for unnamed enum instance variables */
    ty = NewString("int");
  }
  if (SwigType_isclass(t)) {
    if (varcref != 0) {
      if (cparse_cplusplus != 0) {
        if (!SwigType_isconst(ty))
          SwigType_add_qualifier(ty, "const");
        SwigType_add_reference(ty);
      } else {
        return Copy(ty);
      }
    } else {
      SwigType_add_pointer(ty);
    }
  }
  return ty;
}

private static String Swig_wrapped_var_deref(SwigType t, Doh name, int varcref) {
  if (SwigType_isclass(t)) {
    if (varcref != 0) {
      if (cparse_cplusplus != 0) {
        return NewStringf("*%s", name);
      } else {
        return NewStringf("%s", name);
      }
    } else {
      return NewStringf("*%s", name);
    }
  } else {
    return SwigType_rcaststr(t, name);
  }
}

private static String Swig_wrapped_var_assign(SwigType t, Doh name, int varcref) {
  if (SwigType_isclass(t)) {
    if (varcref != 0) {
      return NewStringf("%s", name);
    } else {
      return NewStringf("&%s", name);
    }
  } else {
    return SwigType_lcaststr(t, name);
  }
}

/* Whether a local variable of type 'type', which is resolved, can be initialised with '= 0' in both C and C++, as a
   wrapper for C can be compiled as C++.  An enum cannot be in C++. */
private static int is_zero_initialisable(SwigType type) {
  int zero = 0;
  SwigType t = SwigType_strip_qualifiers(type);
  if (!SwigType_isenum(t)) {
    switch (SwigType_type(t)) {
    case T_BOOL:
    case T_CHAR:
    case T_SCHAR:
    case T_UCHAR:
    case T_WCHAR:
    case T_SHORT:
    case T_USHORT:
    case T_INT:
    case T_UINT:
    case T_LONG:
    case T_ULONG:
    case T_LONGLONG:
    case T_ULONGLONG:
    case T_FLOAT:
    case T_DOUBLE:
    case T_LONGDOUBLE:
      zero = 1;
      break;
    default:
      break;
    }
  }
  Delete(t);
  return zero;
}

/* -----------------------------------------------------------------------------
 * Swig_cargs()
 *
 * Emit all of the local variables for a list of parameters.  Returns the
 * number of parameters.
 * Default values for the local variables are only emitted if the compact default
 * argument behaviour is required.
 * ----------------------------------------------------------------------------- */
public static int Swig_cargs(Wrapper w, ParmList p) {
  int i = 0;
  int compactdefargs = ParmList_is_compactdefargs(p);
  ParmList parms = p;

  while (p != null) {
    String lname = Swig_cparm_name(p, i);
    SwigType pt = Getattr(p, "type");
    if ((SwigType_type(pt) != T_VOID)) {
      String local = null;
      SwigType type = SwigType_typedef_resolve_all(pt);
      /* default values only emitted if in compact default args mode */
      String pvalue = (compactdefargs != 0) ? Getattr(p, "value") : null;

      /* When using compactdefaultargs, the code generated initialises a variable via a constructor call that accepts the
       * default value as a parameter. The default constructor is not called and therefore SwigValueWrapper is not needed. */
      SwigType altty = pvalue != null ? null : SwigType_alttype(type, 0);

      int tycode = SwigType_type(type);
      if (tycode == T_REFERENCE) {
        if (pvalue != null) {
          String rvalue = SwigType_typedef_resolve_all(pvalue);
          String qvalue = SwigType_typedef_qualified(rvalue);
          String defname = NewStringf("%s_defvalue", lname);
          String str = SwigType_str(pt, defname);
          String defvalue = NewStringf("%s = %s", str, qvalue);
          Wrapper_add_localv(w, defname, defvalue, NIL);
          Delete(str);
          Delete(rvalue);
          Delete(qvalue);
          Delete(defname);
          Delete(defvalue);
        }
      } else if (tycode == T_RVALUE_REFERENCE) {
        if (pvalue != null) {
          String rvalue = SwigType_typedef_resolve_all(pvalue);
          String qvalue = SwigType_typedef_qualified(rvalue);
          String defname = NewStringf("%s_defrvalue", lname);
          String str = SwigType_str(pt, defname);
          String defvalue = NewStringf("%s = %s", str, qvalue);
          Wrapper_add_localv(w, defname, defvalue, NIL);
          Delete(str);
          Delete(rvalue);
          Delete(qvalue);
          Delete(defname);
          Delete(defvalue);
        }
      } else if (pvalue == null && ((tycode == T_POINTER) || (tycode == T_STRING) || (tycode == T_WSTRING) || (tycode == T_ARRAY))) {
        pvalue = "0";
      } else if (pvalue == null && is_zero_initialisable(type) != 0 && Swig_vla_is_size_parm(parms, p)) {
        /* A 'freearg' typemap can use the size of a C99 variable length array.  It also runs when the wrapper fails,
           which can be before the size is converted. */
        pvalue = "0";
      }
      if (altty == null) {
        local = Swig_clocal(pt, lname, pvalue);
      } else {
        local = Swig_clocal(altty, lname, pvalue);
        Delete(altty);
      }
      Wrapper_add_localv(w, lname, local, NIL);
      Delete(local);
      i++;
    }
    Delete(lname);
    p = nextSibling(p);
  }
  return i;
}

/* -----------------------------------------------------------------------------
 * Swig_cresult()
 *
 * This function generates the C code needed to set the result of a C
 * function call.
 * ----------------------------------------------------------------------------- */

public static String Swig_cresult(SwigType t, Doh name, Doh decl) {
  String fcall;

  fcall = NewStringEmpty();
  switch (SwigType_type(t)) {
  case T_VOID:
    break;
  case T_REFERENCE:
    {
      String lstr = SwigType_lstr(t, null);
      Printf(fcall, "%s = (%s) &", name, lstr);
      Delete(lstr);
    }
    break;
  case T_RVALUE_REFERENCE:
    {
      String const_lvalue_str;
      String lstr = SwigType_lstr(t, null);
      SwigType tt = Copy(t);
      SwigType resolved;
      SwigType_del_rvalue_reference(tt);
      resolved = SwigType_typedef_resolve_all(tt);
      /* A function type cannot be const qualified and a call returning an rvalue reference to a function is an lvalue already */
      if (!SwigType_isfunction(resolved)) {
        SwigType_add_qualifier(tt, "const");
      }
      SwigType_add_reference(tt);
      const_lvalue_str = SwigType_rcaststr(tt, null);

      Printf(fcall, "%s = (%s) &%s", name, lstr, const_lvalue_str);

      Delete(const_lvalue_str);
      Delete(resolved);
      Delete(tt);
      Delete(lstr);
    }
    break;
  case T_USER:
    Printf(fcall, "%s = ", name);
    break;

  default:
    /* Normal return value */
    {
      String lstr = SwigType_lstr(t, null);
      Printf(fcall, "%s = (%s)", name, lstr);
      Delete(lstr);
    }
    break;
  }

  /* Now print out function call */
  Append(fcall, decl);

  /* A sick hack */
  {
    // REVIEW: C reads the byte before the start when decl is empty. At(i) with i = -1 throws in C#.
    char c = At(Char(decl), Len(decl) - 1);
    if (!((c == ';') || (c == '}')))
      Append(fcall, ";");
  }

  return fcall;
}

/* -----------------------------------------------------------------------------
 * Swig_cfunction_call()
 *
 * Creates a string that calls a C function using the local variable rules
 * defined above.
 *
 *    name(arg0, arg1, arg2, ... argn)
 *
 * ----------------------------------------------------------------------------- */

public static String Swig_cfunction_call(Doh name, ParmList parms) {
  String func;
  int i = 0;
  int comma = 0;
  Parm p = parms;
  String nname;

  func = NewStringEmpty();
  nname = SwigType_namestr(name);

  /*
     SWIGTEMPLATEDISAMBIGUATOR is compiler dependent (swiglabels.swg),
     - SUN Studio 9 requires 'template',
     - gcc-3.4 forbids the use of 'template'.
     the rest seems not caring very much,
   */
  if (SwigType_istemplate(name)) {
    String prefix = Swig_scopename_prefix(nname);
    if (prefix == null || Len(prefix) == 0) {
      Printf(func, "%s(", nname);
    } else {
      String last = Swig_scopename_last(nname);
      Printf(func, "%s::SWIGTEMPLATEDISAMBIGUATOR %s(", prefix, last);
      Delete(last);
    }
    Delete(prefix);
  } else {
    Printf(func, "%s(", nname);
  }
  Delete(nname);

  while (p != null) {
    SwigType pt = Getattr(p, "type");
    if ((SwigType_type(pt) != T_VOID)) {
      SwigType rpt = SwigType_typedef_resolve_all(pt);
      String pname = Swig_cparm_name(p, i);
      String rcaststr = SwigType_rcaststr(rpt, pname);
      if (comma != 0)
        Append(func, ",");
      if (cparse_cplusplus != 0 && SwigType_type(rpt) == T_USER)
        Printv(func, "SWIG_STD_MOVE(*(&", rcaststr, "))", NIL);
      else
        Printv(func, rcaststr, NIL);
      Delete(rpt);
      Delete(pname);
      Delete(rcaststr);
      comma = 1;
      i++;
    }
    p = nextSibling(p);
  }
  Append(func, ")");
  return func;
}

/* -----------------------------------------------------------------------------
 * Swig_cmethod_call()
 *
 * Generates a string that calls a C++ method from a list of parameters.
 *
 *    arg0->name(arg1, arg2, arg3, ..., argn)
 *
 * self is an argument that defines how to handle the first argument. Normally,
 * it should be set to "this->".  With C++ proxy classes enabled, it could be
 * set to "(*this)->" or some similar sequence.
 * ----------------------------------------------------------------------------- */

private static String Swig_cmethod_call(Doh name, ParmList parms, Doh self, String explicit_qualifier,
                                 SwigType director_type) {
  String func, nname;
  int i = 0;
  Parm p = parms;
  SwigType pt;
  int comma = 0;

  func = NewStringEmpty();
  if (p == null)
    return func;

  if (self == null)
    self = "(this)->";
  Append(func, self);

  if (SwigType_istemplate(name) && (strncmp(Char(name), "operator ", 9) == 0)) {
    /* fix for template + operators and compilers like gcc 3.3.5 */
    String tprefix = SwigType_templateprefix(name);
    nname = tprefix;
  } else {
    nname = SwigType_namestr(name);
  }

  if (director_type != null) {
    string pname = "darg";
    String rcaststr = SwigType_rcaststr(director_type, pname);
    Replaceall(func, "this", rcaststr);
    Delete(rcaststr);
  } else {
    pt = Getattr(p, "type");

    /* If the method is invoked through a dereferenced pointer, we don't add any casts
       (needed for smart pointers).  Otherwise, we cast to the appropriate type */

    if (Strstr(func, "*this") >= 0) {
      String pname = Swig_cparm_name(p, 0);
      Replaceall(func, "this", pname);
      Delete(pname);
    } else {
      String pname = Swig_cparm_name(p, 0);
      String rcaststr = SwigType_rcaststr(pt, pname);
      Replaceall(func, "this", rcaststr);
      Delete(rcaststr);
      Delete(pname);
    }

    /*
       SWIGTEMPLATEDESIMBUAGATOR is compiler dependent (swiglabels.swg),
       - SUN Studio 9 requires 'template',
       - gcc-3.4 forbids the use of 'template' (correctly implementing the ISO C++ standard)
       the others don't seem to care,
     */
    if (SwigType_istemplate(name))
      Printf(func, "SWIGTEMPLATEDISAMBIGUATOR ");

    if (explicit_qualifier != null) {
      Printv(func, explicit_qualifier, "::", NIL);
    }
  }

  Printf(func, "%s(", nname);

  i++;
  p = nextSibling(p);
  while (p != null) {
    pt = Getattr(p, "type");
    if ((SwigType_type(pt) != T_VOID)) {
      String pname = Swig_cparm_name(p, i);
      String rcaststr = SwigType_rcaststr(pt, pname);
      if (comma != 0)
        Append(func, ",");
      if (cparse_cplusplus != 0 && SwigType_type(pt) == T_USER)
        Printv(func, "SWIG_STD_MOVE(*(&", rcaststr, "))", NIL);
      else
        Printv(func, rcaststr, NIL);
      Delete(rcaststr);
      Delete(pname);
      comma = 1;
      i++;
    }
    p = nextSibling(p);
  }
  Append(func, ")");
  Delete(nname);
  return func;
}

/* -----------------------------------------------------------------------------
 * Swig_cconstructor_call()
 *
 * Creates a string that calls a C constructor function.
 *
 *      calloc(1,sizeof(name));
 * ----------------------------------------------------------------------------- */

public static String Swig_cconstructor_call(Doh name) {
  String func;

  func = NewStringEmpty();
  Printf(func, "calloc(1, sizeof(%s))", name);
  return func;
}

/* -----------------------------------------------------------------------------
 * Swig_cppconstructor_call()
 *
 * Creates a string that calls a C function using the local variable rules
 * defined above.
 *
 *    name(arg0, arg1, arg2, ... argn)
 *
 * ----------------------------------------------------------------------------- */

private static String Swig_cppconstructor_base_call(Doh name, ParmList parms, int skip_self) {
  String func;
  String nname;
  int i = 0;
  int comma = 0;
  Parm p = parms;
  SwigType pt;
  if (skip_self != 0) {
    if (p != null)
      p = nextSibling(p);
    i++;
  }
  nname = SwigType_namestr(name);
  func = NewStringEmpty();
  Printf(func, "new %s(", nname);
  while (p != null) {
    pt = Getattr(p, "type");
    if ((SwigType_type(pt) != T_VOID)) {
      String rcaststr = null;
      String pname = null;
      if (comma != 0)
        Append(func, ",");
      if (Getattr(p, "arg:byname") == null) {
        pname = Swig_cparm_name(p, i);
        i++;
      } else {
        pname = Getattr(p, "value");
        if (pname != null)
          pname = Copy(pname);
        else
          pname = Copy(Getattr(p, "name"));
      }
      rcaststr = SwigType_rcaststr(pt, pname);
      if (cparse_cplusplus != 0 && SwigType_type(pt) == T_USER)
        Printv(func, "SWIG_STD_MOVE(*(&", rcaststr, "))", NIL);
      else
        Printv(func, rcaststr, NIL);
      Delete(rcaststr);
      comma = 1;
      Delete(pname);
    }
    p = nextSibling(p);
  }
  Append(func, ")");
  Delete(nname);
  return func;
}

public static String Swig_cppconstructor_call(Doh name, ParmList parms) {
  return Swig_cppconstructor_base_call(name, parms, 0);
}

private static String Swig_cppconstructor_nodirector_call(Doh name, ParmList parms) {
  return Swig_cppconstructor_base_call(name, parms, 1);
}

private static String Swig_cppconstructor_director_call(Doh name, ParmList parms) {
  return Swig_cppconstructor_base_call(name, parms, 0);
}

/* -----------------------------------------------------------------------------
 * recursive_flag_search()
 *
 * This function searches for the class attribute 'attr' in the class
 * 'n' or recursively in its bases.
 *
 * If you define SWIG_FAST_REC_SEARCH, the method will set the found
 * 'attr' in the target class 'n'. If not, the method will set the
 * 'noattr' one. This prevents of having to navigate the entire
 * hierarchy tree every time, so, it is an O(1) method...  or something
 * like that. However, it populates all the parsed classes with the
 * 'attr' and/or 'noattr' attributes.
 *
 * If you undefine the SWIG_FAST_REC_SEARCH no attribute will be set
 * while searching. This could be slower for large projects with very
 * large hierarchy trees... or maybe not. But it will be cleaner.
 *
 * Maybe later a swig option can be added to switch at runtime.
 *
 * ----------------------------------------------------------------------------- */

/* #define SWIG_FAST_REC_SEARCH 1 */
private static String recursive_flag_search(Node n, Doh attr, Doh noattr) {
  String f = null;
  n = Swig_methodclass(n);
  if (GetFlag(n, noattr)) {
    return null;
  }
  f = GetFlagAttr(n, attr);
  if (f != null) {
    return f;
  } else {
    List bl = Getattr(n, "bases");
    if (bl != null) {
      Iterator bi;
      for (bi = First(bl); bi.item != null; bi = Next(bi)) {
        f = recursive_flag_search(bi.item, attr, noattr);
        if (f != null) {
#if SWIG_FAST_REC_SEARCH
          SetFlagAttr(n, attr, f);
#endif
          return f;
        }
      }
    }
  }
#if SWIG_FAST_REC_SEARCH
  SetFlag(n, noattr);
#endif
  return null;
}

/* -----------------------------------------------------------------------------
 * Swig_unref_call()
 *
 * Find the "feature:unref" call, if any.
 * ----------------------------------------------------------------------------- */

public static String Swig_unref_call(Node n) {
  String unref = recursive_flag_search(n, "feature:unref", "feature:nounref");
  if (unref != null) {
    String pname = Swig_cparm_name(null, 0);
    unref = NewString(unref);
    Replaceall(unref, "$this", pname);
    Replaceall(unref, "$self", pname);
    Delete(pname);
  }
  return unref;
}

/* -----------------------------------------------------------------------------
 * Swig_ref_call()
 *
 * Find the "feature:ref" call, if any.
 * ----------------------------------------------------------------------------- */

public static String Swig_ref_call(Node n, Doh lname) {
  String @ref = recursive_flag_search(n, "feature:ref", "feature:noref");
  if (@ref != null) {
    @ref = NewString(@ref);
    Replaceall(@ref, "$this", lname);
    Replaceall(@ref, "$self", lname);
  }
  return @ref;
}

/* -----------------------------------------------------------------------------
 * Swig_cdestructor_call()
 *
 * Creates a string that calls a C destructor function.
 *
 *      free((char *) arg0);
 * ----------------------------------------------------------------------------- */

public static String Swig_cdestructor_call(Node n) {
  Node cn = Swig_methodclass(n);
  String unref = Swig_unref_call(cn);

  if (unref != null) {
    return unref;
  } else {
    String pname = Swig_cparm_name(null, 0);
    String call = NewStringf("free((char *) %s);", pname);
    Delete(pname);
    return call;
  }
}

/* -----------------------------------------------------------------------------
 * Swig_cppdestructor_call()
 *
 * Creates a string that calls a C destructor function.
 *
 *      delete arg1;
 * ----------------------------------------------------------------------------- */

public static String Swig_cppdestructor_call(Node n) {
  Node cn = Swig_methodclass(n);
  String unref = Swig_unref_call(cn);
  if (unref != null) {
    return unref;
  } else {
    String pname = Swig_cparm_name(null, 0);
    String call = NewStringf("delete %s;", pname);
    Delete(pname);
    return call;
  }
}

/* -----------------------------------------------------------------------------
 * Swig_cmemberset_call()
 *
 * Generates a string that sets the name of a member in a C++ class or C struct.
 *
 *        arg0->name = arg1
 *
 * ----------------------------------------------------------------------------- */

public static String Swig_cmemberset_call(Doh name, SwigType type, String self, int varcref) {
  String func;
  String pname0 = Swig_cparm_name(null, 0);
  String pname1 = Swig_cparm_name(null, 1);
  func = NewStringEmpty();
  if (self == null)
    self = NewString("(this)->");
  else
    self = NewString(self);
  Replaceall(self, "this", pname0);
  if (SwigType_type(type) != T_ARRAY) {
    if (Strstr(type, "enum $unnamed") < 0) {
      String dref = Swig_wrapped_var_deref(type, pname1, varcref);
      int extra_cast = 0;
      if (cparse_cplusplusout != 0) {
        /* Required for C nested structs compiled as C++ as a duplicate of the nested struct is put into the global namespace.
         * We could improve this by adding the extra casts just for nested structs rather than all structs. */
        String @base = SwigType_base(type);
        extra_cast = SwigType_isclass(@base) ? 1 : 0;
        Delete(@base);
      }
      if (extra_cast != 0) {
        String lstr;
        SwigType ptype = Copy(type);
        SwigType_add_pointer(ptype);
        lstr = SwigType_lstr(ptype, null);
        Printf(func, "if (%s) *(%s)&%s%s = %s", pname0, lstr, self, name, dref);
        Delete(lstr);
        Delete(ptype);
      } else {
        Printf(func, "if (%s) %s%s = %s", pname0, self, name, dref);
      }
      Delete(dref);
    } else {
      Printf(func, "if (%s && sizeof(int) == sizeof(%s%s)) *(int*)(void*)&(%s%s) = %s", pname0, self, name, self, name, pname1);
    }
  }
  Delete(self);
  Delete(pname0);
  Delete(pname1);
  return func;
}

/* -----------------------------------------------------------------------------
 * Swig_cmemberget_call()
 *
 * Generates a string that sets the name of a member in a C++ class or C struct.
 *
 *        arg0->name
 *
 * ----------------------------------------------------------------------------- */

public static String Swig_cmemberget_call(Doh name, SwigType t, String self, int varcref) {
  String func;
  String call;
  String pname0 = Swig_cparm_name(null, 0);
  if (self == null)
    self = NewString("(this)->");
  else
    self = NewString(self);
  Replaceall(self, "this", pname0);
  func = NewStringEmpty();
  call = Swig_wrapped_var_assign(t, "", varcref);
  Printf(func, "%s (%s%s)", call, self, name);
  Delete(self);
  Delete(call);
  Delete(pname0);
  return func;
}

/* -----------------------------------------------------------------------------
 * Swig_replace_special_variables()
 *
 * Replaces special variables with a value from the supplied node
 * ----------------------------------------------------------------------------- */
public static void Swig_replace_special_variables(Node n, Node parentnode, String code) {
  Node parentclass = parentnode;
  String overloaded = Getattr(n, "sym:overloaded");
  Replaceall(code, "$name", Getattr(n, "name"));
  Replaceall(code, "$symname", Getattr(n, "sym:name"));
  Replaceall(code, "$wrapname", Getattr(n, "wrap:name"));
  Replaceall(code, "$overname", overloaded != null ? Char(Getattr(n, "sym:overname")) : "");

  if (Strstr(code, "$decl") >= 0) {
    String decl = Swig_name_decl(n);
    Replaceall(code, "$decl", decl);
    Delete(decl);
  }
  if (Strstr(code, "$fulldecl") >= 0) {
    String fulldecl = Swig_name_fulldecl(n);
    Replaceall(code, "$fulldecl", fulldecl);
    Delete(fulldecl);
  }

  if (parentclass != null && !Equal(nodeType(parentclass), "class"))
    parentclass = null;
  if (Strstr(code, "$parentclasssymname") >= 0) {
    String parentclasssymname = null;
    if (parentclass != null)
      parentclasssymname = Getattr(parentclass, "sym:name");
    Replaceall(code, "$parentclasssymname", parentclasssymname != null ? parentclasssymname : "");
  }
  if (Strstr(code, "$parentclassname") >= 0) {
    String parentclassname = null;
    if (parentclass != null)
      parentclassname = Getattr(parentclass, "name");
    Replaceall(code, "$parentclassname", parentclassname != null ? SwigType_str(parentclassname, null) : "");
  }
}

/* -----------------------------------------------------------------------------
 * extension_code()
 *
 * Generates an extension function (a function defined in %extend)
 *
 *        return_type function_name(parms) code
 *
 * ----------------------------------------------------------------------------- */
private static String extension_code(Node n, Doh function_name, ParmList parms, SwigType return_type, Doh code, int cplusplus,
                              Doh self) {
  String parms_str = cplusplus != 0 ? ParmList_str_defaultargs(parms) : ParmList_str(parms);
  String sig = NewStringf("%s(%s)", function_name, (cplusplus != 0 || Len(parms_str) != 0) ? parms_str : "void");
  String rt_sig = SwigType_str(return_type, sig);
  String body = NewStringf("SWIGINTERN %s", rt_sig);
  Printv(body, code, "\n", NIL);
  if (Strchr(body, '$') >= 0) {
    Swig_replace_special_variables(n, parentNode(parentNode(n)), body);
    if (self != null)
      Replaceall(body, "$self", self);
  }
  Delete(parms_str);
  Delete(sig);
  Delete(rt_sig);
  return body;
}

/* -----------------------------------------------------------------------------
 * Swig_add_extension_code()
 *
 * Generates an extension function (a function defined in %extend) and
 * adds it to the "wrap:code" attribute of a node
 *
 * See also extension_code()
 *
 * ----------------------------------------------------------------------------- */
public static int Swig_add_extension_code(Node n, Doh function_name, ParmList parms, SwigType return_type, Doh code, int cplusplus,
                            Doh self) {
  String body = extension_code(n, function_name, parms, return_type, code, cplusplus, self);
  Setattr(n, "wrap:code", body);
  Delete(body);
  return SWIG_OK;
}

/* -----------------------------------------------------------------------------
 * Swig_MethodToFunction(Node *n)
 *
 * Converts a C++ method node to a function accessor function.
 * ----------------------------------------------------------------------------- */

public static int Swig_MethodToFunction(Node n, Doh nspace, String classname, int flags, SwigType director_type, int is_director) {
  String name;
  ParmList parms;
  SwigType type;
  Parm p;
  String self = null;
  int is_smart_pointer_overload = 0;
  int is_smart_pointer_const = 0;
  String qualifier = Getattr(n, "qualifier");
  String directorScope = NewString(nspace);

  Replace(directorScope, NSPACE_SEPARATOR, "_", DOH_REPLACE_ANY);

  /* If smart pointer without const overload or mutable method, change self dereferencing */
  if ((flags & CWRAP_SMART_POINTER) != 0) {
    if ((flags & CWRAP_SMART_POINTER_OVERLOAD) != 0) {
      if (SwigType_isconst(qualifier)) {
        self = NewString("(*(this))->");
        is_smart_pointer_overload = 1;
        is_smart_pointer_const = 1;
      } else if (Swig_storage_isstatic(n)) {
        String cname = Getattr(n, "extendsmartclassname") != null ? Getattr(n, "extendsmartclassname") : classname;
        String ctname = SwigType_namestr(cname);
        self = NewStringf("(*(%s const *)this)->", ctname);
        is_smart_pointer_overload = 1;
        Delete(ctname);
      } else {
        self = NewString("(*this)->");
      }
    } else {
      self = NewString("(*this)->");
    }
  }

  /* If node is a member template expansion, we don't allow added code */
  if (Getattr(n, "templatetype") != null)
    flags &= ~(CWRAP_EXTEND);

  name = Getattr(n, "name");
  parms = CopyParmList(nonvoid_parms(Getattr(n, "parms")));

  type = NewString(classname);
  if (is_smart_pointer_const != 0) {
    /* Make the smart pointer just const to call its const operator->(), as neither can be called on a volatile one */
    SwigType_add_qualifier(type, "const");
  } else if (qualifier != null) {
    SwigType_push(type, qualifier);
  }
  SwigType_add_pointer(type);
  p = NewParm(type, "self", n);
  Setattr(p, "self", "1");
  Setattr(p, "hidden", "1");
  /*
     Disable the 'this' ownership in 'self' to manage inplace
     operations like:

     A& A::operator+=(int i) { ...; return *this;}

     Here the 'self' parameter ownership needs to be disabled since
     there could be two objects sharing the same 'this' pointer: the
     input and the result one. And worse, the pointer could be deleted
     in one of the objects (input), leaving the other (output) with
     just a seg. fault to happen.

     To avoid the previous problem, use

     %feature("self:disown") *::operator+=;
     %feature("new") *::operator+=;

     These two lines just transfer the ownership of the 'this' pointer
     from the input to the output wrapping object.

     This happens in python, but may also happen in other target
     languages.
   */
  if (GetFlag(n, "feature:self:disown")) {
    Setattr(p, "wrap:disown", "1");
  }
  set_nextSibling(p, parms); // REVIEW: set_nextSibling is not in src/Swig/DOH. Check its owner class and signature.
  Delete(type);

  /* Generate action code for the access */
  if ((flags & CWRAP_EXTEND) == 0) {
    String explicit_qualifier = null;
    String call = null;
    String cres = null;
    String explicitcall_name = null;
    bool pure_virtual = Cmp(Getattr(n, "storage"), "virtual") == 0 && Cmp(Getattr(n, "value"), "0") == 0;

    /* Call the explicit method rather than allow for a polymorphic call */
    if ((flags & CWRAP_DIRECTOR_TWO_CALLS) != 0 || (flags & CWRAP_DIRECTOR_ONE_CALL) != 0) {
      String access = Getattr(n, "access");
      if (access != null && Cmp(access, "protected") == 0) {
        /* If protected access (can only be if a director method) then call the extra public accessor method (language module must provide this) */
        String explicit_qualifier_tmp = SwigType_namestr(Getattr(Getattr(parentNode(n), "typescope"), "qname"));
        explicitcall_name = NewStringf("%sSwigPublic", name);
        if (Len(directorScope) > 0)
          explicit_qualifier = NewStringf("SwigDirector_%s_%s", directorScope, explicit_qualifier_tmp);
        else
          explicit_qualifier = NewStringf("SwigDirector_%s", explicit_qualifier_tmp);
        Delete(explicit_qualifier_tmp);
      } else {
        explicit_qualifier = SwigType_namestr(Getattr(Getattr(parentNode(n), "typescope"), "qname"));
      }
    }

    if (self == null && SwigType_isrvalue_reference(Getattr(n, "refqualifier"))) {
      String memory_header = NewString("<memory>");
      Setfile(memory_header, Getfile(n));
      Setline(memory_header, Getline(n));
      Swig_fragment_emit(memory_header);
      /* Swig_cmethod_call() casts '*(this)' to the cv-qualified class, unlike '*this', so a 'const &&' method is called rather than its '&&' overload */
      self = NewString(qualifier != null ? "std::move(*(this))." : "std::move(*this).");
      Delete(memory_header);
    }

    call = Swig_cmethod_call(explicitcall_name != null ? explicitcall_name : name, p, self, explicit_qualifier, director_type);
    cres = Swig_cresult(Getattr(n, "type"), Swig_cresult_name(), call);

    if (pure_virtual && is_director != 0 && (flags & CWRAP_DIRECTOR_TWO_CALLS) != 0) {
      String qualifier_1 = SwigType_namestr(Getattr(Getattr(parentNode(n), "typescope"), "qname")); // REVIEW: C# forbids a block local with the name of an outer local. Renamed from 'qualifier'.
      Delete(cres);
      cres = NewStringf("Swig::DirectorPureVirtualException::raise(\"%s::%s\");", qualifier_1, name);
      Delete(qualifier_1);
    }

    if ((flags & CWRAP_DIRECTOR_TWO_CALLS) != 0) {
      /* Create two method calls, one to call the explicit method, the other a normal polymorphic function call */
      String cres_both_calls = NewStringf("");
      String call_extra = Swig_cmethod_call(name, p, self, null, director_type);
      String cres_extra = Swig_cresult(Getattr(n, "type"), Swig_cresult_name(), call_extra);
      Printv(cres_both_calls, "if (upcall) {\n", cres, "\n", "} else {", cres_extra, "\n}", NIL);
      Setattr(n, "wrap:action", cres_both_calls);
      Delete(cres_extra);
      Delete(call_extra);
      Delete(cres_both_calls);
    } else {
      Setattr(n, "wrap:action", cres);
    }

    Delete(explicitcall_name);
    Delete(call);
    Delete(cres);
    Delete(explicit_qualifier);
  } else {
    /* Methods with default arguments are wrapped with additional methods for each default argument,
     * however, only one extra %extend method is generated. */

    String defaultargs = Getattr(n, "defaultargs");
    String code = Getattr(n, "code");
    String cname = Getattr(n, "extendsmartclassname") != null ? Getattr(n, "extendsmartclassname") : classname;
    String membername = Swig_name_member(nspace, cname, name);
    String mangled = Swig_name_mangle_string(membername);
    int is_smart_pointer = flags & CWRAP_SMART_POINTER;

    type = Getattr(n, "type");

    /* Check if the method is overloaded.   If so, and it has code attached, we append an extra suffix
       to avoid a name-clash in the generated wrappers.  This allows overloaded methods to be defined
       in C.

       But when not using the suffix used for overloaded functions, we still need to ensure that the
       wrapper name doesn't conflict with any wrapper functions for some languages, so optionally make
       it sufficiently unique by appending a suffix similar to the one used for overloaded functions to it.
     */
    if (code != null) {
      if (Getattr(n, "sym:overloaded") != null) {
        Append(mangled, Getattr(defaultargs != null ? defaultargs : n, "sym:overname"));
      } else if (UseWrapperSuffix != 0) {
        Append(mangled, "__SWIG");
      }
    }

    /* See if there is any code that we need to emit */
    if (defaultargs == null && code != null && is_smart_pointer == 0) {
      Swig_add_extension_code(n, mangled, p, type, code, cparse_cplusplus, "self");
    }
    if (is_smart_pointer != 0) {
      int i = 0;
      Parm pp = p;
      String func = NewStringf("%s(", mangled);
      String cres;

      if (!Swig_storage_isstatic(n)) {
        String pname = Swig_cparm_name(pp, i);
        String ctname = SwigType_namestr(cname);
        String fadd = null;
        if (is_smart_pointer_overload != 0) {
          String nclassname = SwigType_namestr(classname);
          fadd = NewStringf("(%s const *)((%s const *)%s)->operator ->()", ctname, nclassname, pname);
          Delete(nclassname);
        } else {
          fadd = NewStringf("(%s*)(%s)->operator ->()", ctname, pname);
        }
        Append(func, fadd);
        Delete(ctname);
        Delete(fadd);
        Delete(pname);
        pp = nextSibling(pp);
        if (pp != null)
          Append(func, ",");
      } else {
        pp = nextSibling(pp);
      }
      ++i;
      while (pp != null) {
        SwigType pt = Getattr(pp, "type");
        if ((SwigType_type(pt) != T_VOID)) {
          String pname = Swig_cparm_name(pp, i++);
          String rcaststr = SwigType_rcaststr(pt, pname);
          Append(func, rcaststr);
          Delete(rcaststr);
          Delete(pname);
          pp = nextSibling(pp);
          if (pp != null)
            Append(func, ",");
        }
      }
      Append(func, ")");
      cres = Swig_cresult(Getattr(n, "type"), Swig_cresult_name(), func);
      Setattr(n, "wrap:action", cres);
      Delete(cres);
    } else {
      String call = Swig_cfunction_call(mangled, p);
      String cres = Swig_cresult(Getattr(n, "type"), Swig_cresult_name(), call);
      Setattr(n, "wrap:action", cres);
      Delete(call);
      Delete(cres);
    }

    Delete(membername);
    Delete(mangled);
  }
  Setattr(n, "parms", p);
  Delete(p);
  Delete(self);
  Delete(parms);
  Delete(directorScope);
  return SWIG_OK;
}

/* -----------------------------------------------------------------------------
 * Swig_methodclass()
 *
 * This function returns the class node for a given method or class.
 * ----------------------------------------------------------------------------- */

public static Node Swig_methodclass(Node n) {
  if (Equal(nodeType(n), "class"))
    return n;
  return GetFlag(n, "feature:extend") ? parentNode(parentNode(n)) : parentNode(n);
}

public static int Swig_directorclass(Node n) {
  Node classNode = Swig_methodclass(n);
  System.Diagnostics.Debug.Assert(classNode != null); // REVIEW: C assert() stays active. Debug.Assert is off in Release builds.
  return Getattr(classNode, "vtable") != null ? 1 : 0;
}

public static Node Swig_directormap(Node module, String type) {
  bool is_void = Cmp(type, "void") == 0;
  if (!is_void && module != null) {
    /* ?? follow the inheritance hierarchy? */

    String @base = SwigType_base(type);

    Node directormap = Getattr(module, "wrap:directormap");
    if (directormap != null)
      return Getattr(directormap, @base);
  }
  return null;
}

/* -----------------------------------------------------------------------------
 * Swig_ConstructorToFunction()
 *
 * This function creates a C wrapper for a C constructor function.
 * ----------------------------------------------------------------------------- */

public static int Swig_ConstructorToFunction(Node n, Doh nspace, String classname, String none_comparison, String director_ctor, int cplus,
                               int flags, String directorname) {
  ParmList directorparms;
  SwigType type;
  int use_director = Swig_directorclass(n);
  ParmList parms = CopyParmList(nonvoid_parms(Getattr(n, "parms")));
  /* Prepend the list of prefix_args (if any) */
  Parm prefix_args = Getattr(n, "director:prefix_args");
  if (prefix_args != null) {
    directorparms = ParmList_join(CopyParmList(prefix_args), CopyParmList(parms)); // REVIEW: ParmList_join and CopyParmList are not in src/Swig/DOH.
  } else
    directorparms = parms;

  type = NewString(classname);
  SwigType_add_pointer(type);

  if ((flags & CWRAP_EXTEND) != 0) {
    /* Constructors with default arguments are wrapped with additional constructor methods for each default argument,
     * however, only one extra %extend method is generated. */
    String call;
    String cres;
    String defaultargs = Getattr(n, "defaultargs");
    String code = Getattr(n, "code");
    String membername = Swig_name_construct(nspace, classname);
    String mangled = Swig_name_mangle_string(membername);

    /* Check if the constructor is overloaded.   If so, and it has code attached, we append an extra suffix
       to avoid a name-clash in the generated wrappers.  This allows overloaded constructors to be defined
       in C. */
    if (Getattr(n, "sym:overloaded") != null && code != null) {
      Append(mangled, Getattr(defaultargs != null ? defaultargs : n, "sym:overname"));
    }

    /* See if there is any code that we need to emit */
    if (defaultargs == null && code != null) {
      Swig_add_extension_code(n, mangled, parms, type, code, cparse_cplusplus, "self");
    }

    call = Swig_cfunction_call(mangled, parms);
    cres = Swig_cresult(type, Swig_cresult_name(), call);
    Setattr(n, "wrap:action", cres);
    Delete(cres);
    Delete(call);
    Delete(membername);
    Delete(mangled);
  } else {
    if (cplus != 0) {
      /* if a C++ director class exists, create it rather than the original class */
      if (use_director != 0) {
        Node parent = Swig_methodclass(n);
        int @abstract = Getattr(parent, "abstracts") != null ? 1 : 0;
        String action = NewStringEmpty();
        String tmp_none_comparison = Copy(none_comparison);
        String director_call;
        String nodirector_call;

        Replaceall(tmp_none_comparison, "$arg", "arg1");

        director_call = Swig_cppconstructor_director_call(directorname, directorparms);
        nodirector_call = prefix_args != null ? Swig_cppconstructor_director_call(classname, parms) : Swig_cppconstructor_nodirector_call(classname, parms);

        if (@abstract != 0) {
          /* whether or not the abstract class has been subclassed in python,
           * create a director instance (there's no way to create a normal
           * instance).  if any of the pure virtual methods haven't been
           * implemented in the target language, calls to those methods will
           * generate Swig::DirectorPureVirtualException exceptions.
           */
          String cres = Swig_cresult(type, Swig_cresult_name(), director_call);
          Append(action, cres);
          Delete(cres);
        } else {
          /* (scottm): The code for creating a new director is now a string
             template that gets passed in via the director_ctor argument.

             $comparison : an 'if' comparison from none_comparison
             $director_new: Call new for director class
             $nondirector_new: Call new for non-director class
           */
          String cres;
          Append(action, director_ctor);
          Replaceall(action, "$comparison", tmp_none_comparison);

          cres = Swig_cresult(type, Swig_cresult_name(), director_call);
          Replaceall(action, "$director_new", cres);
          Delete(cres);

          cres = Swig_cresult(type, Swig_cresult_name(), nodirector_call);
          Replaceall(action, "$nondirector_new", cres);
          Delete(cres);
        }
        Setattr(n, "wrap:action", action);
        Delete(tmp_none_comparison);
        Delete(action);
      } else {
        String call = Swig_cppconstructor_call(classname, parms);
        String cres = Swig_cresult(type, Swig_cresult_name(), call);
        Setattr(n, "wrap:action", cres);
        Delete(cres);
        Delete(call);
      }
    } else {
      String call = Swig_cconstructor_call(classname);
      String cres = Swig_cresult(type, Swig_cresult_name(), call);
      Setattr(n, "wrap:action", cres);
      Delete(cres);
      Delete(call);
    }
  }
  Setattr(n, "type", type);
  Setattr(n, "parms", parms);
  Delete(type);
  if (directorparms != parms)
    Delete(directorparms);
  Delete(parms);
  return SWIG_OK;
}

/* -----------------------------------------------------------------------------
 * Swig_DestructorToFunction()
 *
 * This function creates a C wrapper for a destructor function.
 * ----------------------------------------------------------------------------- */

public static int Swig_DestructorToFunction(Node n, Doh nspace, String classname, int cplus, int flags) {
  SwigType type;
  Parm p;

  type = NewString(classname);
  SwigType_add_pointer(type);
  p = NewParm(type, "self", n);
  Setattr(p, "self", "1");
  Setattr(p, "hidden", "1");
  Setattr(p, "wrap:disown", "1");
  Delete(type);
  type = NewString("void");

  if ((flags & CWRAP_EXTEND) != 0) {
    String cres;
    String call;
    String membername, mangled, code;
    membername = Swig_name_destroy(nspace, classname);
    mangled = Swig_name_mangle_string(membername);
    code = Getattr(n, "code");
    if (code != null) {
      Swig_add_extension_code(n, mangled, p, type, code, cparse_cplusplus, "self");
    }
    call = Swig_cfunction_call(mangled, p);
    cres = NewStringf("%s;", call);
    Setattr(n, "wrap:action", cres);
    Delete(membername);
    Delete(mangled);
    Delete(call);
    Delete(cres);
  } else {
    if (cplus != 0) {
      String call = Swig_cppdestructor_call(n);
      String cres = NewStringf("%s", call);
      Setattr(n, "wrap:action", cres);
      Delete(call);
      Delete(cres);
    } else {
      String call = Swig_cdestructor_call(n);
      String cres = NewStringf("%s", call);
      Setattr(n, "wrap:action", cres);
      Delete(call);
      Delete(cres);
    }
  }
  Setattr(n, "type", type);
  Setattr(n, "parms", p);
  Delete(type);
  Delete(p);
  return SWIG_OK;
}

/* -----------------------------------------------------------------------------
 * set_variable_wrapper_type()
 *
 * Replaces the type of variable n with the return type of its get or set wrapper. The type of the variable is kept in
 * "wrap:vartype" for the declaration of the variable in $fulldecl, see Swig_name_fulldecl().
 * ----------------------------------------------------------------------------- */

private static void set_variable_wrapper_type(Node n, Doh wrapper_type) {
  Setattr(n, "wrap:vartype", Getattr(n, "type"));
  Setattr(n, "type", wrapper_type);
}

/* -----------------------------------------------------------------------------
 * Swig_MembersetToFunction()
 *
 * This function creates a C wrapper for setting a structure member.
 * ----------------------------------------------------------------------------- */

public static int Swig_MembersetToFunction(Node n, String classname, int flags) {
  String name;
  ParmList parms;
  Parm p;
  SwigType t;
  SwigType ty;
  SwigType type;
  SwigType void_type = NewString("void");
  String self = null;

  int varcref = flags & CWRAP_NATURAL_VAR;

  if ((flags & CWRAP_SMART_POINTER) != 0) {
    self = NewString("(*this)->");
  }
  if ((flags & CWRAP_ALL_PROTECTED_ACCESS) != 0) {
    self = NewStringf("darg->");
  }

  name = Getattr(n, "name");
  type = Getattr(n, "type");

  t = NewString(classname);
  SwigType_add_pointer(t);
  parms = NewParm(t, "self", n);
  Setattr(parms, "self", "1");
  Setattr(parms, "hidden", "1");
  Delete(t);

  ty = Swig_wrapped_member_var_type(type, varcref);
  p = NewParm(ty, name, n);
  Setattr(parms, "hidden", "1");
  set_nextSibling(parms, p); // REVIEW: set_nextSibling, see Swig_MethodToFunction.

  /* If the type is a pointer or reference.  We mark it with a special wrap:disown attribute */
  if (SwigType_check_decl(type, "p.")) {
    Setattr(p, "wrap:disown", "1");
  }
  Delete(p);

  if ((flags & CWRAP_EXTEND) != 0) {
    String call;
    String cres;
    String code = Getattr(n, "code");

    String sname = Swig_name_set(null, name);
    String membername = Swig_name_member(null, classname, sname);
    String mangled = Swig_name_mangle_string(membername);

    if (code != null) {
      /* I don't think this ever gets run - WSF */
      Swig_add_extension_code(n, mangled, parms, void_type, code, cparse_cplusplus, "self");
    }
    call = Swig_cfunction_call(mangled, parms);
    cres = NewStringf("%s;", call);
    Setattr(n, "wrap:action", cres);

    Delete(cres);
    Delete(call);
    Delete(mangled);
    Delete(membername);
    Delete(sname);
  } else {
    String call = Swig_cmemberset_call(name, type, self, varcref);
    String cres = NewStringf("%s;", call);
    Setattr(n, "wrap:action", cres);
    Delete(call);
    Delete(cres);
  }
  set_variable_wrapper_type(n, void_type);
  Setattr(n, "parms", parms);
  Delete(parms);
  Delete(ty);
  Delete(void_type);
  Delete(self);
  return SWIG_OK;
}

/* -----------------------------------------------------------------------------
 * Swig_MembergetToFunction()
 *
 * This function creates a C wrapper for getting a structure member.
 * ----------------------------------------------------------------------------- */

public static int Swig_MembergetToFunction(Node n, String classname, int flags) {
  String name;
  ParmList parms;
  SwigType t;
  SwigType ty;
  SwigType type;
  String self = null;

  int varcref = flags & CWRAP_NATURAL_VAR;

  if ((flags & CWRAP_SMART_POINTER) != 0) {
    if (Swig_storage_isstatic(n)) {
      Node sn = Getattr(n, "cplus:staticbase");
      String @base = Getattr(sn, "name");
      self = NewStringf("%s::", @base);
    } else if ((flags & CWRAP_SMART_POINTER_OVERLOAD) != 0) {
      String nclassname = SwigType_namestr(classname);
      self = NewStringf("(*(%s const *)this)->", nclassname);
      Delete(nclassname);
    } else {
      self = NewString("(*this)->");
    }
  }
  if ((flags & CWRAP_ALL_PROTECTED_ACCESS) != 0) {
    self = NewStringf("darg->");
  }

  name = Getattr(n, "name");
  type = Getattr(n, "type");

  t = NewString(classname);
  SwigType_add_pointer(t);
  parms = NewParm(t, "self", n);
  Setattr(parms, "self", "1");
  Setattr(parms, "hidden", "1");
  Delete(t);

  ty = Swig_wrapped_member_var_type(type, varcref);
  if ((flags & CWRAP_EXTEND) != 0) {
    String call;
    String cres;
    String code = Getattr(n, "code");

    String gname = Swig_name_get(null, name);
    String membername = Swig_name_member(null, classname, gname);
    String mangled = Swig_name_mangle_string(membername);

    if (code != null) {
      /* I don't think this ever gets run - WSF */
      Swig_add_extension_code(n, mangled, parms, ty, code, cparse_cplusplus, "self");
    }
    call = Swig_cfunction_call(mangled, parms);
    cres = Swig_cresult(ty, Swig_cresult_name(), call);
    Setattr(n, "wrap:action", cres);

    Delete(cres);
    Delete(call);
    Delete(mangled);
    Delete(membername);
    Delete(gname);
  } else {
    String call = Swig_cmemberget_call(name, type, self, varcref);
    String cres = Swig_cresult(ty, Swig_cresult_name(), call);
    Setattr(n, "wrap:action", cres);
    Delete(call);
    Delete(cres);
  }
  set_variable_wrapper_type(n, ty);
  Setattr(n, "parms", parms);
  Delete(parms);
  Delete(ty);

  return SWIG_OK;
}

/* -----------------------------------------------------------------------------
 * Swig_VarsetToFunction()
 *
 * This function creates a C wrapper for setting a global variable or static member
 * variable.
 * ----------------------------------------------------------------------------- */

public static int Swig_VarsetToFunction(Node n, int flags) {
  String name, nname;
  ParmList parms;
  SwigType type, ty;

  int varcref = flags & CWRAP_NATURAL_VAR;

  name = Getattr(n, "name");
  type = Getattr(n, "type");
  nname = SwigType_namestr(name);
  ty = Swig_wrapped_var_type(type, varcref);
  parms = NewParm(ty, name, n);

  if ((flags & CWRAP_EXTEND) != 0) {
    String sname = Swig_name_set(null, name);
    String mangled = Swig_name_mangle_string(sname);
    String call = Swig_cfunction_call(mangled, parms);
    String cres = NewStringf("%s;", call);
    Setattr(n, "wrap:action", cres);
    Delete(cres);
    Delete(call);
    Delete(mangled);
    Delete(sname);
  } else {
    if (Strstr(type, "enum $unnamed") < 0) {
      String pname = Swig_cparm_name(null, 0);
      String dref = Swig_wrapped_var_deref(type, pname, varcref);
      String call = NewStringf("%s = %s;", nname, dref);
      Setattr(n, "wrap:action", call);
      Delete(call);
      Delete(dref);
      Delete(pname);
    } else {
      String pname = Swig_cparm_name(null, 0);
      String call = NewStringf("if (sizeof(int) == sizeof(%s)) *(int*)(void*)&(%s) = %s;", nname, nname, pname);
      Setattr(n, "wrap:action", call);
      Delete(pname);
      Delete(call);
    }
  }
  set_variable_wrapper_type(n, "void");
  Setattr(n, "parms", parms);
  Delete(parms);
  Delete(ty);
  Delete(nname);
  return SWIG_OK;
}

/* -----------------------------------------------------------------------------
 * Swig_VargetToFunction()
 *
 * This function creates a C wrapper for getting a global variable or static member
 * variable.
 * ----------------------------------------------------------------------------- */

public static int Swig_VargetToFunction(Node n, int flags) {
  String cres, call;
  String name;
  SwigType type;
  SwigType ty = null;

  int varcref = flags & CWRAP_NATURAL_VAR;

  name = Getattr(n, "name");
  type = Getattr(n, "type");
  ty = Swig_wrapped_var_type(type, varcref);

  if ((flags & CWRAP_EXTEND) != 0) {
    String sname = Swig_name_get(null, name);
    String mangled = Swig_name_mangle_string(sname);
    call = Swig_cfunction_call(mangled, null);
    cres = Swig_cresult(ty, Swig_cresult_name(), call);
    Setattr(n, "wrap:action", cres);
    Delete(mangled);
    Delete(sname);
  } else {
    String nname = null;
    if (Equal(nodeType(n), "constant")) {
      nname = NewStringf("(%s)", Getattr(n, "value"));
    } else {
      nname = SwigType_namestr(name);
    }
    call = Swig_wrapped_var_assign(type, nname, varcref);
    cres = Swig_cresult(ty, Swig_cresult_name(), call);
    Setattr(n, "wrap:action", cres);
    Delete(nname);
  }

  set_variable_wrapper_type(n, ty);
  Delattr(n, "parms");
  Delete(cres);
  Delete(call);
  Delete(ty);
  return SWIG_OK;
}

}
