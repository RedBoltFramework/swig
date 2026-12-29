global using static Swig.templ_c;

namespace Swig;

public static partial class templ_c
{
  private static int template_debug = 0;

  public static string[] baselists = new string[3];

  public static void SwigType_template_init()
  {
    baselists[0] = "baselist";
    baselists[1] = "protectedbaselist";
    baselists[2] = "privatebaselist";
  }

  public static void Swig_cparse_debug_templates(int x)
  {
    template_debug = x;
  }

  /* -----------------------------------------------------------------------------
   * add_parms()
   *
   * Add the value and type of each parameter into patchlist and typelist
   * (List of String/SwigType) for later template parameter substitutions.
   * ----------------------------------------------------------------------------- */

  private static void add_parms(ParmList p, List patchlist, List typelist, int is_pattern)
  {
    while (p != null)
    {
      SwigType ty = Getattr(p, "type");
      SwigType val = Getattr(p, "value");
      Append(typelist, ty);
      if (is_pattern != 0)
      {
        /* Typemap patterns are not simple parameter lists.
         * Output style ("out", "ret" etc) typemap names can be
         * qualified names and so may need template expansion */
        SwigType name = Getattr(p, "name");
        Append(typelist, name);
      }
      Append(patchlist, val);
      p = nextSibling(p);
    }
  }

  /* -----------------------------------------------------------------------------
   * expand_variadic_parms()
   *
   * Expand variadic parameter in the parameter list stored as attribute in n. For example:
   *   template <typename... T> struct X : { X(T&... tt); }
   *   %template(XABC) X<A,B,C>;
   * inputs for the constructor parameter list will be for attribute = "parms":
   *   Getattr(n, attribute)   : v.r.T tt
   *   unexpanded_variadic_parm: v.typename T
   *   expanded_variadic_parms : A,B,C
   * results in:
   *   Getattr(n, attribute)   : r.A,r.B,r.C
   * that is, template is expanded as: struct XABC : { X(A&,B&,C&); }
   * Note that there are no parameter names are in the expanded parameter list.
   * Nothing happens if the parameter list has no variadic parameters.
   *
   * Explicit template arguments fill the first pack ([temp.arg.explicit]/9), so a parameter expanded from a later pack of
   * the same template, one after 'unexpanded_variadic_parm', is dropped; another template's pack is left alone.
   * ----------------------------------------------------------------------------- */

  private static void expand_variadic_parms(Node n, string attribute, Parm unexpanded_variadic_parm, ParmList expanded_variadic_parms)
  {
    Parm pack;
    int unused_pos = 0; // REVIEW: C passes 0 (NULL) for the int * output. The port passes a local that is not read.
    for (pack = ParmList_find_variadic_parm(unexpanded_variadic_parm, out unused_pos); pack != null; pack = ParmList_find_variadic_parm(nextSibling(pack), out unused_pos))
    {
      ParmList p = Getattr(n, attribute);
      int variadic_pos = 0;
      /* The parm expanding this pack, not just the first variadic one, which may belong to a member template */
      Parm variadic = ParmList_find_pack_expansion(p, Getattr(pack, "name"), out variadic_pos);
      if (variadic == null)
        continue;
      if (pack != unexpanded_variadic_parm)
      {
        Setattr(n, attribute, ParmList_replace_at(p, variadic_pos, null));
      }
      else
      {
        SwigType type = Getattr(variadic, "type");
        String name = Getattr(variadic, "name");
        String unexpanded_name = Getattr(pack, "name");
        ParmList expanded = CopyParmList(expanded_variadic_parms);
        Parm ep = expanded;
        int i = 0;
        while (ep != null)
        {
          SwigType newtype = Copy(type);
          SwigType_del_variadic(newtype);
          Replaceid(newtype, unexpanded_name, Getattr(ep, "type"));
          Setattr(ep, "type", newtype);
          Setattr(ep, "name", name != null ? NewStringf("%s%d", name, ++i) : null);
          /* The expanded parms are copies of the template arguments, which carry no file or line of their own,
           * so take the declaration's - a diagnostic issued for one of these parms has nowhere else to point. */
          Setfile(ep, Getfile(n));
          Setline(ep, Getline(n));
          ep = nextSibling(ep);
        }
        /* Splice the expanded list into p in place of the variadic parm.  Function parameter
         * lists can hold parms after a pack when those trailing parms come from C++20 abbreviated
         * 'auto' (the trailing parms must be deducible at call time), so the splice must preserve
         * everything after the variadic. */
        Setattr(n, attribute, ParmList_replace_at(p, variadic_pos, expanded));
      }
    }
  }

  /* -----------------------------------------------------------------------------
   * expand_parms()
   *
   * Expand variadic parameters in parameter lists and add parameters to patchlist
   * and typelist for later template parameter substitutions.
   * ----------------------------------------------------------------------------- */

  private static void expand_parms(Node n, string attribute, Parm unexpanded_variadic_parm, ParmList expanded_variadic_parms, List patchlist, List typelist,
                                   int is_pattern)
  {
    ParmList p;
    expand_variadic_parms(n, attribute, unexpanded_variadic_parm, expanded_variadic_parms);
    p = Getattr(n, attribute);
    add_parms(p, patchlist, typelist, is_pattern);
  }

  /* -----------------------------------------------------------------------------
   * cparse_template_expand()
   *
   * Expands a template node into a specialized version.  This is done by
   * patching typenames and other aspects of the node according to a list of
   * template parameters
   * ----------------------------------------------------------------------------- */

  private static int cparse_template_expand_expanded = 0;

  private static void cparse_template_expand(Node templnode, Node n, String tname, String rname, String templateargs, List patchlist, List typelist,
                                             List cpatchlist, Parm unexpanded_variadic_parm, ParmList expanded_variadic_parms)
  {
    String nodeType;
    if (n == null)
      return;
    nodeType = swigtree_h.nodeType(n); // REVIEW: C local 'nodeType' hides the function nodeType(). The function is assumed to be in tree_c (tree.c).
    if (Getattr(n, "error") != null)
    {
      /* A redeclaration already reported as a conflict is not expanded, except for its constraint, so that when the
       * conflict is found again in the instantiation the two constraints are compared with the same template arguments. */
      Node cs = Getattr(n, "constraint");
      if (cs != null)
        cparse_template_expand(templnode, cs, tname, rname, templateargs, patchlist, typelist, cpatchlist, unexpanded_variadic_parm, expanded_variadic_parms);
      return;
    }

    if (Equal(nodeType, "template"))
    {
      /* Change the node type back to normal */
      if (cparse_template_expand_expanded == 0)
      {
        cparse_template_expand_expanded = 1;
        set_nodeType(n, Getattr(n, "templatetype"));
        cparse_template_expand(templnode, n, tname, rname, templateargs, patchlist, typelist, cpatchlist, unexpanded_variadic_parm, expanded_variadic_parms);
        cparse_template_expand_expanded = 0;
        return;
      }
      else
      {
        /* Called when template appears inside another template */
        /* Member templates */

        /* The types and defaults of its template parameters, such as the default 'T' of 'template<class U, class V = T>' */
        add_parms(Getattr(n, "templateparms"), patchlist, typelist, 0);
        set_nodeType(n, Getattr(n, "templatetype"));
        cparse_template_expand(templnode, n, tname, rname, templateargs, patchlist, typelist, cpatchlist, unexpanded_variadic_parm, expanded_variadic_parms);
        set_nodeType(n, "template");
        return;
      }
    }
    else if (Equal(nodeType, "cdecl"))
    {
      /* A simple C declaration */
      SwigType t, v, d;
      String code;
      t = Getattr(n, "type");
      v = Getattr(n, "value");
      d = Getattr(n, "decl");

      code = Getattr(n, "code");

      Append(typelist, t);
      Append(typelist, d);
      Append(patchlist, v);
      Append(cpatchlist, code);
      /* C++20 trailing requires-clause subtree (attribute "constraint" on the cdecl).  Recurse so the inner
         concept-id types and opaque expression text get the same T => int substitution as the cdecl's
         other patched fields. */
      {
        Node cs = Getattr(n, "constraint");
        if (cs != null)
          cparse_template_expand(templnode, cs, tname, rname, templateargs, patchlist, typelist, cpatchlist, unexpanded_variadic_parm, expanded_variadic_parms);
      }

      if (Getattr(n, "conversion_operator") != null)
      {
        /* conversion operator "name" and "sym:name" attributes are unusual as they contain c++ types, so treat as code for patching */
        Append(cpatchlist, Getattr(n, "name"));
        if (Getattr(n, "sym:name") != null)
        {
          Append(cpatchlist, Getattr(n, "sym:name"));
        }
      }
      if (Strstr(Getattr(n, "storage"), "friend") >= 0)
      {
        String symname = Getattr(n, "sym:name");
        if (symname != null)
        {
          String stripped_name = SwigType_templateprefix(symname);
          Setattr(n, "sym:name", stripped_name);
          Delete(stripped_name);
        }
        Append(typelist, Getattr(n, "name"));
      }

      expand_parms(n, "parms", unexpanded_variadic_parm, expanded_variadic_parms, patchlist, typelist, 0);
      expand_parms(n, "throws", unexpanded_variadic_parm, expanded_variadic_parms, patchlist, typelist, 0);
    }
    else if (Equal(nodeType, "class"))
    {
      /* Patch base classes */
      {
        int b = 0;
        for (b = 0; b < 3; ++b)
        {
          List bases = Getattr(n, baselists[b]);
          if (bases != null)
          {
            int i;
            int ilen = Len(bases);
            for (i = 0; i < ilen; i++)
            {
              String name = Copy(Getitem(bases, i));
              if (SwigType_isvariadic(name))
              {
                Parm parm = NewParmWithoutFileLineInfo(name, null);
                Node temp_parm_node = NewHash();
                Setattr(temp_parm_node, "variadicbaseparms", parm);
                System.Diagnostics.Debug.Assert(i == ilen - 1); // REVIEW: C assert() is mapped to Debug.Assert. The project assert policy is not stated.
                Delitem(bases, i);
                expand_variadic_parms(temp_parm_node, "variadicbaseparms", unexpanded_variadic_parm, expanded_variadic_parms);
                {
                  Parm vp = Getattr(temp_parm_node, "variadicbaseparms");
                  while (vp != null)
                  {
                    String vname = Copy(Getattr(vp, "type")); // REVIEW: C declares a second 'name' in this nested block. C# forbids that, so the name is vname.
                    Append(bases, vname);
                    Append(typelist, vname);
                    vp = nextSibling(vp);
                  }
                }
                Delete(temp_parm_node);
              }
              else
              {
                Setitem(bases, i, name);
                Append(typelist, name);
              }
              Delete(name);
            }
          }
        }
      }
      /* C++20 prefix requires-clause subtree (attribute "constraint" on the class node, set by
         cpp_template_decl when the prefix requires-clause is on a class template head). */
      {
        Node cs = Getattr(n, "constraint");
        if (cs != null)
          cparse_template_expand(templnode, cs, tname, rname, templateargs, patchlist, typelist, cpatchlist, unexpanded_variadic_parm, expanded_variadic_parms);
      }
      /* Patch children */
      {
        Node cn = firstChild(n);
        while (cn != null)
        {
          /* Capture the next sibling before recursion so iteration survives a child that detaches
           * itself from the tree, such as an empty pack using-declaration. */
          Node next = nextSibling(cn);
          cparse_template_expand(templnode, cn, tname, rname, templateargs, patchlist, typelist, cpatchlist, unexpanded_variadic_parm, expanded_variadic_parms);
          cn = next;
        }
      }
    }
    else if (Equal(nodeType, "classforward"))
    {
      /* Nothing to expand */
    }
    else if (Equal(nodeType, "constructor"))
    {
      if (Getattr(n, "templatetype") == null)
      {
        String symname = Getattr(n, "sym:name");
        String name;
        if (symname != null)
        {
          String stripped_name = SwigType_templateprefix(symname);
          if (Strstr(tname, stripped_name) >= 0)
          {
            Replaceid(symname, stripped_name, tname);
          }
          Delete(stripped_name);
        }
        name = Getattr(n, "sym:name");
        if (name != null)
        {
          if (strchr(Char(name), '<') >= 0)
          {
            Clear(name);
            Append(name, rname);
          }
          else
          {
            String tmp = Copy(name);
            Replace(tmp, tname, rname, DOH_REPLACE_ANY);
            Clear(name);
            Append(name, tmp);
            Delete(tmp);
          }
        }
      }
      Append(cpatchlist, Getattr(n, "code"));
      Append(typelist, Getattr(n, "decl"));
      expand_parms(n, "parms", unexpanded_variadic_parm, expanded_variadic_parms, patchlist, typelist, 0);
      expand_parms(n, "throws", unexpanded_variadic_parm, expanded_variadic_parms, patchlist, typelist, 0);
      /* C++20 trailing requires-clause on the constructor. */
      {
        Node cs = Getattr(n, "constraint");
        if (cs != null)
          cparse_template_expand(templnode, cs, tname, rname, templateargs, patchlist, typelist, cpatchlist, unexpanded_variadic_parm, expanded_variadic_parms);
      }
    }
    else if (Equal(nodeType, "destructor"))
    {
      /* We only need to patch the dtor of the template itself, not the destructors of any nested classes, so check that the parent of this node is the root
       * template node, with the special exception for %extend which adds its methods under an intermediate node. */
      Node parent = parentNode(n);
      if (parent == templnode || (parentNode(parent) == templnode && Equal(swigtree_h.nodeType(parent), "extend")))
      {
        String symname = Getattr(n, "sym:name");
        if (symname != null)
          Replace(symname, tname, rname, DOH_REPLACE_ANY);
        Append(cpatchlist, Getattr(n, "code"));
      }
    }
    else if (Equal(nodeType, "using"))
    {
      String name = Getattr(n, "name");
      String uname = Getattr(n, "uname");

      /* A pack using-declaration ("using Ts::operator()...;") is stored as a single node with the 'pack' flag set.
       * During %template instantiation each pack type must become a separate concrete using-declaration in the
       * parse tree, resulting in one using-declaration per template parameter in the pack passed to %template. */
      if (Getattr(n, "pack") != null && unexpanded_variadic_parm != null)
      {
        if (expanded_variadic_parms == null)
        {
          /* Empty pack: the using-declaration introduces no names ([temp.variadic]), so detach the
           * placeholder node from the instantiated class.  */
          DohIncref(n); /* keep n alive for Delete */
          removeNode(n);
          Delete(n);
          return;
        }
        else
        {
          String pack_name = Getattr(unexpanded_variadic_parm, "name"); /* e.g. "Ts" */
          String orig_uname = Copy(uname);
          String member_name = Copy(name);
          Node parent = parentNode(n);
          Node prev = n;
          Parm ep = expanded_variadic_parms;

          /* Patch the existing node in place for the first concrete type. */
          String new_uname = Copy(orig_uname);
          Replaceid(new_uname, pack_name, Getattr(ep, "type"));
          Setattr(n, "uname", new_uname);
          Setattr(n, "name", member_name);
          Setattr(n, "sym:needs_symtab", "1"); /* for later call to add_symbols() to add to symbol table */
          Delattr(n, "pack");
          Delete(new_uname);
          ep = nextSibling(ep);

          /* Insert one sibling for each remaining concrete type (second, third, ...) immediately after n.
           * The caller's child iteration captured nextSibling(n) before recursing into this node, so siblings
           * inserted here are neither skipped (when n was the last child) nor visited a second time.  Each
           * insertion is expanded in place so it gets the same template-parameter patching and symbol-table
           * registration via the fall-through below that the first concrete node receives. */
          while (ep != null)
          {
            Node copy = copyNode(n);
            Node after = nextSibling(prev);
            String uc = Copy(orig_uname);
            Replaceid(uc, pack_name, Getattr(ep, "type"));
            Setattr(copy, "uname", uc);
            Setattr(copy, "name", Copy(member_name));
            Delete(uc);
            set_previousSibling(copy, prev);
            set_nextSibling(prev, copy);
            set_parentNode(copy, parent);
            if (after != null)
            {
              set_nextSibling(copy, after);
              set_previousSibling(after, copy);
            }
            else if (parent != null)
            {
              set_lastChild(parent, copy);
            }
            cparse_template_expand(
              templnode, copy, tname, rname, templateargs, patchlist, typelist, cpatchlist, unexpanded_variadic_parm, expanded_variadic_parms);
            prev = copy;
            ep = nextSibling(ep);
          }
          Delete(orig_uname);
          Delete(member_name);

          /* Refresh local variables after the in place patch, then fall through to normal handling. */
          name = Getattr(n, "name");
          uname = Getattr(n, "uname");
        }
      }

      if (uname != null)
      {
        /* Always add uname to the patchlist so template parameters are substituted, whether the qualifier is a template-id
         * (e.g. 'using BaseTemplate<T>::method;') or a bare type-template parameter used directly as the base
         * (e.g. 'using I::call;' inside 'template <typename I> struct Derived : I'). */
        Append(patchlist, uname);
      }
      if (Getattr(n, "templatetype") == null)
      {
        /* Copied from handling "constructor" .. not sure if all this is needed */
        String symname;
        String stripped_name = SwigType_templateprefix(name);
        if (Strstr(tname, stripped_name) >= 0)
        {
          Replaceid(name, stripped_name, tname);
        }
        Delete(stripped_name);
        symname = Getattr(n, "sym:name");
        if (symname != null)
        {
          stripped_name = SwigType_templateprefix(symname);
          if (Strstr(tname, stripped_name) >= 0)
          {
            Replaceid(symname, stripped_name, tname);
          }
          Delete(stripped_name);
        }
        if (strchr(Char(name), '<') >= 0)
        {
          Append(patchlist, Getattr(n, "name"));
        }
        name = Getattr(n, "sym:name");
        if (name != null)
        {
          if (strchr(Char(name), '<') >= 0)
          {
            Clear(name);
            Append(name, rname);
          }
          else
          {
            String tmp = Copy(name);
            Replace(tmp, tname, rname, DOH_REPLACE_ANY);
            Clear(name);
            Append(name, tmp);
            Delete(tmp);
          }
        }
      }

      if (Getattr(n, "namespace") != null)
      {
        /* Namespace link.   This is nasty.  Is other namespace defined? */
      }
    }
    else if (Equal(nodeType, "constraint"))
    {
      /* C++20 constraint subtree.  For atom nodes, queue the kind specific inner strings for substitution;
       * for and/or nodes, just recurse into the operand chain. */
      Node cn;
      String op = Getattr(n, "op");
      if (op != null && Equal(op, "atom"))
      {
        String kind = Getattr(n, "kind");
        if (kind != null)
        {
          if (Equal(kind, "concept-id"))
          {
            /* The "type" attribute is a SwigType encoded concept-id that includes any '<args>' suffix, so
             * a single typelist entry covers both the concept's qualified name and its argument list. */
            Append(typelist, Getattr(n, "type"));
          }
          else if (Equal(kind, "expression"))
          {
            Append(cpatchlist, Getattr(n, "value"));
          }
          /* parens / requires-expression / fold: structure lives in firstChild, picked up by the recursion below. */
        }
      }
      cn = firstChild(n);
      while (cn != null)
      {
        cparse_template_expand(templnode, cn, tname, rname, templateargs, patchlist, typelist, cpatchlist, unexpanded_variadic_parm, expanded_variadic_parms);
        cn = nextSibling(cn);
      }
    }
    else if (Equal(nodeType, "requires-expression"))
    {
      Node cn;
      expand_parms(n, "parms", unexpanded_variadic_parm, expanded_variadic_parms, patchlist, typelist, 0);
      cn = firstChild(n);
      while (cn != null)
      {
        cparse_template_expand(templnode, cn, tname, rname, templateargs, patchlist, typelist, cpatchlist, unexpanded_variadic_parm, expanded_variadic_parms);
        cn = nextSibling(cn);
      }
    }
    else if (Equal(nodeType, "requirement"))
    {
      Node cn;
      String kind = Getattr(n, "kind");
      if (kind != null && Equal(kind, "type"))
      {
        Append(typelist, Getattr(n, "type"));
      }
      else
      {
        /* simple, compound, nested: opaque expression text needs T => int
         * via plain text replacement. */
        Append(cpatchlist, Getattr(n, "value"));
      }
      cn = firstChild(n);
      while (cn != null)
      {
        cparse_template_expand(templnode, cn, tname, rname, templateargs, patchlist, typelist, cpatchlist, unexpanded_variadic_parm, expanded_variadic_parms);
        cn = nextSibling(cn);
      }
    }
    else
    {
      /* Look for obvious parameters */
      Node cn;
      Append(cpatchlist, Getattr(n, "code"));
      Append(typelist, Getattr(n, "type"));
      Append(typelist, Getattr(n, "decl"));
      expand_parms(n, "parms", unexpanded_variadic_parm, expanded_variadic_parms, patchlist, typelist, 0);
      expand_parms(n, "kwargs", unexpanded_variadic_parm, expanded_variadic_parms, patchlist, typelist, 0);
      expand_parms(n, "pattern", unexpanded_variadic_parm, expanded_variadic_parms, patchlist, typelist, 1);
      expand_parms(n, "throws", unexpanded_variadic_parm, expanded_variadic_parms, patchlist, typelist, 0);
      cn = firstChild(n);
      while (cn != null)
      {
        cparse_template_expand(templnode, cn, tname, rname, templateargs, patchlist, typelist, cpatchlist, unexpanded_variadic_parm, expanded_variadic_parms);
        cn = nextSibling(cn);
      }
    }
  }

  /* -----------------------------------------------------------------------------
   * cparse_fix_function_decl()
   *
   * Move the prefix of the "type" attribute (excluding any trailing qualifier)
   * to the end of the "decl" attribute.
   * Examples:
   *   decl="f().", type="p.q(const).char"  => decl="f().p.", type="q(const).char"
   *   decl="f().p.", type="p.SomeClass"    => decl="f().p.p.", type="SomeClass"
   *   decl="f().", type="r.q(const).p.int" => decl="f().r.q(const).p.", type="int"
   * ----------------------------------------------------------------------------- */

  private static void cparse_fix_function_decl(String name, SwigType decl, SwigType type)
  {
    String prefix;
    int prefixLen;
    SwigType last;

    /* The type's prefix is what potentially has to be moved to the end of 'decl' */
    prefix = SwigType_prefix(type);

    /* First some parts (qualifier and array) have to be removed from prefix
       in order to remain in the 'type' attribute. */
    last = SwigType_last(prefix);
    while (last != null)
    {
      if (SwigType_isqualifier(last) || SwigType_isarray(last))
      {
        /* Keep this part in the 'type' */
        Delslice(prefix, Len(prefix) - Len(last), DOH_END);
        Delete(last);
        last = SwigType_last(prefix);
      }
      else
      {
        /* Done with processing prefix */
        Delete(last);
        last = null;
      }
    }

    /* Transfer prefix from the 'type' to the 'decl' attribute */
    prefixLen = Len(prefix);
    if (prefixLen > 0)
    {
      Append(decl, prefix);
      Delslice(type, 0, prefixLen);
      if (template_debug != 0)
      {
        Printf(stdout, "    change function '%s' to type='%s', decl='%s'\n", name, type, decl);
      }
    }

    Delete(prefix);
  }

  /* -----------------------------------------------------------------------------
   * cparse_postprocess_expanded_template()
   *
   * This function postprocesses the given node after template expansion.
   * Currently the only task to perform is fixing function decl and type attributes.
   * ----------------------------------------------------------------------------- */

  private static void cparse_postprocess_expanded_template(Node n)
  {
    String nodeType;
    if (n == null)
      return;
    nodeType = swigtree_h.nodeType(n); // REVIEW: C local 'nodeType' hides the function nodeType(). The function is assumed to be in tree_c (tree.c).
    if (Getattr(n, "error") != null)
      return;

    if (Equal(nodeType, "cdecl"))
    {
      /* A simple C declaration */
      SwigType d = Getattr(n, "decl");
      if (GetFlag(n, "autodependent") && Getattr(n, "type") != null)
      {
        /* An auto variable deduced as a type template parameter, such as from 'T()', deduces the argument without
         * its reference and top level cv-qualifiers. */
        SwigType_remove_qualifier_reference(Getattr(n, "type"));
      }
      if (d != null && SwigType_isfunction(d))
      {
        /* A function node */
        SwigType t = Getattr(n, "type");
        if (t != null)
        {
          String name = Getattr(n, "name");
          cparse_fix_function_decl(name, d, t);
        }
      }
    }
    else
    {
      /* Look for any children */
      Node cn = firstChild(n);
      while (cn != null)
      {
        cparse_postprocess_expanded_template(cn);
        cn = nextSibling(cn);
      }
    }
  }

  /* -----------------------------------------------------------------------------
   * replace_placeholder_decltype()
   *
   * Replace a 'decltype(name)' base of type 't', 'name' being a placeholder non-type template parameter, the 'N' of
   * 'template<auto N>', with 'argtype', its argument's type.  SwigType_typename_replace() handles any other decltype.
   * ----------------------------------------------------------------------------- */

  private static void replace_placeholder_decltype(SwigType t, String name, SwigType argtype)
  {
    String expr = SwigType_decltype_expr(t);
    if (expr != null && Equal(expr, name))
    {
      SwigType prefix = SwigType_prefix(t);
      Clear(t);
      Append(t, prefix);
      Append(t, argtype);
      Delete(prefix);
    }
    Delete(expr);
  }

  /* -----------------------------------------------------------------------------
   * splice_partial_slot()
   *
   * Bind a single $N substitution: at the given 0-based index in *templateparms_p,
   * replace the slot's type with bound_type for a non-variadic primary parm, or
   * splice bound_type (a parenthesised parmlist like "(int,double)" or "()") as
   * zero or more parms in place of the slot for a variadic primary parm. The
   * variadic-ness is read from templateparmsraw, which is the unmodified
   * partial-spec parm list captured before any binding took place.
   * ----------------------------------------------------------------------------- */

  private static void splice_partial_slot(int index, SwigType bound_type, ref ParmList templateparms_p, ParmList templateparmsraw)
  {
    ParmList templateparms = templateparms_p;
    Parm parm = ParmList_nth_parm(templateparms, (uint)index);
    if (parm == null)
      return;
    Parm raw_parm = ParmList_nth_parm(templateparmsraw, (uint)index);
    bool parm_is_variadic = raw_parm != null && SwigType_isvariadic(Getattr(raw_parm, "type"));
    if (parm_is_variadic)
    {
      List types = SwigType_parmlist(bound_type);
      ParmList new_parms = null;
      Parm last_new_parm = null;
      int i;
      int nargs = Len(types);
      for (i = 0; i < nargs; i++)
      {
        SwigType argtype = Copy(Getitem(types, i));
        Parm new_parm = NewParmWithoutFileLineInfo(argtype, null);
        if (new_parms == null)
        {
          new_parms = new_parm;
        }
        else
        {
          set_nextSibling(last_new_parm, new_parm);
        }
        last_new_parm = new_parm;
      }
      new_parms = ParmList_join(new_parms, nextSibling(parm));
      if (index == 0)
      {
        templateparms_p = new_parms;
      }
      else
      {
        Parm prev = ParmList_nth_parm(templateparms, (uint)(index - 1));
        System.Diagnostics.Debug.Assert(prev != null);
        set_nextSibling(prev, new_parms);
      }
      Delete(types);
    }
    else
    {
      Setattr(parm, "type", bound_type);
    }
  }

  /* -----------------------------------------------------------------------------
   * bind_partial_leaf()
   *
   * Bind a leaf substitution: partialtype contains exactly one $N, optionally
   * decorated with prefix elements (eg "p.$1", "r.q(const).$1") and/or a leading
   * "v." marker for a variadic capture. The bound concrete type is extracted
   * from `concrete` by matching the prefix and suffix around $N; for a variadic
   * capture, the extracted text is wrapped as a parenthesised parmlist before
   * being installed via splice_partial_slot. templateparmsraw is the unmodified
   * partial-spec parm list, used to identify which $N slots are variadic.
   *
   * Example (decorated leaf):
   *   template <typename T> struct Foo<T *const&> {};   // partial = r.q(const).p.$1
   *   %template(FooIPCR) Foo<int *const&>;              // concrete = r.q(const).p.int
   * partialtype       = r.q(const).p.$1
   * concrete          = r.q(const).p.int
   * templateparmsraw  = (typename T)                    /-- $1 is non-variadic --/
   *   prefix "r.q(const).p." and empty suffix strip to leave "int"
   *   $1 matches to int
   *
   * Example (variadic capture):
   *   template <typename...> struct Pack {};
   *   template <typename... R> struct Foo<Pack<R...>> {};   // inner partial = Pack<(v.$1)>
   *   %template(FooPackID) Foo<Pack<int, double>>;          // inner concrete = Pack<(int,double)>
   * partialtype       = Pack<(v.$1)>
   * concrete          = Pack<(int,double)>
   * templateparmsraw  = (typename... R)                     /-- $1 is variadic --/
   *   prefix "Pack<(" (with the trailing "v." stripped) and suffix ")>" enclose "int,double"
   *   v.$1 captures the pack and matches to (int,double)
   * ----------------------------------------------------------------------------- */

  private static void bind_partial_leaf(SwigType concrete, SwigType partialtype, ref ParmList templateparms_p, ParmList templateparmsraw)
  {
    string cp = Char(partialtype);
    /* REVIEW: C pointer arithmetic on cp is converted to string indexes. c, s and the prefix lengths are indexes. */
    int c = strchr(cp, '$');
    System.Diagnostics.Debug.Assert(c >= 0);

    int prefix_length = c;
    int type_length = Len(concrete);
    int s = c + 1;
    while (isdigit(At(cp, s)))
      s++;
    string suffix = cp.Substring(s);
    int suffix_length = suffix.Length;
    int index = atoi(cp.Substring(c + 1)) - 1;
    System.Diagnostics.Debug.Assert(index >= 0);

    /* Skip a trailing 2-character variadic marker "v." in the prefix - it is not present in the concrete type. */
    bool is_variadic_capture = prefix_length >= 2 && strncmp(cp.Substring(prefix_length - 2), "v.", 2) == 0;
    int real_prefix_length = is_variadic_capture ? prefix_length - 2 : prefix_length;
    String real_prefix = NewStringWithSize(cp, real_prefix_length);
    SwigType bound;
    if (Strstr(concrete, real_prefix) == 0 && strcmp(Char(concrete).Substring(type_length - suffix_length), suffix) == 0)
    {
      bound = NewStringWithSize(Char(concrete).Substring(real_prefix_length), type_length - suffix_length - real_prefix_length);
      if (is_variadic_capture)
      {
        /* Wrap the captured pack as a proper parmlist for splice_partial_slot. */
        SwigType parmlist = NewStringf("(%s)", bound);
        Delete(bound);
        bound = parmlist;
      }
    }
    else
    {
      /* Pattern doesn't match - fallback to using the full type. */
      bound = Copy(concrete);
    }
    Delete(real_prefix);

    splice_partial_slot(index, bound, ref templateparms_p, templateparmsraw);
    Delete(bound);
  }

  /* Forward declaration for recursion. */
  /* C# needs no forward declaration. resolve_partial_args() is defined below. */

  /* -----------------------------------------------------------------------------
   * resolve_partial_arglists()
   *
   * Pair pp_inner (partial-spec arg list, may contain $N) against c_inner
   * (concrete arg list) elementwise and bind each $N. A trailing variadic v.$N
   * in pp_inner absorbs all remaining concrete items as a parenthesised
   * parmlist for splice_partial_slot. templateparmsraw is the unmodified
   * partial-spec parm list, used to identify which $N slots are variadic.
   *
   * Example:
   *   template <typename A, typename... ARGS> struct Foo<Pack<A, ARGS...>> {};
   *   %template(FooID) Foo<Pack<int, double, float>>;
   * pp_inner          = ($1,v.$2)
   * c_inner           = (int,double,float)
   * templateparmsraw  = (typename A, typename... ARGS)  /-- $2 is variadic --/
   *   $1   matches to int
   *   v.$2 matches to the remaining args as (double,float)
   * ----------------------------------------------------------------------------- */

  private static void resolve_partial_arglists(List c_inner, List pp_inner, ref ParmList templateparms_p, ParmList templateparmsraw)
  {
    int n_pp = Len(pp_inner);
    int n_c = Len(c_inner);
    int i;
    for (i = 0; i < n_pp; i++)
    {
      SwigType pp = Getitem(pp_inner, i);
      if (i == n_pp - 1 && SwigType_isvariadic(pp))
      {
        /* Trailing variadic captures all remaining concrete items as a parmlist. */
        String parmlist = NewString("(");
        int j;
        for (j = i; j < n_c; j++)
        {
          if (j > i)
            Append(parmlist, ",");
          Append(parmlist, Getitem(c_inner, j));
        }
        Append(parmlist, ")");
        string pps = Char(pp);
        System.Diagnostics.Debug.Assert(strncmp(pps, "v.$", 3) == 0);
        int index = atoi(pps.Substring(3)) - 1;
        splice_partial_slot(index, parmlist, ref templateparms_p, templateparmsraw);
        Delete(parmlist);
      }
      else if (i < n_c)
      {
        SwigType c = Getitem(c_inner, i);
        resolve_partial_args(c, pp, ref templateparms_p, templateparmsraw);
      }
    }
  }

  /* -----------------------------------------------------------------------------
   * resolve_partial_args()
   *
   * Walk partialtype against concrete, pairing each $N substitution with the
   * corresponding sub-component of concrete and binding it into *templateparms_p.
   *
   * partialtype: type from a partial specialization where template parameter
   *   names have been replaced by $N variables, eg "Pack<($1,v.$2)>".
   * concrete:    matching instantiated type, eg "Pack<(int,double)>".
   * templateparmsraw: unmodified partial-spec parm list, used only to decide
   *   whether each $N slot is variadic.
   *
   * If partialtype has at most one $ substitution, it is bound as a leaf via
   * prefix/suffix extraction (handles decorated leaves like p.$1, r.q(const).$1).
   *
   * If partialtype has multiple $ substitutions, it is structurally decomposed:
   *   - template wrapper Foo<(...)> via SwigType_templateargslist,
   *   - function type f(args).result via SwigType_pop_function (return type
   *     resolved separately, args resolved as a parmlist).
   * The inner partial list is paired pairwise with the inner concrete list and
   * resolved recursively. A trailing variadic v.$N in the inner partial list
   * absorbs any remaining concrete inner items as a parenthesised parmlist.
   * ----------------------------------------------------------------------------- */

  private static void resolve_partial_args(SwigType concrete, SwigType partialtype, ref ParmList templateparms_p, ParmList templateparmsraw)
  {
    int dollars = 0;
    foreach (char ch in Char(partialtype))
    {
      if (ch == '$')
        dollars++;
    }
    if (dollars == 0)
      return;
    if (dollars == 1)
    {
      bind_partial_leaf(concrete, partialtype, ref templateparms_p, templateparmsraw);
      return;
    }

    /* Multiple substitutions: function type f(args).result */
    if (SwigType_isfunction(partialtype) && SwigType_isfunction(concrete))
    {
      SwigType pp_copy = Copy(partialtype);
      SwigType c_copy = Copy(concrete);
      SwigType pp_fpart = SwigType_pop_function(pp_copy); /* leaves return type in pp_copy */
      SwigType c_fpart = SwigType_pop_function(c_copy);
      /* Resolve return type (pp_copy may itself contain $N substitutions). */
      resolve_partial_args(c_copy, pp_copy, ref templateparms_p, templateparmsraw);
      /* Resolve function args. */
      List pp_args = SwigType_parmlist(pp_fpart);
      List c_args = SwigType_parmlist(c_fpart);
      if (pp_args != null && c_args != null)
        resolve_partial_arglists(c_args, pp_args, ref templateparms_p, templateparmsraw);
      Delete(pp_args);
      Delete(c_args);
      Delete(pp_fpart);
      Delete(c_fpart);
      Delete(pp_copy);
      Delete(c_copy);
      return;
    }

    /* Multiple substitutions: structurally decompose the template wrapper. */
    List pp_inner = SwigType_templateargslist(partialtype);
    List c_inner = SwigType_templateargslist(concrete);
    if (pp_inner != null && c_inner != null)
      resolve_partial_arglists(c_inner, pp_inner, ref templateparms_p, templateparmsraw);
    Delete(pp_inner);
    Delete(c_inner);
  }

  /* -----------------------------------------------------------------------------
   * rebuild_abbreviated_decl()
   *
   * Rebuild an abbreviated function template's declarator parameters from its parms, which have the invented template
   * parameters to substitute: 'f(auto).' becomes 'f(__dummy_auto_0__).' and expands to 'f(int).'.  Only the node being
   * instantiated is rebuilt, as a directive's declarator spelt with 'auto' matches the template's declarator as written.
   * ----------------------------------------------------------------------------- */

  private static void rebuild_abbreviated_decl(Node n)
  {
    ParmList parms = Getattr(n, "parms");
    SwigType decl = Getattr(n, "decl");
    Parm tp;
    bool abbreviated = false;
    for (tp = Getattr(n, "templateparms"); tp != null && !abbreviated; tp = nextSibling(tp))
      abbreviated = GetFlag(tp, "abbreviated_auto");
    if (abbreviated && parms != null && SwigType_isfunction(decl))
    {
      SwigType newdecl = SwigType_replace_function_parms(Copy(decl), parms);
      Setattr(n, "decl", newdecl);
      Delete(newdecl);
    }
  }

  /* -----------------------------------------------------------------------------
   * explicit_template_argument_count()
   *
   * The number of an instantiation's template arguments that make up its name, which directives match, and the generated
   * call: those a call can write, so none after the first pack, which takes every explicit argument left.  An abbreviated
   * template's invented parameters are written although deducible, so the call reaches the one instantiated, 'f<const int>'.
   * ----------------------------------------------------------------------------- */

  private static int explicit_template_argument_count(ParmList templateparms, ParmList tparms)
  {
    int unused_pos = 0; // REVIEW: C passes 0 (NULL) for the int * output. The port passes a local that is not read.
    Parm pack = ParmList_find_variadic_parm(templateparms, out unused_pos);
    int later_singles = pack != null ? ParmList_len_nonvariadic(nextSibling(pack)) : 0;
    return ParmList_len(tparms) - later_singles;
  }

  /* -----------------------------------------------------------------------------
   * template_parm_placeholder()
   *
   * A name for the template parameter at 'position' that cannot occur in a type or in code, which replaces the
   * parameter's name until every parameter's name is replaced, before the template arguments replace the placeholders.
   * ----------------------------------------------------------------------------- */

  private static String template_parm_placeholder(int position)
  {
    return NewStringf("$swig_tparm%d", position);
  }

  /* -----------------------------------------------------------------------------
   * template_pack_placeholders()
   *
   * A copy of 'expanded_variadic_parms', the template arguments of a variadic template parameter pack, with a
   * placeholder as the type of each, which replaces the argument when the pack is expanded until every template
   * parameter's name is replaced.  0 if there are no arguments.
   * ----------------------------------------------------------------------------- */

  private static ParmList template_pack_placeholders(ParmList expanded_variadic_parms)
  {
    ParmList placeholders = CopyParmList(expanded_variadic_parms);
    Parm p;
    int position = 1;
    for (p = placeholders; p != null; p = nextSibling(p), position++)
    {
      String placeholder = NewStringf("$swig_tpack%d", position);
      Setattr(p, "type", placeholder);
      Delete(placeholder);
    }
    return placeholders;
  }

  /* -----------------------------------------------------------------------------
   * Swig_cparse_template_expand()
   * ----------------------------------------------------------------------------- */

  public static int Swig_cparse_template_expand(Node n, String rname, ParmList tparms, Symtab tscope)
  {
    List patchlist, cpatchlist, typelist;
    String templateargs;
    String tname;
    String name_with_templateargs = null;
    String tbase;
    Parm unexpanded_variadic_parm = null;
    ParmList expanded_variadic_parms = null;
    ParmList pack_placeholders;
    ParmList templateparms = Getattr(n, "templateparms");
    ParmList templateparmsraw = null;
    patchlist = NewList();  /* List of String * ("name" and "value" attributes) */
    cpatchlist = NewList(); /* List of String * (code) */
    typelist = NewList();   /* List of SwigType * types */

    rebuild_abbreviated_decl(n);

    templateargs = NewStringEmpty();
    if (Equal(Getattr(n, "templatetype"), "cdecl") && SwigType_isfunction(Getattr(n, "decl")))
    {
      ParmList emit_parms = CopyParmListMax(tparms, explicit_template_argument_count(templateparms, tparms));
      SwigType_add_template(templateargs, emit_parms);
      Delete(emit_parms);
    }
    else
    {
      SwigType_add_template(templateargs, tparms);
    }

    tname = Copy(Getattr(n, "name"));
    tbase = Swig_scopename_last(tname);

    if (Getattr(n, "partialargs") != null)
    {
      /* Partial specialization */
      templateparmsraw = CopyParmList(Getattr(n, "templateparms")); // REVIEW: C declares a new local here that shadows the outer templateparmsraw. The outer one is reassigned before it is read, so the port assigns it.
      Setattr(n, "templateparmsraw", templateparmsraw);
      templateparms = CopyParmList(Getattr(n, "templateparms"));
      Parm p, tp;
      ParmList ptargs = SwigType_function_parms(Getattr(n, "partialargs"), n);
      p = ptargs;
      tp = tparms;
      /* Adjust templateparms so that the type is expanded, eg typename => int */
      while (p != null)
      {
        SwigType ptype = Getattr(p, "type");
        SwigType tptype = tp != null ? Getattr(tp, "type") : null;
        if (ptype != null && (tptype != null || SwigType_isvariadic(ptype)))
        {
          SwigType ty = tptype != null ? Swig_symbol_typedef_reduce(tptype, tscope) : NewStringEmpty();
          resolve_partial_args(ty, ptype, ref templateparms, templateparmsraw);
          Delete(ty);
        }
        p = nextSibling(p);
        if (tp != null)
          tp = nextSibling(tp);
      }
      Delete(ptargs);
      Setattr(n, "templateparms", templateparms);
    }
    else
    {
      Setattr(n, "templateparmsraw", Getattr(n, "templateparms"));
      templateparms = CopyParmList(tparms);
      Setattr(n, "templateparms", templateparms);
    }

    /* Handle variadic parms.  The variadic may sit anywhere in the templateparms list -
     * C++20 [dcl.fct]/19 appends invented type template parameters (from abbreviated
     * 'auto' parms) after the explicit list, which can leave the pack in the middle.
     * Slice out exactly the user args the pack absorbs so downstream consumers
     * (expand_variadic_parms, SwigType_variadic_replace) iterate to NULL without
     * accidentally walking into trailing invented entries. */
    templateparmsraw = Getattr(n, "templateparmsraw");
    {
      int variadic_pos = 0;
      unexpanded_variadic_parm = ParmList_find_variadic_parm(templateparmsraw, out variadic_pos);
      if (unexpanded_variadic_parm != null)
      {
        /* Explicit arguments fill the first pack ([temp.arg.explicit]/9) and leave later packs empty, so the first takes all
         * but those of the non-pack parms, counted as such so that a second pack comes out empty, not one argument short. */
        int absorbed = ParmList_len(templateparms) - ParmList_len_nonvariadic(templateparmsraw);
        Parm slice = ParmList_nth_parm(templateparms, (uint)variadic_pos);
        expanded_variadic_parms = CopyParmListMax(slice, absorbed);
      }
    }

    /* A variadic template parameter pack is expanded with placeholders for its arguments, which replace them only after
     * every template parameter's name is replaced, so that a name in them is not replaced too, such as the 'T' given for
     * 'Ts' here:
     *   template<class T, class... Ts> struct V { void f(T t, Ts... ts); };
     *   %template(VT) V<int, T>;
     */
    pack_placeholders = template_pack_placeholders(expanded_variadic_parms);

    /*  Printf(stdout,"targs = '%s'\n", templateargs);
       Printf(stdout,"rname = '%s'\n", rname);
       Printf(stdout,"tname = '%s'\n", tname);  */
    cparse_template_expand(n, n, tname, rname, templateargs, patchlist, typelist, cpatchlist, unexpanded_variadic_parm, pack_placeholders);

    /* Set the name */
    {
      String name = Getattr(n, "name");
      if (name != null)
      {
        String nodeType = swigtree_h.nodeType(n); // REVIEW: C local 'nodeType' hides the function nodeType(). The function is assumed to be in tree_c (tree.c).
        name_with_templateargs = NewStringf("%s%s", name, templateargs);
        if (!(Equal(nodeType, "constructor") || Equal(nodeType, "destructor")))
        {
          Setattr(n, "name", name_with_templateargs);
        }
      }
    }

    /* Patch all of the types */
    {
      Parm tp = Getattr(n, "templateparms");
      /*    Printf(stdout,"%s\n", ParmList_str_defaultargs(tp)); */

      if (tp != null)
      {
        Symtab tsdecl = Getattr(n, "sym:symtab");
        String tsname = Getattr(n, "sym:name");
        /* The types in typelist in which a template parameter is replaced, so that the template's own name is too */
        List patched_types = NewList();
        Iterator ti;
        int named = 0;
        int position;
        int i;
        Parm p;

        /* Replace each template parameter's name with a placeholder first and then each placeholder with its template
         * argument, so that a name in an argument is not replaced by a later parameter's argument, such as the 'U' given
         * for 'T' here:
         *   template<class T, class U> struct Y { T t; };
         *   %template(YU) Y<U, int>;
         */
        for (p = tp, position = 1; p != null; p = nextSibling(p), position++)
        {
          String name = Getattr(p, "name");
          if (name != null)
          {
            String placeholder = template_parm_placeholder(position);
            named = 1;

            for (i = 0; i < Len(patchlist); i++)
            {
              /* Patch String or SwigType, eg the T in Foo<(T)> or the TT in X<(TT)>::meth */
              Replace(Getitem(patchlist, i), name, placeholder, DOH_REPLACE_ID);
            }

            for (i = 0; i < Len(cpatchlist); i++)
            {
              /* Patch String with C++ String type, eg the T in Foo< T > or the TT in X< TT >::meth, also #T */
              Replace(Getitem(cpatchlist, i), name, placeholder, DOH_REPLACE_ID);
            }
            Delete(placeholder);
          }
        }

        for (i = 0; i < Len(typelist); i++)
        {
          SwigType s = Getitem(typelist, i);
          int patched = 0;

          if (named != 0)
            SwigType_variadic_replace(s, unexpanded_variadic_parm, pack_placeholders);

          for (p = tp, position = 1; p != null; p = nextSibling(p), position++)
          {
            String name = Getattr(p, "name");
            SwigType argtype = Getattr(p, "argtype");
            if (name != null)
            {
              Node tynode;
              String tyname;

              if (argtype != null)
                replace_placeholder_decltype(s, name, argtype);

              /*
                The approach of 'trivially' replacing template arguments is kind of fragile.
                In particular if types with similar name in different namespaces appear.
                We will not replace template args if a type/class exists with the same
                name which is not a template.
              */
              tynode = Swig_symbol_clookup(s, null);
              tyname = tynode != null ? Getattr(tynode, "sym:name") : null;
              if (tyname == null || tsname == null || !Equal(tyname, tsname) || Getattr(tynode, "templatetype") != null)
              {
                String placeholder = template_parm_placeholder(position);
                SwigType_typename_replace(s, name, placeholder);
                Delete(placeholder);
                patched = 1;
              }
            }
          }
          if (patched != 0)
            Append(patched_types, s);
        }

        /* The arguments of a variadic template parameter pack replace their placeholders */
        {
          Parm ep;
          Parm pp;
          for (ep = expanded_variadic_parms, pp = pack_placeholders; ep != null && pp != null; ep = nextSibling(ep), pp = nextSibling(pp))
          {
            SwigType argtype = Getattr(ep, "type");
            String pack_placeholder = Getattr(pp, "type");
            String argstr = SwigType_str(argtype, null);
            for (i = 0; i < Len(patchlist); i++)
            {
              Replace(Getitem(patchlist, i), pack_placeholder, argtype, DOH_REPLACE_ID);
            }
            for (i = 0; i < Len(typelist); i++)
            {
              SwigType_typename_replace(Getitem(typelist, i), pack_placeholder, argtype);
            }
            for (i = 0; i < Len(cpatchlist); i++)
            {
              Replace(Getitem(cpatchlist, i), pack_placeholder, argstr, DOH_REPLACE_ID);
            }
            Delete(argstr);
          }
        }

        for (p = tp, position = 1; p != null; p = nextSibling(p), position++)
        {
          String name = Getattr(p, "name");
          if (name != null)
          {
            String value = Getattr(p, "value");
            String placeholder = template_parm_placeholder(position);
            String stringised = NewStringf("#%s", placeholder);
            String qvalue;
            String dvalue;
            String valuestr;
            String quoted;

            if (value == null)
              value = Getattr(p, "type");
            qvalue = Swig_symbol_typedef_reduce(value, tsdecl);
            dvalue = Swig_symbol_type_qualify(qvalue, tsdecl);
            if (SwigType_istemplate(dvalue))
            {
              String ty = Swig_symbol_template_deftype(dvalue, tscope);
              Delete(dvalue);
              dvalue = ty;
            }

            System.Diagnostics.Debug.Assert(dvalue != null);
            valuestr = SwigType_str(dvalue, null);
            quoted = NewStringf("\"%s\"", valuestr);

            for (i = 0; i < Len(patchlist); i++)
            {
              Replace(Getitem(patchlist, i), placeholder, dvalue, DOH_REPLACE_ID);
            }
            for (i = 0; i < Len(typelist); i++)
            {
              SwigType_typename_replace(Getitem(typelist, i), placeholder, dvalue);
            }
            for (i = 0; i < Len(cpatchlist); i++)
            {
              String s = Getitem(cpatchlist, i);
              /* Stringising that ought to be done in the preprocessor really, eg #T => "int" */
              Replace(s, stringised, quoted, DOH_REPLACE_ID);
              Replace(s, placeholder, valuestr, DOH_REPLACE_ID);
            }
            Delete(quoted);
            Delete(valuestr);
            Delete(dvalue);
            Delete(qvalue);
            Delete(stringised);
            Delete(placeholder);
          }
        }

        /* The template's own name is replaced last, so that the template arguments it is given are not replaced */
        if (named != 0)
        {
          for (i = 0; i < Len(patchlist); i++)
          {
            /* Try treat the string as a proper SwigType thought it's usually a string containing an unparsed
             * C type.  The proper fix would be to parse the String to convert it to a SwigType say using
             * Swig_cparse_type, but we'd need a re-entrant parser for that. This hack usually works for simple types.
             */
            SwigType_typename_replace(Getitem(patchlist, i), tbase, name_with_templateargs);
          }
        }
        for (ti = First(patched_types); ti.item != null; ti = Next(ti))
        {
          SwigType_typename_replace(ti.item, tbase, name_with_templateargs);
        }
        Delete(patched_types);
      }
      else
      {
        /* No template parameters at all.  This could be a specialization */
        int i, sz;
        sz = Len(typelist);
        for (i = 0; i < sz; i++)
        {
          String s = Getitem(typelist, i);
          SwigType_variadic_replace(s, unexpanded_variadic_parm, expanded_variadic_parms);
          SwigType_typename_replace(s, tbase, name_with_templateargs);
        }
      }
    }
    cparse_postprocess_expanded_template(n);

    /* Patch bases */
    {
      List bases = Getattr(n, "baselist");
      if (bases != null)
      {
        Iterator b;
        for (b = First(bases); b.item != null; b = Next(b))
        {
          String qn = Swig_symbol_type_qualify(b.item, tscope);
          Clear(b.item);
          Append(b.item, qn);
          Delete(qn);
        }
      }
    }
    Delete(name_with_templateargs);
    Delete(patchlist);
    Delete(cpatchlist);
    Delete(typelist);
    Delete(tbase);
    Delete(tname);
    Delete(templateargs);
    Delete(pack_placeholders);
    Delete(expanded_variadic_parms);

    return 0;
  }

  private enum EMatch { ExactNoMatch = -2, PartiallySpecializedNoMatch = -1, PartiallySpecializedMatch = 1, ExactMatch = 2 }

  /* Forward declaration so the parmlist matcher and does_parm_match can call each other. */
  /* C# needs no forward declaration. does_parm_match() is defined in the second part of this class. */

  /* -----------------------------------------------------------------------------
   * is_exact_partial_type()
   *
   * Return 1 if parm matches $1, $2, $3 etc exactly without any other prefixes or
   * suffixes. Return 0 otherwise.
   * ----------------------------------------------------------------------------- */

  private static bool is_exact_partial_type(SwigType type)
  {
    string c = Char(type);
    bool is_exact = false;
    if (At(c, 0) == '$' && isdigit(At(c, 1)))
    {
      int suffix = 1;
      /* REVIEW: C pointer loop 'while (++suffix)' is an index loop here. The C test is always true, so the loop ends only at the break. */
      while (true)
      {
        suffix++;
        if (!isdigit(At(c, suffix)))
          break;
      }
      is_exact = At(c, suffix) == '\0';
    }
    return is_exact;
  }

  /* -----------------------------------------------------------------------------
   * match_partial_parmlists()
   *
   * Pair `parms` (concrete arg list) against `pp_parms` (partial-spec arg list,
   * may contain $N) elementwise. A trailing variadic v.$N in pp_parms absorbs
   * any trailing concrete entries.
   *
   * Returns 1 on full match with the summed sub-priorities written to *priority,
   * 0 on no match (priority left untouched).
   *
   * Example:
   *   template <typename A, typename... ARGS> struct Foo<Pack<A, ARGS...>> {};
   *   %template(FooID) Foo<Pack<int, double, float>>;
   * pp_parms = ($1,v.$2)
   * parms    = (int,double,float)
   *   $1   matches int     (one sub_priority)
   *   v.$2 matches double  (one sub_priority)
   *   v.$2 matches float   (one sub_priority)
   *   -> returns 1, *priority = sum of sub-priorities
   * ----------------------------------------------------------------------------- */

  private static bool match_partial_parmlists(List parms, List pp_parms, Symtab tscope, ref int priority)
  {
    int parms_len = Len(parms);
    int pp_parms_len = Len(pp_parms);
    bool has_variadic = false;
    int sum = 0;
    int i;

    if (parms_len == 0 && pp_parms_len == 0)
    {
      priority = 0;
      return true;
    }
    if (pp_parms_len > 0)
    {
      SwigType last_pp = Getitem(pp_parms, pp_parms_len - 1);
      if (last_pp != null && SwigType_isvariadic(last_pp))
        has_variadic = true;
    }

    if (has_variadic)
    {
      int required_parms = pp_parms_len - 1;
      SwigType variadic_type;
      if (parms_len < required_parms)
        return false;
      for (i = 0; i < required_parms; i++)
      {
        SwigType p = Getitem(parms, i);
        SwigType pp = Getitem(pp_parms, i);
        int sub_priority = 0;
        EMatch m;
        if (p == null || pp == null)
          return false;
        m = does_parm_match(p, pp, tscope, ref sub_priority);
        if (m < EMatch.PartiallySpecializedMatch)
          return false;
        sum += sub_priority;
      }
      variadic_type = Getitem(pp_parms, required_parms);
      if (template_debug != 0 && parms_len > required_parms)
        Printf(stdout, "        variadic_type='%s'\n", variadic_type);
      for (i = required_parms; i < parms_len; i++)
      {
        SwigType p = Getitem(parms, i);
        int sub_priority = 0;
        EMatch m;
        if (p == null)
          return false;
        if (template_debug != 0)
          Printf(stdout, "        matching param[%d]='%s' against variadic='%s'\n", i, p, variadic_type);
        m = does_parm_match(p, variadic_type, tscope, ref sub_priority);
        if (m < EMatch.PartiallySpecializedMatch)
          return false;
        sum += sub_priority;
      }
      priority = sum;
      return true;
    }

    if (parms_len != pp_parms_len)
      return false;
    for (i = 0; i < parms_len; i++)
    {
      SwigType p = Getitem(parms, i);
      SwigType pp = Getitem(pp_parms, i);
      int sub_priority = 0;
      EMatch m;
      if (p == null || pp == null)
        return false;
      m = does_parm_match(p, pp, tscope, ref sub_priority);
      if (m < EMatch.PartiallySpecializedMatch)
        return false;
      sum += sub_priority;
    }
    priority = sum;
    return true;
  }

  /* -----------------------------------------------------------------------------
   * does_parm_match()
   *
   * Template argument deduction - check if a template type matches a partially specialized
   * template parameter type. Typedef reduce 'partial_parm_type' to see if it matches 'type'.
   *
   * type - template parameter type to match against
   * partial_parm_type - specialized template type, for example, r.$1 (partially specialized) or r.int (fully specialized)
   * tscope - template scope
   * specialization_priority - (output) contains a value indicating how good the match is
   *   (higher is better) only set if return is set to PartiallySpecializedMatch or ExactMatch.
   * ----------------------------------------------------------------------------- */

  private const int does_parm_match_EXACT_MATCH_PRIORITY = 99999; /* a number bigger than the length of any conceivable type */
  private const int does_parm_match_TEMPLATE_MATCH_PRIORITY =
    1000; /* a priority added for each nested template, assumes max length of any prefix, such as r.q(const). , is less than this number */

  private static EMatch does_parm_match(SwigType type, SwigType partial_parm_type, Symtab tscope, ref int specialization_priority)
  {
    if (type == null || partial_parm_type == null)
    {
      specialization_priority = -1;
      return EMatch.PartiallySpecializedNoMatch;
    }
    SwigType ty = Swig_symbol_typedef_reduce(type, tscope);
    SwigType pp_prefix = SwigType_prefix(partial_parm_type);
    int pp_len = Len(pp_prefix);
    EMatch match = Strchr(partial_parm_type, '$') < 0 ? EMatch.ExactNoMatch : EMatch.PartiallySpecializedNoMatch;
    specialization_priority = -1;

    if (Equal(ty, partial_parm_type))
    {
      match = EMatch.ExactMatch;
      specialization_priority = does_parm_match_EXACT_MATCH_PRIORITY; /* exact matches always take precedence */
    }
    else if (match == EMatch.PartiallySpecializedNoMatch)
    {
      if (pp_len > 0 && Strncmp(ty, pp_prefix, pp_len) == 0)
      {
        /*
           Type starts with pp_prefix, so it is a partial specialization type match, for example,
           all of the following could match the type in the %template:
             template <typename T> struct XX {};
             template <typename T> struct XX<T &> {};         // r.$1
             template <typename T> struct XX<T const&> {};    // r.q(const).$1
             template <typename T> struct XX<T *const&> {};   // r.q(const).p.$1
             %template(XXX) XX<int *const&>;                  // r.q(const).p.int
           where type="r.q(const).p.int" will match either of pp_prefix="r.", pp_prefix="r.q(const)." pp_prefix="r.q(const).p."
        */
        match = EMatch.PartiallySpecializedMatch;
        specialization_priority = pp_len;
      }
      else if (pp_len == 0 && is_exact_partial_type(partial_parm_type))
      {
        /*
           Type without a prefix match, as in $1 for int
             template <typename T, typename U> struct XX {};
             template <typename T, typename U> struct XX<T, U &> {};  // $1,r.$2
             %template(XXX) XX<int, double&>;                         // int,r.double
         */
        match = EMatch.PartiallySpecializedMatch;
        specialization_priority = pp_len;
      }
      else if (SwigType_isvariadic(partial_parm_type))
      {
        /*
           Variadic partial parameter matches any concrete parameter type,
           e.g. matching int or double against v.$1.
         */
        if (template_debug != 0)
        {
          Printf(stdout, "      variadic partial parameter match for type='%s' partial='%s'\n", type, partial_parm_type);
        }
        match = EMatch.PartiallySpecializedMatch;
        specialization_priority = pp_len;
      }
      else if (SwigType_isfunction(partial_parm_type) && SwigType_isfunction(ty))
      {
        /*
          Function type partial specialization, eg:
            template <typename T> struct Func {};
            template <typename R, typename... A> struct Func<R(A...)> {};
            %template(FII) Func<int(int,int)>;
          matches type="f(int,int).int" and partial_parm_type="f(v.$2).$1"
        */
        SwigType pp_copy = Copy(partial_parm_type);
        SwigType t_copy = Copy(ty);
        SwigType pp_fpart = SwigType_pop_function(pp_copy); /* leaves return type in pp_copy */
        SwigType t_fpart = SwigType_pop_function(t_copy);
        List pp_args = SwigType_parmlist(pp_fpart);
        List t_args = SwigType_parmlist(t_fpart);
        int args_priority = 0;
        if (template_debug != 0)
          Printf(stdout, "        function args='%s' pp_args='%s'\n", t_fpart, pp_fpart);
        if (match_partial_parmlists(t_args, pp_args, tscope, ref args_priority))
        {
          int ret_priority = 0;
          EMatch ret_match = does_parm_match(t_copy, pp_copy, tscope, ref ret_priority);
          if (ret_match >= EMatch.PartiallySpecializedMatch)
          {
            match = EMatch.PartiallySpecializedMatch;
            specialization_priority = args_priority + ret_priority + does_parm_match_TEMPLATE_MATCH_PRIORITY;
          }
        }
        Delete(t_args);
        Delete(pp_args);
        Delete(t_fpart);
        Delete(pp_fpart);
        Delete(t_copy);
        Delete(pp_copy);
      }
      else
      {
        /*
          Check for template types that are templates such as
            template<typename V> struct Vect {};
            template<typename T> class XX {};
            template<class TT> class XX<Vect<TT>> {};
            %template(XXVectInt) XX<Vect<int>>;
          matches type="Vect<(int)>" and partial_parm_type="Vect<($1)>"
         */
        if (SwigType_istemplate(partial_parm_type) && SwigType_istemplate(ty))
        {

          SwigType qt = Swig_symbol_typedef_reduce(ty, tscope);
          String tsuffix = SwigType_templatesuffix(qt);

          SwigType pp_qt = Swig_symbol_typedef_reduce(partial_parm_type, tscope);
          String pp_tsuffix = SwigType_templatesuffix(pp_qt);

          if (Equal(tsuffix, pp_tsuffix) && Len(tsuffix) == 0)
          {
            String tprefix = SwigType_templateprefix(qt);
            String qprefix = SwigType_typedef_qualified(tprefix);

            String pp_tprefix = SwigType_templateprefix(pp_qt);
            String pp_qprefix = SwigType_typedef_qualified(pp_tprefix);

            if (Equal(qprefix, pp_qprefix))
            {
              String templateargs = SwigType_templateargs(qt);
              List parms = SwigType_parmlist(templateargs);

              String pp_templateargs = SwigType_templateargs(pp_qt);
              List pp_parms = SwigType_parmlist(pp_templateargs);

              if (template_debug != 0)
              {
                Printf(stdout,
                       "        templateargs='%s' pp_templateargs='%s' parms_len=%d pp_parms_len=%d\n",
                       templateargs != null ? templateargs : NewString("(null)"),
                       pp_templateargs != null ? pp_templateargs : NewString("(null)"),
                       Len(parms),
                       Len(pp_parms));
              }

              int sub_priority = 0;
              if (match_partial_parmlists(parms, pp_parms, tscope, ref sub_priority))
              {
                match = EMatch.PartiallySpecializedMatch;
                specialization_priority = sub_priority + does_parm_match_TEMPLATE_MATCH_PRIORITY;
              }

              Delete(pp_parms);
              Delete(pp_templateargs);
              Delete(parms);
              Delete(templateargs);
            }

            Delete(pp_qprefix);
            Delete(pp_tprefix);
            Delete(qprefix);
            Delete(tprefix);
          }

          Delete(pp_tsuffix);
          Delete(pp_qt);
          Delete(tsuffix);
          Delete(qt);
        }
      }
    }
    /*
    Printf(stdout, "      does_parm_match %2d %5d [%s] [%s]\n", match, *specialization_priority, type, partial_parm_type);
    */
    Delete(ty);
    return match;
  }

  /* -----------------------------------------------------------------------------
   * template_locate()
   *
   * Search for a template that matches name with given parameters.
   * ----------------------------------------------------------------------------- */

  private static Node template_locate(String name, Parm instantiated_parms, String symname, Symtab tscope)
  {
    Node n = null;
    String tname = null;
    Node templ;
    Symtab primary_scope = null;
    List possiblepartials = null;
    Parm p;
    Parm parms = null;
    Parm targs;
    ParmList expandedparms;
    int[] priorities_matrix = null; // REVIEW: C int * from Malloc() is an int array here. Offsets replace the pointer arithmetic. Free() is removed.
    int max_possible_partials = 0;
    int posslen = 0;

    if (template_debug != 0)
    {
      tname = Copy(name);
      SwigType_add_template(tname, instantiated_parms);
      Printf(stdout, "\n");
      if (symname != null)
        Swig_diagnostic(cparse_file, cparse_line, "Template debug: Searching for match to: '%s' for instantiation of template named '%s'\n", tname, symname);
      else
        Swig_diagnostic(cparse_file, cparse_line, "Template debug: Searching for match to: '%s' for instantiation of empty template\n", tname);
      Delete(tname);
      tname = null;
    }

    /* Search for primary (unspecialized) template */
    templ = Swig_symbol_clookup(name, null);

    if (templ != null)
    {
      /* TODO: check that this is not a specialization (might be a user error specializing a template before a primary template), but note
       * https://stackoverflow.com/questions/9757642/wrapping-specialised-c-template-class-with-swig */
      if (template_debug != 0)
      {
        Printf(stdout, "    found primary template <%s> '%s'\n", ParmList_str_defaultargs(Getattr(templ, "templateparms")), Getattr(templ, "name"));
      }

      tname = Copy(name);
      parms = CopyParmList(instantiated_parms);

      /* All template specializations must be in the primary template's scope, store the symbol table for this scope for specialization lookups */
      primary_scope = Getattr(templ, "sym:symtab");

      /* Add default values from primary template */
      targs = Getattr(templ, "templateparms");
      expandedparms = Swig_symbol_template_defargs(parms, targs, tscope, primary_scope);

      /* Qualify template parameters */
      p = expandedparms;
      while (p != null)
      {
        SwigType ty = Getattr(p, "type");
        if (ty != null)
        {
          SwigType nt = Swig_symbol_type_qualify(ty, tscope);
          Setattr(p, "type", nt);
          Delete(nt);
        }
        p = nextSibling(p);
      }
      SwigType_add_template(tname, expandedparms);

      /* Search for an explicit (exact) specialization. Example: template<> class name<int> { ... } */
      {
        if (template_debug != 0)
        {
          Printf(stdout, "    searching for : '%s' (explicit specialization)\n", tname);
        }
        n = Swig_symbol_clookup_local(tname, primary_scope);
        if (n == null)
        {
          SwigType rname = Swig_symbol_typedef_reduce(tname, tscope);
          if (!Equal(rname, tname))
          {
            if (template_debug != 0)
            {
              Printf(stdout, "    searching for : '%s' (explicit specialization with typedef reduction)\n", rname);
            }
            n = Swig_symbol_clookup_local(rname, primary_scope);
          }
          Delete(rname);
        }
        if (n != null)
        {
          Node tn;
          String nodeType = swigtree_h.nodeType(n); // REVIEW: C local 'nodeType' hides the function nodeType(). The function is assumed to be in tree_c (tree.c).
          if (Equal(nodeType, "template"))
          {
            if (template_debug != 0)
            {
              Printf(stdout, "    explicit specialization found: '%s'\n", Getattr(n, "name"));
            }
            goto success;
          }
          tn = Getattr(n, "template");
          if (tn != null)
          {
            /* Previously wrapped by a template instantiation */
            Node previous_named_instantiation =
              GetFlag(n, "hidden") ? Getattr(n, "csym:nextSibling") : n; /* "hidden" is set when "sym:name" is a __dummy_ name */
            if (symname == null)
            {
              /* Quietly ignore empty template instantiations if there is a previous (empty or non-empty) template instantiation */
              if (template_debug != 0)
              {
                if (previous_named_instantiation != null)
                  Printf(stdout,
                         "    previous instantiation with name '%s' found: '%s' - duplicate empty template instantiation ignored\n",
                         Getattr(previous_named_instantiation, "sym:name"),
                         Getattr(n, "name"));
                else
                  Printf(stdout, "    previous empty template instantiation found: '%s' - duplicate empty template instantiation ignored\n", Getattr(n, "name"));
              }
              return null;
            }
            /* Accept a second instantiation only if previous template instantiation is empty */
            if (previous_named_instantiation != null)
            {
              String previous_name = Getattr(previous_named_instantiation, "name");
              String previous_symname = Getattr(previous_named_instantiation, "sym:name");
              String unprocessed_tname = Copy(name);
              SwigType_add_template(unprocessed_tname, instantiated_parms);

              if (template_debug != 0)
                Printf(stdout, "    previous instantiation with name '%s' found: '%s' - duplicate instantiation ignored\n", previous_symname, Getattr(n, "name"));
              SWIG_WARN_NODE_BEGIN(n); // REVIEW: SWIG_WARN_NODE_BEGIN and SWIG_WARN_NODE_END are C macros. They are kept as calls here.
              Swig_warning(WARN_TYPE_REDEFINED,
                           cparse_file,
                           cparse_line,
                           "Duplicate template instantiation of '%s' with name '%s' ignored,\n",
                           SwigType_namestr(unprocessed_tname),
                           symname);
              Swig_warning(WARN_TYPE_REDEFINED,
                           Getfile(n),
                           Getline(n),
                           "previous instantiation of '%s' with name '%s'.\n",
                           SwigType_namestr(previous_name),
                           previous_symname);
              SWIG_WARN_NODE_END(n);

              Delete(unprocessed_tname);
              return null;
            }
            if (template_debug != 0)
              Printf(stdout,
                     "    previous empty template instantiation found: '%s' - using as duplicate instantiation overrides empty template instantiation\n",
                     Getattr(n, "name"));
            n = tn;
            goto success;
          }
          Swig_error(cparse_file, cparse_line, "'%s' is not defined as a template. (%s)\n", name, swigtree_h.nodeType(n));
          Delete(tname);
          Delete(parms);
          return null; /* Found a match, but it's not a template of any kind. */
        }
      }

      /* Search for partial specializations.
       * Example: template<typename T> class name<T *> { ... }

       * There are 3 types of template arguments:
       * (1) Template type arguments
       * (2) Template non type arguments
       * (3) Template template arguments
       * only (1) is really supported for partial specializations
       */

      /* Rank each template parameter against the desired template parameters then build a matrix of best matches */
      possiblepartials = NewList();
      {
        List partials;

        partials = Getattr(templ, "partials"); /* note that these partial specializations do not include explicit specializations */
        if (partials != null)
        {
          Iterator pi;
          int parms_len = ParmList_len(parms); /* max parameters including defaulted parameters from primary template (ie max parameters) */
          int priorities_row;
          max_possible_partials = Len(partials);
          priorities_matrix = new int[max_possible_partials * parms_len]; /* slightly wasteful allocation for max possible matches */
          priorities_row = 0;
          for (pi = First(partials); pi.item != null; pi = Next(pi))
          {
            Parm pparm = parms; // REVIEW: C local 'p' is renamed 'pparm'. C# forbids a nested local with the same name as the outer 'p'.
            int i = 1;
            Parm partialparms = Getattr(pi.item, "partialparms");
            Parm pp = partialparms;
            String templcsymname = Getattr(pi.item, "templcsymname");
            if (template_debug != 0)
            {
              Printf(stdout, "    checking match: '%s' (partial specialization)\n", templcsymname);
            }
            if (ParmList_len(partialparms) == parms_len)
            {
              bool all_parameters_match = true;
              while (pparm != null && pp != null)
              {
                SwigType t;
                t = Getattr(pparm, "type");
                if (t == null)
                  t = Getattr(pparm, "value");
                if (t != null)
                {
                  EMatch match = does_parm_match(t, Getattr(pp, "type"), tscope, ref priorities_matrix[priorities_row + i - 1]);
                  if (match < EMatch.PartiallySpecializedMatch)
                  {
                    all_parameters_match = false;
                    break;
                  }
                }
                i++;
                pparm = nextSibling(pparm);
                pp = nextSibling(pp);
              }
              if (all_parameters_match)
              {
                Append(possiblepartials, pi.item);
                priorities_row += parms_len;
              }
            }
          }
        }
      }

      posslen = Len(possiblepartials);
      if (template_debug != 0)
      {
        int i;
        if (posslen == 0)
          Printf(stdout, "    matched partials: NONE\n");
        else if (posslen == 1)
          Printf(stdout, "    chosen partial: '%s'\n", Getattr(Getitem(possiblepartials, 0), "templcsymname"));
        else
        {
          Printf(stdout, "    possibly matched partials:\n");
          for (i = 0; i < posslen; i++)
          {
            Printf(stdout, "      '%s'\n", Getattr(Getitem(possiblepartials, i), "templcsymname"));
          }
        }
      }

      if (posslen > 1)
      {
        /* Now go through all the possibly matched partial specialization templates and look for a non-ambiguous match.
         * Exact matches rank the highest and deduced parameters are ranked by how specialized they are, eg looking for
         * a match to const int *, the following rank (highest to lowest):
         *   const int * (exact match)
         *   const T *
         *   T *
         *   T
         *
         *   An ambiguous example when attempting to match as either specialization could match: %template() X<int *, double *>;
         *   template<typename T1, typename T2> class X {};  // primary template
         *   template<typename T1> class X<T1, double *> {}; // specialization (1)
         *   template<typename T2> class X<int *, T2> {};    // specialization (2)
         *
         */
        if (template_debug != 0)
        {
          int row, col;
          int parms_len = ParmList_len(parms);
          Printf(stdout, "      parameter priorities matrix (%d parms):\n", parms_len);
          for (row = 0; row < posslen; row++)
          {
            int priorities_row_offset = row * parms_len;
            Printf(stdout, "        ");
            for (col = 0; col < parms_len; col++)
            {
              Printf(stdout, "%5d ", priorities_matrix[priorities_row_offset + col]);
            }
            Printf(stdout, "\n");
          }
        }
        {
          int row, col;
          int parms_len = ParmList_len(parms);
          /* Printf(stdout, "      parameter priorities inverse matrix (%d parms):\n", parms_len); */
          for (col = 0; col < parms_len; col++)
          {
            int priorities_col = col; /* offset of column 'col' in priorities_matrix */
            int maxpriority = -1;
            /*
               Printf(stdout, "max_possible_partials: %d col:%d\n", max_possible_partials, col);
               Printf(stdout, "        ");
               */
            /* determine the highest rank for this nth parameter */
            for (row = 0; row < posslen; row++)
            {
              int element_ptr = priorities_col + row * parms_len;
              int priority = priorities_matrix[element_ptr];
              if (priority > maxpriority)
                maxpriority = priority;
              /* Printf(stdout, "%5d ", priority); */
            }
            /* Printf(stdout, "\n"); */
            /* flag all the parameters which equal the highest rank */
            for (row = 0; row < posslen; row++)
            {
              int element_ptr = priorities_col + row * parms_len;
              int priority = priorities_matrix[element_ptr];
              priorities_matrix[element_ptr] = (priority >= maxpriority) ? 1 : 0;
            }
          }
        }
        {
          int row, col;
          int parms_len = ParmList_len(parms);
          Iterator pi = First(possiblepartials);
          Node chosenpartials = NewList();
          if (template_debug != 0)
            Printf(stdout, "      priority flags matrix:\n");
          for (row = 0; row < posslen; row++)
          {
            int priorities_row_offset = row * parms_len;
            int highest_count = 0; /* count of highest priority parameters */
            for (col = 0; col < parms_len; col++)
            {
              highest_count += priorities_matrix[priorities_row_offset + col];
            }
            if (template_debug != 0)
            {
              Printf(stdout, "        ");
              for (col = 0; col < parms_len; col++)
              {
                Printf(stdout, "%5d ", priorities_matrix[priorities_row_offset + col]);
              }
              Printf(stdout, "\n");
            }
            if (highest_count == parms_len)
            {
              Append(chosenpartials, pi.item);
            }
            pi = Next(pi);
          }
          if (Len(chosenpartials) > 0)
          {
            /* one or more best match found */
            Delete(possiblepartials);
            possiblepartials = chosenpartials;
            posslen = Len(possiblepartials);
          }
          else
          {
            /* no best match found */
            Delete(chosenpartials);
          }
        }
      }

      if (posslen > 0)
      {
        String s = Getattr(Getitem(possiblepartials, 0), "templcsymname");
        n = Swig_symbol_clookup_local(s, primary_scope);
        if (posslen > 1)
        {
          int i;
          if (n != null)
          {
            Swig_warning(WARN_PARSE_TEMPLATE_AMBIG, cparse_file, cparse_line, "Instantiation of template '%s' is ambiguous,\n", SwigType_namestr(tname));
            Swig_warning(WARN_PARSE_TEMPLATE_AMBIG, Getfile(n), Getline(n), "  instantiation '%s' used,\n", SwigType_namestr(Getattr(n, "name")));
          }
          for (i = 1; i < posslen; i++)
          {
            String templcsymname = Getattr(Getitem(possiblepartials, i), "templcsymname");
            Node ignored_node = Swig_symbol_clookup_local(templcsymname, primary_scope);
            System.Diagnostics.Debug.Assert(ignored_node != null);
            Swig_warning(WARN_PARSE_TEMPLATE_AMBIG,
                         Getfile(ignored_node),
                         Getline(ignored_node),
                         "  instantiation '%s' ignored.\n",
                         SwigType_namestr(Getattr(ignored_node, "name")));
          }
        }
      }

      if (n == null)
      {
        if (template_debug != 0)
        {
          Printf(stdout, "    chosen primary template: '%s'\n", Getattr(templ, "name"));
        }
        n = templ;
      }
    }
    else
    {
      if (template_debug != 0)
      {
        Printf(stdout, "    primary template not found\n");
      }
      /* Give up if primary (unspecialized) template not found as specializations will only exist if there is a primary template */
      n = null;
    }

    if (n == null)
    {
      Swig_error(cparse_file, cparse_line, "Template '%s' undefined.\n", name);
    }
    else if (n != null)
    {
      String nodeType = swigtree_h.nodeType(n); // REVIEW: C local 'nodeType' hides the function nodeType(). The function is assumed to be in tree_c (tree.c).
      if (!Equal(nodeType, "template"))
      {
        Swig_error(cparse_file, cparse_line, "'%s' is not defined as a template. (%s)\n", name, nodeType);
        n = null;
      }
    }
  success:
    Delete(tname);
    Delete(possiblepartials);
    if (template_debug != 0 && n != null)
    {
      /*
      Printf(stdout, "Node: %p\n", n);
      Swig_print_node(n);
      */
      Printf(stdout, "    chosen template:'%s'\n", Getattr(n, "name"));
    }
    Delete(parms);
    return n;
  }

  /* Replace the template parameters of function template 'n' in type 't' with the arguments in 'instantiated_parms'. */

  private static void replace_template_parms(SwigType t, Node n, ParmList instantiated_parms)
  {
    int pass;
    /* Placeholders replace the names first, as in Swig_cparse_template_expand(), so that a name in an argument is kept */
    for (pass = 0; pass < 2; pass++)
    {
      Parm tp = Getattr(n, "templateparms");
      Parm ip = instantiated_parms;
      int position = 1;
      while (tp != null && ip != null)
      {
        String tname = Getattr(tp, "name");
        SwigType value = Getattr(ip, "type");
        if (value == null)
          value = Getattr(ip, "value");
        if (tname != null && value != null)
        {
          String placeholder = template_parm_placeholder(position);
          if (pass == 0)
          {
            SwigType_typename_replace(t, tname, placeholder);
          }
          else
          {
            SwigType_typename_replace(t, placeholder, value);
          }
          Delete(placeholder);
        }
        tp = nextSibling(tp);
        ip = nextSibling(ip);
        position++;
      }
    }
  }

  /* -----------------------------------------------------------------------------
   * instantiated_function_signature()
   *
   * The signature function template 'n' instantiates to with 'instantiated_parms', to compare overloads by: its parameter
   * types and member qualifiers.  'normalised' drops top level cv-qualifiers, as C++ treats 'f(const double)' as 'f(double)';
   * without it the parameters are as written, telling overloads C++ considers the same apart from a plain redeclaration.
   * ----------------------------------------------------------------------------- */

  private static String instantiated_function_signature(Node n, ParmList instantiated_parms, int normalised)
  {
    String sig = NewStringEmpty();
    SwigType decl = Getattr(n, "decl");
    Parm p;
    for (p = Getattr(n, "parms"); p != null; p = nextSibling(p))
    {
      SwigType t = Copy(Getattr(p, "type"));
      replace_template_parms(t, n, instantiated_parms);
      if (normalised != 0)
        SwigType_remove_qualifier(t);
      Printf(sig, "%s|", t);
      Delete(t);
    }
    if (decl != null && SwigType_isfunction(decl))
    {
      SwigType rest = Copy(decl);
      SwigType qualifiers = SwigType_pop_function_qualifiers(rest);
      if (qualifiers != null)
        Printf(sig, "%s", qualifiers);
      Delete(qualifiers);
      Delete(rest);
    }
    return sig;
  }

  /* The return type function template 'n' instantiates to with 'instantiated_parms'. */

  private static SwigType instantiated_return_type(Node n, ParmList instantiated_parms)
  {
    SwigType type = Swig_function_return_type(n);
    replace_template_parms(type, n, instantiated_parms);
    return type;
  }

  /* Whether function templates 'a' and 'b' return the same type once instantiated with 'instantiated_parms'. */

  private static bool same_instantiated_return_type(Node a, Node b, ParmList instantiated_parms)
  {
    SwigType ta = instantiated_return_type(a, instantiated_parms);
    SwigType tb = instantiated_return_type(b, instantiated_parms);
    bool same = Equal(ta, tb);
    Delete(ta);
    Delete(tb);
    return same;
  }

  /* -----------------------------------------------------------------------------
   * check_constrained_overloads()
   *
   * Report an error, returning 1, when two function templates matched by a %template instantiate to the same signature,
   * whether constraints SWIG cannot evaluate tell them apart or C++ finds them ambiguous: wrapping both would mix up their
   * return types.  Overloads written alike with the same constraints, or differing only by top level cv-qualifiers with
   * the same return type, declare the same template, and are left for the redeclaration handling to collapse.
   * ----------------------------------------------------------------------------- */

  private static bool check_constrained_overloads(List matches, String name, ParmList instantiated_parms)
  {
    int i, j;
    int len = Len(matches);
    bool reported = false;
    for (i = 0; i < len && !reported; i++)
    {
      Node ni = Getitem(matches, i);
      String sigi = instantiated_function_signature(ni, instantiated_parms, 1);
      String writteni = instantiated_function_signature(ni, instantiated_parms, 0);
      for (j = i + 1; j < len && !reported; j++)
      {
        Node nj = Getitem(matches, j);
        String sigj = instantiated_function_signature(nj, instantiated_parms, 1);
        String writtenj = instantiated_function_signature(nj, instantiated_parms, 0);
        bool constraints_differ = !Constraint_signatures_equal(ni, nj); // REVIEW: Constraint_signatures_equal() is assumed to return bool.
        if (Equal(sigi, sigj) && (constraints_differ || (!Equal(writteni, writtenj) && !same_instantiated_return_type(ni, nj, instantiated_parms))))
        {
          String tname = Copy(name);
          String namestr;
          SwigType_add_template(tname, instantiated_parms);
          namestr = SwigType_namestr(tname);
          if (constraints_differ)
          {
            String displayi = Constraint_display_str(ni);
            String displayj = Constraint_display_str(nj);
            Swig_error(cparse_file,
                       cparse_line,
                       "Ambiguous template instantiation of '%s'. Overloaded declarations of '%s' with '%s' and '%s' instantiate to the same " +
                       "function signature and SWIG does not evaluate constraints to choose between them.\n",
                       namestr,
                       name,
                       displayi,
                       displayj);
            Delete(displayi);
            Delete(displayj);
          }
          else
          {
            Swig_error(cparse_file,
                       cparse_line,
                       "Ambiguous template instantiation of '%s'. Overloaded declarations of '%s' instantiate to the same function signature, " +
                       "which C++ makes an ambiguous call.\n",
                       namestr,
                       name);
          }
          Delete(namestr);
          Delete(tname);
          reported = true;
        }
        Delete(sigj);
        Delete(writtenj);
      }
      Delete(sigi);
      Delete(writteni);
    }
    return reported;
  }

  /* Whether 'matches' already holds a declaration with the declarator and constraints of 'n'. */

  private static bool already_matched(List matches, Node n)
  {
    Iterator mi;
    for (mi = First(matches); mi.item != null; mi = Next(mi))
    {
      if (Equal(Getattr(n, "decl"), Getattr(mi.item, "decl")) && Constraint_signatures_equal(n, mi.item))
        return true;
    }
    return false;
  }

  /* The kinds of template parameter, so also of the template arguments they take. */
  private enum ETemplateKind { TemplateKindUnknown, TemplateKindType, TemplateKindNonType, TemplateKindTemplate }

  /* -----------------------------------------------------------------------------
   * template_parameter_kind()
   *
   * The kind of template parameter 'tp': a type parameter such as 'typename T' or 'class... Ts', a template template
   * parameter such as 'template<class> class TT' or a non-type parameter such as 'int N' or 'auto... Vs'. Unknown for a
   * parameter with a type not declared to SWIG, such as 'std::size_t N' or the 'T V' of 'template<typename T, T V>',
   * which the parser takes to be a type parameter constrained by a concept of that name.
   * ----------------------------------------------------------------------------- */

  private static ETemplateKind template_parameter_kind(Parm tp)
  {
    if (GetFlag(tp, "templatetemplate"))
      return ETemplateKind.TemplateKindTemplate;
    if (GetFlag(tp, "undeclaredconstraint"))
      return ETemplateKind.TemplateKindUnknown;
    return Parm_is_template_type_parm(tp) ? ETemplateKind.TemplateKindType : ETemplateKind.TemplateKindNonType;
  }

  /* -----------------------------------------------------------------------------
   * any_declaration()
   *
   * Checkfunc for Swig_symbol_clookup_check() that matches any declaration.  Unlike a lookup without a checkfunc, it
   * does not repeat Warning 315 for a using-declaration of a name that is not declared.
   * ----------------------------------------------------------------------------- */

  private static Node any_declaration(Node n)
  {
    return n;
  }

  /* -----------------------------------------------------------------------------
   * declaration_argument_kind()
   *
   * The kind of template argument, if known, that a name declared by 'n' makes: a type for a class, enum or typedef,
   * a template for a class or alias template and a value for a variable, function, enumerator or constant.
   * ----------------------------------------------------------------------------- */

  private static ETemplateKind declaration_argument_kind(Node n)
  {
    String nodetype = swigtree_h.nodeType(n);
    if (Equal(nodetype, "class") || Equal(nodetype, "classforward") || Equal(nodetype, "enum") || Equal(nodetype, "enumforward"))
      return ETemplateKind.TemplateKindType;
    if (Equal(nodetype, "cdecl"))
      return Checkattr(n, "storage", "typedef") ? ETemplateKind.TemplateKindType : ETemplateKind.TemplateKindNonType;
    if (Equal(nodetype, "enumitem") || Equal(nodetype, "constant"))
      return ETemplateKind.TemplateKindNonType;
    if (Equal(nodetype, "template"))
    {
      /* A class or alias template is named as a template, a function template as a function */
      String templatetype = Getattr(n, "templatetype");
      if (Equal(templatetype, "class") || Equal(templatetype, "classforward") || Checkattr(n, "storage", "typedef"))
        return ETemplateKind.TemplateKindTemplate;
      if (Equal(templatetype, "cdecl"))
        return ETemplateKind.TemplateKindNonType;
    }
    return ETemplateKind.TemplateKindUnknown;
  }

  /* -----------------------------------------------------------------------------
   * template_argument_kind()
   *
   * The kind of template parameter that 'p', an explicit template argument of a %template, is for: a type, a non-type
   * parameter for an expression or the name of a variable, function or enumerator, or a template template parameter for
   * the name of a class or alias template.  Unknown for a name that is not declared to SWIG, which could be any of them.
   * ----------------------------------------------------------------------------- */

  private static ETemplateKind template_argument_kind(Parm p, Symtab tscope)
  {
    SwigType type = Getattr(p, "type");
    ETemplateKind kind = ETemplateKind.TemplateKindUnknown;
    Node n;
    if (type == null)
      return Getattr(p, "value") != null ? ETemplateKind.TemplateKindNonType : ETemplateKind.TemplateKindUnknown;
    if (GetFlag(p, "variablevalue"))
      return ETemplateKind.TemplateKindNonType;
    if (SwigType_type(type) != T_USER)
      return ETemplateKind.TemplateKindType;
    n = Swig_symbol_clookup_check(type, tscope, any_declaration);
    if (n != null)
    {
      kind = declaration_argument_kind(n);
    }
    else if (SwigType_istemplate(type))
    {
      /* A template-id is a type when it names a specialization of a class or alias template */
      SwigType prefix = SwigType_templateprefix(type);
      Node tn = Swig_symbol_clookup_check(prefix, tscope, any_declaration);
      kind = tn != null ? declaration_argument_kind(tn) : ETemplateKind.TemplateKindUnknown;
      if (kind == ETemplateKind.TemplateKindTemplate)
        kind = ETemplateKind.TemplateKindType;
      Delete(prefix);
    }
    else if (SwigType_istypedef(type))
    {
      kind = ETemplateKind.TemplateKindType;
    }
    return kind;
  }

  /* -----------------------------------------------------------------------------
   * template_argument_kind_accepted()
   *
   * Whether template parameter 'tp' takes 'p', an explicit template argument of a %template, that is whether 'p' is
   * for a template parameter of the same kind as 'tp' or could be, as for a name that is not declared to SWIG or a
   * parameter of unknown kind.
   * ----------------------------------------------------------------------------- */

  private static bool template_argument_kind_accepted(Parm tp, Parm p, Symtab tscope)
  {
    ETemplateKind kind = template_argument_kind(p, tscope);
    ETemplateKind parameter_kind = template_parameter_kind(tp);
    return kind == ETemplateKind.TemplateKindUnknown || parameter_kind == ETemplateKind.TemplateKindUnknown || kind == parameter_kind;
  }

  /* -----------------------------------------------------------------------------
   * template_arguments_accepted()
   *
   * Whether template parameters 'tparms' take the explicit template arguments 'instantiated_parms' of a %template, as
   * C++ requires of a function template for it to be considered: an argument of the parameter's kind for each parameter
   * up to the last without a default. There must be no more arguments than parameters, other than those a pack takes.
   * ----------------------------------------------------------------------------- */

  private static bool template_arguments_accepted(ParmList tparms, ParmList instantiated_parms, Symtab tscope)
  {
    int unused_pos = 0; // REVIEW: C passes NULL for the int * output. The port passes a local that is not read.
    Parm pack = ParmList_find_variadic_parm(tparms, out unused_pos);
    Parm p = instantiated_parms;
    Parm tp;
    if (pack != null)
    {
      /* The pack takes the arguments left over by the other parameters, which each take one */
      int absorbed = ParmList_len(instantiated_parms) - ParmList_len(tparms) + 1;
      if (absorbed < 0)
        return false;
      for (tp = tparms; tp != null; tp = nextSibling(tp))
      {
        int count = tp == pack ? absorbed : 1;
        for (; count > 0; count--, p = nextSibling(p))
        {
          if (!template_argument_kind_accepted(tp, p, tscope))
            return false;
        }
      }
      return true;
    }
    for (tp = tparms; tp != null; tp = nextSibling(tp))
    {
      if (p != null)
      {
        if (!template_argument_kind_accepted(tp, p, tscope))
          return false;
        p = nextSibling(p);
      }
      else if (Getattr(tp, "value") == null)
      {
        return false;
      }
    }
    return p == null;
  }

  /* -----------------------------------------------------------------------------
   * collect_function_template_matches()
   *
   * Append to 'matches', and mark for instantiation, each function template of 'name' whose template parameters take
   * 'instantiated_parms': with a pack if 'variadic', %ignore'd ones if 'ignored'.  The C symbol table chain from 'firstn'
   * is walked, as the target language one leaves ignored declarations out, where one could hide those still to be wrapped.
   * ----------------------------------------------------------------------------- */

  private static void collect_function_template_matches(Node firstn, String name, ParmList instantiated_parms, Symtab tscope, int variadic, int ignored,
                                                        List matches)
  {
    int unused_pos = 0; // REVIEW: C passes NULL for the int * output. The port passes a local that is not read.
    Node n;
    for (n = firstn; n != null; n = Getattr(n, "csym:nextSibling"))
    {
      ParmList tparmsfound;
      if (!Equal(swigtree_h.nodeType(n), "template"))
        continue;
      if (GetFlag(n, "feature:ignore") != (ignored != 0))
        continue;
      tparmsfound = Getattr(n, "templateparms");
      if ((ParmList_find_variadic_parm(tparmsfound, out unused_pos) != null) != (variadic != 0))
        continue;
      if (!template_arguments_accepted(tparmsfound, instantiated_parms, tscope))
        continue;
      /* A friend declaration and the definition it refers to are the same function template, so the chain
       * holds two nodes for it and only the first is instantiated. */
      if (already_matched(matches, n))
        continue;
      if (template_debug != 0)
      {
        Printf(stdout, "    found: template <%s> '%s' (%s)\n", ParmList_str_defaultargs(tparmsfound), name, ParmList_str_defaultargs(Getattr(n, "parms")));
      }
      SetFlag(n, "instantiate");
      Append(matches, n);
    }
  }

  /* -----------------------------------------------------------------------------
   * Swig_cparse_template_locate()
   *
   * Search for a template that matches name with given parameters and mark it for instantiation.
   * For class templates marks the specialized template should there be one.
   * For function templates marks all the unspecialized templates even if specialized
   * templates exists.
   * ----------------------------------------------------------------------------- */

  public static Node Swig_cparse_template_locate(String name, Parm instantiated_parms, String symname, Symtab tscope)
  {
    Node match = null;
    Node n = template_locate(name, instantiated_parms, symname, tscope); /* this function does what we want for class templates */

    if (n != null)
    {
      String nodeType = swigtree_h.nodeType(n); // REVIEW: C local 'nodeType' hides the function nodeType(). The function is assumed to be in tree_c (tree.c).
      System.Diagnostics.Debug.Assert(Equal(nodeType, "template"));
      String templatetype = Getattr(n, "templatetype");

      if (Equal(templatetype, "concept"))
      {
        Swig_error(
          cparse_file, cparse_line, "%%template not allowed on concept '%s' - concepts cannot be instantiated like class or function templates.\n", name);
        return null;
      }
      else if (Equal(templatetype, "class") || Equal(templatetype, "classforward"))
      {
        Node primary = Getattr(n, "primarytemplate");
        Parm tparmsfound = Getattr(primary != null ? primary : n, "templateparms");
        bool specialized = tparmsfound == null; /* fully specialized (an explicit specialization) */
        bool variadic = ParmList_variadic_parm(tparmsfound) != null;
        match = n;
        if (!specialized)
        {
          if (!variadic && (ParmList_len(instantiated_parms) > ParmList_len(tparmsfound)))
          {
            Swig_error(cparse_file, cparse_line, "Too many template parameters. Maximum of %d.\n", ParmList_len(tparmsfound));
            match = null;
          }
          else if (ParmList_len(instantiated_parms) < ParmList_numrequired(tparmsfound) - (variadic ? 1 : 0))
          { /* Variadic parameter is optional */
            Swig_error(cparse_file,
                       cparse_line,
                       "Not enough template parameters specified. Minimum of %d required.\n",
                       (ParmList_numrequired(tparmsfound) - (variadic ? 1 : 0)));
            match = null;
          }
        }
        if (match != null)
          SetFlag(n, "instantiate");
      }
      else
      {
        Node firstn = null;
        List matches = NewList();
        /* If not a class template we must have a function template.
           The template found is not necessarily the one we want when dealing with templated
           functions. We don't want any specialized function templates as they won't have
           the default parameters. Let's look for the unspecialized template. Also make sure
           the number of template parameters is correct as it is possible to overload a
           function template with different numbers of template parameters. */

        if (template_debug != 0)
        {
          Printf(stdout, "    Not a class template, seeking all appropriate primary function templates\n");
        }

        firstn = Swig_symbol_clookup_local(name, null);
        /* Match every overload, variadic ones only if nothing else matches (the pack can be mid-list, as C++20 [dcl.fct]/19
         * appends invented parameters) and %ignore'd ones last, so that ignoring one overload leaves the others instantiable. */
        {
          int ignored;
          for (ignored = 0; ignored < 2 && Len(matches) == 0; ignored++)
          {
            collect_function_template_matches(firstn, name, instantiated_parms, tscope, 0, ignored, matches);
            if (Len(matches) == 0)
              collect_function_template_matches(firstn, name, instantiated_parms, tscope, 1, ignored, matches);
          }
          if (Len(matches) > 0)
            match = Getitem(matches, 0);
        }

        if (match == null)
        {
          Swig_error(cparse_file, cparse_line, "No matching function template '%s' found.\n", name);
        }
        else if (Len(matches) > 1 && check_constrained_overloads(matches, name, instantiated_parms))
        {
          Iterator mi;
          for (mi = First(matches); mi.item != null; mi = Next(mi))
            Delattr(mi.item, "instantiate");
          match = null;
        }
        Delete(matches);
      }
    }

    return match;
  }

  /* -----------------------------------------------------------------------------
   * merge_parameters()
   *
   * expanded_templateparms are the template parameters passed to %template.
   * This function adds missing parameter name and type attributes from the chosen
   * template (templateparms).
   *
   * Grab the parameter names from templateparms.
   * Non-type template parameters have no type information in expanded_templateparms.
   * Grab them from templateparms.
   *
   * When templateparms contains a variadic pack that is not the last element
   * (C++20 abbreviated function templates with an explicit pack and an 'auto' parm
   * place the invented type template parameter after the pack per [dcl.fct]/19),
   * the pairing absorbs the middle entries of expanded_templateparms with the pack
   * and pairs the trailing entries with the templateparms after the pack.
   *
   * Return 1 if there are variadic template parameters, 0 otherwise.
   * ----------------------------------------------------------------------------- */

  private static bool merge_parameters(ParmList expanded_templateparms, ParmList templateparms)
  {
    int variadic_pos = 0;
    Parm variadic = ParmList_find_variadic_parm(templateparms, out variadic_pos);
    Parm p = expanded_templateparms;
    Parm tp = templateparms;
    if (variadic == null)
    {
      while (p != null && tp != null)
      {
        Setattr(p, "name", Getattr(tp, "name"));
        if (Getattr(p, "type") == null)
          Setattr(p, "type", Getattr(tp, "type"));
        p = nextSibling(p);
        tp = nextSibling(tp);
      }
      return false;
    }
    {
      int i = 0;
      int tp_len = ParmList_len(templateparms);
      int p_len = ParmList_len(expanded_templateparms);
      int absorbed = p_len - tp_len + 1;          /* variadic absorbs this many user args */
      int absorbed_end = variadic_pos + absorbed; /* exclusive */
      /* Leading non-variadics pair one to one. */
      while (p != null && i < variadic_pos)
      {
        Setattr(p, "name", Getattr(tp, "name"));
        if (Getattr(p, "type") == null)
          Setattr(p, "type", Getattr(tp, "type"));
        p = nextSibling(p);
        tp = nextSibling(tp);
        ++i;
      }
      /* Pack absorbs entries [variadic_pos, variadic_pos + absorbed). */
      while (p != null && i < absorbed_end)
      {
        Setattr(p, "name", Getattr(variadic, "name"));
        if (Getattr(p, "type") == null)
          Setattr(p, "type", Getattr(variadic, "type"));
        p = nextSibling(p);
        ++i;
      }
      /* Trailing non-variadics (e.g. invented auto parms) pair one to one with
       * the templateparms entries after the pack. */
      tp = nextSibling(variadic);
      while (p != null && tp != null)
      {
        Setattr(p, "name", Getattr(tp, "name"));
        if (Getattr(p, "type") == null)
          Setattr(p, "type", Getattr(tp, "type"));
        p = nextSibling(p);
        tp = nextSibling(tp);
      }
    }
    return true;
  }

  /* -----------------------------------------------------------------------------
   * use_mark_defaults()
   *
   * Mark and use all the template parameters that are expanded from a default value
   * ----------------------------------------------------------------------------- */

  private static void use_mark_defaults(ParmList defaults)
  {
    Parm tp = defaults;
    while (tp != null)
    {
      Setattr(tp, "default", "1");
      Setattr(tp, "type", Getattr(tp, "value"));
      tp = nextSibling(tp);
    }
  }

  /* -----------------------------------------------------------------------------
   * use_mark_specialized_defaults()
   *
   * Modify extra defaulted parameters ready for adding to specialized template parameters list
   * ----------------------------------------------------------------------------- */

  private static void use_mark_specialized_defaults(ParmList defaults)
  {
    Parm tp = defaults;
    while (tp != null)
    {
      Setattr(tp, "default", "1");
      Setattr(tp, "type", Getattr(tp, "value"));
      Delattr(tp, "name");
      tp = nextSibling(tp);
    }
  }

  /* -----------------------------------------------------------------------------
   * expand_defaults()
   *
   * Replace parameter types in default argument values, example:
   * input:  int K,int T,class C=Less<(K)>
   * output: int K,int T,class C=Less<(int)>
   * ----------------------------------------------------------------------------- */

  private static void expand_defaults(ParmList expanded_templateparms)
  {
    Parm tp;
    for (tp = expanded_templateparms; tp != null; tp = nextSibling(tp))
    {
      /* Only a default value is in the template's scope, an explicit template argument cannot refer to the parameters */
      if (Getattr(tp, "default") != null)
      {
        Parm p;
        int position = 0;
        String tv = Getattr(tp, "value");
        if (tv == null)
          tv = Getattr(tp, "type");
        /* The names are replaced by position first, so that a name in a value is not replaced too.  For example:
             template<class T, class U, class V = T> struct X;
             %template(XU) X<U, int>;
           The default 'T' becomes 'U', which is not then replaced by 'int'. */
        ParmList_replace_names_positional(tv, expanded_templateparms, tp);
        for (p = expanded_templateparms; p != tp; p = nextSibling(p))
        {
          ++position;
          if (Getattr(p, "name") != null)
          {
            String dollar = NewStringf("$%d", position);
            String value = Getattr(p, "value");
            if (value == null)
              value = Getattr(p, "type");
            Replace(tv, dollar, value, DOH_REPLACE_NUMBER_END);
            Delete(dollar);
          }
        }
      }
    }
  }

  /* -----------------------------------------------------------------------------
   * Swig_cparse_template_parms_expand()
   *
   * instantiated_parms: template parameters passed to %template
   * primary: primary template node
   *
   * Expand the instantiated_parms and return a parameter list with default
   * arguments filled in where necessary.
   * ----------------------------------------------------------------------------- */

  public static ParmList Swig_cparse_template_parms_expand(ParmList instantiated_parms, Node primary, Node templ)
  {
    ParmList expanded_templateparms = CopyParmList(instantiated_parms);
    String templatetype = Getattr(primary, "templatetype");
    /* A class template's parameters are those of the primary template, a function template's those of the overload */
    bool classtemplate = Equal(templatetype, "class") || Equal(templatetype, "classforward");
    ParmList templateparms = Getattr(classtemplate ? primary : templ, "templateparms");
    bool variadic = merge_parameters(expanded_templateparms, templateparms);

    /* Add default arguments from the template */
    if (!variadic)
    {
      ParmList defaults_start = ParmList_nth_parm(templateparms, (uint)ParmList_len(instantiated_parms));
      if (defaults_start != null)
      {
        ParmList defaults = CopyParmList(defaults_start);
        use_mark_defaults(defaults);
        expanded_templateparms = ParmList_join(expanded_templateparms, defaults);
        expand_defaults(expanded_templateparms);
      }
    }

    return expanded_templateparms;
  }

  /* -----------------------------------------------------------------------------
   * Swig_cparse_template_partialargs_expand()
   *
   * partially_specialized_parms: partially specialized template parameters
   * primary: primary template node
   * templateparms: primary template parameters (providing the defaults)
   *
   * Expand the partially_specialized_parms and return a parameter list with default
   * arguments filled in where necessary.
   * ----------------------------------------------------------------------------- */

  public static ParmList Swig_cparse_template_partialargs_expand(ParmList partially_specialized_parms, Node primary, ParmList templateparms)
  {
    ParmList expanded_templateparms = CopyParmList(partially_specialized_parms);
    String templatetype = Getattr(primary, "templatetype");

    if (Equal(templatetype, "class") || Equal(templatetype, "classforward"))
    {
      /* Class template */
      bool variadic = ParmList_variadic_parm(templateparms) != null;
      /* Add default arguments from primary template */
      if (!variadic)
      {
        ParmList defaults_start = ParmList_nth_parm(templateparms, (uint)ParmList_len(partially_specialized_parms));
        if (defaults_start != null)
        {
          ParmList defaults = CopyParmList(defaults_start);
          use_mark_specialized_defaults(defaults);
          expanded_templateparms = ParmList_join(expanded_templateparms, defaults);
          expand_defaults(expanded_templateparms);
        }
      }
    }
    else
    {
      /* Function template */
      /* TODO: Default template parameters support was only added in C++11 */
    }

    return expanded_templateparms;
  }
}
