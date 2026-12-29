global using static Swig.typeobj_c;

namespace Swig;

using System.Collections.Generic;

/* -----------------------------------------------------------------------------
 * This file is part of SWIG, which is licensed as a whole under version 3
 * (or any later version) of the GNU General Public License. Some additional
 * terms also apply to certain portions of SWIG. The full details of the SWIG
 * license and copyrights can be found in the LICENSE and COPYRIGHT files
 * included with the SWIG source code as distributed by the SWIG developers
 * and at https://www.swig.org/legal.html.
 *
 * typeobj.c
 *
 * This file provides functions for constructing, manipulating, and testing
 * type objects.   Type objects are merely the raw low-level representation
 * of C++ types.   They do not incorporate high-level type system features
 * like typedef, namespaces, etc.
 * ----------------------------------------------------------------------------- */

/* -----------------------------------------------------------------------------
 * Synopsis
 *
 * This file provides a collection of low-level functions for constructing and
 * manipulating C++ data types.   In SWIG, C++ datatypes are encoded as simple
 * text strings.  This representation is compact, easy to debug, and easy to read.
 *
 * General idea:
 *
 * Types are represented by a base type (e.g., "int") and a collection of
 * type operators applied to the base (e.g., pointers, arrays, etc...).
 *
 * Encoding:
 *
 * Types are encoded as strings of type constructors such as follows:
 *
 *        String Encoding                 C Example
 *        ---------------                 ---------
 *        p.p.int                         int **
 *        a(300).a(400).int               int [300][400]
 *        p.q(const).char                 char const *
 *
 * All type constructors are denoted by a trailing '.':
 *
 *  'p.'                = Pointer (*)
 *  'r.'                = Reference or ref-qualifier (&)
 *  'z.'                = Rvalue reference or ref-qualifier (&&)
 *  'v.'                = Variadic (...)
 *  'a(n).'             = Array of size n  [n]
 *  'f(..,..).'         = Function with arguments  (args)
 *  'q(str).'           = Qualifier, such as const or volatile (cv-qualifier)
 *  'm(cls).'           = Pointer to member (cls::*)
 *  'auto.'             = C++20 constrained placeholder marker, paired with a
 *                        'c(<id>)' base, e.g. 'auto.c(Numeric)' for 'Numeric auto'.
 *  'c(<id>)'           = Base carrying the concept-id of a C++20
 *                        constrained 'Concept auto' placeholder.
 *
 *  The complete type representation for varargs is:
 *  'v(...)'
 *
 * The encoding follows the order that you might describe a type in words.
 * For example "p.a(200).int" is "A pointer to array of int's" and
 * "p.q(const).char" is "a pointer to a const char".
 *
 * This representation of types is fairly convenient because ordinary string
 * operations can be used for type manipulation. For example, a type could be
 * formed by combining two strings such as the following:
 *
 *        "p.p." + "a(400).int" = "p.p.a(400).int"
 *
 * For C++, typenames may be parameterized using <(...)>.  Here are some
 * examples:
 *
 *       String Encoding                  C++ Example
 *       ---------------                  ------------
 *       p.vector<(int)>                  vector<int> *
 *       r.foo<(int,p.double)>            foo<int,double *> &
 *
 * Contents of this file:
 *
 * Most of this functions in this file pertain to the low-level manipulation
 * of type objects.   There are constructor functions like this:
 *
 *       SwigType_add_pointer()
 *       SwigType_add_reference()
 *       SwigType_add_rvalue_reference()
 *       SwigType_add_variadic()
 *       SwigType_add_array()
 *
 * These are used to build new types.  There are also functions to undo these
 * operations.  For example:
 *
 *       SwigType_del_pointer()
 *       SwigType_del_reference()
 *       SwigType_del_rvalue_reference()
 *       SwigType_del_variadic()
 *       SwigType_del_array()
 *
 * In addition, there are query functions
 *
 *       SwigType_ispointer()
 *       SwigType_isreference()
 *       SwigType_isrvalue_reference()
 *       SwigType_isvariadic()
 *       SwigType_isarray()
 *
 * Finally, there are some data extraction functions that can be used to
 * extract array dimensions, template arguments, and so forth.
 *
 * It is very important for developers to realize that the functions in this
 * module do *NOT* incorporate higher-level type system features like typedef.
 * For example, you could have C code like this:
 *
 *        typedef  int  *intptr;
 *
 * In this case, a SwigType of type 'intptr' will be treated as a simple type and
 * functions like SwigType_ispointer() will evaluate as false.  It is strongly
 * advised that developers use the TypeSys_* interface to check types in a more
 * reliable manner.
 * ----------------------------------------------------------------------------- */

/* The next few functions are utility functions used in the construction and
   management of types */

public static partial class typeobj_c {

/* -----------------------------------------------------------------------------
 * static element_size()
 *
 * This utility function finds the size of a single type element in a type string.
 * Type elements are always delimited by periods, but may be nested with
 * parentheses.  A nested element is always handled as a single item.
 * Only a type constructor such as 'p.' or 'q(const).' ends at a period, so the text of a
 * template value argument such as '1.5', 's.x' or 'S{.x = 1}' is also a single item.
 *
 * Returns the integer size of the element (which can be used to extract a
 * substring, to chop the element off, or for other purposes).
 * ----------------------------------------------------------------------------- */

private static int element_size(string c) {
  int nparen;
  int s = 0;
  int ci = 0;
  int group_end = int.MinValue; /* The ')' closing a '(' that follows the first character */
  while (At(c, ci) != '\0') {
    if (At(c, ci) == '.') {
      int len = ci - s;
      if ((len == 1 && (At(c, s) == 'p' || At(c, s) == 'r' || At(c, s) == 'v' || At(c, s) == 'z')) || (len == 4 && strncmp(c.Substring(s), "auto", 4) == 0) ||
          (group_end == ci - 1 && (At(c, s) == 'a' || At(c, s) == 'f' || At(c, s) == 'm' || At(c, s) == 'q'))) {
        ci++;
        return ci - s;
      }
    } else if (At(c, ci) == '(') {
      int open = ci;
      nparen = 1;
      ci++;
      while (At(c, ci) != '\0') {
        if (At(c, ci) == '(')
          nparen++;
        if (At(c, ci) == ')') {
          nparen--;
          if (nparen == 0)
            break;
        }
        ci++;
      }
      if (open == s + 1 && At(c, ci) != '\0')
        group_end = ci;
    }
    if (At(c, ci) != '\0')
      ci++;
  }
  return ci - s;
}

/* The element after the one that 'c' points to, or 0 if that is the last element.  The '.' that ends an element is
 * found with element_size(), as a '.' can also be inside the parentheses of an element, as in the array size of
 * 'a(s.n).int'. */
private static string next_element(string c) {
  int len = element_size(c);
  return len > 0 && At(c, len - 1) == '.' ? c.Substring(len) : null;
}

/* -----------------------------------------------------------------------------
 * SwigType_del_element()
 *
 * Deletes one type element from the type.
 * ----------------------------------------------------------------------------- */

public static SwigType SwigType_del_element(SwigType t) {
  int sz = element_size(Char(t));
  Delslice(t, 0, sz);
  return t;
}

/* -----------------------------------------------------------------------------
 * SwigType_pop()
 *
 * Pop one type element off the type.
 * For example:
 *   t in:   q(const).p.Integer
 *   t out:  p.Integer
 *   result: q(const).
 * ----------------------------------------------------------------------------- */

public static SwigType SwigType_pop(SwigType t) {
  SwigType result;
  string c;
  int sz;

  c = Char(t);
  if (At(c, 0) == '\0')
    return null;

  sz = element_size(c);
  result = NewStringWithSize(c, sz);
  Delslice(t, 0, sz);
  c = Char(t);
  if (At(c, 0) == '.') {
    Delitem(t, 0);
  }
  return result;
}

/* -----------------------------------------------------------------------------
 * SwigType_last()
 *
 * Return the last element of the given (partial) type.
 * For example:
 *   t:      q(const).p.
 *   result: p.
 * ----------------------------------------------------------------------------- */

public static SwigType SwigType_last(SwigType t) {
  SwigType result;
  string c;
  string last;
  int sz = 0;

  if (t == null)
    return null;

  /* Find the last element */
  c = Char(t);
  last = null;
  while (At(c, 0) != '\0') {
    last = c;
    sz = element_size(c);
    c = c.Substring(sz);
    if (At(c, 0) == '.') {
      c = c.Substring(1);
      sz++;
    }
  }

  /* Extract the last element */
  if (last != null) {
    result = NewStringWithSize(last, sz);
  } else {
    result = null;
  }

  return result;
}

/* -----------------------------------------------------------------------------
 * SwigType_parm()
 *
 * Returns the parameter of an operator as a string
 * ----------------------------------------------------------------------------- */

public static String SwigType_parm(SwigType t) {
  int start;
  int c = 0;
  int nparens = 0;
  string s = Char(t);

  while (At(s, c) != '\0' && (At(s, c) != '(') && (At(s, c) != '.'))
    c++;
  if (At(s, c) == '\0' || (At(s, c) == '.'))
    return null;
  c++;
  start = c;
  while (At(s, c) != '\0') {
    if (At(s, c) == ')') {
      if (nparens == 0)
        break;
      nparens--;
    } else if (At(s, c) == '(') {
      nparens++;
    }
    c++;
  }
  return NewStringWithSize(s.Substring(start), c - start);
}

/* -----------------------------------------------------------------------------
 * SwigType_split()
 *
 * Splits a type into its component parts and returns a list of string.
 * The component parts of SwigType are split by '.'.
 * ----------------------------------------------------------------------------- */

public static List SwigType_split(SwigType t) {
  String item;
  List list;
  string c;
  int len;

  c = Char(t);
  list = NewList();
  while (At(c, 0) != '\0') {
    len = element_size(c);
    item = NewStringWithSize(c, len);
    Append(list, item);
    Delete(item);
    c = c.Substring(len);
    if (At(c, 0) == '.')
      c = c.Substring(1);
  }
  return list;
}

/* -----------------------------------------------------------------------------
 * SwigType_parmlist()
 *
 * Splits a comma separated list of SwigType * parameters into its component parts
 * The input is expected to contain the parameter list within () brackets
 * Returns 0 if no argument list in the input, ie there are no round brackets ()
 * Returns an empty List if there are no parameters in the () brackets
 * For example:
 *
 *     Foo(std::string,p.f().Bar<(int,double)>)
 *
 * returns 2 SwigType * elements in the list:
 *    std::string
 *    p.f().Bar<(int,double)>
 * ----------------------------------------------------------------------------- */

public static List SwigType_parmlist(SwigType p) {
  String item = null;
  List list;
  string c;
  string itemstart;
  int size;

  System.Diagnostics.Trace.Assert(p != null);
  c = Char(p);
  while (At(c, 0) != '\0' && (At(c, 0) != '(') && (At(c, 0) != '.'))
    c = c.Substring(1);
  if (At(c, 0) == '\0')
    return null;
  System.Diagnostics.Trace.Assert(At(c, 0) != '.'); /* p is expected to contain sub elements of a type */
  c = c.Substring(1);
  list = NewList();
  itemstart = c;
  while (At(c, 0) != '\0') {
    if (At(c, 0) == ',') {
      size = itemstart.Length - c.Length;
      item = NewStringWithSize(itemstart, size);
      Append(list, item);
      Delete(item);
      itemstart = c.Substring(1);
    } else if (At(c, 0) == '(') {
      int nparens = 1;
      c = c.Substring(1);
      while (At(c, 0) != '\0') {
        if (At(c, 0) == '(')
          nparens++;
        if (At(c, 0) == ')') {
          nparens--;
          if (nparens == 0)
            break;
        }
        c = c.Substring(1);
      }
    } else if (At(c, 0) == ')') {
      break;
    }
    if (At(c, 0) != '\0')
      c = c.Substring(1);
  }
  size = itemstart.Length - c.Length;
  if (size > 0) {
    item = NewStringWithSize(itemstart, size);
    Append(list, item);
  }
  Delete(item);
  return list;
}

/* -----------------------------------------------------------------------------
 *                                 Pointers
 *
 * SwigType_add_pointer()
 * SwigType_del_pointer()
 * SwigType_ispointer()
 *
 * Add, remove, and test if a type is a pointer.  The deletion and query
 * functions take into account qualifiers (if any).
 * ----------------------------------------------------------------------------- */

public static SwigType SwigType_add_pointer(SwigType t) {
  Insert(t, 0, "p.");
  return t;
}

public static SwigType SwigType_del_pointer(SwigType t) {
  string c;
  int skip = 0;
  c = Char(t);
  /* Skip qualifiers, if any */
  if (strncmp(c, "q(", 2) == 0) {
    skip = strchr(c, '.');
    System.Diagnostics.Trace.Assert(skip >= 0);
    skip++;
    c = c.Substring(skip);
  }
  if (strncmp(c, "p.", 2) != 0) {
    Printf(stderr, "Internal error: SwigType_del_pointer applied to non-pointer type %s.\n", t);
    Exit(EXIT_FAILURE);
  }
  Delslice(t, 0, skip + 2);
  return t;
}

public static bool SwigType_ispointer(SwigType t) {
  string c;
  if (t == null)
    return false;
  c = Char(t);
  /* Skip qualifiers, if any */
  if (strncmp(c, "q(", 2) == 0) {
    int i = strchr(c, '.');
    if (i < 0)
      return false;
    c = c.Substring(i + 1);
  }
  if (strncmp(c, "p.", 2) == 0) {
    return true;
  }
  return false;
}

/* -----------------------------------------------------------------------------
 *                                 References
 *
 * SwigType_add_reference()
 * SwigType_del_reference()
 * SwigType_isreference()
 *
 * Add, remove, and test if a type is a reference.  The deletion and query
 * functions take into account qualifiers (if any).
 * SwigType_del_reference() requires a reference, SwigType_remove_reference() removes either kind if there is one.
 * ----------------------------------------------------------------------------- */

public static SwigType SwigType_add_reference(SwigType t) {
  Insert(t, 0, "r.");
  return t;
}

public static SwigType SwigType_del_reference(SwigType t) {
  string c = Char(t);
  if (strncmp(c, "r.", 2) != 0) {
    Printf(stderr, "Internal error: SwigType_del_reference applied to non-reference type %s.\n", t);
    Exit(EXIT_FAILURE);
  }
  Delslice(t, 0, 2);
  return t;
}

public static bool SwigType_isreference(SwigType t) {
  string c;
  if (t == null)
    return false;
  c = Char(t);
  if (strncmp(c, "r.", 2) == 0) {
    return true;
  }
  return false;
}

/* -----------------------------------------------------------------------------
 *                                 Rvalue References
 *
 * SwigType_add_rvalue_reference()
 * SwigType_del_rvalue_reference()
 * SwigType_isrvalue_reference()
 *
 * Add, remove, and test if a type is a rvalue reference.  The deletion and query
 * functions take into account qualifiers (if any).
 * SwigType_del_rvalue_reference() requires one, SwigType_remove_reference() removes either kind if there is one.
 * ----------------------------------------------------------------------------- */

public static SwigType SwigType_add_rvalue_reference(SwigType t) {
  Insert(t, 0, "z.");
  return t;
}

public static SwigType SwigType_del_rvalue_reference(SwigType t) {
  string c = Char(t);
  if (strncmp(c, "z.", 2) != 0) {
    Printf(stderr, "Internal error: SwigType_del_rvalue_reference() applied to non-rvalue-reference type %s.\n", t);
    Exit(EXIT_FAILURE);
  }
  Delslice(t, 0, 2);
  return t;
}

public static bool SwigType_isrvalue_reference(SwigType t) {
  string c;
  if (t == null)
    return false;
  c = Char(t);
  if (strncmp(c, "z.", 2) == 0) {
    return true;
  }
  return false;
}

/* -----------------------------------------------------------------------------
 *                                 Variadic
 *
 * SwigType_add_variadic()
 * SwigType_del_variadic()
 * SwigType_isvariadic()
 *
 * Add, remove, and test if a type is a variadic.  The deletion and query
 * functions take into account qualifiers (if any).
 * ----------------------------------------------------------------------------- */

public static SwigType SwigType_add_variadic(SwigType t) {
  Insert(t, 0, "v.");
  return t;
}

public static SwigType SwigType_del_variadic(SwigType t) {
  string c = Char(t);
  if (strncmp(c, "v.", 2) != 0) {
    Printf(stderr, "Internal error: SwigType_del_variadic applied to non-variadic type %s.\n", t);
    Exit(EXIT_FAILURE);
  }
  Delslice(t, 0, 2);
  return t;
}

public static bool SwigType_isvariadic(SwigType t) {
  string c;
  if (t == null)
    return false;
  c = Char(t);
  if (strncmp(c, "v.", 2) == 0) {
    return true;
  }
  return false;
}

/* -----------------------------------------------------------------------------
 *                                  Qualifiers
 *
 * SwigType_add_qualifier()
 * SwigType_del_qualifier()
 * SwigType_is_qualifier()
 *
 * Adds type qualifiers like "const" and "volatile".   When multiple qualifiers
 * are added to a type, they are combined together into a single qualifier.
 * Repeated qualifications have no effect.  Moreover, the order of qualifications
 * is alphabetical---meaning that "const volatile" and "volatile const" are
 * stored in exactly the same way as "q(const volatile)".
 * 'qual' can be a list of multiple qualifiers in any order, separated by spaces.
 * SwigType_del_qualifier() requires a qualifier, SwigType_remove_qualifier() removes the top level ones if there are
 * any and SwigType_strip_qualifiers() those at every level.
 * ----------------------------------------------------------------------------- */

public static SwigType SwigType_add_qualifier(SwigType t, Doh qual) {
  List qlist;
  String allq, newq;
  int i, sz;
  string cqprev = null;
  string c = Char(t);
  string cqual = Char(qual);

  /* if 't' has no qualifiers and 'qual' is a single qualifier, simply add it */
  if ((strncmp(c, "q(", 2) != 0) && (strchr(cqual, ' ') < 0)) {
    String temp = NewStringf("q(%s).", cqual);
    Insert(t, 0, temp);
    Delete(temp);
    return t;
  }

  /* create string of all qualifiers */
  if (strncmp(c, "q(", 2) == 0) {
    allq = SwigType_parm(t);
    Append(allq, " ");
    SwigType_del_element(t); /* delete old qualifier list from 't' */
  } else {
    allq = NewStringEmpty();
  }
  Append(allq, qual);

  /* create list of all qualifiers from string */
  qlist = Split(allq, ' ', int.MaxValue);
  Delete(allq);

  /* sort in alphabetical order */
  SortList(qlist, Strcmp);

  /* create new qualifier string from unique elements of list */
  sz = Len(qlist);
  newq = NewString("q(");
  for (i = 0; i < sz; ++i) {
    String q = Getitem(qlist, i);
    string cq = Char(q);
    if (cqprev == null || strcmp(cqprev, cq) != 0) {
      if (i > 0) {
        Append(newq, " ");
      }
      Append(newq, q);
      cqprev = cq;
    }
  }
  Append(newq, ").");
  Delete(qlist);

  /* replace qualifier string with new one */
  Insert(t, 0, newq);
  Delete(newq);
  return t;
}

public static SwigType SwigType_del_qualifier(SwigType t) {
  string c = Char(t);
  int check = strncmp(c, "q(", 2);
  System.Diagnostics.Trace.Assert(check == 0);
  Delslice(t, 0, element_size(c));
  return t;
}

public static bool SwigType_isqualifier(SwigType t) {
  string c;
  if (t == null)
    return false;
  c = Char(t);
  if (strncmp(c, "q(", 2) == 0) {
    return true;
  }
  return false;
}

/* -----------------------------------------------------------------------------
 *                    Top level reference and cv-qualifiers
 *
 * SwigType_isanyreference()
 * SwigType_remove_reference()
 * SwigType_remove_qualifier()
 * SwigType_remove_qualifier_reference()
 *
 * Counterparts of std::is_reference, std::remove_reference, std::remove_cv and
 * std::remove_cvref.  Each remove function modifies t in place and returns it.
 * Unlike SwigType_del_reference() and SwigType_del_qualifier(), t need not have
 * the element being removed.  SwigType_strip_qualifiers() removes the qualifiers
 * at every level instead of the top level ones.
 * ----------------------------------------------------------------------------- */

/* -----------------------------------------------------------------------------
 * SwigType_isanyreference()
 *
 * Returns 1 if t is an lvalue or an rvalue reference, which SwigType_isreference()
 * and SwigType_isrvalue_reference() each test for one of.
 * ----------------------------------------------------------------------------- */

public static bool SwigType_isanyreference(SwigType t) {
  return SwigType_isreference(t) || SwigType_isrvalue_reference(t);
}

/* -----------------------------------------------------------------------------
 * SwigType_remove_reference()
 *
 * Removes a top level lvalue or rvalue reference from t, if it has one.
 * ----------------------------------------------------------------------------- */

public static SwigType SwigType_remove_reference(SwigType t) {
  if (SwigType_isanyreference(t))
    Delete(SwigType_pop(t));
  return t;
}

/* -----------------------------------------------------------------------------
 * SwigType_remove_qualifier()
 *
 * Removes all top level cv-qualifiers from t, so 'q(const).q(volatile).int'
 * becomes 'int'.  Qualifiers under a pointer or reference are kept.
 * ----------------------------------------------------------------------------- */

public static SwigType SwigType_remove_qualifier(SwigType t) {
  while (SwigType_isqualifier(t))
    Delete(SwigType_pop(t));
  return t;
}

/* -----------------------------------------------------------------------------
 * SwigType_remove_qualifier_reference()
 *
 * Removes a top level reference from t and then the top level cv-qualifiers of
 * the type referred to, so 'r.q(const).int' becomes 'int'.
 * ----------------------------------------------------------------------------- */

public static SwigType SwigType_remove_qualifier_reference(SwigType t) {
  return SwigType_remove_qualifier(SwigType_remove_reference(t));
}

/* -----------------------------------------------------------------------------
 *                                Function Pointers
 * ----------------------------------------------------------------------------- */

/* -----------------------------------------------------------------------------
 * SwigType_isfunctionpointer()
 *
 * Returns 1 if t is a pointer to a function, which can have qualifiers, as in 'p.q(noexcept).f(int).int'.
 * ----------------------------------------------------------------------------- */

public static bool SwigType_isfunctionpointer(SwigType t) {
  string c;
  if (t == null)
    return false;
  c = Char(t);
  if (strncmp(c, "p.", 2) != 0)
    return false;
  c = c.Substring(2);
  if (strncmp(c, "q(", 2) == 0) {
    /* Skip over the qualifiers of the function */
    int i = strchr(c, '.');
    if (i < 0)
      return false;
    c = c.Substring(i + 1);
  }
  return strncmp(c, "f(", 2) == 0;
}

/* -----------------------------------------------------------------------------
 * SwigType_functionpointer_decompose
 *
 * Decompose the function pointer into the parameter list and the return type
 * t - input and on completion contains the return type
 * returns the function's parameters
 * Any qualifiers of the function, such as 'noexcept', are dropped.
 * ----------------------------------------------------------------------------- */

public static SwigType SwigType_functionpointer_decompose(SwigType t) {
  SwigType p;
  System.Diagnostics.Trace.Assert(SwigType_isfunctionpointer(t));
  p = SwigType_pop(t);
  Delete(p);
  if (SwigType_isqualifier(t))
    Delete(SwigType_pop(t));
  p = SwigType_pop(t);
  return p;
}

/* -----------------------------------------------------------------------------
 *                                Member Pointers
 *
 * SwigType_add_memberpointer()
 * SwigType_del_memberpointer()
 * SwigType_ismemberpointer()
 *
 * Add, remove, and test for C++ pointer to members.
 * ----------------------------------------------------------------------------- */

public static SwigType SwigType_add_memberpointer(SwigType t, Doh name) {
  String temp = NewStringf("m(%s).", name);
  Insert(t, 0, temp);
  Delete(temp);
  return t;
}

public static SwigType SwigType_del_memberpointer(SwigType t) {
  string c = Char(t);
  int check = strncmp(c, "m(", 2);
  System.Diagnostics.Trace.Assert(check == 0);
  Delslice(t, 0, element_size(c));
  return t;
}

public static bool SwigType_ismemberpointer(SwigType t) {
  string c;
  if (t == null)
    return false;
  c = Char(t);
  if (strncmp(c, "m(", 2) == 0) {
    return true;
  }
  return false;
}

/* -----------------------------------------------------------------------------
 *                                    Arrays
 *
 * SwigType_add_array()
 * SwigType_del_array()
 * SwigType_isarray()
 * SwigType_isarray_vla()
 *
 * Utility functions:
 *
 * SwigType_array_ndim()        - Calculate number of array dimensions.
 * SwigType_array_getdim()      - Get array dimension
 * SwigType_array_setdim()      - Set array dimension
 * SwigType_array_type()        - Return array type
 * SwigType_pop_arrays()        - Remove all arrays
 * SwigType_pop_to_array()      - Remove the pointer or reference to an array
 * ----------------------------------------------------------------------------- */

public static SwigType SwigType_add_array(SwigType t, Doh size) {
  String temp = NewString("a(");
  Append(temp, size);
  Append(temp, ").");
  Insert(t, 0, temp);
  Delete(temp);
  return t;
}

public static SwigType SwigType_del_array(SwigType t) {
  string c = Char(t);
  if (strncmp(c, "a(", 2) != 0) {
    Printf(stderr, "Internal error: SwigType_del_array() applied to non-array type %s.\n", t);
    Exit(EXIT_FAILURE);
  }
  Delslice(t, 0, element_size(c));
  return t;
}

public static bool SwigType_isarray(SwigType t) {
  string c;
  if (t == null)
    return false;
  c = Char(t);
  if (strncmp(c, "a(", 2) == 0) {
    return true;
  }
  return false;
}

/* Return whether the type is an array with '*' as the size of one of its dimensions, the type of a typemap written for a
 * C99 variable length array parameter, such as 'a(*).int' or 'a(3).a(*).double' */
public static bool SwigType_isarray_vla(SwigType t) {
  bool vla = false;
  int ndim = SwigType_array_ndim(t);
  int i;
  for (i = 0; i < ndim && !vla; i++) {
    String dim = SwigType_array_getdim(t, i);
    vla = Equal(dim, "*");
    Delete(dim);
  }
  return vla;
}

/*
 * SwigType_prefix_is_simple_1D_array
 *
 * Determine if the type is a 1D array type that is treated as a pointer within SWIG
 * eg Foo[], Foo[3] return true, but Foo[3][3], Foo*[], Foo*[3], Foo**[] return false
 */
public static bool SwigType_prefix_is_simple_1D_array(SwigType t) {
  string c = Char(t);

  if (c != null && (strncmp(c, "a(", 2) == 0)) {
    c = next_element(c);
    if (c != null)
      return At(c, 0) == '\0';
  }
  return false;
}

/* Remove all arrays */
public static SwigType SwigType_pop_arrays(SwigType t) {
  String ta;
  System.Diagnostics.Trace.Assert(SwigType_isarray(t));
  ta = NewStringEmpty();
  while (SwigType_isarray(t)) {
    SwigType td = SwigType_pop(t);
    Append(ta, td);
    Delete(td);
  }
  return ta;
}

/* Remove the pointer, reference or rvalue reference that t is to an array, so that t is the array, and return the element
 * removed for the caller to push back.  Return 0, leaving t unchanged, when t is not a pointer or reference to an array.
 * A pointer that is itself qualified, as in 'q(const).p.a(4).int', is not looked through. */
public static SwigType SwigType_pop_to_array(SwigType t) {
  SwigType ptr_or_ref;
  if (!SwigType_ispointer(t) && !SwigType_isanyreference(t))
    return null;
  ptr_or_ref = SwigType_pop(t);
  if (!SwigType_isarray(t)) {
    SwigType_push(t, ptr_or_ref);
    Delete(ptr_or_ref);
    ptr_or_ref = null;
  }
  return ptr_or_ref;
}

/* Return number of array dimensions */
public static int SwigType_array_ndim(SwigType t) {
  int ndim = 0;
  string c = Char(t);

  while (c != null && (strncmp(c, "a(", 2) == 0)) {
    c = next_element(c);
    if (c != null) {
      ndim++;
    }
  }
  return ndim;
}

/* Get nth array dimension */
public static String SwigType_array_getdim(SwigType t, int n) {
  string c = Char(t);
  while (c != null && (strncmp(c, "a(", 2) == 0) && (n > 0)) {
    c = next_element(c);
    if (c != null) {
      n--;
    }
  }
  if (n == 0) {
    String dim = SwigType_parm(c);
    if (SwigType_istemplate(dim)) {
      String ndim = SwigType_namestr(dim);
      Delete(dim);
      dim = ndim;
    }

    return dim;
  }

  return null;
}

/* Replace nth array dimension */
public static void SwigType_array_setdim(SwigType t, int n, Doh rep) {
  String result = null;
  string start;
  string c = Char(t);

  start = c;
  if (strncmp(c, "a(", 2) != 0) {
    Printf(stderr, "Internal error: SwigType_array_type applied to non-array type %s.\n", t);
    Exit(EXIT_FAILURE);
  }

  while (c != null && (strncmp(c, "a(", 2) == 0) && (n > 0)) {
    c = next_element(c);
    if (c != null) {
      n--;
    }
  }
  if (n == 0) {
    /* C writes a NUL at 'c' in place. Here the prefix of 'start' before 'c' is copied instead. */
    result = NewString(start.Substring(0, start.Length - c.Length));
    Printf(result, "a(%s)", rep);
    /* The rest of the type, from the '.' that ends the replaced dimension */
    Append(result, c.Substring(element_size(c) - 1));
  }
  Clear(t);
  Append(t, result);
  Delete(result);
}

/* Return base type of an array */
public static SwigType SwigType_array_type(SwigType ty) {
  SwigType t;
  t = Copy(ty);
  while (SwigType_isarray(t)) {
    Delete(SwigType_pop(t));
  }
  return t;
}

/* -----------------------------------------------------------------------------
 *                                    Functions
 *
 * SwigType_add_function()
 * SwigType_function_parms_only()
 * SwigType_isfunction()
 * SwigType_pop_function()
 *
 * Add, remove, and test for function types.
 * ----------------------------------------------------------------------------- */

/* -----------------------------------------------------------------------------
 * SwigType_function_parms_only()
 *
 * Creates a comma separated list of SwigType strings from parms
 * ----------------------------------------------------------------------------- */

public static SwigType SwigType_function_parms_only(ParmList parms) {
  Parm p;
  SwigType t = NewString("");
  for (p = parms; p != null; p = nextSibling(p)) {
    if (p != parms)
      Putc(',', t);
    Append(t, Getattr(p, "type"));
  }
  return t;
}

/* -----------------------------------------------------------------------------
 * SwigType_add_function()
 *
 * Returns the function type, t, constructed from the parameters, parms
 * ----------------------------------------------------------------------------- */

public static SwigType SwigType_add_function(SwigType t, ParmList parms) {
  SwigType fparms = SwigType_function_parms_only(parms);
  Insert(fparms, 0, "f(");
  Append(fparms, ").");
  Insert(t, 0, fparms);
  Delete(fparms);
  return t;
}

/* -----------------------------------------------------------------------------
 * SwigType_pop_function()
 *
 * Pop and return the function from the input type leaving the function's return
 * type, if any.
 * For example:
 *   t in:   q(const).f().p.
 *   t out:  p.
 *   result: q(const).f().
 * ----------------------------------------------------------------------------- */

public static SwigType SwigType_pop_function(SwigType t) {
  SwigType f = null;
  SwigType g = null;
  string c = Char(t);
  if (strncmp(c, "r.", 2) == 0 || strncmp(c, "z.", 2) == 0) {
    /* Remove ref-qualifier */
    f = SwigType_pop(t);
    c = Char(t);
  }
  if (strncmp(c, "q(", 2) == 0) {
    /* Remove cv-qualifier */
    String qual = SwigType_pop(t);
    if (f != null) {
      SwigType_push(qual, f);
      Delete(f);
    }
    f = qual;
    c = Char(t);
  }
  if (strncmp(c, "f(", 2) != 0) {
    Printf(stderr, "Internal error. SwigType_pop_function applied to non-function type %s.\n", t);
    Exit(EXIT_FAILURE);
  }
  g = SwigType_pop(t);
  if (f != null)
    SwigType_push(g, f);
  Delete(f);
  return g;
}

/* -----------------------------------------------------------------------------
 * SwigType_pop_function_qualifiers()
 *
 * Pop and return the function qualifiers from the input type leaving the rest of
 * function declaration. Returns NULL if no qualifiers.
 * For example:
 *   t in:   r.q(const).f().p.
 *   t out:  f().p.
 *   result: r.q(const)
 * ----------------------------------------------------------------------------- */

public static SwigType SwigType_pop_function_qualifiers(SwigType t) {
  SwigType qualifiers = null;
  string c = Char(t);
  if (strncmp(c, "r.", 2) == 0 || strncmp(c, "z.", 2) == 0) {
    /* Remove ref-qualifier */
    String qual = SwigType_pop(t);
    qualifiers = qual;
    c = Char(t);
  }
  if (strncmp(c, "q(", 2) == 0) {
    /* Remove cv-qualifier */
    String qual = SwigType_pop(t);
    if (qualifiers != null) {
      SwigType_push(qual, qualifiers);
      Delete(qualifiers);
    }
    qualifiers = qual;
  }
  System.Diagnostics.Trace.Assert(Strncmp(t, "f(", 2) == 0);

  return qualifiers;
}

/* -----------------------------------------------------------------------------
 * SwigType_replace_function_parms()
 *
 * Replace the parameter list of the function type t with parms, keeping the cv-qualifier and ref-qualifier of a
 * member function and everything after the parameter list.  Returns t.
 * For example, with parms (double):
 *   t in:   r.q(const).f(int,int).p.
 *   t out:  r.q(const).f(double).p.
 * ----------------------------------------------------------------------------- */

public static SwigType SwigType_replace_function_parms(SwigType t, ParmList parms) {
  SwigType function = SwigType_pop_function(t);
  SwigType qualifiers = SwigType_pop_function_qualifiers(function);
  SwigType_add_function(t, parms);
  SwigType_push(t, qualifiers);
  Delete(qualifiers);
  Delete(function);
  return t;
}

public static bool SwigType_isfunction(SwigType t) {
  string c;
  if (t == null) {
    return false;
  }
  c = Char(t);
  if (strncmp(c, "r.", 2) == 0 || strncmp(c, "z.", 2) == 0) {
    /* Might be a function with a ref-qualifier, skip over */
    c = c.Substring(2);
    if (At(c, 0) == '\0')
      return false;
  }
  if (strncmp(c, "q(", 2) == 0) {
    /* Might be a function with a cv-qualifier, skip over */
    int i = strchr(c, '.');
    if (i >= 0)
      c = c.Substring(i + 1);
    else
      return false;
  }
  if (strncmp(c, "f(", 2) == 0) {
    return true;
  }
  return false;
}

/* Create a list of parameters from the type t, using the file_line_node Node for
 * file and line numbering for the parameters */
public static ParmList SwigType_function_parms(SwigType t, Node file_line_node) {
  List l = SwigType_parmlist(t);
  Hash p, pp = null, firstp = null;
  Iterator o;

  for (o = First(l); o.item != null; o = Next(o)) {
    p = file_line_node != null ? NewParm(o.item, null, file_line_node) : NewParmWithoutFileLineInfo(o.item, null);
    if (firstp == null)
      firstp = p;
    if (pp != null) {
      set_nextSibling(pp, p);
      Delete(p);
    }
    pp = p;
  }
  Delete(l);
  return firstp;
}

public static bool SwigType_isvarargs(SwigType t) {
  if (Strcmp(t, "v(...)") == 0)
    return true;
  return false;
}

/* -----------------------------------------------------------------------------
 *                                    Templates
 *
 * SwigType_add_template()
 *
 * Template handling.
 * ----------------------------------------------------------------------------- */

/* -----------------------------------------------------------------------------
 * SwigType_add_template()
 *
 * Adds a template to a type.   This template is encoded in the SWIG type
 * mechanism and produces a string like this:
 *
 *  vector<int *> ----> "vector<(p.int)>"
 * ----------------------------------------------------------------------------- */

public static SwigType SwigType_add_template(SwigType t, ParmList parms) {
  Parm p;

  Append(t, "<(");
  for (p = parms; p != null; p = nextSibling(p)) {
    String v;
    if (Getattr(p, "default") != null)
      continue;
    if (p != parms)
      Append(t, ",");
    v = Getattr(p, "value");
    if (v != null) {
      Append(t, v);
    } else {
      Append(t, Getattr(p, "type"));
    }
  }
  Append(t, ")>");
  return t;
}

/* -----------------------------------------------------------------------------
 * SwigType_templateprefix()
 *
 * Returns the prefix before the first template definition.
 * Returns the type unmodified if not a template.
 * For example:
 *
 *     Foo<(p.int)>::bar  =>  Foo
 *     r.q(const).Foo<(p.int)>::bar => r.q(const).Foo
 *     Foo => Foo
 * ----------------------------------------------------------------------------- */

public static String SwigType_templateprefix(SwigType t) {
  string s = Char(t);
  int c = Strstr(t, "<(");
  return c >= 0 ? NewStringWithSize(s, c) : NewString(s);
}

/* -----------------------------------------------------------------------------
 * SwigType_templatesuffix()
 *
 * Returns text after a template substitution.  Used to handle scope names
 * for example:
 *
 *        Foo<(p.int)>::bar
 *
 * returns "::bar"
 * ----------------------------------------------------------------------------- */

public static String SwigType_templatesuffix(SwigType t) {
  string s = Char(t);
  int c = 0;
  int d = s.Length;
  while (d > c) {
    if ((At(s, c) == '<') && (At(s, c + 1) == '(')) {
      int nest = 1;
      c++;
      while ((d > c) && nest != 0) {
        if (At(s, c) == '<' && At(s, c + 1) == '(')
          nest++;
        if (At(s, c) == '>' && At(s, c - 1) == ')')
          nest--;
        c++;
      }
      return NewString(s.Substring(c));
    }
    c++;
  }
  return NewStringEmpty();
}

/* -----------------------------------------------------------------------------
 * SwigType_istemplate_templateprefix()
 *
 * Combines SwigType_istemplate and SwigType_templateprefix efficiently into one function.
 * Returns the prefix before the first template definition.
 * Returns NULL if not a template.
 * For example:
 *
 *     Foo<(p.int)>::bar  =>  Foo
 *     r.q(const).Foo<(p.int)>::bar => r.q(const).Foo
 *     Foo => NULL
 * ----------------------------------------------------------------------------- */

public static String SwigType_istemplate_templateprefix(SwigType t) {
  string s = Char(t);
  int c = Strstr(t, "<(");
  return c >= 0 ? NewStringWithSize(s, c) : null;
}

/* -----------------------------------------------------------------------------
 * SwigType_istemplate_only_templateprefix()
 *
 * Similar to SwigType_istemplate_templateprefix() but only returns the template
 * prefix if the type is just the template and not a subtype/symbol within the template.
 * Returns NULL if not a template or is a template with a symbol within the template.
 * For example:
 *
 *     Foo<(p.int)>  =>  Foo
 *     Foo<(p.int)>::bar  =>  NULL
 *     r.q(const).Foo<(p.int)> => r.q(const).Foo
 *     r.q(const).Foo<(p.int)>::bar => NULL
 *     Foo => NULL
 * ----------------------------------------------------------------------------- */

public static String SwigType_istemplate_only_templateprefix(SwigType t) {
  int len = Len(t);
  string s = Char(t);
  if (len >= 4 && strcmp(s.Substring(len - 2), ")>") == 0) {
    int c = Strstr(t, "<(");
    return c >= 0 ? NewStringWithSize(s, c) : null;
  } else {
    return null;
  }
}

/* -----------------------------------------------------------------------------
 * SwigType_templateargs()
 *
 * Returns the template arguments
 * For example:
 *
 *     Foo<(p.int)>::bar
 *
 * returns "<(p.int)>"
 * ----------------------------------------------------------------------------- */

public static String SwigType_templateargs(SwigType t) {
  string s = Char(t);
  int c = 0;
  int d = s.Length;
  int start;
  while (d > c) {
    if ((At(s, c) == '<') && (At(s, c + 1) == '(')) {
      int nest = 1;
      start = c;
      c++;
      while ((d > c) && nest != 0) {
        if (At(s, c) == '<' && At(s, c + 1) == '(')
          nest++;
        if (At(s, c) == '>' && At(s, c - 1) == ')')
          nest--;
        c++;
      }
      return NewStringWithSize(s.Substring(start), c - start);
    }
    c++;
  }
  return null;
}

/* -----------------------------------------------------------------------------
 * SwigType_templateargslist()
 *
 * Returns the template arguments
 * For example:
 *
 *     Foo<(p.int,p.int)>::bar
 *
 * returns a list ["p.int", "p.int"]
 * ----------------------------------------------------------------------------- */

public static List SwigType_templateargslist(SwigType t) {
  int c, end, next;
  String args;
  List l;
  String one_arg;

  args = SwigType_templateargs(t);
  if (args == null)
    return null;
  l = NewList();
  string s = Char(args);
  c = 2;
  end = s.Length - 2;
  while (c < end) {
    next = c;
    while (At(s, next) != ',' && next < end) {
      if (At(s, next) == '(') {
        next++;
        int parens = 1;
        while (parens > 0 && next < end) {
          while (At(s, next) != ')' && At(s, next) != '(' && next < end)
            next++;
          if (next >= end)
            break;
          if (At(s, next) == ')')
            parens--;
          if (At(s, next) == '(')
            parens++;
          next++;
        }
      } else {
        next++;
      }
    }
    one_arg = NewStringWithSize(s.Substring(c), next - c);
    Append(l, one_arg);
    c = next + 1;
  }
  return l;
}

/* -----------------------------------------------------------------------------
 * SwigType_istemplate()
 *
 * Tests a type to see if it includes template parameters
 * ----------------------------------------------------------------------------- */

public static bool SwigType_istemplate(SwigType t) {
  string s = Char(t);
  int ct = Strstr(t, "<(");
  if (ct >= 0 && (Strstr(s.Substring(ct + 2), ")>") >= 0))
    return true;
  return false;
}

/* -----------------------------------------------------------------------------
 *                              Auto placeholders
 *
 * SwigType_new_auto()
 * SwigType_add_auto()
 * SwigType_isauto()
 * SwigType_isconcept()
 *
 * Utility functions:
 *
 * SwigType_concept_name()      - Return the concept-id constraining the placeholder
 * SwigType_replace_auto_base() - Replace the placeholder with a deduced type
 *
 * The C++11 'auto' placeholder is stored as the base element 'auto'.  A C++20
 * constrained placeholder, such as 'Numeric auto', stores the concept-id as the
 * base element 'c(Numeric)' with 'auto.' pushed on top, giving 'auto.c(Numeric)'.
 * Either form carries the usual decoration, so 'const Numeric auto&' is stored
 * as 'r.q(const).auto.c(Numeric)'.  SwigType_isauto() therefore looks for the
 * placeholder anywhere in the element list, not just at the base.
 * ----------------------------------------------------------------------------- */

/* -----------------------------------------------------------------------------
 * SwigType_new_auto()
 *
 * Creates the SwigType for a C++ 'auto' placeholder.  Unconstrained when
 * conceptid is NULL, giving the base element 'auto'.  Otherwise the C++20
 * constrained form, where the concept-id is the base element 'c(<id>)' with
 * 'auto.' pushed on top, e.g. 'auto.c(Numeric)' for 'Numeric auto'.
 * ----------------------------------------------------------------------------- */

public static SwigType SwigType_new_auto(Doh conceptid) {
  SwigType t;
  if (conceptid != null) {
    t = NewStringf("c(%s)", conceptid);
    SwigType_add_auto(t);
  } else {
    t = NewString("auto");
  }
  return t;
}

/* -----------------------------------------------------------------------------
 * SwigType_add_auto()
 *
 * Adds the 'auto.' element that marks the base of t as the type-constraint of
 * a C++20 constrained 'auto' placeholder.
 * ----------------------------------------------------------------------------- */

public static SwigType SwigType_add_auto(SwigType t) {
  Insert(t, 0, "auto.");
  return t;
}

/* -----------------------------------------------------------------------------
 * SwigType_isauto()
 *
 * Tests whether t involves the C++ 'auto' placeholder.  Recognises both the
 * unconstrained form (where 'auto' is the base, optionally decorated with
 * 'r.', 'p.', 'q(const).' etc.) and the C++20 constrained form (where 'auto.'
 * is an element prefix and 'c(<id>)' is the base, e.g. 'auto.c(Numeric)'
 * or 'r.q(const).auto.c(Numeric)').
 * ----------------------------------------------------------------------------- */

public static bool SwigType_isauto(SwigType t) {
  List elements;
  int n, i;
  bool found = false;
  if (t == null)
    return false;
  elements = SwigType_split(t);
  n = Len(elements);
  for (i = 0; i < n; i++) {
    string el = Char(Getitem(elements, i));
    if (strcmp(el, "auto") == 0 || strcmp(el, "auto.") == 0) {
      found = true;
      break;
    }
  }
  Delete(elements);
  return found;
}

/* -----------------------------------------------------------------------------
 * SwigType_isconcept()
 *
 * Tests whether t starts with the 'c(<id>)' base element used to carry
 * a C++20 type-constraint on a 'Concept auto' placeholder.
 * ----------------------------------------------------------------------------- */

public static bool SwigType_isconcept(SwigType t) {
  string c;
  if (t == null)
    return false;
  c = Char(t);
  return strncmp(c, "c(", 2) == 0;
}

/* -----------------------------------------------------------------------------
 * SwigType_concept_name()
 *
 * If any element of t is a 'c(NAME)' concept-id base, returns just NAME (e.g. 'Numeric' for 'r.auto.c(Numeric)').  Returns NULL if t carries no concept-id.
 * ----------------------------------------------------------------------------- */

public static String SwigType_concept_name(SwigType t) {
  List elements;
  int n, i;
  String result = null;
  if (t == null)
    return null;
  elements = SwigType_split(t);
  n = Len(elements);
  for (i = 0; i < n; i++) {
    String el = Getitem(elements, i);
    if (SwigType_isconcept(el)) {
      result = SwigType_parm(el);
      break;
    }
  }
  Delete(elements);
  return result;
}

/* -----------------------------------------------------------------------------
 * SwigType_replace_auto_base()
 *
 * Returns a SwigType in which the 'auto' placeholder of t (including the
 * optional 'auto.c(<id>)' constrained form) is replaced with new_base.  Any
 * outer decoration ('r.', 'p.', 'q(const).' etc.) is preserved verbatim, so
 * for t = 'r.q(const).auto.c(Numeric)' and new_base = 'X' this returns
 * 'r.q(const).X'.  Returns NULL if t is not an 'auto' form.
 * ----------------------------------------------------------------------------- */

public static SwigType SwigType_replace_auto_base(SwigType t, String new_base) {
  List elements;
  int n, i;
  SwigType result;
  if (t == null || new_base == null || !SwigType_isauto(t))
    return null;
  elements = SwigType_split(t);
  n = Len(elements);
  result = NewStringEmpty();
  for (i = 0; i < n; i++) {
    String el = Getitem(elements, i);
    string c = Char(el);
    if (strcmp(c, "auto") == 0 || strcmp(c, "auto.") == 0)
      break;
    Append(result, el);
  }
  Append(result, new_base);
  Delete(elements);
  return result;
}

/* -----------------------------------------------------------------------------
 *                                  Decltype
 *
 * SwigType_new_decltype()
 * SwigType_isdecltype()
 * SwigType_decltype_expr()
 *
 * A decltype SWIG has not deduced a type for is stored as the base element
 * 'decltype(<expr>)', holding the text of the expression, so 'decltype(x + 1) *'
 * is 'p.decltype(x + 1)'.  The parentheses are balanced, so the element is
 * always kept whole by SwigType_split() and friends.
 * ----------------------------------------------------------------------------- */

/* -----------------------------------------------------------------------------
 * SwigType_new_decltype()
 *
 * Creates the SwigType for 'decltype(expr)'.
 * ----------------------------------------------------------------------------- */

public static SwigType SwigType_new_decltype(Doh expr) {
  return NewStringf("decltype(%s)", expr);
}

/* -----------------------------------------------------------------------------
 * SwigType_isdecltype()
 *
 * Tests whether the base of t is a decltype, as in 'q(const).decltype(x)'.
 * ----------------------------------------------------------------------------- */

public static bool SwigType_isdecltype(SwigType t) {
  SwigType @base;
  bool isdecltype;
  if (t == null)
    return false;
  @base = SwigType_base(t);
  isdecltype = Strncmp(@base, "decltype(", 9) == 0;
  Delete(@base);
  return isdecltype;
}

/* -----------------------------------------------------------------------------
 * SwigType_decltype_expr()
 *
 * Returns the expression of the decltype that is the base of t, so 'x + 1' for 'p.decltype(x + 1)'.  Returns NULL if the base of t is not a decltype.
 * ----------------------------------------------------------------------------- */

public static String SwigType_decltype_expr(SwigType t) {
  SwigType @base;
  String expr;
  if (!SwigType_isdecltype(t))
    return null;
  @base = SwigType_base(t);
  expr = SwigType_parm(@base);
  Delete(@base);
  return expr;
}

/* -----------------------------------------------------------------------------
 * SwigType_base()
 *
 * This function returns the base of a type.  For example, if you have a
 * type "p.p.int", the function would return "int".
 * ----------------------------------------------------------------------------- */

public static SwigType SwigType_base(SwigType t) {
  SwigType @base = SwigType_last(t);
  return @base != null ? @base : NewStringEmpty();
}

/* -----------------------------------------------------------------------------
 * SwigType_prefix()
 *
 * Returns the prefix of a datatype.  For example, the prefix of the
 * type "p.p.int" is "p.p.".
 * ----------------------------------------------------------------------------- */

public static String SwigType_prefix(SwigType t) {
  SwigType @base = SwigType_base(t);
  String prefix = NewStringWithSize(Char(t), Len(t) - Len(@base));
  Delete(@base);
  return prefix;
}

/* -----------------------------------------------------------------------------
 * SwigType_strip_qualifiers()
 *
 * Strip all qualifiers from a type and return a new type.
 * SwigType_remove_qualifier() removes only the top level ones, in place.
 * ----------------------------------------------------------------------------- */

private static Hash SwigType_strip_qualifiers_memoize_stripped = null;

public static SwigType SwigType_strip_qualifiers(SwigType t) {
  SwigType r;
  List l;
  Iterator ei;

  if (SwigType_strip_qualifiers_memoize_stripped == null)
    SwigType_strip_qualifiers_memoize_stripped = NewHash();
  r = Getattr(SwigType_strip_qualifiers_memoize_stripped, t);
  if (r != null)
    return Copy(r);

  l = SwigType_split(t);
  r = NewStringEmpty();

  for (ei = First(l); ei.item != null; ei = Next(ei)) {
    if (SwigType_isqualifier(ei.item))
      continue;
    Append(r, ei.item);
  }
  Delete(l);
  {
    String key, value;
    key = Copy(t);
    value = Copy(r);
    Setattr(SwigType_strip_qualifiers_memoize_stripped, key, value);
    Delete(key);
    Delete(value);
  }
  return r;
}

/* -----------------------------------------------------------------------------
 * SwigType_strip_qualifiers_except_member_function()
 *
 * Strip all qualifiers from a type and return a new type, as SwigType_strip_qualifiers() does, except the qualifiers of
 * a member function type, as member function types with different qualifiers are different types.  For example:
 *   p.q(const).m(Funcs).q(const).f(bool).short  =>  p.m(Funcs).q(const).f(bool).short
 * ----------------------------------------------------------------------------- */

private static Hash SwigType_strip_qualifiers_except_member_function_memoize_stripped = null;

public static SwigType SwigType_strip_qualifiers_except_member_function(SwigType t) {
  SwigType r;
  List l;
  Iterator ei;
  bool after_member_pointer = false;
  String member_function_qualifier = null;

  if (SwigType_strip_qualifiers_except_member_function_memoize_stripped == null)
    SwigType_strip_qualifiers_except_member_function_memoize_stripped = NewHash();
  r = Getattr(SwigType_strip_qualifiers_except_member_function_memoize_stripped, t);
  if (r != null)
    return Copy(r);

  l = SwigType_split(t);
  r = NewStringEmpty();

  for (ei = First(l); ei.item != null; ei = Next(ei)) {
    if (SwigType_isqualifier(ei.item)) {
      /* The qualifiers of a member function type follow the member pointer and any ref-qualifier, as in 'm(X).r.q(const).f().int' */
      if (after_member_pointer)
        member_function_qualifier = ei.item;
      continue;
    }
    if (member_function_qualifier != null && SwigType_isfunction(ei.item))
      Append(r, member_function_qualifier);
    member_function_qualifier = null;
    after_member_pointer = SwigType_ismemberpointer(ei.item) || (after_member_pointer && SwigType_isanyreference(ei.item));
    Append(r, ei.item);
  }
  Delete(l);
  {
    String key, value;
    key = Copy(t);
    value = Copy(r);
    Setattr(SwigType_strip_qualifiers_except_member_function_memoize_stripped, key, value);
    Delete(key);
    Delete(value);
  }
  return r;
}

/* -----------------------------------------------------------------------------
 * SwigType_strip_single_qualifier()
 *
 * If the type contains a qualifier, strip one qualifier and return a new type.
 * The left most qualifier is stripped first (when viewed as C source code) but
 * this is the equivalent to the right most qualifier using SwigType notation.
 * Of 'const volatile', volatile is stripped first, leaving const.
 * Example:
 *    r.q(const).p.q(const).int => r.q(const).p.int
 *    r.q(const).p.int          => r.p.int
 *    r.q(const volatile).int   => r.q(const).int
 *    r.p.int                   => r.p.int
 * ----------------------------------------------------------------------------- */

private static Hash SwigType_strip_single_qualifier_memoize_stripped = null;

public static SwigType SwigType_strip_single_qualifier(SwigType t) {
  SwigType r = null;
  List l;
  int numitems;

  if (SwigType_strip_single_qualifier_memoize_stripped == null)
    SwigType_strip_single_qualifier_memoize_stripped = NewHash();
  r = Getattr(SwigType_strip_single_qualifier_memoize_stripped, t);
  if (r != null)
    return Copy(r);

  l = SwigType_split(t);

  numitems = Len(l);
  if (numitems >= 2) {
    int item;
    /* iterate backwards from last but one item */
    for (item = numitems - 2; item >= 0; --item) {
      String subtype = Getitem(l, item);
      if (SwigType_isqualifier(subtype)) {
        Iterator it;
        if (Equal(subtype, "q(const volatile).")) {
          Setitem(l, item, "q(const).");
        } else {
          Delitem(l, item);
        }
        r = NewStringEmpty();
        for (it = First(l); it.item != null; it = Next(it)) {
          Append(r, it.item);
        }
        break;
      }
    }
  }
  if (r == null)
    r = Copy(t);

  Delete(l);
  {
    String key, value;
    key = Copy(t);
    value = Copy(r);
    Setattr(SwigType_strip_single_qualifier_memoize_stripped, key, value);
    Delete(key);
    Delete(value);
  }
  return r;
}
}
