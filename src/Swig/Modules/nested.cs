global using static Swig.nested_cxx;

namespace Swig;

/* -----------------------------------------------------------------------------
 * This file is part of SWIG, which is licensed as a whole under version 3
 * (or any later version) of the GNU General Public License. Some additional
 * terms also apply to certain portions of SWIG. The full details of the SWIG
 * license and copyrights can be found in the LICENSE and COPYRIGHT files
 * included with the SWIG source code as distributed by the SWIG developers
 * and at https://www.swig.org/legal.html.
 *
 * nested.cxx
 *
 * Nested structs support
 * ----------------------------------------------------------------------------- */

public static partial class nested_cxx {

  // Nested classes processing section
  private static Hash classhash = null;

  private static String make_name(Node n, String name, SwigType decl) {
    bool destructor = name != null && (At(Char(name), 0) == '~');
    if (Getattr(n, "class_rename") is String yyrename) {
      String s = NewString(yyrename);
      Delattr(n, "class_rename");
      if (destructor && (At(Char(s), 0) != '~')) {
        Insert(s, 0, "~");
      }
      return s;
    }

    if (name == null)
      return null;
    return Swig_name_make(n, null, name, decl, null);
  }

  // C version of add_symbols()
  private static void add_symbols_c(Node n) {
    String decl;
    String wrn = null;
    String symname = null;
    bool iscdecl = Cmp(nodeType(n), "cdecl") == 0;
    Setattr(n, "ismember", "1");
    Setattr(n, "access", "public");
    if (Getattr(n, "sym:name") != null)
      return;
    decl = Getattr(n, "decl");
    if (!SwigType_isfunction(decl)) {
      String name = Getattr(n, "name");
      String makename = Getattr(n, "parser:makename");
      if (iscdecl) {
        String storage = Getattr(n, "storage");
        if (Cmp(storage, "typedef") == 0) {
          Setattr(n, "kind", "typedef");
        } else {
          SwigType type = Getattr(n, "type");
          String value = Getattr(n, "value");
          Setattr(n, "kind", "variable");
          if (value != null && Len(value) != 0) {
            Setattr(n, "hasvalue", "1");
          }
          if (type == null) {
            Printf(stderr, "notype name %s\n", name);
          }
        }
      }
      Swig_features_get(Swig_cparse_features(), null, name, null, n);
      if (makename != null) {
        symname = make_name(n, makename, null);
        Delattr(n, "parser:makename"); /* temporary information, don't leave it hanging around */
      } else {
        makename = name;
        symname = make_name(n, makename, null);
      }

      if (symname == null) {
        symname = Copy(Getattr(n, "unnamed"));
      }
      if (symname != null) {
        wrn = Swig_name_warning(n, null, symname, null);
      }
    } else {
      String name = Getattr(n, "name");
      SwigType fdecl = Copy(decl);
      SwigType fun = SwigType_pop_function(fdecl);
      if (iscdecl) {
        Setattr(n, "kind", "function");
      }

      Swig_features_get(Swig_cparse_features(), null, name, fun, n);

      symname = make_name(n, name, fun);
      wrn = Swig_name_warning(n, null, symname, fun);

      Delete(fdecl);
      Delete(fun);
    }
    if (symname == null)
      return;
    if (GetFlag(n, "feature:ignore")) {
      /* Only add to C symbol table and continue */
      Swig_symbol_add(null, n);
    } else if (strncmp(Char(symname), "$ignore", 7) == 0) {
      string c = Char(symname).Substring(7);
      SetFlag(n, "feature:ignore");
      if (c.Length != 0) {
        SWIG_WARN_NODE_BEGIN(n);
        Swig_warning(0, Getfile(n), Getline(n), "%s\n", c.Substring(1));
        SWIG_WARN_NODE_END(n);
      }
      Swig_symbol_add(null, n);
    } else {
      Node c;
      if ((wrn != null) && (Len(wrn) != 0)) {
        String metaname = symname;
        if (Getmeta(metaname, "already_warned") == null) {
          SWIG_WARN_NODE_BEGIN(n);
          Swig_warning(0, Getfile(n), Getline(n), "%s\n", wrn);
          SWIG_WARN_NODE_END(n);
          Setmeta(metaname, "already_warned", "1");
        }
      }
      c = Swig_symbol_add(symname, n);

      if (c != n) {
        /* symbol conflict attempting to add in the new symbol */
        if (Getattr(n, "sym:weak") != null) {
          Setattr(n, "sym:name", symname);
        } else {
          int inclass = 1;
          Swig_symbol_conflict_warn(n, c, symname, inclass);
        }
      }
    }
    Delete(symname);
  }

  /* Strips C-style and C++-style comments from string in-place. */
  private static void strip_comments(char[] @string) {
    int state = 0;
    /*
     * 0 - not in comment
     * 1 - in c-style comment
     * 2 - in c++-style comment
     * 3 - in string
     * 4 - after reading / not in comments
     * 5 - after reading * in c-style comments
     * 6 - after reading \ in strings
     */
    for (int c = 0; c < @string.Length && @string[c] != '\0'; c++) {
      switch (state) {
      case 0:
        if (@string[c] == '\"')
          state = 3;
        else if (@string[c] == '/')
          state = 4;
        break;
      case 1:
        if (@string[c] == '*')
          state = 5;
        @string[c] = ' ';
        break;
      case 2:
        if (@string[c] == '\n')
          state = 0;
        else
          @string[c] = ' ';
        break;
      case 3:
        if (@string[c] == '\"')
          state = 0;
        else if (@string[c] == '\\')
          state = 6;
        break;
      case 4:
        if (@string[c] == '/') {
          @string[c - 1] = ' ';
          @string[c] = ' ';
          state = 2;
        } else if (@string[c] == '*') {
          @string[c - 1] = ' ';
          @string[c] = ' ';
          state = 1;
        } else
          state = 0;
        break;
      case 5:
        if (@string[c] == '/')
          state = 0;
        else
          state = 1;
        @string[c] = ' ';
        break;
      case 6:
        state = 3;
        break;
      }
    }
  }

  // Create a %insert with a typedef to make a new name visible to C
  private static Node create_insert(Node n, bool noTypedef = false) {
    // format a typedef
    String ccode = Getattr(n, "code");
    Push(ccode, " ");
    if (noTypedef) {
      Push(ccode, Getattr(n, "name"));
      Push(ccode, " ");
      Push(ccode, Getattr(n, "kind"));
    } else {
      Push(ccode, Getattr(n, "kind"));
      Push(ccode, "typedef ");
      Append(ccode, " ");
      Append(ccode, Getattr(n, "tdname"));
    }
    Append(ccode, ";");

    /* C edits the buffer of ccode in place. Edit a char array and write it back. */
    char[] cc = Char(ccode).ToCharArray();

    /* Strip comments - further code may break in presence of comments. */
    strip_comments(cc);

    /* Make all SWIG created typedef structs/unions/classes unnamed else
       redefinition errors occur - nasty hack alert. */
    if (!noTypedef) {
      string[] types_array = { "struct", "union", "class" };
      for (int i = 0; i < 3; i++) {
        int code_ptr = 0;
        while (code_ptr >= 0) {
          /* Replace struct name (as in 'struct name {...}' ) with whitespace
             name will be between struct and opening brace */

          code_ptr = new string(cc).IndexOf(types_array[i], code_ptr, StringComparison.Ordinal);
          if (code_ptr >= 0) {
            int open_bracket_pos;
            code_ptr += types_array[i].Length;
            open_bracket_pos = Array.IndexOf(cc, '{', code_ptr);
            if (open_bracket_pos >= 0) {
              /* Make sure we don't have something like struct A a; */
              int semi_colon_pos = Array.IndexOf(cc, ';', code_ptr);
              if (!(semi_colon_pos >= 0 && semi_colon_pos < open_bracket_pos))
                while (code_ptr < open_bracket_pos)
                  cc[code_ptr++] = ' ';
            }
          }
        }
      }
    }
    {
      /* Remove SWIG directive %constant which may be left in the SWIG created typedefs */
      int code_ptr = 0;
      while (code_ptr >= 0) {
        code_ptr = new string(cc).IndexOf("%constant", code_ptr, StringComparison.Ordinal);
        if (code_ptr >= 0) {
          // As in C, without a ';' after %constant this loops forever.
          int directive_end_pos = Array.IndexOf(cc, ';', code_ptr);
          if (directive_end_pos >= 0) {
            while (code_ptr <= directive_end_pos)
              cc[code_ptr++] = ' ';
          }
        }
      }
    }
    Clear(ccode);
    Append(ccode, new string(cc));

    Node newnode = NewHash();
    set_nodeType(newnode, "insert");
    Setfile(newnode, Getfile(n));
    Setline(newnode, Getline(n));
    String code = NewStringEmpty();
    Wrapper_pretty_print(ccode, code);
    Setattr(newnode, "code", code);
    Delete(code);
    Delattr(n, "code");
    return newnode;
  }

  private static void insertNodeAfter(Node n, Node c) {
    Node g = parentNode(n);
    set_parentNode(c, g);
    Node ns = nextSibling(n);
    if (Getattr(c, "nested:outer") is Node outer) {
      while (ns != null && outer == Getattr(ns, "nested:outer")) {
        n = ns;
        ns = nextSibling(n);
      }
    }
    if (ns == null) {
      set_lastChild(g, c);
    } else {
      set_nextSibling(c, ns);
      set_previousSibling(ns, c);
    }
    set_nextSibling(n, c);
    set_previousSibling(c, n);
  }

  public static void Swig_nested_name_unnamed_c_structs(Node n) {
    if (n == null)
      return;
    if (classhash == null)
      classhash = Getattr(n, "classes");
    Node c = firstChild(n);
    while (c != null) {
      Node next = nextSibling(c);
      if (Getattr(c, "nested:unnamed") is String declName) {
        if (Getattr(c, "nested:outer") is Node outer) {
          // generate a name
          String name = NewStringf("%s_%s", Getattr(outer, "name"), declName);
          Delattr(c, "nested:unnamed");
          // set the name to the class and symbol table
          Setattr(c, "tdname", name);
          Setattr(c, "name", name);
          Swig_symbol_setscope(Getattr(c, "symtab"));
          Swig_symbol_setscopename(name);
          // now that we have a name - gather base symbols
          if (Getattr(c, "baselist") is List publicBases) {
            List bases = Swig_make_inherit_list(name, publicBases, null);
            Swig_inherit_base_symbols(bases);
            Delete(bases);
          }
          Setattr(classhash, name, c);

          // Merge the extension into the symbol table
          if (Getattr(Swig_extend_hash(), name) is Node am) {
            Swig_extend_merge(c, am);
            Swig_extend_append_previous(c, am);
            Delattr(Swig_extend_hash(), name);
          }
          Swig_symbol_popscope();

          // process declarations following this type (assign correct new type)
          SwigType ty = Copy(name);
          Node decl = nextSibling(c);
          List declList = NewList();
          while (decl != null && Getattr(decl, "nested:unnamedtype") == c) {
            Setattr(decl, "type", ty);
            Append(declList, decl);
            Delattr(decl, "nested:unnamedtype");
            SetFlag(decl, "feature:immutable");
            add_symbols_c(decl);
            decl = nextSibling(decl);
          }
          Delete(ty);
          Swig_symbol_setscope(Swig_symbol_global_scope());
          add_symbols_c(c);

          Node ins = create_insert(c);
          insertNodeAfter(c, ins);
          removeNode(c);
          insertNodeAfter(n, c);
          Delete(ins);
          Delattr(c, "nested:outer");
        } else {
          // global unnamed struct - ignore it and its instances
          SetFlag(c, "feature:ignore");
          while (next != null && Getattr(next, "nested:unnamedtype") == c) {
            SetFlag(next, "feature:ignore");
            next = nextSibling(next);
          }
          c = next;
          continue;
        }
      } else if (cparse_cplusplusout != 0) {
        if (Getattr(c, "nested:outer") != null) {
          Node ins = create_insert(c, true);
          insertNodeAfter(c, ins);
          Delete(ins);
          Delattr(c, "nested:outer");
        }
      }
      // process children
      Swig_nested_name_unnamed_c_structs(c);
      c = next;
    }
  }

  private static void remove_outer_class_reference(Node n) {
    for (Node c = firstChild(n); c != null; c = nextSibling(c)) {
      if (GetFlag(c, "feature:flatnested") || Language.instance().nestedClassesSupport() == Language.NestedClassSupport.NCS_None) {
        Delattr(c, "nested:outer");
        remove_outer_class_reference(c);
      }
    }
  }

  public static void Swig_nested_process_classes(Node n) {
    if (n == null)
      return;
    Node c = firstChild(n);
    while (c != null) {
      Node next = nextSibling(c);
      if (Getattr(c, "templatetype") == null) {
        if (GetFlag(c, "nested") && (GetFlag(c, "feature:flatnested") || Language.instance().nestedClassesSupport() == Language.NestedClassSupport.NCS_None)) {
          removeNode(c);
          if (!checkAttribute(c, "access", "public"))
            SetFlag(c, "feature:ignore");
          else if (Strcmp(nodeType(n), "extend") == 0 && Strcmp(nodeType(parentNode(n)), "class") == 0)
            insertNodeAfter(parentNode(n), c);
          else
            insertNodeAfter(n, c);
        }
        Swig_nested_process_classes(c);
      }
      c = next;
    }
    remove_outer_class_reference(n);
  }
}
