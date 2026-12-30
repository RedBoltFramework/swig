global using static Swig.lang_cxx;

namespace Swig;

public abstract partial class Dispatcher {
  public enum AccessMode { PUBLIC, PRIVATE, PROTECTED }

  public abstract int top(Node n);
  protected AccessMode cplus_mode;
}

public partial class Language : Dispatcher {
  // NCS_Unknown: the target language does not have the support yet. See swigmod.h.
  public enum NestedClassSupport { NCS_None, NCS_Full, NCS_Unknown }

  public Language() {
    none_comparison = NewString("$arg != 0");
    director_ctor_code = NewString("");
    director_prot_ctor_code = null;
    director_multiple_inheritance = 1;
    doxygenTranslator = null;
    symtabs = NewHash();
    overloading = 0;
    multiinput = 0;
    cplus_runtime = 0;
    symbolAddScope(""); // create top level/global symbol table scope
    argc_template_string = NewString("argc");
    argv_template_string = NewString("argv[%d]");

    /* Default director constructor code, passed to Swig_ConstructorToFunction */
    Printv(director_ctor_code, "if ($comparison) { /* subclassed */\n", "  $director_new\n", "} else {\n", "  $nondirector_new\n", "}\n", NIL);

    System.Diagnostics.Trace.Assert(this_ == null);
    this_ = this;
  }
  public virtual void main(int argc, string[] argv) {
  }
  public bool addSymbol(String s, Node n) => addSymbol(s, n, "");
  public bool addInterfaceSymbol(String interface_name, Node n) => addInterfaceSymbol(interface_name, n, "");
  public Node symbolLookup(String s) => symbolLookup(s, "");
  public virtual Hash symbolAddScope(Doh scope) {
    Hash symbols = symbolScopeLookup(scope);
    if (symbols == null) {
      // The top level scope must exist before the pseudo symbol goes into it.
      symbols = NewHash();
      Setattr(symtabs, scope, symbols);

      // Add the new scope as a symbol in the top level scope.
      Hash topscope_symbols = Getattr(symtabs, "");
      Node symbol = Getattr(topscope_symbols, scope);

      Hash pseudo_symbol = null;
      if (symbol != null) {
        pseudo_symbol = symbol;
      } else {
        pseudo_symbol = NewHash();
        Setattr(pseudo_symbol, "sym:scope", "1");
      }
      Setattr(topscope_symbols, scope, pseudo_symbol);
    }
    return symbols;
  }
  public virtual Hash symbolScopeLookup(Doh scope) {
    return Getattr(symtabs, scope != null ? scope : new DohString(""));
  }
  public void directorLanguage(int val = 1) {
    lang_cxx.director_language = val;
  }
  protected void allow_overloading(int val = 1) {
    overloading = val;
  }
  public virtual NestedClassSupport nestedClassesSupport() {
    return NestedClassSupport.NCS_Unknown;
  }
  public virtual bool kwargsSupport() {
    return false;
  }
  protected String none_comparison;
  protected String director_ctor_code;
  protected String director_prot_ctor_code;
  protected int director_multiple_inheritance;
  protected DoxygenTranslator doxygenTranslator;
  private Hash symtabs;
  private int overloading;
  private int multiinput;
  private int cplus_runtime;
  private static Language this_;
}

public static partial class lang_cxx {
  public static int Abstract;
  public static int ImportMode;
  public static int IsVirtual;
  public static int line_number;
  public static String input_file;
  public static int SmartPointer;

  public static void Wrapper_director_mode_set(int flag) {
    director_mode = flag;
  }
  public static void Wrapper_director_protected_mode_set(int flag) {
    director_protected_mode = flag;
  }
}

public abstract partial class Dispatcher {
  /* ----------------------------------------------------------------------
   * Dispatcher::emit_one()
   *
   * Dispatch a single node
   * ---------------------------------------------------------------------- */

  public virtual int emit_one(Node n) {
    int ret = SWIG_OK;

    string tag = Char(nodeType(n));
    if (tag == null) {
      /* Printf(stderr,"SWIG: Fatal internal error. Malformed parse tree
         node!\n"); */
      return SWIG_OK;
    }

    /* Do not proceed if marked with an error */

    if (Getattr(n, "error") != null)
      return SWIG_OK;

    /* Look for warnings */
    String wrn = Getattr(n, "feature:warnfilter");
    if (wrn != null)
      Swig_warnfilter(wrn, 1);

    /* ============================================================
     * C/C++ parsing
     * ============================================================ */

    if (strcmp(tag, "extern") == 0) {
      ret = externDeclaration(n);
    } else if (strcmp(tag, "cdecl") == 0) {
      ret = cDeclaration(n);
    } else if (strcmp(tag, "enum") == 0) {
      ret = enumDeclaration(n);
    } else if (strcmp(tag, "enumitem") == 0) {
      ret = enumvalueDeclaration(n);
    } else if (strcmp(tag, "enumforward") == 0) {
      ret = enumforwardDeclaration(n);
    } else if (strcmp(tag, "class") == 0) {
      ret = classDeclaration(n);
    } else if (strcmp(tag, "classforward") == 0) {
      ret = classforwardDeclaration(n);
    } else if (strcmp(tag, "constructor") == 0) {
      ret = constructorDeclaration(n);
    } else if (strcmp(tag, "destructor") == 0) {
      ret = destructorDeclaration(n);
    } else if (strcmp(tag, "access") == 0) {
      ret = accessDeclaration(n);
    } else if (strcmp(tag, "using") == 0) {
      ret = usingDeclaration(n);
    } else if (strcmp(tag, "namespace") == 0) {
      ret = namespaceDeclaration(n);
    } else if (strcmp(tag, "template") == 0) {
      ret = templateDeclaration(n);
    } else if (strcmp(tag, "lambda") == 0) {
      ret = lambdaDeclaration(n);
    }

    /* ===============================================================
     *  SWIG directives
     * =============================================================== */

    else if (strcmp(tag, "top") == 0) {
      ret = top(n);
    } else if (strcmp(tag, "extend") == 0) {
      ret = extendDirective(n);
    } else if (strcmp(tag, "apply") == 0) {
      ret = applyDirective(n);
    } else if (strcmp(tag, "clear") == 0) {
      ret = clearDirective(n);
    } else if (strcmp(tag, "constant") == 0) {
      ret = constantDirective(n);
    } else if (strcmp(tag, "fragment") == 0) {
      ret = fragmentDirective(n);
    } else if (strcmp(tag, "import") == 0) {
      ret = importDirective(n);
    } else if (strcmp(tag, "include") == 0) {
      ret = includeDirective(n);
    } else if (strcmp(tag, "insert") == 0) {
      ret = insertDirective(n);
    } else if (strcmp(tag, "module") == 0) {
      ret = moduleDirective(n);
    } else if (strcmp(tag, "native") == 0) {
      ret = nativeDirective(n);
    } else if (strcmp(tag, "pragma") == 0) {
      ret = pragmaDirective(n);
    } else if (strcmp(tag, "typemap") == 0) {
      ret = typemapDirective(n);
    } else if (strcmp(tag, "typemapcopy") == 0) {
      ret = typemapcopyDirective(n);
    } else if (strcmp(tag, "typemapitem") == 0) {
      ret = typemapitemDirective(n);
    } else if (strcmp(tag, "types") == 0) {
      ret = typesDirective(n);
    } else {
      Swig_error(input_file, line_number, "Unrecognized parse tree node type '%s'\n", tag);
      ret = SWIG_ERROR;
    }
    if (wrn != null)
      Swig_warnfilter(wrn, 0);
    return ret;
  }

  /* ----------------------------------------------------------------------
   * Dispatcher::emit_children()
   *
   * Emit all children that match the given type. type = 0 means all types.
   * ---------------------------------------------------------------------- */

  public virtual int emit_children(Node n) {
    Node c;
    string eo = Char(Getattr(n, "feature:emitonlychildren"));
    for (c = firstChild(n); c != null; c = nextSibling(c)) {
      if (eo != null) {
        string tag = Char(nodeType(c));
        if (strcmp(tag, "cdecl") == 0) {
          if (checkAttribute(c, "storage", "typedef"))
            tag = "typedef";
        }
        // strstr returns an index here, -1 where C returns NULL.
        if (strstr(eo, tag) < 0) {
          continue;
        }
      }
      emit_one(c);
    }
    return SWIG_OK;
  }

  /* Stubs for dispatcher class.  We don't do anything by default---up to derived class
     to fill in traversal code */

  public virtual int defaultHandler(Node n) {
    return SWIG_OK;
  }

  public virtual int extendDirective(Node n) {
    return defaultHandler(n);
  }

  public virtual int applyDirective(Node n) {
    return defaultHandler(n);
  }

  public virtual int clearDirective(Node n) {
    return defaultHandler(n);
  }

  public virtual int constantDirective(Node n) {
    return defaultHandler(n);
  }

  public virtual int fragmentDirective(Node n) {
    return defaultHandler(n);
  }

  public virtual int importDirective(Node n) {
    return defaultHandler(n);
  }

  public virtual int includeDirective(Node n) {
    return defaultHandler(n);
  }

  public virtual int insertDirective(Node n) {
    return defaultHandler(n);
  }

  public virtual int moduleDirective(Node n) {
    return defaultHandler(n);
  }

  public virtual int nativeDirective(Node n) {
    return defaultHandler(n);
  }

  public virtual int pragmaDirective(Node n) {
    return defaultHandler(n);
  }

  public virtual int typemapDirective(Node n) {
    return defaultHandler(n);
  }

  public virtual int typemapitemDirective(Node n) {
    return defaultHandler(n);
  }

  public virtual int typemapcopyDirective(Node n) {
    return defaultHandler(n);
  }

  public virtual int typesDirective(Node n) {
    return defaultHandler(n);
  }

  public virtual int cDeclaration(Node n) {
    return defaultHandler(n);
  }

  public virtual int externDeclaration(Node n) {
    return defaultHandler(n);
  }

  public virtual int enumDeclaration(Node n) {
    return defaultHandler(n);
  }

  public virtual int enumvalueDeclaration(Node n) {
    return defaultHandler(n);
  }

  public virtual int enumforwardDeclaration(Node n) {
    return defaultHandler(n);
  }

  public virtual int classDeclaration(Node n) {
    return defaultHandler(n);
  }

  public virtual int templateDeclaration(Node n) {
    return defaultHandler(n);
  }

  public virtual int lambdaDeclaration(Node n) {
    return defaultHandler(n);
  }

  public virtual int classforwardDeclaration(Node n) {
    return defaultHandler(n);
  }

  public virtual int constructorDeclaration(Node n) {
    return defaultHandler(n);
  }

  public virtual int destructorDeclaration(Node n) {
    return defaultHandler(n);
  }

  public virtual int accessDeclaration(Node n) {
    return defaultHandler(n);
  }

  public virtual int usingDeclaration(Node n) {
    return defaultHandler(n);
  }

  public virtual int namespaceDeclaration(Node n) {
    return defaultHandler(n);
  }

  protected AccessMode accessModeFromString(String access) {
    AccessMode mode = AccessMode.PUBLIC;
    if (Cmp(access, "public") == 0) {
      mode = AccessMode.PUBLIC;
    } else if (Cmp(access, "private") == 0) {
      mode = AccessMode.PRIVATE;
    } else if (Cmp(access, "protected") == 0) {
      mode = AccessMode.PROTECTED;
    } else {
      System.Diagnostics.Trace.Assert(false);
    }
    return mode;
  }
}

public partial class Language : Dispatcher {

  // ~Language() has no port. See PORTING.md, Not ported.

  /* -----------------------------------------------------------------------------
   * directorClassName()
   * ----------------------------------------------------------------------------- */

  public String directorClassName(Node n) {
    String dirclassname;
    String nspace = NewString(Getattr(n, "sym:nspace"));
    string attrib = "director:classname";
    String classname = getClassPrefix();

    Replace(nspace, NSPACE_SEPARATOR, "_", DOH_REPLACE_ANY);
    if (Len(nspace) > 0)
      dirclassname = NewStringf("SwigDirector_%s_%s", nspace, classname);
    else
      dirclassname = NewStringf("SwigDirector_%s", classname);
    Setattr(n, attrib, dirclassname);

    Delete(nspace);
    return dirclassname;
  }

  /* ----------------------------------------------------------------------
     emit_one()
     ---------------------------------------------------------------------- */

  public override int emit_one(Node n) {
    int ret;
    int oldext;
    if (n == null)
      return SWIG_OK;

    if (GetFlag(n, "feature:ignore") && Getattr(n, "feature:onlychildren") == null)
      return SWIG_OK;

    oldext = Extend;
    if (Getattr(n, "feature:extend") != null)
      Extend = 1;

    line_number = Getline(n);
    input_file = Getfile(n);

    /*
       symtab = Getattr(n,"symtab");
       if (symtab) {
       symtab = Swig_symbol_setscope(symtab);
       }
     */
    if (Shard.Enter(n, out bool unit)) {
      ret = base.emit_one(n);
      if (unit)
        Shard.Leave();
    } else {
      SkipClass(n);
      line_number = Shard.SKIPPED;
      ret = SWIG_OK;
    }
    /*
       if (symtab) {
       Swig_symbol_setscope(symtab);
       }
     */
    Extend = oldext;
    return ret;
  }

  // For a class that a different process emits. A derived class reads these attributes, see classDeclaration.
  private void SkipClass(Node n) {
    String name = Getattr(n, "name");
    if (Strcmp(nodeType(n), "class") != 0 || name == null || !validIdentifier(Getattr(n, "sym:name")))
      return;
    if (CPlusPlus != 0) {
      Setattr(n, "classtypeobj", Copy(name));
      Setattr(n, "classtype", SwigType_namestr(name));
    }
    SkipMembers(n);
  }

  // The typemap directives have an effect on the code after the class.
  private void SkipMembers(Node n) {
    for (Node c = firstChild(n); c != null; c = nextSibling(c)) {
      string type = Char(nodeType(c));
      if (Shard.IsTypemapDirective(type))
        emit_one(c);
      else if (type == "extend" && !GetFlag(c, "feature:ignore"))
        SkipMembers(c);
    }
  }

  /* -----------------------------------------------------------------------------
   * Language::use_naturalvar_mode()
   *
   * Determine whether to use const ref typemaps instead of pointer typemaps
   * for variable access.
   * ----------------------------------------------------------------------------- */
  protected int use_naturalvar_mode(Node n) {
    if (Getattr(n, "unnamed") != null)
      return 0;

    // The naturalvar feature can be attached to either the variable name or the variable's type
    // naturalvar on the variable name is more specific and overrides naturalvar on the variable's type
    String naturalvar = Getattr(n, "feature:naturalvar");
    bool explicitly_off = naturalvar != null && Strcmp(naturalvar, "0") == 0;
    int nvar = GetFlag(n, "feature:naturalvar") ? 1 : 0;

    if (!explicitly_off && nvar == 0) {
      /* look for feature in the class */
      SwigType ty = Getattr(n, "type");
      SwigType fullty = SwigType_typedef_resolve_all(ty);
      if (SwigType_isclass(fullty)) {
        SwigType tys = SwigType_strip_qualifiers(fullty);
        if (CPlusPlus == 0) {
          Replaceall(tys, "struct ", "");
          Replaceall(tys, "union ", "");
          Replaceall(tys, "class ", "");
        }
        Node typenode = Swig_symbol_clookup(tys, null);
        if (typenode != null) {
          naturalvar = Getattr(typenode, "feature:naturalvar");
          explicitly_off = naturalvar != null && Strcmp(naturalvar, "0") == 0;
          nvar = (nvar != 0 || GetFlag(typenode, "feature:naturalvar")) ? 1 : 0;
        }
        Delete(tys);
      }
      Delete(fullty);
    }
    nvar = (nvar != 0 || naturalvar_mode != 0) ? 1 : 0;
    return explicitly_off ? 0 : nvar != 0 ? CWRAP_NATURAL_VAR : 0;
  }

  /* ----------------------------------------------------------------------
   * Language::top()   - Top of parsing tree
   * ---------------------------------------------------------------------- */

  public override int top(Node n) {
    Node mod = Getattr(n, "module");
    if (mod != null) {
      Node options = Getattr(mod, "options");
      if (options != null) {
        if (Getattr(options, "naturalvar") != null) {
          naturalvar_mode = 1;
        }
      }
    }
    classhash = Getattr(n, "classes");
    return emit_children(n);
  }

  /* ----------------------------------------------------------------------
   * Language::extendDirective()
   * ---------------------------------------------------------------------- */

  public override int extendDirective(Node n) {
    using var oldam = new SaveValue<int>(ref Extend, CWRAP_EXTEND);
    using var oldmode = new SaveValue<AccessMode>(ref cplus_mode, AccessMode.PUBLIC);
    emit_children(n);
    return SWIG_OK;
  }

  /* ----------------------------------------------------------------------
   * Language::applyDirective()
   * ---------------------------------------------------------------------- */

  public override int applyDirective(Node n) {

    Parm pattern = Getattr(n, "pattern");
    Node c = firstChild(n);
    while (c != null) {
      Parm apattern = Getattr(c, "pattern");
      if (ParmList_len(pattern) != ParmList_len(apattern)) {
        Swig_error(input_file, line_number, "Can't apply (%s) to (%s).  Number of arguments don't match.\n", ParmList_str(pattern), ParmList_str(apattern));
      } else {
        if (!Swig_typemap_apply(pattern, apattern)) {
          Swig_warning(WARN_TYPEMAP_APPLY_UNDEF, input_file, line_number, "Can't apply (%s). No typemaps are defined.\n", ParmList_str(pattern));
        }
      }
      c = nextSibling(c);
    }
    return SWIG_OK;
  }

  /* ----------------------------------------------------------------------
   * Language::clearDirective()
   * ---------------------------------------------------------------------- */

  public override int clearDirective(Node n) {
    Node p;
    for (p = firstChild(n); p != null; p = nextSibling(p)) {
      ParmList pattern = Getattr(p, "pattern");
      Swig_typemap_clear_apply(pattern);
    }
    return SWIG_OK;
  }

  /* ----------------------------------------------------------------------
   * Language::constantDirective()
   * ---------------------------------------------------------------------- */

  public override int constantDirective(Node n) {

    if (CurrentClass != null && (cplus_mode != AccessMode.PUBLIC))
      return SWIG_NOWRAP;

    if (!GetFlag(n, "feature:allowexcept")) {
      UnsetFlag(n, "feature:except");
    }
    if (Getattr(n, "feature:exceptvar") != null) {
      Setattr(n, "feature:except", Getattr(n, "feature:exceptvar"));
      Setattr(n, "feature:except:canthrow", Getattr(n, "feature:exceptvar:canthrow"));
    }

    if (ImportMode == 0) {
      Swig_require("constantDirective", n, "name", "?value", NIL);
      if (Getattr(n, "value") == null) {
        Setattr(n, "value", Getattr(n, "name"));
      }
      this.constantWrapper(n);
      Swig_restore(n);
      return SWIG_OK;
    }
    return SWIG_NOWRAP;
  }

  /* ----------------------------------------------------------------------
   * Language::fragmentDirective()
   * ---------------------------------------------------------------------- */

  public override int fragmentDirective(Node n) {
    if (!(Getattr(n, "emitonly") != null && ImportMode != 0))
      Swig_fragment_register(n);
    return SWIG_OK;
  }

  /* ----------------------------------------------------------------------
   * Language::importDirective()
   * ---------------------------------------------------------------------- */

  public override int importDirective(Node n) {
    int oldim = ImportMode;
    ImportMode = IMPORT_MODE;
    emit_children(n);
    ImportMode = oldim;
    return SWIG_OK;
  }

  /* ----------------------------------------------------------------------
   * Language::includeDirective()
   * ---------------------------------------------------------------------- */

  public override int includeDirective(Node n) {
    emit_children(n);
    return SWIG_OK;
  }

  /* ----------------------------------------------------------------------
   * Language::insertDirective()
   * ---------------------------------------------------------------------- */

  public override int insertDirective(Node n) {
    /* %insert directive */
    if ((ImportMode == 0) || Getattr(n, "generated") != null) {
      String code = Getattr(n, "code");
      String section = Getattr(n, "section");
      File f = null;
      if (section == null) { /* %{ ... %} */
        f = Swig_filebyname("header");
      } else {
        f = Swig_filebyname(section);
      }
      if (f != null) {
        Printf(f, "%s\n", code);
      } else {
        Swig_error(input_file, line_number, "Unknown target '%s' for %%insert directive.\n", section);
      }
      return SWIG_OK;
    } else {
      return SWIG_NOWRAP;
    }
  }

  /* ----------------------------------------------------------------------
   * Language::moduleDirective()
   * ---------------------------------------------------------------------- */

  public override int moduleDirective(Node n) {
    _ = n;
    /* %module directive */
    return SWIG_OK;
  }

  /* ----------------------------------------------------------------------
   * Language::nativeDirective()
   * ---------------------------------------------------------------------- */

  public override int nativeDirective(Node n) {
    if (ImportMode == 0) {
      return nativeWrapper(n);
    } else {
      return SWIG_NOWRAP;
    }
  }

  /* ----------------------------------------------------------------------
   * Language::pragmaDirective()
   * ---------------------------------------------------------------------- */

  public override int pragmaDirective(Node n) {
    /* %pragma directive */
    if (ImportMode == 0) {
      String lan = Getattr(n, "lang");
      String name = Getattr(n, "name");
      String value = Getattr(n, "value");
      swig_pragma(Char(lan), Char(name), Char(value));
      /*  pragma(Char(lan),Char(name),Char(value)); */
      return SWIG_OK;
    }
    return SWIG_OK;
  }

  /* ----------------------------------------------------------------------
   * Language::typemapDirective()
   * ---------------------------------------------------------------------- */

  public override int typemapDirective(Node n) {
    /* %typemap directive */
    String method = Getattr(n, "method");
    String code = Getattr(n, "code");
    Parm kwargs = Getattr(n, "kwargs");
    Node items = firstChild(n);

    if (code != null && (Strstr(code, "$source") >= 0 || (Strstr(code, "$target") >= 0))) {
      Swig_error(Getfile(n), Getline(n), "Obsolete typemap feature ($source/$target).\n");
      if (typemapDirective_nameerror == 0) {
        Swig_error(Getfile(n), Getline(n), "The use of $source and $target in a typemap declaration is no longer supported.\n" +
          "For typemaps related to argument input (in,ignore,default,arginit,check), replace\n" +
          "$source by $input and $target by $1.   For typemaps related to return values (out,\n" +
          "argout,ret,except), replace $source by $1 and $target by $result.  See the file\n" +
          "Doc/Manual/Typemaps.html for complete details.\n");
        typemapDirective_nameerror = 1;
      }
    }

    if (code != null && Strcmp(code, "pass") == 0) {
      Swig_warning(WARN_DEPRECATED_TYPEMAP_PASS, Getfile(n), Getline(n), "Typemap code \"pass\" is deprecated.\n");
    }

    if (Strcmp(method, "except") == 0) {
      Swig_error(Getfile(n), Getline(n), "%%typemap(except) is no longer supported. Use the %%exception directive.\n");
    }

    if (Strcmp(method, "in") == 0) {
      Hash k = kwargs;
      while (k != null) {
        if (checkAttribute(k, "name", "numinputs")) {
          String value = Getattr(k, "value");
          if (!is_non_negative_integer(value)) {
            Swig_error(Getfile(n), Getline(n), "Invalid numinputs value '%s' in the in typemap. It must be a non-negative integer.\n", value);
            return SWIG_ERROR;
          }
          if (multiinput == 0 && (GetInt(k, "value") > 1)) {
            Swig_error(Getfile(n), Getline(n), "Multiple-input typemaps (numinputs > 1) not supported by this target language module.\n");
            return SWIG_ERROR;
          }
          break;
        }
        k = nextSibling(k);
      }
      if (k == null) {
        k = NewHash();
        Setattr(k, "name", "numinputs");
        Setattr(k, "value", "1");
        set_nextSibling(k, kwargs);
        Setattr(n, "kwargs", k);
        kwargs = k;
      }
    }

    if ((Strcmp(method, "out") == 0) || (Strcmp(method, "argout") == 0)) {
      Hash k = kwargs;
      while (k != null) {
        if (checkAttribute(k, "name", "numoutputs")) {
          String value = Getattr(k, "value");
          if (!is_non_negative_integer(value)) {
            Swig_error(Getfile(n), Getline(n), "Invalid numoutputs value '%s' in the %s typemap. It must be a non-negative integer.\n", value, method);
            return SWIG_ERROR;
          }
          if (GetInt(k, "value") > 1) {
            Swig_error(Getfile(n), Getline(n), "Only numoutputs=0 and numoutputs=1 are supported in the %s typemap.\n", method);
            return SWIG_ERROR;
          }
          break;
        }
        k = nextSibling(k);
      }
      if (k == null) {
        k = NewHash();
        Setattr(k, "name", "numoutputs");
        Setattr(k, "value", "1");
        set_nextSibling(k, kwargs);
        Setattr(n, "kwargs", k);
        kwargs = k;
      }
    }

    if (Strcmp(method, "ignore") == 0) {
      Swig_error(Getfile(n), Getline(n), "%%typemap(ignore) is no longer supported. Use %%typemap(in,numinputs=0).\n");
    }

    /* Replace $descriptor() macros */

    if (code != null) {
      Setfile(code, Getfile(n));
      Setline(code, Getline(n));
      Swig_cparse_replace_descriptor(code);
    }

    while (items != null) {
      Parm pattern = Getattr(items, "pattern");
      Parm parms = Getattr(items, "parms");

      if (code != null) {
        Swig_typemap_register(method, pattern, code, parms, kwargs);
      } else {
        Swig_typemap_clear(method, pattern);
      }
      items = nextSibling(items);
    }
    return SWIG_OK;
  }

  /* ----------------------------------------------------------------------
   * Language::typemapcopyDirective()
   * ---------------------------------------------------------------------- */

  public override int typemapcopyDirective(Node n) {
    String method = Getattr(n, "method");
    Parm pattern = Getattr(n, "pattern");
    Node items = firstChild(n);
    int nsrc = 0;
    nsrc = ParmList_len(pattern);
    while (items != null) {
      ParmList npattern = Getattr(items, "pattern");
      if (nsrc != ParmList_len(npattern)) {
        Swig_error(input_file, line_number, "Can't copy typemap. Number of types differ.\n");
      } else {
        if (Swig_typemap_copy(method, pattern, npattern) < 0) {
          Swig_error(input_file, line_number, "Can't copy typemap (%s) %s = %s\n", method, ParmList_str(pattern), ParmList_str(npattern));
        }
      }
      items = nextSibling(items);
    }
    return SWIG_OK;
  }

  /* ----------------------------------------------------------------------
   * Language::typesDirective()
   * ---------------------------------------------------------------------- */

  public override int typesDirective(Node n) {
    Parm parms = Getattr(n, "parms");
    String convcode = Getattr(n, "convcode"); /* optional user supplied conversion code for custom casting */
    while (parms != null) {
      SwigType t = Getattr(parms, "type");
      String v = Getattr(parms, "value");
      if (v == null) {
        SwigType_remember(t);
      } else {
        if (SwigType_issimple(t)) {
          SwigType_inherit(t, v, null, convcode);
        }
      }
      parms = nextSibling(parms);
    }
    return SWIG_OK;
  }

  /* ----------------------------------------------------------------------
   * Language::cDeclaration()
   * ---------------------------------------------------------------------- */

  public override int cDeclaration(Node n) {

    String name = Getattr(n, "name");
    String symname = Getattr(n, "sym:name");
    SwigType type = Getattr(n, "type");
    SwigType decl = Getattr(n, "decl");
    String storage = Getattr(n, "storage");
    Node over;
    File f_header = null;
    SwigType ty, fullty;
    bool typedef_function = false;

    if (Getattr(n, "feature:onlychildren") != null) {
      if (GetFlag(n, "feature:ignore")) {
        return SWIG_NOWRAP;
      } else {
        // Found an unignored templated method that has an empty template instantiation (%template())
        // Ignore it unless it has been %rename'd
        if (Strncmp(symname, "__dummy_", 8) == 0 && Cmp(storage, "typedef") != 0) {
          SetFlag(n, "feature:ignore");

          Swig_warning(WARN_LANG_TEMPLATE_METHOD_IGNORE, input_file, line_number, "%%template() contains no name. Template method ignored: %s\n", Swig_name_decl(n));
          return SWIG_NOWRAP;
        }
      }
    }

    /* discards nodes following the access control rules */
    if (cplus_mode != AccessMode.PUBLIC || !is_public(n)) {
      /* except for friends, they are not affected by access control */
      bool isfriend = Strstr(storage, "friend") >= 0;
      if (!isfriend) {
        /* Check what the director needs. If the method is pure virtual, it is always needed.
         * Also wrap non-virtual protected members if asked for (allprotected mode). */
        if (!(Swig_directors_enabled() && ((is_member_director(CurrentClass, n) && need_nonpublic_member(n)) || isNonVirtualProtectedAccess(n)))) {
          return SWIG_NOWRAP;
        }
        // Prevent wrapping protected overloaded director methods more than once -
        // This bit of code is only needed due to the cDeclaration call in classHandler()
        String wrapname = NewStringf("nonpublic_%s%s", symname, Getattr(n, "sym:overname"));
        if (Getattr(CurrentClass, wrapname) != null) {
          Delete(wrapname);
          return SWIG_NOWRAP;
        }
        SetFlag(CurrentClass, wrapname);
        Delete(wrapname);
      }
    }

    if (Cmp(storage, "typedef") == 0) {
      Swig_save("cDeclaration", n, "type", NIL);
      SwigType t = Copy(type);
      if (t != null) {
        SwigType_push(t, decl);
        Setattr(n, "type", t);
        typedefHandler(n);
      }
      Swig_restore(n);
      return SWIG_OK;
    }

    /* If in import mode, we proceed no further */
    if (ImportMode != 0)
      return SWIG_NOWRAP;

    /* If we're in extend mode and there is code, replace the $descriptor macros */
    if (Extend != 0) {
      String code = Getattr(n, "code");
      if (code != null) {
        Setfile(code, Getfile(n));
        Setline(code, Getline(n));
        Swig_cparse_replace_descriptor(code);
      }
    }

    /* Overloaded symbol check */
    over = Swig_symbol_isoverloaded(n);
    if (overloading == 0) {
      if (over != null)
        over = first_nontemplate(over);
      if (over != null && (over != n)) {
        Swig_warning(WARN_LANG_OVERLOAD_DECL, input_file, line_number, "Overloaded declaration ignored.  %s\n", Swig_name_decl(n));
        Swig_warning(WARN_LANG_OVERLOAD_DECL, Getfile(over), Getline(over), "Previous declaration is %s\n", Swig_name_decl(over));
        return SWIG_NOWRAP;
      }
    }

    if (!validIdentifier(symname)) {
      Swig_warning(WARN_LANG_IDENTIFIER, input_file, line_number, "Can't wrap '%s' unless renamed to a valid identifier.\n", SwigType_namestr(symname));
      return SWIG_NOWRAP;
    }

    /* Class template argument deduction (CTAD): a variable whose declared type is a bare class
       template name, e.g. the C++17 'std::vector v{1, 2, 3};' (deduced from a constructor) or the
       C++20 aggregate form 'Overloaded ov{...};'.  SWIG performs no template argument deduction, so
       the instantiated type is unknown - warn and skip rather than emit a wrapper that names the
       template without arguments and fails to compile. */
    if (Len(decl) == 0) {
      SwigType @base = SwigType_strip_qualifiers(type);
      if (!SwigType_istemplate(@base)) {
        Node tn = Swig_symbol_clookup(@base, Getattr(n, "sym:symtab"));
        if (tn != null && Equal(nodeType(tn), "template") && Equal(Getattr(tn, "templatetype"), "class")) {
          Swig_warning(WARN_CPP17_CLASS_TEMPLATE_ARGUMENT_DEDUCTION,
                       input_file,
                       line_number,
                       "Unable to deduce class template arguments for variable '%s' of type '%s' (ignored).\n",
                       SwigType_namestr(symname),
                       SwigType_namestr(@base));
          Delete(@base);
          return SWIG_NOWRAP;
        }
      }
      Delete(@base);
    }

    ty = NewString(type);
    SwigType_push(ty, decl);
    fullty = SwigType_typedef_resolve_all(ty);
    if (SwigType_isfunction(fullty)) {
      if (!SwigType_isfunction(ty)) {
        Delete(ty);
        ty = fullty;
        fullty = null;
        /* Skip a leading ref-qualifier or cv-qualifier, such as the reference in 'Fn &fnref = f;' where 'Fn' is a function typedef */
        SwigType fty = Copy(ty);
        Delete(SwigType_pop_function_qualifiers(fty));
        ParmList parms = SwigType_function_parms(fty, n);
        Setattr(n, "parms", parms);
        Delete(fty);
        /* An empty "decl" is that of a function declared through a function typedef, as in 'F f;', rather than a reference to a function */
        typedef_function = Len(decl) == 0;
      }
      /* Transform the node into a 'function' node and emit */
      if (CurrentClass == null) {
        f_header = Swig_filebyname("header");

        if (AddExtern != 0) {
          if (f_header != null) {
            if (Swig_storage_isextern(n) || (ForceExtern != 0 && storage == null)) {
              /* we don't need the 'extern' part in the C/C++ declaration,
                 and it produces some problems when namespace and SUN
                 Studio is used.

                 Printf(f_header,"extern %s", SwigType_str(ty,name));

                 In fact generating extern declarations is quite error prone and is
                 no longer the default. Getting it right seems impossible with namespaces
                 and default arguments and when a method is declared with the various Windows
                 calling conventions - SWIG doesn't understand Windows (non standard) calling
                 conventions in the first place, so can't regenerate them.
               */
              String str = Swig_name_extern_decl(n, ty);
              Printf(f_header, "%s;\n", str);
              Delete(str);
            } else if (Swig_storage_isexternc(n)) {
              /* here 'extern "C"' is needed */
              String str = Swig_name_extern_decl(n, ty);
              Printf(f_header, "extern \"C\" %s;\n", str);
              Delete(str);
            }
          }
        }
      }
      /* The "qualifier" attribute is the cv-qualifier of a member function, which follows any ref-qualifier, as in 'r.q(const).f().' for 'int f() const &' */
      SwigType function = SwigType_pop_function(ty);
      SwigType qualifier = SwigType_remove_reference(SwigType_pop_function_qualifiers(function));
      /* A 'noexcept' in the function type is that of the declared function, as for f in:
           typedef int F(int) noexcept;
           F f; */
      if (SwigType_remove_noexcept_qualifier(qualifier))
        Setattr(n, "noexcept", "true");
      if (SwigType_isqualifier(qualifier))
        Setattr(n, "qualifier", qualifier);
      if (typedef_function) {
        /* Give the function the declarator from the typedef, which has the cv-qualifier and ref-qualifier of a member function */
        SwigType function_decl = Copy(function);
        SwigType_push(function_decl, qualifier);
        SwigType_push(function_decl, Getattr(n, "refqualifier"));
        DohIncref(decl);
        Setattr(n, "decl", function_decl);
        Delete(function_decl);
      }
      Delete(qualifier);
      Delete(function);
      DohIncref(type);
      Setattr(n, "type", ty);

      functionHandler(n);

      Setattr(n, "type", type);
      if (typedef_function) {
        Setattr(n, "decl", decl);
        Delete(decl);
      }
      Delete(ty);
      Delete(type);
      return SWIG_OK;
    } else {
      /* Some kind of variable declaration */
      String declaration = Copy(decl);
      Delattr(n, "decl");
      if (CurrentClass == null) {
        if (Swig_storage_isextern(n) || ForceExtern != 0) {
          if (AddExtern != 0) {
            f_header = Swig_filebyname("header");
            if (f_header != null) {
              String str = SwigType_str(ty, name);
              Printf(f_header, "%s %s;\n", Getattr(n, "storage"), str);
              Delete(str);
            }
          }
        }
      }
      DohIncref(type);
      Setattr(n, "type", ty);
      variableHandler(n);
      Setattr(n, "type", type);
      Setattr(n, "decl", declaration);
      Delete(ty);
      Delete(type);
      Delete(fullty);
      return SWIG_OK;
    }
  }

  public static bool isStaticFunction(Node n) {
    return CurrentClass != null && Swig_storage_isstatic(n) && !(SmartPointer != 0 && Getattr(n, "allocate:smartpointeraccess") != null);
  }

  /* ----------------------------------------------------------------------
   * Language::functionHandler()
   * ---------------------------------------------------------------------- */

  public virtual int functionHandler(Node n) {
    String storage = Getattr(n, "storage");
    int isfriend = (CurrentClass != null && Strstr(storage, "friend") >= 0) ? 1 : 0;
    bool isstatic = Language.isStaticFunction(n);
    Parm p = Getattr(n, "parms");
    if (GetFlag(n, "feature:del")) {
      /* the method acts like a delete operator, ie, we need to disown the parameter */
      if (CurrentClass != null && !isstatic && isfriend == 0) {
        SetFlag(n, "feature:self:disown");
      } else {
        if (p != null)
          SetFlag(p, "wrap:disown");
      }
    }
    if (CurrentClass == null) {
      globalfunctionHandler(n);
    } else {
      if (isstatic) {
        staticmemberfunctionHandler(n);
      } else if (isfriend != 0) {
        int oldInClass = InClass;
        InClass = 0;
        globalfunctionHandler(n);
        InClass = oldInClass;
      } else {
        // This is a member function, set a flag so the documentation type is correct
        SetFlag(n, "memberfunction");
        Node explicit_n = null;
        if (Swig_directors_enabled() && is_member_director(CurrentClass, n) && !extraDirectorProtectedCPPMethodsRequired()) {
          bool virtual_but_not_pure_virtual = (Cmp(storage, "virtual") == 0 && Cmp(Getattr(n, "value"), "0") != 0);
          if (virtual_but_not_pure_virtual) {
            // Add additional wrapper which makes an explicit call to the virtual method (ie not a virtual call)
            explicit_n = Copy(n);
            String new_symname = Copy(Getattr(n, "sym:name"));
            String suffix = Getattr(parentNode(n), "sym:name");
            Printv(new_symname, "SwigExplicit", suffix, NIL);
            Setattr(explicit_n, "sym:name", new_symname);
            Delattr(explicit_n, "storage");
            Delattr(explicit_n, "override");
            Delattr(explicit_n, "hides");
            SetFlag(explicit_n, "explicitcall");
            Setattr(n, "explicitcallnode", explicit_n);
          }
        }

        memberfunctionHandler(n);

        if (explicit_n != null) {
          memberfunctionHandler(explicit_n);
          Delattr(explicit_n, "explicitcall");
          Delete(explicit_n);
        }
      }
    }
    return SWIG_OK;
  }

  /* ----------------------------------------------------------------------
   * Language::globalfunctionHandler()
   * ---------------------------------------------------------------------- */

  public virtual int globalfunctionHandler(Node n) {

    Swig_require("globalfunctionHandler", n, "name", "sym:name", "type", "?parms", NIL);

    String name = Getattr(n, "name");
    String symname = Getattr(n, "sym:name");
    SwigType type = Getattr(n, "type");
    ParmList parms = Getattr(n, "parms");

    /* Check for callback mode */
    String cb = GetFlagAttr(n, "feature:callback");
    if (cb != null) {
      String cbname = Getattr(n, "feature:callback:name");
      if (cbname == null) {
        cbname = NewStringf(cb, symname);
        Setattr(n, "feature:callback:name", cbname);
      }

      callbackfunctionHandler(n);
      if (Cmp(cbname, symname) == 0) {
        Delete(cbname);
        Swig_restore(n);
        return SWIG_NOWRAP;
      }
      Delete(cbname);
    }
    Setattr(n, "parms", nonvoid_parms(parms));

    String extendname = Getattr(n, "extendname");
    String call = Swig_cfunction_call(extendname != null ? extendname : name, parms);
    String cres = Swig_cresult(type, Swig_cresult_name(), call);
    String friendusing = Getattr(n, "friendusing");
    if (friendusing != null) {
      // Add a using directive to avoid having to possibly fully qualify the call to the friend function.
      // Unconventional for SWIG generation, but the alternative is to implement Argument Dependent Lookup
      // as friend functions are quirky and not visible, except for ADL. An ADL implementation would be needed
      // in order to work out when the friend function is visible or not, in order to determine whether to
      // rely on ADL (with no qualification) or to fully qualify the call to the friend function made
      // visible via a matching declaration at namespace scope.
      String action = NewStringf("%s\n%s", friendusing, cres);
      Setattr(n, "wrap:action", action);
      Delete(action);
    } else {
      Setattr(n, "wrap:action", cres);
    }
    Delete(cres);
    Delete(call);
    functionWrapper(n);

    Swig_restore(n);
    return SWIG_OK;
  }

  /* ----------------------------------------------------------------------
   * Language::callbackfunctionHandler()
   * ---------------------------------------------------------------------- */

  public virtual int callbackfunctionHandler(Node n) {
    Swig_require("callbackfunctionHandler", n, "name", "*sym:name", "*type", "?value", NIL);
    String type = Getattr(n, "type");
    String name = Getattr(n, "name");
    String parms = Getattr(n, "parms");
    String cbname = Getattr(n, "feature:callback:name");
    String calltype = NewStringf("(%s (*)(%s))(%s)", SwigType_str(type, null), ParmList_str(parms), SwigType_namestr(name));
    SwigType cbty = Copy(type);
    SwigType_add_function(cbty, parms);
    SwigType_add_pointer(cbty);

    Setattr(n, "sym:name", cbname);
    Setattr(n, "type", cbty);
    Setattr(n, "value", calltype);

    Node ns = symbolLookup(cbname);
    if (ns == null)
      constantWrapper(n);

    Delete(cbty);

    Swig_restore(n);
    return SWIG_OK;
  }

  /* ----------------------------------------------------------------------
   * Language::memberfunctionHandler()
   * ---------------------------------------------------------------------- */

  public virtual int memberfunctionHandler(Node n) {

    Swig_require("memberfunctionHandler", n, "*name", "*sym:name", "*type", "?parms", "?value", NIL);

    String storage = Getattr(n, "storage");
    String name = Getattr(n, "name");
    String symname = Getattr(n, "sym:name");
    SwigType type = Getattr(n, "type");
    String value = Getattr(n, "value");
    ParmList parms = Getattr(n, "parms");
    String cb = GetFlagAttr(n, "feature:callback");

    if (Cmp(storage, "virtual") == 0) {
      if (Cmp(value, "0") == 0) {
        IsVirtual = PURE_VIRTUAL;
      } else {
        IsVirtual = PLAIN_VIRTUAL;
      }
    } else {
      IsVirtual = 0;
    }
    if (cb != null) {
      Node cbn = NewHash();
      String cbname = Getattr(n, "feature:callback:name");
      if (cbname == null) {
        cbname = NewStringf(cb, symname);
      }

      SwigType cbty = Copy(type);
      SwigType_add_function(cbty, parms);
      SwigType_add_memberpointer(cbty, ClassName);
      String cbvalue = NewStringf("&%s::%s", ClassName, name);
      Setattr(cbn, "sym:name", cbname);
      Setattr(cbn, "type", cbty);
      Setattr(cbn, "value", cbvalue);
      Setattr(cbn, "name", name);
      Setfile(cbn, Getfile(n));
      Setline(cbn, Getline(n));

      memberconstantHandler(cbn);
      Setattr(n, "feature:callback:name", Swig_name_member(NSpace, ClassPrefix, cbname));

      Delete(cb);
      Delete(cbn);
      Delete(cbvalue);
      Delete(cbty);
      Delete(cbname);
      if (Cmp(cbname, symname) == 0) {
        Swig_restore(n);
        return SWIG_NOWRAP;
      }
    }

    String fname = Swig_name_member(NSpace, ClassPrefix, symname);
    if (Extend != 0 && SmartPointer != 0) {
      if (Getattr(n, "extendsmartclassname") == null) {
        Setattr(n, "extendsmartclassname", Getattr(CurrentClass, "allocate:smartpointerpointeeclassname"));
      }
    }
    // Set up the type for the cast to this class for use when wrapping const director (virtual) methods.
    // Note: protected director methods or when allprotected mode turned on.
    SwigType director_type = null;
    if (!is_public(n) && (is_member_director(CurrentClass, n) || GetFlag(n, "explicitcall") || isNonVirtualProtectedAccess(n))) {
      director_type = Copy(DirectorClassName);
      String qualifier = Getattr(n, "qualifier");
      if (qualifier != null)
        SwigType_push(director_type, qualifier);
      SwigType_add_pointer(director_type);
    }

    int DirectorExtraCall = 0;
    if (Swig_directors_enabled() && is_member_director(CurrentClass, n) && SmartPointer == 0)
      if (extraDirectorProtectedCPPMethodsRequired())
        DirectorExtraCall = CWRAP_DIRECTOR_TWO_CALLS;

    if (GetFlag(n, "explicitcall"))
      DirectorExtraCall = CWRAP_DIRECTOR_ONE_CALL;

    int extendmember = GetFlag(n, "isextendmember") ? Extend : 0;
    int flags = Getattr(n, "template") != null ? extendmember | SmartPointer : Extend | SmartPointer | DirectorExtraCall;
    Swig_MethodToFunction(n, NSpace, ClassType, flags, director_type, is_member_director(CurrentClass, n) ? 1 : 0);
    Setattr(n, "sym:name", fname);
    /* Explicitly save low-level and high-level documentation names */
    Setattr(n, "doc:low:name", fname);
    Setattr(n, "doc:high:name", symname);

    functionWrapper(n);

    Delete(director_type);
    Delete(fname);
    Swig_restore(n);
    return SWIG_OK;
  }

  /* ----------------------------------------------------------------------
   * Language::staticmemberfunctionHandler()
   * ---------------------------------------------------------------------- */

  public virtual int staticmemberfunctionHandler(Node n) {

    Swig_require("staticmemberfunctionHandler", n, "*name", "*sym:name", "*type", NIL);
    Swig_save("staticmemberfunctionHandler", n, "storage", NIL);
    String name = Getattr(n, "name");
    String symname = Getattr(n, "sym:name");
    SwigType type = Getattr(n, "type");
    ParmList parms = Getattr(n, "parms");
    String cb = GetFlagAttr(n, "feature:callback");
    String cname;
    String mrename = Swig_name_member(NSpace, ClassPrefix, symname);

    if (!(Extend != 0 && GetFlag(n, "isextendmember"))) {
      Node sb = Getattr(n, "cplus:staticbase");
      String sname = Getattr(sb, "name");
      if (isNonVirtualProtectedAccess(n))
        cname = NewStringf("%s::%s", DirectorClassName, name);
      else
        cname = NewStringf("%s::%s", sname, name);
    } else {
      String classname_str = SwigType_namestr(ClassName);
      String mname = Swig_name_mangle_string(classname_str);
      cname = Swig_name_member(NSpace, mname, name);
      Delete(mname);
      Delete(classname_str);

      String code = Getattr(n, "code");
      String defaultargs = Getattr(n, "defaultargs");
      String mangled = Swig_name_mangle_string(mrename);
      Delete(mrename);
      mrename = mangled;

      if (code != null) {
        // See Swig_MethodToFunction() for the explanation of this code.
        if (Getattr(n, "sym:overloaded") != null) {
          Append(cname, Getattr(defaultargs != null ? defaultargs : n, "sym:overname"));
        } else if (UseWrapperSuffix != 0) {
          Append(cname, "__SWIG");
        }

        if (defaultargs == null) {
          /* Hmmm. An added static member.  We have to create a little wrapper for this */
          String mangled_cname = Swig_name_mangle_string(cname);
          Swig_add_extension_code(n, mangled_cname, parms, type, code, CPlusPlus, null);
          Setattr(n, "extendname", mangled_cname);
          Delete(mangled_cname);
        }
      }
    }

    Setattr(n, "name", cname);
    Setattr(n, "sym:name", mrename);
    /* Explicitly save low-level and high-level documentation names */
    Setattr(n, "doc:low:name", mrename);
    Setattr(n, "doc:high:name", symname);

    if (cb != null) {
      String cbname = NewStringf(cb, symname);
      Setattr(n, "feature:callback:name", Swig_name_member(NSpace, ClassPrefix, cbname));
      Setattr(n, "feature:callback:staticname", name);
    }
    Delattr(n, "storage");

    globalfunctionHandler(n);

    Delete(cname);
    Delete(mrename);
    Swig_restore(n);
    return SWIG_OK;
  }

  /* ----------------------------------------------------------------------
   * Language::variableHandler()
   * ---------------------------------------------------------------------- */

  public virtual int variableHandler(Node n) {

    /* If not a smart-pointer access or added method. We clear
       feature:except.   There is no way C++ or C would throw
       an exception merely for accessing a member data.

       Caveat:  Some compilers seem to route attribute access through
       methods which can generate exceptions.  The feature:allowexcept
       allows this. Also, the feature:exceptvar can be used to match
       only variables.
     */
    if ((Extend | SmartPointer) == 0) {
      if (!GetFlag(n, "feature:allowexcept")) {
        UnsetFlag(n, "feature:except");
      }
      if (Getattr(n, "feature:exceptvar") != null) {
        Setattr(n, "feature:except", Getattr(n, "feature:exceptvar"));
        Setattr(n, "feature:except:canthrow", Getattr(n, "feature:exceptvar:canthrow"));
      }
    }

    if (CurrentClass == null) {
      globalvariableHandler(n);
    } else {
      Swig_save("variableHandler", n, "feature:immutable", NIL);
      if (SmartPointer != 0) {
        /* If a smart-pointer and it's a constant access, we have to set immutable */
        if (Getattr(CurrentClass, "allocate:smartpointermutable") == null) {
          SetFlag(n, "feature:immutable");
        }
      }
      if (Swig_storage_isstatic(n) && !(SmartPointer != 0 && Getattr(n, "allocate:smartpointeraccess") != null)) {
        staticmembervariableHandler(n);
      } else {
        membervariableHandler(n);
      }
      Swig_restore(n);
    }
    return SWIG_OK;
  }

  /* ----------------------------------------------------------------------
   * Language::globalvariableHandler()
   * ---------------------------------------------------------------------- */

  public virtual int globalvariableHandler(Node n) {
    variableWrapper(n);
    return SWIG_OK;
  }

  /* ----------------------------------------------------------------------
   * Language::membervariableHandler()
   * ---------------------------------------------------------------------- */

  public virtual int membervariableHandler(Node n) {

    Swig_require("membervariableHandler", n, "*name", "*sym:name", "*type", NIL);
    Swig_save("membervariableHandler", n, "parms", NIL);

    String name = Getattr(n, "name");
    String symname = Getattr(n, "sym:name");
    SwigType type = Getattr(n, "type");

    if (AttributeFunctionGet == null) {
      String mname = Swig_name_member(null, ClassPrefix, symname);
      String mrename_get = Swig_name_get(NSpace, mname);
      String mrename_set = Swig_name_set(NSpace, mname);
      Delete(mname);

      /* Create a function to set the value of the variable */

      int assignable = is_immutable(n) ? 0 : 1;

      if (SmartPointer != 0) {
        if (Getattr(CurrentClass, "allocate:smartpointermutable") == null) {
          assignable = 0;
        }
      }

      if (assignable != 0) {
        int make_set_wrapper = 1;
        String tm = null;
        String target = null;
        if (Extend == 0) {
          if (SmartPointer != 0) {
            if (Swig_storage_isstatic(n)) {
              Node sn = Getattr(n, "cplus:staticbase");
              String @base = Getattr(sn, "name");
              target = NewStringf("%s::%s", @base, name);
            } else {
              String pname = Swig_cparm_name(null, 0);
              target = NewStringf("(*%s)->%s", pname, name);
              Delete(pname);
            }
          } else {
            String pname = isNonVirtualProtectedAccess(n) ? NewString("darg") : Swig_cparm_name(null, 0);
            target = NewStringf("%s->%s", pname, name);
            Delete(pname);
          }

          // This is an input type typemap lookup and so it should not use Node n
          // otherwise qualification is done on the parameter name for the setter function
          Parm nin = NewParm(type, name, n);
          tm = Swig_typemap_lookup("memberin", nin, target, null);
          // Keep the typemap attributes, such as canthrow, for the setter, as for the globalin typemap of a global variable
          for (Iterator kj = First(nin); kj.key != null; kj = Next(kj)) {
            if (Strncmp(kj.key, "tmap:memberin:", 14) == 0)
              Setattr(n, kj.key, kj.item);
          }
          Delete(nin);
        }

        int flags = Extend | SmartPointer | use_naturalvar_mode(n);
        if (isNonVirtualProtectedAccess(n))
          flags = flags | CWRAP_ALL_PROTECTED_ACCESS;

        Swig_MembersetToFunction(n, ClassType, flags);
        Setattr(n, "memberset", "1");
        if (Extend == 0) {
          /* Check for a member in typemap here */

          if (tm == null) {
            SwigType vartype = SwigType_remove_reference(Copy(type));
            if (SwigType_isarray(vartype)) {
              Swig_warning(WARN_TYPEMAP_VARIN_UNDEF, input_file, line_number, "Unable to set variable of type %s.\n", SwigType_str(type, null));
              make_set_wrapper = 0;
            }
            Delete(vartype);
          } else {
            String pname0 = Swig_cparm_name(null, 0);
            String pname1 = Swig_cparm_name(null, 1);
            Replace(tm, "$input", pname1, DOH_REPLACE_ANY);
            Replace(tm, "$self", pname0, DOH_REPLACE_ANY);
            Setattr(n, "wrap:action", tm);
            Delete(tm);
            Delete(pname0);
            Delete(pname1);
          }
          Delete(target);
        }
        if (make_set_wrapper != 0) {
          Setattr(n, "sym:name", mrename_set);
          functionWrapper(n);
        } else {
          SetFlag(n, "feature:immutable");
        }
        /* Restore parameters */
        Setattr(n, "type", type);
        Setattr(n, "name", name);
        Setattr(n, "sym:name", symname);
        Delattr(n, "memberset");

        /* Delete all attached typemaps and typemap attributes */
        Iterator ki;
        for (ki = First(n); ki.key != null; ki = Next(ki)) {
          if (Strncmp(ki.key, "tmap:", 5) == 0)
            Delattr(n, ki.key);
        }
      }
      /* Emit get function */
      {
        int flags = Extend | SmartPointer | use_naturalvar_mode(n);
        if (isNonVirtualProtectedAccess(n))
          flags = flags | CWRAP_ALL_PROTECTED_ACCESS;
        Swig_MembergetToFunction(n, ClassType, flags);
        Setattr(n, "sym:name", mrename_get);
        Setattr(n, "memberget", "1");
        functionWrapper(n);
        Delattr(n, "memberget");
      }
      Delete(mrename_get);
      Delete(mrename_set);

    } else {

      /* This code is used to support the attributefunction directive
         where member variables are converted automagically to
         accessor functions */

#if false
      // #if 0 is not valid in C#. The C code is kept inside a disabled region.
      Parm p;
      String gname;
      SwigType vty;
      p = NewParm(type, null, n);
      gname = NewStringf(AttributeFunctionGet, symname);
      if (Extend == 0) {
        ActionFunc = Copy(Swig_cmemberget_call(name, type));
        cpp_member_func(Char(gname), Char(gname), type, null);
        Delete(ActionFunc);
      } else {
        String cname = Swig_name_get(NSpace, name);
        cpp_member_func(Char(cname), Char(gname), type, null);
        Delete(cname);
      }
      Delete(gname);
      if (GetFlag(n, "feature:immutable") == false) {
        gname = NewStringf(AttributeFunctionSet, symname);
        vty = NewString("void");
        if (Extend == 0) {
          ActionFunc = Copy(Swig_cmemberset_call(name, type));
          cpp_member_func(Char(gname), Char(gname), vty, p);
          Delete(ActionFunc);
        } else {
          String cname = Swig_name_set(NSpace, name);
          cpp_member_func(Char(cname), Char(gname), vty, p);
          Delete(cname);
        }
        Delete(gname);
      }
      ActionFunc = null;
#endif
    }
    Swig_restore(n);
    return SWIG_OK;
  }

  /* ----------------------------------------------------------------------
   * Language::staticmembervariableHandler()
   * ---------------------------------------------------------------------- */

  public virtual int staticmembervariableHandler(Node n) {
    Swig_require("staticmembervariableHandler", n, "*name", "*sym:name", "*type", "?value", NIL);
    String value = Getattr(n, "value");
    String classname =
      SmartPointer == 0 ? (isNonVirtualProtectedAccess(n) ? DirectorClassName : ClassName) : Getattr(CurrentClass, "allocate:smartpointerpointeeclassname");

    if (value == null || Getattr(n, "hasconsttype") == null) {
      String name = Getattr(n, "name");
      String symname = Getattr(n, "sym:name");
      String cname, mrename;

      /* Create the variable name */
      mrename = Swig_name_member(null, ClassPrefix, symname);
      cname = NewStringf("%s::%s", classname, name);

      Setattr(n, "sym:name", mrename);
      Setattr(n, "name", cname);

      /* Wrap as an ordinary global variable */
      variableWrapper(n);

      Delete(mrename);
      Delete(cname);
    } else {

      /* This is a C++ static member declaration with an initializer and it's const.
         Certain C++ compilers optimize this out so that there is no linkage to a
         memory address.  Example:

         class Foo {
         public:
           static const int x = 3;
         };

         Some discussion of this in section 9.4 of the C++ draft standard.

         Also, we have to manage the case:

         class Foo {
         public:
         %extend {
           static const int x = 3;
         }
         };

         in which there's no actual Foo::x variable to refer to. In this case,
         the best we can do is to wrap the given value verbatim.
       */

      String name = Getattr(n, "name");
      String cname = NewStringf("%s::%s", classname, name);
      if (Extend != 0) {
        /* the variable is a synthesized one.
           There's nothing we can do; we just keep the given value */
      } else {
        /* we refer to the value as Foo::x */
        String value2 = SwigType_namestr(cname);
        Setattr(n, "value", value2);
      }

      SwigType t1 = SwigType_typedef_resolve_all(Getattr(n, "type"));
      SwigType t2 = SwigType_remove_qualifier(Copy(t1));
      Setattr(n, "type", t2);
      Delete(t1);
      Delete(t2);
      SetFlag(n, "wrappedasconstant");
      memberconstantHandler(n);
      Delete(cname);
    }

    Swig_restore(n);
    return SWIG_OK;
  }

  /* ----------------------------------------------------------------------
   * Language::externDeclaration()
   * ---------------------------------------------------------------------- */

  public override int externDeclaration(Node n) {
    return emit_children(n);
  }

  /* ----------------------------------------------------------------------
   * Language::enumDeclaration()
   * ---------------------------------------------------------------------- */

  public override int enumDeclaration(Node n) {
    if (CurrentClass != null && (cplus_mode != AccessMode.PUBLIC))
      return SWIG_NOWRAP;

    String oldNSpace = NSpace;
    NSpace = Getattr(n, "sym:nspace");

    String oldEnumClassPrefix = EnumClassPrefix;
    if (GetFlag(n, "scopedenum")) {
      System.Diagnostics.Trace.Assert(Getattr(n, "sym:name") != null);
      System.Diagnostics.Trace.Assert(Getattr(n, "name") != null);
      EnumClassPrefix = ClassPrefix != null ? NewStringf("%s_", ClassPrefix) : NewString("");
      Printv(EnumClassPrefix, Getattr(n, "sym:name"), NIL);
      EnumClassName = Copy(Getattr(n, "name"));
    }
    if (ImportMode == 0) {
      emit_children(n);
    }

    if (GetFlag(n, "scopedenum")) {
      Delete(EnumClassName);
      EnumClassName = null;
      Delete(EnumClassPrefix);
      EnumClassPrefix = oldEnumClassPrefix;
    }
    NSpace = oldNSpace;

    return SWIG_OK;
  }

  /* ----------------------------------------------------------------------
   * Language::enumvalueDeclaration()
   * ---------------------------------------------------------------------- */

  public override int enumvalueDeclaration(Node n) {
    if (CurrentClass != null && (cplus_mode != AccessMode.PUBLIC))
      return SWIG_NOWRAP;

    Swig_require("enumvalueDeclaration", n, "*name", "*sym:name", "?value", NIL);
    String value = Getattr(n, "value");
    String name = Getattr(n, "name");
    String tmpValue;

    if (value != null)
      tmpValue = NewString(value);
    else
      tmpValue = NewString(name);
    Setattr(n, "value", tmpValue);

    Node parent = parentNode(n);
    if (GetFlag(parent, "scopedenum")) {
      String symname = Swig_name_member(null, Getattr(parent, "sym:name"), Getattr(n, "sym:name"));
      Setattr(n, "sym:name", symname);
      Delete(symname);
    }

    if (CurrentClass == null || cparse_cplusplus == 0) {
      Setattr(n, "name", tmpValue); /* for wrapping of enums in a namespace when emit_action is used */
      constantWrapper(n);
    } else {
      memberconstantHandler(n);
    }

    Delete(tmpValue);
    Swig_restore(n);
    return SWIG_OK;
  }

  /* ----------------------------------------------------------------------
   * Language::enumforwardDeclaration()
   * ---------------------------------------------------------------------- */

  public override int enumforwardDeclaration(Node n) {
    _ = n;
    if (GetFlag(n, "enumMissing"))
      enumDeclaration(n);  // Generate an empty enum in target language
    return SWIG_OK;
  }

  /* -----------------------------------------------------------------------------
   * Language::memberconstantHandler()
   * ----------------------------------------------------------------------------- */

  public virtual int memberconstantHandler(Node n) {

    Swig_require("memberconstantHandler", n, "*name", "*sym:name", "value", NIL);

    if (!GetFlag(n, "feature:allowexcept")) {
      UnsetFlag(n, "feature:except");
    }
    if (Getattr(n, "feature:exceptvar") != null) {
      Setattr(n, "feature:except", Getattr(n, "feature:exceptvar"));
      Setattr(n, "feature:except:canthrow", Getattr(n, "feature:exceptvar:canthrow"));
    }

    String enumvalue_symname = Getattr(n, "enumvalueDeclaration:sym:name");  // Only set if a strongly typed enum
    String name = Getattr(n, "name");
    String symname = Getattr(n, "sym:name");
    String value = Getattr(n, "value");

    String mrename = Swig_name_member(null, EnumClassPrefix, enumvalue_symname != null ? enumvalue_symname : symname);
    Setattr(n, "sym:name", mrename);

    String new_name = null;
    if (Extend != 0)
      new_name = Copy(value);
    else if (EnumClassName != null)
      new_name = NewStringf("%s::%s", isNonVirtualProtectedAccess(n) ? DirectorClassName : EnumClassName, name);
    else
      new_name = NewStringf("%s::%s", isNonVirtualProtectedAccess(n) ? DirectorClassName : ClassName, name);
    Setattr(n, "name", new_name);

    constantWrapper(n);
    Delete(mrename);
    Delete(new_name);
    Swig_restore(n);
    return SWIG_OK;
  }

  /* ----------------------------------------------------------------------
   * Language::typedefHandler()
   * ---------------------------------------------------------------------- */

  public virtual int typedefHandler(Node n) {
    /* since this is a recurring issue, we are going to remember the
       typedef pointer, if already it is not a pointer or reference, as
       in

       typedef void NT;
       int func(NT *p);

       see director_basic.i for example.
     */
    SwigType name = Getattr(n, "name");
    SwigType decl = Getattr(n, "decl");
    Setfile(name, Getfile(n));
    Setline(name, Getline(n));
    if (!SwigType_ispointer(decl) && !SwigType_isreference(decl)) {
      SwigType pname = Copy(name);
      SwigType_add_pointer(pname);
      SwigType_remember(pname);
      Delete(pname);
    }
    return SWIG_OK;
  }

  /* ----------------------------------------------------------------------
   * Language::classDirectorMethod()
   * ---------------------------------------------------------------------- */

  public virtual int classDirectorMethod(Node n, Node parent, String super) {
    _ = n;
    _ = parent;
    _ = super;
    return SWIG_OK;
  }

  /* ----------------------------------------------------------------------
   * Language::classDirectorConstructor()
   * ---------------------------------------------------------------------- */

  public virtual int classDirectorConstructor(Node n) {
    _ = n;
    return SWIG_OK;
  }

  /* ----------------------------------------------------------------------
   * Language::classDirectorDefaultConstructor()
   * ---------------------------------------------------------------------- */

  public virtual int classDirectorDefaultConstructor(Node n) {
    _ = n;
    return SWIG_OK;
  }
}

public static partial class lang_cxx {
  // These are C file statics. They are internal because the Language members use them.
  internal static int directors_allowed = 0;
  internal static int director_language = 0;
  internal static int director_mode = 0;
  internal static int director_protected_mode = 1;
  internal static int all_protected_mode = 0;
  internal static int naturalvar_mode = 0;

  internal static int InClass = 0;               /* Parsing C++ or not */
  internal static String ClassName = null;       /* This is the real name of the current class */
  internal static String EnumClassName = null;   /* Enum class name */
  internal static String ClassPrefix = null;     /* Class prefix */
  internal static String EnumClassPrefix = null; /* Prefix for strongly typed enums (including ClassPrefix) */
  internal static String NSpace = null;          /* Namespace for the nspace feature */
  internal static String ClassType = null;       /* Fully qualified type name to use */
  internal static String DirectorClassName = null; /* Director name of the current class */
  internal static String AttributeFunctionGet = null;
  internal static String AttributeFunctionSet = null;
  internal static Node CurrentClass = null;
  internal static Hash classhash = null;

  // ForceExtern, AddExtern and UseWrapperSuffix are extern in C. They are not declared here.

  /* import modes */

  internal const int IMPORT_MODE = 1;

  internal static int typemapDirective_nameerror = 0;  // function static of Language::typemapDirective

  public static bool Swig_directors_enabled() {
    return director_language != 0 && CPlusPlus != 0 && (directors_allowed != 0 || director_mode != 0);
  }

  public static void Wrapper_all_protected_mode_set(int flag) {
    all_protected_mode = flag;
  }

  public static void Wrapper_naturalvar_mode_set(int flag) {
    naturalvar_mode = flag;
  }

  public static bool Swig_director_mode() {
    return director_mode != 0;
  }

  public static bool Swig_director_protected_mode() {
    return director_protected_mode != 0;
  }

  public static bool Swig_all_protected_mode() {
    return all_protected_mode != 0;
  }

  public static void Language_replace_special_variables(String method, String tm, Parm parm) {
    Language.instance().replaceSpecialVariables(method, tm, parm);
  }

  /* -----------------------------------------------------------------------------
   * cplus_value_type()
   *
   * Returns the alternative value type needed in C++ for class value
   * types. When swig is not sure about using a plain $ltype value,
   * since the class doesn't have a default constructor, or it can't be
   * assigned, you will get back 'SwigValueWrapper<(type)>'.
   *
   * ----------------------------------------------------------------------------- */

  public static SwigType cplus_value_type(SwigType t) {
    return SwigType_alttype(t, 0);
  }

  internal static Parm nonvoid_parms(Parm p) {
    if (p != null) {
      SwigType t = Getattr(p, "type");
      if (SwigType_type(t) == T_VOID)
        return null;
    }
    return p;
  }

  internal static Node first_nontemplate(Node n) {
    while (n != null) {
      if (Strcmp(nodeType(n), "template") != 0)
        return n;
      n = Getattr(n, "sym:nextSibling");
    }
    return n;
  }

  /* --------------------------------------------------------------------------
   * swig_pragma()
   *
   * Handle swig pragma directives.
   * -------------------------------------------------------------------------- */

  internal static void swig_pragma(string lang, string name, string value) {
    if (strcmp(lang, "swig") == 0) {
      if (strcmp(name, "attributefunction") == 0) {
        String nvalue = NewString(value);
        // C changes the text in place at the colon. Substring gives the same two parts.
        int s = Strchr(nvalue, ':');
        if (s < 0) {
          Swig_error(input_file, line_number, "Bad value for attributefunction. Expected \"fmtget:fmtset\".\n");
        } else {
          AttributeFunctionGet = NewString(Char(nvalue).Substring(0, s));
          AttributeFunctionSet = NewString(Char(nvalue).Substring(s + 1));
        }
        Delete(nvalue);
      } else if (strcmp(name, "noattributefunction") == 0) {
        AttributeFunctionGet = null;
        AttributeFunctionSet = null;
      }
    }
  }

  internal static String vtable_method_id(Node n) {
    String nodeType = Getattr(n, "nodeType");
    int is_destructor = Cmp(nodeType, "destructor") == 0 ? 1 : 0;
    if (is_destructor != 0)
      return null;
    String name = Getattr(n, "name");
    String decl = Getattr(n, "decl");
    String local_decl = SwigType_typedef_resolve_all(decl);
    String tmp = SwigType_pop_function(local_decl);
    Delete(local_decl);
    local_decl = tmp;
    String method_id = NewStringf("%s|%s", name, local_decl);
    Delete(local_decl);
    return method_id;
  }
}

public static partial class lang_cxx {
  internal static void remove_vtable_entry(List vm, Node n) {
    String method_id = vtable_method_id(n);
    int len = Len(vm);
    if (method_id == null)
      return;
    for (int i = 0; i < len; i++) {
      if (Strcmp(method_id, Getattr(Getitem(vm, i), "vmid")) == 0) {
        Delitem(vm, i);
        break;
      }
    }
    Delete(method_id);
  }
}

public partial class Language {
  private void unrollOneVirtualMethod(String classname, Node n, Node parent, List vm, ref int virtual_destructor, int protectedbase) {
    if (!checkAttribute(n, "storage", "virtual"))
      return;
    if (GetFlag(n, "final")) {
      remove_vtable_entry(vm, n);
      return;
    }

    String nodeType = Getattr(n, "nodeType");

    /* we need to add methods(cdecl) and destructor (to check for throw decl) */
    bool is_destructor = (Cmp(nodeType, "destructor") == 0);
    if ((Cmp(nodeType, "cdecl") == 0) || is_destructor) {
      String decl = Getattr(n, "decl");
      /* extra check for function type and proper access */
      if (SwigType_isfunction(decl) && (((protectedbase == 0 || dirprot_mode()) && is_public(n)) || need_nonpublic_member(n))) {
        String name = Getattr(n, "name");
        String method_id = is_destructor ? NewStringf("~destructor") : vtable_method_id(n);
        /* Make sure that the new method overwrites the existing: */
        int len = Len(vm);
        const int DO_NOT_REPLACE = -1;
        int replace = DO_NOT_REPLACE;
        for (int i = 0; i < len; i++) {
          Node vitem = Getitem(vm, i);
          String check_vmid = Getattr(vitem, "vmid");

          if (Strcmp(method_id, check_vmid) == 0) {
            replace = i;
            break;
          }
        }
        /* filling a new method item */
        String fqdname = NewStringf("%s::%s", classname, name);
        Hash item = NewHash();
        Setattr(item, "fqdname", fqdname);
        Node m = Copy(n);

        /* Store the complete return type - needed for non-simple return types (pointers, references etc.) */
        SwigType ty = Swig_function_return_type(m);
        Setattr(m, "returntype", ty);

        String mname = NewStringf("%s::%s", Getattr(parent, "name"), name);
        /* apply the features of the original method found in the base class */
        Swig_features_get(Swig_cparse_features(), null, mname, Getattr(m, "decl"), m);
        Setattr(item, "methodNode", m);
        Setattr(item, "vmid", method_id);
        if (replace == DO_NOT_REPLACE)
          Append(vm, item);
        else
          Setitem(vm, replace, item);
        Delete(item);
        Setattr(n, "directorNode", m);

        Delete(mname);
      }
      if (is_destructor) {
        virtual_destructor = 1;
      }
    }
  }

  /* ----------------------------------------------------------------------
   * Language::unrollVirtualMethods()
   * ---------------------------------------------------------------------- */
  public virtual int unrollVirtualMethods(Node n, Node parent, List vm, ref int virtual_destructor, int protectedbase = 0) {
    bool first_base = false;
    // recurse through all base classes to build the vtable
    List bl = Getattr(n, "bases");
    if (bl != null) {
      Iterator bi;
      for (bi = First(bl); bi.item != null; bi = Next(bi)) {
        if (first_base && director_multiple_inheritance == 0)
          break;
        unrollVirtualMethods(bi.item, parent, vm, ref virtual_destructor);
        first_base = true;
      }
    }

    // recurse through all protected base classes to build the vtable, as needed
    bl = Getattr(n, "protectedbases");
    if (bl != null) {
      Iterator bi;
      for (bi = First(bl); bi.item != null; bi = Next(bi)) {
        if (first_base && director_multiple_inheritance == 0)
          break;
        unrollVirtualMethods(bi.item, parent, vm, ref virtual_destructor, 1);
        first_base = true;
      }
    }

    // find the methods that need directors
    String classname = Getattr(n, "name");
    for (Node ni = firstChild(n); ni != null; ni = nextSibling(ni)) {
      /* we only need to check the virtual members */
      if (Equal(nodeType(ni), "using")) {
        for (Node nn = firstChild(ni); nn != null; nn = Getattr(nn, "sym:nextSibling")) {
          unrollOneVirtualMethod(classname, nn, parent, vm, ref virtual_destructor, protectedbase);
        }
      }
      unrollOneVirtualMethod(classname, ni, parent, vm, ref virtual_destructor, protectedbase);
    }

    /*
       We delete all the nodirector methods. This prevents the
       generation of 'empty' director classes.

       Done once we've collated all the virtual methods into vm.
     */
    if (n == parent) {
      int len = Len(vm);
      for (int i = 0; i < len; i++) {
        Node item = Getitem(vm, i);
        Node m = Getattr(item, "methodNode");
        /* retrieve the director features */
        bool mdir = GetFlag(m, "feature:director");
        bool mndir = GetFlag(m, "feature:nodirector");
        /* 'nodirector' has precedence over 'director' */
        bool dir = (mdir || mndir) ? (mdir && !mndir) : true;
        /* check if the method was found only in a base class */
        Node p = Getattr(m, "parentNode");
        if (p != n) {
          Node c = Copy(m);
          Setattr(c, "parentNode", n);
          bool cdir = GetFlag(c, "feature:director");
          bool cndir = GetFlag(c, "feature:nodirector");
          dir = (cdir || cndir) ? (cdir && !cndir) : dir;
          Delete(c);
        }
        if (dir) {
          /* be sure the 'nodirector' feature is disabled  */
          if (mndir)
            Delattr(m, "feature:nodirector");
        } else {
          /* or just delete from the vm, since is not a director method */
          Delitem(vm, i);
          len--;
          i--;
        }
      }
    }

    return SWIG_OK;
  }

  /* ----------------------------------------------------------------------
   * Language::classDirectorDisown()
   * ---------------------------------------------------------------------- */

  public virtual int classDirectorDisown(Node n) {
    Node disown = NewHash();
    String mrename;
    String symname = Getattr(n, "sym:name");
    mrename = Swig_name_disown(NSpace, symname);
    String type = NewString(ClassType);
    String name = NewString("self");
    SwigType_add_pointer(type);
    Parm p = NewParm(type, name, n);
    Delete(name);
    Delete(type);
    type = NewString("void");
    String action = NewString("");
    Printv(action, "{\n", "Swig::Director *director = SWIG_DIRECTOR_CAST(arg1);\n", "if (director) director->swig_disown();\n", "}\n", NIL);
    Setfile(disown, Getfile(n));
    Setline(disown, Getline(n));
    Setattr(disown, "wrap:action", action);
    Setattr(disown, "name", mrename);
    Setattr(disown, "sym:name", mrename);
    Setattr(disown, "type", type);
    Setattr(disown, "parms", p);
    Delete(action);
    Delete(mrename);
    Delete(type);
    Delete(p);

    functionWrapper(disown);
    Delete(disown);
    return SWIG_OK;
  }

  /* ----------------------------------------------------------------------
   * Language::classDirectorConstructors()
   * ---------------------------------------------------------------------- */

  public virtual int classDirectorConstructors(Node n) {
    String nodeType;
    Node parent = Swig_methodclass(n);
    int default_ctor = Getattr(parent, "allocate:default_constructor") != null ? 1 : 0;
    int protected_ctor = 0;
    int constructor = 0;

    /* emit constructors */
    List constructors = NewList();
    for (Node ni = firstChild(n); ni != null; ni = nextSibling(ni)) {
      nodeType = Getattr(ni, "nodeType");
      if (Equal(nodeType, "constructor")) {
        Append(constructors, ni);
      } else if (Equal(nodeType, "using") && GetFlag(ni, "usingctor")) {
        for (Node ui = firstChild(ni); ui != null; ui = nextSibling(ui)) {
          Append(constructors, ui);
        }
      }
    }
    for (Iterator it = First(constructors); it.item != null; it = Next(it)) {
      Node ni = it.item;
      if (GetFlag(ni, "feature:ignore"))
        continue;

      Parm parms = Getattr(ni, "parms");
      if (is_public(ni)) {
        /* emit public constructor */
        classDirectorConstructor(ni);
        constructor = 1;
        if (default_ctor != 0)
          default_ctor = ParmList_numrequired(parms) == 0 ? 1 : 0;
      } else {
        /* emit protected constructor if needed */
        if (need_nonpublic_ctor(ni)) {
          classDirectorConstructor(ni);
          constructor = 1;
          protected_ctor = 1;
          if (default_ctor != 0)
            default_ctor = ParmList_numrequired(parms) == 0 ? 1 : 0;
        }
      }
    }
    Delete(constructors);

    /* emit default constructor if needed */
    if (constructor == 0) {
      if (default_ctor == 0) {
        /* we get here because the class has no public, protected or
           default constructor, therefore, the director class can't be
           created, ie, is kind of abstract. */
        Swig_warning(WARN_LANG_DIRECTOR_ABSTRACT, Getfile(n), Getline(n), "Director class '%s' can't be constructed\n", SwigType_namestr(Getattr(n, "name")));
        return SWIG_OK;
      }
      classDirectorDefaultConstructor(n);
      default_ctor = 1;
    }
    /* this is just to support old java behavior, ie, the default
       constructor is always emitted, even when protected, and not
       needed, since there is a public constructor already defined.

       (scottm) This code is needed here to make the director_abstract +
       test generate compilable code (Example2 in director_abstract.i).

       (mmatus) This is very strange, since swig compiled with gcc3.2.3
       doesn't need it here....
     */
    if (default_ctor == 0 && protected_ctor == 0) {
      if (Getattr(parent, "allocate:default_base_constructor") != null) {
        classDirectorDefaultConstructor(n);
      }
    }

    return SWIG_OK;
  }

  /* ----------------------------------------------------------------------
   * Language::classDirectorMethods()
   * ---------------------------------------------------------------------- */

  public virtual int classDirectorMethods(Node n) {
    Node vtable = Getattr(n, "vtable");

    int len = Len(vtable);
    for (int i = 0; i < len; i++) {
      Node item = Getitem(vtable, i);
      String method = Getattr(item, "methodNode");
      String fqdname = Getattr(item, "fqdname");
      if (GetFlag(method, "feature:nodirector") || GetFlag(method, "final"))
        continue;

      String wrn = Getattr(method, "feature:warnfilter");
      if (wrn != null)
        Swig_warnfilter(wrn, 1);

      String type = Getattr(method, "nodeType");
      if (Cmp(type, "destructor") == 0) {
        classDirectorDestructor(method);
      } else {
        Swig_require("classDirectorMethods", method, "*type", NIL);
        System.Diagnostics.Trace.Assert(Getattr(method, "returntype") != null); // C: assert(Getattr(method, "returntype"))
        Setattr(method, "type", Getattr(method, "returntype"));
        if (classDirectorMethod(method, n, fqdname) == SWIG_OK)
          SetFlag(item, "director");
        Swig_restore(method);
      }
      if (wrn != null)
        Swig_warnfilter(wrn, 0);
    }

    return SWIG_OK;
  }

  /* ----------------------------------------------------------------------
   * Language::classDirectorInit()
   * ---------------------------------------------------------------------- */

  public virtual int classDirectorInit(Node n) {
    return SWIG_OK;
  }

  /* ----------------------------------------------------------------------
   * Language::classDirectorDestructor()
   * ---------------------------------------------------------------------- */

  public virtual int classDirectorDestructor(Node n) {
    /*
       Always emit the virtual destructor in the declaration and in the
       compilation unit.  Being explicit here can't make any damage, and
       can solve some nasty C++ compiler problems.
     */
    File f_directors = Swig_filebyname("director");
    File f_directors_h = Swig_filebyname("director_h");
    if (Getattr(n, "noexcept") != null) {
      Printf(f_directors_h, "    virtual ~%s() noexcept;\n", DirectorClassName);
      Printf(f_directors, "%s::~%s() noexcept {\n}\n\n", DirectorClassName, DirectorClassName);
    } else if (Getattr(n, "throw") != null) {
      Printf(f_directors_h, "    virtual ~%s() throw();\n", DirectorClassName);
      Printf(f_directors, "%s::~%s() throw() {\n}\n\n", DirectorClassName, DirectorClassName);
    } else {
      Printf(f_directors_h, "    virtual ~%s();\n", DirectorClassName);
      Printf(f_directors, "%s::~%s() {\n}\n\n", DirectorClassName, DirectorClassName);
    }
    return SWIG_OK;
  }

  /* ----------------------------------------------------------------------
   * Language::classDirectorEnd()
   * ---------------------------------------------------------------------- */

  public virtual int classDirectorEnd(Node n) {
    return SWIG_OK;
  }

  /* ----------------------------------------------------------------------
   * Language::classDirector()
   * ---------------------------------------------------------------------- */

  public virtual int classDirector(Node n) {
    Node module = Getattr(n, "module");
    String classtype = Getattr(n, "classtype");
    Hash directormap = null;
    if (module != null) {
      directormap = Getattr(module, "wrap:directormap");
      if (directormap == null) {
        directormap = NewHash();
        Setattr(module, "wrap:directormap", directormap);
      }
    }
    List vtable = NewList();
    int virtual_destructor = 0;
    unrollVirtualMethods(n, n, vtable, ref virtual_destructor);

    // Emit all the using base::member statements for non virtual members (allprotected mode)
    Node ni;
    String using_protected_members_code = NewString("");
    for (ni = Getattr(n, "firstChild"); ni != null; ni = nextSibling(ni)) {
      String nt = nodeType(ni);
      if (Cmp(nt, "destructor") == 0 && GetFlag(ni, "final")) {
        String classtype_final = Getattr(n, "classtype");
        String wrnfilter = SWIG_WARN_NODE_BEGIN(ni);
        Swig_warning(
          WARN_LANG_DIRECTOR_FINAL, input_file, line_number, "Destructor %s is final, %s cannot be a director class.\n", Swig_name_decl(ni), classtype_final);
        SWIG_WARN_NODE_END(wrnfilter);
        SetFlag(n, "feature:nodirector");
        Delete(vtable);
        Delete(using_protected_members_code);
        return SWIG_OK;
      }
      Node nn = ni;
      bool cdeclaration = Equal(nt, "cdecl");
      if (!cdeclaration && Equal(nt, "using")) {
        nn = Getattr(ni, "firstChild");
        cdeclaration = nn != null && Equal(nodeType(nn), "cdecl") ? true : false;
      }
      if (cdeclaration && !GetFlag(nn, "feature:ignore")) {
        if (isNonVirtualProtectedAccess(nn)) {
          Node overloaded = Getattr(nn, "sym:overloaded");
          // emit the using base::member statement (but only once if the method is overloaded)
          if (overloaded == null || (overloaded != null && (overloaded == nn)))
            Printf(using_protected_members_code, "    using %s::%s;\n", SwigType_namestr(ClassName), Getattr(nn, "name"));
        }
      }
    }

    if (virtual_destructor != 0 || Len(vtable) > 0) {
      if (virtual_destructor == 0) {
        Swig_warning(WARN_LANG_DIRECTOR_VDESTRUCT, input_file, line_number, "Director base class %s has no virtual destructor.\n", classtype);
      }

      Setattr(n, "vtable", vtable);
      if (directormap != null) {
        Setattr(directormap, classtype, n);
      }
      classDirectorInit(n);
      classDirectorConstructors(n);
      classDirectorMethods(n);

      File f_directors_h = Swig_filebyname("director_h");
      Printv(f_directors_h, using_protected_members_code, NIL);

      classDirectorEnd(n);
    }
    Delete(vtable);
    Delete(using_protected_members_code);
    return SWIG_OK;
  }

  /* ----------------------------------------------------------------------
   * Language::classDeclaration()
   * ---------------------------------------------------------------------- */

  public override int classDeclaration(Node n) {
    String ochildren = Getattr(n, "feature:onlychildren");
    if (ochildren != null) {
      Setattr(n, "feature:emitonlychildren", ochildren);
      emit_children(n);
      Delattr(n, "feature:emitonlychildren");
      SetFlag(n, "feature:ignore");
      return SWIG_NOWRAP;
    }

    // save class local variables for nested classes support
    int oldInClass = InClass;
    String oldClassType = ClassType;
    String oldClassPrefix = ClassPrefix;
    String oldEnumClassPrefix = EnumClassPrefix;
    String oldClassName = ClassName;
    String oldDirectorClassName = DirectorClassName;
    String oldNSpace = NSpace;
    Node oldCurrentClass = CurrentClass;
    int dir = 0;

    String kind = Getattr(n, "kind");
    String name = Getattr(n, "name");
    String tdname = Getattr(n, "tdname");
    String unnamed = Getattr(n, "unnamed");
    String symname = Getattr(n, "sym:name");

    int strip = CPlusPlus != 0 ? 1 : (unnamed != null && tdname != null) ? 1 : 0;

    if (cplus_mode != AccessMode.PUBLIC)
      return SWIG_NOWRAP;
    if (name == null) {
      Swig_warning(WARN_LANG_CLASS_UNNAMED, input_file, line_number, "Can't generate wrappers for unnamed struct/class.\n");
      return SWIG_NOWRAP;
    }

    /* Check symbol name for template.   If not renamed. Issue a warning */
    if (!validIdentifier(symname)) {
      Swig_warning(WARN_LANG_IDENTIFIER, input_file, line_number, "Can't wrap class %s unless renamed to a valid identifier.\n", SwigType_namestr(symname));
      return SWIG_NOWRAP;
    }
    AccessMode oldAccessMode = cplus_mode;
    Node outerClass = Getattr(n, "nested:outer");
    if (outerClass != null && oldAccessMode != AccessMode.PUBLIC)
      return SWIG_NOWRAP;
    ClassName = Copy(name);
    ClassPrefix = Copy(symname);
    if (Cmp(kind, "class") == 0) {
      cplus_mode = AccessMode.PRIVATE;
    } else {
      cplus_mode = AccessMode.PUBLIC;
    }
    for (; outerClass != null; outerClass = Getattr(outerClass, "nested:outer")) {
      Push(ClassPrefix, "_");
      Push(ClassPrefix, Getattr(outerClass, "sym:name"));
    }
    EnumClassPrefix = Copy(ClassPrefix);
    if (strip != 0) {
      ClassType = Copy(name);
    } else {
      ClassType = NewStringf("%s %s", kind, name);
    }
    Setattr(n, "classtypeobj", Copy(ClassType));
    Setattr(n, "classtype", SwigType_namestr(ClassType));

    InClass = 1;
    CurrentClass = n;
    NSpace = Getattr(n, "sym:nspace");
    int oldAbstract = Abstract;

    /* Call classHandler() here */
    if (ImportMode == 0) {
      if (Swig_directors_enabled()) {
        int ndir = GetFlag(n, "feature:director") ? 1 : 0;
        int nndir = GetFlag(n, "feature:nodirector") ? 1 : 0;
        /* 'nodirector' has precedence over 'director' */
        dir = (ndir != 0 || nndir != 0) ? (ndir != 0 && nndir == 0 ? 1 : 0) : 0;
      }

      if (dir != 0) {
        DirectorClassName = directorClassName(n);
        classDirector(n);
      }

      /* check for abstract after resolving directors */
      Abstract = abstractClassTest(n) ? 1 : 0;
      classHandler(n);
    } else {
      Abstract = abstractClassTest(n) ? 1 : 0;
      Language_classHandler(n);
    }

    Abstract = oldAbstract;
    cplus_mode = oldAccessMode;
    NSpace = oldNSpace;
    InClass = oldInClass;
    CurrentClass = oldCurrentClass;
    Delete(ClassType);
    ClassType = oldClassType;
    Delete(EnumClassPrefix);
    EnumClassPrefix = oldEnumClassPrefix;
    Delete(ClassPrefix);
    ClassPrefix = oldClassPrefix;
    Delete(ClassName);
    ClassName = oldClassName;
    if (dir != 0) {
      Delete(DirectorClassName);
    }
    DirectorClassName = oldDirectorClassName;
    return SWIG_OK;
  }

  /* ----------------------------------------------------------------------
   * Language::classHandler()
   * ---------------------------------------------------------------------- */

  public virtual int classHandler(Node n) {
    return Language_classHandler(n);
  }

  // C++ calls Language::classHandler non-virtually. C# needs a separate function for this.
  private int Language_classHandler(Node n) {
    using var oldExtend = new SaveValue<int>(ref Extend);
    if (Getattr(n, "template") != null)
      Extend = 0;
    bool hasDirector = Swig_directorclass(n);

    /* Emit all of the class members */
    emit_children(n);

    /* Look for smart pointer handling */
    if (Getattr(n, "allocate:smartpointer") != null) {
      List methods = Getattr(n, "allocate:smartpointer");
      cplus_mode = AccessMode.PUBLIC;
      SmartPointer = CWRAP_SMART_POINTER;
      if (Getattr(n, "allocate:smartpointerconst") != null && Getattr(n, "allocate:smartpointermutable") != null) {
        SmartPointer |= CWRAP_SMART_POINTER_OVERLOAD;
      }
      Iterator c;
      for (c = First(methods); c.item != null; c = Next(c)) {
        emit_one(c.item);
      }
      SmartPointer = 0;
    }

    cplus_mode = AccessMode.PUBLIC;

    /* emit director disown method */
    if (hasDirector) {
      classDirectorDisown(n);

      /* Emit additional protected virtual methods - only needed if the language module
       * codes logic in the C++ layer instead of the director proxy class method - primarily
       * to catch public use of protected methods by the scripting languages. */
      if (dirprot_mode() && extraDirectorProtectedCPPMethodsRequired()) {
        Node vtable = Getattr(n, "vtable");
        String symname = Getattr(n, "sym:name");
        using var old_mode = new SaveValue<AccessMode>(ref cplus_mode);
        cplus_mode = AccessMode.PROTECTED;
        int len = Len(vtable);
        for (int i = 0; i < len; i++) {
          Node item = Getitem(vtable, i);
          Node method = Getattr(item, "methodNode");
          SwigType type = Getattr(method, "nodeType");
          if (Strcmp(type, "cdecl") != 0)
            continue;
          if (GetFlag(method, "feature:ignore"))
            continue;
          String methodname = Getattr(method, "sym:name");
          String wrapname = NewStringf("%s_%s", symname, methodname);
          if (symbolLookup(wrapname, "") == null && (!is_public(method))) {
            Node m = Copy(method);
            Setattr(m, "director", "1");
            Setattr(m, "parentNode", n);
            /*
             * There is a bug that needs fixing still...
             * This area of code is creating methods which have not been overridden in a derived class (director methods that are protected in the base)
             * If the method is overloaded, then Swig_overload_dispatch() incorrectly generates a call to the base wrapper, _wrap_xxx method
             * See director_protected_overloaded.i - Possibly sym:overname needs correcting here.
            Printf(stdout, "new method: %s::%s(%s)\n", Getattr(parentNode(m), "name"), Getattr(m, "name"), ParmList_str_defaultargs(Getattr(m, "parms")));
            */
            cDeclaration(m);
            Delete(m);
          }
          Delete(wrapname);
        }
      }
    }

    return SWIG_OK;
  }

  /* ----------------------------------------------------------------------
   * Language::classforwardDeclaration()
   * ---------------------------------------------------------------------- */

  public override int classforwardDeclaration(Node n) {
    return SWIG_OK;
  }

  /* ----------------------------------------------------------------------
   * Language::constructorDeclaration()
   * ---------------------------------------------------------------------- */
  public override int constructorDeclaration(Node n) {
    String name = Getattr(n, "name");
    String symname = Getattr(n, "sym:name");

    if (symname == null)
      return SWIG_NOWRAP;
    if (CurrentClass == null)
      return SWIG_NOWRAP;
    if (ImportMode != 0)
      return SWIG_NOWRAP;

    if (Extend != 0) {
      /* extend default constructor can be safely ignored if there is already one */
      int num_required = ParmList_numrequired(Getattr(n, "parms"));
      if ((num_required == 0) && Getattr(CurrentClass, "has_default_constructor") != null) {
        return SWIG_NOWRAP;
      }
      if ((num_required == 1) && Getattr(CurrentClass, "has_copy_constructor") != null) {
        String ccdecl = Getattr(CurrentClass, "copy_constructor_decl");
        if (ccdecl != null && (Strcmp(ccdecl, Getattr(n, "decl")) == 0)) {
          return SWIG_NOWRAP;
        }
      }
    }

    /* clean protected overloaded constructors, in case they are not needed anymore */
    Node over = Swig_symbol_isoverloaded(n);
    if (over != null && Getattr(CurrentClass, "sym:cleanconstructor") == null) {
      bool dirclass = Swig_directorclass(CurrentClass);
      Node nn = over;
      while (nn != null) {
        if (!is_public(nn)) {
          if (!dirclass || !need_nonpublic_ctor(nn)) {
            SetFlag(nn, "feature:ignore");
          }
        }
        nn = Getattr(nn, "sym:nextSibling");
      }
      clean_overloaded(over);
      Setattr(CurrentClass, "sym:cleanconstructor", "1");
    }

    if (!is_public(n)) {
      /* check only for director classes */
      if (!Swig_directorclass(CurrentClass) || !need_nonpublic_ctor(n))
        return SWIG_NOWRAP;
    }

    // Name adjustment of constructor when a class has been renamed with %rename
    Swig_save("constructorDeclaration", n, "sym:name", NIL);

    {
      String @base = Swig_scopename_last(name);
      // Note that it is possible for the constructor to have a different name to the class name in
      // some target languages, where it is wrapped as a factory type function instead of a constructor.
      if (Equal(@base, symname) && !Equal(symname, ClassPrefix)) {
        // Adjust name, except when the constructor's name comes from a templated constructor,
        // where the name passed to %template is used instead.
        if (Getattr(n, "template") == null)
          Setattr(n, "sym:name", ClassPrefix);
      }
      Delete(@base);
    }

    /* Only create a constructor if the class is not abstract */
    if (Abstract == 0) {
        over = Swig_symbol_isoverloaded(n);
      if (over != null)
        over = first_nontemplate(over);
      if ((over != null) && (overloading == 0)) {
        /* If the symbol is overloaded.  We check to see if it is a copy constructor.  If so,
           we invoke copyconstructorHandler() as a special case. */
        if (Getattr(n, "copy_constructor") != null && (Getattr(CurrentClass, "has_copy_constructor") == null)) {
          copyconstructorHandler(n);
          Setattr(CurrentClass, "has_copy_constructor", "1");
        } else {
          if (Getattr(over, "copy_constructor") != null)
            over = Getattr(over, "sym:nextSibling");
          if (over != n) {
            Swig_warning(WARN_LANG_OVERLOAD_CONSTRUCT, input_file, line_number, "Overloaded constructor ignored.  %s\n", Swig_name_decl(n));
            Swig_warning(WARN_LANG_OVERLOAD_CONSTRUCT, Getfile(over), Getline(over), "Previous declaration is %s\n", Swig_name_decl(over));
          } else {
            constructorHandler(n);
          }
        }
      } else {
        String expected_name = ClassName;
        String scope = Swig_scopename_check(ClassName) ? Swig_scopename_prefix(ClassName) : null;
        String actual_name = scope != null ? NewStringf("%s::%s", scope, name) : NewString(name);
        Delete(scope);
        if (!Equal(actual_name, expected_name) && !SwigType_istemplate(expected_name) && !SwigType_istemplate(actual_name)) {
          // Checking templates is skipped but they ought to be checked... they are just somewhat more tricky to check correctly
          bool illegal_name = true;
          if (Extend != 0) {
            // Check for typedef names used as a constructor name in %extend. This is deprecated except for anonymous
            // typedef structs which have had their symbol names adjusted to the typedef name in the parser.
            SwigType name_resolved = SwigType_typedef_resolve_all(actual_name);
            SwigType expected_name_resolved = SwigType_typedef_resolve_all(expected_name);

            if (CPlusPlus == 0) {
              if (Strncmp(name_resolved, "struct ", 7) == 0)
                Replace(name_resolved, "struct ", "", DOH_REPLACE_FIRST);
              else if (Strncmp(name_resolved, "union ", 6) == 0)
                Replace(name_resolved, "union ", "", DOH_REPLACE_FIRST);
            }

            illegal_name = !Equal(name_resolved, expected_name_resolved);
            if (!illegal_name)
              Swig_warning(WARN_LANG_EXTEND_CONSTRUCTOR,
                           input_file,
                           line_number,
                           "Use of an illegal constructor name '%s' in %%extend is deprecated, the constructor name should be '%s'.\n",
                           SwigType_str(Swig_scopename_last(actual_name), null),
                           SwigType_str(Swig_scopename_last(expected_name), null));
            Delete(name_resolved);
            Delete(expected_name_resolved);
          }
          if (illegal_name) {
            Swig_warning(WARN_LANG_RETURN_TYPE, input_file, line_number, "Function %s must have a return type. Ignored.\n", Swig_name_decl(n));
            Swig_restore(n);
            return SWIG_NOWRAP;
          }
        }
        constructorHandler(n);
      }
    }

    Swig_restore(n);
    return SWIG_OK;
  }
}

/* ----------------------------------------------------------------------
 * get_director_ctor_code()
 * ---------------------------------------------------------------------- */

public static partial class lang_cxx {
  internal static String get_director_ctor_code(Node n, String director_ctor_code, String director_prot_ctor_code, ref List abstracts) {
    String director_ctor = director_ctor_code;
    bool use_director = Swig_directorclass(n);
    if (use_director) {
      Node pn = Swig_methodclass(n);
      abstracts = Getattr(pn, "abstracts");
      if (director_prot_ctor_code != null) {
        bool is_notabstract = GetFlag(pn, "feature:notabstract");
        bool is_abstract = abstracts != null && !is_notabstract;
        if (is_protected(n) || is_abstract) {
          director_ctor = director_prot_ctor_code;
          abstracts = Copy(abstracts);
          Delattr(pn, "abstracts");
        } else {
          if (is_notabstract) {
            abstracts = Copy(abstracts);
            Delattr(pn, "abstracts");
          } else {
            abstracts = null;
          }
        }
      }
    }
    return director_ctor;
  }
}

public partial class Language {
  /* ----------------------------------------------------------------------
   * Language::constructorHandler()
   * ---------------------------------------------------------------------- */

  public virtual int constructorHandler(Node n) {
    Swig_require("constructorHandler", n, "?name", "*sym:name", "?type", "?parms", NIL);
    String symname = Getattr(n, "sym:name");
    String mrename = Swig_name_construct(NSpace, symname);
    String nodeType = Getattr(n, "nodeType");
    bool constructor = Cmp(nodeType, "constructor") == 0;
    List abstracts = null;
    String director_ctor = get_director_ctor_code(n, director_ctor_code, director_prot_ctor_code, ref abstracts);
    if (!constructor) {
      /* if not originally a constructor, still handle it as one */
      Setattr(n, "handled_as_constructor", "1");
    }

    int extendmember = GetFlag(n, "isextendmember") ? Extend : 0;
    int flags = Getattr(n, "template") != null ? extendmember : Extend;
    Swig_ConstructorToFunction(n, NSpace, ClassType, none_comparison, director_ctor, CPlusPlus, flags, DirectorClassName);
    Setattr(n, "sym:name", mrename);
    functionWrapper(n);
    Delete(mrename);
    Swig_restore(n);
    if (abstracts != null)
      Setattr(Swig_methodclass(n), "abstracts", abstracts);
    return SWIG_OK;
  }

  /* ----------------------------------------------------------------------
   * Language::copyconstructorHandler()
   * ---------------------------------------------------------------------- */

  public virtual int copyconstructorHandler(Node n) {
    Swig_require("copyconstructorHandler", n, "?name", "*sym:name", "?type", "?parms", NIL);
    String symname = Getattr(n, "sym:name");
    String mrename = Swig_name_copyconstructor(NSpace, symname);
    List abstracts = null;
    String director_ctor = get_director_ctor_code(n, director_ctor_code, director_prot_ctor_code, ref abstracts);
    Swig_ConstructorToFunction(n, NSpace, ClassType, none_comparison, director_ctor, CPlusPlus, Getattr(n, "template") != null ? 0 : Extend, DirectorClassName);
    Setattr(n, "sym:name", mrename);
    functionWrapper(n);
    Delete(mrename);
    Swig_restore(n);
    if (abstracts != null)
      Setattr(Swig_methodclass(n), "abstracts", abstracts);
    return SWIG_OK;
  }

  /* ----------------------------------------------------------------------
   * Language::destructorDeclaration()
   * ---------------------------------------------------------------------- */

  public override int destructorDeclaration(Node n) {

    if (CurrentClass == null)
      return SWIG_NOWRAP;
    if (cplus_mode != AccessMode.PUBLIC && Getattr(CurrentClass, "feature:unref") == null)
      return SWIG_NOWRAP;
    if (ImportMode != 0)
      return SWIG_NOWRAP;

    Swig_save("destructorDeclaration", n, "name", "sym:name", NIL);

    string c = GetChar(n, "sym:name");
    if (c != null && c.StartsWith('~')) {
      Setattr(n, "sym:name", c.Substring(1));
    }

    String name = Getattr(n, "name");
    String symname = Getattr(n, "sym:name");

    if ((Strcmp(name, symname) == 0) || (Strcmp(symname, ClassPrefix) != 0)) {
      Setattr(n, "sym:name", ClassPrefix);
    }

    Doh nprefix = null;
    Doh nlast = null;
    String tprefix;
    Swig_scopename_split(ClassName, out nprefix, out nlast);
    tprefix = SwigType_templateprefix(nlast);
    String expected_name = NewStringf("~%s", tprefix);

    String actual_name = Copy(name);
    if (!Equal(actual_name, expected_name) && !(Getattr(n, "template") != null)) {
      bool illegal_name = true;
      if (Extend != 0) {
        // Check for typedef names used as a destructor name in %extend. This is deprecated except for anonymous
        // typedef structs which have had their symbol names adjusted to the typedef name in the parser.
        Replace(actual_name, "~", "", DOH_REPLACE_FIRST);
        Replace(expected_name, "~", "", DOH_REPLACE_FIRST);
        if (Len(nprefix) > 0) {
          String old_actual_name = actual_name;
          String old_expected_name = expected_name;
          actual_name = NewStringf("%s::%s", nprefix, actual_name);
          expected_name = NewStringf("%s::%s", nprefix, expected_name);
          Delete(old_expected_name);
          Delete(old_actual_name);
        }
        SwigType name_resolved = SwigType_typedef_resolve_all(actual_name);
        SwigType expected_name_resolved = SwigType_typedef_resolve_all(expected_name);

        if (CPlusPlus == 0) {
          if (Strncmp(name_resolved, "struct ", 7) == 0)
            Replace(name_resolved, "struct ", "", DOH_REPLACE_FIRST);
          else if (Strncmp(name_resolved, "union ", 6) == 0)
            Replace(name_resolved, "union ", "", DOH_REPLACE_FIRST);
        }

        illegal_name = !Equal(name_resolved, expected_name_resolved);
        if (!illegal_name)
          Swig_warning(WARN_LANG_EXTEND_DESTRUCTOR,
                       input_file,
                       line_number,
                       "Use of an illegal destructor name '%s' in %%extend is deprecated, the destructor name should be '%s'.\n",
                       SwigType_str(Swig_scopename_last(actual_name), null),
                       SwigType_str(Swig_scopename_last(expected_name), null));
        Delete(name_resolved);
        Delete(expected_name_resolved);
      }

      if (illegal_name) {
        Swig_warning(WARN_LANG_ILLEGAL_DESTRUCTOR, input_file, line_number, "Illegal destructor name %s. Ignored.\n", Swig_name_decl(n));
        Swig_restore(n);
        Delete(tprefix);
        Delete(nlast);
        Delete(nprefix);
        Delete(expected_name);
        Delete(actual_name);
        return SWIG_NOWRAP;
      }
    }
    destructorHandler(n);

    Setattr(CurrentClass, "has_destructor", "1");
    Swig_restore(n);
    Delete(tprefix);
    Delete(nlast);
    Delete(nprefix);
    Delete(expected_name);
    Delete(actual_name);
    return SWIG_OK;
  }

  /* ----------------------------------------------------------------------
   * Language::destructorHandler()
   * ---------------------------------------------------------------------- */

  public virtual int destructorHandler(Node n) {
    Swig_require("destructorHandler", n, "?name", "*sym:name", NIL);
    Swig_save("destructorHandler", n, "type", "parms", NIL);

    String symname = Getattr(n, "sym:name");
    String mrename;
    string csymname = Char(symname);
    if (csymname.StartsWith('~'))
      csymname = csymname.Substring(1);

    mrename = Swig_name_destroy(NSpace, csymname);

    Swig_DestructorToFunction(n, NSpace, ClassType, CPlusPlus, Extend);
    Setattr(n, "sym:name", mrename);
    functionWrapper(n);
    Delete(mrename);
    Swig_restore(n);
    return SWIG_OK;
  }

  /* ----------------------------------------------------------------------
   * Language::accessDeclaration()
   * ---------------------------------------------------------------------- */

  public override int accessDeclaration(Node n) {
    cplus_mode = accessModeFromString(Getattr(n, "kind"));
    return SWIG_OK;
  }

  /* -----------------------------------------------------------------------------
   * Language::namespaceDeclaration()
   * ----------------------------------------------------------------------------- */

  public override int namespaceDeclaration(Node n) {
    if (Getattr(n, "alias") != null)
      return SWIG_OK;
    if (Getattr(n, "unnamed") != null)
      return SWIG_OK;
    emit_children(n);
    return SWIG_OK;
  }

  public virtual bool validIdentifier(String s) {
    for (int i = 0; At(s, i) != '\0'; i++) {
      if (!(isalnum(At(s, i)) || (At(s, i) == '_')))
        return false;
    }
    return true;
  }

  /* -----------------------------------------------------------------------------
   * Language::usingDeclaration()
   * ----------------------------------------------------------------------------- */

  public override int usingDeclaration(Node n) {
    if ((cplus_mode == AccessMode.PUBLIC) || (!is_public(n) && dirprot_mode())) {
      Node np = Copy(n);
      Node c;
      for (c = firstChild(np); c != null; c = nextSibling(c)) {
        /* it seems for some cases this is needed, like A* A::boo() */
        if (CurrentClass != null)
          Setattr(c, "parentNode", CurrentClass);
        emit_one(c);
      }
      Delete(np);
    }
    return SWIG_OK;
  }

  /* Stubs. Language modules need to implement these */

  /* ----------------------------------------------------------------------
   * Language::constantWrapper()
   * ---------------------------------------------------------------------- */

  public virtual int constantWrapper(Node n) {
    String name = Getattr(n, "sym:name");
    SwigType type = Getattr(n, "type");
    String value = Getattr(n, "value");
    String str = SwigType_str(type, name);
    Printf(stdout, "constantWrapper   : %s = %s\n", str, value);
    Delete(str);
    return SWIG_OK;
  }

  /* ----------------------------------------------------------------------
   * Language::variableWrapper()
   * ---------------------------------------------------------------------- */

  public virtual int variableWrapper(Node n) {
    Swig_require("variableWrapper", n, "*name", "*sym:name", "*type", "?parms", "?varset", "?varget", NIL);
    String symname = Getattr(n, "sym:name");
    SwigType type = Getattr(n, "type");
    String name = Getattr(n, "name");

    Delattr(n, "varset");
    Delattr(n, "varget");

    String newsymname = null;
    if (CurrentClass == null && EnumClassPrefix != null) {
      newsymname = Swig_name_member(null, EnumClassPrefix, symname);
      symname = newsymname;
    }

    /* If no way to set variables.  We simply create functions */
    bool assignable = !is_immutable(n);
    int flags = use_naturalvar_mode(n);
    if (!GetFlag(n, "wrappedasconstant"))
      flags = flags | Extend;

    if (assignable) {
      bool make_set_wrapper = true;
      String tm = Swig_typemap_lookup("globalin", n, name, null);

      Swig_VarsetToFunction(n, flags);
      String sname = Swig_name_set(NSpace, symname);
      Setattr(n, "sym:name", sname);
      Delete(sname);

      if (tm == null) {
        SwigType vartype = SwigType_remove_reference(Copy(type));
        if (SwigType_isarray(vartype)) {
          Swig_warning(WARN_TYPEMAP_VARIN_UNDEF, input_file, line_number, "Unable to set variable of type %s.\n", SwigType_str(type, null));
          make_set_wrapper = false;
        }
        Delete(vartype);
      } else {
        String pname0 = Swig_cparm_name(null, 0);
        Replace(tm, "$input", pname0, DOH_REPLACE_ANY);
        Setattr(n, "wrap:action", tm);
        Delete(tm);
        Delete(pname0);
      }
      if (make_set_wrapper) {
        Setattr(n, "varset", "1");
        functionWrapper(n);
      } else {
        SetFlag(n, "feature:immutable");
      }
      /* Restore parameters */
      Setattr(n, "sym:name", symname);
      Setattr(n, "type", type);
      Setattr(n, "name", name);
      Delattr(n, "varset");

      /* Delete all attached typemaps and typemap attributes */
      Iterator ki;
      for (ki = First(n); ki.key != null; ki = Next(ki)) {
        if (Strncmp(ki.key, "tmap:", 5) == 0)
          Delattr(n, ki.key);
      }
    }

    Swig_VargetToFunction(n, flags);
    String gname = Swig_name_get(NSpace, symname);
    Setattr(n, "sym:name", gname);
    Delete(gname);
    Setattr(n, "varget", "1");
    functionWrapper(n);
    Delattr(n, "varget");
    Swig_restore(n);
    Delete(newsymname);
    return SWIG_OK;
  }

  /* ----------------------------------------------------------------------
   * Language::functionWrapper()
   * ---------------------------------------------------------------------- */

  public virtual int functionWrapper(Node n) {
    String name = Getattr(n, "sym:name");
    SwigType type = Getattr(n, "type");
    ParmList parms = Getattr(n, "parms");

    Printf(stdout, "functionWrapper   : %s\n", SwigType_str(type, NewStringf("%s(%s)", name, ParmList_str_defaultargs(parms))));
    Printf(stdout, "           action : %s\n", Getattr(n, "wrap:action"));
    return SWIG_OK;
  }

  /* -----------------------------------------------------------------------------
   * Language::nativeWrapper()
   * ----------------------------------------------------------------------------- */

  public virtual int nativeWrapper(Node n) {
    return SWIG_OK;
  }

  /* -----------------------------------------------------------------------------
   * Language::addSymbol()
   *
   * Adds a symbol entry into the target language symbol tables.
   * Returns 1 if the symbol is added successfully.
   * Prints an error message and returns 0 if a conflict occurs.
   * The scope is optional for target languages and if supplied must be a fully
   * qualified scope and the symbol s must not contain any scope qualifiers.
   * ----------------------------------------------------------------------------- */

  public virtual bool addSymbol(String s, Node n, Doh scope) {
    // Printf( stdout, "addSymbol: %s %s %s:%d\n", s, scope, Getfile(n), Getline(n) );
    Shard.Symbol(s, scope);
    Hash symbols = symbolScopeLookup(scope);
    if (symbols == null) {
      symbols = symbolAddScope(scope);
    } else {
      Node c = Getattr(symbols, s);
      if (c != null && (c != n)) {
        if (scope != null && Len(scope) > 0)
          Swig_error(input_file, line_number, "'%s' is multiply defined in the generated target language module in scope '%s'.\n", s, scope);
        else
          Swig_error(input_file, line_number, "'%s' is multiply defined in the generated target language module.\n", s);
        Swig_error(Getfile(c), Getline(c), "Previous declaration of '%s'\n", s);
        Shard.Unsafe("a name clash");  // The class emits no members, thus SkipClass is not correct.
        return false;
      }
    }
    Setattr(symbols, s, n);
    return true;
  }

  /* -----------------------------------------------------------------------------
   * Language::addInterfaceSymbol()
   *
   * Adds a symbol entry into the target language symbol tables - for the interface
   * feature only.
   * Returns 1 if the symbol is added successfully.
   * The scope is as per addSymbol.
   * ----------------------------------------------------------------------------- */

  public virtual bool addInterfaceSymbol(String interface_name, Node n, Doh scope) {
    if (interface_name != null) {
      Node existing_symbol = symbolLookup(interface_name, scope);
      if (existing_symbol != null) {
        String proxy_class_name = Getattr(n, "sym:name");
        Swig_error(input_file,
                   line_number,
                   "The interface feature name '%s' for proxy class '%s' is already defined in the generated target language module in scope '%s'.\n",
                   interface_name,
                   proxy_class_name,
                   scope);
        Swig_error(Getfile(existing_symbol), Getline(existing_symbol), "Previous declaration of '%s'\n", interface_name);
        Shard.Unsafe("a name clash");
        return false;
      }
      if (!addSymbol(interface_name, n, scope))
        return false;
    }
    return true;
  }
}

public partial class Language {
  private static Hash classLookup_classtypes;
  private static Hash enumLookup_enumtypes;


  /* -----------------------------------------------------------------------------
   * Language::symbolScopePseudoSymbolLookup()
   *
   * For every scope there is a special pseudo-symbol in the top scope (""). It
   * exists solely to detect name clashes. This pseudo symbol may contain a few properties,
   * but more could be added. This is also true for the top level scope ("").
   * It contains a pseudo symbol with name "" (empty). Pseudo symbol contains the
   * following properties:
   *   sym:scope = "1" - a flag that this is a scope pseudo symbol
   *
   * Pseudo symbols are a Hash*, not a Node*.
   * There is no difference from symbolLookup() method except for signature
   * and return type.
   * ----------------------------------------------------------------------------- */
  public virtual Hash symbolScopePseudoSymbolLookup(Doh scope) {
    /* Getting top scope */
    String top_scope = "";
    Hash symbols = Getattr(symtabs, top_scope);
    return Getattr(symbols, scope);
  }

  /* -----------------------------------------------------------------------------
   * Language::dumpSymbols()
   * ----------------------------------------------------------------------------- */

  public virtual void dumpSymbols() {
    Printf(stdout, "LANGUAGE SYMBOLS start  =======================================\n");

    Node table = symtabs;
    Iterator ki = First(table);
    while (ki.key != null) {
      String k = ki.key;
      Printf(stdout, "===================================================\n");
      Printf(stdout, "%s -\n", k);
      {
        Symtab symtab = Getattr(table, k);
        Iterator it = First(symtab);
        while (it.key != null) {
          String symname = it.key;
          Printf(stdout, "  %s\n", symname);
          // Printf(stdout, "  %s (%s:%d)\n", symname, Getfile(it.item), Getline(it.item));
          it = Next(it);
        }
      }
      ki = Next(ki);
    }

    Printf(stdout, "LANGUAGE SYMBOLS finish =======================================\n");
  }

  /* -----------------------------------------------------------------------------
   * Language::symbolLookup()
   * ----------------------------------------------------------------------------- */

  public virtual Node symbolLookup(String s, Doh scope) {
    Shard.Symbol(s, scope);
    Hash symbols = Getattr(symtabs, scope != null ? scope : "");
    if (symbols == null) {
      return null;
    }
    return Getattr(symbols, s);
  }

  /* -----------------------------------------------------------------------------
   * Language::classLookup()
   *
   * Tries to locate a class from a type definition
   * ----------------------------------------------------------------------------- */

  public static Node classLookup(SwigType s) {
    Node n = null;

    /* Look in hash of cached values */
    n = classLookup_classtypes != null ? Getattr(classLookup_classtypes, s) : null;
    if (n == null) {
      Symtab stab = null;
      SwigType ty1 = SwigType_typedef_resolve_all(s);
      SwigType ty2 = SwigType_strip_qualifiers(ty1);

      String @base = SwigType_base(ty2);

      Replaceall(@base, "class ", "");
      Replaceall(@base, "struct ", "");
      Replaceall(@base, "union ", "");

      if (Char(@base).StartsWith("::", StringComparison.Ordinal)) {
        String oldbase = @base;
        @base = NewString(Char(@base).Substring(2));
        Delete(oldbase);
      }

      String prefix = SwigType_prefix(ty2);

      /* Do a symbol table search on the base type */
      while (n == null) {
        Hash nstab;
        n = Swig_symbol_clookup(@base, stab);
        if (n == null)
          break;
        if (Strcmp(nodeType(n), "class") == 0)
          break;
        Node sibling = n;
        while (sibling != null) {
          sibling = Getattr(sibling, "csym:nextSibling");
          if (sibling != null && Strcmp(nodeType(sibling), "class") == 0)
            break;
        }
        if (sibling != null)
          break;
        n = parentNode(n);
        if (n == null)
          break;
        nstab = Getattr(n, "sym:symtab");
        n = null;
        if ((nstab == null) || (nstab == stab)) {
          break;
        }
        stab = nstab;
      }
      if (n != null) {
        /* Found a match.  Look at the prefix.  We only allow
           the cases where we want a proxy class for the particular type */
        bool acceptable_prefix = (Len(prefix) == 0) ||                        // simple type (pass by value)
                                 (Strcmp(prefix, "p.") == 0) ||               // pointer
                                 (Strcmp(prefix, "r.") == 0) ||               // reference
                                 (Strcmp(prefix, "z.") == 0) ||               // rvalue reference
                                 SwigType_prefix_is_simple_1D_array(prefix);  // Simple 1D array (not arrays of pointers/references)
        // Also accept a pointer passed by const reference, which the 'SWIGTYPE *const&' typemaps wrap as the class. Any other
        // reference to a pointer, such as 'Foo *&' or 'Foo *const volatile &', is wrapped by the 'SWIGTYPE &' typemaps instead.
        if (!acceptable_prefix && (Strcmp(prefix, "r.p.") == 0) && SwigType_isreference(ty1)) {
          SwigType referred = SwigType_del_reference(Copy(ty1));
          SwigType const_pointer = SwigType_add_qualifier(SwigType_remove_qualifier(Copy(referred)), "const");
          acceptable_prefix = Equal(referred, const_pointer);
          Delete(const_pointer);
          Delete(referred);
        }
        if (acceptable_prefix) {
          SwigType cs = Copy(s);
          if (classLookup_classtypes == null)
            classLookup_classtypes = NewHash();
          Setattr(classLookup_classtypes, cs, n);
          Delete(cs);
        } else {
          n = null;
        }
      }
      Delete(prefix);
      Delete(@base);
      Delete(ty2);
      Delete(ty1);
    }
    if (n != null && (GetFlag(n, "feature:ignore") || Getattr(n, "feature:onlychildren") != null)) {
      n = null;
    }

    return n;
  }

  /* -----------------------------------------------------------------------------
   * Language::enumLookup()
   *
   * Finds and returns the Node containing the enum declaration for the (enum)
   * type passed in.
   * ----------------------------------------------------------------------------- */

  public static Node enumLookup(SwigType s) {
    Node n = null;

    /* Look in hash of cached values */
    n = enumLookup_enumtypes != null ? Getattr(enumLookup_enumtypes, s) : null;
    if (n == null) {
      Symtab stab = null;
      SwigType lt = SwigType_ltype(s);
      SwigType ty1 = SwigType_typedef_resolve_all(lt);
      SwigType ty2 = SwigType_strip_qualifiers(ty1);

      String @base = SwigType_base(ty2);

      Replaceall(@base, "enum ", "");
      String prefix = SwigType_prefix(ty2);

      if (Char(@base).StartsWith("::", StringComparison.Ordinal)) {
        String oldbase = @base;
        @base = NewString(Char(@base).Substring(2));
        Delete(oldbase);
      }

      /* Look for type in symbol table */
      while (n == null) {
        Hash nstab;
        n = Swig_symbol_clookup(@base, stab);
        if (n == null)
          break;
        if (Equal(nodeType(n), "enum"))
          break;
        if (Equal(nodeType(n), "enumforward") && GetFlag(n, "enumMissing"))
          break;
        n = parentNode(n);
        if (n == null)
          break;
        nstab = Getattr(n, "sym:symtab");
        n = null;
        if ((nstab == null) || (nstab == stab)) {
          break;
        }
        stab = nstab;
      }
      if (n != null) {
        /* Found a match.  Look at the prefix.  We only allow simple types. */
        if (Len(prefix) == 0) { /* Simple type */
          if (enumLookup_enumtypes == null)
            enumLookup_enumtypes = NewHash();
          Setattr(enumLookup_enumtypes, Copy(s), n);
        } else {
          n = null;
        }
      }
      Delete(prefix);
      Delete(@base);
      Delete(ty2);
      Delete(ty1);
      Delete(lt);
    }
    if (n != null && (GetFlag(n, "feature:ignore"))) {
      n = null;
    }

    return n;
  }


  /* -----------------------------------------------------------------------------
   * Language::allow_multiple_input()
   * ----------------------------------------------------------------------------- */

  protected void allow_multiple_input(int val = 1) {
    multiinput = val;
  }

  /* -----------------------------------------------------------------------------
   * Language::enable_cplus_runtime_mode()
   * ----------------------------------------------------------------------------- */

  public void enable_cplus_runtime_mode() {
    cplus_runtime = 1;
  }

  /* -----------------------------------------------------------------------------
   * Language::cplus_runtime_mode()
   * ----------------------------------------------------------------------------- */

  public bool cplus_runtime_mode() {
    return cplus_runtime != 0;
  }


  /* -----------------------------------------------------------------------------
   * Language::allow_directors()
   * ----------------------------------------------------------------------------- */

  public void allow_directors(int val = 1) {
    directors_allowed = val;
  }

  /* -----------------------------------------------------------------------------
   * Language::allow_dirprot()
   * ----------------------------------------------------------------------------- */

  public void allow_dirprot(int val = 1) {
    director_protected_mode = val;
  }

  /* -----------------------------------------------------------------------------
   * Language::allow_allprotected()
   * ----------------------------------------------------------------------------- */

  public void allow_allprotected(int val = 0) {
    all_protected_mode = val;
  }

  /* -----------------------------------------------------------------------------
   * Language::dirprot_mode()
   * ----------------------------------------------------------------------------- */

  public bool dirprot_mode() {
    return Swig_directors_enabled() ? director_protected_mode != 0 : false;
  }

  /* -----------------------------------------------------------------------------
   * Language::need_nonpublic_ctor()
   * ----------------------------------------------------------------------------- */

  public bool need_nonpublic_ctor(Node n) {
    /*
       detects when a protected constructor is needed, which is always
       the case if 'dirprot' mode is used.  However, if that is not the
       case, we will try to strictly emit what is minimal to don't break
       the generated, while preserving compatibility with java, which
       always try to emit the default constructor.

       rules:

       - when dirprot mode is used, the protected constructors are
       always needed.

       - the protected default constructor is always needed.

       - if dirprot mode is not used, the protected constructors will be
       needed only if:

       - there is no any public constructor in the class, and
       - there is no protected default constructor

       In that case, all the declared protected constructors are
       needed since we don't know which one to pick up.

       Note: given all the complications here, I am always in favor to
       always enable 'dirprot', since is the C++ idea of protected
       members, and use %ignore for the method you don't want to add in
       the director class.
    */
    if (Swig_directors_enabled()) {
      if (is_protected(n)) {
        if (dirprot_mode()) {
          /* when using dirprot mode, the protected constructors are
             always needed */
          return true;
        } else {
          bool is_default_ctor = ParmList_numrequired(Getattr(n, "parms")) == 0;
          if (is_default_ctor) {
            /* the default protected constructor is always needed, for java compatibility */
            return true;
          } else {
            /* check if there is a public constructor */
            Node parent = Swig_methodclass(n);
            bool public_ctor = Getattr(parent, "allocate:default_constructor") != null || Getattr(parent, "allocate:public_constructor") != null;
            if (!public_ctor) {
              /* if not, the protected constructor will be needed only
                 if there is no protected default constructor declared */
              bool no_prot_default_ctor = Getattr(parent, "allocate:default_base_constructor") == null;
              return no_prot_default_ctor;
            }
          }
        }
      }
    }
    return false;
  }

  /* -----------------------------------------------------------------------------
   * Language::need_nonpublic_member()
   * ----------------------------------------------------------------------------- */
  public bool need_nonpublic_member(Node n) {
    if (Swig_directors_enabled() && DirectorClassName != null) {
      if (is_protected(n)) {
        if (dirprot_mode()) {
          /* when using dirprot mode, the protected members are always needed. */
          return true;
        } else {
          /* if the method is pure virtual, we need it. */
          bool pure_virtual = Cmp(Getattr(n, "value"), "0") == 0;
          return pure_virtual;
        }
      }
    }
    return false;
  }

  /* -----------------------------------------------------------------------------
   * Language::is_smart_pointer()
   * ----------------------------------------------------------------------------- */

  protected int is_smart_pointer() {
    return SmartPointer;
  }

  /* -----------------------------------------------------------------------------
   * Language::makeParameterName()
   *
   * Inputs:
   *   n - Node
   *   p - parameter node
   *   arg_num - parameter argument number
   *   setter  - set this flag when wrapping variables
   * Return:
   *   arg - a unique parameter name
   * ----------------------------------------------------------------------------- */
  protected virtual String makeParameterName(Node n, Parm p, int arg_num, bool setter = false) {

    String arg = null;
    String pn = Getattr(p, "name");

    // Check if parameter name is a duplicate.
    int count = 0;
    Parm first_duplicate_parm = null;
    ParmList plist = Getattr(n, "parms");
    while (plist != null) {
      if ((Cmp(pn, Getattr(plist, "name")) == 0)) {
        if (first_duplicate_parm == null)
          first_duplicate_parm = plist;
        count++;
      }
      plist = nextSibling(plist);
    }

    // If the parameter has no name at all or has a non-unique name, replace it with "argN".
    // On the assumption that p is pointer/element in plist, only replace the 2nd and subsequent duplicates
    if (pn == null || (count > 1 && p != first_duplicate_parm)) {
      arg = NewStringf("arg%d", arg_num);
    } else {
      // Otherwise, try to use the original C name, but modify it if necessary to avoid conflicting with the language keywords.
      arg = Swig_name_make(p, null, pn, null, null);
    }

    if (setter && Cmp(arg, "self") != 0) {
      // Some languages (C#) insist on calling the input variable "value" while
      // others (D, Java) could, in principle, use something different but this
      // would require more work, and so we just use "value" for them too.
      // For setters the parameter name sometimes includes C++ scope resolution which needs removing.
      Delete(arg);
      arg = NewString("value");
    }

    return arg;
  }

  /* -----------------------------------------------------------------------------
   * Language::()
   * ----------------------------------------------------------------------------- */

  protected bool isNonVirtualProtectedAccess(Node n) {
    // Ideally is_non_virtual_protected_access() would contain all this logic, see
    // comments therein about vtable.
    return DirectorClassName != null && is_non_virtual_protected_access(n);
  }

  /* -----------------------------------------------------------------------------
   * Language::extraDirectorProtectedCPPMethodsRequired()
   * ----------------------------------------------------------------------------- */

  protected virtual bool extraDirectorProtectedCPPMethodsRequired() {
    return true;
  }



  /* -----------------------------------------------------------------------------
   * Language::is_wrapping_class()
   * ----------------------------------------------------------------------------- */

  protected bool is_wrapping_class() {
    return InClass != 0;
  }

  /* -----------------------------------------------------------------------------
   * Language::getCurrentClass()
   * ----------------------------------------------------------------------------- */

  protected Node getCurrentClass() {
    return CurrentClass;
  }

  /* -----------------------------------------------------------------------------
   * Language::getNSpace()
   * ----------------------------------------------------------------------------- */

  protected String getNSpace() {
    return NSpace;
  }

  /* -----------------------------------------------------------------------------
   * Language::getClassName()
   * ----------------------------------------------------------------------------- */

  protected String getClassName() {
    return ClassName;
  }

  /* -----------------------------------------------------------------------------
   * Language::getClassPrefix()
   * ----------------------------------------------------------------------------- */

  protected String getClassPrefix() {
    return ClassPrefix;
  }

  /* -----------------------------------------------------------------------------
   * Language::getEnumClassPrefix()
   * ----------------------------------------------------------------------------- */

  protected String getEnumClassPrefix() {
    return EnumClassPrefix;
  }

  /* -----------------------------------------------------------------------------
   * Language::getClassType()
   * ----------------------------------------------------------------------------- */

  protected String getClassType() {
    return ClassType;
  }
}

public abstract partial class Dispatcher {
  /* -----------------------------------------------------------------------------
   * Dispatcher::abstractClassTest()
   * ----------------------------------------------------------------------------- */
  // #define SWIG_DEBUG
  protected bool abstractClassTest(Node n) {
    /* check for non public operator new */
    if (GetFlag(n, "feature:notabstract"))
      return false;
    if (Getattr(n, "allocate:nonew") != null)
      return true;

    // A class cannot be instantiated if one of its bases has a private destructor
    // Note that if the above does not hold the class can be instantiated if its own destructor is private
    List bases = Getattr(n, "bases");
    if (bases != null) {
      for (int i = 0; i < Len(bases); i++) {
        Node b = Getitem(bases, i);
        if (GetFlag(b, "allocate:private_destructor"))
          return true;
      }
    }

    /* now check for the rest */
    List abstracts = Getattr(n, "abstracts");
    if (abstracts == null)
      return false;
    int labs = Len(abstracts);
    // SWIG_DEBUG block omitted: SWIG_DEBUG is not defined in the C code.
    if (labs == 0)
      return false; /*strange, but need to be fixed */
    if (abstracts != null && !Swig_directors_enabled())
      return true;
    if (!GetFlag(n, "feature:director"))
      return true;

    Node dirabstract = null;
    Node vtable = Getattr(n, "vtable");
    if (vtable != null) {
      // SWIG_DEBUG block omitted: SWIG_DEBUG is not defined in the C code.
      for (int i = 0; i < labs; i++) {
        Node ni = Getitem(abstracts, i);
        String method_id = vtable_method_id(ni);
        if (method_id == null)
          continue;
        bool exists_item = false;
        int len = Len(vtable);
        for (int j = 0; j < len; j++) {
          Node item = Getitem(vtable, j);
          String check_item = Getattr(item, "vmid");
          if (Strcmp(method_id, check_item) == 0) {
            exists_item = true;
            break;
          }
        }
        // SWIG_DEBUG block omitted: SWIG_DEBUG is not defined in the C code.
        Delete(method_id);
        if (!exists_item) {
          dirabstract = ni;
          break;
        }
      }
      if (dirabstract != null) {
        if (is_public(dirabstract)) {
          Swig_warning(WARN_LANG_DIRECTOR_ABSTRACT,
                       Getfile(n),
                       Getline(n),
                       "Director class '%s' is abstract, abstract method '%s' is not accessible, maybe due to multiple inheritance or 'nodirector' feature\n",
                       SwigType_namestr(Getattr(n, "name")),
                       Getattr(dirabstract, "name"));
        } else {
          Swig_warning(WARN_LANG_DIRECTOR_ABSTRACT,
                       Getfile(n),
                       Getline(n),
                       "Director class '%s' is abstract, abstract method '%s' is private\n",
                       SwigType_namestr(Getattr(n, "name")),
                       Getattr(dirabstract, "name"));
        }
        return true;
      }
    } else {
      return true;
    }
    return false;
  }
}

public partial class Language {
  /* -----------------------------------------------------------------------------
   * Language::setSubclassInstanceCheck()
   * ----------------------------------------------------------------------------- */

  public void setSubclassInstanceCheck(String s) {
    none_comparison = s;
  }

  /* -----------------------------------------------------------------------------
   * Language::setOverloadResolutionTemplates()
   * ----------------------------------------------------------------------------- */

  public void setOverloadResolutionTemplates(String argc, String argv) {
    Delete(argc_template_string);
    argc_template_string = Copy(argc);
    Delete(argv_template_string);
    argv_template_string = Copy(argv);
  }

  /* -----------------------------------------------------------------------------
   * Language::is_immutable()
   * ----------------------------------------------------------------------------- */

  public virtual bool is_immutable(Node n) {
    return GetFlag(n, "feature:immutable");
  }

  /* -----------------------------------------------------------------------------
   * Language::runtimeCode()
   * ----------------------------------------------------------------------------- */

  public virtual String runtimeCode() {
    return NewString("");
  }

  /* -----------------------------------------------------------------------------
   * Language::defaultExternalRuntimeFilename()
   * ----------------------------------------------------------------------------- */

  public virtual String defaultExternalRuntimeFilename() {
    return null;
  }

  /* -----------------------------------------------------------------------------
   * Language::replaceSpecialVariables()
   *
   * Language modules should implement this if special variables are to be handled
   * correctly in the $typemap(...) special variable macro.
   * method - typemap method name
   * tm - string containing typemap contents
   * parm - a parameter describing the typemap type to be handled
   * ----------------------------------------------------------------------------- */
  public virtual void replaceSpecialVariables(String method, String tm, Parm parm) {
    // The C code casts the unused parameters to void. C# needs no such cast.
  }

  /* ----------------------------------------------------------------------
   * Language::composeOutputType()
   *
   * Compose the target language type for everything a wrapped function returns.
   * 'types' holds one type string per returned value in the order the values are
   * returned, as worked out by emit_output_summary(): the function return value
   * first when it survives, then one per matched 'argout' typemap.
   *
   * Only target languages that generate return type information, such as the Python
   * PEP 484 annotations, need to override this. An override provides full support for
   * 'argout' typemaps in the return type:
   *   - each value an 'argout' typemap adds is included in the type,
   *   - any number of values can be returned,
   *   - the values can be returned in any container.
   * The default implementation copes with a single returned value only.
   *
   * How the entries combine is language specific and follows whatever that
   * language's SWIG_AppendOutput builds. Python aggregates two or more values into
   * a list, so it composes "typing.List[typing.Union[...]]", while a language whose
   * helper builds a fixed size sequence composes a tuple type. The 'container'
   * attribute on the 'argout' typemap says which of these the typemap builds and is
   * available as the wrap:outputcontainer attribute on n.
   *
   * Returns a new string, or NULL if no type can be composed.
   * ---------------------------------------------------------------------- */

  public virtual String composeOutputType(Node n, List types) {
    // The C code casts the unused parameter n to void. C# needs no such cast.
    return Len(types) == 1 ? Copy(Getitem(types, 0)) : null;
  }

  /* -----------------------------------------------------------------------------
   * Language::instance()
   * ----------------------------------------------------------------------------- */

  public static Language instance() {
    return this_;
  }

  /* -----------------------------------------------------------------------------
   * Language::getClassHash()
   * ----------------------------------------------------------------------------- */

  protected Hash getClassHash() {
    return classhash;
  }
}
