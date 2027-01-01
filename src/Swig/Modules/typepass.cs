/* -----------------------------------------------------------------------------
 * This file is part of SWIG, which is licensed as a whole under version 3
 * (or any later version) of the GNU General Public License. Some additional
 * terms also apply to certain portions of SWIG. The full details of the SWIG
 * license and copyrights can be found in the LICENSE and COPYRIGHT files
 * included with the SWIG source code as distributed by the SWIG developers
 * and at https://www.swig.org/legal.html.
 *
 * typepass.cxx
 *
 * This module builds all of the internal type information by collecting
 * typedef declarations as well as registering classes, structures, and unions.
 * This information is needed to correctly handle shadow classes and other
 * advanced features.   This phase of compilation is also used to perform
 * type-expansion.  All types are fully qualified with namespace prefixes
 * and other information needed for compilation.
 * ----------------------------------------------------------------------------- */

global using static Swig.typepass_cxx;

namespace Swig;

public static partial class typepass_cxx {

  private sealed class NormalNode {
    public Symtab symtab;
    public Hash typescope;
    public List normallist;
    public NormalNode next;
  }

  private static NormalNode patch_list = null;

  /* Find the class or template aliased by a name by walking the symbol table sibling chain. */
  private static Node symbol_resolve_to_class(Node n) {
    while (n != null && !(Equal(nodeType(n), "class") || Equal(nodeType(n), "template")))
      n = Getattr(n, "csym:nextSibling");
    return n;
  }

  /* Singleton class - all non-static methods in this class are private */
  public sealed class TypePass : Dispatcher {
    Node inclass;
    Node module;
    int importmode;
    String nsname;
    String nssymname;
    Hash classhash;
    List normalize;

    public TypePass() {
      inclass = null;
      module = null;
      importmode = 0;
      nsname = null;
      nssymname = null;
      classhash = null;
      normalize = null;
    }

    /* -----------------------------------------------------------------------------
     * normalize_void()
     *
     * This function is used to replace arguments of the form (void) with empty
     * arguments in C++ class constructors and methods only (not global functions).
     * ----------------------------------------------------------------------------- */

    private void normalize_void(Node n) {
      String decl = Getattr(n, "decl");
      Parm parms = Getattr(n, "parms");

      if (SwigType_isfunction(decl)) {
        if ((ParmList_len(parms) == 1) && (SwigType_type(Getattr(parms, "type")) == T_VOID)) {
          String qualifiers = SwigType_pop_function_qualifiers(decl);
          String func = SwigType_pop_function(decl);
          SwigType_add_function(decl, null);
          SwigType_push(decl, qualifiers);

          Delattr(n, "parms");

          Delete(func);
          Delete(qualifiers);
        }
      }
    }

    /* Normalize a type. Replaces type with fully qualified version */
    private void normalize_type(SwigType ty) {
      SwigType qty;
      if (CPlusPlus != 0) {
        Replaceall(ty, "struct ", "");
        Replaceall(ty, "union ", "");
        Replaceall(ty, "class ", "");
      }

      qty = SwigType_typedef_qualified(ty);
      /*    Printf(stdout,"%s --> %s\n", ty, qty); */
      Clear(ty);
      Append(ty, qty);
      Delete(qty);
    }

    /* Normalize a parameter list */

    private void normalize_parms(ParmList p) {
      while (p != null) {
        SwigType ty = Getattr(p, "type");
        normalize_type(ty);
        /* A parameter of function type decays to a function pointer, but a reference to a function, such as 'int (&f)(int)', does not */
        {
          SwigType qty = SwigType_typedef_resolve_all(ty);
          if (SwigType_isfunction(qty) && !SwigType_isreference(qty) && !SwigType_isrvalue_reference(qty)) {
            SwigType_add_pointer(ty);
          }
          Delete(qty);
        }

        String value = Getattr(p, "value");
        if (value != null) {
          Node n = Swig_symbol_clookup(value, null);
          if (n != null) {
            String q = Swig_symbol_qualified(n);
            if (q != null && Len(q) != 0) {
              String vb = Swig_scopename_last(value);
              Clear(value);
              Printf(value, "%s::%s", SwigType_namestr(q), vb);
              Delete(q);
            }
          }
        }
        if (value != null && SwigType_istemplate(value)) {
          String nv = SwigType_namestr(value);
          Setattr(p, "value", nv);
        }
        p = nextSibling(p);
      }
    }

    private void normalize_later(ParmList p) {
      while (p != null) {
        SwigType ty = Getattr(p, "type");
        Append(normalize, ty);
        p = nextSibling(p);
      }
    }

    /* Walk through entries in normalize list and patch them up */
    private void normalize_list() {
      Hash currentsym = Swig_symbol_current();

      NormalNode nn = patch_list;
      NormalNode np;
      while (nn != null) {
        Swig_symbol_setscope(nn.symtab);
        SwigType_set_scope(nn.typescope);
        Iterator t;
        for (t = First(nn.normallist); t.item != null; t = Next(t)) {
          normalize_type(t.item);
        }
        Delete(nn.normallist);
        np = nn.next;
        nn = np;
      }
      Swig_symbol_setscope(currentsym);
    }

    /* generate C++ inheritance type-relationships */
    private void cplus_inherit_types_impl(Node first, Node cls, String clsname, string bases, string baselist, int ispublic, String cast = null) {

      if (first == cls)
        return; /* The Marcelo check */
      if (cls == null)
        cls = first;
      List alist = null;
      List ilist = Getattr(cls, bases);
      if (ilist == null) {
        List nlist = Getattr(cls, baselist);
        if (nlist != null) {
          int nlen = Len(nlist);
          int ni;
          for (ni = 0; ni < nlen; ni++) {
            Node bcls = null;
            int clsforward = 0;
            String bname = Getitem(nlist, ni);
            String sname = bname;
            String tname = null;

            /* Try to locate the base class.   We look in the symbol table and we chase
               typedef declarations to get to the base class if necessary */
            Symtab st = Getattr(cls, "sym:symtab");

            if (SwigType_istemplate(bname)) {
              tname = SwigType_typedef_resolve_all(bname);
              sname = tname;
            }
            int resolve_class = 0;
            while (true) {
              String qsname = SwigType_typedef_qualified(sname);
              /* When resolve_class is set, look up the aliased class instead of a self-referential typedef. */
              bcls = resolve_class != 0 ? Swig_symbol_clookup_check(qsname, st, symbol_resolve_to_class) : Swig_symbol_clookup(qsname, st);
              Delete(qsname);
              if (bcls != null) {
                if (Strcmp(nodeType(bcls), "class") != 0) {
                  /* Not a class.   The symbol could be a typedef. */
                  if (checkAttribute(bcls, "storage", "typedef")) {
                    SwigType decl = Getattr(bcls, "decl");
                    if (decl == null || Len(decl) == 0) {
                      sname = Getattr(bcls, "type");
                      st = Getattr(bcls, "sym:symtab");
                      if (SwigType_istemplate(sname)) {
                        if (tname != null)
                          Delete(tname);
                        tname = SwigType_typedef_resolve_all(sname);
                        sname = tname;
                      }
                      /* A self-referential typedef such as 'typedef struct foo foo;' resolves by name back to
                         itself; resolve the aliased class instead of looping forever. */
                      String nqsname = SwigType_typedef_qualified(sname);
                      if (Swig_symbol_clookup(nqsname, st) == bcls)
                        resolve_class = 1;
                      Delete(nqsname);
                      continue;
                    }
                    // A case when both outer and nested classes inherit from the same parent. Constructor may be found instead of the class itself.
                  } else if (GetFlag(cls, "nested") && checkAttribute(bcls, "nodeType", "constructor")) {
                    bcls = Getattr(bcls, "parentNode");
                    if (Getattr(bcls, "typepass:visit") != null) {
                      if (Getattr(bcls, "feature:onlychildren") == null) {
                        if (ilist == null)
                          ilist = alist = NewList();
                        Append(ilist, bcls);
                      } else {
                        if (!GetFlag(bcls, "feature:ignore")) {
                          Swig_warning(WARN_TYPE_UNDEFINED_CLASS,
                                       Getfile(bname),
                                       Getline(bname),
                                       "Base class '%s' has no name as it is an empty template instantiated with '%%template()'. Ignored.\n",
                                       SwigType_namestr(bname));
                          Swig_warning(WARN_TYPE_UNDEFINED_CLASS,
                                       Getfile(bcls),
                                       Getline(bcls),
                                       "The %%template directive must be written before '%s' is used as a base class and be declared with a name.\n",
                                       SwigType_namestr(bname));
                        }
                      }
                    }
                    break;
                  }
                  if (Strcmp(nodeType(bcls), "classforward") != 0) {
                    Swig_error(Getfile(bname), Getline(bname), "'%s' is not a valid base class.\n", SwigType_namestr(bname));
                    Swig_error(Getfile(bcls), Getline(bcls), "See definition of '%s'.\n", SwigType_namestr(bname));
                  } else {
                    Swig_warning(WARN_TYPE_INCOMPLETE, Getfile(bname), Getline(bname), "Base class '%s' is incomplete.\n", SwigType_namestr(bname));
                    Swig_warning(WARN_TYPE_INCOMPLETE, Getfile(bcls), Getline(bcls), "Only forward declaration '%s' was found.\n", SwigType_namestr(bname));
                    clsforward = 1;
                  }
                  bcls = null;
                } else {
                  if (Getattr(bcls, "typepass:visit") != null) {
                    if (Getattr(bcls, "feature:onlychildren") == null) {
                      if (ilist == null)
                        ilist = alist = NewList();
                      Append(ilist, bcls);
                    } else {
                      if (!GetFlag(bcls, "feature:ignore")) {
                        Swig_warning(WARN_TYPE_UNDEFINED_CLASS,
                                     Getfile(bname),
                                     Getline(bname),
                                     "Base class '%s' has no name as it is an empty template instantiated with '%%template()'. Ignored.\n",
                                     SwigType_namestr(bname));
                        Swig_warning(WARN_TYPE_UNDEFINED_CLASS,
                                     Getfile(bcls),
                                     Getline(bcls),
                                     "The %%template directive must be written before '%s' is used as a base class and be declared with a name.\n",
                                     SwigType_namestr(bname));
                      }
                    }
                  } else {
                    Swig_warning(WARN_TYPE_UNDEFINED_CLASS, Getfile(bname), Getline(bname), "Base class '%s' undefined.\n", SwigType_namestr(bname));
                    Swig_warning(WARN_TYPE_UNDEFINED_CLASS,
                                 Getfile(bcls),
                                 Getline(bcls),
                                 "'%s' must be defined before it is used as a base class.\n",
                                 SwigType_namestr(bname));
                  }
                }
              }
              break;
            }

            if (tname != null)
              Delete(tname);
            // The order of the bases in "bases" is not sufficient to find the base at offset 0.
            // A null "ilist" here means that SWIG skipped the first base.
            if (ni == 0 && ispublic != 0 && ilist == null)
              Setattr(cls, "unknownfirstbase", "1");
            if (bcls == null) {
              if (clsforward == 0 && !GetFlag(cls, "feature:ignore")) {
                if (ispublic != 0 && Getmeta(bname, "already_warned") == null) {
                  Swig_warning(
                    WARN_TYPE_UNDEFINED_CLASS, Getfile(bname), Getline(bname), "Nothing known about base class '%s'. Ignored.\n", SwigType_namestr(bname));
                  if (Strchr(bname, '<') >= 0) {
                    Swig_warning(WARN_TYPE_UNDEFINED_CLASS,
                                 Getfile(bname),
                                 Getline(bname),
                                 "Maybe you forgot to instantiate '%s' using %%template.\n",
                                 SwigType_namestr(bname));
                  }
                  Setmeta(bname, "already_warned", "1");
                }
              }
              SwigType_inherit(clsname, bname, cast, null);
            }
          }
        }
        if (ilist != null) {
          Setattr(cls, bases, ilist);
        }
      }
      if (alist != null)
        Delete(alist);

      if (ilist == null)
        return;
      int len = Len(ilist);
      int i;
      for (i = 0; i < len; i++) {
        Node bclass = Getitem(ilist, i);
        SwigType bname = Getattr(bclass, "name");
        Hash scopes = Getattr(bclass, "typescope");
        SwigType_inherit(clsname, bname, cast, null);
        if (ispublic != 0 && !GetFlag(bclass, "feature:ignore")) {
          String smart = Getattr(first, "smart");
          if (smart != null) {
            /* Record a (fake) inheritance relationship between smart pointer
               and smart pointer to base class, so that smart pointer upcasts
               are automatically generated. */
            SwigType bsmart = Getattr(bclass, "smart");
            if (bsmart != null) {
              String smartnamestr = SwigType_namestr(smart);
              String bsmartnamestr = SwigType_namestr(bsmart);

              /* construct casting code */
              String convcode = NewStringf("\n    *newmemory = SWIG_CAST_NEW_MEMORY;\n    return (void *) new %s(*(%s *)$from);\n", bsmartnamestr, smartnamestr);

              /* setup inheritance relationship between smart pointer templates */
              SwigType_inherit(smart, bsmart, null, convcode);

              Delete(bsmartnamestr);
              Delete(smartnamestr);
              Delete(convcode);
            } else {
              Swig_warning(WARN_LANG_SMARTPTR_MISSING,
                           Getfile(first),
                           Getline(first),
                           "Base class '%s' of '%s' is not similarly marked as a smart pointer.\n",
                           SwigType_namestr(Getattr(bclass, "name")),
                           SwigType_namestr(Getattr(first, "name")));
            }
          } else {
            if (GetFlag(bclass, "smart"))
              if (!GetFlag(first, "feature:ignore"))
                Swig_warning(WARN_LANG_SMARTPTR_MISSING,
                             Getfile(first),
                             Getline(first),
                             "Derived class '%s' of '%s' is not similarly marked as a smart pointer.\n",
                             SwigType_namestr(Getattr(first, "name")),
                             SwigType_namestr(Getattr(bclass, "name")));
          }
        }
        if (importmode == 0) {
          String btype = Copy(bname);
          SwigType_add_pointer(btype);
          SwigType_remember(btype);
          Delete(btype);
        }
        if (scopes != null) {
          SwigType_inherit_scope(scopes);
          /* Make the base class' name resolve to the base's own scope from within the
             derived class (the C++ injected class name).  This lets a type that names
             the base unqualified ('Base') or through the derived class ('Derived::Base')
             resolve to the base's own type, mirroring in the type system what
             Swig_symbol_inherit() does in the symbol table. */
          {
            String blast = Swig_scopename_last(bname);
            SwigType_scope_alias(blast, scopes);
            Delete(blast);
          }
        }
        /* Set up inheritance in the symbol table */
        Symtab st = Getattr(cls, "symtab");
        Symtab bst = Getattr(bclass, "symtab");
        if (st == bst) {
          Swig_warning(WARN_PARSE_REC_INHERITANCE, Getfile(cls), Getline(cls), "Recursive scope inheritance of '%s'.\n", SwigType_namestr(Getattr(cls, "name")));
          continue;
        }
        Symtab s = Swig_symbol_current();
        Swig_symbol_setscope(st);
        Swig_symbol_inherit(bst);
        Swig_symbol_setscope(s);

        /* Recursively hit base classes */
        String namestr = SwigType_namestr(Getattr(bclass, "name"));
        String newcast = NewStringf("(%s *)%s", namestr, cast);
        Delete(namestr);
        cplus_inherit_types_impl(first, bclass, clsname, bases, baselist, ispublic, newcast);
        Delete(newcast);
      }
    }

    private void append_list(List lb, List la) {
      if (la != null && lb != null) {
        for (Iterator bi = First(la); bi.item != null; bi = Next(bi)) {
          Append(lb, bi.item);
        }
      }
    }

    private void cplus_inherit_types(Node first, Node cls, String clsname, String cast = null) {
      cplus_inherit_types_impl(first, cls, clsname, "bases", "baselist", 1, cast);
      cplus_inherit_types_impl(first, cls, clsname, "protectedbases", "protectedbaselist", 0, cast);
      cplus_inherit_types_impl(first, cls, clsname, "privatebases", "privatebaselist", 0, cast);

      if (cls == null)
        cls = first;

      List allbases = NewList();
      append_list(allbases, Getattr(cls, "bases"));
      append_list(allbases, Getattr(cls, "protectedbases"));
      append_list(allbases, Getattr(cls, "privatebases"));
      if (Len(allbases) != 0) {
        Setattr(cls, "allbases", allbases);
      }
      Delete(allbases);
    }

    /* ------------------------------------------------------------
     * nspace_setting()
     *
     * Configures "sym:nspace" on the node and returns an overridden
     * nspace value when %nspacemove is used.
     * outer should point to parent class.
     * ------------------------------------------------------------ */

    private String nspace_setting(Node n, Node outer) {
      String nssymname_new = nssymname;
      String feature_nspace = GetFlagAttr(n, "feature:nspace");
      String nspace = Copy(feature_nspace);

      // Check validity - single colons not allowed
      string c = Char(feature_nspace);
      int ci = 0;
      int valid = 1;
      while (c != null && ci < c.Length) {
        if (c[ci++] == ':' && (ci < c.Length ? c[ci++] : '\0') != ':') {
          valid = 0;
          break;
        }
      }

      // Remove whitespace
      Replaceall(nspace, " ", "");
      Replaceall(nspace, "\t", "");
      valid = (valid != 0 && (feature_nspace != null ? Equal(feature_nspace, "1") || Swig_scopename_isvalid(nspace) : true)) ? 1 : 0;
      Replaceall(nspace, "::", ".");
      if (valid != 0) {
        if (outer != null) {
          // Nested class or enum in a class
          String outer_nspace = Getattr(outer, "sym:nspace");
          String nspace_attribute = Getattr(n, "feature:nspace");
          bool warn = false;
          if (outer_nspace != null) {
            if (Equal(nspace_attribute, "0")) {
              warn = true;
            } else if (nspace != null && !(Equal(nspace, "1") || Equal(nspace, outer_nspace))) {
              warn = true;
            }
          } else if (nspace != null) {
            warn = true;
          }
          if (warn) {
            String outer_nspace_feature = Copy(outer_nspace);
            Replaceall(outer_nspace_feature, ".", "::");
            Swig_warning(WARN_TYPE_NSPACE_SETTING, Getfile(n), Getline(n), "Ignoring nspace setting (%s) for '%s',\n", nspace_attribute, Swig_name_decl(n));
            Swig_warning(WARN_TYPE_NSPACE_SETTING,
                         Getfile(outer),
                         Getline(outer),
                         "as it conflicts with the nspace setting (%s) for outer class '%s'.\n",
                         outer_nspace_feature,
                         Swig_name_decl(outer));
          }
          Setattr(n, "sym:nspace", outer_nspace);
        } else {
          if (nspace != null) {
            if (Equal(nspace, "1")) {
              if (nssymname != null)
                Setattr(n, "sym:nspace", nssymname);
            } else {
              Setattr(n, "sym:nspace", nspace);
              nssymname_new = nspace;
            }
          }
        }
      } else {
        Swig_error(Getfile(n), Getline(n), "'%s' is not a valid identifier for nspace.\n", feature_nspace);
      }
      Delete(nspace);
      return nssymname_new;
    }

    /* ------------------------------------------------------------
     * top()
     * ------------------------------------------------------------ */

    public override int top(Node n) {
      importmode = 0;
      module = Getattr(n, "module");
      inclass = null;
      normalize = null;
      nsname = null;
      nssymname = null;
      classhash = Getattr(n, "classes");
      emit_children(n);
      normalize_list();
      SwigType_set_scope(null);
      return SWIG_OK;
    }

    /* ------------------------------------------------------------
     * moduleDirective()
     * ------------------------------------------------------------ */

    public override int moduleDirective(Node n) {
      if (module == null) {
        module = n;
      }
      return SWIG_OK;
    }

    /* ------------------------------------------------------------
     * importDirective()
     * ------------------------------------------------------------ */

    public override int importDirective(Node n) {
      String oldmodule = module;
      int oldimport = importmode;
      importmode = 1;
      module = null;
      emit_children(n);
      importmode = oldimport;
      module = oldmodule;
      return SWIG_OK;
    }

    /* ------------------------------------------------------------
     * includeDirective()
     * externDirective()
     * extendDirective()
     * ------------------------------------------------------------ */

    public override int includeDirective(Node n) {
      return emit_children(n);
    }
    public override int externDeclaration(Node n) {
      return emit_children(n);
    }
    public override int extendDirective(Node n) {
      return emit_children(n);
    }

    /* ------------------------------------------------------------
     * classDeclaration()
     * ------------------------------------------------------------ */

    public override int classDeclaration(Node n) {
      String name = Getattr(n, "name");
      String tdname = Getattr(n, "tdname");
      String unnamed = Getattr(n, "unnamed");
      String storage = Getattr(n, "storage");
      String kind = Getattr(n, "kind");
      using var oldinclass = new SaveValue<Node>(ref inclass);
      List olist = normalize;
      Symtab symtab;
      String nname = null;
      String fname = null;
      String scopename = null;
      String template_default_expanded = null;

      normalize = NewList();

      if (name != null) {
        if (SwigType_istemplate(name)) {
          // We need to fully resolve the name and expand default template parameters to make templates work correctly
          Node cn;
          SwigType resolved_name = SwigType_typedef_resolve_all(name);
          SwigType deftype_name = Swig_symbol_template_deftype(resolved_name, null);
          fname = Copy(resolved_name);
          if (!Equal(resolved_name, deftype_name))
            template_default_expanded = Copy(deftype_name);
          if (!Equal(fname, name) && ((cn = Swig_symbol_clookup_local(fname, null)) != null)) {
            if ((n == cn) || (Strcmp(nodeType(cn), "template") == 0) || (Getattr(cn, "feature:onlychildren") != null) || (Getattr(n, "feature:onlychildren") != null)) {
              Swig_symbol_cadd(fname, n);
              if (template_default_expanded != null)
                Swig_symbol_cadd(template_default_expanded, n);
              SwigType_typedef_class(fname);
              scopename = Copy(fname);
            } else {
              // Arguably the parser should instead ignore these duplicate template instantiations, in particular for ensuring the first parsed instantiation is
              // used
              SetFlag(n, "feature:ignore");
              Swig_warning(WARN_TYPE_REDEFINED,
                           Getfile(n),
                           Getline(n),
                           "Duplicate template instantiation of '%s' with name '%s' ignored,\n",
                           SwigType_namestr(name),
                           Getattr(n, "sym:name"));
              Swig_warning(WARN_TYPE_REDEFINED,
                           Getfile(cn),
                           Getline(cn),
                           "previous instantiation of '%s' with name '%s'.\n",
                           SwigType_namestr(Getattr(cn, "name")),
                           Getattr(cn, "sym:name"));
              scopename = null;
            }
          } else {
            Swig_symbol_cadd(fname, n);
            SwigType_typedef_class(fname);
            scopename = Copy(fname);
          }
          Delete(deftype_name);
          Delete(resolved_name);
        } else {
          if ((CPlusPlus != 0) || (unnamed != null)) {
            SwigType_typedef_class(name);
          } else {
            SwigType_typedef_class(NewStringf("%s %s", kind, name));
          }
          scopename = Copy(name);
        }
      } else {
        scopename = null;
      }

      Setattr(n, "typepass:visit", "1");

      /* Need to set up a typedef if unnamed */
      if (unnamed != null && tdname != null && (Cmp(storage, "typedef") == 0)) {
        SwigType_typedef(unnamed, tdname);
      }
      // name of the outer class should already be patched to contain its outer classes names, but not to contain namespaces
      // namespace name (if present) is added after processing child nodes
      if (Getattr(n, "nested:outer") != null && name != null) {
        String outerName = Getattr(Getattr(n, "nested:outer"), "name");
        name = NewStringf("%s::%s", outerName, name);
        Setattr(n, "name", name);
        if (tdname != null) {
          tdname = NewStringf("%s::%s", outerName, tdname);
          Setattr(n, "tdname", tdname);
        }
      }

      if (nsname != null && name != null) {
        nname = NewStringf("%s::%s", nsname, name);
        String tdname_ns = Getattr(n, "tdname");
        if (tdname_ns != null) {
          tdname_ns = NewStringf("%s::%s", nsname, tdname_ns);
          Setattr(n, "tdname", tdname_ns);
        }
      }

      String oldnssymname = nssymname;
      nssymname = nspace_setting(n, Getattr(n, "nested:outer"));

      SwigType_new_scope(scopename);
      SwigType_attach_symtab(Getattr(n, "symtab"));

      if (!GetFlag(n, "feature:ignore")) {
        SwigType smart = Swig_cparse_smartptr(n);
        if (smart != null) {
          // Resolve the type in 'feature:smartptr' in the scope of the class it is attached to
          normalize_type(smart);
          Setattr(n, "smart", smart);
          Delete(smart);
        }
      }

      /* Inherit type definitions into the class. Skipped for a non-public nested class that is not wrapped. */
      if (name != null && !(GetFlag(n, "nested") && !checkAttribute(n, "access", "public"))) {
        cplus_inherit_types(n, null, nname != null ? nname : (fname != null ? fname : name));
      }

      inclass = n;
      symtab = Swig_symbol_setscope(Getattr(n, "symtab"));
      emit_children(n);
      Swig_symbol_setscope(symtab);

      Hash ts = SwigType_pop_scope();
      Setattr(n, "typescope", ts);
      Delete(ts);
      Setattr(n, "module", module);

      // When a fully qualified templated type with default parameters is used in the parsed code,
      // the following additional symbols and scopes are needed for successful lookups
      if (template_default_expanded != null) {
        Swig_symbol_alias(template_default_expanded, Getattr(n, "symtab"));
        SwigType_scope_alias(template_default_expanded, Getattr(n, "typescope"));
      }

      nssymname = oldnssymname;

      /* Normalize deferred types */
      {
        NormalNode nn = new NormalNode();
        nn.normallist = normalize;
        nn.symtab = Getattr(n, "symtab");
        nn.next = patch_list;
        nn.typescope = Getattr(n, "typescope");
        patch_list = nn;
      }

      normalize = olist;

      /* If in a namespace, patch the class name */
      if (nname != null) {
        Setattr(n, "name", nname);
        Delete(nname);
      }
      Delete(fname);
      return SWIG_OK;
    }

    /* ------------------------------------------------------------
     * templateDeclaration()
     * ------------------------------------------------------------ */

    public override int templateDeclaration(Node n) {
      String name = Getattr(n, "name");
      String ttype = Getattr(n, "templatetype");
      if (Strcmp(ttype, "class") == 0) {
        String rname = SwigType_typedef_resolve_all(name);
        SwigType_typedef_class(rname);
        Delete(rname);
      } else if (Strcmp(ttype, "classforward") == 0) {
        String rname = SwigType_typedef_resolve_all(name);
        SwigType_typedef_class(rname);
        Delete(rname);
        /*      SwigType_typedef_class(name); */
      } else if (Strcmp(ttype, "cdecl") == 0) {
        String rname = SwigType_typedef_resolve_all(name);
        SwigType_typedef_class(rname);
        Delete(rname);
      } else if (Strcmp(ttype, "concept") == 0) {
        /* A C++20 concept is a constexpr bool, not a type, so no typedef class
           registration is needed; the branch is here to mark "concept" as a
           known templatetype. */
      }
      return SWIG_OK;
    }

    /* ------------------------------------------------------------
     * lambdaDeclaration()
     * ------------------------------------------------------------ */

    public override int lambdaDeclaration(Node n) {
      return SWIG_OK;
    }

    /* ------------------------------------------------------------
     * classforwardDeclaration()
     * ------------------------------------------------------------ */

    public override int classforwardDeclaration(Node n) {

      /* Can't do inside a C struct because it breaks C nested structure wrapping */
      if ((inclass == null) || (CPlusPlus != 0)) {
        String name = Getattr(n, "name");
        SwigType_typedef_class(name);
      }
      return SWIG_OK;
    }

    /* ------------------------------------------------------------
     * namespaceDeclaration()
     * ------------------------------------------------------------ */

    public override int namespaceDeclaration(Node n) {
      Symtab symtab;
      String name = Getattr(n, "name");
      String alias = Getattr(n, "alias");
      List olist = normalize;
      normalize = NewList();
      if (alias != null) {
        Typetab ts = Getattr(n, "typescope");
        if (ts == null) {
          /* Create an empty scope for the alias */
          Node ns = Getattr(n, "namespace");
          SwigType_scope_alias(name, Getattr(ns, "typescope"));
          ts = Getattr(ns, "typescope");
          Setattr(n, "typescope", ts);
        }
        /* Namespace alias */
        return SWIG_OK;
      } else {
        if (name != null) {
          Node nn = Swig_symbol_clookup(name, n);
          Hash ts = null;
          if (nn != null)
            ts = Getattr(nn, "typescope");
          if (ts == null) {
            SwigType_new_scope(name);
            SwigType_attach_symtab(Getattr(n, "symtab"));
          } else {
            SwigType_set_scope(ts);
          }
        }
        String oldnsname = nsname;
        String oldnssymname = nssymname;
        nsname = Swig_symbol_qualified(Getattr(n, "symtab"));
        nssymname = Swig_symbol_qualified_language_scopename(Getattr(n, "symtab"));
        symtab = Swig_symbol_setscope(Getattr(n, "symtab"));
        emit_children(n);
        Swig_symbol_setscope(symtab);

        if (name != null) {
          Hash ts = SwigType_pop_scope();
          Setattr(n, "typescope", ts);
          Delete(ts);
        }

        /* Normalize deferred types */
        {
          NormalNode nn = new NormalNode();
          nn.normallist = normalize;
          nn.symtab = Getattr(n, "symtab");
          nn.next = patch_list;
          nn.typescope = Getattr(n, "typescope");
          patch_list = nn;
        }
        normalize = olist;

        Delete(nssymname);
        nssymname = oldnssymname;
        Delete(nsname);
        nsname = oldnsname;
        return SWIG_OK;
      }
    }

    /* ------------------------------------------------------------
     * cDeclaration()
     * ------------------------------------------------------------ */

    public override int cDeclaration(Node n) {
      if (NoExcept != 0) {
        Delattr(n, "throws");
      }

      /* Normalize types. */
      if (inclass != null) {
        normalize_void(n);
      }
      // Local extension: the fields of an unnamed type are not in the tree.
      if (CPlusPlus != 0 && Getattr(n, "nested:unnamedtype") is Node unnamed)
        emit_children(unnamed);

      SwigType ty = Getattr(n, "type");
      if (ty == null) {
        return SWIG_OK;
      }
      normalize_type(ty);
      SwigType decl = Getattr(n, "decl");
      if (decl != null) {
        normalize_type(decl);
      }
      normalize_parms(Getattr(n, "parms"));
      normalize_parms(Getattr(n, "throws"));
      if (GetFlag(n, "conversion_operator")) {
        /* The call to the operator in the generated wrapper must be fully qualified in order to compile */
        SwigType name = Getattr(n, "name");
        SwigType qualifiedname = Swig_symbol_string_qualify(name, null);
        Clear(name);
        Append(name, qualifiedname);
        Delete(qualifiedname);
      }

      if (checkAttribute(n, "storage", "typedef")) {
        String name = Getattr(n, "name");
        ty = Getattr(n, "type");
        decl = Getattr(n, "decl");
        SwigType t = Copy(ty);
        {
          /* If the typename is qualified, make sure the scopename is fully qualified when making a typedef */
          if (Swig_scopename_check(t) && strncmp(Char(t), "::", 2) != 0) {
            String base_, prefix, qprefix;
            base_ = Swig_scopename_last(t);
            prefix = Swig_scopename_prefix(t);
            qprefix = SwigType_typedef_qualified(prefix);
            Delete(t);
            t = NewStringf("%s::%s", qprefix, base_);
            Delete(base_);
            Delete(prefix);
            Delete(qprefix);
          }
        }
        // Local extension: 'typedef int X;' is the type of the values of 'enum X_' if %feature("enumtypedef", "_") is active.
        String enum_suffix = Getattr(n, "feature:enumtypedef");
        if (enum_suffix != null && Len(decl) == 0 && Swig_symbol_clookup(NewStringf("%s%s", name, enum_suffix), null) is Node enum_node && Equal(nodeType(enum_node), "enum"))
          t = NewStringf("enum %s", Getattr(enum_node, "name"));
        SwigType_push(t, decl);
        if (CPlusPlus != 0) {
          Replaceall(t, "struct ", "");
          Replaceall(t, "union ", "");
          Replaceall(t, "class ", "");
        }
        SwigType_typedef(t, name);
      }
      /* If namespaces are active.  We need to patch the name with a namespace prefix */
      if (nsname != null && inclass == null) {
        String name = Getattr(n, "name");
        if (name != null) {
          String nname = NewStringf("%s::%s", nsname, name);
          Setattr(n, "name", nname);
          Delete(nname);
        }
      }
      clean_overloaded(n);
      return SWIG_OK;
    }

    /* ------------------------------------------------------------
     * constructorDeclaration()
     * ------------------------------------------------------------ */

    public override int constructorDeclaration(Node n) {
      if (NoExcept != 0) {
        Delattr(n, "throws");
      }

      /* Normalize types. */
      if (inclass != null) {
        normalize_void(n);
      }
      normalize_parms(Getattr(n, "parms"));
      normalize_parms(Getattr(n, "throws"));

      clean_overloaded(n);
      return SWIG_OK;
    }

    /* ------------------------------------------------------------
     * destructorDeclaration()
     * ------------------------------------------------------------ */

    public override int destructorDeclaration(Node n) {
      return SWIG_OK;
    }

    /* ------------------------------------------------------------
     * constantDirective()
     * ------------------------------------------------------------ */

    public override int constantDirective(Node n) {
      SwigType ty = Getattr(n, "type");
      if (ty != null) {
        Setattr(n, "type", SwigType_typedef_qualified(ty));
      }
      return SWIG_OK;
    }

    /* ------------------------------------------------------------
     * enumDeclaration()
     * ------------------------------------------------------------ */

    public override int enumDeclaration(Node n) {
      String name = Getattr(n, "name");

      if (name != null) {
        String scope = null;

        // Add a typedef to the type table so that we can use 'enum Name' as well as just 'Name'
        if (nsname != null || inclass != null) {

          // But first correct the name and tdname to contain the fully qualified scopename
          if (nsname != null && inclass != null) {
            scope = NewStringf("%s::%s", nsname, Getattr(inclass, "name"));
          } else if (nsname != null) {
            scope = NewStringf("%s", nsname);
          } else if (inclass != null) {
            scope = NewStringf("%s", Getattr(inclass, "name"));
          }

          String nname = NewStringf("%s::%s", scope, name);
          Setattr(n, "name", nname);

          String tdname_scope = Getattr(n, "tdname");
          if (tdname_scope != null) {
            tdname_scope = NewStringf("%s::%s", scope, tdname_scope);
            Setattr(n, "tdname", tdname_scope);
          }

          SwigType t = NewStringf("enum %s", nname);
          SwigType_typedef(t, name);
        } else {
          SwigType t = NewStringf("enum %s", name);
          SwigType_typedef(t, name);
        }
        Delete(scope);
      }

      String tdname = Getattr(n, "tdname");
      String unnamed = Getattr(n, "unnamed");
      String storage = Getattr(n, "storage");

      // Construct enumtype - for declaring an enum of this type with SwigType_ltype() etc
      String enumtype = null;
      if (unnamed != null && tdname != null && (Cmp(storage, "typedef") == 0)) {
        enumtype = Copy(Getattr(n, "tdname"));
      } else if (name != null) {
        enumtype = NewStringf("%s%s", CPlusPlus != 0 ? "" : "enum ", Getattr(n, "name"));
      } else {
        // anonymous enums
        enumtype = Copy(Getattr(n, "type"));
      }
      Setattr(n, "enumtype", enumtype);

      String oldnssymname = nssymname;
      Node parent = parentNode(n);
      nssymname = nspace_setting(n, parent != null && Equal(nodeType(parent), "class") ? parent : null);

      // This block of code is for dealing with %ignore on an enum item where the target language
      // attempts to use the C enum value in the target language itself and expects the previous enum value
      // to be one more than the previous value... the previous enum item might not exist if it is ignored!
      // - It sets the first non-ignored enum item with the "firstenumitem" attribute.
      // - It adds an enumvalue attribute if the previous enum item is ignored
      {
        Node c;
        int count = 0;
        String previous = null;
        bool previous_ignored = false;
        bool firstenumitem = false;
        for (c = firstChild(n); c != null; c = nextSibling(c)) {
          System.Diagnostics.Trace.Assert(Char(nodeType(c)) == "enumitem");

          bool reset;
          String enumvalue = Getattr(c, "enumvalue");
          if (GetFlag(c, "feature:ignore") || Getattr(c, "sym:name") == null) {
            reset = enumvalue != null;
            previous_ignored = true;
          } else {
            if (enumvalue == null && previous_ignored) {
              if (previous != null)
                Setattr(c, "enumvalue", NewStringf("(%s) + %d", previous, count + 1));
              else
                Setattr(c, "enumvalue", NewStringf("%d", count));
              SetFlag(c, "virtenumvalue");  // identify enumvalue as virtual, ie not from the parsed source
            }
            if (!firstenumitem) {
              SetFlag(c, "firstenumitem");
              firstenumitem = true;
            }
            reset = true;
            previous_ignored = false;
          }
          if (reset) {
            previous = enumvalue != null ? enumvalue : Getattr(c, "name");
            count = 0;
          } else {
            count++;
          }
        }
      }

      emit_children(n);

      nssymname = oldnssymname;
      return SWIG_OK;
    }

    /* ------------------------------------------------------------
     * enumvalueDeclaration()
     * ------------------------------------------------------------ */

    public override int enumvalueDeclaration(Node n) {
      String name = Getattr(n, "name");
      String value = Getattr(n, "value");
      String scopedenum = Getattr(parentNode(n), "scopedenum");
      if (value == null)
        value = name;
      if (Strcmp(value, name) == 0) {
        String new_value;
        if ((nsname != null || inclass != null || scopedenum != null) && cparse_cplusplus != 0) {
          new_value = NewStringf("%s::%s", SwigType_namestr(Swig_symbol_qualified(n)), value);
        } else {
          new_value = NewString(value);
        }
        if ((nsname != null || inclass != null || scopedenum != null) && cparse_cplusplus == 0) {
          String cppvalue = NewStringf("%s::%s", SwigType_namestr(Swig_symbol_qualified(n)), value);
          Setattr(n, "cppvalue", cppvalue); /* for target languages that always generate C++ code even when wrapping C code */
        }
        Setattr(n, "value", new_value);
        Delete(new_value);
      }
      Node next = nextSibling(n);

      // Make up an enumvalue if one was not specified in the parsed code (not designed to be used on enum items and %ignore - enumvalue will be set instead)
      if (!GetFlag(n, "feature:ignore")) {
        if (Getattr(n, "_last") != null &&
            Getattr(n, "enumvalue") == null) {  // Only the first enum item has _last set (Note: first non-ignored enum item has firstenumitem set)
          Setattr(n, "enumvalueex", "0");
        }
        if (next != null && Getattr(next, "enumvalue") == null) {
          Setattr(next, "enumvalueex", NewStringf("%s + 1", Getattr(n, "sym:name")));
        }
      }

      return SWIG_OK;
    }

    /* ------------------------------------------------------------
     * enumforwardDeclaration()
     * ------------------------------------------------------------ */

    public override int enumforwardDeclaration(Node n) {

      // Use enumDeclaration() to do all the hard work.
      // Note that no children can be emitted in a forward declaration as there aren't any.
      int result = enumDeclaration(n);
      if (result == SWIG_OK) {
        // Detect when the real enum matching the forward enum declaration has not been parsed/declared
        SwigType ty = SwigType_typedef_resolve_all(Getattr(n, "type"));
        Replaceall(ty, "enum ", "");
        Node nn = Swig_symbol_clookup(ty, null);

        String nodetype = nn != null ? nodeType(nn) : null;
        if (nodetype != null) {
          if (Equal(nodetype, "enumforward")) {
            SetFlag(nn, "enumMissing");
          }  // if a real enum was declared this would be an "enum" node type
        }
        Delete(ty);
      }
      return result;
    }

#if DEBUG_OVERLOADED
    static void show_overloaded(Node n) {
      Node c = Getattr(n, "sym:overloaded");
      Node checkoverloaded = c;
      Printf(stdout, "-------------------- overloaded start %s sym:overloaded():%p -------------------------------\n", Getattr(n, "name"), c);
      while (c != null) {
        if (Getattr(c, "error") != null) {
          c = Getattr(c, "sym:nextSibling");
          continue;
        }
        if (Getattr(c, "sym:overloaded") != checkoverloaded) {
          Printf(stdout, "sym:overloaded error c:%p checkoverloaded:%p\n", c, checkoverloaded);
          Swig_print_node(c);
          Exit(EXIT_FAILURE);
        }

        String decl = Strcmp(nodeType(c), "using") == 0 ? NewString("------") : Getattr(c, "decl");
        Printf(stdout,
               "  show_overloaded %s::%s(%s)          [%s] nodeType:%s\n",
               parentNode(c) != null ? Getattr(parentNode(c), "name") : "NOPARENT",
               Getattr(c, "name"),
               decl,
               Getattr(c, "sym:overname"),
               nodeType(c));
        if (Getattr(c, "sym:overloaded") == null) {
          Printf(stdout, "sym:overloaded error.....%p\n", c);
          Swig_print_node(c);
          Exit(EXIT_FAILURE);
        }
        c = Getattr(c, "sym:nextSibling");
      }
      Printf(stdout, "-------------------- overloaded end   %s -------------------------------\n", Getattr(n, "name"));
    }
#endif

    /* ------------------------------------------------------------
     * usingDeclaration()
     * ------------------------------------------------------------ */

    public override int usingDeclaration(Node n) {
      if (Getattr(n, "namespace") != null) {
        /* using namespace id */

        /* For a namespace import.   We set up inheritance in the type system */
        Node ns = Getattr(n, "node");
        if (ns != null) {
          Typetab ts = Getattr(ns, "typescope");
          if (ts != null) {
            SwigType_using_scope(ts);
          }
        }
        return SWIG_OK;
      } else {
        Node ns = null;
        /* using id */
        Symtab stab = Getattr(n, "sym:symtab");
        if (stab != null) {
          String uname = Getattr(n, "uname");
          if (GetFlag(n, "usingctor")) {
            /* The parser flags a using declaration as a candidate inheriting constructor when either:
             *  (a) the terminal name of the nested-name-specifier is the same as the unqualified-id, or
             *  (b) the unqualified-id is the terminal name of a base class of the enclosing class.
             * Case (a) is verified in Allocate::usingDeclaration.
             * Case (b) is verified here.  A case (b) candidate may be a false positive: an ordinary member
             * using declaration whose unqualified-id happens to match a base class name.  Verify it by resolving the
             * nested-name-specifier through typedefs to its base class - a genuine inheriting constructor names that
             * base class's own constructor, so the unqualified-id must equal the resolved base class name. */
            SwigType nested_name_specifier = Swig_scopename_prefix(uname);
            String unqualified_id = Swig_scopename_last(uname);
            String terminal = Swig_scopename_last(nested_name_specifier);
            String terminal_name = SwigType_istemplate(terminal) ? SwigType_templateprefix(terminal) : Copy(terminal);
            if (!Equal(unqualified_id, terminal_name)) {
              /* Verify case (b) */
              normalize_type(nested_name_specifier);
              SwigType nested_name_specifier_resolved = SwigType_typedef_resolve_all(nested_name_specifier);
              SwigType resolved_terminal = Swig_scopename_last(nested_name_specifier_resolved);
              String resolved_terminal_name = SwigType_istemplate(resolved_terminal) ? SwigType_templateprefix(resolved_terminal) : Copy(resolved_terminal);
              if (!Equal(unqualified_id, resolved_terminal_name)) {
                // Not an inheriting constructor - undo the parser's rename so it is treated as an ordinary member using declaration
                UnsetFlag(n, "usingctor");
                Setattr(n, "name", unqualified_id);
                // sym:name reverts to the plain unqualified-id, however, a %rename of this would be missed though (an obscure corner case)
                Setattr(n, "sym:name", unqualified_id);
              }
              Delete(resolved_terminal_name);
              Delete(resolved_terminal);
              Delete(nested_name_specifier_resolved);
            }
            Delete(terminal_name);
            Delete(terminal);
            Delete(unqualified_id);
            Delete(nested_name_specifier);
          }
          if (GetFlag(n, "usingctor")) {
            // Inherited constructors: don't try and resolve the constructor as it may be implicit and hence absent at this stage.
            // Normalize and resolve the class instead and if successful reconstruct the using declaration for the inherited constructor.
            SwigType nested_name_specifier = Swig_scopename_prefix(uname);
            normalize_type(nested_name_specifier);
            SwigType nested_name_specifier_resolved = SwigType_typedef_resolve_all(nested_name_specifier);
            SwigType resolved_terminal = Swig_scopename_last(nested_name_specifier_resolved);
            String resolved_terminal_name = SwigType_istemplate(resolved_terminal) ? SwigType_templateprefix(resolved_terminal) : Copy(resolved_terminal);
            SwigType uname_normalized = NewStringf("%s::%s", nested_name_specifier_resolved, resolved_terminal_name);

            Setattr(n, "uname", uname_normalized);

            Delete(uname_normalized);
            Delete(resolved_terminal_name);
            Delete(resolved_terminal);
            Delete(nested_name_specifier_resolved);
            Delete(nested_name_specifier);
          } else {
            ns = Swig_symbol_clookup(uname, stab);
            if (ns == null && SwigType_istemplate(uname)) {
              String tmp = Swig_symbol_template_deftype(uname, null);
              if (!Equal(tmp, uname)) {
                ns = Swig_symbol_clookup(tmp, stab);
              }
              Delete(tmp);
            }
          }
        }

        // Note that Allocate::usingDeclaration will warn when using member is not found (when ns is zero)
        if (ns != null) {
          /* Only a single symbol is being used.  There are only a few symbols that
             we actually care about.  These are typedef, class declarations, and enum */
          String ntype = nodeType(ns);
          if (Equal(ntype, "cdecl") || Equal(ntype, "constructor")) {
            if (checkAttribute(ns, "storage", "typedef")) {
              /* A typedef declaration */
              String uname = Getattr(n, "uname");
              SwigType_typedef_using(uname);
            }
          } else if ((Strcmp(ntype, "class") == 0) || ((Strcmp(ntype, "classforward") == 0))) {
            /* We install the using class name as kind of a typedef back to the original class */
            String uname = Getattr(n, "uname");
            /* Import into current type scope */
            SwigType_typedef_using(uname);
          } else if (Strcmp(ntype, "enum") == 0) {
            SwigType_typedef_using(Getattr(n, "uname"));
          } else if (Strcmp(ntype, "template") == 0) {
            SwigType_typedef_using(Getattr(n, "uname"));
          }
        }
      }
      return SWIG_OK;
    }

    /* ------------------------------------------------------------
     * typemapDirective()
     * ------------------------------------------------------------ */

    public override int typemapDirective(Node n) {
      if (inclass != null || nsname != null) {
        Node items = firstChild(n);
        while (items != null) {
          Parm pattern = Getattr(items, "pattern");
          Parm parms = Getattr(items, "parms");
          normalize_later(pattern);
          normalize_later(parms);
          items = nextSibling(items);
        }
      }
      return SWIG_OK;
    }

    /* ------------------------------------------------------------
     * typemapcopyDirective()
     * ------------------------------------------------------------ */

    public override int typemapcopyDirective(Node n) {
      if (inclass != null || nsname != null) {
        Node items = firstChild(n);
        ParmList pattern = Getattr(n, "pattern");
        normalize_later(pattern);
        while (items != null) {
          ParmList npattern = Getattr(items, "pattern");
          normalize_later(npattern);
          items = nextSibling(items);
        }
      }
      return SWIG_OK;
    }

    /* ------------------------------------------------------------
     * applyDirective()
     * ------------------------------------------------------------ */

    public override int applyDirective(Node n) {
      if (inclass != null || nsname != null) {
        ParmList pattern = Getattr(n, "pattern");
        normalize_later(pattern);
        Node items = firstChild(n);
        while (items != null) {
          Parm apattern = Getattr(items, "pattern");
          normalize_later(apattern);
          items = nextSibling(items);
        }
      }
      return SWIG_OK;
    }

    /* ------------------------------------------------------------
     * clearDirective()
     * ------------------------------------------------------------ */

    public override int clearDirective(Node n) {
      if (inclass != null || nsname != null) {
        Node p;
        for (p = firstChild(n); p != null; p = nextSibling(p)) {
          ParmList pattern = Getattr(p, "pattern");
          normalize_later(pattern);
        }
      }
      return SWIG_OK;
    }

    public static void pass(Node n) {
      TypePass t = new TypePass();
      t.top(n);
    }
  }

  public static void Swig_process_types(Node n) {
    if (n == null)
      return;
    TypePass.pass(n);
  }
}
