global using static Swig.symbol_c;

namespace Swig;

/* -----------------------------------------------------------------------------
 * This file is part of SWIG, which is licensed as a whole under version 3
 * (or any later version) of the GNU General Public License. Some additional
 * terms also apply to certain portions of SWIG. The full details of the SWIG
 * license and copyrights can be found in the LICENSE and COPYRIGHT files
 * included with the SWIG source code as distributed by the SWIG developers
 * and at https://www.swig.org/legal.html.
 *
 * symbol.c
 *
 * This file implements the SWIG symbol table.  See details below.
 * ----------------------------------------------------------------------------- */

// #include "swig.h"
// #include "cparse.h"
// #include <ctype.h>

/* #define SWIG_DEBUG*/
/* -----------------------------------------------------------------------------
 * Synopsis
 *
 * This module provides symbol table management for all of SWIG.  In previous
 * releases, the management of symbols was rather haphazard.  This module tries
 * to correct that.
 *
 * All symbols are associated with simple identifiers.  For example, here are some
 * declarations that generate symbol table entries:
 *
 *  decl                                    symbol
 *  --------------                          ------------
 *  void foo(int);                          foo
 *  int  x;                                 x
 *  typedef int *blah;                      blah
 *
 * Associated with each symbol is a Hash table that can contain any set of
 * attributes that make sense for that object.  For example:
 *
 *  typedef int *blah;             ---->    "name" : 'blah'
 *                                          "type" : 'int'
 *                                          "decl" : 'p.'
 *                                       "storage" : 'typedef'
 *
 * In some cases, the symbol table needs to manage overloaded entries.  For instance,
 * overloaded functions.  In this case, a linked list is built.  The "sym:nextSibling"
 * attribute is reserved to hold a link to the next entry.  For example:
 *
 * int foo(int);            --> "name" : "foo"         "name" : "foo"
 * int foo(int,double);         "type" : "int"         "type" : "int"
 *                              "decl" : "f(int)."     "decl" : "f(int,double)."
 *                               ...                    ...
 *                   "sym:nextSibling" :  --------> "sym:nextSibling": --------> ...
 *
 * When more than one symbol has the same name, the symbol declarator is
 * used to detect duplicates.  For example, in the above case, foo(int) and
 * foo(int,double) are different because their "decl" attribute is different.
 * However, if a third declaration "foo(int)" was made, it would generate a
 * conflict (due to having a declarator that matches a previous entry).
 *
 * Structures and classes:
 *
 * C/C++ symbol tables are normally managed in a few different spaces.  The
 * most visible namespace is reserved for functions, variables, typedef, enum values
 * and such.  In C, a separate tag-space is reserved for 'struct name', 'class name',
 * and 'union name' declarations.   In SWIG, a single namespace is used for everything
 * this means that certain incompatibilities will arise with some C programs. For instance:
 *
 *        struct Foo {
 *             ...
 *        }
 *
 *        int Foo();       // Error. Name clash.  Works in C though
 *
 * Due to the unified namespace for structures, special handling is performed for
 * the following:
 *
 *        typedef struct Foo {
 *
 *        } Foo;
 *
 * In this case, the symbol table contains an entry for the structure itself.  The
 * typedef is left out of the symbol table.
 *
 * Target language vs C:
 *
 * The symbol tables are normally managed *in the namespace of the target language*.
 * This means that name-collisions can be resolved using %rename and related
 * directives.   A quirk of this is that sometimes the symbol tables need to
 * be used for C type resolution as well.  To handle this, each symbol table
 * also has a C-symbol table lurking behind the scenes.  This is used to locate
 * symbols in the C namespace.  However, this symbol table is not used for error
 * reporting nor is it used for anything else during code generation.
 *
 * Symbol table structure:
 *
 * Symbol tables themselves are a special kind of node that is organized just like
 * a normal parse tree node.  Symbol tables are organized in a tree that can be
 * traversed using the SWIG-DOM API. The following attributes names are reserved.
 *
 *     name           -- Name of the scope defined by the symbol table (if any)
 *                       This name is the C-scope name and is not affected by
 *                       %renaming operations
 *     symtab         -- Hash table mapping identifiers to nodes.
 *     csymtab        -- Hash table mapping C identifiers to nodes.
 *
 * Reserved attributes on symbol objects:
 *
 * When a symbol is placed in the symbol table, the following attributes
 * are set:
 *
 *     sym:name             -- Symbol name
 *     sym:nextSibling      -- Next symbol (if overloaded)
 *     sym:previousSibling  -- Previous symbol (if overloaded)
 *     sym:symtab           -- Symbol table object holding the symbol
 *     sym:overloaded       -- Set to the first symbol if overloaded
 *
 * These names are modeled after XML namespaces.  In particular, every attribute
 * pertaining to symbol table management is prefaced by the "sym:" prefix.
 *
 * An example dump of the parse tree showing symbol table entries for the
 * following code should clarify this:
 *
 *   namespace OuterNamespace {
 *       namespace InnerNamespace {
 *           class Class {
 *           };
 *           struct Struct {
 *               int Var;
 *           };
 *       }
 *    }
 *
 *   +++ namespace ----------------------------------------
 *   | sym:name     - "OuterNamespace"
 *   | symtab       - 0xa064bf0
 *   | sym:symtab   - 0xa041690
 *   | sym:overname - "__SWIG_0"
 *
 *         +++ namespace ----------------------------------------
 *         | sym:name     - "InnerNamespace"
 *         | symtab       - 0xa064cc0
 *         | sym:symtab   - 0xa064bf0
 *         | sym:overname - "__SWIG_0"
 *
 *               +++ class ----------------------------------------
 *               | sym:name     - "Class"
 *               | symtab       - 0xa064d80
 *               | sym:symtab   - 0xa064cc0
 *               | sym:overname - "__SWIG_0"
 *               |
 *               +++ class ----------------------------------------
 *               | sym:name     - "Struct"
 *               | symtab       - 0xa064f00
 *               | sym:symtab   - 0xa064cc0
 *               | sym:overname - "__SWIG_0"
 *
 *                     +++ cdecl ----------------------------------------
 *                     | sym:name     - "Var"
 *                     | sym:symtab   - 0xa064f00
 *                     | sym:overname - "__SWIG_0"
 *                     |
 *
 *
 * Each class and namespace has its own scope and thus a new symbol table (sym)
 * is created. The sym attribute is only set for the first entry in the symbol
 * table. The sym:symtab entry points to the symbol table in which the symbol
 * exists, so for example, Struct is in the scope OuterNamespace::InnerNamespace
 * so sym:symtab points to this symbol table (0xa064cc0).
 *
 * C symbol table, inheritance and lookup order:
 *
 * Each scope carries two parallel tables.  The "symtab" table is keyed by the
 * target language name (and is affected by %rename), with overloads chained via
 * "sym:nextSibling".  The "csymtab" table is keyed by the C/C++ name and is the
 * table used for C++ type resolution; its overloads are chained via
 * "csym:nextSibling".  All of the lookup functions below (Swig_symbol_clookup
 * and friends) search the csymtab.
 *
 * A scope may also have an "inherit" list.  This holds the symbol tables of the
 * scope's C++ base classes and of any 'using namespace' directives in effect (it
 * is not used for 'using X::y' declarations).  A separate global hash, "symtabs",
 * maps every fully qualified C scope name (for example "OuterNamespace::Class")
 * to its symbol table; this is how a qualified name is resolved to a scope.
 *
 * A name is resolved (see _symbol_lookup() and Swig_symbol_clookup()) in this
 * order: first the scope's own csymtab, then each inherited scope recursively,
 * and only if neither matches does the caller climb to the enclosing scopes
 * (via parentNode).  Note that the inherited scopes are therefore searched
 * before the enclosing scopes, which matters for names that exist in both.
 *
 * Injected-class-name:
 *
 * The C++ injected-class-name ([class]/2) makes a class' own name a public
 * member of that class, so a base class' name is a member of the base.  By
 * ordinary inheritance and member name lookup ([class.member.lookup], and
 * [class.qual] for the qualified form) that inherited member is visible from
 * within a derived class, so the base can be named there either unqualified
 * ('Base') or scope qualified through the derived class ('Derived::Base').
 * SWIG models this visibility in Swig_symbol_inherit(): when a class inherits
 * a base, the base class' name is added to the derived class' csymtab, pointing
 * at the base class node.
 * ----------------------------------------------------------------------------- */

// REVIEW: Swig_*, set_*/nextSibling/lastChild/firstChild/parentNode accessors, nodeType, Checkattr, checkAttribute, SwigType_*, Constraint_*, Parm_*, NIL, NSPACE_SEPARATOR, WARN_* and the SWIG_WARN_NODE macros are not in src/Swig/DOH. Check their owner classes and signatures.
public static partial class symbol_c {

private static Hash current = null;        /* The current symbol table hash */
private static Hash ccurrent = null;       /* The current c symbol table hash */
private static Hash current_symtab = null; /* Current symbol table node */
private static Hash symtabs = null;        /* Hash of all symbol tables by fully-qualified name */
private static Hash global_scope = null;   /* Global scope */

private static int use_inherit = 1;

/* common attribute keys, to avoid calling find_key all the times */

/* -----------------------------------------------------------------------------
 * Swig_symbol_print_tables()
 *
 * Debug display of symbol tables
 * ----------------------------------------------------------------------------- */

public static void Swig_symbol_print_tables(Symtab symtab) {
  if (symtab == null)
    symtab = current_symtab;

  Printf(stdout, "SYMBOL TABLES start  =======================================\n");
  Swig_print_tree(symtab);
  Printf(stdout, "SYMBOL TABLES finish =======================================\n");
}

/* -----------------------------------------------------------------------------
 * Swig_symbol_print_tables_summary()
 *
 * Debug summary display of all symbol tables by fully-qualified name
 * ----------------------------------------------------------------------------- */

public static void Swig_symbol_print_tables_summary() {
  Printf(stdout, "SYMBOL TABLES SUMMARY start  =======================================\n");
  Swig_print_node(symtabs);
  Printf(stdout, "SYMBOL TABLES SUMMARY finish =======================================\n");
}

/* -----------------------------------------------------------------------------
 * symbol_print_symbols()
 * ----------------------------------------------------------------------------- */

private static void symbol_print_symbols(string symboltabletype, string nextSibling) {
  Node table = symtabs;
  Iterator ki = First(table);
  int show_pointers = 0;
  while (ki.key != null) {
    Doh k = ki.key;
    Printf(stdout, "===================================================\n");
    Printf(stdout, "%s -\n", k);
    {
      Symtab symtab = Getattr(Getattr(table, k), symboltabletype);
      Iterator it = First(symtab);
      while (it.key != null) {
        Doh symname = it.key;
        Printf(stdout, "  %s (%s)", symname, nodeType(it.item));
        if (show_pointers != 0)
          Printf(stdout, " %p", it.item);
        Printf(stdout, "\n");
        {
          Node sibling = Getattr(it.item, nextSibling);
          while (sibling != null) {
            Printf(stdout, "  %s (%s)", symname, nodeType(sibling));
            if (show_pointers != 0)
              Printf(stdout, " %p", sibling);
            Printf(stdout, "\n");
            sibling = Getattr(sibling, nextSibling);
          }
        }
        it = Next(it);
      }
    }
    ki = Next(ki);
  }
}

/* -----------------------------------------------------------------------------
 * Swig_symbol_print_symbols()
 *
 * Debug display of all the target language symbols
 * ----------------------------------------------------------------------------- */

public static void Swig_symbol_print_symbols() {
  Printf(stdout, "SYMBOLS start  =======================================\n");
  symbol_print_symbols("symtab", "sym:nextSibling");
  Printf(stdout, "SYMBOLS finish =======================================\n");
}

/* -----------------------------------------------------------------------------
 * Swig_symbol_print_csymbols()
 *
 * Debug display of all the C symbols
 * ----------------------------------------------------------------------------- */

public static void Swig_symbol_print_csymbols() {
  Printf(stdout, "CSYMBOLS start  =======================================\n");
  symbol_print_symbols("csymtab", "csym:nextSibling");
  Printf(stdout, "CSYMBOLS finish =======================================\n");
}

/* -----------------------------------------------------------------------------
 * Swig_symbol_init()
 *
 * Create a new symbol table object
 * ----------------------------------------------------------------------------- */

public static void Swig_symbol_init() {

  current = NewHash();
  current_symtab = NewHash();
  ccurrent = NewHash();
  set_nodeType(current_symtab, "symboltable");
  Setattr(current_symtab, "symtab", current);
  Delete(current);
  Setattr(current_symtab, "csymtab", ccurrent);
  Delete(ccurrent);

  /* Set the global scope */
  symtabs = NewHash();
  Setattr(symtabs, "", current_symtab);
  Delete(current_symtab);
  global_scope = current_symtab;
}

/* -----------------------------------------------------------------------------
 * Swig_symbol_setscopename()
 *
 * Set the C scopename of the current symbol table.
 * ----------------------------------------------------------------------------- */

public static void Swig_symbol_setscopename(Doh name) {
  String qname;
  /* assert(!Getattr(current_symtab,"name")); */
  Setattr(current_symtab, "name", name);

  /* Set nested scope in parent */

  qname = Swig_symbol_qualifiedscopename(current_symtab);

  /* Save a reference to this scope */
  Setattr(symtabs, qname, current_symtab);
  Delete(qname);
}

/* -----------------------------------------------------------------------------
 * Swig_symbol_getscopename()
 *
 * Get the C scopename of the current symbol table
 * ----------------------------------------------------------------------------- */

public static String Swig_symbol_getscopename() {
  return Getattr(current_symtab, "name");
}

/* -----------------------------------------------------------------------------
 * Swig_symbol_getscope()
 *
 * Given a fully qualified C scopename, this function returns a symbol table
 * ----------------------------------------------------------------------------- */

public static Symtab Swig_symbol_getscope(Doh name) {
  if (symtabs == null)
    return null;
  if (Equal("::", name))
    name = "";
  return Getattr(symtabs, name);
}

/* -----------------------------------------------------------------------------
 * Swig_symbol_qualifiedscopename()
 *
 * Get the fully qualified C scopename of a symbol table.  Note, this only pertains
 * to the C/C++ scope name.  It is not affected by renaming.
 * ----------------------------------------------------------------------------- */

public static String Swig_symbol_qualifiedscopename(Symtab symtab) {
  String result = null;
  Hash parent;
  String name;
  if (symtab == null)
    symtab = current_symtab;
  parent = Getattr(symtab, "parentNode");
  if (parent != null) {
    result = Swig_symbol_qualifiedscopename(parent);
  }
  name = Getattr(symtab, "name");
  if (name != null) {
    if (result == null) {
      result = NewStringEmpty();
    }
    if (Len(result) != 0) {
      // REVIEW: NIL is the terminator of Printv. Check its definition in the port.
      Printv(result, "::", name, NIL);
    } else {
      Append(result, name);
    }
  }
  return result;
}

/* -----------------------------------------------------------------------------
 * Swig_symbol_qualified_language_scopename()
 *
 * Get the fully qualified C scopename of a symbol table but using a language
 * specific separator for the scopenames. Basically the same as
 * Swig_symbol_qualifiedscopename() but using the different separator.
 * ----------------------------------------------------------------------------- */

public static String Swig_symbol_qualified_language_scopename(Symtab n) {
  /* TODO: fix for %rename to work */
  String result = Swig_symbol_qualifiedscopename(n);
  Replaceall(result, "::", NSPACE_SEPARATOR);
  return result;
}

/* -----------------------------------------------------------------------------
 * Swig_symbol_newscope()
 *
 * Create a new scope.  Returns the newly created scope.
 * ----------------------------------------------------------------------------- */

public static Symtab Swig_symbol_newscope() {
  Hash n;
  Hash hsyms, h;

  hsyms = NewHash();
  h = NewHash();

  set_nodeType(h, "symboltable");
  Setattr(h, "symtab", hsyms);
  Delete(hsyms);
  set_parentNode(h, current_symtab);

  n = lastChild(current_symtab);
  if (n == null) {
    set_firstChild(current_symtab, h);
  } else {
    set_nextSibling(n, h);
    Delete(h);
  }
  set_lastChild(current_symtab, h);
  current = hsyms;
  ccurrent = NewHash();
  Setattr(h, "csymtab", ccurrent);
  Delete(ccurrent);
  current_symtab = h;
  return h;
}

/* -----------------------------------------------------------------------------
 * Swig_symbol_setscope()
 *
 * Set the current scope.  Returns the previous current scope.
 * ----------------------------------------------------------------------------- */

public static Symtab Swig_symbol_setscope(Symtab sym) {
  Symtab ret = current_symtab;
  current_symtab = sym;
  current = Getattr(sym, "symtab");
  // REVIEW: assert is not in src/Swig. Use the project assert helper if one exists.
  System.Diagnostics.Trace.Assert(current != null);
  ccurrent = Getattr(sym, "csymtab");
  System.Diagnostics.Trace.Assert(ccurrent != null);
  return ret;
}

/* -----------------------------------------------------------------------------
 * Swig_symbol_popscope()
 *
 * Pop out of the current scope.  Returns the popped scope and sets the
 * scope to the parent scope.
 * ----------------------------------------------------------------------------- */

public static Symtab Swig_symbol_popscope() {
  Hash h = current_symtab;
  current_symtab = Getattr(current_symtab, "parentNode");
  // REVIEW: assert is not in src/Swig. Use the project assert helper if one exists.
  System.Diagnostics.Trace.Assert(current_symtab != null);
  current = Getattr(current_symtab, "symtab");
  System.Diagnostics.Trace.Assert(current != null);
  ccurrent = Getattr(current_symtab, "csymtab");
  System.Diagnostics.Trace.Assert(ccurrent != null);
  return h;
}

/* -----------------------------------------------------------------------------
 * Swig_symbol_global_scope()
 *
 * Return the symbol table for the global scope.
 * ----------------------------------------------------------------------------- */

public static Symtab Swig_symbol_global_scope() {
  return global_scope;
}

/* -----------------------------------------------------------------------------
 * Swig_symbol_current()
 *
 * Return the current symbol table.
 * ----------------------------------------------------------------------------- */

public static Symtab Swig_symbol_current() {
  return current_symtab;
}

/* -----------------------------------------------------------------------------
 * Swig_symbol_alias()
 *
 * Makes an alias for a symbol in the global symbol table.
 * Primarily for namespace aliases such as 'namespace X = Y;'.
 * ----------------------------------------------------------------------------- */

public static void Swig_symbol_alias(Doh aliasname, Symtab s) {
  String qname = Swig_symbol_qualifiedscopename(current_symtab);
  if (qname != null) {
    Printf(qname, "::%s", aliasname);
  } else {
    qname = NewString(aliasname);
  }
  if (Getattr(symtabs, qname) == null) {
    Setattr(symtabs, qname, s);
  }
  Delete(qname);
}

/* -----------------------------------------------------------------------------
 * Swig_symbol_inherit()
 *
 * Inherit symbols from another scope. Primarily for C++ inheritance and
 * for using directives, such as 'using namespace X;'
 * but not for using declarations, such as 'using X::A;'.
 *
 * For C++ inheritance the base class' own name is also added to the current
 * (derived) scope's C symbol table, so the base named from within the derived class
 * - unqualified ('Base') or scope qualified ('Derived::Base') - resolves to the
 * base class (the C++ injected class name, visible as an inherited member). The
 * node added is the base's entry in its enclosing scope, where every class is
 * registered.
 * ----------------------------------------------------------------------------- */

public static void Swig_symbol_inherit(Symtab s) {
  int i, ilen;
  List inherit = Getattr(current_symtab, "inherit");
  if (inherit == null) {
    inherit = NewList();
    Setattr(current_symtab, "inherit", inherit);
    Delete(inherit);
  }

  if (s == current_symtab) {
    Swig_warning(WARN_PARSE_REC_INHERITANCE, Getfile(s), Getline(s), "Recursive scope inheritance of '%s'.\n", Getattr(s, "name"));
    return;
  }
  // REVIEW: assert is not in src/Swig. Use the project assert helper if one exists.
  System.Diagnostics.Trace.Assert(s != current_symtab);
  ilen = Len(inherit);
  for (i = 0; i < ilen; i++) {
    Node n = Getitem(inherit, i);
    if (n == s)
      return; /* Already inherited */
  }
  Append(inherit, s);

  /* Add the base class' own name to the derived (current) scope's C symbol table so
     it resolves to the base class from within the derived class (the C++ injected
     class name, visible as an inherited member). The base class node is the entry
     for the base's name in the base's enclosing scope, where every class is
     registered. A 'using namespace' target is a namespace, not a class, and is
     skipped, as is a null scope (an unresolved 'using namespace'). */
  {
    Doh bname = s != null ? Getattr(s, "name") : null;
    Symtab parent = s != null ? Getattr(s, "parentNode") : null;
    Hash parent_csymtab = parent != null ? Getattr(parent, "csymtab") : null;
    Node baseclass = (bname != null && parent_csymtab != null) ? Getattr(parent_csymtab, bname) : null;
    if (baseclass != null && Getattr(baseclass, "symtab") == s && (Checkattr(baseclass, "nodeType", "class") || Checkattr(baseclass, "nodeType", "template"))) {
      Hash csymtab = Getattr(current_symtab, "csymtab");
      if (csymtab != null && Getattr(csymtab, bname) == null)
        Setattr(csymtab, bname, baseclass);
    }
  }
}

// Prototype: private static Node symbol_no_constructor(Node n); The body is in a later part.

/* -----------------------------------------------------------------------------
 * Swig_symbol_cadd()
 *
 * Adds a node to the C symbol table only.
 * ----------------------------------------------------------------------------- */

public static void Swig_symbol_cadd(Doh name, Node n) {
  Node append = null;
  Node cn;
  /* There are a few options for weak symbols.  A "weak" symbol
     is any symbol that can be replaced by another symbol in the C symbol
     table.  An example would be a forward class declaration.  A forward
     class sits in the symbol table until a real class declaration comes along.

     Certain symbols are marked as "sym:typename".  These are important
     symbols related to the C++ type-system and take precedence in the C
     symbol table.  An example might be code like this:

     template<class T> T foo(T x);
     int foo(int);

     In this case, the template is marked with "sym:typename" so that it
     stays in the C symbol table (so that it can be expanded using %template).
   */

  if (name == null)
    return;

  if (SwigType_istemplate(name)) {
    Doh cname = NewString(name);
    Doh dname = Swig_symbol_template_deftype(cname, null);
    if (!Equal(dname, name)) {
      /* Add another symbol with all template default arguments expanded, eg
       *
       * template <typename T1, typename T2 = short> struct X {};
       * %template(XInt) X<int>;
       *
       * then name=X<int>, and dname=X<int,short> so add X<int,short> here too. */
      Swig_symbol_cadd(dname, n);
    }
    Delete(dname);
    Delete(cname);
  }
#if SWIG_DEBUG
  Printf(stderr, "symbol_cadd %s %p\n", name, n);
#endif
  cn = Getattr(ccurrent, name);

  if (cn != null && (Getattr(cn, "sym:typename") != null)) {
    /* The node in the C symbol table is a typename.  Do nothing */
    /* We might append the symbol at the end */
    append = n;
  } else if (cn != null && (Getattr(cn, "sym:weak") != null)) {
    /* The node in the symbol table is weak. Replace it */
    if (checkAttribute(cn, "nodeType", "template") && checkAttribute(cn, "templatetype", "classforward")) {
      /* The node is a template classforward declaration, and the
         default template parameters here take precedence. */
      ParmList pc = Getattr(cn, "templateparms");
      ParmList pn = Getattr(n, "templateparms");
#if SWIG_DEBUG
      Printf(stderr, "found template classforward %s\n", Getattr(cn, "name"));
#endif
      while (pc != null && pn != null) {
        Doh value = Getattr(pc, "value");
        if (value != null) {
#if SWIG_DEBUG
          Printf(stderr, "add default template value %s %s\n", Getattr(pc, "name"), value);
#endif
          Setattr(pn, "value", value);
        }
        pc = nextSibling(pc);
        pn = nextSibling(pn);
      }
      Setattr(n, "templateparms", Getattr(cn, "templateparms"));
    }
    Setattr(ccurrent, name, n);

  } else if (cn != null && (Getattr(n, "sym:weak") != null)) {
    /* The node being added is weak.  Don't worry about it */
  } else if (cn != null && (Getattr(n, "sym:typename") != null)) {
    /* The node being added is a typename.  We definitely add it */
    Setattr(ccurrent, name, n);
    append = cn;
  } else if (cn != null && (Checkattr(cn, "nodeType", "templateparm"))) {
    Swig_error(Getfile(n), Getline(n), "Declaration of '%s' shadows template parameter,\n", name);
    Swig_error(Getfile(cn), Getline(cn), "previous template parameter declaration '%s'.\n", name);
    return;
  } else if (cn != null && Checkattr(cn, "nodeType", "using") && Checkattr(n, "nodeType", "using") && Equal(Getattr(cn, "uname"), Getattr(n, "uname"))) {
    /* Duplicate using declaration - skip to avoid creating a spurious csym:nextSibling chain
     * that would cause Swig_symbol_clookup to bail out without resolving the using declaration. */
    return;
  } else if (cn != null) {
    append = n;
  } else if (cn == null) {
    /* No conflict. Add the symbol */
    Setattr(ccurrent, name, n);
  }

  /* Multiple entries in the C symbol table.   We append to the symbol table */
  if (append != null) {
    Node fn = null, pn = null;
    cn = Getattr(ccurrent, name);
    fn = cn;
    while (fn != null) {
      pn = fn;
      if (fn == append) {
        /* already added. Bail */
        return;
      }
      fn = Getattr(fn, "csym:nextSibling");
    }
    if (pn != null) {
      Setattr(pn, "csym:nextSibling", append);
    }
  }

  /* Special typedef handling.  When a typedef node is added to the symbol table, we
     might have to add a type alias.   This would occur if the typedef mapped to another
     scope in the system.  For example:

     class Foo {
     };

     typedef Foo OtherFoo;

     In this case, OtherFoo becomes an alias for Foo. */

  {
    Node td = n;
    while (td != null && ((Equal(nodeType(td), "cdecl") && Checkattr(td, "storage", "typedef")) || (Equal(nodeType(td), "using") && Getattr(n, "namespace") == null))) {
      SwigType type;
      Node td1;
      bool using_not_typedef = Equal(nodeType(td), "using");
      type = Copy(Getattr(td, using_not_typedef ? "uname" : "type"));
      SwigType_push(type, Getattr(td, "decl"));
      td1 = Swig_symbol_clookup_check(type, null, symbol_no_constructor);

      /* Fix pathetic case #1214313:

         class Foo
         {
         };

         typedef Foo FooBar;

         class CBaz
         {
         public:
         typedef FooBar Foo;
         };

         ie, when Foo -> FooBar -> Foo, jump one scope up when possible.

       */
      if (td1 != null) {
        Doh st = null;
        Doh sn = Getattr(td, "name");
        if (Equal(nodeType(td1), "cdecl") && Checkattr(td1, "storage", "typedef"))
          st = Getattr(td1, "type");
        else if (Equal(nodeType(td1), "using") && Getattr(td1, "namespace") == null)
          st = Getattr(td1, "uname");
        if (st != null && sn != null && Equal(st, sn)) {
          Symtab sc = Getattr(current_symtab, "parentNode");
          if (sc != null)
            td1 = Swig_symbol_clookup_check(type, sc, symbol_no_constructor);
        }
      }

      Delete(type);
      if (td1 == td)
        break;
      td = td1;
      if (td != null) {
        Symtab st = Getattr(td, "symtab");
        if (st != null) {
          Swig_symbol_alias(Getattr(n, "name"), st);
          break;
        }
      }
    }
  }
}

/* -----------------------------------------------------------------------------
 * template_parameter_lists_equivalent()
 *
 * Whether function templates 'a' and 'b' have template parameter lists of the same length and kinds, in which each
 * pack is a pack and each non-type parameter has the same type.  The names of the parameters and their defaults play
 * no part, so 'template<class T>' is equivalent to 'template<typename U = int>' but not to 'template<int N>'.  The
 * rest of a template head, the type-constraints and the requires-clause, is compared by Constraint_signatures_equal().
 * ----------------------------------------------------------------------------- */

private static bool template_parameter_lists_equivalent(Node a, Node b) {
  Parm pa = Getattr(a, "templateparms");
  Parm pb = Getattr(b, "templateparms");
  for (; pa != null && pb != null; pa = nextSibling(pa), pb = nextSibling(pb)) {
    SwigType ta = Getattr(pa, "type");
    SwigType tb = Getattr(pb, "type");
    bool istype = Parm_is_template_type_parm(pa);
    if (GetFlag(pa, "templatetemplate") != GetFlag(pb, "templatetemplate"))
      return false;
    if (GetFlag(pa, "templatetemplate"))
      continue;
    if (istype != Parm_is_template_type_parm(pb) || SwigType_isvariadic(ta) != SwigType_isvariadic(tb))
      return false;
    if (!istype && !Equal(ta, tb))
      return false;
  }
  return pa == null && pb == null;
}

/* -----------------------------------------------------------------------------
 * Swig_symbol_add()
 *
 * Adds a node to the symbol table.  Returns the node itself if successfully
 * added.  Otherwise, it returns the symbol table entry of the conflicting node.
 *
 * Also places the symbol in a behind-the-scenes C symbol table.  This is needed
 * for namespace support, type resolution, and other issues.
 * ----------------------------------------------------------------------------- */

private static Node symbol_add(Doh symname, Node n) {
  Hash c, cl = null;
  SwigType decl, ndecl;
  String cstorage, nstorage;
  int nt = 0, ct = 0;
  int pn = 0;
  int u1 = 0, u2 = 0;
  String name, overname;

  /* See if the node has a name.  If so, we place in the C symbol table for this
     scope. We don't worry about overloading here---the primary purpose of this
     is to record information for type/name resolution for later. Conflicts
     in C namespaces are errors, but these will be caught by the C++ compiler
     when compiling the wrapper code */

  /* There are a few options for weak symbols.  A "weak" symbol
     is any symbol that can be replaced by another symbol in the C symbol
     table.  An example would be a forward class declaration.  A forward
     class sits in the symbol table until a real class declaration comes along.

     Certain symbols are marked as "sym:typename".  These are important
     symbols related to the C++ type-system and take precedence in the C
     symbol table.  An example might be code like this:

     template<class T> T foo(T x);
     int foo(int);

     In this case, the template is marked with "sym:typename" so that it
     stays in the C symbol table (so that it can be expanded using %template).
   */

  name = Getattr(n, "name");
  if (name != null && Len(name) != 0) {
    Swig_symbol_cadd(name, n);
  }

  /* No symbol name defined.  We return. */
  if (symname == null) {
    return n;
  }

  /* If node is ignored. We don't proceed any further */
  if (GetFlag(n, "feature:ignore"))
    return n;

  /* See if the symbol already exists in the table */
  c = Getattr(current, symname);

  /* Check for a weak symbol.  A weak symbol is allowed to be in the
     symbol table, but is silently overwritten by other symbols.  An example
     would be a forward class declaration.  For instance:

     class Foo;

     In this case, "Foo" sits in the symbol table.  However, the
     definition of Foo would replace the entry if it appeared later. */

  if (c != null && Getattr(c, "sym:weak") != null) {
    c = null;
  }
  if (c != null) {
    /* There is a symbol table conflict.  There are a few cases to consider here:
       (1) A conflict between a class/enum and a typedef declaration is okay.
       In this case, the symbol table entry is set to the class/enum declaration
       itself, not the typedef.
       (2) A conflict between namespaces is okay--namespaces are open
       (3) Otherwise, overloading is only allowed for functions
       (4) This special case is okay: a class template instantiated with same name as the template's name
     */

    /* Check for namespaces */
    Doh ntype = Getattr(n, "nodeType");
    if ((Equal(ntype, Getattr(c, "nodeType"))) && ((Equal(ntype, "namespace")))) {
      // REVIEW: C# forbids a second 'cl' in a nested scope. Renamed the inner local to 'ncl'.
      Node ncl, pcl = null;
      ncl = c;
      while (ncl != null) {
        pcl = ncl;
        ncl = Getattr(ncl, "sym:nextSibling");
      }
      Setattr(pcl, "sym:nextSibling", n);
      Setattr(n, "sym:symtab", current_symtab);
      Setattr(n, "sym:name", symname);
      Setattr(n, "sym:previousSibling", pcl);
      return n;
    }

    /* Special case: class template instantiated with same name as the template's name eg: %template(X) X<int>; */
    if (Equal(nodeType(c), "template")) {
      Doh nt1 = Getattr(c, "templatetype");
      Doh nt2 = nodeType(n);
      if (Equal(nt1, "class") && Equal(nt1, nt2)) {
        if (Getattr(n, "template") != null) {
          /* Finally check that another %template with same name doesn't already exist */
          if (Getattr(c, "sym:nextSibling") == null) {
            Setattr(c, "sym:nextSibling", n);
            Setattr(n, "sym:symtab", current_symtab);
            Setattr(n, "sym:name", symname);
            Setattr(n, "sym:previousSibling", c);
            return n;
          }
        }
      }
    }

    if (Getattr(n, "allows_typedef") != null)
      nt = 1;
    if (Getattr(c, "allows_typedef") != null)
      ct = 1;
    if (nt != 0 || ct != 0) {
      Node td, other;
      Doh s;
      /* At least one of the nodes allows typedef overloading.  Make sure that
         both don't--this would be a conflict */

      if (nt != 0 && ct != 0)
        return c;

      /* Figure out which node allows the typedef */
      if (nt != 0) {
        td = n;
        other = c;
      } else {
        td = c;
        other = n;
      }
      /* Make sure the other node is a typedef */
      s = Getattr(other, "storage");
      if (s == null || (!Equal(s, "typedef")))
        return c; /* No.  This is a conflict */

      /* Hmmm.  This appears to be okay.  Make sure the symbol table refers to the allow_type node */

      Setattr(n, "sym:symtab", current_symtab);
      Setattr(n, "sym:name", symname);
      if (td == n) {
        Setattr(current, symname, td);
      }
      return n;
    }

    decl = Getattr(c, "decl");
    ndecl = Getattr(n, "decl");

    {
      Doh nt1, nt2;
      nt1 = Getattr(n, "nodeType");
      if (Equal(nt1, "template"))
        nt1 = Getattr(n, "templatetype");
      nt2 = Getattr(c, "nodeType");
      if (Equal(nt2, "template"))
        nt2 = Getattr(c, "templatetype");
      if (Equal(nt1, "using"))
        u1 = 1;
      if (Equal(nt2, "using"))
        u2 = 1;

      if ((!Equal(nt1, nt2)) && !(u1 != 0 || u2 != 0))
        return c;
    }
    if (!(u1 != 0 || u2 != 0)) {
      if ((!SwigType_isfunction(decl)) || (!SwigType_isfunction(ndecl))) {
        /* Symbol table conflict */
        return c;
      }
    }

    /* Hmmm. Declarator seems to indicate that this is a function */
    /* Look at storage class to see if compatible */
    cstorage = Getattr(c, "storage");
    nstorage = Getattr(n, "storage");

    /* If either one is declared as typedef, forget it. We're hosed */
    if (Cmp(cstorage, "typedef") == 0) {
      return c;
    }
    if (Cmp(nstorage, "typedef") == 0) {
      return c;
    }

    /* Okay. Walk down the list of symbols and see if we get a declarator match */
    {
      // REVIEW: C# forbids a second 'nt' in a nested scope. Renamed the inner local to 'nt_str'.
      Doh nt_str = Getattr(n, "nodeType");
      bool n_template = Equal(nt_str, "template") && Checkattr(n, "templatetype", "cdecl");
      bool n_plain_cdecl = Equal(nt_str, "cdecl");
      Node cn = c;
      pn = 0;
      while (cn != null) {
        decl = Getattr(cn, "decl");
        if (!(u1 != 0 || u2 != 0)) {
          if (Cmp(ndecl, decl) == 0) {
            /* Declarator conflict */
            /* Now check we don't have a non-templated function overloaded by a templated function with same params,
             * eg void foo(); template<typename> void foo(); */
            Doh cnt = Getattr(cn, "nodeType");
            bool cn_template = Equal(cnt, "template") && Checkattr(cn, "templatetype", "cdecl");
            bool cn_plain_cdecl = Equal(cnt, "cdecl");
            /* A requires-clause and a template parameter's type-constraint are part of a function
             * template's signature ([temp.over.link]), so two function templates whose constraints
             * differ are distinct overloads rather than a redeclaration. */
            bool constraints_differ = n_template && cn_template && !Constraint_signatures_equal(n, cn);
            /* Function templates with different template parameter lists, such as 'template<class T> int f()' and
             * 'template<int N> int f()', are distinct overloads too. */
            bool template_parameter_lists_differ = n_template && cn_template && !template_parameter_lists_equivalent(n, cn);
            if (!((n_template && cn_plain_cdecl) || (cn_template && n_plain_cdecl)) && !constraints_differ && !template_parameter_lists_differ) {
              /* found a conflict */
              return cn;
            }
          }
        }
        cl = cn;
        cn = Getattr(cn, "sym:nextSibling");
        pn++;
      }
    }
    /* Well, we made it this far.  Guess we can drop the symbol in place */
    Setattr(n, "sym:symtab", current_symtab);
    Setattr(n, "sym:name", symname);
    /* Printf(stdout,"%s %p\n", Getattr(n,"sym:overname"), current_symtab); */
    // REVIEW: assert is not in src/Swig. Use the project assert helper if one exists.
    System.Diagnostics.Trace.Assert(Getattr(n, "sym:overname") == null);
    overname = NewStringf("__SWIG_%d", pn);
    Setattr(n, "sym:overname", overname);
    /*Printf(stdout,"%s %s %s\n", symname, Getattr(n,"decl"), Getattr(n,"sym:overname")); */
    Setattr(cl, "sym:nextSibling", n);
    Setattr(n, "sym:previousSibling", cl);
    Setattr(cl, "sym:overloaded", c);
    Setattr(n, "sym:overloaded", c);
    Delete(overname);
    return n;
  }

  /* No conflict.  Just add it */
  Setattr(n, "sym:symtab", current_symtab);
  Setattr(n, "sym:name", symname);
  /* Printf(stdout,"%s\n", Getattr(n,"sym:overname")); */
  overname = NewStringf("__SWIG_%d", pn);
  Setattr(n, "sym:overname", overname);
  Delete(overname);
  /* Printf(stdout,"%s %s %s\n", symname, Getattr(n,"decl"), Getattr(n,"sym:overname")); */
  Setattr(current, symname, n);
  return n;
}

public static Node Swig_symbol_add(Doh symname, Node n) {
  Node nn = symbol_add(symname, n);
  /* Always set the symtab to have correct scope in case of error reporting */
  if (Getattr(n, "sym:symtab") == null)
    Setattr(n, "sym:symtab", current_symtab);
  return nn;
}

/* -----------------------------------------------------------------------------
 * Swig_symbol_conflict_warn()
 *
 * Issue warnings for node n if it conflicts with node c after calling
 * Swig_symbol_add().
 * ----------------------------------------------------------------------------- */

public static void Swig_symbol_conflict_warn(Node n, Node c, Doh symname, int inclass) {
  Doh e = NewStringEmpty();
  Doh en = NewStringEmpty();
  Doh ec = NewStringEmpty();
  Doh symname_stripped = SwigType_templateprefix(symname);
  Doh n_name_stripped = SwigType_templateprefix(Getattr(n, "name"));
  Doh c_name_stripped = SwigType_templateprefix(Getattr(c, "name"));
  bool redefined = Swig_need_redefined_warn(n, c, inclass);
  bool constrained = Constraint_differently_constrained(n, c);
  Doh n_name_decl = Swig_name_decl(n);
  Doh c_name_decl = Swig_name_decl(c);
  if (constrained) {
    /* Two declarations differing by their constraints are distinct C++ overloads, but SWIG does not evaluate a
     * constraint and so cannot tell which one an instantiation selects. */
    Printf(en, "Declaration of '%s' as %s differing only by a constraint is ignored,", symname_stripped, n_name_decl);
    Printf(ec, "previous declaration of '%s' as %s is used instead.", symname_stripped, c_name_decl);
  } else {
    if (redefined) {
      Printf(en, "Redefinition of identifier '%s'", symname_stripped);
      Printf(ec, "previous definition of '%s'", symname_stripped);
    } else {
      Printf(en, "Redundant redeclaration of identifier '%s'", symname_stripped);
      Printf(ec, "previous declaration of '%s'", symname_stripped);
    }
    if (!Equal(symname_stripped, n_name_stripped))
      Printf(en, " (Renamed from '%s')", SwigType_namestr(n_name_stripped));
    if (!Equal(symname_stripped, c_name_stripped))
      Printf(ec, " (Renamed from '%s')", SwigType_namestr(c_name_stripped));
    if (!Equal(n_name_stripped, n_name_decl))
      Printf(en, " as %s", n_name_decl);
    if (!Equal(c_name_stripped, c_name_decl))
      Printf(ec, " as %s", c_name_decl);
    Printf(en, " ignored,");
    Printf(ec, ".");
  }
  // REVIEW: SWIG_WARN_NODE_BEGIN and SWIG_WARN_NODE_END are C macros. No port exists yet.
  SWIG_WARN_NODE_BEGIN(n);
  if (constrained) {
    Swig_warning(WARN_PARSE_CONSTRAINED_REDECLARATION, Getfile(n), Getline(n), "%s\n", en);
    Swig_warning(WARN_PARSE_CONSTRAINED_REDECLARATION, Getfile(c), Getline(c), "%s\n", ec);
  } else if (redefined) {
    Swig_warning(WARN_PARSE_REDEFINED, Getfile(n), Getline(n), "%s\n", en);
    Swig_warning(WARN_PARSE_REDEFINED, Getfile(c), Getline(c), "%s\n", ec);
  } else if (Strstr(Getattr(n, "storage"), "friend") < 0 && Strstr(Getattr(c, "storage"), "friend") < 0) {
    Swig_warning(WARN_PARSE_REDUNDANT, Getfile(n), Getline(n), "%s\n", en);
    Swig_warning(WARN_PARSE_REDUNDANT, Getfile(c), Getline(c), "%s\n", ec);
  }
  SWIG_WARN_NODE_END(n);
  Printf(e, "%s:%d:%s\n%s:%d:%s\n", Getfile(n), Getline(n), en, Getfile(c), Getline(c), ec);
  Setattr(n, "error", e);
  Delete(c_name_decl);
  Delete(n_name_decl);
  Delete(symname_stripped);
  Delete(c_name_stripped);
  Delete(n_name_stripped);
  Delete(e);
  Delete(en);
  Delete(ec);
}

/* -----------------------------------------------------------------------------
 * symbol_lookup()
 *
 * Internal function to look up a name in the symbol table supplied in symtab.
 * It searches that scope's own csymtab and then, recursively, each inherited
 * scope; it does not climb to the enclosing scopes.  Climbing to the enclosing
 * scopes is the caller's responsibility (see the parentNode loop in
 * Swig_symbol_clookup()), so inherited scopes are searched before enclosing ones.
 *
 * This function operates in the C namespace, not the target namespace.
 *
 * The checkfunc function is an optional callback that can be used to verify a particular
 * symbol match.   This is only used in some of the more exotic parts of SWIG. For instance,
 * verifying that a class hierarchy implements all pure virtual methods.  A checkfunc may
 * return a node further down the csym:nextSibling chain than the one passed to it.
 *
 * A checkfunc tests the target symbol named by 'name', so it must not be passed when 'name'
 * is a scope qualifier rather than the target.  A namespace or class naming an enclosing or
 * inherited scope is never the target, and a checkfunc such as symbol_is_template would
 * reject it and the lookup would wrongly fail.  When resolving a qualified name, resolve the
 * scope qualifier with a null checkfunc and only apply the checkfunc to the final target
 * symbol - see symbol_lookup_qualified().
 * ----------------------------------------------------------------------------- */

private static Node _symbol_lookup(Doh name, Symtab symtab, Func<Node, Node> checkfunc) {
  Node n;
  List inherit;
  Hash sym = Getattr(symtab, "csymtab");
  if (Getmark(symtab) != 0)
    return null;
  Setmark(symtab, 1);

  n = Getattr(sym, name);

#if SWIG_DEBUG
  Printf(stderr, "symbol_look %s %p %p %s\n", name, n, symtab, Getattr(symtab, "name"));
#endif

  if (n != null) {
    /* if checkfunc is defined.  Call it to determine a match */
    if (checkfunc != null) {
      Node cn = checkfunc(n);
      if (cn != null) {
        Setmark(symtab, 0);
        /* Note that checkfunc can return n != cn, where cn could be a node further down the csym linked list starting at n */
        return cn;
      }
    } else {
      Setmark(symtab, 0);
      return n;
    }
  }

  if (n == null && SwigType_istemplate(name)) {
    Doh dname = null;
    Setmark(symtab, 0);
    dname = Swig_symbol_template_deftype(name, symtab);
    if (!Equal(dname, name)) {
      n = _symbol_lookup(dname, symtab, checkfunc);
    }
    Delete(dname);
    if (n != null)
      return n;
    Setmark(symtab, 1);
  }

  inherit = Getattr(symtab, "inherit");
  if (inherit != null && use_inherit != 0) {
    int i, len;
    len = Len(inherit);
    for (i = 0; i < len; i++) {
      n = _symbol_lookup(name, Getitem(inherit, i), checkfunc);
      if (n != null) {
        Setmark(symtab, 0);
        return n;
      }
    }
  }

  Setmark(symtab, 0);
  return null;
}


/* -----------------------------------------------------------------------------
 * symbol_lookup()
 * ----------------------------------------------------------------------------- */

static Node symbol_lookup(Doh name, Symtab symtab, Func<Node, Node> checkfunc) {
  Node n = null;
  if (DohCheck(name)) {
    n = _symbol_lookup(name, symtab, checkfunc);
  } else {
    String sname = NewString(name);
    n = _symbol_lookup(sname, symtab, checkfunc);
    Delete(sname);
  }
  return n;
}

/* -----------------------------------------------------------------------------
 * symbol_lookup_qualified()
 * ----------------------------------------------------------------------------- */

static Node symbol_lookup_qualified(Doh name, Symtab symtab, String prefix, int local, Func<Node, Node> checkfunc) {
  /* This is a little funky, we search by fully qualified names */

  if (symtab == null)
    return null;
  if (prefix == null) {
    Node n;
    String bname = null;
    String sprefix = null; // REVIEW: C shadows the parameter 'prefix' here. C# does not allow that, so the local is renamed.
    Swig_scopename_split(name, out sprefix, out bname); // REVIEW: Assumes Swig_scopename_split takes out parameters.
    n = symbol_lookup_qualified(bname, symtab, sprefix, local, checkfunc);
    Delete(bname);
    Delete(sprefix);
    return n;
  } else {
    Symtab st;
    Node n = null;
    /* Make qualified name of current scope */
    String qalloc = null;
    String qname = Swig_symbol_qualifiedscopename(symtab);
    Doh cqname;
    if (qname != null) {
      if (Len(qname) != 0) {
        if (prefix != null && Len(prefix) != 0) {
          Printv(qname, "::", prefix, NIL);
        }
      } else {
        Append(qname, prefix);
      }
      qalloc = qname;
      cqname = qname;
    } else {
      cqname = prefix;
    }
    st = Getattr(symtabs, cqname);
    /* Found a scope match */
    if (st != null) {
      if (name == null) {
        if (qalloc != null)
          Delete(qalloc);
        return st;
      }
      n = symbol_lookup(name, st, checkfunc);
    }
    if (qalloc != null)
      Delete(qalloc);

    if (n == null) {
      if (local == 0) {
        Node pn = Getattr(symtab, "parentNode");
        if (pn != null)
          n = symbol_lookup_qualified(name, pn, prefix, local, checkfunc);

        /* Check inherited scopes */
        if (n == null) {
          List inherit = Getattr(symtab, "inherit");
          if (inherit != null && use_inherit != 0) {
            int i, len;
            len = Len(inherit);
            for (i = 0; i < len; i++) {
              /* The prefix is a scope qualifier, so resolve it without checkfunc. checkfunc filters the
                 target symbol name, but name is not part of the prefix. The checkfunc is applied to name below. */
              Node prefix_node = symbol_lookup(prefix, Getitem(inherit, i), null);
              if (prefix_node != null) {
                Node prefix_symtab = Getattr(prefix_node, "symtab");
                if (prefix_symtab != null) {
                  n = symbol_lookup(name, prefix_symtab, checkfunc);
                  break;
                }
              }
            }
          }
        }
      } else {
        n = null;
      }
    }
    return n;
  }
}

/* -----------------------------------------------------------------------------
 * symbol_scope_lookup()
 *
 * Resolve a scope qualifier that may contain typedefs naming a class/struct
 * scope and return the resolved scope's symbol table. For example, given the
 * qualifier 'UBC::Me' where both UBC and Me are typedefs for a class, this
 * returns that class's symbol table. Returns 0 if the qualifier cannot be
 * resolved to a scope.
 * ----------------------------------------------------------------------------- */

static Symtab symbol_scope_lookup(String qualifier, Symtab symtab) {
  Node n = Swig_symbol_clookup(qualifier, symtab);
  int via_typedef = 0;
  while (n != null) {
    Symtab st = Getattr(n, "symtab");
    if (st != null)
      /* Only resolve a qualifier that is reached through a typedef. A qualifier that resolves
         directly to a class or namespace scope (for example a namespace made visible by a using
         namespace directive) is left to the normal lookup - resolving it here would produce a
         non-canonical scope name that does not match the type's registered name at runtime. */
      return via_typedef != 0 ? st : null;
    /* Not a scope itself - if it is a typedef to a class/struct, follow the typedef target */
    if (Checkattr(n, "nodeType", "cdecl") && Checkattr(n, "storage", "typedef")) {
      SwigType type = Getattr(n, "type");
      if (type != null && SwigType_issimple(type)) {
        Symtab ntab = Getattr(n, "sym:symtab");
        Node nn = Swig_symbol_clookup(type, ntab);
        if (nn == null && SwigType_istemplate(type)) {
          /* Reduce and fully qualify the template instantiation (eg 'TBase<(IntAlias)>' to
             'TBase<(int)>', or qualify a template name imported by a using declaration). The
             %template instantiation scope is registered under its fully qualified name, so this
             lets the lookup below find it. */
          SwigType reduced = Swig_symbol_typedef_reduce(type, ntab);
          SwigType qualified = Swig_symbol_type_qualify(reduced, ntab);
          nn = Swig_symbol_clookup(qualified, ntab);
          Delete(qualified);
          Delete(reduced);
        }
        if (nn != null && nn != n) {
          n = nn;
          via_typedef = 1;
          continue;
        }
      }
    }
    break;
  }
  return null;
}

/* -----------------------------------------------------------------------------
 * symbol_clookup_typedef_scope()
 *
 * Fallback lookup for a qualified name whose scope qualifier contains typedefs,
 * such as the member 'Integer' in 'UBC::Me::Integer' where UBC and Me are
 * typedefs for a class. symbol_lookup_qualified() only matches scope qualifiers
 * against registered scope names, so it does not resolve typedefs that appear as
 * a scope qualifier. Here the qualifier is resolved to its real scope first and
 * the base name is then looked up in that scope.
 * ----------------------------------------------------------------------------- */

static Node symbol_clookup_typedef_scope(String name, Symtab symtab, Func<Node, Node> checkfunc) {
  Node n = null;
  String prefix = Swig_scopename_prefix(name);
  if (prefix != null && !SwigType_istemplate(prefix)) {
    String @base = Swig_scopename_last(name);
    String prefixbase = Swig_scopename_last(prefix);
    /* Only resolve a typedef or namespace scope qualifier here. Skip:
       - a template instantiation qualifier (eg 'Base<T>::member'), handled elsewhere;
       - an inheriting-constructor using declaration (eg 'using Base::Base'), where the member
         name matches the qualifier.  Resolving the qualifier scope of such a declaration would
         follow the constructor using declaration back to itself; it is handled by the
         constructor logic, not as a member. */
    if (!Equal(@base, prefixbase)) {
      Symtab scope = symbol_scope_lookup(prefix, symtab);
      if (scope != null)
        n = symbol_lookup(@base, scope, checkfunc);
    }
    Delete(prefixbase);
    Delete(@base);
  }
  Delete(prefix);
  return n;
}

/* -----------------------------------------------------------------------------
 * Swig_symbol_clookup_resolve_typedef()
 *
 * This function is identical to Swig_symbol_clookup() except that it
 * additionally follows any chain of typedef declarations to the node the name
 * ultimately refers to.
 * ----------------------------------------------------------------------------- */

public static Node Swig_symbol_clookup_resolve_typedef(Doh name, Symtab n) {
  Node s = Swig_symbol_clookup(name, n);
  while (s != null && Equal(nodeType(s), "cdecl")) {
    if (Checkattr(s, "storage", "typedef")) {
      Node next = Swig_symbol_clookup(Getattr(s, "type"), Getattr(s, "sym:symtab"));
      if (next == s)
        break; /* A self-referential typedef such as 'typedef struct foo foo;'. */
      s = next;
    } else
      break;
  }
  return s;
}

/* -----------------------------------------------------------------------------
 * Swig_symbol_clookup()
 *
 * Convenience wrapper around Swig_symbol_clookup_check() with no checkfunc
 * callback.
 * ----------------------------------------------------------------------------- */

public static Node Swig_symbol_clookup(Doh name, Symtab n) {
  return Swig_symbol_clookup_check(name, n, null);
}

/* -----------------------------------------------------------------------------
 * Swig_symbol_clookup_check()
 *
 * Look up a symbol in the symbol table. This uses the C name, not scripting
 * names. Note: If we come across a using declaration, we follow it to get the
 * real node. Any using directives are also followed (but this is implemented in
 * symbol_lookup()).
 *
 * A checkfunc callback may be supplied to determine a symbol match. The purpose
 * is to support complicated algorithms that need to examine multiple definitions
 * of the same symbol that might appear in an inheritance hierarchy.
 * ----------------------------------------------------------------------------- */

public static Node Swig_symbol_clookup_check(Doh name, Symtab n, Func<Node, Node> checkfunc) {
  Hash hsym = null;
  Node s = null;

  if (n == null) {
    hsym = current_symtab;
  } else {
    if (!Checkattr(n, "nodeType", "symboltable")) {
      n = Getattr(n, "sym:symtab");
    }
    System.Diagnostics.Debug.Assert(n != null); // REVIEW: C assert() is mapped to Debug.Assert.
    if (n != null) {
      hsym = n;
    }
  }

  if (Swig_scopename_check(name)) {
    string cname = Char(name);
    if (strncmp(cname, "::", 2) == 0) {
      String nname = NewString(cname.Substring(2));
      if (Swig_scopename_check(nname)) {
        s = symbol_lookup_qualified(nname, global_scope, null, 0, checkfunc);
      } else {
        s = symbol_lookup(nname, global_scope, checkfunc);
      }
      Delete(nname);
    } else {
      String prefix = Swig_scopename_prefix(name);
      if (prefix != null) {
        s = symbol_lookup_qualified(name, hsym, null, 0, checkfunc);
        if (s == null)
          s = symbol_clookup_typedef_scope(name, hsym, checkfunc);
        Delete(prefix);
        if (s == null) {
          return null;
        }
      }
    }
  }
  if (s == null) {
    while (hsym != null) {
      s = symbol_lookup(name, hsym, checkfunc);
      if (s != null)
        break;
      hsym = Getattr(hsym, "parentNode");
      if (hsym == null)
        break;
    }
  }

  /* Check if s is a 'using' node */
  while (s != null && Checkattr(s, "nodeType", "using")) {
    if (Getattr(s, "csym:nextSibling") != null) {
      /* overloaded using declarations and method declarations - don't chase the using declarations up the inheritance hierarchy  */
      break;
    } else {
      String uname = Getattr(s, "uname");
      Symtab un = Getattr(s, "sym:symtab");
      Node ss = (!Equal(name, uname) || (un != n)) ? Swig_symbol_clookup_check(uname, un, checkfunc) : null; /* avoid infinity loop */
      if (ss == null && checkfunc == null) {
        SWIG_WARN_NODE_BEGIN(s); // REVIEW: SWIG_WARN_NODE_BEGIN and SWIG_WARN_NODE_END are kept as macro calls.
        Swig_warning(WARN_PARSE_USING_UNDEF, Getfile(s), Getline(s), "Nothing known about '%s'.\n", SwigType_namestr(uname));
        SWIG_WARN_NODE_END(s);
      }
      s = ss;
    }
  }
  return s;
}

/* -----------------------------------------------------------------------------
 * Swig_symbol_clookup_local()
 *
 * Convenience wrapper around Swig_symbol_clookup_local_check() with no checkfunc
 * callback.
 * ----------------------------------------------------------------------------- */

public static Node Swig_symbol_clookup_local(Doh name, Symtab n) {
  return Swig_symbol_clookup_local_check(name, n, null);
}

/* -----------------------------------------------------------------------------
 * Swig_symbol_clookup_local_check()
 *
 * Same as Swig_symbol_clookup_check but parent nodes are not searched, that is,
 * just this symbol table is searched.
 * ----------------------------------------------------------------------------- */

public static Node Swig_symbol_clookup_local_check(Doh name, Symtab n, Func<Node, Node> checkfunc) {
  Hash hsym;
  Node s = null;

  if (n == null) {
    hsym = current_symtab;
  } else {
    if (!Checkattr(n, "nodeType", "symboltable")) {
      n = Getattr(n, "sym:symtab");
    }
    System.Diagnostics.Debug.Assert(n != null); // REVIEW: C assert() is mapped to Debug.Assert.
    hsym = n;
  }

  if (Swig_scopename_check(name)) {
    string cname = Char(name);
    if (strncmp(cname, "::", 2) == 0) {
      String nname = NewString(cname.Substring(2));
      if (Swig_scopename_check(nname)) {
        s = symbol_lookup_qualified(nname, global_scope, null, 0, checkfunc);
      } else {
        s = symbol_lookup(nname, global_scope, checkfunc);
      }
      Delete(nname);
    } else {
      s = symbol_lookup_qualified(name, hsym, null, 0, checkfunc);
    }
  }
  if (s == null) {
    s = symbol_lookup(name, hsym, checkfunc);
  }

  /* Check if s is a 'using' node */
  while (s != null && Checkattr(s, "nodeType", "using")) {
    if (Getattr(s, "csym:nextSibling") != null) {
      /* overloaded using declarations and method declarations - don't chase the using declarations up the inheritance hierarchy  */
      break;
    } else {
      String uname = Getattr(s, "uname");
      Symtab un = Getattr(s, "sym:symtab");
      Node ss = Swig_symbol_clookup_local_check(uname, un, checkfunc);
      if (ss == null && checkfunc == null) {
        SWIG_WARN_NODE_BEGIN(s); // REVIEW: SWIG_WARN_NODE_BEGIN and SWIG_WARN_NODE_END are kept as macro calls.
        Swig_warning(WARN_PARSE_USING_UNDEF, Getfile(s), Getline(s), "Nothing known about '%s'.\n", SwigType_namestr(uname));
        SWIG_WARN_NODE_END(s);
      }
      s = ss;
    }
  }
  return s;
}

/* -----------------------------------------------------------------------------
 * Swig_symbol_clookup_no_inherit()
 *
 * Symbol lookup like Swig_symbol_clookup but does not follow using directives.
 * Using declarations are followed.
 * ----------------------------------------------------------------------------- */

public static Node Swig_symbol_clookup_no_inherit(Doh name, Symtab n) {
  Node s = null;
  System.Diagnostics.Debug.Assert(use_inherit == 1); // REVIEW: C assert() is mapped to Debug.Assert.
  use_inherit = 0;
  s = Swig_symbol_clookup(name, n);
  use_inherit = 1;
  return s;
}

/* -----------------------------------------------------------------------------
 * Swig_symbol_cscope()
 *
 * Look up a scope name.
 * ----------------------------------------------------------------------------- */

public static Symtab Swig_symbol_cscope(Doh name, Symtab symtab) {
  string cname = Char(name);
  if (strncmp(cname, "::", 2) == 0)
    return symbol_lookup_qualified(null, global_scope, name, 0, null);
  return symbol_lookup_qualified(null, symtab, name, 0, null);
}

/* -----------------------------------------------------------------------------
 * Swig_symbol_remove()
 *
 * Remove a symbol. If the symbol is an overloaded function and the symbol removed
 * is not the last in the list of overloaded functions, then the overloaded
 * names (sym:overname attribute) are changed to start from zero, eg __SWIG_0.
 * ----------------------------------------------------------------------------- */

public static void Swig_symbol_remove(Node n) {
  Symtab symtab;
  String symname;
  Node symprev;
  Node symnext;
  Node fixovername = null;
  symtab = Getattr(n, "sym:symtab");  /* Get symbol table object */
  symtab = Getattr(symtab, "symtab"); /* Get actual hash table of symbols */
  symname = Getattr(n, "sym:name");
  symprev = Getattr(n, "sym:previousSibling");
  symnext = Getattr(n, "sym:nextSibling");

  /* If previous symbol, just fix the links */
  if (symprev != null) {
    if (symnext != null) {
      Setattr(symprev, "sym:nextSibling", symnext);
      fixovername = symprev; /* fix as symbol to remove is somewhere in the middle of the linked list */
    } else {
      Delattr(symprev, "sym:nextSibling");
    }
  } else {
    /* If no previous symbol, see if there is a next symbol */
    if (symnext != null) {
      Setattr(symtab, symname, symnext);
      fixovername = symnext; /* fix as symbol to remove is at head of linked list */
    } else {
      if (symname != null)
        Delattr(symtab, symname);
    }
  }
  if (symnext != null) {
    if (symprev != null) {
      Setattr(symnext, "sym:previousSibling", symprev);
    } else {
      Delattr(symnext, "sym:previousSibling");
    }
  }
  Delattr(n, "sym:symtab");
  Delattr(n, "sym:previousSibling");
  Delattr(n, "sym:nextSibling");
  Delattr(n, "csym:nextSibling");
  Delattr(n, "sym:overname");
  Delattr(n, "csym:previousSibling");
  Delattr(n, "sym:overloaded");

  Swig_symbol_fix_overname(fixovername);
}

/* -----------------------------------------------------------------------------
 * Swig_symbol_fix_overname()
 *
 * Fix/update the sym:overname attribute for all the overloaded names.
 * The sym:overname attributes are changed to start from zero, eg __SWIG_0.
 * Call this when the linked lists for overloaded methods are modified.
 * ----------------------------------------------------------------------------- */

public static void Swig_symbol_fix_overname(Node n) {
  if (n != null) {
    Node nn = n;
    Node head = n;
    int pn = 0;

    /* find head of linked list */
    while (nn != null) {
      head = nn;
      nn = Getattr(nn, "sym:previousSibling");
    }

    /* adjust all the sym:overname strings to start from 0 and increment by one */
    nn = head;
    while (nn != null) {
      String overname = NewStringf("__SWIG_%d", pn);
      Delattr(nn, "sym:overname");
      Setattr(nn, "sym:overname", overname);
      Delete(overname);
      pn++;
      nn = Getattr(nn, "sym:nextSibling");
    }
  }
}

/* -----------------------------------------------------------------------------
 * Swig_symbol_qualified()
 *
 * Return the qualified name of a symbol
 * ----------------------------------------------------------------------------- */

public static String Swig_symbol_qualified(Node n) {
  Hash symtab;
  if (Checkattr(n, "nodeType", "symboltable")) {
    symtab = n;
  } else {
    symtab = Getattr(n, "sym:symtab");
  }
  if (symtab == null)
    return NewStringEmpty();
  return Swig_symbol_qualifiedscopename(symtab);
}

/* -----------------------------------------------------------------------------
 * symbol_qualified_name()
 *
 * Return a copy of a symbol's name, qualified with the symbol's scope.  TypePass patches a class name
 * with its enclosing scope once the class contents have been traversed, so the name may or may not be
 * qualified already and the scope must not be added a second time (eg 'Space::Space::Point').
 * ----------------------------------------------------------------------------- */

static String symbol_qualified_name(Node n) {
  String name = Copy(Getattr(n, "name"));
  if (!Swig_scopename_check(name)) {
    String qname = Swig_symbol_qualified(n);
    if (qname != null && Len(qname) != 0) {
      Insert(name, 0, "::");
      Insert(name, 0, qname);
    }
    Delete(qname);
  }
  return name;
}

/* -----------------------------------------------------------------------------
 * Swig_symbol_isoverloaded()
 *
 * Check if a symbol is overloaded.  Returns the first symbol if so.
 * ----------------------------------------------------------------------------- */

public static Node Swig_symbol_isoverloaded(Node n) {
  return Getattr(n, "sym:overloaded");
}

/* -----------------------------------------------------------------------------
 * symbol_template_qualify()
 *
 * Internal function to create a fully qualified type name for templates
 * ----------------------------------------------------------------------------- */

/* This cache produces problems with OSS, don't active it */
/* #define SWIG_TEMPLATE_QUALIFY_CACHE */
static SwigType symbol_template_qualify(SwigType e, Symtab st) {
  String tprefix, tsuffix;
  SwigType qprefix;
  String targs;
  List targslist;
  Node tempn;
  Symtab tscope;
  Iterator ti;

  tprefix = SwigType_templateprefix(e);
  tsuffix = SwigType_templatesuffix(e);
  qprefix = Swig_symbol_type_qualify(tprefix, st);
  targs = SwigType_templateargs(e);
  targslist = SwigType_parmlist(targs);
  tempn = Swig_symbol_clookup_local(tprefix, st);
  tscope = tempn != null ? Getattr(tempn, "sym:symtab") : null;
  Append(qprefix, "<(");
  for (ti = First(targslist); ti.item != null;) {
    String vparm;
    /* TODO: the logic here should be synchronised with that in SwigType_typedef_qualified() */
    /* TODO: ti.item might be a non-type parameter possibly within (), eg: (std::is_integral_v<(A)>||std::is_same_v<(A,node_t)>) */
    String qparm = Swig_symbol_type_qualify(ti.item, st);
    if (tscope != null && (tscope != st)) {
      String ty = Swig_symbol_type_qualify(qparm, tscope);
      Delete(qparm);
      qparm = ty;
    }

    vparm = Swig_symbol_template_param_eval(qparm, st);
    Append(qprefix, vparm);
    ti = Next(ti);
    if (ti.item != null) {
      Putc(',', qprefix);
    }
    Delete(qparm);
    Delete(vparm);
  }
  Append(qprefix, ")>");
  Append(qprefix, tsuffix);
  Delete(tprefix);
  Delete(tsuffix);
  Delete(targs);
  Delete(targslist);

  return qprefix;
}

/* Symbol lookup check function that rejects constructor nodes, including the using
 * declaration nodes that inherit base constructors (which carry the class name).
 *
 * A constructor shares its enclosing class' name and occupies that name's slot in
 * the class' own csymtab.  A type lookup of the class name from within that scope
 * therefore finds the constructor; rejecting it lets the lookup fall through to the
 * class itself (found by climbing to the enclosing scope, or as a base class name
 * added to a derived scope by Swig_symbol_inherit()), which is what a type qualifier
 * names. */
static Node symbol_no_constructor(Node n) {
  return (Checkattr(n, "nodeType", "constructor") || (Checkattr(n, "nodeType", "using") && GetFlag(n, "usingctor"))) ? null : n;
}

static Node symbol_is_template(Node n) {
  return Checkattr(n, "nodeType", "template") ? n : null;
}

/* -----------------------------------------------------------------------------
 * Swig_symbol_type_qualify()
 *
 * Create a fully qualified type name
 * Note: Does not resolve a constructor if passed in as the 'type'.
 * ----------------------------------------------------------------------------- */

public static SwigType Swig_symbol_type_qualify(SwigType t, Symtab st) {
  List elements;
  String result = NewStringEmpty();
  int i, len;
  string c = Char(t);
  if (strncmp(c, "::", 2) == 0) {
    Append(result, t);
    return result;
  }

  elements = SwigType_split(t);

  len = Len(elements);
  for (i = 0; i < len; i++) {
    String e = Getitem(elements, i);
    if (SwigType_issimple(e)) {
      Node n = null;
      /* A scope qualifier that is a typedef resolving to a template instantiation must keep its
         template arguments during qualification.  For the C++11 alias 'using NodeIT = NodeI<LinksT>;'
         used as the qualifier in 'NodeIT::owners', rewrite it to the template-id 'NodeI<(LinksT)>::owners'
         so the template handling below preserves the arguments; otherwise the qualifier is reduced to the
         bare template name 'NodeI' and the arguments are lost, leaving template parameters unexpanded in
         the wrapped member's type. */
      String eprefix = Swig_scopename_check(e) && !SwigType_istemplate(e) ? Swig_scopename_prefix(e) : null;
      if (eprefix != null) {
        String elast = Swig_scopename_last(e);
        String eprefixlast = Swig_scopename_last(eprefix);
        /* Skip an inheriting-constructor using declaration (using Base::Base), where the unqualified-id
           matches the qualifier's last component.  That is handled by the constructor logic, not here. */
        if (!Equal(elast, eprefixlast)) {
          Node pn = Swig_symbol_clookup(eprefix, st);
          if (pn != null && Checkattr(pn, "storage", "typedef")) {
            SwigType pt = Getattr(pn, "type");
            if (pt != null && SwigType_istemplate(pt)) {
              /* Reduce typedefs in the template arguments so the qualifier names the registered
                 instantiation scope (eg 'TBase<(IntAlias)>' becomes 'TBase<(int)>').  The template-id
                 itself is kept rather than fully qualified - qualifying a bare template-id collapses it
                 back to the template name and loses the arguments again. */
              Symtab ptab = Getattr(pn, "sym:symtab");
              SwigType reduced = Swig_symbol_typedef_reduce(pt, ptab);
              Clear(e);
              Printf(e, "%s::%s", reduced, elast);
              Delete(reduced);
            }
          }
        }
        Delete(eprefixlast);
        Delete(elast);
        Delete(eprefix);
      }
      /* Note: the unary scope operator (::) is being removed from the template parameters here. */
      n = Swig_symbol_clookup_check(e, st, symbol_no_constructor);
      if (n != null) {
        String qname = symbol_qualified_name(n);
        Clear(e);
        Append(e, qname);
        Delete(qname);
      } else if (SwigType_istemplate(e)) {
        SwigType ty = symbol_template_qualify(e, st);
        Clear(e);
        Append(e, ty);
        Delete(ty);
      }
      if (strncmp(Char(e), "::", 2) == 0) {
        Delitem(e, 0);
        Delitem(e, 0);
      }
      Append(result, e);
    } else if (SwigType_isfunction(e)) {
      List parms = SwigType_parmlist(e);
      String s = NewString("f(");
      Iterator pi = First(parms);
      while (pi.item != null) {
        String pf = Swig_symbol_type_qualify(pi.item, st);
        Append(s, pf);
        pi = Next(pi);
        if (pi.item != null) {
          Append(s, ",");
        }
        Delete(pf);
      }
      Append(s, ").");
      Append(result, s);
      Delete(parms);
      Delete(s);
    } else {
      Append(result, e);
    }
  }
  Delete(elements);

  return result;
}

/* -----------------------------------------------------------------------------
 * Swig_symbol_template_reduce()
 * Resolves template parameter types
 * For example:
 *   typedef int Int;
 *   typedef Int Integer;
 * with input:
 *   Foo<(Int,Integer)>
 * returns:
 *   Foo<(int,int)>
 * ----------------------------------------------------------------------------- */

static SwigType Swig_symbol_template_reduce(SwigType qt, Symtab ntab) {
  Parm p;
  String templateargs = SwigType_templateargs(qt);
  List parms = SwigType_parmlist(templateargs);
  Iterator pi = First(parms);
  String tprefix = SwigType_templateprefix(qt);
  String tsuffix = SwigType_templatesuffix(qt);
  String qprefix = SwigType_typedef_qualified(tprefix);
  Append(qprefix, "<(");
  while ((p = pi.item) != null) {
    String np;
    String tp = Swig_symbol_typedef_reduce(p, ntab);
    String qp = Swig_symbol_type_qualify(tp, ntab);
    Node n = Swig_symbol_clookup(qp, ntab);
    if (n != null) {
      np = symbol_qualified_name(n);
      Delete(tp);
      tp = np;
    } else {
      np = qp;
    }
    Append(qprefix, np);
    pi = Next(pi);
    if (pi.item != null) {
      Append(qprefix, ",");
    }
    Delete(qp);
    Delete(tp);
  }
  Append(qprefix, ")>");
  Append(qprefix, tsuffix);
  Delete(parms);
  Delete(tprefix);
  Delete(tsuffix);
  Delete(templateargs);
  return qprefix;
}

/* -----------------------------------------------------------------------------
 * Swig_symbol_typedef_reduce()
 *
 * Chase a typedef through symbol tables looking for a match.
 * ----------------------------------------------------------------------------- */

public static SwigType Swig_symbol_typedef_reduce(SwigType ty, Symtab tab) {
  SwigType prefix, @base;
  Node n;
  String nt;

  @base = SwigType_base(ty);
  prefix = SwigType_prefix(ty);

  n = Swig_symbol_clookup(@base, tab);
  if (n == null) {
    if (SwigType_istemplate(@base)) {
      SwigType qt = Swig_symbol_template_reduce(@base, tab);
      Append(prefix, qt);
      Delete(qt);
      Delete(@base);
      return prefix;
    } else {
      Delete(prefix);
      return Copy(ty);
    }
  }
  nt = Getattr(n, "nodeType");
  if (Equal(nt, "using")) {
    String uname = Getattr(n, "uname");
    if (uname != null) {
      n = Swig_symbol_clookup(@base, Getattr(n, "sym:symtab"));
      if (n == null) {
        Delete(@base);
        Delete(prefix);
        return Copy(ty);
      }
    }
  }
  if (Equal(nt, "cdecl")) {
    String storage = Getattr(n, "storage");
    if (storage != null && (Equal(storage, "typedef"))) {
      SwigType decl;
      SwigType rt;
      SwigType qt;
      Symtab ntab;
      SwigType ntype = Copy(Getattr(n, "type")); // REVIEW: C shadows the outer 'nt' here. C# does not allow that, so the local is renamed to 'ntype'.

      /* Fix for case 'typedef struct Hello hello;' */
      if (SwigType_isclasskey(ntype)) {
        string c = Char(ntype);
        Delslice(ntype, 0, strchr(c, ' ') + 1);
      }
      decl = Getattr(n, "decl");
      if (decl != null) {
        SwigType_push(ntype, decl);
      }
      SwigType_push_merge_qualifiers(ntype, prefix);
      Delete(@base);
      Delete(prefix);
      ntab = Getattr(n, "sym:symtab");
      rt = Swig_symbol_typedef_reduce(ntype, ntab);
      qt = Swig_symbol_type_qualify(rt, ntab);
      if (SwigType_istemplate(qt)) {
        SwigType qtr = Swig_symbol_template_reduce(qt, ntab);
        Delete(qt);
        qt = qtr;
      }
      Delete(ntype);
      Delete(rt);
      return qt;
    }
  }
  Delete(@base);
  Delete(prefix);
  return Copy(ty);
}

/* -----------------------------------------------------------------------------
 * Swig_symbol_string_qualify()
 *
 * This function takes a string and looks for identifiers.  Identifiers are
 * then qualified according to scope rules.  This function is used in a number
 * of settings including expression evaluation, scoping of conversion operators,
 * and so forth.
 * ----------------------------------------------------------------------------- */

public static String Swig_symbol_string_qualify(String s, Symtab st) {
  int have_id = 0;
  String id = NewStringEmpty();
  String r = NewStringEmpty();
  string c = Char(s);
  int first_char = 1;
  int k = 0;
  while (k < c.Length) {
    if (isalpha((int)c[k]) || (c[k] == '_') || (c[k] == ':') || (c[k] == '~' && first_char != 0) || (isdigit((int)c[k]) && first_char == 0)) {
      Putc(c[k], id);
      have_id = 1;
    } else {
      if (have_id != 0) {
        String qid = Swig_symbol_type_qualify(id, st);
        Append(r, qid);
        Clear(id);
        Delete(qid);
        have_id = 0;
      }
      Putc(c[k], r);
    }
    first_char = (c[k] == ':') ? 1 : 0;
    k++;
  }
  if (have_id != 0) {
    String qid = Swig_symbol_type_qualify(id, st);
    Append(r, qid);
    Delete(qid);
  }
  Delete(id);
  return r;
}

/* -----------------------------------------------------------------------------
 * Swig_symbol_template_defargs()
 *
 * Apply default arg from generic template default args
 * Returns a parameter list which contains missing default arguments (if any)
 * Note side effects: parms will also contain the extra parameters in its list
 * (but only if non-zero).
 * ----------------------------------------------------------------------------- */

public static ParmList Swig_symbol_template_defargs(Parm parms, Parm targs, Symtab tscope, Symtab tsdecl) {
  ParmList expandedparms = parms;
  if (Len(parms) < Len(targs)) {
    Parm lp = parms;
    Parm p = lp;
    Parm tp = targs;
    while (p != null && tp != null) {
      p = nextSibling(p);
      tp = nextSibling(tp);
      if (p != null)
        lp = p;
    }
    while (tp != null) {
      String value = Getattr(tp, "value");
      if (value != null) {
        Parm cp;
        Parm ta = targs;
        Parm ep = expandedparms; // REVIEW: C shadows the outer 'p' here. C# does not allow that, so the local is renamed to 'ep'.
        int position = 0;
        SwigType nt = Swig_symbol_string_qualify(value, tsdecl);
        SwigType ntq = null;
        /* The names are replaced by position first, so that a name in an argument is not replaced too.  For example:
             template<class T, class U, class V = T> struct X;
             X<U, int>
           The default 'T' becomes 'U', which is not then replaced by 'int'. */
        ParmList_replace_names_positional(nt, targs, tp);
        while (ep != null && ta != null) {
          String name = Getattr(ta, "name");
          ++position;
          if (name != null) {
            String pvalue = Getattr(ep, "value");
            String dv = pvalue != null ? pvalue : Getattr(ep, "type"); // REVIEW: C shadows the outer 'value' here. C# does not allow that, so the local is renamed to 'dv'.
            String ttq = Swig_symbol_type_qualify(dv, tscope);
            String dollar = NewStringf("$%d", position);
            /* value = SwigType_typedef_resolve_all(value); */
            Replace(nt, dollar, ttq, DOH_REPLACE_NUMBER_END);
            Delete(dollar);
            Delete(ttq);
          }
          ep = nextSibling(ep);
          ta = nextSibling(ta);
        }
        ntq = Swig_symbol_type_qualify(nt, tsdecl);
        if (SwigType_istemplate(ntq)) {
          String ty = Swig_symbol_template_deftype(ntq, tscope);
          Delete(ntq);
          ntq = ty;
        }
        cp = NewParmWithoutFileLineInfo(ntq, null);
        if (lp != null) {
          set_nextSibling(lp, cp);
          Delete(cp);
        } else {
          expandedparms = cp;
        }
        lp = cp;
        tp = nextSibling(tp);
        Delete(nt);
        Delete(ntq);
      } else {
        tp = null;
      }
    }
  }
  return expandedparms;
}

/* -----------------------------------------------------------------------------
 * Swig_symbol_template_deftype()
 *
 * Apply default args to generic template type
 * Return input type with template args expanded to include default template args
 * ----------------------------------------------------------------------------- */

static Hash Swig_symbol_template_deftype_s_cache = null;

public static SwigType Swig_symbol_template_deftype(SwigType type, Symtab tscope) {
  String result = NewStringEmpty();
  List elements = SwigType_split(type);
  int len = Len(elements);
  int i;
  /* The lookup depends on the current scope and potential namespace qualification.
     Looking up x in namespace y is not the same as looking up x::y in outer scope.
     -> we use a 2-level hash: first scope and then symbol. */
  String scope_name = tscope != null ? Swig_symbol_qualifiedscopename(tscope) : Swig_symbol_qualifiedscopename(current_symtab);
  String type_name = tscope != null ? NewStringf("%s::%s", Getattr(tscope, "name"), type) : NewStringf("%s::%s", Swig_symbol_getscopename(), type);
  Hash scope_cache;
  if (scope_name == null)
    scope_name = NewString("::");
  if (Swig_symbol_template_deftype_s_cache == null) {
    Swig_symbol_template_deftype_s_cache = NewHash();
  }
  scope_cache = Getattr(Swig_symbol_template_deftype_s_cache, scope_name);
  if (scope_cache != null) {
    String cres = Getattr(scope_cache, type_name);
    if (cres != null) {
      Append(result, cres);
      Delete(type_name);
      Delete(scope_name);
      return result;
    }
  } else {
    scope_cache = NewHash();
    Setattr(Swig_symbol_template_deftype_s_cache, scope_name, scope_cache);
    Delete(scope_name);
  }

  for (i = 0; i < len; i++) {
    String e = Getitem(elements, i);
    if (SwigType_isfunction(e)) {
      String s = NewString("f(");
      List parms = SwigType_parmlist(e);
      Iterator pi = First(parms);
      while (pi.item != null) {
        String pf = SwigType_istemplate(e) ? Swig_symbol_template_deftype(pi.item, tscope) : Swig_symbol_type_qualify(pi.item, tscope);
        Append(s, pf);
        pi = Next(pi);
        if (pi.item != null) {
          Append(s, ",");
        }
        Delete(pf);
      }
      Append(s, ").");
      Append(result, s);
      Delete(s);
      Delete(parms);
    } else if (SwigType_istemplate(e)) {
      String prefix = SwigType_prefix(e);
      String @base = SwigType_base(e);
      String tprefix = SwigType_templateprefix(@base);
      String targs = SwigType_templateargs(@base);
      String tsuffix = SwigType_templatesuffix(@base);
      ParmList tparms = SwigType_function_parms(targs, null);
      Node tempn = Swig_symbol_clookup_local_check(tprefix, tscope, symbol_is_template);
      if (tempn == null && tsuffix != null && Len(tsuffix) != 0) {
        tempn = Swig_symbol_clookup_check(tprefix, null, symbol_is_template);
      }
      if (tempn != null) {
        ParmList tnargs = Getattr(tempn, "templateparms");
        ParmList expandedparms;
        Parm p;
        Symtab tsdecl = Getattr(tempn, "sym:symtab");

        Append(tprefix, "<(");
        expandedparms = Swig_symbol_template_defargs(tparms, tnargs, tscope, tsdecl);
        p = expandedparms;
        tscope = tsdecl;
        while (p != null) {
          SwigType ptype = Getattr(p, "type");
          SwigType ttr = ptype != null ? ptype : Getattr(p, "value");
          SwigType ttf = Swig_symbol_type_qualify(ttr, tscope);
          SwigType ttq = Swig_symbol_template_param_eval(ttf, tscope);
          if (SwigType_istemplate(ttq)) {
            SwigType ttd = Swig_symbol_template_deftype(ttq, tscope);
            Delete(ttq);
            ttq = ttd;
          }
          Append(tprefix, ttq);
          p = nextSibling(p);
          if (p != null)
            Putc(',', tprefix);
          Delete(ttf);
          Delete(ttq);
        }
        Append(tprefix, ")>");
        Append(tprefix, tsuffix);
        Append(prefix, tprefix);
        Append(result, prefix);
      } else {
        Append(result, e);
      }
      Delete(prefix);
      Delete(@base);
      Delete(tprefix);
      Delete(tsuffix);
      Delete(targs);
      Delete(tparms);
    } else {
      Append(result, e);
    }
  }
  Delete(elements);
  Setattr(scope_cache, type_name, result);
  Delete(type_name);

  return result;
}

public static SwigType Swig_symbol_template_param_eval(SwigType p, Symtab symtab) {
  String value = Copy(p);
  Node lastnode = null;
  while (true) {
    Node n = Swig_symbol_clookup(value, symtab);
    if (n == lastnode)
      break;
    lastnode = n;
    if (n != null) {
      String nt = Getattr(n, "nodeType");
      if (Equal(nt, "enumitem")) {
        /* An enum item.   Generate a fully qualified name */
        String qn = Swig_symbol_qualified(n);
        if (qn != null && Len(qn) != 0) {
          Append(qn, "::");
          Append(qn, Getattr(n, "name"));
          Delete(value);
          value = qn;
          continue;
        } else {
          Delete(qn);
          break;
        }
      } else if ((Equal(nt, "cdecl"))) {
        String nv = Getattr(n, "value");
        if (nv != null) {
          Delete(value);
          value = Copy(nv);
          continue;
        }
      }
    }
    break;
  }
  return value;
}

/* -----------------------------------------------------------------------------
 * Swig_symbol_isvalid()
 *
 * Checks that s is a valid C symbol
 * ----------------------------------------------------------------------------- */

public static bool Swig_symbol_isvalid(String s) {
  bool valid = false;
  string c = Char(s);
  if (c != null) {
    int i = 0;
    valid = isalpha((int)At(s, i)) || At(s, i) == '_';
    while (valid && At(s, ++i) != '\0') {
      valid = isalnum((int)At(s, i)) || At(s, i) == '_';
    }
  }
  return valid;
}

} // partial class symbol_c
