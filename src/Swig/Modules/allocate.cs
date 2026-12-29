global using static Swig.allocate_cxx;

namespace Swig;

/* -----------------------------------------------------------------------------
 * This file is part of SWIG, which is licensed as a whole under version 3
 * (or any later version) of the GNU General Public License. Some additional
 * terms also apply to certain portions of SWIG. The full details of the SWIG
 * license and copyrights can be found in the LICENSE and COPYRIGHT files
 * included with the SWIG source code as distributed by the SWIG developers
 * and at https://www.swig.org/legal.html.
 *
 * allocate.cxx
 *
 * This module also has two main purposes modifying the parse tree.
 *
 * First, it is responsible for adding in using declarations from base class
 * members into the parse tree.
 *
 * Second, after each class declaration, it analyses if the class/struct supports
 * default constructors and destructors in C++.   There are several rules that
 * define this behavior including pure abstract methods, private sections,
 * and non-default constructors in base classes.  See the ARM or
 * Doc/Manual/SWIGPlus.html for details.
 *
 * Once the analysis is complete, the non-explicit/implied default constructors
 * and destructors are added to the parse tree. Implied copy constructors are
 * added too if requested via the copyctor feature. Detection of implied
 * assignment operators is also handled as assigment is required in the generated
 * code for variable setters.
 * ----------------------------------------------------------------------------- */

public static partial class allocate_cxx {

  private static int virtual_elimination_mode = 0; /* set to 0 on default */

  /* Set virtual_elimination_mode */
  public static void Wrapper_virtual_elimination_mode_set(int flag) {
    virtual_elimination_mode = flag;
  }

  /* Helper function to assist with abstract class checking.
     This is a major hack. Sorry.  */

  private static Doh search_decl = null; /* Declarator being searched */
  private static Doh check_implemented(Doh n) {
    Doh decl;
    if (n == null)
      return null;
    while (n != null) {
      if (Strcmp(nodeType(n), "cdecl") == 0) {
        decl = Getattr(n, "decl");
        if (SwigType_isfunction(decl)) {
          SwigType decl1 = SwigType_typedef_resolve_all(decl);
          SwigType decl2 = SwigType_pop_function(decl1);
          if (Strcmp(decl2, search_decl) == 0) {
            if (!GetFlag(n, "abstract")) {
              Delete(decl1);
              Delete(decl2);
              return n;
            }
          }
          Delete(decl1);
          Delete(decl2);
        }
      }
      n = Getattr(n, "csym:nextSibling");
    }
    return null;
  }

  public class Allocate : Dispatcher {
    private Doh inclass;
    private int extendmode;

    /* Checks if a function, n, is the same as any in the base class, ie if the method is polymorphic.
     * Also checks for methods which will be hidden (ie a base has an identical non-virtual method).
     * Both methods must have public access for a match to occur. */
    private bool function_is_defined_in_bases(Doh n, Doh bases) {

      if (bases == null)
        return false;

      Doh this_decl = Getattr(n, "decl");
      if (this_decl == null)
        return false;

      Doh name = Getattr(n, "name");
      Doh this_type = Getattr(n, "type");
      Doh resolved_decl = SwigType_typedef_resolve_all(this_decl);

      // Search all base classes for methods with same signature
      for (int i = 0; i < Len(bases); i++) {
        Doh b = Getitem(bases, i);
        Doh @base = firstChild(b);
        while (@base != null) {
          if (Strcmp(nodeType(@base), "extend") == 0) {
            // Loop through all the %extend methods
            Doh extend = firstChild(@base);
            while (extend != null) {
              if (function_is_defined_in_bases_seek(n, b, extend, this_decl, name, this_type, resolved_decl)) {
                Delete(resolved_decl);
                return true;
              }
              extend = nextSibling(extend);
            }
          } else if (Strcmp(nodeType(@base), "using") == 0) {
            // Loop through all the using declaration methods
            Doh usingdecl = firstChild(@base);
            while (usingdecl != null) {
              if (function_is_defined_in_bases_seek(n, b, usingdecl, this_decl, name, this_type, resolved_decl)) {
                Delete(resolved_decl);
                return true;
              }
              usingdecl = nextSibling(usingdecl);
            }
          } else {
            // normal methods
            if (function_is_defined_in_bases_seek(n, b, @base, this_decl, name, this_type, resolved_decl)) {
              Delete(resolved_decl);
              return true;
            }
          }
          @base = nextSibling(@base);
        }
      }
      Delete(resolved_decl);
      resolved_decl = null;
      for (int j = 0; j < Len(bases); j++) {
        Doh b = Getitem(bases, j);
        if (function_is_defined_in_bases(n, Getattr(b, "allbases")))
          return true;
      }
      return false;
    }

    /* Helper function for function_is_defined_in_bases */
    private bool function_is_defined_in_bases_seek(Doh n, Doh b, Doh @base, Doh this_decl, Doh name, Doh this_type, Doh resolved_decl) {

      Doh base_decl = Getattr(@base, "decl");
      SwigType base_type = Getattr(@base, "type");
      if (base_decl != null && base_type != null) {
        if (checkAttribute(@base, "name", name) && !GetFlag(b, "feature:ignore") /* whole class is ignored */) {
          if (SwigType_isfunction(resolved_decl) && SwigType_isfunction(base_decl)) {
            // We have found a method that has the same name as one in a base class
            bool covariant_returntype = false;
            bool returntype_match = Strcmp(base_type, this_type) == 0 ? true : false;
            bool decl_match = Strcmp(base_decl, this_decl) == 0 ? true : false;
            if (returntype_match && decl_match) {
              // Exact match - we have found a method with identical signature
              // No typedef resolution was done, but skipping it speeds things up slightly
            } else {
              // Either we have:
              //  1) matching methods but are one of them uses a different typedef (return type or parameter) to the one in base class' method
              //  2) matching polymorphic methods with covariant return type
              //  3) a non-matching method (ie an overloaded method of some sort)
              //  4) a matching method which is not polymorphic, ie it hides the base class' method

              // Check if fully resolved return types match (including
              // covariant return types)
              if (!returntype_match) {
                Doh this_returntype = function_return_type(n);
                Doh base_returntype = function_return_type(@base);
                returntype_match = Strcmp(this_returntype, base_returntype) == 0 ? true : false;
                if (!returntype_match) {
                  covariant_returntype = SwigType_issubtype(this_returntype, base_returntype) ? true : false;
                  returntype_match = covariant_returntype;
                }
                Delete(this_returntype);
                Delete(base_returntype);
              }
              // The return types must match at this point, for the whole method to match
              if (returntype_match && !decl_match) {
                // Now need to check the parameter list
                // First do an inexpensive parameter count
                ParmList this_parms = Getattr(n, "parms");
                ParmList base_parms = Getattr(@base, "parms");
                if (ParmList_len(this_parms) == ParmList_len(base_parms)) {
                  // Number of parameters are the same, now check that all the parameters match
                  SwigType base_fn = NewString("");
                  SwigType this_fn = NewString("");
                  SwigType_add_function(base_fn, base_parms);
                  SwigType_add_function(this_fn, this_parms);
                  base_fn = SwigType_typedef_resolve_all(base_fn);
                  this_fn = SwigType_typedef_resolve_all(this_fn);
                  if (Strcmp(base_fn, this_fn) == 0) {
                    // Finally check that the qualifiers match
                    bool base_qualifier = SwigType_isqualifier(resolved_decl);
                    bool this_qualifier = SwigType_isqualifier(base_decl);
                    if (base_qualifier == this_qualifier) {
                      decl_match = true;
                    }
                  }
                  Delete(base_fn);
                  Delete(this_fn);
                }
              }
            }
            // Printf(stderr,"look %s %s %d %d\n",base_decl, this_decl, returntype_match, decl_match);

            if (decl_match && returntype_match) {
              // Found an identical method in the base class
              bool this_wrapping_protected_members =
                is_member_director(n) ? true : false;  // This should really check for dirprot rather than just being a director method
              bool base_wrapping_protected_members =
                is_member_director(@base) ? true : false;  // This should really check for dirprot rather than just being a director method
              bool both_have_public_access = is_public(n) && is_public(@base);
              bool both_have_protected_access = (is_protected(n) && this_wrapping_protected_members) && (is_protected(@base) && base_wrapping_protected_members);
              bool both_have_private_access = is_private(n) && is_private(@base);
              if (checkAttribute(@base, "storage", "virtual")) {
                // Found a polymorphic method.
                // Mark the polymorphic method, in case the virtual keyword was not used.
                Setattr(n, "storage", "virtual");
                if (!GetFlag(b, "feature:interface")) {  // interface implementation neither hides nor overrides
                  if (both_have_public_access || both_have_protected_access) {
                    if (!is_non_public_base(inclass, b))
                      Setattr(n, "override", @base);  // Note C# definition of override, ie access must be the same
                  } else if (!both_have_private_access) {
                    // Different access
                    if (this_wrapping_protected_members || base_wrapping_protected_members)
                      if (!is_non_public_base(inclass, b))
                        Setattr(n, "hides", @base);  // Note C# definition of hiding, ie hidden if access is different
                  }
                }
                // Try and find the most base's covariant return type
                SwigType most_base_covariant_type = Getattr(@base, "covariant");
                if (most_base_covariant_type == null && covariant_returntype)
                  most_base_covariant_type = function_return_type(@base, false);

                if (most_base_covariant_type == null) {
                  // Eliminate the derived virtual method.
                  if (virtual_elimination_mode != 0 && !is_member_director(n))
                    if (both_have_public_access)
                      if (!is_non_public_base(inclass, b))
                        if (Swig_symbol_isoverloaded(n) == null) {
                          // Don't eliminate if an overloaded method as this hides the method
                          // in the scripting languages: the dispatch function will hide the base method if ignored.
                          SetFlag(n, "feature:ignore");
                          SetFlag(n, "fvirtual:ignore");
                        }
                } else {
                  // Some languages need to know about covariant return types
                  Setattr(n, "covariant", most_base_covariant_type);
                }

              } else {
                // Found an identical method in the base class, but it is not polymorphic.
                if (both_have_public_access || both_have_protected_access)
                  if (!is_non_public_base(inclass, b))
                    Setattr(n, "hides", @base);
              }
              if (both_have_public_access || both_have_protected_access)
                return true;
            }
          }
        }
      }
      return false;
    }

    /* Determines whether the base class, b, is in the list of private
     * or protected base classes for class n. */
    private bool is_non_public_base(Doh n, Doh b) {
      bool non_public_base = false;
      Doh bases = Getattr(n, "privatebases");
      if (bases != null) {
        for (int i = 0; i < Len(bases); i++) {
          Doh @base = Getitem(bases, i);
          if (@base == b)
            non_public_base = true;
        }
      }
      bases = Getattr(n, "protectedbases");
      if (bases != null) {
        for (int i = 0; i < Len(bases); i++) {
          Doh @base = Getitem(bases, i);
          if (@base == b)
            non_public_base = true;
        }
      }
      return non_public_base;
    }

    /* Returns the return type for a function. The node n should be a function.
       If resolve is true the fully returned type is fully resolved. */
    private Doh function_return_type(Doh n, bool resolve = true) {
      Doh ty = Swig_function_return_type(n);
      if (resolve) {
        Doh unresolved = ty;
        ty = SwigType_typedef_resolve_all(unresolved);
        Delete(unresolved);
      }
      return ty;
    }

    /* Checks if a class member is the same as inherited from the class bases */
    private bool class_member_is_defined_in_bases(Doh member, Doh classnode) {
      Doh bases; /* bases is the closest ancestors of classnode */
      bool defined = false;

      bases = Getattr(classnode, "allbases");
      if (bases == null)
        return false;

      {
        int old_mode = virtual_elimination_mode;
        if (is_member_director(classnode, member))
          virtual_elimination_mode = 0;

        if (function_is_defined_in_bases(member, bases)) {
          defined = true;
        }

        virtual_elimination_mode = old_mode;
      }

      if (defined)
        return true;
      else
        return false;
    }

    /* Checks to see if a class is abstract through inheritance,
       and saves the first node that seems to be abstract.
     */
    private bool is_abstract_inherit(Doh n, Doh @base = null, int first = 0) {
      if (first == 0 && (@base == n))
        return false;
      if (@base == null) {
        /* Root node */
        Symtab stab = Getattr(n, "symtab"); /* Get symbol table for node */
        Symtab oldtab = Swig_symbol_setscope(stab);
        bool ret = is_abstract_inherit(n, n, 1);
        Swig_symbol_setscope(oldtab);
        return ret;
      }
      List abstracts = Getattr(@base, "abstracts");
      if (abstracts != null) {
        bool dabstract = false;
        int len = Len(abstracts);
        for (int i = 0; i < len; i++) {
          Doh nn = Getitem(abstracts, i);
          Doh name = Getattr(nn, "name");
          if (name == null)
            continue;
          if (Strchr(name, '~') >= 0)
            continue; /* Don't care about destructors */
          if (Getattr(nn, "defaultargs") != null)
            continue; /* Overriding the function with all the parameters also overrides the overloads generated to handle its default arguments */
          Doh base_decl = Getattr(nn, "decl");
          if (base_decl != null)
            base_decl = SwigType_typedef_resolve_all(base_decl);
          if (SwigType_isfunction(base_decl))
            search_decl = SwigType_pop_function(base_decl);
          Doh dn = Swig_symbol_clookup_local_check(name, null, check_implemented);
          Delete(search_decl);
          Delete(base_decl);

          if (dn == null) {
            List nabstracts = Getattr(n, "abstracts");
            if (nabstracts == null) {
              nabstracts = NewList();
              Setattr(n, "abstracts", nabstracts);
              Delete(nabstracts);
            }
            Append(nabstracts, nn);
            if (Getattr(n, "abstracts:firstnode") == null) {
              Setattr(n, "abstracts:firstnode", nn);
            }
            dabstract = @base != n;
          }
        }
        if (dabstract)
          return true;
      }
      List bases = Getattr(@base, "allbases");
      if (bases == null)
        return false;
      for (int i = 0; i < Len(bases); i++) {
        if (is_abstract_inherit(n, Getitem(bases, i))) {
          return true;
        }
      }
      return false;
    }

    /* Grab methods used by smart pointers */

    private List smart_pointer_methods(Doh cls, List methods, int isconst, Doh classname = null) {
      if (methods == null) {
        methods = NewList();
      }

      Doh c = firstChild(cls);

      while (c != null) {
        if (Getattr(c, "error") != null || GetFlag(c, "feature:ignore")) {
          c = nextSibling(c);
          continue;
        }
        if (isconst == 0 && (Strcmp(nodeType(c), "extend") == 0)) {
          methods = smart_pointer_methods(c, methods, isconst, Getattr(cls, "name"));
        } else if (Strcmp(nodeType(c), "cdecl") == 0) {
          if (!GetFlag(c, "feature:ignore")) {
            Doh storage = Getattr(c, "storage");
            if (!((Cmp(storage, "typedef") == 0)) && Strstr(storage, "friend") < 0) {
              Doh name = Getattr(c, "name");
              Doh symname = Getattr(c, "sym:name");
              Doh e = Swig_symbol_clookup_local(name, null);
              if (e != null && is_public(e) && !GetFlag(e, "feature:ignore") && (Cmp(symname, Getattr(e, "sym:name")) == 0)) {
                Swig_warning(WARN_LANG_DEREF_SHADOW, Getfile(e), Getline(e), "Declaration of '%s' shadows declaration accessible via operator->(),\n", name);
                Swig_warning(WARN_LANG_DEREF_SHADOW, Getfile(c), Getline(c), "previous declaration of '%s'.\n", name);
              } else {
                /* Make sure node with same name doesn't already exist */
                int k;
                bool match = false;
                for (k = 0; k < Len(methods); k++) {
                  e = Getitem(methods, k);
                  if (Cmp(symname, Getattr(e, "sym:name")) == 0) {
                    match = true;
                    break;
                  }
                  if (Getattr(e, "sym:name") == null && (Cmp(name, Getattr(e, "name")) == 0)) {
                    match = true;
                    break;
                  }
                }
                if (!match) {
                  Doh cc = c;
                  while (cc != null) {
                    Doh cp = cc;
                    if (classname != null) {
                      Setattr(cp, "extendsmartclassname", classname);
                    }
                    Setattr(cp, "allocate:smartpointeraccess", "1");
                    /* If constant, we have to be careful */
                    if (isconst != 0) {
                      SwigType decl = Getattr(cp, "decl");
                      if (decl != null) {
                        if (SwigType_isfunction(decl)) { /* If method, we only add if it's a const method */
                          if (SwigType_isconst(decl)) {
                            Append(methods, cp);
                          }
                        } else {
                          Append(methods, cp);
                        }
                      } else {
                        Append(methods, cp);
                      }
                    } else {
                      Append(methods, cp);
                    }
                    cc = Getattr(cc, "sym:nextSibling");
                  }
                }
              }
            }
          }
        }

        c = nextSibling(c);
      }
      /* Look for methods in base classes */
      {
        Doh bases = Getattr(cls, "bases");
        int k;
        for (k = 0; k < Len(bases); k++) {
          smart_pointer_methods(Getitem(bases, k), methods, isconst);
        }
      }
      /* Remove protected/private members */
      {
        for (int i = 0; i < Len(methods);) {
          Doh n = Getitem(methods, i);
          if (!is_public(n)) {
            Delitem(methods, i);
            continue;
          }
          i++;
        }
      }
      return methods;
    }

    private void mark_exception_classes(ParmList p) {
      while (p != null) {
        SwigType ty = Getattr(p, "type");
        SwigType t = SwigType_typedef_resolve_all(ty);
        if (SwigType_isreference(t) || SwigType_ispointer(t) || SwigType_isarray(t)) {
          Delete(SwigType_pop(t));
        }
        Doh c = Swig_symbol_clookup(t, null);
        if (c != null) {
          if (!GetFlag(c, "feature:exceptionclass")) {
            SetFlag(c, "feature:exceptionclass");
          }
        }
        p = nextSibling(p);
        Delete(t);
      }
    }

    private void process_exceptions(Doh n) {
      ParmList catchlist = null;
      /*
         the "catchlist" attribute is used to emit the block

         try {$action;}
         catch <list of catches>;

         in emit.cxx

         and is either constructed from the "feature:catches" feature
         or copied from the node "throws" list.
       */
      Doh scatchlist = Getattr(n, "feature:catches");
      if (scatchlist != null) {
        catchlist = Swig_cparse_parms(scatchlist, n);
        if (catchlist != null) {
          Setattr(n, "catchlist", catchlist);
          mark_exception_classes(catchlist);
          Delete(catchlist);
        }
      }
      ParmList throws = Getattr(n, "throws");
      if (throws != null) {
        /* if there is no explicit catchlist, we catch everything in the throws list */
        if (catchlist == null) {
          Setattr(n, "catchlist", throws);
        }
        mark_exception_classes(throws);
      }
    }

    /* -----------------------------------------------------------------------------
     * clone_member_for_using_declaration()
     *
     * Create a new member (constructor or method) by copying it from member c, ready
     * for adding as a child to the using declaration node n.
     * ----------------------------------------------------------------------------- */

    private Doh clone_member_for_using_declaration(Doh c, Doh n) {
      Doh parent = parentNode(n);
      Doh decl = Getattr(c, "decl");
      Doh symname = Getattr(n, "sym:name");
      bool match = false;

      Doh over = Getattr(n, "sym:overloaded");
      while (over != null) {
        Doh odecl = Getattr(over, "decl");
        if (Cmp(decl, odecl) == 0) {
          match = true;
          break;
        }
        over = Getattr(over, "sym:nextSibling");
      }

      if (match) {
        /* Don't generate a method if the method is overridden in this class,
         * for example don't generate another m(bool) should there be a Base::m(bool) :
         * struct Derived : Base {
         *   void m(bool);
         *   using Base::m;
         * };
         */
        return null;
      }

      Doh nn = copyNode(c);
      Setfile(nn, Getfile(n));
      Setline(nn, Getline(n));
      if (Getattr(nn, "sym:name") == null)
        Setattr(nn, "sym:name", symname);
      Doh st = Getattr(n, "sym:symtab");
      System.Diagnostics.Debug.Assert(st != null); // C assert()
      Setattr(nn, "sym:symtab", st);
      // The real parent is the "using" declaration node, but subsequent code generally handles
      // and expects a class member to point to the parent class node
      Setattr(nn, "parentNode", parent);

      if (Equal(nodeType(c), "constructor")) {
        Setattr(nn, "name", Getattr(n, "name"));
        Setattr(nn, "sym:name", Getattr(n, "sym:name"));
        // Note that the added constructor's access is the same as that of
        // the base class' constructor not of the using declaration.
        // It has already been set correctly and should not be changed.
      } else {
        // Access might be different from the method in the base class
        Delattr(nn, "access");
        Setattr(nn, "access", Getattr(n, "access"));
      }

      if (!GetFlag(nn, "feature:ignore")) {
        ParmList parms = CopyParmList(Getattr(c, "parms"));
        bool is_pointer = SwigType_ispointer_return(Getattr(nn, "decl"));
        bool is_void = checkAttribute(nn, "type", "void") && !is_pointer;
        Setattr(nn, "parms", parms);
        Delete(parms);
        if (Getattr(n, "feature:extend") != null) {
          Doh ucode = is_void ? NewStringf("{ self->%s(", Getattr(n, "uname")) : NewStringf("{ return self->%s(", Getattr(n, "uname"));

          for (ParmList p = parms; p != null;) {
            Append(ucode, Getattr(p, "name"));
            p = nextSibling(p);
            if (p != null)
              Append(ucode, ",");
          }
          Append(ucode, "); }");
          Setattr(nn, "code", ucode);
          Delete(ucode);
        }
        ParmList throw_parm_list = Getattr(c, "throws");
        if (throw_parm_list != null)
          Setattr(nn, "throws", CopyParmList(throw_parm_list));
      } else {
        Delete(nn);
        nn = null;
      }
      return nn;
    }

    /* -----------------------------------------------------------------------------
     * add_member_for_using_declaration()
     *
     * Add a new member (constructor or method) by copying it from member c.
     * Add it into the linked list of members under the using declaration n (ccount,
     * unodes and last_unodes are used for this).
     * ----------------------------------------------------------------------------- */

    private void add_member_for_using_declaration(Doh c, Doh n, ref int ccount, ref Doh unodes, ref Doh last_unodes) {
      if (GetFlag(c, "fvirtual:ignore")) {
        // This node was ignored by fvirtual. Thus, it has feature:ignore set.
        // However, we may have new sibling overrides that will make us want to keep it.
        // Hence, temporarily unset the feature:ignore flag.
        UnsetFlag(c, "feature:ignore");
      }

      if (!(Swig_storage_isstatic(c) || checkAttribute(c, "storage", "typedef") || Strstr(Getattr(c, "storage"), "friend") >= 0 ||
            (Getattr(c, "feature:extend") != null && Getattr(c, "code") == null) || GetFlag(c, "feature:ignore"))) {

        Doh symname = Getattr(n, "sym:name");
        Doh csymname = Getattr(c, "sym:name");
        Doh parent = parentNode(n);
        bool using_inherited_constructor_symname_okay = Equal(nodeType(c), "constructor") && Equal(symname, Getattr(parent, "sym:name"));
        if (csymname == null || Equal(csymname, symname) || using_inherited_constructor_symname_okay) {
          Doh nn = clone_member_for_using_declaration(c, n);
          if (nn != null) {
            ccount++;
            if (last_unodes == null) {
              last_unodes = nn;
              unodes = nn;
            } else {
              Setattr(nn, "previousSibling", last_unodes);
              Setattr(last_unodes, "nextSibling", nn);
              Setattr(nn, "sym:previousSibling", last_unodes);
              Setattr(last_unodes, "sym:nextSibling", nn);
              Setattr(nn, "sym:overloaded", unodes);
              Setattr(unodes, "sym:overloaded", unodes);
              last_unodes = nn;
            }
          }
        } else {
          Swig_warning(WARN_LANG_USING_NAME_DIFFERENT,
                       Getfile(n),
                       Getline(n),
                       "Using declaration %s, with name '%s', is not actually using\n",
                       SwigType_namestr(Getattr(n, "uname")),
                       symname);
          Swig_warning(WARN_LANG_USING_NAME_DIFFERENT,
                       Getfile(c),
                       Getline(c),
                       "the method from %s, with name '%s', as the names are different.\n",
                       Swig_name_decl(c),
                       csymname);
        }
      }
      if (GetFlag(c, "fvirtual:ignore")) {
        SetFlag(c, "feature:ignore");
      }
    }

    private bool is_assignable_type(SwigType type) {
      bool assignable = true;
      if (SwigType_type(type) == T_USER) {
        Doh cn = Swig_symbol_clookup(type, null);
        if (cn != null) {
          if (Strcmp(nodeType(cn), "class") == 0) {
            if (Getattr(cn, "allocate:noassign") != null) {
              assignable = false;
            }
          }
        }
      } else if (SwigType_isarray(type)) {
        SwigType array_type = SwigType_array_type(type);
        assignable = is_assignable_type(array_type);
      } else if (SwigType_isreference(type) || SwigType_isrvalue_reference(type)) {
        SwigType base_type = Copy(type);
        SwigType_del_element(base_type);
        assignable = is_assignable_type(base_type);
        Delete(base_type);
      }
      return assignable;
    }

    private bool is_assignable(Doh n, out bool is_reference, out bool is_const) {
      SwigType ty = Copy(Getattr(n, "type"));
      SwigType_push(ty, Getattr(n, "decl"));
      SwigType ftd = SwigType_typedef_resolve_all(ty);
      SwigType td = SwigType_strip_qualifiers(ftd);

      bool assignable = is_assignable_type(td);
      is_reference = SwigType_isreference(td) || SwigType_isrvalue_reference(td);
      is_const = !SwigType_ismutable(ftd);
      if (GetFlag(n, "hasconsttype"))
        is_const = true;

      Delete(ty);
      Delete(ftd);
      Delete(td);
      return assignable;
    }

    public Allocate() {
      inclass = null;
      extendmode = 0;
    }

    public override int top(Doh n) {
      cplus_mode = AccessMode.PUBLIC;
      inclass = null;
      extendmode = 0;
      emit_children(n);
      return SWIG_OK;
    }

    public override int importDirective(Doh n) {
      return emit_children(n);
    }
    public override int includeDirective(Doh n) {
      return emit_children(n);
    }
    public override int externDeclaration(Doh n) {
      return emit_children(n);
    }
    public override int namespaceDeclaration(Doh n) {
      return emit_children(n);
    }
    public override int extendDirective(Doh n) {
      extendmode = 1;
      emit_children(n);
      extendmode = 0;
      return SWIG_OK;
    }

    public override int classDeclaration(Doh n) {
      Symtab symtab = Swig_symbol_current();
      Swig_symbol_setscope(Getattr(n, "symtab"));
      using var oldInclass = new SaveValue<Doh>(ref inclass);
      using var oldAcessMode = new SaveValue<AccessMode>(ref cplus_mode);
      using var oldExtendMode = new SaveValue<int>(ref extendmode);
      if (Getattr(n, "template") != null)
        extendmode = 0;
      if (CPlusPlus == 0) {
        /* Always have default constructors/destructors in C */
        Setattr(n, "allocate:default_constructor", "1");
        Setattr(n, "allocate:default_destructor", "1");
      }

      if (Getattr(n, "allocate:visit") != null) {
        Swig_symbol_setscope(symtab);
        return SWIG_OK;
      }
      Setattr(n, "allocate:visit", "1");

      /* Always visit base classes first */
      {
        List bases = Getattr(n, "bases");
        if (bases != null) {
          for (int i = 0; i < Len(bases); i++) {
            Doh b = Getitem(bases, i);
            classDeclaration(b);
          }
        }
      }
      inclass = n;
      Doh kind = Getattr(n, "kind");
      if (Strcmp(kind, "class") == 0) {
        cplus_mode = AccessMode.PRIVATE;
      } else {
        cplus_mode = AccessMode.PUBLIC;
      }

      emit_children(n);

      /* Check if the class is abstract via inheritance.   This might occur if a class didn't have
         any pure virtual methods of its own, but it didn't implement all of the pure methods in
         a base class */
      if (Getattr(n, "abstracts") == null && is_abstract_inherit(n)) {
        if (((Getattr(n, "allocate:public_constructor") != null || (!GetFlag(n, "feature:nodefault") && Getattr(n, "allocate:has_constructor") == null)))) {
          if (!GetFlag(n, "feature:notabstract")) {
            Doh na = Getattr(n, "abstracts:firstnode");
            if (na != null) {
              Swig_warning(WARN_TYPE_ABSTRACT,
                           Getfile(n),
                           Getline(n),
                           "Class '%s' might be abstract, no constructors generated,\n",
                           SwigType_namestr(Getattr(n, "name")));
              Swig_warning(WARN_TYPE_ABSTRACT, Getfile(na), Getline(na), "Method %s might not be implemented.\n", Swig_name_decl(na));
              if (Getattr(n, "abstracts") == null) {
                List abstracts = NewList();
                Append(abstracts, na);
                Setattr(n, "abstracts", abstracts);
                Delete(abstracts);
              }
            }
          }
        }
      }

      if (Getattr(n, "allocate:has_constructor") == null) {
        /* No constructor is defined.  We need to check a few things */
        /* If class is abstract.  No default constructor. Sorry */
        if (Getattr(n, "abstracts") != null) {
          Delattr(n, "allocate:default_constructor");
        }
        if (Getattr(n, "allocate:default_constructor") == null) {
          // No default constructor if either the default constructor or copy constructor is declared as deleted
          if (!GetFlag(n, "allocate:deleted_default_constructor") && !GetFlag(n, "allocate:deleted_copy_constructor")) {
            /* Check base classes */
            List bases = Getattr(n, "allbases");
            bool allows_default = true;

            for (int i = 0; i < Len(bases); i++) {
              Doh bn = Getitem(bases, i);
              /* If base class does not allow default constructor, we don't allow it either */
              if (Getattr(bn, "allocate:default_constructor") == null && (Getattr(bn, "allocate:default_base_constructor") == null)) {
                allows_default = false;
              }
              /* not constructible if base destructor is deleted */
              if (Getattr(bn, "allocate:deleted_default_destructor") != null) {
                allows_default = false;
              }
            }
            if (allows_default) {
              Setattr(n, "allocate:default_constructor", "1");
            }
          }
        }
      }

      if (Getattr(n, "allocate:has_copy_constructor") == null) {
        if (Getattr(n, "abstracts") != null) {
          Delattr(n, "allocate:copy_constructor");
          Delattr(n, "allocate:copy_constructor_non_const");
        }
        if (Getattr(n, "allocate:copy_constructor") == null) {
          // No copy constructor if the copy constructor is declared as deleted
          if (!GetFlag(n, "allocate:deleted_copy_constructor")) {
            /* Check base classes */
            List bases = Getattr(n, "allbases");
            bool allows_copy = true;
            bool must_be_copy_non_const = false;

            for (int i = 0; i < Len(bases); i++) {
              Doh bn = Getitem(bases, i);
              /* If base class does not allow copy constructor, we don't allow it either */
              if (Getattr(bn, "allocate:copy_constructor") == null && (Getattr(bn, "allocate:copy_base_constructor") == null)) {
                allows_copy = false;
              }
              /* not constructible if base destructor is deleted */
              if (Getattr(bn, "allocate:deleted_default_destructor") != null) {
                allows_copy = false;
              }
              if (Getattr(bn, "allocate:copy_constructor_non_const") != null || (Getattr(bn, "allocate:copy_base_constructor_non_const") != null)) {
                must_be_copy_non_const = true;
              }
            }
            if (allows_copy) {
              Setattr(n, "allocate:copy_constructor", "1");
            }
            if (must_be_copy_non_const) {
              Setattr(n, "allocate:copy_constructor_non_const", "1");
            }
          }
        }
      }

      if (Getattr(n, "allocate:has_destructor") == null) {
        /* No destructor was defined */
        /* No destructor if the destructor is declared as deleted */
        if (!GetFlag(n, "allocate:deleted_default_destructor")) {
          /* Check base classes */
          List bases = Getattr(n, "allbases");
          bool allows_destruct = true;

          for (int i = 0; i < Len(bases); i++) {
            Doh bn = Getitem(bases, i);
            /* If base class does not allow default destructor, we don't allow it either */
            if (Getattr(bn, "allocate:default_destructor") == null && (Getattr(bn, "allocate:default_base_destructor") == null)) {
              allows_destruct = false;
            }
          }
          if (allows_destruct) {
            Setattr(n, "allocate:default_destructor", "1");
          }
        }
      }

      if (Getattr(n, "allocate:has_assign") == null) {
        /* No assignment operator was defined */
        List bases = Getattr(n, "allbases");
        bool allows_assign = true;

        for (int i = 0; i < Len(bases); i++) {
          Doh bn = Getitem(bases, i);
          /* If base class does not allow assignment, we don't allow it either */
          if (Getattr(bn, "allocate:noassign") != null) {
            allows_assign = false;
          }
        }
        /* If any member variables are non assignable, this class is also non assignable by default */
        if (GetFlag(n, "allocate:has_nonassignable")) {
          allows_assign = false;
        }
        if (!allows_assign) {
          Setattr(n, "allocate:noassign", "1");
        }
      }

      if (Getattr(n, "allocate:has_new") == null) {
        /* No new operator was defined */
        List bases = Getattr(n, "allbases");
        bool allows_new = true;

        for (int i = 0; i < Len(bases); i++) {
          Doh bn = Getitem(bases, i);
          /* If base class does not allow new operator, we don't allow it either */
          if (Getattr(bn, "allocate:has_new") != null) {
            allows_new = !GetFlag(bn, "allocate:nonew");
          }
        }
        if (!allows_new) {
          Setattr(n, "allocate:nonew", "1");
        }
      }

      /* Check if base classes allow smart pointers, but might be hidden */
      if (Getattr(n, "allocate:smartpointer") == null) {
        Doh sp = Swig_symbol_clookup("operator ->", null);
        if (sp != null) {
          /* Look for parent */
          Doh p = parentNode(sp);
          if (Strcmp(nodeType(p), "extend") == 0) {
            p = parentNode(p);
          }
          if (Strcmp(nodeType(p), "class") == 0) {
            if (GetFlag(p, "feature:ignore")) {
              Setattr(n, "allocate:smartpointer", Getattr(p, "allocate:smartpointer"));
            }
          }
        }
      }

      Swig_interface_propagate_methods(n);

      /* Only care about default behavior.  Remove temporary values */
      Setattr(n, "allocate:visit", "1");
      Swig_symbol_setscope(symtab);

      /* Now we can add the additional implied constructors and destructors to the parse tree */
      if (ImportMode == 0 && !GetFlag(n, "feature:ignore")) {
        bool dir = false;
        if (Swig_directors_enabled()) {
          bool ndir = GetFlag(n, "feature:director");
          bool nndir = GetFlag(n, "feature:nodirector");
          /* 'nodirector' has precedence over 'director' */
          dir = (ndir || nndir) ? (ndir && !nndir) : false;
        }
        bool @abstract = !dir && abstractClassTest(n);
        bool odefault = !GetFlag(n, "feature:nodefault");

        /* default constructor */
        if (!@abstract && !GetFlag(n, "feature:nodefaultctor") && odefault) {
          if (Getattr(n, "allocate:has_constructor") == null && Getattr(n, "allocate:default_constructor") != null) {
            addDefaultConstructor(n);
          }
        }
        /* copy constructor */
        if (CPlusPlus != 0 && !@abstract && GetFlag(n, "feature:copyctor")) {
          if (Getattr(n, "allocate:has_copy_constructor") == null && Getattr(n, "allocate:copy_constructor") != null) {
            addCopyConstructor(n);
          }
        }
        /* default destructor */
        if (!GetFlag(n, "feature:nodefaultdtor") && odefault) {
          if (Getattr(n, "allocate:has_destructor") == null && Getattr(n, "allocate:default_destructor") != null) {
            addDestructor(n);
          }
        }
      }

      return SWIG_OK;
    }

    public override int accessDeclaration(Doh n) {
      cplus_mode = accessModeFromString(Getattr(n, "kind"));
      return SWIG_OK;
    }

    public override int usingDeclaration(Doh n) {

      if (GetFlag(n, "feature:ignore"))
        return SWIG_OK;

      if (Getattr(n, "namespace") == null) {
        Doh ns = null;
        /* using id */
        Symtab stab = Getattr(n, "sym:symtab");
        if (stab != null) {
          Doh uname = Getattr(n, "uname");
          if (GetFlag(n, "usingctor")) {
            // Inherited constructors: don't try and lookup the constructor as it may be implicit - instead lookup the class
            SwigType classname = Swig_scopename_prefix(uname);
            Doh classnode = Swig_symbol_clookup(classname, null);
            Doh parent = parentNode(n);

            // Check that the class specified in the inheriting constructor is actually a base class
            for (Iterator bi = First(Getattr(parent, "allbases")); bi.item != null; bi = Next(bi)) {
              if (bi.item == classnode) {
                /* The base constructor may be implicit (and so absent) or itself inherited through a using declaration -
                 * locate a constructor to clone the inherited constructor from. */
                for (Doh child = firstChild(bi.item); child != null && ns == null; child = nextSibling(child)) {
                  Doh ct = nodeType(child);
                  if (Equal(ct, "constructor"))
                    ns = child;
                  else if (Equal(ct, "using") && GetFlag(child, "usingctor") && firstChild(child) != null)
                    ns = child;
                }
                break;
              }
            }
            if (ns == null && classnode != null) {
              /* The using declaration names a real class that is not an immediate base of the enclosing class -
               * an inheriting constructor must name an immediate base, so report it specifically. */
              Doh basename = SwigType_templateprefix(classname);
              Swig_warning(WARN_PARSE_USING_CONSTRUCTOR,
                           Getfile(n),
                           Getline(n),
                           "Using declaration '%s' for inheriting constructors uses base '%s' which is not an immediate base of '%s'.\n",
                           SwigType_namestr(Getattr(n, "uname")),
                           SwigType_namestr(basename),
                           SwigType_namestr(Getattr(parent, "name")));
              Delete(basename);
              Delete(classname);
              return SWIG_OK;
            }
            Delete(classname);
          } else {
            ns = Swig_symbol_clookup(uname, stab);
            if (ns == null && SwigType_istemplate(uname)) {
              Doh tmp = Swig_symbol_template_deftype(uname, null);
              if (!Equal(tmp, uname)) {
                ns = Swig_symbol_clookup(tmp, stab);
              }
              Delete(tmp);
            }
          }
        }
        if (ns == null) {
          if (is_public(n)) {
            Swig_warning(WARN_PARSE_USING_UNDEF, Getfile(n), Getline(n), "Nothing known about '%s'.\n", SwigType_namestr(Getattr(n, "uname")));
          }
        } else if (Equal(nodeType(ns), "constructor") && !GetFlag(n, "usingctor")) {
          Swig_warning(WARN_PARSE_USING_CONSTRUCTOR,
                       Getfile(n),
                       Getline(n),
                       "Using declaration '%s' for inheriting constructors uses base '%s' which is not an immediate base of '%s'.\n",
                       SwigType_namestr(Getattr(n, "uname")),
                       SwigType_namestr(Getattr(ns, "name")),
                       SwigType_namestr(Getattr(parentNode(n), "name")));
        } else {
          if (inclass != null && Getattr(n, "sym:name") != null) {
            {
              Doh ntype = nodeType(ns);
              if (Equal(ntype, "cdecl") || Equal(ntype, "constructor") || Equal(ntype, "template") || Equal(ntype, "using")) {
                /* Add a new class member to the parse tree (copy it from the base class member pointed to by the using declaration in node n) */
                Doh cc = ns;
                Doh unodes = null, last_unodes = null;
                int ccount = 0;

                while (cc != null) {
                  Doh cnodetype = nodeType(cc);
                  if (Equal(cnodetype, "cdecl")) {
                    add_member_for_using_declaration(cc, n, ref ccount, ref unodes, ref last_unodes);
                  } else if (Equal(cnodetype, "constructor")) {
                    add_member_for_using_declaration(cc, n, ref ccount, ref unodes, ref last_unodes);
                  } else if (Equal(cnodetype, "template")) {
                    // A templated member (in a non-template class or in a template class that where the member has a separate template declaration)
                    // Find the template instantiations in the using declaration (base class)
                    for (Doh member = ns; member != null; member = nextSibling(member)) {
                      /* Constructors have already been handled, only add member functions
                       * This adds an implicit template instantiation and is a bit unusual as SWIG requires explicit %template for other template instantiations.
                       * However, of note, is that there is no valid C++ syntax for a template instantiation to introduce a name via a using declaration...
                       *
                       *   struct Base { template <typename T> void template_method(T, T) {} };
                       *   struct Derived : Base { using Base::template_method; };
                       *   %template()   Base::template_method<int>;              // SWIG template instantiation
                       *   template void Base::template_method<int>(int, int);    // C++ template instantiation
                       *   template void Derived::template_method<int>(int, int); // Not valid C++
                       */
                      if (Getattr(member, "template") == ns && checkAttribute(ns, "templatetype", "cdecl")) {
                        if (!GetFlag(member, "feature:ignore") && Getattr(member, "error") == null) {
                          add_member_for_using_declaration(member, n, ref ccount, ref unodes, ref last_unodes);
                        }
                      }
                    }
                  } else if (Equal(cnodetype, "using")) {
                    for (Doh member = firstChild(cc); member != null; member = nextSibling(member)) {
                      add_member_for_using_declaration(member, n, ref ccount, ref unodes, ref last_unodes);
                    }
                  }
                  cc = Getattr(cc, "csym:nextSibling");
                }
                if (unodes != null) {
                  set_firstChild(n, unodes);
                  if (ccount > 1) {
                    if (Getattr(n, "sym:overloaded") == null) {
                      Setattr(n, "sym:overloaded", n);
                      Setattr(n, "sym:overname", "_SWIG_0");
                    }
                  }
                }

                /* Hack the parse tree symbol table for overloaded methods. Replace the "using" node with the
                 * list of overloaded methods we have just added in as child nodes to the "using" node.
                 * The node will still exist, it is just the symbol table linked list of overloaded methods
                 * which is hacked. */
                if (Getattr(n, "sym:overloaded") != null) {
                  int cnt = 0;
                  Doh ps = Getattr(n, "sym:previousSibling");
                  Doh nns = Getattr(n, "sym:nextSibling");
                  Doh fc = firstChild(n);
                  Doh firstoverloaded = Getattr(n, "sym:overloaded");
#if DEBUG_OVERLOADED
                  show_overloaded(firstoverloaded);
#endif

                  if (firstoverloaded == n) {
                    // This 'using' node we are cutting out was the first node in the overloaded list.
                    // Change the first node in the list
                    Delattr(firstoverloaded, "sym:overloaded");
                    firstoverloaded = fc != null ? fc : nns;

                    // Correct all the sibling overloaded methods (before adding in new methods)
                    Doh nnn = nns;
                    while (nnn != null) {
                      Setattr(nnn, "sym:overloaded", firstoverloaded);
                      nnn = Getattr(nnn, "sym:nextSibling");
                    }
                  }

                  if (fc == null) {
                    // Remove from overloaded list ('using' node does not actually end up adding in any methods)
                    if (ps != null) {
                      Setattr(ps, "sym:nextSibling", nns);
                    }
                    if (nns != null) {
                      Setattr(nns, "sym:previousSibling", ps);
                    }
                  } else {
                    // The 'using' node results in methods being added in - slot in these methods here
                    Doh pp = fc;
                    while (pp != null) {
                      Doh ppn = Getattr(pp, "sym:nextSibling");
                      Setattr(pp, "sym:overloaded", firstoverloaded);
                      Setattr(pp, "sym:overname", NewStringf("%s_%d", Getattr(n, "sym:overname"), cnt++));
                      if (ppn != null)
                        pp = ppn;
                      else
                        break;
                    }
                    if (ps != null) {
                      Setattr(ps, "sym:nextSibling", fc);
                      Setattr(fc, "sym:previousSibling", ps);
                    }
                    if (nns != null) {
                      Setattr(nns, "sym:previousSibling", pp);
                      Setattr(pp, "sym:nextSibling", nns);
                    }
                  }
                  Delattr(n, "sym:previousSibling");
                  Delattr(n, "sym:nextSibling");
                  Delattr(n, "sym:overloaded");
                  Delattr(n, "sym:overname");
                  if (firstoverloaded != null) {
                    clean_overloaded(firstoverloaded);
#if DEBUG_OVERLOADED
                    show_overloaded(firstoverloaded);
#endif
                  }
                }
              }
            }
          }
        }

        Doh c = null;
        for (c = firstChild(n); c != null; c = nextSibling(c)) {
          if (Equal(nodeType(c), "cdecl")) {
            process_exceptions(c);

            if (inclass != null)
              class_member_is_defined_in_bases(c, inclass);
          } else if (Equal(nodeType(c), "constructor")) {
            constructorDeclaration(c);
          }
        }
      }

      return SWIG_OK;
    }

    public override int cDeclaration(Doh n) {

      process_exceptions(n);

      if (inclass != null) {
        /* check whether the member node n is defined in class node in class's bases */
        class_member_is_defined_in_bases(n, inclass);

        /* Check to see if this is a static member or not.  If so, we add an attribute
           cplus:staticbase that saves the current class */

        bool is_static = Swig_storage_isstatic(n);
        if (is_static) {
          Setattr(n, "cplus:staticbase", inclass);
        }

        if (Cmp(Getattr(n, "kind"), "variable") == 0) {
          /* Check member variable to determine whether assignment is valid */
          bool is_reference;
          bool is_const;
          bool assignable = is_assignable(n, out is_reference, out is_const);
          if (!assignable || is_const) {
            SetFlag(n, "feature:immutable");
          }
          if (!is_static) {
            if (!assignable || is_reference || is_const)
              SetFlag(inclass, "allocate:has_nonassignable");  // The class has a variable that cannot be assigned to
          }
        }

        Doh name = Getattr(n, "name");
        if (cplus_mode != AccessMode.PUBLIC) {
          if (Strcmp(name, "operator =") == 0) {
            /* Look for a private assignment operator */
            if (!GetFlag(n, "deleted"))
              Setattr(inclass, "allocate:has_assign", "1");
            Setattr(inclass, "allocate:noassign", "1");
          } else if (Strcmp(name, "operator new") == 0) {
            /* Look for a private new operator */
            if (!GetFlag(n, "deleted"))
              Setattr(inclass, "allocate:has_new", "1");
            Setattr(inclass, "allocate:nonew", "1");
          }
        } else {
          if (Strcmp(name, "operator =") == 0) {
            if (!GetFlag(n, "deleted"))
              Setattr(inclass, "allocate:has_assign", "1");
            else
              Setattr(inclass, "allocate:noassign", "1");
          } else if (Strcmp(name, "operator new") == 0) {
            if (!GetFlag(n, "deleted"))
              Setattr(inclass, "allocate:has_new", "1");
            else
              Setattr(inclass, "allocate:nonew", "1");
          }
          /* Look for smart pointer operator */
          if ((Strcmp(name, "operator ->") == 0) && (!GetFlag(n, "feature:ignore"))) {
            /* Look for version with no parameters */
            Doh sn = n;
            while (sn != null) {
              if (Getattr(sn, "parms") == null) {
                SwigType type = SwigType_typedef_resolve_all(Getattr(sn, "type"));
                SwigType_push(type, Getattr(sn, "decl"));
                Delete(SwigType_pop_function(type));
                SwigType @base = SwigType_base(type);
                Doh sc = Swig_symbol_clookup(@base, null);
                if ((sc != null) && (Strcmp(nodeType(sc), "class") == 0)) {
                  if (SwigType_check_decl(type, "p.")) {
                    /* Need to check if type is a const pointer */
                    int isconst = 0;
                    Delete(SwigType_pop(type));
                    if (SwigType_isconst(type)) {
                      isconst = Getattr(inclass, "allocate:smartpointermutable") == null ? 1 : 0;
                      Setattr(inclass, "allocate:smartpointerconst", "1");
                    } else {
                      Setattr(inclass, "allocate:smartpointermutable", "1");
                    }
                    List methods = smart_pointer_methods(sc, null, isconst);
                    Setattr(inclass, "allocate:smartpointer", methods);
                    Setattr(inclass, "allocate:smartpointerpointeeclassname", Getattr(sc, "name"));
                  } else {
                    /* Hmmm.  The return value is not a pointer.  If the type is a value
                       or reference.  We're going to chase it to see if another operator->()
                       can be found */
                    if ((SwigType_check_decl(type, "")) || (SwigType_check_decl(type, "r."))) {
                      Doh nn = Swig_symbol_clookup("operator ->", Getattr(sc, "symtab"));
                      if (nn != null) {
                        Delete(@base);
                        Delete(type);
                        sn = nn;
                        continue;
                      }
                    }
                  }
                }
                Delete(@base);
                Delete(type);
                break;
              }
            }
          }
        }
      } else {
        if (Cmp(Getattr(n, "kind"), "variable") == 0) {
          bool is_reference;
          bool is_const;
          bool assignable = is_assignable(n, out is_reference, out is_const);
          if (!assignable || is_const) {
            SetFlag(n, "feature:immutable");
          }
        }
      }
      return SWIG_OK;
    }

    public override int templateDeclaration(Doh n) {
      Doh ttype = Getattr(n, "templatetype");
      if (Equal(ttype, "constructor")) {
        // Templated constructors need to be taken account of even if not instantiated with %template
        constructorDeclaration(n);
      }
      return SWIG_OK;
    }

    public override int constructorDeclaration(Doh n) {
      if (inclass == null)
        return SWIG_OK;

      Parm parms = Getattr(n, "parms");
      bool deleted_constructor = GetFlag(n, "deleted");
      bool default_constructor = ParmList_numrequired(parms) == 0;
      AccessMode access_mode = accessModeFromString(Getattr(n, "access"));
      process_exceptions(n);

      if (!deleted_constructor) {
        if (extendmode == 0) {
          if (default_constructor) {
            /* Class does define a default constructor */
            /* However, we had better see where it is defined */
            if (access_mode == AccessMode.PUBLIC) {
              Setattr(inclass, "allocate:default_constructor", "1");
            } else if (access_mode == AccessMode.PROTECTED) {
              Setattr(inclass, "allocate:default_base_constructor", "1");
            }
          }
          /* Class defines some kind of constructor. May or may not be public */
          Setattr(inclass, "allocate:has_constructor", "1");
          if (access_mode == AccessMode.PUBLIC) {
            Setattr(inclass, "allocate:public_constructor", "1");
          }
        } else {
          Setattr(inclass, "allocate:has_constructor", "1");
          Setattr(inclass, "allocate:public_constructor", "1");
        }
      } else {
        if (default_constructor && extendmode == 0)
          SetFlag(inclass, "allocate:deleted_default_constructor");
      }

      /* See if this is a copy constructor */
      if (parms != null && (ParmList_numrequired(parms) == 1)) {
        /* Look for a few cases. X(const X &), X(X &), X(X *) */
        bool copy_constructor = false;
        bool copy_constructor_non_const = false;
        SwigType type = Getattr(inclass, "name");
        Doh tn = NewStringf("r.q(const).%s", type);
        Doh cc = SwigType_typedef_resolve_all(tn);
        SwigType rt = SwigType_typedef_resolve_all(Getattr(parms, "type"));
        if (SwigType_istemplate(type)) {
          Doh tmp = Swig_symbol_template_deftype(cc, null);
          Delete(cc);
          cc = tmp;
          tmp = Swig_symbol_template_deftype(rt, null);
          Delete(rt);
          rt = tmp;
        }
        if (Strcmp(cc, rt) == 0) {
          copy_constructor = true;
        } else {
          Delete(cc);
          cc = NewStringf("r.%s", Getattr(inclass, "name"));
          if (Strcmp(cc, Getattr(parms, "type")) == 0) {
            copy_constructor = true;
            copy_constructor_non_const = true;
          } else {
            Delete(cc);
            cc = NewStringf("p.%s", Getattr(inclass, "name"));
            Doh ty = SwigType_strip_qualifiers(Getattr(parms, "type"));
            if (Strcmp(cc, ty) == 0) {
              copy_constructor = true;
            }
            Delete(ty);
          }
        }
        Delete(cc);
        Delete(rt);
        Delete(tn);

        if (copy_constructor) {
          if (!deleted_constructor) {
            Setattr(n, "copy_constructor", "1");
            Setattr(inclass, "allocate:has_copy_constructor", "1");
            if (access_mode == AccessMode.PUBLIC) {
              Setattr(inclass, "allocate:copy_constructor", "1");
            } else if (access_mode == AccessMode.PROTECTED) {
              Setattr(inclass, "allocate:copy_base_constructor", "1");
            }
            if (copy_constructor_non_const) {
              Setattr(n, "copy_constructor_non_const", "1");
              Setattr(inclass, "allocate:has_copy_constructor_non_const", "1");
              if (access_mode == AccessMode.PUBLIC) {
                Setattr(inclass, "allocate:copy_constructor_non_const", "1");
              } else if (access_mode == AccessMode.PROTECTED) {
                Setattr(inclass, "allocate:copy_base_constructor_non_const", "1");
              }
            }
          } else {
            if (extendmode == 0)
              SetFlag(inclass, "allocate:deleted_copy_constructor");
          }
        }
      }
      return SWIG_OK;
    }

    public override int destructorDeclaration(Doh n) {
      _ = n;
      if (inclass == null)
        return SWIG_OK;

      if (!GetFlag(n, "deleted")) {
        if (extendmode == 0) {
          Setattr(inclass, "allocate:has_destructor", "1");
          if (cplus_mode == AccessMode.PUBLIC) {
            Setattr(inclass, "allocate:default_destructor", "1");
          } else if (cplus_mode == AccessMode.PROTECTED) {
            Setattr(inclass, "allocate:default_base_destructor", "1");
          } else if (cplus_mode == AccessMode.PRIVATE) {
            Setattr(inclass, "allocate:private_destructor", "1");
          }
        } else {
          Setattr(inclass, "allocate:has_destructor", "1");
          Setattr(inclass, "allocate:default_destructor", "1");
        }
      } else {
        if (extendmode == 0)
          SetFlag(inclass, "allocate:deleted_default_destructor");
      }

      return SWIG_OK;
    }

    public static void addCopyConstructor(Doh n) {
      Doh cn = NewHash();
      set_nodeType(cn, "constructor");
      Setattr(cn, "access", "public");
      Setfile(cn, Getfile(n));
      Setline(cn, Getline(n));

      bool copy_constructor_non_const = GetFlag(n, "allocate:copy_constructor_non_const");
      Doh cname = Getattr(n, "name");
      SwigType type = Copy(cname);
      Doh lastname = Swig_scopename_last(cname);
      Doh name = SwigType_templateprefix(lastname);
      Doh cc = NewStringf(copy_constructor_non_const ? "r.%s" : "r.q(const).%s", type);
      Doh decl = NewStringf("f(%s).", cc);
      Doh oldname = Getattr(n, "sym:name");

      if (Getattr(n, "allocate:has_constructor") != null) {
        // to work properly with '%rename Class', we must look
        // for any other constructor in the class, which has not been
        // renamed, and use its name as oldname.
        Doh c;
        for (c = firstChild(n); c != null; c = nextSibling(c)) {
          if (Equal(nodeType(c), "constructor")) {
            Doh csname = Getattr(c, "sym:name");
            Doh clast = Swig_scopename_last(Getattr(c, "name"));
            if (Equal(csname, clast)) {
              oldname = csname;
              Delete(clast);
              break;
            }
            Delete(clast);
          }
        }
      }

      Doh symname = Swig_name_make(cn, cname, name, decl, oldname);
      if (Strcmp(symname, "$ignore") != 0) {
        ParmList p = NewParm(cc, "other", n);

        Setattr(cn, "name", name);
        Setattr(cn, "sym:name", symname);
        SetFlag(cn, "feature:new");
        Setattr(cn, "decl", decl);
        Setattr(cn, "ismember", "1");
        Setattr(cn, "parentNode", n);
        Setattr(cn, "parms", p);
        Setattr(cn, "copy_constructor", "1");

        Symtab oldscope = Swig_symbol_setscope(Getattr(n, "symtab"));
        Doh on = Swig_symbol_add(symname, cn);
        Swig_features_get(Swig_cparse_features(), Swig_symbol_qualifiedscopename(null), name, decl, cn);
        Swig_symbol_setscope(oldscope);

        if (on == cn) {
          Doh access = NewHash();
          set_nodeType(access, "access");
          Setattr(access, "kind", "public");
          appendChild(n, access);
          appendChild(n, cn);
          Setattr(n, "has_copy_constructor", "1");
          Setattr(n, "copy_constructor_decl", decl);
          Setattr(n, "allocate:copy_constructor", "1");
          Delete(access);
        }
      }
      Delete(cn);
      Delete(lastname);
      Delete(name);
      Delete(decl);
      Delete(symname);
    }

    public static void addDefaultConstructor(Doh n) {
      Doh cn = NewHash();
      set_nodeType(cn, "constructor");
      Setattr(cn, "access", "public");
      Setfile(cn, Getfile(n));
      Setline(cn, Getline(n));

      Doh cname = Getattr(n, "name");
      Doh lastname = Swig_scopename_last(cname);
      Doh name = SwigType_templateprefix(lastname);
      Doh decl = NewString("f().");
      Doh oldname = Getattr(n, "sym:name");
      Doh symname = Swig_name_make(cn, cname, name, decl, oldname);

      if (Strcmp(symname, "$ignore") != 0) {
        Setattr(cn, "name", name);
        Setattr(cn, "sym:name", symname);
        SetFlag(cn, "feature:new");
        Setattr(cn, "decl", decl);
        Setattr(cn, "ismember", "1");
        Setattr(cn, "parentNode", n);
        Setattr(cn, "default_constructor", "1");

        Symtab oldscope = Swig_symbol_setscope(Getattr(n, "symtab"));
        Doh on = Swig_symbol_add(symname, cn);
        Swig_features_get(Swig_cparse_features(), Swig_symbol_qualifiedscopename(null), name, decl, cn);
        Swig_symbol_setscope(oldscope);

        if (on == cn) {
          Doh access = NewHash();
          set_nodeType(access, "access");
          Setattr(access, "kind", "public");
          appendChild(n, access);
          appendChild(n, cn);
          Setattr(n, "has_default_constructor", "1");
          Setattr(n, "allocate:default_constructor", "1");
          Delete(access);
        }
      }
      Delete(cn);
      Delete(lastname);
      Delete(name);
      Delete(decl);
      Delete(symname);
    }

    public static void addDestructor(Doh n) {
      Doh cn = NewHash();
      set_nodeType(cn, "destructor");
      Setattr(cn, "access", "public");
      Setfile(cn, Getfile(n));
      Setline(cn, Getline(n));

      Doh cname = Getattr(n, "name");
      Doh lastname = Swig_scopename_last(cname);
      Doh name = SwigType_templateprefix(lastname);
      Insert(name, 0, "~");
      Doh decl = NewString("f().");
      Doh symname = Swig_name_make(cn, cname, name, decl, null);
      if (Strcmp(symname, "$ignore") != 0) {
        Doh possible_nonstandard_symname = NewStringf("~%s", Getattr(n, "sym:name"));

        Setattr(cn, "name", name);
        Setattr(cn, "sym:name", symname);
        Setattr(cn, "decl", "f().");
        Setattr(cn, "ismember", "1");
        Setattr(cn, "parentNode", n);

        Symtab oldscope = Swig_symbol_setscope(Getattr(n, "symtab"));
        Doh nonstandard_destructor = Equal(possible_nonstandard_symname, symname) ? null : Swig_symbol_clookup(possible_nonstandard_symname, null);
        Doh on = Swig_symbol_add(symname, cn);
        Swig_features_get(Swig_cparse_features(), Swig_symbol_qualifiedscopename(null), name, decl, cn);
        Swig_symbol_setscope(oldscope);

        if (on == cn) {
          // SWIG accepts a non-standard named destructor in %extend that uses a typedef for the destructor name
          // For example: typedef struct X {} XX; %extend X { ~XX() {...} }
          // Don't add another destructor if a nonstandard one has been declared
          if (nonstandard_destructor == null) {
            Doh access = NewHash();
            set_nodeType(access, "access");
            Setattr(access, "kind", "public");
            appendChild(n, access);
            appendChild(n, cn);
            Setattr(n, "has_destructor", "1");
            Setattr(n, "allocate:has_destructor", "1");
            Delete(access);
          }
        }
        Delete(possible_nonstandard_symname);
      }
      Delete(cn);
      Delete(lastname);
      Delete(name);
      Delete(decl);
      Delete(symname);
    }
  }

  public static void Swig_default_allocators(Doh n) {
    if (n == null)
      return;
    Allocate a = new Allocate();
    a.top(n);
    // C++ delete a; has no port, see PORTING.md
  }
}
