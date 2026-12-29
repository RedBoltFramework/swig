global using static Swig.parms_c;

namespace Swig;

/* -----------------------------------------------------------------------------
 * This file is part of SWIG, which is licensed as a whole under version 3
 * (or any later version) of the GNU General Public License. Some additional
 * terms also apply to certain portions of SWIG. The full details of the SWIG
 * license and copyrights can be found in the LICENSE and COPYRIGHT files
 * included with the SWIG source code as distributed by the SWIG developers
 * and at https://www.swig.org/legal.html.
 *
 * parms.c
 *
 * Parameter list class.
 * ----------------------------------------------------------------------------- */

public static partial class parms_c {

/* ------------------------------------------------------------------------
 * NewParm()
 *
 * Create a new parameter from datatype 'type' and name 'name' copying
 * the file and line number from the Node from_node.
 * ------------------------------------------------------------------------ */

public static Parm NewParm(SwigType type, Doh name, Node from_node) {
  Parm p = NewParmWithoutFileLineInfo(type, name);
  Setfile(p, Getfile(from_node));
  Setline(p, Getline(from_node));
  return p;
}

/* ------------------------------------------------------------------------
 * NewParmWithoutFileLineInfo()
 *
 * Create a new parameter from datatype 'type' and name 'name' without any
 * file / line numbering information.
 * ------------------------------------------------------------------------ */

public static Parm NewParmWithoutFileLineInfo(SwigType type, Doh name) {
  Parm p = NewHash();
  set_nodeType(p, "parm");
  if (type != null) {
    SwigType ntype = Copy(type);
    Setattr(p, "type", ntype);
    Delete(ntype);
  }
  Setattr(p, "name", name);
  return p;
}

/* ------------------------------------------------------------------------
 * NewParmNode()
 *
 * Create a new parameter from datatype 'type' and name and symbol table as
 * well as file and line number from the 'from_node'.
 * The resulting Parm will be similar to a Node used for typemap lookups.
 * ------------------------------------------------------------------------ */

public static Parm NewParmNode(SwigType type, Node from_node) {
  Parm p = NewParm(type, Getattr(from_node, "name"), from_node);
  Setattr(p, "sym:symtab", Getattr(from_node, "sym:symtab"));
  return p;
}

/* ------------------------------------------------------------------------
 * CopyParm()
 * ------------------------------------------------------------------------ */

public static Parm CopyParm(Parm p) {
  Parm np = NewHash();
  Iterator ki;
  for (ki = First(p); ki.key != null; ki = Next(ki)) {
    if (DohIsString(ki.item)) {
      Doh c = Copy(ki.item);
      Setattr(np, ki.key, c);
      Delete(c);
    }
  }
  Setfile(np, Getfile(p));
  Setline(np, Getline(p));
  return np;
}

/* -----------------------------------------------------------------------------
 * Parm_is_template_type_parm()
 *
 * Whether template parameter 'p' is a type template parameter or a pack of them, such as 'class T' or 'typename... Ts'.
 * An unnamed non-type parameter of a dependent type, such as 'typename std::enable_if<B, int>::type = 0', is not one,
 * although it is parsed as a 'typename' parameter with a qualified name.
 * ----------------------------------------------------------------------------- */

public static bool Parm_is_template_type_parm(Parm p) {
  SwigType type = Copy(Getattr(p, "type"));
  String name = Getattr(p, "name");
  bool istype;
  if (SwigType_isvariadic(type))
    SwigType_del_variadic(type);
  istype = (Equal(type, "typename") || Equal(type, "class")) && !(name != null && Swig_scopename_check(name));
  Delete(type);
  return istype;
}

/* ------------------------------------------------------------------
 * CopyParmListMax()
 * CopyParmList()
 * ------------------------------------------------------------------ */

public static ParmList CopyParmListMax(ParmList p, int count) {
  Parm np;
  Parm pp = null;
  Parm fp = null;

  if (p == null)
    return null;

  while (p != null) {
    if (count == 0)
      break;
    np = CopyParm(p);
    if (pp != null) {
      set_nextSibling(pp, np);
      Delete(np);
    } else {
      fp = np;
    }
    pp = np;
    p = nextSibling(p);
    count--;
  }
  return fp;
}

public static ParmList CopyParmList(ParmList p) {
  return CopyParmListMax(p, -1);
}

/* -----------------------------------------------------------------------------
 * ParmList_join()
 *
 * Join two parameter lists. Appends p2 to the end of p.
 * No copies are made.
 * Returns start of joined parameter list.
 * ----------------------------------------------------------------------------- */

public static ParmList ParmList_join(ParmList p, ParmList p2) {
  Parm firstparm = p != null ? p : p2;
  Parm lastparm = null;
  while (p != null) {
    lastparm = p;
    p = nextSibling(p);
  }
  if (lastparm != null)
    set_nextSibling(lastparm, p2);

  return firstparm;
}

/* -----------------------------------------------------------------------------
 * ParmList_replace_at()
 *
 * Delete the parm at zero based 'position' in p and splice parameter list p2
 * into its place, preserving any parms that follow.  p must have at least
 * position + 1 elements, that is, the parm being replaced must exist.  p2 may
 * be NULL, in which case the parm is simply removed.
 *
 * Return beginning of the modified parameter list.
 * ----------------------------------------------------------------------------- */

public static ParmList ParmList_replace_at(ParmList p, int position, ParmList p2) {
  Parm target = ParmList_nth_parm(p, (uint)position);
  System.Diagnostics.Trace.Assert(target != null);
  p2 = ParmList_join(p2, nextSibling(target));
  if (position == 0)
    return p2;
  set_nextSibling(ParmList_nth_parm(p, (uint)(position - 1)), p2);
  return p;
}

/* -----------------------------------------------------------------------------
 * ParmList_nth_parm()
 *
 * return the nth parameter (0 based) in the parameter list
 * return NULL if there are not enough parameters in the list
 * ----------------------------------------------------------------------------- */

public static Parm ParmList_nth_parm(ParmList p, uint n) {
  while (p != null) {
    if (n == 0) {
      break;
    }
    n--;
    p = nextSibling(p);
  }
  return p;
}

/* -----------------------------------------------------------------------------
 * ParmList_find_name()
 *
 * Return the first parameter in the list named name, NULL if there is none.
 * ----------------------------------------------------------------------------- */

public static Parm ParmList_find_name(ParmList p, Doh name) {
  while (p != null) {
    String pname = Getattr(p, "name");
    if (pname != null && Equal(pname, name))
      break;
    p = nextSibling(p);
  }
  return p;
}

/* -----------------------------------------------------------------------------
 * ParmList_variadic_parm()
 *
 * Return the variadic parm (last in list if it is variadic), NULL otherwise
 * ----------------------------------------------------------------------------- */

public static Parm ParmList_variadic_parm(ParmList p) {
  Parm lastparm = null;
  while (p != null) {
    lastparm = p;
    p = nextSibling(p);
  }
  return lastparm != null && SwigType_isvariadic(Getattr(lastparm, "type")) ? lastparm : null;
}

/* -----------------------------------------------------------------------------
 * ParmList_find_variadic_parm()
 *
 * Return the first variadic parm anywhere in the list (not just at the end),
 * NULL otherwise.  If position is non-NULL, the zero based index of the parm
 * is written through it (left unchanged when no variadic is found).
 *
 * C++20 abbreviated function templates that mix an explicit variadic pack
 * with an 'auto' parm produce a templateparms list where the invented type
 * template parameter for the 'auto' sits after the pack ([dcl.fct]/19).  This
 * helper lets the matcher and expand machinery find the pack in that case.
 * ----------------------------------------------------------------------------- */

public static Parm ParmList_find_variadic_parm(ParmList p, out int position) {
  int i = 0;
  position = 0;
  while (p != null) {
    if (SwigType_isvariadic(Getattr(p, "type"))) {
              position = i;
      return p;
    }
    p = nextSibling(p);
    ++i;
  }
  return null;
}

/* -----------------------------------------------------------------------------
 * ParmList_expanded_pack()
 *
 * Return the first template parameter pack in 'packs', skipping the parms that are not packs, that the variadic type
 * 't' is an expansion of, such as the 'typename... Ts' that 'v.r.Ts' expands.  NULL if there is none.
 * ----------------------------------------------------------------------------- */

public static Parm ParmList_expanded_pack(ParmList packs, SwigType t) {
  for (; packs != null; packs = nextSibling(packs)) {
    if (SwigType_isvariadic(Getattr(packs, "type")) && SwigType_variadic_expands(t, Getattr(packs, "name")))
      return packs;
  }
  return null;
}

/* -----------------------------------------------------------------------------
 * ParmList_find_pack_expansion()
 *
 * Return the first parm in the list whose type is an expansion of the template parameter pack named 'pack', such as
 * the 'Ts &... args' of the pack 'Ts', NULL otherwise.  As for ParmList_find_variadic_parm(), the zero based index of
 * the parm is written through 'position' if it is non-NULL (left unchanged when no parm is found).
 * ----------------------------------------------------------------------------- */

public static Parm ParmList_find_pack_expansion(ParmList p, String pack, out int position) {
  int i = 0;
  position = 0;
  for (; p != null; p = nextSibling(p), ++i) {
    if (SwigType_variadic_expands(Getattr(p, "type"), pack)) {
              position = i;
      return p;
    }
  }
  return null;
}

/* -----------------------------------------------------------------------------
 * ParmList_numrequired()
 *
 * Return number of required arguments - the number of arguments excluding
 * default arguments
 * ----------------------------------------------------------------------------- */

public static int ParmList_numrequired(ParmList p) {
  int i = 0;
  while (p != null) {
    SwigType t = Getattr(p, "type");
    String value = Getattr(p, "value");
    if (value != null)
      return i;
    if (!(SwigType_type(t) == T_VOID))
      i++;
    else
      break;
    p = nextSibling(p);
  }
  return i;
}

/* -----------------------------------------------------------------------------
 * int ParmList_len()
 * ----------------------------------------------------------------------------- */

public static int ParmList_len(ParmList p) {
  int i = 0;
  while (p != null) {
    i++;
    p = nextSibling(p);
  }
  return i;
}

/* -----------------------------------------------------------------------------
 * ParmList_len_nonvariadic()
 *
 * Return the number of parms in the list that are not variadic, such as the template parameters that are not packs.
 * ----------------------------------------------------------------------------- */

public static int ParmList_len_nonvariadic(ParmList p) {
  int i = 0;
  for (; p != null; p = nextSibling(p)) {
    if (!SwigType_isvariadic(Getattr(p, "type")))
      i++;
  }
  return i;
}

/* ---------------------------------------------------------------------
 * get_empty_type()
 * ---------------------------------------------------------------------- */

private static SwigType get_empty_type() {
  return NewStringEmpty();
}

/* ---------------------------------------------------------------------
 * ParmList_str()
 *
 * Generates a string of parameters
 * ---------------------------------------------------------------------- */

public static String ParmList_str(ParmList p) {
  String @out = NewStringEmpty();
  while (p != null) {
    String type = Getattr(p, "type");
    String pstr = SwigType_str(type != null ? type : get_empty_type(), Getattr(p, "name"));
    Append(@out, pstr);
    p = nextSibling(p);
    if (p != null) {
      Append(@out, ",");
    }
    Delete(pstr);
  }
  return @out;
}

/* ---------------------------------------------------------------------
 * ParmList_str_defaultargs()
 *
 * Generates a string of parameters including default arguments
 * ---------------------------------------------------------------------- */

public static String ParmList_str_defaultargs(ParmList p) {
  String @out = NewStringEmpty();
  while (p != null) {
    String value = Getattr(p, "value");
    String type = Getattr(p, "type");
    String pstr = SwigType_str(type != null ? type : get_empty_type(), Getattr(p, "name"));
    Append(@out, pstr);
    if (value != null) {
      Printf(@out, "=%s", value);
    }
    p = nextSibling(p);
    if (p != null) {
      Append(@out, ",");
    }
    Delete(pstr);
  }
  return @out;
}

/* -----------------------------------------------------------------------------
 * ParmList_str_multibrackets()
 *
 * Generates a string of parameters including default arguments adding brackets
 * if more than one parameter
 * ----------------------------------------------------------------------------- */

public static String ParmList_str_multibrackets(ParmList p) {
  String @out;
  String parm_str = ParmList_str_defaultargs(p);
  if (ParmList_len(p) > 1)
    @out = NewStringf("(%s)", parm_str);
  else
    @out = NewStringf("%s", parm_str);
  Delete(parm_str);
  return @out;
}

/* ---------------------------------------------------------------------
 * ParmList_protostr()
 *
 * Generate a prototype string.
 * ---------------------------------------------------------------------- */

public static String ParmList_protostr(ParmList p) {
  String @out = NewStringEmpty();
  while (p != null) {
    String type = Getattr(p, "type");
    String pstr = SwigType_str(type != null ? type : get_empty_type(), null);
    Append(@out, pstr);
    p = nextSibling(p);
    if (p != null) {
      Append(@out, ",");
    }
    Delete(pstr);
  }
  return @out;
}

/* ---------------------------------------------------------------------
 * ParmList_has_defaultargs()
 *
 * Returns 1 if the parameter list passed in is has one or more default
 * arguments. Otherwise returns 0.
 * ---------------------------------------------------------------------- */

public static bool ParmList_has_defaultargs(ParmList p) {
  while (p != null) {
    if (Getattr(p, "value") != null) {
      return true;
    }
    p = nextSibling(p);
  }
  return false;
}

/* ---------------------------------------------------------------------
 * ParmList_has_varargs()
 *
 * Returns 1 if the parameter list passed in has varargs.
 * Otherwise returns 0.
 * ---------------------------------------------------------------------- */

public static bool ParmList_has_varargs(ParmList p) {
  Parm lastparm = null;
  while (p != null) {
    lastparm = p;
    p = nextSibling(p);
  }
  return lastparm != null && SwigType_isvarargs(Getattr(lastparm, "type"));
}

/* -----------------------------------------------------------------------------
 * ParmList_replace_names_positional()
 *
 * Replace each identifier in 's' naming one of the parameters in 'p' with that parameter's position as a $ variable,
 * $1 for the first parameter, $2 for the second and so on, such as 'X<(T1,p.T2)>' into 'X<($1,p.$2)>' for template
 * parameters T1 and T2.  Only the parameters before 'end' are replaced, or all of them when 'end' is 0.  An unnamed
 * parameter still takes up a position.  Nothing is done when 's' is 0.
 * ----------------------------------------------------------------------------- */

public static void ParmList_replace_names_positional(String s, ParmList p, Parm end) {
  int position = 0;
  if (s == null)
    return;
  for (; p != null && p != end; p = nextSibling(p)) {
    String name = Getattr(p, "name");
    ++position;
    if (name != null) {
      String dollar = NewStringf("$%d", position);
      Replaceid(s, name, dollar);
      Delete(dollar);
    }
  }
}

/* -----------------------------------------------------------------------------
 * ParmList_replace_expression_names_positional()
 *
 * As ParmList_replace_names_positional() but for 's', a C or C++ expression, in which the name of a member, a qualified
 * name and the text of a literal do not name a parameter, see Swig_replace_expression_identifier().  For example,
 * 'd->n > n' becomes '$1->n > $2' for the parameters 'd' and 'n'.
 * ----------------------------------------------------------------------------- */

public static void ParmList_replace_expression_names_positional(String s, ParmList p, Parm end) {
  int position = 0;
  if (s == null)
    return;
  for (; p != null && p != end; p = nextSibling(p)) {
    String name = Getattr(p, "name");
    ++position;
    if (name != null) {
      String dollar = NewStringf("$%d", position);
      Swig_replace_expression_identifier(s, name, dollar);
      Delete(dollar);
    }
  }
}

/* -----------------------------------------------------------------------------
 * ParmList_replace_positional()
 *
 * The reverse of ParmList_replace_names_positional(): replace each $ variable in 's' with the 'attribute' of the
 * parameter in 'p' at that position, $1 for the first parameter, $2 for the second and so on, such as '$1 * 2' into
 * 'arg1 * 2' for the "lname" attribute.  A $ variable for a parameter without the attribute is left alone.
 * ----------------------------------------------------------------------------- */

public static void ParmList_replace_positional(String s, ParmList p, Doh attribute) {
  int position = 0;
  for (; p != null; p = nextSibling(p)) {
    String value = Getattr(p, attribute);
    String dollar = NewStringf("$%d", ++position);
    if (value != null) {
      Replace(s, dollar, value, DOH_REPLACE_NUMBER_END);
    }
    Delete(dollar);
  }
}

/* -----------------------------------------------------------------------------
 * ParmList_find_name_in()
 *
 * Return the first parameter in 'p' that 's', a C or C++ expression, refers to by its name, such as the 'int n' of the
 * C99 variable length array size 'n * 2', but not of 'S::n', see Swig_replace_expression_identifier().  Only the
 * parameters before 'end' are searched, or all of them when 'end' is 0.  NULL if there is none.
 * ----------------------------------------------------------------------------- */

public static Parm ParmList_find_name_in(ParmList p, Parm end, Doh s) {
  for (; p != null && p != end; p = nextSibling(p)) {
    String name = Getattr(p, "name");
    if (name != null && s != null) {
      String copy = Copy(s);
      bool found = Swig_replace_expression_identifier(copy, name, "") > 0;
      Delete(copy);
      if (found) {
        return p;
      }
    }
  }
  return null;
}

}
