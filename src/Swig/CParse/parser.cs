global using static Swig.parser_y;
global using static Swig.parser_h;

namespace Swig;

public static partial class parser_y {
// The C #define and #include lines are not ported. Their constants follow.
// yyparse is ported in ParserDriver.cs.

private static int yyparse_cnt = 0;  /* The static local cnt of an action */
private static Doh top = null;      /* Top of the generated parse tree */
private static int      unnamed = 0;  /* Unnamed datatype counter */
private static Hash    classes = null;        /* Hash table of classes */
private static Hash    classes_typedefs = null; /* Hash table of typedef classes: typedef struct X {...} Y; */
private static Symtab  prev_symtab = null;
private static Node    current_class = null;
public static String  ModuleName = null;
private static Node    module_node = null;
private static String  Classprefix = null;
private static String  Namespaceprefix = null;
private static int      inclass = 0;
private static Node    currentOuterClass = null; /* for nested classes */
private static String  last_cpptype = null;
private static int      inherit_list = 0;
private static Parm    template_parameters = null;
private static int      parsing_template_declaration = 0;
private static int      extendmode   = 0;
private static int      compact_default_args = 0;
private static int      template_reduce = 0;
private static int      cparse_externc = 0;
public static int		ignore_nested_classes = 0;
public static int		kwargs_supported = 0;

/* -----------------------------------------------------------------------------
 *                            Doxygen Comment Globals
 * ----------------------------------------------------------------------------- */
private static String currentDeclComment = null; /* Comment of C/C++ declaration. */

/* -----------------------------------------------------------------------------
 *                            Assist Functions
 * ----------------------------------------------------------------------------- */



/* Called by the parser (yyparse) when an error is found.*/
private static void yyerror (string e) {
  _ = e;
}

private static Node new_node(Doh tag) {
  Node n = Swig_cparse_new_node(tag);
  return n;
}

/* Copies a node.  Does not copy tree links or symbol table data (except for
   sym:name) */

private static Node copy_node(Node n) {
  Node nn;
  Iterator k;
  nn = NewHash();
  Setfile(nn,Getfile(n));
  Setline(nn,Getline(n));
  for (k = First(n); k.key != null; k = Next(k)) {
    String ci;
    String key = k.key;
    string ckey = Char(key);
    if ((strcmp(ckey,"nextSibling") == 0) ||
	(strcmp(ckey,"previousSibling") == 0) ||
	(strcmp(ckey,"parentNode") == 0) ||
	(strcmp(ckey,"lastChild") == 0)) {
      continue;
    }
    if (Strncmp(key,"csym:",5) == 0) continue;
    /* We do copy sym:name.  For templates */
    if ((strcmp(ckey,"sym:name") == 0) ||
	(strcmp(ckey,"sym:weak") == 0) ||
	(strcmp(ckey,"sym:typename") == 0)) {
      ci = Copy(k.item);
      Setattr(nn,key, ci);
      Delete(ci);
      continue;
    }
    if (strcmp(ckey,"sym:symtab") == 0) {
      Setattr(nn,"sym:needs_symtab", "1");
    }
    /* We don't copy any other symbol table attributes */
    if (strncmp(ckey,"sym:",4) == 0) {
      continue;
    }
    /* If children.  We copy them recursively using this function */
    if (strcmp(ckey,"firstChild") == 0) {
      /* Copy children */
      Node cn = k.item;
      while (cn != null) {
	Node copy = copy_node(cn);
	appendChild(nn,copy);
	Delete(copy);
	cn = nextSibling(cn);
      }
      continue;
    }
    /* We don't copy the symbol table.  But we drop an attribute
       requires_symtab so that functions know it needs to be built */

    if (strcmp(ckey,"symtab") == 0) {
      /* Node defined a symbol table. */
      Setattr(nn,"requires_symtab","1");
      continue;
    }
    /* Can't copy nodes */
    if (strcmp(ckey,"node") == 0) {
      continue;
    }
    if ((strcmp(ckey,"parms") == 0) || (strcmp(ckey,"pattern") == 0) || (strcmp(ckey,"throws") == 0)
	|| (strcmp(ckey,"kwargs") == 0)) {
      ParmList pl = CopyParmList(k.item);
      Setattr(nn,key,pl);
      Delete(pl);
      continue;
    }
    if (strcmp(ckey,"nested:outer") == 0) { /* don't copy outer classes links, they will be updated later */
      Setattr(nn, key, k.item);
      continue;
    }
    /* defaultargs will be patched back in later in update_defaultargs() */
    if (strcmp(ckey,"defaultargs") == 0) {
      Setattr(nn, "needs_defaultargs", "1");
      continue;
    }
    /* C++20 constraint subtree must be deep copied: cparse_template_expand patches the subtree
       in place, so a shallow Copy() (which only duplicates the root hash) would alias the inner
       atom and requires-expression / requirement nodes between the primary and every instantiation,
       leaking the first instantiation's substitutions into all subsequent ones. */
    if (strcmp(ckey,"constraint") == 0) {
      Node cs = copy_node((Node)k.item);
      Setattr(nn, key, cs);
      Delete(cs);
      continue;
    }
    /* same for abstracts, which contains pointers to the source node children, and so will need to be patch too */
    if (strcmp(ckey,"abstracts") == 0) {
      SetFlag(nn, "needs_abstracts");
      continue;
    }
    /* Looks okay.  Just copy the data using Copy */
    ci = Copy(k.item);
    Setattr(nn, key, ci);
    Delete(ci);
  }
  return nn;
}

private static void set_comment(Node n, String comment) {
  String name;
  Parm p;
  if (n == null || comment == null)
    return;

  if (Getattr(n, "doxygen") != null)
    Append(Getattr(n, "doxygen"), comment);
  else {
    Setattr(n, "doxygen", comment);
    /* This is the first comment, populate it with @params, if any */
    p = Getattr(n, "parms");
    while (p != null) {
      if (Getattr(p, "doxygen") != null)
	Printv(comment, "\n@param ", Getattr(p, "name"), Getattr(p, "doxygen"), NIL);
      p=nextSibling(p);
    }
  }

  /* Append same comment to every generated overload */
  name = Getattr(n, "name");
  if (name == null)
    return;
  n = nextSibling(n);
  while (n != null && Getattr(n, "name") != null && Strcmp(Getattr(n, "name"), name) == 0) {
    Setattr(n, "doxygen", comment);
    n = nextSibling(n);
  }
}

/* -----------------------------------------------------------------------------
 *                              Variables
 * ----------------------------------------------------------------------------- */

private static int cplus_mode  = 0;

/* C++ modes */

private const int CPLUS_PUBLIC    = 1;
private const int CPLUS_PRIVATE   = 2;
private const int CPLUS_PROTECTED = 3;

/* storage classes */

private const int SWIG_STORAGE_CLASS_EXTERNC	= 0x0001;
private const int SWIG_STORAGE_CLASS_EXTERNCPP	= 0x0002;
private const int SWIG_STORAGE_CLASS_EXTERN	= 0x0004;
private const int SWIG_STORAGE_CLASS_STATIC	= 0x0008;
private const int SWIG_STORAGE_CLASS_TYPEDEF	= 0x0010;
private const int SWIG_STORAGE_CLASS_VIRTUAL	= 0x0020;
private const int SWIG_STORAGE_CLASS_FRIEND	= 0x0040;
private const int SWIG_STORAGE_CLASS_EXPLICIT	= 0x0080;
private const int SWIG_STORAGE_CLASS_CONSTEXPR	= 0x0100;
private const int SWIG_STORAGE_CLASS_THREAD_LOCAL	= 0x0200;

/* C99 syntax in the brackets of an array declarator that is only allowed for a function parameter: 'static' or a type
   qualifier as in 'int a[static 3]' and the unspecified size of a variable length array as in 'int a[*]' */
private const int SWIG_ARRAY_PLAIN = 0x0000;            /* 'int a[3]' */
private const int SWIG_ARRAY_QUALIFIED = 0x0001;        /* 'int a[static 3]' or 'int a[const 3]' etc */
private const int SWIG_ARRAY_UNSPECIFIED_SIZE = 0x0002; /* 'int a[*]' */

/* Test if multiple bits are set in x. */
private static bool multiple_bits_set(uint x) { return (x & (x - 1)) != 0; }

private static string storage_class_string(int c) {
  switch (c) {
    case SWIG_STORAGE_CLASS_EXTERNC:
      return "extern \"C\"";
    case SWIG_STORAGE_CLASS_EXTERNCPP:
      return "extern \"C++\"";
    case SWIG_STORAGE_CLASS_EXTERN:
      return "extern";
    case SWIG_STORAGE_CLASS_STATIC:
      return "static";
    case SWIG_STORAGE_CLASS_TYPEDEF:
      return "typedef";
    case SWIG_STORAGE_CLASS_VIRTUAL:
      return "virtual";
    case SWIG_STORAGE_CLASS_FRIEND:
      return "friend";
    case SWIG_STORAGE_CLASS_EXPLICIT:
      return "explicit";
    case SWIG_STORAGE_CLASS_CONSTEXPR:
      return "constexpr";
    case SWIG_STORAGE_CLASS_THREAD_LOCAL:
      return "thread_local";
  }
  System.Diagnostics.Trace.Assert(false);
  return "<unknown>";
}

/* include types */
private static int   import_mode = 0;

public static void SWIG_cparse_set_compact_default_args(int defargs) {
  compact_default_args = defargs;
}

public static int SWIG_cparse_template_reduce(int treduce) {
  template_reduce = treduce;
  return treduce;  
}

/* -----------------------------------------------------------------------------
 *                           Assist functions
 * ----------------------------------------------------------------------------- */

/* Perform type-promotion for binary operators */
private static int promote(int t1, int t2) {
  t1 = promote_type(t1);
  t2 = promote_type(t2);
  return t1 > t2 ? t1 : t2;
}

private static String yyrename = null;

/* Forward renaming operator */

// Prototype only in C. resolve_create_node_scope is not defined in this range.

private static Hash Swig_cparse_features_features_hash = null;

public static Hash Swig_cparse_features() {
  if (Swig_cparse_features_features_hash == null) Swig_cparse_features_features_hash = NewHash();
  return Swig_cparse_features_features_hash;
}

private static String feature_identifier_fix(String s) {
  String tp = SwigType_istemplate_templateprefix(s);
  if (tp != null) {
    String ts, ta, tq;
    ts = SwigType_templatesuffix(s);
    ta = SwigType_templateargs(s);
    tq = Swig_symbol_type_qualify(ta,null);
    Append(tp,tq);
    Append(tp,ts);
    Delete(ts);
    Delete(ta);
    Delete(tq);
    return tp;
  } else {
    return NewString(s);
  }
}

private static void set_access_mode(Node n) {
  if (cplus_mode == CPLUS_PUBLIC)
    Setattr(n, "access", "public");
  else if (cplus_mode == CPLUS_PROTECTED)
    Setattr(n, "access", "protected");
  else
    Setattr(n, "access", "private");
}

private static void restore_access_mode(Node n) {
  String mode = Getattr(n, "access");
  if (Strcmp(mode, "private") == 0)
    cplus_mode = CPLUS_PRIVATE;
  else if (Strcmp(mode, "protected") == 0)
    cplus_mode = CPLUS_PROTECTED;
  else
    cplus_mode = CPLUS_PUBLIC;
}

/* Generate the symbol table name for an object */
/* This is a bit of a mess. Need to clean up */
private static String add_oldname = null;



private static String make_name(Node n, String name, SwigType decl) {
  String made_name = null;
  int destructor = name != null && At(name, 0) == '~' ? 1 : 0;

  if (yyrename != null) {
    String s = NewString(yyrename);
    Delete(yyrename);
    yyrename = null;
    if (destructor != 0 && At(s, 0) != '~') {
      Insert(s,0,"~");
    }
    return s;
  }

  if (name == null) return null;

  if (parsing_template_declaration != 0)
    SetFlag(n, "parsing_template_declaration");
  made_name = Swig_name_make(n, Namespaceprefix, name, decl, add_oldname);
  Delattr(n, "parsing_template_declaration");

  return made_name;
}

/* Generate an unnamed identifier */
private static String make_unnamed() {
  unnamed++;
  return NewStringf("$unnamed%d$",unnamed);
}

private static bool is_operator(String name) {
  return Strncmp(name,"operator ", 9) == 0;
}

/* Classifier for the 'type' attribute of a parm reaching the templateparameter
 * 'parm' fallback with a name set.  Distinguishes a C++20 type-constraint
 * ('template<Numeric T>' / 'template<Printable... Ts>' / 'template<Pair<int> T>')
 * from a real non-type template parameter.
 * The "candidate concept-id" test (below) accepts a possibly variadic prefixed
 * scope qualified identifier (with or without template arguments) that names
 * neither a built in primitive nor an enum and carries no SwigType decoration (where
 * 'type' contains the template parameters in the examples below):
 *
 *   TPC_REMAP    candidate and the symbol resolves to a concept (for a
 *                template-id like 'Pair<int>' the bare prefix 'Pair' is the
 *                symbol that must resolve to a concept)
 *                -> rewrite the parm to 'typename T' (or 'v.typename Ts...')
 *                   and attach a concept-id constraint atom carrying the full
 *                   (possibly template-id) concept-id string
 *                Examples:
 *                  template<Numeric T>                  T cube(T x);
 *                  template<nest::Integral T>           T half(T x);
 *                  template<Numeric... Ts>              int count(Ts...);
 *                  template<std::convertible_to<int> T> T as_int(T x);    // template-id is a concept, whether or not SWIG has parsed its definition
 *                  template<Pair<int> T>                T first_int(T x); // template-id is a concept (not a class)
 *   TPC_REMAP_UNDECLARED
 *                candidate and the symbol is not declared in the current scope,
 *                most likely a concept that has not been made visible to SWIG
 *                -> as for TPC_REMAP, but the name could instead be the type of a
 *                   non-type parameter, such as a typedef SWIG has not seen or an
 *                   earlier template parameter
 *                Examples:
 *                  template<MisspeltConcept T>          T f(T);           // not declared, such as a typo
 *                  template<UndeclaredConcept<int> T>   T g(T);           // template-id, prefix not declared
 *                  template<std::size_t N>              int h();          // typedef not declared
 *                  template<typename T, T V>            T k();            // type of an earlier template parameter
 *   TPC_KEEP     not a candidate, or the symbol resolves to a type (non-concept)
 *                (typedef, class, enum) -> leave as a non-type parameter
 *                Examples:
 *                  template<int N>                 int times_n(int x);  // primitive
 *                  template<unsigned long N>       int times_n(int x);  // multi word primitive
 *                  template<size_t N>              int times_n(int x);  // typedef'd alias
 *                  template<Color C>               int as_int();        // enum
 *                  template<MyClass *P>            void deref();        // decorated
 *                  template<std::array<int,4> A>   int sum_array();     // template-id naming a class (not a concept)
 */
private const int TPC_KEEP = 0;
private const int TPC_REMAP = 1;
private const int TPC_REMAP_UNDECLARED = 2;
private static int classify_template_param_type(SwigType type) {
  SwigType probe;
  Node n;
  String templatetype;
  int verdict;
  if (type == null || Len(type) == 0) return TPC_KEEP;
  /* Strip the variadic prefix - 'v.' is the only decoration we look past.  Any other
   * SwigType decoration (pointer, reference, array, qualifier, function, member pointer)
   * makes SwigType_issimple() false and falls into TPC_KEEP below. */
  probe = SwigType_isvariadic(type) ? SwigType_del_variadic(Copy(type)) : Copy(type);
  /* SwigType_type() maps every recognised primitive (including multi word forms like
   * 'unsigned int' / 'long long' and resolvable typedefs such as 'size_t') to a
   * non-T_USER code; T_USER means SWIG has no record of this name, which is exactly
   * the population we want to consider for a type-constraint remap.  Enums are
   * T_INT in SwigType_type, so SwigType_isenum() rejects them separately. */
  if (SwigType_type(probe) != T_USER ||
      SwigType_isenum(probe) ||
      !SwigType_issimple(probe)) {
    Delete(probe);
    return TPC_KEEP;
  }
  /* A type named with the 'struct', 'union' or 'class' keyword, such as the 'struct Point' of 'template<struct Point P>',
   * is a class, never a concept, which the lookup below would not find under that name. */
  if (SwigType_isclasskey(probe)) {
    Delete(probe);
    return TPC_KEEP;
  }
  /* For a template-id concept-id like 'Pair<(int)>' or 'std::convertible_to<(int)>'
   * the concept declaration is registered under the bare template prefix.  Look that
   * up; for a probe that is not a template-id the prefix is the probe itself. */
  if (SwigType_istemplate(probe)) {
    String prefix = SwigType_templateprefix(probe);
    n = Swig_symbol_clookup(prefix, null);
    Delete(prefix);
  } else {
    n = Swig_symbol_clookup(probe, null);
  }
  templatetype = n != null ? Getattr(n, "templatetype") : null;
  if (n == null) {
    verdict = TPC_REMAP_UNDECLARED;
  } else if (templatetype != null && Equal(templatetype, "concept")) {
    verdict = TPC_REMAP;
  } else {
    verdict = TPC_KEEP;
  }
  Delete(probe);
  return verdict;
}

/* Build the SwigType for the 'auto' placeholder matched by the 'auto_type_holder' rule.  'conceptid' is the C++20
 * type-constraint concept-id and 'qualifier' the cv-qualifier, either of which may be 0, giving 'auto' for a plain
 * 'auto', 'q(const).auto' for 'const auto' and 'q(const).auto.c(Numeric)' for 'const Numeric auto'. */
private static SwigType auto_type_holder_type(String qualifier, String conceptid) {
  SwigType t = SwigType_new_auto(conceptid);
  if (qualifier != null)
    SwigType_push(t, qualifier);
  return t;
}

/* Attach a C++20 type-constraint to node 'n' as a 'concept-id' atom on the 'constraint' attribute, for downstream
 * inspection, conjoined with any constraint already there, such as a requires-clause's.  Nothing if unconstrained. */
private static void set_concept_constraint(Node n, String conceptid) {
  if (conceptid != null) {
    Node atom = Constraint_new_atom("concept-id");
    Node existing = Getattr(n, "constraint");
    Setattr(atom, "type", conceptid);
    Setattr(n, "constraint", existing != null ? Constraint_combine("and", atom, existing) : atom);
  }
}

/* Set the undeduced 'auto' placeholder as the type of node 'n', together with any type-constraint it carries. */
private static void set_auto_type(Node n, String qualifier, String conceptid) {
  SwigType t = auto_type_holder_type(qualifier, conceptid);
  Setattr(n, "type", t);
  Delete(t);
  set_concept_constraint(n, conceptid);
}

/* If the cdecl 'n' has any parameter whose type is 'auto' or 'Concept auto' (a C++20 abbreviated function template) replace
 * each such parm with an invented type template parameter (named '__dummy_auto_<N>__') and convert 'n' to a template node
 * carrying those typenames as templateparms.  When a concept type-constraint is present, attach it as a 'constraint' attribute
 * on the invented template parm. This lets the existing %template machinery work for abbreviated function templates.
 * Detection uses SwigType_isauto, which looks through any decoration prefix and recognises both the bare 'auto' base form and
 * the C++20 'auto.c(<id>)' constrained form.  The concept-id (if any) is read via SwigType_concept_name.
 * 'rettype_parm', when not 0, names the parameter a trailing return type was deduced from, whose placeholder stands for
 * the same invented template parameter and so is replaced with the same name.
 * Returns 1 if a transformation happened, 0 otherwise. */
private static int promote_abbreviated_template_auto_cnt = 0;

private static bool promote_abbreviated_template(Node n, String rettype_parm) {
  ParmList parms = Getattr(n, "parms");
  Parm p;
  int auto_count = 0;
  ParmList templateparms = null;
  Parm last_invented = null;

  if (parms == null)
    return false;

  for (p = parms; p != null; p = nextSibling(p)) {
    SwigType ty = Getattr(p, "type");
    if (SwigType_isauto(ty))
      auto_count++;
  }

  if (auto_count == 0)
    return false;

  for (p = parms; p != null; p = nextSibling(p)) {
    SwigType ty = Getattr(p, "type");
    String concept_name;
    if (ty == null || !SwigType_isauto(ty))
      continue;
    {
      String invented_name = NewStringf("__dummy_auto_%d__", promote_abbreviated_template_auto_cnt++);
      SwigType invented_type = NewString("typename");
      Parm tp;
      /* A pack expansion such as 'auto&&... args' invents a template parameter pack, exactly as the explicit
       * 'template<typename... T> f(T&&... args)' spelling does, so the invented parameter is variadic too. */
      if (SwigType_isvariadic(ty))
        SwigType_add_variadic(invented_type);
      tp = NewParmWithoutFileLineInfo(invented_type, invented_name);
      Setfile(tp, Getfile(n));
      Setline(tp, Getline(n));
      SetFlag(tp, "abbreviated_auto");
      concept_name = SwigType_concept_name(ty);
      if (concept_name != null) {
        Node atom = Constraint_new_atom("concept-id");
        Setattr(atom, "type", concept_name);
        Setattr(tp, "constraint", atom);
      }
      /* Replace the 'auto' placeholder (and any 'c(<id>)' base) with the invented name,
       * preserving outer decoration so 'r.auto' -> 'r.__dummy_auto_N__',
       * 'r.q(const).auto.c(Numeric)' -> 'r.q(const).__dummy_auto_N__', etc. */
      Setattr(p, "type", SwigType_replace_auto_base(ty, invented_name));
      if (rettype_parm != null && Equal(Getattr(p, "name"), rettype_parm)) {
        /* Decoration the return type added, such as the pointer of 'decltype(&value)', sits outside the placeholder and is preserved. */
        SwigType rettype = Getattr(n, "type");
        if (rettype != null && SwigType_isauto(rettype))
          Setattr(n, "type", SwigType_replace_auto_base(rettype, invented_name));
      }
      if (last_invented != null) {
        set_nextSibling(last_invented, tp);
      } else {
        templateparms = tp;
      }
      last_invented = tp;
      Delete(invented_name);
      Delete(invented_type);
      Delete(concept_name);
    }
  }

  Setattr(n, "templatetype", nodeType(n));
  set_nodeType(n, "template");
  Setattr(n, "templateparms", templateparms);
  Setattr(n, "sym:typename", "1");
  return true;
}

/* Return 1 if 'unqualified_id' is the terminal name of a base class of class 'cls', following
 * typedefs to the base class' own name (as Swig_make_inherit_list does).  A using declaration whose
 * unqualified-id names a base class this way could be an inheriting constructor, even when the
 * nested-name-specifier names the base through a typedef, eg 'using Alias::Base;' where Alias is a
 * typedef for the base Base. */
private static readonly string[] inheriting_ctor_base_match_baselists = {"baselist", "protectedbaselist", "privatebaselist"};
private static bool inheriting_ctor_base_match(Node cls, String unqualified_id) {
  int i;
  for (i = 0; i < 3; i++) {
    List bases = Getattr(cls, inheriting_ctor_base_match_baselists[i]);
    int len = bases != null ? Len(bases) : 0;
    int j;
    for (j = 0; j < len; j++) {
      Node s = Swig_symbol_clookup_resolve_typedef(Getitem(bases, j), null);
      if (s != null && (Strcmp(nodeType(s), "class") == 0 || Strcmp(nodeType(s), "template") == 0)) {
	String terminal = Swig_scopename_last(Getattr(s, "name"));
	String base_terminal = SwigType_istemplate(terminal) ? SwigType_templateprefix(terminal) : terminal;
	bool match = Equal(unqualified_id, base_terminal);
	if (base_terminal != terminal)
	  Delete(base_terminal);
	Delete(terminal);
	if (match)
	  return true;
      }
    }
  }
  return false;
}

/* A member function declared through a typedef of a function type, such as 'F f;' after 'typedef int F(int) &&;', takes
 * the ref-qualifier of the typedef so that it is handled like the member function written out in full.  A typedef naming
 * such a typedef takes it too, so a chain of typedefs is followed.  The ref-qualifier in a pointer to member function
 * typedef, such as 'typedef int (V::*MP)(int) &&;', is part of the pointer type so is not taken. */
private static void inherit_typedef_refqualifier(Node n) {
  SwigType type = Getattr(n, "type");
  SwigType decl = Getattr(n, "decl");
  if (type != null && (decl == null || Len(decl) == 0)) {
    Node td = Swig_symbol_clookup(type, null);
    if (td != null && Equal(nodeType(td), "cdecl") && Equal(Getattr(td, "storage"), "typedef")) {
      SwigType tddecl = Getattr(td, "decl");
      String refqualifier = Getattr(td, "refqualifier");
      if (refqualifier != null && (tddecl == null || Len(tddecl) == 0 || SwigType_isfunction(tddecl)))
        Setattr(n, "refqualifier", refqualifier);
    }
  }
}

/* Add declaration list to symbol table */
private static int  add_only_one = 0;

private static void add_symbols(Node n) {
  String decl;
  String wrn = null;

  while (n != null) {
    String symname = null;
    String old_prefix = null;
    Symtab old_scope = null;
    bool isfriend = inclass != 0 && Strstr(Getattr(n, "storage"), "friend") >= 0;
    bool iscdecl = Cmp(nodeType(n),"cdecl") == 0;
    bool only_csymbol = false;
    
    if (inclass != 0) {
      String name = Getattr(n, "name");
      if (isfriend) {
	/* Friends methods in a class are declared in the namespace enclosing the class (outer most class if a nested class) */
	String prefix = name != null ? Swig_scopename_prefix(name) : null;
	Node outer = currentOuterClass;
	Symtab namespace_symtab;
	old_prefix = Namespaceprefix;
	old_scope = Swig_symbol_current();

	System.Diagnostics.Trace.Assert(outer != null);
	while (Getattr(outer, "nested:outer") != null) {
	  outer = Getattr(outer, "nested:outer");
	}
	namespace_symtab = Getattr(outer, "sym:symtab");
	if (namespace_symtab == null)
	  namespace_symtab = Getattr(outer, "unofficial:symtab");
	Swig_symbol_setscope(namespace_symtab);
	Namespaceprefix = Swig_symbol_qualifiedscopename(null);

	if (prefix == null) {
	  /* To check - this should probably apply to operators too */
	  if (name != null && !is_operator(name) && Namespaceprefix != null) {
	    String friendusing = NewStringf("using namespace %s;", Namespaceprefix);
	    Setattr(n, "friendusing", friendusing);
	    Delete(friendusing);
	  }
	} else {
	  /* Qualified friend declarations should not be possible as they are ignored in the parse tree */
	  System.Diagnostics.Trace.Assert(false);
	}
      } else if (Equal(nodeType(n), "using")) {
	String uname = Getattr(n, "uname");
	String nested_name_specifier = null;
	String unqualified_id = null;
	Swig_scopename_split(uname, out nested_name_specifier, out unqualified_id);
        /* A note regarding C++ standards terminology when given a fully-qualified member W::X::Y::Z
         *   W::X::Y is the nested-name-specifier
         *   Y is the terminal name (c++23) or last component of the nested-name-specifier (pre c++23)
         *   Z is the unqualified-id
         *
         * Recognise a using declaration that could be an inheriting constructor, ie one that names a
         * constructor of a base class. It is a candidate when either:
         *  (a) the terminal name of the nested-name-specifier is the same as the unqualified-id, eg
         *      using Base::Base;   using C<A>::C;   using base_type::base_type;
         *  (b) the unqualified-id is the terminal name of a base class of the enclosing class, eg
         *      using Alias::Base;   where Alias is a typedef for the base Base.
         * Both are only candidates - whether the nested-name-specifier really names an immediate base class
         * cannot be decided here as base classes are not resolved into nodes until Typepass::usingDeclaration,
         * which verifies the candidate as an inheriting constructor. */
	if (nested_name_specifier != null && currentOuterClass != null) {
	  String terminal = Swig_scopename_last(nested_name_specifier);
	  String terminal_name = SwigType_istemplate(terminal) ? SwigType_templateprefix(terminal) : Copy(terminal);
	  if (Equal(terminal_name, unqualified_id) || inheriting_ctor_base_match(currentOuterClass, unqualified_id)) {
	    /* Rename the node to the enclosing class so the symbol table registers it as a constructor of this
	     * class (reverted in typepass stage if inheriting constructor verification fails). */
	    Symtab stab = Swig_symbol_current();
	    Setattr(n, "name", Getattr(stab, "name"));
	    SetFlag(n, "usingctor");
	  }
	  Delete(terminal_name);
	  Delete(terminal);
	}
      } else {
	/* for member functions, we need to remove the redundant
	   class scope if provided, as in
	   
	   struct Foo {
	   int Foo::method(int a);
	   };
	   
	*/
	String prefix = name != null ? Swig_scopename_prefix(name) : null;
	if (prefix != null) {
	  if (Classprefix != null && (Equal(prefix,Classprefix))) {
	    String @base = Swig_scopename_last(name);
	    Setattr(n,"name",@base);
	    Delete(@base);
	  }
	  Delete(prefix);
	}
      }
    }

    if (!isfriend && (inclass != 0 || extendmode != 0)) {
      Setattr(n,"ismember","1");
    }

    if (extendmode != 0) {
      if (Getattr(n, "template") == null)
        SetFlag(n,"isextendmember");
    }

    if (!isfriend && inclass != 0) {
      if ((cplus_mode != CPLUS_PUBLIC)) {
	only_csymbol = true;
	if (cplus_mode == CPLUS_PROTECTED) {
	  Setattr(n,"access", "protected");
	  only_csymbol = !Swig_need_protected(n);
	} else {
	  Setattr(n,"access", "private");
	  /* private are needed only when they are pure virtuals - why? */
	  if ((Cmp(Getattr(n,"storage"),"virtual") == 0) && (Cmp(Getattr(n,"value"),"0") == 0)) {
	    only_csymbol = false;
	  }
	  if (Cmp(nodeType(n),"destructor") == 0) {
	    /* Needed for "unref" feature */
	    only_csymbol = false;
	  }
	}
      } else {
	Setattr(n, "access", "public");
      }
    } else if (extendmode != 0 && inclass == 0) {
      Setattr(n, "access", "public");
    }

    if (Getattr(n,"sym:name") != null) {
      n = nextSibling(n);
      continue;
    }
    decl = Getattr(n,"decl");
    if (!SwigType_isfunction(decl)) {
      String name = Getattr(n,"name");
      String makename = Getattr(n,"parser:makename");
      if (iscdecl) {	
	String storage = Getattr(n, "storage");
	if (Cmp(storage,"typedef") == 0) {
	  Setattr(n,"kind","typedef");
	} else {
	  SwigType type = Getattr(n,"type");
	  String value = Getattr(n,"value");
	  Setattr(n,"kind","variable");
	  if (value != null && Len(value) != 0) {
	    Setattr(n,"hasvalue","1");
	  }
	  if (type != null) {
	    SwigType ty;
	    SwigType tmp = null;
	    if (decl != null) {
	      ty = tmp = Copy(type);
	      SwigType_push(ty,decl);
	    } else {
	      ty = type;
	    }
	    if (storage != null && (Strstr(storage, "constexpr") >= 0 || (Strstr(storage, "static") >= 0 && !SwigType_ismutable(ty)))) {
	      SetFlag(n, "hasconsttype");
	    }
	    Delete(tmp);
	  }
	  if (type == null) {
	    Printf(stderr,"notype name %s\n", name);
	  }
	}
      }
      Swig_features_get(Swig_cparse_features(), Namespaceprefix, name, null, n);
      if (makename != null) {
	symname = make_name(n, makename,null);
        Delattr(n,"parser:makename"); /* temporary information, don't leave it hanging around */
      } else {
        makename = name;
	symname = make_name(n, makename,null);
      }
      
      if (symname == null) {
	symname = Copy(Getattr(n,"unnamed"));
      }
      if (symname != null) {
	if (parsing_template_declaration != 0)
	  SetFlag(n, "parsing_template_declaration");
	wrn = Swig_name_warning(n, Namespaceprefix, symname, null);
	Delattr(n, "parsing_template_declaration");
      }
    } else {
      String name = Getattr(n,"name");
      SwigType fdecl = Copy(decl);
      SwigType fun = SwigType_pop_function(fdecl);
      if (iscdecl) {	
	Setattr(n,"kind","function");
      }
      
      Swig_features_get(Swig_cparse_features(),Namespaceprefix,name,fun,n);

      symname = make_name(n, name,fun);
      if (parsing_template_declaration != 0)
	SetFlag(n, "parsing_template_declaration");
      wrn = Swig_name_warning(n, Namespaceprefix,symname,fun);
      Delattr(n, "parsing_template_declaration");
      
      Delete(fdecl);
      Delete(fun);
      
    }
    if (symname == null) {
      n = nextSibling(n);
      continue;
    }


    if (GetFlag(n, "valueignored")) {
      String wrnfilter = SWIG_WARN_NODE_BEGIN(n);
      Swig_warning(WARN_PARSE_ASSIGNED_VALUE, Getfile(n), Getline(n), "Value assigned to %s not used due to limited parsing implementation.\n", SwigType_namestr(Getattr(n, "name")));
      SWIG_WARN_NODE_END(wrnfilter);
    }

    if (cparse_cplusplus != 0) {
      String value = Getattr(n, "value");
      SwigType auto_type = Getattr(n, "type");
      bool istypedef = Equal(Getattr(n, "storage"), "typedef");
      if (value != null && Strcmp(value, "delete") == 0) {
	/* C++11 deleted definition / deleted function */
        SetFlag(n,"deleted");
        SetFlag(n,"feature:ignore");
      }
      if (iscdecl && (inclass != 0 || istypedef))
        inherit_typedef_refqualifier(n);
      if (!istypedef && SwigType_isrvalue_reference(Getattr(n, "refqualifier"))) {
	/* Ignore rvalue ref-qualifiers by default
	 * Use Getattr instead of GetFlag to handle explicit ignore and explicit not ignore */
	if (!(Getattr(n, "feature:ignore") != null || Strncmp(symname, "$ignore", 7) == 0)) {
	  String wrnfilter = SWIG_WARN_NODE_BEGIN(n);
	  Swig_warning(WARN_TYPE_RVALUE_REF_QUALIFIER_IGNORED, Getfile(n), Getline(n),
	      "Method with rvalue ref-qualifier %s ignored.\n", Swig_name_decl(n));
	  SWIG_WARN_NODE_END(wrnfilter);
	  SetFlag(n, "feature:ignore");
	}
      }
      /* SwigType_isauto() splits the type, so pre-filter on the substring to keep add_symbols cheap.  It matches the
       * cv-qualified placeholders too, such as the 'q(const).auto' produced for a 'const auto&' return type. */
      if (auto_type != null && Strstr(auto_type, "auto") >= 0 && SwigType_isauto(auto_type)) {
	/* Ignore functions with an auto return type and no trailing return type
	 * Use Getattr instead of GetFlag to handle explicit ignore and explicit not ignore */
	if (!(Getattr(n, "feature:ignore") != null || Strncmp(symname, "$ignore", 7) == 0)) {
          /* Say which of the two got in the way: the form of the declaration, which is one SWIG does not
           * support, or the initialiser, which SWIG understood but could not deduce a type from. */
          String wrnfilter = SWIG_WARN_NODE_BEGIN(n);
          if (SwigType_isfunction(Getattr(n, "decl"))) {
            if (GetFlag(n, "autodeducefrombody")) {
              Swig_warning(WARN_CPP14_AUTO, Getfile(n), Getline(n), "Unable to deduce auto return type for '%s' (ignored).\n",
                  Swig_name_decl(n));
            } else {
              Swig_warning(WARN_CPP14_AUTO, Getfile(n), Getline(n), "Unable to deduce auto return type for '%s' without a trailing return type (ignored).\n",
                  Swig_name_decl(n));
            }
          } else if (Getattr(n, "autoliteralprefix") != null) {
            Swig_warning(WARN_CPP11_AUTO, Getfile(n), Getline(n),
                "Unable to deduce auto type for variable '%s' from a %s literal with a '%s' prefix (ignored).\n",
                Swig_name_decl(n), Getattr(n, "autoliteralkind"), Getattr(n, "autoliteralprefix"));
          } else if (value != null) {
            Swig_warning(WARN_CPP11_AUTO, Getfile(n), Getline(n), "Unable to deduce auto type for variable '%s' from initialiser '%s' (ignored).\n",
                Swig_name_decl(n), value);
          } else {
            Swig_warning(WARN_CPP11_AUTO, Getfile(n), Getline(n), "Unable to deduce auto type for variable '%s' from an unsupported initialiser (ignored).\n",
                Swig_name_decl(n));
          }
          SWIG_WARN_NODE_END(wrnfilter);
          SetFlag(n, "feature:ignore");
	}
      }
      if (Getattr(n, "decltypeunusable") != null) {
        /* A trailing return type decltype over the function's parameters that no type could be deduced for, which
         * would not compile in the wrapper, where the parameters are not in scope. */
        if (!(Getattr(n, "feature:ignore") != null || Strncmp(symname, "$ignore", 7) == 0)) {
          String wrnfilter = SWIG_WARN_NODE_BEGIN(n);
          Swig_warning(WARN_CPP11_DECLTYPE, Getfile(n), Getline(n), "Unable to deduce decltype for '%s' in the trailing return type of '%s' (ignored).\n",
              Getattr(n, "decltypeunusable"), Swig_name_decl(n));
          SWIG_WARN_NODE_END(wrnfilter);
          SetFlag(n, "feature:ignore");
        }
      }
      if (Getattr(n, "autotypemismatch") != null) {
        /* Two declarators of one 'auto' declaration deduced different types, which C++ does not allow, so the
         * declaration does not compile as it stands.  Each variable is still wrapped with the type its own
         * initialiser deduced, which is the best guess SWIG can make at what was meant. */
        if (!(Getattr(n, "feature:ignore") != null || Strncmp(symname, "$ignore", 7) == 0)) {
          String deduced = SwigType_str(Getattr(n, "type"), null);
          String shared = SwigType_str(Getattr(n, "autotypemismatch"), null);
          String wrnfilter = SWIG_WARN_NODE_BEGIN(n);
          Swig_warning(WARN_CPP11_AUTO_INCONSISTENT_DEDUCTION, Getfile(n), Getline(n),
              "Inconsistent auto type deduction for variable '%s': initialiser '%s' deduces '%s', not '%s'.\n", Swig_name_decl(n), value, deduced, shared);
          SWIG_WARN_NODE_END(wrnfilter);
          Delete(shared);
          Delete(deduced);
        }
        Delattr(n, "autotypemismatch");
      }
    }
    if (only_csymbol || GetFlag(n, "feature:ignore") || Strncmp(symname, "$ignore", 7) == 0) {
      /* Only add to C symbol table and continue */
      Swig_symbol_add(null, n);
      if (!only_csymbol && !GetFlag(n, "feature:ignore")) {
	/* Print the warning attached to $ignore name, if any */
        string c = Char(symname).Substring(7);
	if (At(c, 0) != 0) {
	  String wrnfilter = SWIG_WARN_NODE_BEGIN(n);
	  Swig_warning(0,Getfile(n), Getline(n), "%s\n",c.Substring(1));
	  SWIG_WARN_NODE_END(wrnfilter);
	}
	/* If the symbol was ignored via "rename" and is visible, set also feature:ignore*/
	SetFlag(n, "feature:ignore");
      }
      if (!GetFlag(n, "feature:ignore") && Strcmp(symname,"$ignore") == 0) {
	/* Add feature:ignore if the symbol was explicitly ignored, regardless of visibility */
	SetFlag(n, "feature:ignore");
      }
    } else {
      Node c;
      if (wrn != null && Len(wrn) != 0) {
	String metaname = symname;
	if (Getmeta(metaname,"already_warned") == null) {
	  String wrnfilter = SWIG_WARN_NODE_BEGIN(n);
	  Swig_warning(0,Getfile(n),Getline(n), "%s\n", wrn);
	  SWIG_WARN_NODE_END(wrnfilter);
	  Setmeta(metaname,"already_warned","1");
	}
      }
      c = Swig_symbol_add(symname,n);

      if (c != n) {
	/* symbol conflict attempting to add in the new symbol */
	if (Getattr(n,"sym:weak") != null) {
	  Setattr(n,"sym:name",symname);
	} else {
	  Swig_symbol_conflict_warn(n, c, symname, inclass);
          Swig_vla_merge_sizes(c, n);
        }
      }
    }
    /* restore the class scope if needed */
    if (isfriend) {
      Swig_symbol_setscope(old_scope);
      if (old_prefix != null) {
	Delete(Namespaceprefix);
	Namespaceprefix = old_prefix;
      }
    }
    Delete(symname);

    if (add_only_one != 0) return;
    n = nextSibling(n);
  }
}


// Default-initialised instances of token types to avoid uninitialised fields.
// The compiler will initialise all fields to zero or NULL for us.

private static readonly Decl default_decl = default;
private static readonly Define default_dtype = default;

/* The trailing return type being parsed, as in 'auto f(int value) -> decltype(value)'.  trailing_rettype_begin() resets
   it at the '->'; 'placeholder_parm' and 'unusable' are left for the rule completing the declaration to read. */

private struct trailing_rettype_state_t {
  public int parsing;
  /* The function's parameters, borrowed from the declarator, which are in scope and so looked up before the symbol table. */
  public ParmList parms;
  /* The 'auto' parameter the return type was deduced from, or 0, left for promote_abbreviated_template() to resolve once
     the parameter is an invented template parameter. */
  public String placeholder_parm;
  /* Set, per decltype, on a name not in scope in the wrapper: a parameter, 'this' or a class member.  'unusable' keeps
     the operand of such a decltype that no type was deduced for, so that the declaration is ignored. */
  public int decltype_mentions_local;
  public String unusable;
  /* The type of 'this' when the function is a non-static member function of the class being parsed, else 0. */
  public SwigType this_type;
}
private static trailing_rettype_state_t trailing_rettype_state;

/* Start parsing the trailing return type of the function with parameters 'parms', storage class 'storage' and the
   qualifiers 'qualifier', the cv-qualifiers of which apply to 'this', but not the ref-qualifier. */
private static void trailing_rettype_begin(ParmList parms, String storage, String qualifier) {
  trailing_rettype_state.parsing = 1;
  trailing_rettype_state.parms = parms;
  Delete(trailing_rettype_state.placeholder_parm);
  trailing_rettype_state.placeholder_parm = null;
  trailing_rettype_state.decltype_mentions_local = 0;
  Delete(trailing_rettype_state.unusable);
  trailing_rettype_state.unusable = null;
  Delete(trailing_rettype_state.this_type);
  trailing_rettype_state.this_type = null;
  if (inclass != 0 && Classprefix != null && !(storage != null && Strstr(storage, "static") >= 0)) {
    trailing_rettype_state.this_type = NewString(Classprefix);
    if (qualifier != null) {
      SwigType cv = SwigType_remove_reference(Copy(qualifier));
      SwigType_push(trailing_rettype_state.this_type, cv);
      Delete(cv);
    }
    SwigType_add_pointer(trailing_rettype_state.this_type);
  }
}

/* The trailing return type has been parsed. */
private static void trailing_rettype_end() {
  trailing_rettype_state.parsing = 0;
  trailing_rettype_state.parms = null;
  Delete(trailing_rettype_state.this_type);
  trailing_rettype_state.this_type = null;
}

/* The parameter named 'name' of the function whose trailing return type is being parsed, or 0 if there is none. */
private static Parm trailing_rettype_parm(Doh name) {
  return ParmList_find_name(trailing_rettype_state.parms, name);
}

/* Apply C++ [dcl.fct]/5 to the parameter type 't': an array becomes a pointer to its element, a function a pointer to
   it.  typepass.cxx normalize_parms() does the latter as well, but too late for a decltype resolved while parsing. */
private static void adjust_parm_type(SwigType t) {
  SwigType resolved;
  if (SwigType_isanyreference(t))
    return;
  /* A typedef can hide the array or function, and SwigType_typedef_resolve() has no tables until typepass, so reduce
   * through the symbol table, which is filled while parsing; a name it cannot reduce is left alone. */
  resolved = Swig_symbol_typedef_reduce(t, Swig_symbol_current());
  if (SwigType_isarray(resolved)) {
    Clear(t);
    Append(t, resolved);
    SwigType_del_array(t);
    SwigType_add_pointer(t);
  } else if (SwigType_isfunction(resolved)) {
    SwigType_add_pointer(t);
  }
  Delete(resolved);
}

/* A copy of the adjusted type of parameter 'name' of the function whose trailing return type is being parsed, or 0 if
   there is none.  Never 0 for a parameter, as the caller then looks 'name' up in the enclosing scope instead. */
private static SwigType trailing_rettype_parm_type(String name) {
  Parm p = trailing_rettype_parm(name);
  SwigType t;
  if (p == null || Getattr(p, "type") == null)
    return null;
  t = Copy(Getattr(p, "type"));
  if (SwigType_isauto(t)) {
    Delete(trailing_rettype_state.placeholder_parm);
    trailing_rettype_state.placeholder_parm = Copy(name);
  }
  adjust_parm_type(t);
  return t;
}

/* The T_* code the expression grammar gives a value of type 'type': its own for an arithmetic or character type, else
   T_USER, which deduces no type and is not wrapped as a constant, so a pointer is not taken for the type it points to. */
private static int value_type_code(SwigType type) {
  SwigType t = SwigType_remove_qualifier_reference(Copy(type));
  int code = SwigType_type(t);
  Delete(t);
  return code < T_AUTO || code == T_CHAR || code == T_WCHAR ? code : T_USER;
}

/* The T_* code of parameter 'name' of the function whose trailing return type is being parsed, which the expression
   grammar would otherwise look up in the symbol table, or 0 when 'name' is not such a parameter. */
private static int trailing_rettype_parm_type_code(Doh name) {
  Parm p = trailing_rettype_parm(name);
  return p != null && Getattr(p, "type") != null ? value_type_code(Getattr(p, "type")) : 0;
}

/* The member named 'name' of the class being parsed, or 0 if 'name' is not one. */
private static Node class_member_named(Doh name) {
  Node n = inclass != 0 ? Swig_symbol_clookup(name, null) : null;
  return n != null && GetFlag(n, "ismember") ? n : null;
}

/* Note that the expression being parsed names 'name', which is not in scope in the wrapper if the expression is in a
   trailing return type and 'name' is a parameter of the function or a member of its class. */
private static void note_name_in_trailing_rettype(Doh name) {
  if (trailing_rettype_state.parsing != 0 && (trailing_rettype_parm(name) != null || class_member_named(name) != null))
    trailing_rettype_state.decltype_mentions_local = 1;
}

/* Note that the expression being parsed uses 'this', which is not in scope in the wrapper if the expression is in a
   trailing return type. */
private static void note_this_in_trailing_rettype() {
  if (trailing_rettype_state.parsing != 0)
    trailing_rettype_state.decltype_mentions_local = 1;
}

/* Note the names in 'text', part of the expression being parsed that the grammar skips as text, such as the index of a
   subscript or the arguments of a call, see note_name_in_trailing_rettype().  A name after '.', '->' or '::' is not one
   in scope.  A private scanner reads the text, as in literal_type_code(). */
private static void note_names_in_trailing_rettype(String text) {
  Scanner scanner;
  String copy;
  int previous = 0;
  int tok;
  if (trailing_rettype_state.parsing == 0)
    return;
  scanner = NewScanner();
  copy = Copy(text);
  Seek(copy, 0, SEEK_SET);
  Scanner_push(scanner, copy);
  while ((tok = Scanner_token(scanner)) > 0) {
    if (tok == SWIG_TOKEN_COMMENT || tok == SWIG_TOKEN_ENDLINE)
      continue;
    if (tok == SWIG_TOKEN_ID && previous != SWIG_TOKEN_PERIOD && previous != SWIG_TOKEN_ARROW && previous != SWIG_TOKEN_DCOLON) {
      if (Equal(Scanner_text(scanner), "this"))
        note_this_in_trailing_rettype();
      else
        note_name_in_trailing_rettype(Scanner_text(scanner));
    }
    previous = tok;
  }
  DelScanner(scanner);
  Delete(copy);
}

/* The template parameter named 'name' of the template declaration being parsed, or of the class template it is a
   member of, or 0 if there is none. */
private static Parm template_parameter_named(String name) {
  Parm p = ParmList_find_name(template_parameters, name);
  if (p == null && currentOuterClass != null)
    p = ParmList_find_name(Getattr(currentOuterClass, "template_parameters"), name);
  return p;
}

/* Whether the template parameter 'p' is a type template parameter, the 'T' of 'template<class T>'. */
private static bool template_parm_is_type(Parm p) {
  SwigType type = Getattr(p, "type");
  return Equal(type, "typename") || Equal(type, "class");
}

/* Whether 'name' is a type template parameter of the template declaration being parsed. */
private static bool names_type_template_parameter(String name) {
  Parm p = template_parameter_named(name);
  return p != null && template_parm_is_type(p);
}

/* Whether the template parameter 'p' is a non-type template parameter, the 'N' of 'template<int N>' or
   'template<auto N>'.  A template template parameter, flagged by the templateparameter rule, and a pack are neither. */
private static bool template_parm_is_nontype(Parm p) {
  SwigType type = Getattr(p, "type");
  return type != null && !template_parm_is_type(p) && !SwigType_isvariadic(type) && !GetFlag(p, "templatetemplate");
}

/* The type of an id-expression naming non-type template parameter 'name': its declared type without top level
   cv-qualifiers, 'decltype(name)' for 'template<auto N>' for the instantiation to resolve, or 0 for any other name. */
private static SwigType nontype_template_parameter_type(String name) {
  Parm p = template_parameter_named(name);
  SwigType type;
  if (p == null || !template_parm_is_nontype(p))
    return null;
  type = Getattr(p, "type");
  return SwigType_isauto(type) ? SwigType_new_decltype(name) : SwigType_remove_qualifier(Copy(type));
}

/* The T_* code of non-type template parameter 'name', which the expression grammar would otherwise look up in the
   symbol table, or 0 when 'name' is not such a parameter.  T_UNKNOWN for 'template<auto N>', whose type is not known. */
private static int nontype_template_parameter_type_code(String name) {
  Parm p = template_parameter_named(name);
  if (p == null || !template_parm_is_nontype(p))
    return 0;
  return SwigType_isauto(Getattr(p, "type")) ? T_UNKNOWN : value_type_code(Getattr(p, "type"));
}

/* The enumerator named by the qualified 'name' when it is 'E::X' for an unscoped enumeration 'E', whose enumerators
   are in the enclosing scope and so are not found by looking 'name' up, or 0 if 'name' is not such a name. */
private static Node qualified_unscoped_enumerator(String name) {
  String prefix = Swig_scopename_prefix(name);
  Node item = null;
  if (prefix != null) {
    Node e = Swig_symbol_clookup(prefix, null);
    if (e != null && Equal(nodeType(e), "enum") && !GetFlag(e, "scopedenum")) {
      String last = Swig_scopename_last(name);
      item = Swig_symbol_clookup(last, Getattr(e, "sym:symtab"));
      if (item == null || !Equal(nodeType(item), "enumitem") || parentNode(item) != e)
        item = null;
      Delete(last);
    }
    Delete(prefix);
  }
  return item;
}

/* A copy of the type the declaration 'n' was declared with, with its declarator applied, see symbol_full_type().
   Returns 0 when 'n' has no type. */
private static SwigType node_full_type(Node n) {
  SwigType type;
  String storage;
  if (Equal(nodeType(n), "enumitem")) {
    /* For an enumitem, the "type" attribute gives us the underlying integer type - we want the "type"
     * attribute from the enum itself, which is "parentNode". */
    n = Getattr(n, "parentNode");
  }
  if (Getattr(n, "type") == null)
    return null;
  type = Swig_full_type(n);
  if (Equal(nodeType(n), "enum") && Getattr(n, "name") != null && SwigType_isenum(type)) {
    /* The "type" of an enum names it unqualified, as in 'enum NE' for the enum 'NE' of namespace 'N', which does not
     * name it outside of its scope.  An enum has no declarator, so this is the whole type. */
    String scope = Swig_symbol_qualified(n);
    if (Len(scope) > 0) {
      Clear(type);
      Printf(type, "enum %s::%s", scope, Getattr(n, "name"));
    }
    Delete(scope);
  }
  storage = Getattr(n, "storage");
  if (storage != null && Strstr(storage, "constexpr") >= 0 && !SwigType_isconst(type)) {
    /* A 'constexpr' object is const, but SWIG keeps constexpr in the "storage" attribute rather than in the
     * type, so add the qualifier that taking the address of the object has to see. */
    SwigType_add_qualifier(type, "const");
  }
  return type;
}

/* Look 'name' up as a function parameter of a trailing return type being parsed, then as a non-type template
   parameter, then in the symbol table, and return a copy of the type it was declared with, with its declarator
   applied, so that the 'pg' of 'int *pg;' gives 'p.int' and not just the 'int' held in the "type" attribute.
   Returns 0 when the name is not in scope. */
private static SwigType symbol_full_type(String name) {
  Node n;
  SwigType type = trailing_rettype_parm_type(name);
  if (type == null)
    type = nontype_template_parameter_type(name);
  if (type != null)
    return type;
  n = Swig_symbol_clookup(name, null);
  if (n == null)
    n = qualified_unscoped_enumerator(name);
  return n != null ? node_full_type(n) : null;
}

/* The type of 'this->name' in the class being parsed, which is the type the data member 'name' is declared with, or 0
   if 'name' is not a data member. */
private static SwigType this_member_type(Doh name) {
  Node n = class_member_named(name);
  if (n == null || !Equal(nodeType(n), "cdecl") || SwigType_isfunction(Getattr(n, "decl")))
    return null;
  return node_full_type(n);
}

/* Whether 'n', found in the C symbol table, is a function with no overloads, so a call to it needs no overload resolution.
   Unlike "sym:overloaded", that table chains every declaration of the name, whether %ignore or %rename apply to it or not. */
private static bool is_function_not_overloaded(Node n) {
  return n != null && Equal(nodeType(n), "cdecl") && SwigType_isfunction(Getattr(n, "decl")) && Getattr(n, "csym:nextSibling") == null;
}

/* The type of a call to the member function 'name' of the class being parsed, which is its return type, or 0 if
   'name' is not a member function or is overloaded, as the call is not resolved. */
private static SwigType member_call_type(Doh name) {
  Node n = class_member_named(name);
  return is_function_not_overloaded(n) ? Swig_function_return_type(n) : null;
}

/* The type of the C-style cast '(t) e', which is 't' qualified, without its top level cv-qualifiers unless it is a
   reference, a cast to a non-reference type giving a prvalue. */
private static SwigType c_style_cast_type(SwigType t) {
  SwigType type = Swig_symbol_type_qualify(t, null);
  if (!SwigType_isanyreference(type))
    SwigType_remove_qualifier(type);
  return type;
}

/* A copy of the type 'type' without its reference, which a typedef can hide, as the 'reference' member typedef of a
   container does, when the copy is reduced through the typedefs.  An expression of type 'type' has the copy's type. */
private static SwigType referred_type(SwigType type) {
  SwigType t = SwigType_remove_reference(Copy(type));
  SwigType resolved = Swig_symbol_typedef_reduce(t, Swig_symbol_current());
  if (SwigType_isanyreference(resolved)) {
    Delete(t);
    return SwigType_remove_reference(resolved);
  }
  Delete(resolved);
  return t;
}

/* Whether 'type' is an lvalue reference, which a typedef can hide, see referred_type(). */
private static bool is_lvalue_reference_type(SwigType type) {
  SwigType resolved = Swig_symbol_typedef_reduce(type, Swig_symbol_current());
  bool lvalue_reference = SwigType_isreference(resolved);
  Delete(resolved);
  return lvalue_reference;
}

/* The type of '*e', where 'type' is the type of 'e': an lvalue of the type pointed to, or of the element of an array,
   and so a reference to it, which decltype keeps and auto drops.  Returns 0 if 'type' is not a pointer to an object
   type or an array, or is 0. */
private static SwigType dereference_type(SwigType type) {
  SwigType element;
  SwigType resolved;
  SwigType qualifier = null;
  if (type == null)
    return null;
  element = referred_type(type);
  /* A typedef can hide the pointer or array, as in adjust_parm_type(). */
  resolved = Swig_symbol_typedef_reduce(element, Swig_symbol_current());
  Delete(element);
  if (SwigType_isqualifier(resolved))
    qualifier = SwigType_pop(resolved);
  if (SwigType_isarray(resolved)) {
    SwigType_del_array(resolved);
    /* The cv-qualifiers of an array, which a typedef of an array type can carry, are those of its elements. */
    if (qualifier != null) {
      String cv = SwigType_parm(qualifier);
      SwigType_add_qualifier(resolved, cv);
      Delete(cv);
    }
    Delete(qualifier);
    return SwigType_add_reference(resolved);
  }
  Delete(qualifier);
  if (SwigType_ispointer(resolved)) {
    Delete(SwigType_pop(resolved));
    if (!SwigType_isfunction(resolved) && SwigType_type(resolved) != T_VOID)
      return SwigType_add_reference(resolved);
  }
  Delete(resolved);
  return null;
}

/* The type of calling the operator[] of the class 'type', which is the return type when the class declares exactly one
   operator[], or 0 when it declares none or several, as SWIG does not resolve the call, or 'type' is not a class. */
private static SwigType class_subscript_type(SwigType type) {
  SwigType name = SwigType_remove_qualifier_reference(Copy(type));
  Node n = Swig_symbol_clookup_resolve_typedef(name, null);
  SwigType result = null;
  Delete(name);
  n = n != null && Equal(nodeType(n), "class") ? Swig_symbol_clookup_local("operator []", Getattr(n, "symtab")) : null;
  if (is_function_not_overloaded(n) && !GetFlag(n, "isextendmember")) {
    /* The return type is written as in the class, where a member typedef needs no qualification. */
    SwigType rettype = Swig_function_return_type(n);
    result = Swig_symbol_type_qualify(rettype, Getattr(n, "sym:symtab"));
    Delete(rettype);
  }
  return result;
}

/* The type of 'e[i]', where 'type' is the type of 'e': that of '*e' for an array or pointer, see dereference_type(), or
   of calling the operator[] of a class, see class_subscript_type().  Returns 0 for any other type, or if 'type' is 0. */
private static SwigType subscript_type(SwigType type) {
  SwigType element = dereference_type(type);
  if (element == null && type != null)
    element = class_subscript_type(type);
  return element;
}

/* The type of '&e', where 'type' is the type of 'e', which is a pointer to it, or to what it refers to, as there is no
   such thing as a pointer to a reference, or 0 when 'type' is 0. */
private static SwigType address_type(SwigType type) {
  return type != null ? SwigType_add_pointer(referred_type(type)) : null;
}

/* The type of '&name' for id-expression 'name', 'parenthesised' or not: 'int *' for '&g' with 'g' an 'int' or 'int &',
   'int Pt::*' for '&Pt::a' but not '&(Pt::a)', or 0 when 'name' is out of scope, overloaded or has no member pointer type. */
private static SwigType address_of_name_type(String name, int parenthesised) {
  SwigType type;
  SwigType named;
  Node n = parenthesised == 0 && Swig_scopename_check(name) ? Swig_symbol_clookup(name, null) : null;
  if (n != null && GetFlag(n, "ismember") && !Swig_storage_isstatic(n)) {
    String cls = Swig_symbol_qualified(n);
    type = null;
    if (Len(cls) > 0 && Equal(nodeType(n), "cdecl") && Getattr(n, "sym:overloaded") == null && !GetFlag(n, "isextendmember"))
      type = symbol_full_type(name);
    if (type != null && SwigType_isanyreference(type)) {
      Delete(type);
      type = null;
    }
    if (type != null) {
      SwigType mp = NewStringEmpty();
      SwigType_add_memberpointer(mp, cls);
      SwigType_push(type, mp);
      Delete(mp);
    }
    Delete(cls);
    return type;
  }
  /* The first overload found is no more the answer than any other.  A parameter of the same name hides the overloads. */
  n = trailing_rettype_parm(name) != null ? null : Swig_symbol_clookup(name, null);
  if (n != null && Getattr(n, "sym:overloaded") != null)
    return null;
  named = symbol_full_type(name);
  type = address_type(named);
  Delete(named);
  return type;
}

/* C++ decltype/auto type deduction.  Returns a new type, or 0 when the expression is not one a type can be
   deduced from.  'unwrap_parentheses' says whether parentheses around the whole expression can be ignored, which
   they can for the type an 'auto' variable deduces but not for the type a decltype names. */
private static SwigType deduce_type(in Define dtype, int unwrap_parentheses) {
  SwigType deduced;
  if (dtype.newtype != null)
    return Copy(dtype.newtype);
  if (dtype.untyped != 0 || dtype.val == null)
    return null;
  if (dtype.idexpr != null && (unwrap_parentheses != 0 || dtype.unparenthesised == null)) {
    deduced = symbol_full_type(dtype.idexpr);
    if (deduced != null) {
      /* The name of a function is not something a variable or a decltype can be deduced from.  The summary code
       * is the code of the function's return type, so it is not an answer here either. */
      if (SwigType_isfunction(deduced)) {
        Delete(deduced);
        return null;
      }
      return deduced;
    }
  }
  if (dtype.type != T_AUTO && dtype.type != T_UNKNOWN) {
    /* Try to deduce the type from the T_* type code.  The code summarises a type rather than describing it, so
     * it only answers for the types NewSwigType() rebuilds, the fundamental ones. */
    deduced = NewSwigType(dtype.type);
    if (Len(deduced) > 0)
      return deduced;
    Delete(deduced);
  }
  return null;
}

/* Clear what 'dtype' records of the form of the expression it was copied from, and that it has no type, for an action
   that builds a new expression on top of that one, such as a cast or a unary operator. */
private static void clear_expression_form(ref Define dtype) {
  dtype.untyped = 0;
  dtype.idexpr = null;
  dtype.unparenthesised = null;
  dtype.literal = LITERAL_NONE;
  dtype.literalprefix = SWIG_LITERAL_ORDINARY;
}

/* The expression with value 'text' and T_* code 'type_code' when the grammar skipped it as raw text, as in 'auto v{(x)};'.
   The text inside any enclosing parentheses is taken to be an id-expression, or with a leading '&' the address of one,
   never a literal, whose decoded value is unknown. */
private static Define expression_dtype_from_text(String text, int type_code) {
  Define dtype = default_dtype;
  String expr;
  dtype.val = text;
  dtype.type = type_code;
  dtype.unparenthesised = Swig_cparse_trim_parenthesis(text);
  expr = dtype.unparenthesised != null ? dtype.unparenthesised : text;
  if (Len(expr) > 1 && Char(expr)[0] == '&') {
    String operand = NewString(Char(expr).Substring(1));
    String name;
    Swig_cparse_trim_whitespace(operand);
    name = Swig_cparse_trim_parenthesis(operand);
    dtype.newtype = address_of_name_type(name != null ? name : operand, name != null ? 1 : 0);
    dtype.untyped = dtype.newtype == null ? 1 : 0;
    Delete(name);
    Delete(operand);
  } else {
    dtype.idexpr = expr;
  }
  return dtype;
}

/* Set "argtype", the type 'decltype(N)' names, on each %template argument in 'args' for a placeholder non-type template
   parameter 'N' of 'template<auto N>' in 'tparms'.  A default argument has no type code to deduce it from, so gets none. */
private static void set_placeholder_template_argument_types(ParmList args, ParmList tparms) {
  Parm p;
  for (p = args; p != null; p = nextSibling(p)) {
    Parm tp = ParmList_find_name(tparms, Getattr(p, "name"));
    if (tp != null && SwigType_isauto(Getattr(tp, "type")) && Getattr(p, "valuetypecode") != null) {
      /* The argument has been qualified since it was parsed, so its form is read off its text. */
      Define dtype = expression_dtype_from_text(Getattr(p, "value"), GetInt(p, "valuetypecode"));
      SwigType type = deduce_type(dtype, 1);
      if (type != null)
        Setattr(p, "argtype", SwigType_remove_qualifier(type));
      Delete(type);
      Delete(dtype.unparenthesised);
      Delete(dtype.newtype);
    }
  }
}

/* Whether 'type' names an enumeration */
private static bool type_names_enum(SwigType type) {
  SwigType @base = SwigType_base(type);
  Node n = Swig_symbol_clookup_resolve_typedef(@base, null);
  bool names_enum = n != null && Equal(nodeType(n), "enum");
  Delete(@base);
  return names_enum;
}

/* The type 'decltype' names for a parenthesised id-expression such as 'decltype((gp))': an lvalue reference to the name's
   declared type, or an enumerator's enumeration.  0 if not a variable or enumerator, for the caller to use the type code. */
private static SwigType decltype_parenthesised_name_type(in Define dtype) {
  String name = dtype.idexpr;
  SwigType type;
  SwigType referred;
  Node n;
  int code;
  int enumerator = 0;

  if (dtype.unparenthesised == null || name == null)
    return null;
  /* A parameter of a trailing return type being parsed is a variable too, and hides anything of the same name. */
  if (trailing_rettype_parm(name) != null) {
    type = symbol_full_type(name);
  } else {
    n = Swig_symbol_clookup(name, null);
    if (n == null)
      n = qualified_unscoped_enumerator(name);
    enumerator = n != null && Equal(nodeType(n), "enumitem") ? 1 : 0;
    type = n != null && (enumerator != 0 || Equal(nodeType(n), "cdecl")) ? symbol_full_type(name) : null;
  }
  if (type == null || enumerator != 0)
    return type;
  if (SwigType_isfunction(type) || SwigType_isauto(type)) {
    Delete(type);
    return null;
  }

  /* A name declared with a reference, which a typedef can hide, already denotes an lvalue of the referred-to type, so
   * the reference the parentheses call for is the one it has. */
  referred = referred_type(type);
  Delete(type);
  type = referred;

  /* Added only where the variable is wrapped through a pointer anyway: a scalar, array, string or enumeration is wrapped
   * by value, and the reference would make it an opaque SWIGTYPE for no gain, as an 'int&' behaves as an 'int'. */
  code = SwigType_type(type);
  if (code == T_POINTER || code == T_MPOINTER || (code == T_USER && !type_names_enum(type)))
    SwigType_add_reference(type);
  return type;
}

/* The type 'decltype(e)' names for the expression 'e' that 'dtype' describes, which is also the type that
   'decltype(auto) v = e;' deduces.  Returns a new type, or 0 when no type can be deduced. */
private static SwigType decltype_type(in Define dtype) {
  SwigType type = decltype_parenthesised_name_type(dtype);
  return type != null ? type : deduce_type(dtype, 0);
}

/* The type 'decltype(e)' names when no type can be deduced from 'e', given 'operand', the raw text of '(e)', from which
   the parentheses are removed.  Warns unless 'e' names a local, see trailing_rettype_state. */
private static SwigType undeduced_decltype_type(String operand) {
  Delitem(operand, 0);
  Delitem(operand, DOH_END);
  if (trailing_rettype_state.decltype_mentions_local != 0) {
    /* The declaration is ignored with a warning instead. */
    Delete(trailing_rettype_state.unusable);
    trailing_rettype_state.unusable = Copy(operand);
  } else {
    Swig_warning(WARN_CPP11_DECLTYPE, cparse_file, cparse_line, "Unable to deduce decltype for '%s'.\n", operand);
  }
  return SwigType_new_decltype(operand);
}

/* Whether the initialiser 'dtype' is a parenthesised name of something in scope, as in 'decltype(auto) r = (object);',
   whose decltype is an lvalue reference that a type deduced from the name alone would be missing. */
private static bool initialiser_is_parenthesised_name(in Define dtype) {
  SwigType named;
  bool parenthesised_name;
  if (dtype.unparenthesised == null || dtype.idexpr == null)
    return false;
  named = symbol_full_type(dtype.idexpr);
  parenthesised_name = named != null;
  Delete(named);
  return parenthesised_name;
}

/* Whether the initialiser 'dtype' is a string literal, optionally parenthesised, with the decoded text giving its length.
   T_STRING alone does not say so, as a cast to 'const char *', '&c' and '"text" + 1' summarise to it too. */
private static bool initialiser_is_string_literal(in Define dtype) {
  return dtype.literal == LITERAL_STRING && (dtype.type == T_STRING || dtype.type == T_WSTRING) && dtype.stringval != null;
}

/* Whether the initialiser 'dtype' is an lvalue: an id-expression naming an object, optionally parenthesised, a string
   literal, or an expression whose type the grammar gives as an lvalue reference, as for a dereference or a subscript.
   Other literals and enumerators are prvalues, and SWIG does not track any other expression's value category. */
private static bool initialiser_is_lvalue(in Define dtype) {
  Node n;
  if (initialiser_is_string_literal(dtype) || (dtype.newtype != null && is_lvalue_reference_type(dtype.newtype)))
    return true;
  n = dtype.idexpr != null ? Swig_symbol_clookup(dtype.idexpr, null) : null;
  if (n != null && Equal(nodeType(n), "cdecl")) {
    SwigType decl = Getattr(n, "decl");
    return decl == null || !SwigType_isfunction(decl);
  }
  return false;
}

/* An rvalue reference declarator on an 'auto' placeholder is a forwarding reference, which collapses to an lvalue
   reference when the initialiser is an lvalue, so 'auto&& r = g;' declares an 'int&'.  Adjusts 'decl' in place. */
private static void collapse_forwarding_reference(SwigType decl, in Define dtype) {
  if (SwigType_isrvalue_reference(decl) && initialiser_is_lvalue(dtype)) {
    Delete(SwigType_pop(decl));
    SwigType_add_reference(decl);
  }
}

/* Deduce the type the 'auto' placeholder stands for in a variable declaration, given 'initialiser_type', the type
   deduced from the initialiser, and 'decl', the declarator the placeholder carries.  The declarator decoration is
   not part of the placeholder: for 'auto* p = pg;' with 'pg' declared 'int *', the placeholder stands for 'int'
   and the 'p.' belongs to the declarator, so the decoration is matched against the initialiser type and removed.
   A reference declarator binds to the initialiser rather than being deduced from it, so the 'auto&' of
   'auto& r = g;' with 'g' an 'int' leaves 'int' too.  Returns 0 when the declarator does not match the
   initialiser type, which is not valid C++ anyway. */
private static SwigType deduce_auto_placeholder(SwigType initialiser_type, SwigType decl) {
  /* An id-expression naming a reference has the type it refers to, so 'auto x = r;' with 'r' an 'int&' deduces 'int',
   * also when a typedef hides the reference.  Only 'decltype(auto)' keeps the reference, and that does not come here. */
  SwigType placeholder = referred_type(initialiser_type);
  SwigType remaining = Copy(decl);
  SwigType resolved;
  bool matched = true;
  bool reference;

  reference = SwigType_isanyreference(remaining);
  SwigType_remove_reference(remaining);

  resolved = Swig_symbol_typedef_reduce(placeholder, Swig_symbol_current());
  if (!Equal(resolved, placeholder) &&
      (Len(remaining) > 0 || (!reference && (SwigType_isqualifier(resolved) || SwigType_isarray(resolved) || SwigType_isfunction(resolved))))) {
    Delete(placeholder);
    placeholder = resolved;
  } else {
    Delete(resolved);
  }

  if (!reference) {
    /* Deduction drops the top level cv-qualifiers of the initialiser unless the variable is a reference, so
     * 'auto x = cg;' with 'cg' declared 'const int' deduces 'int' while 'auto& r = cg;' deduces 'const int'. */
    SwigType_remove_qualifier(placeholder);
    /* An array decays to a pointer to its first element unless the variable is a reference, so 'auto p = arr;'
     * with 'arr' an 'int[4]' deduces 'int *' while 'auto& r = arr;' deduces 'int (&)[4]'. */
    if (SwigType_isarray(placeholder)) {
      Delete(SwigType_pop(placeholder));
      SwigType_add_pointer(placeholder);
    }
    /* A function decays to a function pointer, but the name of a function is not deduced from, see deduce_type(),
     * and the one declared with a function typedef is no different. */
    if (SwigType_isfunction(placeholder))
      matched = false;
  }

  while (matched && Len(remaining) > 0) {
    SwigType op = SwigType_pop(remaining);
    /* A cv-qualifier in the declarator, as in the 'auto* const' of 'auto* const p = pg;', qualifies the variable
     * rather than the placeholder, so there is nothing in the initialiser type to match it against. */
    if (!SwigType_isqualifier(op)) {
      SwigType initialiser_op = SwigType_pop(placeholder);
      if (initialiser_op == null || !Equal(op, initialiser_op))
        matched = false;
      Delete(initialiser_op);
    }
    Delete(op);
  }

  Delete(remaining);
  if (!matched || Len(placeholder) == 0) {
    Delete(placeholder);
    placeholder = null;
  }
  return placeholder;
}

/* Whether the initialiser 'dtype' is a wide character literal, optionally parenthesised.  Every prefixed character
   literal reaches the grammar as a wide one. */
private static bool initialiser_is_wide_character_literal(in Define dtype) {
  return dtype.literal == LITERAL_CHARACTER && dtype.type == T_WCHAR && dtype.stringval != null;
}

/* The encoding prefix 'prefix' of a string or character literal, a SWIG_LITERAL_* value, without SWIG_LITERAL_RAW,
   which says nothing of the character type. */
private static int literal_encoding(int prefix) {
  return prefix & ~SWIG_LITERAL_RAW;
}

/* Whether the encoding prefix 'prefix' of a string or character literal gives it one of the char8_t, char16_t and
   char32_t character types, which SWIG has no type for, rather than char or wchar_t. */
private static bool unsupported_literal_prefix(int prefix) {
  int encoding = literal_encoding(prefix);
  return encoding == SWIG_LITERAL_UTF8 || encoding == SWIG_LITERAL_UTF16 || encoding == SWIG_LITERAL_UTF32;
}

/* The spelling of the encoding prefix 'prefix' of a string or character literal, such as "u8R" for u8R"(text)". */
private static String literal_prefix_spelling(int prefix) {
  string encoding = "";
  switch (literal_encoding(prefix)) {
  case SWIG_LITERAL_WIDE:
    encoding = "L";
    break;
  case SWIG_LITERAL_UTF8:
    encoding = "u8";
    break;
  case SWIG_LITERAL_UTF16:
    encoding = "u";
    break;
  case SWIG_LITERAL_UTF32:
    encoding = "U";
    break;
  }
  return NewStringf("%s%s", encoding, (prefix & SWIG_LITERAL_RAW) != 0 ? "R" : "");
}

/* The rank of the encoding prefix 'prefix' in giving a run of adjacent string literals its character type: a u8, u or
   U prefix outranks an L prefix, which outranks none. */
private static int literal_prefix_rank(int prefix) {
  if (unsupported_literal_prefix(prefix))
    return 2;
  return literal_encoding(prefix) == SWIG_LITERAL_WIDE ? 1 : 0;
}

/* Append the string literal 'piece' to 'run', the adjacent string literals before it, which make one literal.  Its
   prefix is the first of the highest rank, the u8 of both u8"a" u8"b" and R"(a)" u8"b". Ordinary string literals
   joined to a wide one make a wide literal, so their wide text is used, in which a numeric escape sequence above 0x7F
   is one wide character, as it is in a wide literal, rather than one byte of a UTF-8 encoding. */
private static void append_string_literal(ref Literal run, Literal piece) {
  bool run_wide = literal_encoding(run.prefix) == SWIG_LITERAL_WIDE;
  bool piece_wide = literal_encoding(piece.prefix) == SWIG_LITERAL_WIDE;
  if (piece_wide && !run_wide && run.widetext != null) {
    Delete(run.text);
    run.text = run.widetext;
    run.widetext = null;
  } else if (!piece_wide && !run_wide && (run.widetext != null || piece.widetext != null)) {
    if (run.widetext == null)
      run.widetext = Copy(run.text);
    Append(run.widetext, piece.widetext != null ? piece.widetext : piece.text);
  }
  Append(run.text, run_wide && piece.widetext != null ? piece.widetext : piece.text);
  if (literal_prefix_rank(piece.prefix) > literal_prefix_rank(run.prefix))
    run.prefix = piece.prefix;
  Delete(piece.text);
  Delete(piece.widetext);
}

/* The array type of the string literal initialiser 'dtype', such as 'const char [5]' for "text", the bound counting the
   decoded characters and the null, or 0 for a literal whose character type SWIG has no type for. */
private static SwigType string_literal_type(in Define dtype) {
  SwigType type;
  String bound;

  if (unsupported_literal_prefix(dtype.literalprefix))
    return null;
  type = NewString(dtype.type == T_WSTRING ? "wchar_t" : "char");
  bound = NewStringf("%d", (dtype.type == T_WSTRING ? Swig_utf8_length(dtype.stringval) : Len(dtype.stringval)) + 1);
  SwigType_add_qualifier(type, "const");
  SwigType_add_array(type, bound);
  Delete(bound);
  return type;
}

/* The type of an 'auto' variable declared with declarator 'decl' and initialised by 'dtype', which is the type
   deduced from the initialiser with the declarator decoration removed and the placeholder's own cv-qualifier
   added back.  Returns 0 when the initialiser is not one a type can be deduced from.  A function declarator makes
   the placeholder a deduced return type rather than a variable type, as in 'auto f() = delete;', and there is
   then nothing to deduce it from. */
private static SwigType auto_variable_type(in Define dtype, SwigType decl, String qualifier, int isdecltypeauto) {
  SwigType type = null;
  SwigType initialiser_type;

  if ((initialiser_is_string_literal(dtype) || initialiser_is_wide_character_literal(dtype)) && unsupported_literal_prefix(dtype.literalprefix)) {
    /* The u8, u and U prefixes give a literal one of the char8_t, char16_t and char32_t character types. */
    return null;
  }
  if (isdecltypeauto != 0 && initialiser_is_string_literal(dtype)) {
    /* A string literal is an lvalue of array type ([expr.prim.literal]/1, [lex.string]/5), so 'decltype(auto) s = "text";'
     * declares a reference to the array ([dcl.type.decltype]/1.5), not the 'const char *' that 'auto' deduces. */
    type = string_literal_type(dtype);
    if (type != null)
      SwigType_add_reference(type);
    return type;
  }
  if (isdecltypeauto == 0 && Equal(decl, "r.") && initialiser_is_string_literal(dtype)) {
    /* A reference binds to the literal's array, so 'auto& s = "text";' declares a 'const char (&)[5]'.  A 'const' on the
     * placeholder adds nothing to the const characters; a 'volatile' one is left undeduced. */
    if (qualifier != null && Strstr(qualifier, "volatile") >= 0)
      return null;
    return string_literal_type(dtype);
  }
  if (isdecltypeauto != 0 && initialiser_is_parenthesised_name(dtype)) {
    /* Likewise 'decltype(auto) r = (object);' declares a reference to the object, which is the type that
     * 'decltype((object))' names rather than the type the name was declared with. */
    return decltype_type(dtype);
  }

  initialiser_type = SwigType_isfunction(decl) ? null : deduce_type(dtype, isdecltypeauto == 0 ? 1 : 0);

  if (initialiser_type != null) {
    if (isdecltypeauto != 0) {
      /* 'decltype(auto)' deduces the declared type of the initialiser exactly, keeping the references and the top
       * level cv-qualifiers that 'auto' would drop.  C++ requires the type to be 'decltype(auto)' on its own, so
       * there is no declarator decoration or cv-qualifier of its own to account for. */
      type = Copy(initialiser_type);
    } else {
      type = deduce_auto_placeholder(initialiser_type, decl);
    }
    Delete(initialiser_type);
  }
  if (type != null && qualifier != null) {
    /* A cv-qualifier on the declaration replaces the deduced top level cv-qualifiers, so 'const auto &x = cg;' with 'cg' a 'const int' is 'const int &'. */
    SwigType_push(SwigType_remove_qualifier(type), qualifier);
  }
  return type;
}

/* Whether the types deduced for two declarators of one 'auto' declaration are certainly different types, rather
   than two spellings SWIG cannot yet tell denote the same type.  Only the fundamental types are spelled
   canonically while a declaration is being parsed: the 'myint' of 'typedef int myint;' is a different string to
   'int' but the same type, and the typedef is not resolvable yet, so anything not a fundamental type is left
   alone rather than reported as a mismatch. */
private static bool auto_types_differ(SwigType type1, SwigType type2) {
  int code1 = SwigType_type(type1);
  int code2 = SwigType_type(type2);
  if (code1 == T_USER || code2 == T_USER || code1 == T_UNKNOWN || code2 == T_UNKNOWN)
    return false;
  return code1 != code2;
}

/* Set the type of every variable declared by one 'auto' declaration, given the chain of declarator nodes starting
   at 'first' and 'first_dtype', the initialiser the grammar evaluated for the first of them.

   C++ deduces a single type for the whole declaration - N4861 [dcl.spec.auto] paragraph 7 makes the program
   ill-formed when the declarators do not all deduce the same type - so a declarator whose own initialiser is not
   one SWIG can deduce from takes the type its siblings deduced.  Only when no declarator at all deduces a type is
   the placeholder left in place, for add_symbols() to ignore each variable with a warning naming its own
   initialiser.  A declarator that deduces a different type to the declaration is marked so that add_symbols() can
   report the inconsistency; it keeps the type its own initialiser deduced, which is the best guess available.

   The declarators after the first are read back from the parse tree, which holds the text of the initialiser and what
   the grammar evaluated for it, see c_decl_list_tail, so each initialiser deduces exactly what it would as the first. */
private static void set_auto_variable_types(Node first, in Define first_dtype, String qualifier, String conceptid, int isdecltypeauto) {
  SwigType declaration_type = null;
  Node n;

  for (n = first; n != null; n = nextSibling(n)) {
    Define dtype = default_dtype;
    SwigType type;
    if (n == first) {
      dtype = first_dtype;
    } else {
      dtype.val = Getattr(n, "value");
      dtype.stringval = Getattr(n, "stringval");
      dtype.type = GetInt(n, "initialisertypecode");
      dtype.newtype = Getattr(n, "initialisernewtype");
      dtype.untyped = GetFlag(n, "initialiseruntyped") ? 1 : 0;
      dtype.idexpr = Getattr(n, "initialiseridexpr");
      dtype.unparenthesised = Getattr(n, "initialiserunparenthesised");
      dtype.literal = GetInt(n, "initialiserliteral");
      dtype.literalprefix = GetInt(n, "initialiserliteralprefix");
    }
    if (isdecltypeauto == 0)
      collapse_forwarding_reference(Getattr(n, "decl"), dtype);
    type = auto_variable_type(dtype, Getattr(n, "decl"), qualifier, isdecltypeauto);
    if (type != null && names_type_template_parameter(type)) {
      /* The argument given for 'T' can have a reference or cv-qualifiers that the variable does not deduce, so
       * these are removed once instantiated, see cparse_postprocess_expanded_template(). */
      SetFlag(n, "autodependent");
    }
    if (type != null) {
      Setattr(n, "autotype", type);
      if (declaration_type == null)
        declaration_type = Copy(type);
      Delete(type);
    } else if ((initialiser_is_string_literal(dtype) || initialiser_is_wide_character_literal(dtype)) && unsupported_literal_prefix(dtype.literalprefix)) {
      String prefix = literal_prefix_spelling(dtype.literalprefix);
      Setattr(n, "autoliteralprefix", prefix);
      Setattr(n, "autoliteralkind", dtype.type == T_WCHAR ? "character" : "string");
      Delete(prefix);
    }
  }

  for (n = first; n != null; n = nextSibling(n)) {
    SwigType type = Getattr(n, "autotype");
    if (type != null && declaration_type != null && !Equal(type, declaration_type) && auto_types_differ(type, declaration_type))
      Setattr(n, "autotypemismatch", declaration_type);
    if (type == null)
      type = declaration_type;
    if (type != null) {
      Setattr(n, "type", type);
      Setattr(n, "valuetype", type);
    } else {
      SwigType holder = auto_type_holder_type(qualifier, conceptid);
      Setattr(n, "type", holder);
      Setattr(n, "valuetype", holder);
      Delete(holder);
    }
    /* The type-constraint constrains the variable whether or not the placeholder was deduced, so it is kept on
     * every declarator of the declaration, not just on the ones left with an undeduced placeholder type. */
    set_concept_constraint(n, conceptid);
    Delattr(n, "autotype");
  }
  Delete(declaration_type);
}

/* The T_* code a named cast casts to, that is the code for the 'double' of 'static_cast<double>(y)',
   or 0 when 't' is not one of the four named casts or the cast is to a type no T_* code describes.  A named cast
   is spelled like a template-id, so it reaches the grammar as a template type. */
private static int named_cast_type_code(SwigType t) {
  int code = 0;
  String prefix;
  if (!SwigType_istemplate(t))
    return 0;
  prefix = SwigType_templateprefix(t);
  if (Equal(prefix, "static_cast") || Equal(prefix, "const_cast") || Equal(prefix, "dynamic_cast") || Equal(prefix, "reinterpret_cast")) {
    List parms = SwigType_parmlist(t);
    if (parms != null && Len(parms) == 1) {
      SwigType cast_to = Getitem(parms, 0);
      code = SwigType_type(cast_to);
      if (code == T_USER)
        code = 0;
      if (code != 0) {
        /* The code is only a summary of the type, and the caller rebuilds the type from it with
         * NewSwigType().  Both 'char *' and 'const char *' summarise to T_STRING, which rebuilds
         * as 'const char *', so deducing from a code that does not rebuild into the type it came
         * from would silently add a qualifier the cast never had. */
        SwigType rebuilt = NewSwigType(code);
        if (!Equal(rebuilt, cast_to))
          code = 0;
        Delete(rebuilt);
      }
    }
    Delete(parms);
  }
  Delete(prefix);
  return code;
}

/* The type of the functional cast 't(...)' or 't{...}' when the qualified 't' names a class, class template specialisation
   or a typedef of either, as in 'Pt{1, 2}', else 0, as 't(...)' may call a function or a template SWIG has not seen. */
private static SwigType functional_cast_class_type(SwigType t) {
  SwigType reduced;
  bool names_class = false;
  if (SwigType_type(t) != T_USER)
    return null;
  reduced = Swig_symbol_typedef_reduce(t, Swig_symbol_current());
  if (SwigType_issimple(reduced)) {
    Node n;
    if (SwigType_istemplate(reduced)) {
      String tprefix = SwigType_templateprefix(reduced);
      n = Swig_symbol_clookup(tprefix, null);
      names_class = n != null && Equal(nodeType(n), "template") && Equal(Getattr(n, "templatetype"), "class");
      Delete(tprefix);
    } else {
      n = Swig_symbol_clookup(reduced, null);
      /* A class SWIG has seen only a forward declaration of, such as the 'std::string' of the library's
       * std_string.i, is complete wherever the cast compiles. */
      names_class = n != null && (Equal(nodeType(n), "class") || Equal(nodeType(n), "classforward"));
    }
  }
  Delete(reduced);
  return names_class ? Copy(t) : null;
}

/* The type of the functional cast 'type(...)' or 'type{...}', 'qty' being 'type' qualified: 'type' itself for a type
   template parameter, as in 'T(3)', else the class it names, see functional_cast_class_type(), or 0. */
private static SwigType functional_cast_type(SwigType type, SwigType qty) {
  return names_type_template_parameter(type) ? Copy(type) : functional_cast_class_type(qty);
}

/* The initialiser held in the braced initialiser text 'braced', that is the text between the outermost braces
   with any surrounding whitespace removed, so '{ 42 }' gives '42' and '{}' gives an empty string. */
private static String braced_initialiser_value(String braced) {
  String value;
  if (Len(braced) < 2)
    return NewStringEmpty();
  value = NewStringWithSize(Char(braced).Substring(1), Len(braced) - 2);
  Swig_cparse_trim_whitespace(value);
  return value;
}

/* The type of a new-expression allocating 'type_id', a pointer to it or to an array's first element, as in 'int *' for
   'new int[n]'.  0 when SWIG cannot build the pointer, as for an undeduced decltype such as 'new decltype(auto)(x)'. */
private static SwigType new_expression_type(SwigType type_id) {
  SwigType type;
  if (SwigType_isvariadic(type_id) || SwigType_isdecltype(type_id))
    return null;
  type = Copy(type_id);
  if (SwigType_isarray(type))
    Delete(SwigType_pop(type));
  SwigType_add_pointer(type);
  return type;
}

/* The value of the new-expression of 'keyword' ('new' or '::new'), the optional 'placement' text, 'type_id' as written by
   SwigType_str() and 'initializer' text, whose pointer type is 'newtype' or 0 if unknown. */
private static Define new_expression_head_dtype(String keyword, String placement, SwigType type_id, String initializer, SwigType newtype) {
  Define dtype = default_dtype;
  String text = NewStringf("%s ", keyword);
  if (placement != null)
    Append(text, placement);
  if (type_id != null) {
    String type_text = SwigType_str(type_id, null);
    Printf(text, placement != null ? " %s" : "%s", type_text);
    Delete(type_text);
  }
  if (initializer != null)
    Append(text, initializer);
  Delete(keyword);
  Delete(placement);
  Delete(initializer);
  dtype.type = T_UNKNOWN;
  dtype.val = text;
  dtype.newtype = newtype;
  return dtype;
}

/* The value of 'new auto' followed by the initialiser 'text', that is '(e)' or '{e}', 'qualifier' being the placeholder's
   cv-qualifier or 0.  The type allocated is deduced from 'initializer', describing 'e', as for an 'auto' variable, and is
   unknown if 'initializer' is 0, as it is when 'e' is a syntax error. */

private static Define new_auto_expression_head_dtype(String keyword, String qualifier, Define? initializer, String text) {
  SwigType placeholder = NewString("auto");
  SwigType newtype = null;
  Define dtype;
  if (initializer.HasValue) {
    SwigType decl = NewStringEmpty();
    newtype = auto_variable_type(initializer.Value, decl, qualifier, 0);
    if (newtype != null)
      SwigType_add_pointer(newtype);
    Delete(decl);
  }
  if (qualifier != null)
    SwigType_push(placeholder, qualifier);
  dtype = new_expression_head_dtype(keyword, null, placeholder, text, newtype);
  Delete(placeholder);
  return dtype;
}

/* Whether 'lookahead', read ahead after a new-expression, cannot end an initialiser and so starts the rest of it, as the
   '+' of 'new int[3] + 1' or the 'auto' of 'new Numeric auto(5)' does.  The parser must then discard it. */
private static bool new_expression_lookahead_continues(int lookahead) {
  return lookahead != YYEMPTY && lookahead != SEMI && lookahead != COMMA && lookahead != RPAREN;
}

/* The value of an initialiser or default argument starting with the new-expression 'head', 'lookahead' being the token
   read ahead after it or YYEMPTY.  Any rest the grammar does not parse, as in 'new int(5) + 1', is skipped and appended
   to the value, which then deduces no type; a continuing lookahead, which the caller discards, is where the rest starts. */
private static Define new_expression_dtype(Define head, int lookahead) {
  int continues = new_expression_lookahead_continues(lookahead) ? 1 : 0;
  if (lookahead == YYEMPTY || continues != 0) {
    String rest = skip_to_initializer_end(continues);
    if (rest == null)
      Exit(EXIT_FAILURE);
    Swig_cparse_trim_whitespace(rest);
    if (Len(rest) > 0) {
      Printf(head.val, " %s", rest);
      Delete(head.newtype);
      head.newtype = null;
    }
    Delete(rest);
  }
  return head;
}

// Append scanner_ccode to expr.  Some cleaning up of the code may be done.
private static void append_expr_from_scanner(String expr) {
  if (Strchr(scanner_ccode, '"') < 0) {
    // Append scanner_ccode, changing any whitespace character to a space.
    int len = Len(scanner_ccode);
    for (int i = 0; i < len; ++i) {
      char ch = Char(scanner_ccode)[i];
      if (isspace((byte)ch)) ch = ' ';
      Putc(ch, expr);
    }
  } else {
    // The code contains a double quote so leave it be as changing a
    // backslash-escaped linefeed character (i.e. `\` followed by byte 0x0a)
    // in a string literal into a space will insert a space into the string
    // literal's value.  An expression containing a double quote won't work if
    // used in a context where a swig_type_info is generated as the typename
    // gets substituted into a string literal without any escaping which will
    // result in invalid code due to the double quotes.
    Append(expr, scanner_ccode);
  }
  Clear(scanner_ccode);
}

/* The subscript of the expression 'operand' by the '[...]' the scanner has just skipped, which is kept as text: the type
   does not depend on the index, bar the rare 'i[a]' spelling, where the integer 'i' deduces no type. */
private static Define subscript_dtype(in Define operand) {
  Define dtype = default_dtype;
  /* The type of a string literal is its array, which its T_* code does not describe. */
  SwigType operand_type = initialiser_is_string_literal(operand) ? string_literal_type(operand) : deduce_type(operand, 1);
  note_names_in_trailing_rettype(scanner_ccode);
  dtype.val = Copy(operand.val);
  append_expr_from_scanner(dtype.val);
  dtype.newtype = subscript_type(operand_type);
  dtype.type = dtype.newtype != null ? value_type_code(dtype.newtype) : T_UNKNOWN;
  Delete(operand_type);
  return dtype;
}

/* Add the array bound the scanner has just skipped, the '[3]' of 'int[3]', to 'type' as its innermost dimension, so that
   'int[2][3]' is an array of 2 arrays of 3. */
private static void add_array_from_scanner(SwigType type) {
  String bound = NewStringEmpty();
  SwigType arrays = SwigType_isarray(type) ? SwigType_pop_arrays(type) : null;
  append_expr_from_scanner(bound);
  Delitem(bound, 0);
  Delitem(bound, DOH_END);
  Swig_cparse_trim_whitespace(bound);
  SwigType_add_array(type, bound);
  if (arrays != null)
    SwigType_push(type, arrays);
  Delete(arrays);
  Delete(bound);
}

/* Decode the UTF-8 'text' that the scanner stores for a wide character literal, setting 'code_point' to the code point
   of its single character and returning 1, or returning 0 if 'text' is not a single character. A hexadecimal escape
   sequence can also give a value beyond Unicode, up to 0xFFFFFFFF. A hexadecimal or octal escape sequence or a universal
   character name in the literal is encoded as UTF-8 by Swig_utf8_encode() in the scanner, while a character written as
   itself is copied unchanged from the source file, so it is UTF-8 only in a UTF-8 source file. Either way, an ASCII
   character is a single char. A code point is the number Unicode assigns to a character and is the value of a wide
   character literal holding it. For example:

     Literal                                         'text' (UTF-8 bytes)   code_point
     L'A', L'\x41' or L'\u0041'                      41                     0x41
     L'\xF1', L'\u00F1' or the n with tilde itself   C3 B1                  0xF1
     L'\x263A', L'\u263A' or the smiley face itself  E2 98 BA               0x263A
*/
private static bool wide_char_code_point(String text, out ulong code_point) {
  int len = Len(text);
  code_point = 0;
  if (len == 1) {
    code_point = (byte)Char(text)[0];
    return true;
  }
  return len > 0 && Swig_utf8_decode(text, 0, out code_point) == len;
}

private static Node new_enum_node(SwigType enum_base_type) {
  Node n = new_node("enum");
  if (enum_base_type != null) {
    switch (SwigType_type(enum_base_type)) {
      case T_USER:
	// We get T_USER if the underlying type is a typedef.  Unfortunately we
	// aren't able to resolve a typedef at this point, so we have to assume
	// it's a typedef to an integral or boolean type.
	break;
      case T_BOOL:
      case T_SCHAR:
      case T_UCHAR:
      case T_SHORT:
      case T_USHORT:
      case T_INT:
      case T_UINT:
      case T_LONG:
      case T_ULONG:
      case T_LONGLONG:
      case T_ULONGLONG:
      case T_CHAR:
      case T_WCHAR:
	break;
      default:
	Swig_error(cparse_file, cparse_line, "Underlying type of enum must be an integral type\n");
	break;
    }
    Setattr(n, "enumbase", enum_base_type);
  }
  return n;
}

/* Add an array whose brackets have the size 'dim' and the SWIG_ARRAY_* bits 'parmonly' to the end of the type of the
   declarator 'd', as the innermost array. */
private static void declarator_add_array(ref Decl d, String dim, int parmonly) {
  SwigType t = NewStringEmpty();
  SwigType_add_array(t, dim);
  d.parmonly_array |= parmonly;
  if (d.type != null) {
    SwigType_push(t, d.type);
    Delete(d.type);
  }
  d.type = t;
}

/* Report the C99 syntax in the array brackets of a declarator 'd' of a variable, structure member or typedef that only
   a function parameter can have, as given by its SWIG_ARRAY_* bits.  The size of an array written '[*]' is then
   removed, as for an array of unknown size. */
private static void check_parameter_only_array(ref Decl d) {
  if ((d.parmonly_array & SWIG_ARRAY_QUALIFIED) != 0) {
    Swig_error(cparse_file, cparse_line, "'static' and type qualifiers in an array declarator are only allowed in a function parameter.\n");
  }
  if ((d.parmonly_array & SWIG_ARRAY_UNSPECIFIED_SIZE) != 0) {
    Swig_error(cparse_file, cparse_line, "A variable length array of unspecified size, '[*]', is only allowed in a function prototype.\n");
    Replaceall(d.type, "a(*).", "a().");
  }
}

/* Add the function declarator '(parms)' to the declarator 'd', extending the declarator's type and recording 'parms'
   as the declarator's parameter list unless an inner declarator already provided one.  'qualifier' is the trailing
   cv-qualifier, ref-qualifier and 'noexcept' of the function, or 0 when it has none; it belongs under whatever the enclosing
   declarator adds, so it has to go on before the declarator's existing type does.  The sizes of any variable length
   array parameters are removed first, which needs the complete parameter list. */
private static void declarator_add_function(ref Decl d, ParmList parms, SwigType qualifier) {
  SwigType t = NewStringEmpty();
  Swig_vla_unsize_parms(parms);
  SwigType_add_function(t, parms);
  if (qualifier != null)
    SwigType_push(t, qualifier);
  if (d.have_parms == 0) {
    d.parms = parms;
    d.have_parms = 1;
  }
  d.last_parms = parms;
  if (d.type == null) {
    d.type = t;
  } else {
    SwigType_push(t, d.type);
    Delete(d.type);
    d.type = t;
  }
}

/* Mark the C++23 explicit object parameter, declared with 'this'.  Every parameter list is parsed alike, so the mark
   records where 'this' was written for the rules that can accept one to check. */
private static ParmList mark_explicit_object_parameter(ParmList parms) {
  if (parms == null) {
    Swig_error(cparse_file, cparse_line, "Missing parameter declaration after 'this'.\n");
    return null;
  }
  if (Getattr(parms, "value") != null)
    Swig_error(cparse_file, cparse_line, "Explicit object parameter 'this' cannot have a default argument.\n");
  SetFlag(parms, "explicitobject");
  return parms;
}

/* The declarator grammar made a function of the list of locals after a typemap pattern, the function declarator written
   last: take it back off the type and keep its parameters as the locals.  It is the last function type in the type,
   unless that is the pattern's own, which follows a pointer, reference or pointer to member, as in:
     %typemap(in) int (*)(int) "..."
   A function cannot return a function or an array, nor can an array hold functions, so the locals follow nothing, an
   array or another function type, as in:
     %typemap(in) int (int temp) "..."
     %typemap(in) int [3] (int temp) "..."
     %typemap(in) int (*)(int) (int temp) "..." */
private static void declarator_remove_locals_function(ref Decl d) {
  List elements;
  int locals = -1;
  int i;
  if (d.type == null) {
    d.parms = null;
    return;
  }
  elements = SwigType_split(d.type);
  for (i = 0; i < Len(elements); i++) {
    if (SwigType_isfunction(Getitem(elements, i)))
      locals = i;
  }
  if (locals > 0) {
    SwigType before = Getitem(elements, locals - 1);
    if (!SwigType_isarray(before) && !SwigType_isfunction(before))
      locals = -1;
  }
  if (locals >= 0) {
    Clear(d.type);
    for (i = 0; i < Len(elements); i++) {
      if (i != locals)
        Append(d.type, Getitem(elements, i));
    }
    d.parms = d.last_parms;
  } else {
    d.parms = null;
  }
  Delete(elements);
}

/* Report a 'this' specifier where C++23 does not allow an explicit object parameter, which it allows only as the
   first parameter of a member function declarator. */
private static void reject_explicit_object_parameter(ParmList parms) {
  if (parms != null && GetFlag(parms, "explicitobject")) {
    Swig_error(cparse_file, cparse_line, "The explicit object parameter 'this' must be the first parameter of a member function.\n");
    Delattr(parms, "explicitobject");
  }
}

/* The parameters after a leading explicit object parameter, whose type is returned in 'type', or 'parms' if there is none.
   It passes the object called on, so is in neither the wrapper's parameter list nor the function's declarator. */
private static ParmList drop_explicit_object_parameter(ParmList parms, ref SwigType type) {
  if (parms == null || !GetFlag(parms, "explicitobject"))
    return parms;
  type = Getattr(parms, "type");
  return nextSibling(parms);
}

/* Add a function with the parameters parms and the cv-qualifier and ref-qualifier in qualifiers to the declarator
   decl, as for the member function f in the parentheses of this declaration of f returning a pointer to a function:
     int (*f() const)(int);
   When the function is the one declared, rather than what decl declares a pointer to, the qualifiers and the
   exception specification in qualifiers are also kept in decl for use_declarator_qualifiers().  Otherwise a 'noexcept'
   is part of the type of the function pointed to, which does not keep a 'throw' exception specification. */
private static void declarator_add_qualified_function(ref Decl decl, ParmList parms, in Define qualifiers) {
  SwigType qualifier = qualifiers.qualifier;
  if (decl.type == null || Len(decl.type) == 0) {
    decl.qualifier = qualifiers.qualifier;
    decl.refqualifier = qualifiers.refqualifier;
    decl.throws = qualifiers.throws;
    decl.throwf = qualifiers.throwf;
    decl.nexcept = qualifiers.nexcept;
  } else {
    qualifier = add_noexcept_qualifier(qualifier, qualifiers.nexcept);
  }
  declarator_add_function(ref decl, drop_explicit_object_parameter(parms, ref decl.explicit_object_type), qualifier);
}

/* Whether the qualifiers after a declarator of the type 'type' are those of the declared function, as for the 'const' in
     int f(int) const;
   They follow the last parameter list, so they are those of the last function type in 'type', which is not that of the
   declared function when there is another, as for the member function pointed to in:
     int (C::*f())(int) const;
   nor when the declarator does not declare a function, as for a variable or typedef of a member function pointer.  A type
   without a function type has no qualifiers to give to one, so they are left with the declaration. */
private static bool declarator_qualifiers_are_own(SwigType type) {
  List elements = SwigType_split(type);
  int functions = 0;
  bool own;
  Iterator element;
  for (element = First(elements); element.item != null; element = Next(element)) {
    if (SwigType_isfunction(element.item))
      functions++;
  }
  own = functions == 0 || (functions == 1 && SwigType_isfunction(Getitem(elements, 0)));
  Delete(elements);
  return own;
}

/* The storage class, such as "typedef", for qualified_declarator_type() to use for the declarators after the first in a
   declaration, as for G in:
     typedef int F(int) noexcept, G(int) noexcept;
   c_decl_list_tail, which parses them, has no storage_class of its own, so c_decl sets this before them and resets it
   to 0 once the declaration is complete. */
private static String declarator_list_storage = null;

/* Return the type of the declarator decl with the qualifiers cpp_const after it added, see add_qualifier_to_declarator().
   When they are not the declared function's, a 'noexcept' is part of the function type that they belong to, as for
   the function pointed to in:
     int (*f())(int) noexcept;
   and the exception specification is taken out of cpp_const, as it is not that of the declared function.  A 'throw' exception specification is dropped.
   The qualifiers of a typedef, which declares no function, are not the declared function's either, as in:
     typedef int F(int) noexcept;
   The storage parameter is the storage class of the declaration, such as "typedef". */
private static SwigType qualified_declarator_type(in Decl decl, ref Define cpp_const, String storage) {
  SwigType qualifier = cpp_const.qualifier;
  if (!declarator_qualifiers_are_own(decl.type) || Equal(storage, "typedef")) {
    qualifier = add_noexcept_qualifier(qualifier, cpp_const.nexcept);
    cpp_const.throws = null;
    cpp_const.throwf = null;
    cpp_const.nexcept = null;
  }
  return qualifier != null ? add_qualifier_to_declarator(decl.type, qualifier) : decl.type;
}

/* Use the qualifiers kept in the declarator decl by declarator_add_qualified_function() as the trailing qualifiers
   cpp_const of the declaration, so that the declarations of f and g here get the same refqualifier attribute:
     typedef int (*IntFuncPtr)(int);
     int (*f() const &)(int);
     IntFuncPtr g() const &;
   The type of the declarator has the qualifiers already, so they are only used for checks and attributes like this.
   The qualifiers and exception specification kept in decl are those of the declared function, so they are used in
   place of any after the declarator, which are those of the function pointed to, as for the second 'const' in:
     int (C::*f() const)(int) const;
   The declared function has no qualifiers when decl has none and those after the declarator are not its own. */
private static void use_declarator_qualifiers(ref Define cpp_const, in Decl decl) {
  if (decl.qualifier != null || !declarator_qualifiers_are_own(decl.type)) {
    cpp_const.qualifier = decl.qualifier;
    cpp_const.refqualifier = decl.refqualifier;
  }
  if (decl.throwf != null || decl.nexcept != null) {
    cpp_const.throws = decl.throws;
    cpp_const.throwf = decl.throwf;
    cpp_const.nexcept = decl.nexcept;
  }
}

/* The end of the declaration of a function whose name is in parentheses, which ctor_end matches after the name, see
   new_parenthesised_name_decl().  It has the function's parameters parms and the trailing qualifiers cpp_const. */
private static Decl parenthesised_name_function_end(ParmList parms, in Define cpp_const) {
  Decl decl = default_decl;
  decl.parms = parms;
  decl.have_parms = 1;
  decl.qualifier = cpp_const.qualifier;
  decl.refqualifier = cpp_const.refqualifier;
  decl.throws = cpp_const.throws;
  decl.throwf = cpp_const.throwf;
  decl.nexcept = cpp_const.nexcept;
  decl.final = cpp_const.final;
  decl.constraint_node = cpp_const.constraint_node;
  return decl;
}

/* A new declaration of a function or variable whose name is in parentheses, as for f and v in:
     int (f)(int i) const;
     int (v);
   The grammar parses these as a constructor declaration with the name as the type of its only parameter, parms, which
   has no name of its own.  The parameters and qualifiers of the function, if any, are in ctor_end with what else follows. */
private static Node new_parenthesised_name_decl(String storage, SwigType type, ParmList parms, in Decl ctor_end) {
  Node n = new_node("cdecl");
  Setattr(n, "type", type);
  Setattr(n, "storage", storage);
  Setattr(n, "name", Getattr(parms, "type"));
  if (ctor_end.have_parms != 0) {
    SwigType decl = NewStringEmpty();
    Swig_vla_unsize_parms(ctor_end.parms);
    SwigType_add_function(decl, ctor_end.parms);
    if (ctor_end.qualifier != null)
      SwigType_push(decl, ctor_end.qualifier);
    Setattr(n, "decl", decl);
    Setattr(n, "parms", ctor_end.parms);
    Setattr(n, "refqualifier", ctor_end.refqualifier);
    Delete(decl);
    if (Len(scanner_ccode) != 0) {
      String code = Copy(scanner_ccode);
      Setattr(n, "code", code);
      Delete(code);
    }
  }
  if (ctor_end.defarg != null)
    Setattr(n, "value", ctor_end.defarg);
  if (ctor_end.stringdefarg != null)
    Setattr(n, "stringval", ctor_end.stringdefarg);
  if (ctor_end.numdefarg != null)
    Setattr(n, "numval", ctor_end.numdefarg);
  Setattr(n, "throws", ctor_end.throws);
  Setattr(n, "throw", ctor_end.throwf);
  Setattr(n, "noexcept", ctor_end.nexcept);
  Setattr(n, "final", ctor_end.final);
  if (ctor_end.constraint_node != null)
    Setattr(n, "constraint", ctor_end.constraint_node);
  if (ctor_end.qualifier != null && storage != null && Strstr(storage, "static") >= 0)
    Swig_error(cparse_file, cparse_line, "Static function %s cannot have a qualifier.\n", Swig_name_decl(n));
  return n;
}

/* Whether explicit object parameter type 'type' is an rvalue reference to the class, the C++23 spelling of an '&&'
   ref-qualifier; a forwarding reference such as 'this auto&&' or 'this Self&&' binds lvalues too, so is not.  The class
   is Classprefix in a class body, else the qualifier on the member's name; with neither, the answer is no. */
private static bool explicit_object_parameter_is_rvalue(Node n, SwigType type) {
  String classname = Classprefix;
  String qualified = null;
  SwigType @base;
  bool isrvalue;
  if (type == null || !SwigType_isrvalue_reference(type))
    return false;
  if (classname == null) {
    String name = Getattr(n, "name");
    if (name != null && Swig_scopename_check(name)) {
      String prefix = Swig_scopename_prefix(name);
      qualified = Swig_scopename_last(prefix);
      classname = qualified;
      Delete(prefix);
    }
  }
  @base = SwigType_base(type);
  isrvalue = classname != null && Len(classname) > 0 && Equal(@base, classname);
  Delete(@base);
  Delete(qualified);
  return isrvalue;
}

/* Diagnose the restrictions C++23 places on a function declared with an explicit object parameter: it has to be a
   non-static, non-virtual member function and cannot be declared with a cv-qualifier or a ref-qualifier, as the
   explicit object parameter itself is what carries the value category and constness of the object.  One that is an
   rvalue reference to the class adds the '&&' ref-qualifier it stands for. */
private static void check_explicit_object_parameter(Node n, String storage, String qualifier, String refqualifier, SwigType explicit_object_type) {
  String name = Getattr(n, "name");
  /* A member function defined outside its class is written at namespace scope, so a qualified name is a member too. */
  bool ismember = inclass != 0 || extendmode != 0 || (name != null && Swig_scopename_check(name));
  if (!ismember) {
    Swig_error(cparse_file, cparse_line, "Function %s is not a member function so cannot have an explicit object parameter 'this'.\n", Swig_name_decl(n));
  } else if (storage != null && (Strstr(storage, "static") >= 0 || Strstr(storage, "virtual") >= 0)) {
    Swig_error(cparse_file, cparse_line, "Member function %s with an explicit object parameter 'this' cannot be declared static or virtual.\n", Swig_name_decl(n));
  } else if (qualifier != null || refqualifier != null) {
    Swig_error(cparse_file, cparse_line, "Member function %s with an explicit object parameter 'this' cannot have a qualifier.\n", Swig_name_decl(n));
  } else if (explicit_object_parameter_is_rvalue(n, explicit_object_type)) {
    /* 'f(this S &&self)' is 'f() &&', ignored by default as a wrapper calls it on an lvalue. */
    Setattr(n, "refqualifier", "z.");
  }
}

  /* add symbols a parse tree node copy */

  private static void add_symbols_copy(Node n) {
    int emode = 0;
    while (n != null) {
      if (Equal(nodeType(n), "access")) {
        String kind = Getattr(n, "kind");
        if (Strcmp(kind, "public") == 0) {
          cplus_mode = CPLUS_PUBLIC;
        } else if (Strcmp(kind, "private") == 0) {
          cplus_mode = CPLUS_PRIVATE;
        } else if (Strcmp(kind, "protected") == 0) {
          cplus_mode = CPLUS_PROTECTED;
        }
        n = nextSibling(n);
        continue;
      }

      add_oldname = Getattr(n, "sym:name");
      if (add_oldname != null || Getattr(n, "sym:needs_symtab") != null) {
        int old_inclass = -1;
        Node oldCurrentOuterClass = null;
        if (add_oldname != null) {
          DohIncref(add_oldname);
          /*  Disable this, it prevents %rename to work with templates */
          /* If already renamed, we used that name  */
          /*
          if (Strcmp(add_oldname, Getattr(n,"name")) != 0) {
            Delete(yyrename);
            yyrename = Copy(add_oldname);
          }
          */
        }
        Delattr(n, "sym:needs_symtab");
        Delattr(n, "sym:name");

        add_only_one = 1;
        add_symbols(n);

        if (Getattr(n, "partialargs") != null) {
          Swig_symbol_cadd(Getattr(n, "partialargs"), n);
        }
        add_only_one = 0;
        if (Equal(nodeType(n), "class")) {
          /* add_symbols() above sets "sym:symtab", so "unofficial:symtab" is not required */
          old_inclass = inclass;
          oldCurrentOuterClass = currentOuterClass;
          inclass = 1;
          currentOuterClass = n;
          if (Strcmp(Getattr(n, "kind"), "class") == 0) {
            cplus_mode = CPLUS_PRIVATE;
          } else {
            cplus_mode = CPLUS_PUBLIC;
          }
        }
        if (Equal(nodeType(n), "extend")) {
          emode = cplus_mode;
          cplus_mode = CPLUS_PUBLIC;
        }

        if (Getattr(n, "requires_symtab") != null) {
          Swig_symbol_newscope();
          Swig_symbol_setscopename(Getattr(n, "name"));
          Delete(Namespaceprefix);
          Namespaceprefix = Swig_symbol_qualifiedscopename(null);
        }

        add_symbols_copy(firstChild(n));

        if (Equal(nodeType(n), "extend")) {
          cplus_mode = emode;
        }
        if (Getattr(n, "requires_symtab") != null) {
          Setattr(n, "symtab", Swig_symbol_popscope());
          Delattr(n, "requires_symtab");
          Delete(Namespaceprefix);
          Namespaceprefix = Swig_symbol_qualifiedscopename(null);
        }
        if (add_oldname != null) {
          Delete(add_oldname);
          add_oldname = null;
        }
        if (Equal(nodeType(n), "class")) {
          inclass = old_inclass;
          currentOuterClass = oldCurrentOuterClass;
        }
      } else {
        if (Equal(nodeType(n), "extend")) {
          emode = cplus_mode;
          cplus_mode = CPLUS_PUBLIC;
        }
        add_symbols_copy(firstChild(n));
        if (Equal(nodeType(n), "extend")) {
          cplus_mode = emode;
        }
      }
      n = nextSibling(n);
    }
  }

  /* Add in the "defaultargs" attribute for functions in instantiated templates.
   * n should be any instantiated template (class or start of linked list of functions). */
  private static void update_defaultargs(Node n) {
    if (n != null) {
      Node firstdefaultargs = n;
      update_defaultargs(firstChild(n));
      n = nextSibling(n);
      /* recursively loop through nodes of all types, but all we really need are the overloaded functions */
      while (n != null) {
        update_defaultargs(firstChild(n));
        if (Getattr(n, "defaultargs") == null) {
          if (Getattr(n, "needs_defaultargs") != null) {
            Setattr(n, "defaultargs", firstdefaultargs);
            Delattr(n, "needs_defaultargs");
          } else {
            firstdefaultargs = n;
          }
        } else {
          /* Functions added in with %extend (for specialized template classes) will already have default args patched up */
          System.Diagnostics.Trace.Assert(Getattr(n, "defaultargs") == firstdefaultargs);
        }
        n = nextSibling(n);
      }
    }
  }

  /* Check a set of declarations to see if any are pure-abstract */

  private static List pure_abstracts(Node n) {
    List abstracts = null;
    while (n != null) {
      if (Cmp(nodeType(n), "cdecl") == 0) {
        Doh decl = Getattr(n, "decl");
        if (SwigType_isfunction(decl)) {
          Doh init = Getattr(n, "value");
          if (Cmp(init, "0") == 0) {
            if (abstracts == null) {
              abstracts = NewList();
            }
            Append(abstracts, n);
            SetFlag(n, "abstract");
          }
        }
      } else if (Cmp(nodeType(n), "destructor") == 0) {
        if (Cmp(Getattr(n, "value"), "0") == 0) {
          if (abstracts == null) {
            abstracts = NewList();
          }
          Append(abstracts, n);
          SetFlag(n, "abstract");
        }
      }
      n = nextSibling(n);
    }
    return abstracts;
  }

  /* Recompute the "abstracts" attribute for the classes in instantiated templates, similarly to update_defaultargs() above. */
  private static void update_abstracts(Node n) {
    for (; n != null; n = nextSibling(n)) {
      Node child = firstChild(n);
      if (child == null)
        continue;

      update_abstracts(child);

      if (Getattr(n, "needs_abstracts") != null) {
        Setattr(n, "abstracts", pure_abstracts(child));
        Delattr(n, "needs_abstracts");
      }
    }
  }

  /* Make a classname */

  private static Doh make_class_name(Doh name) {
    Doh nname = null;
    Doh prefix;
    if (Namespaceprefix != null) {
      nname = NewStringf("%s::%s", Namespaceprefix, name);
    } else {
      nname = NewString(name);
    }
    prefix = SwigType_istemplate_templateprefix(nname);
    if (prefix != null) {
      Doh args, qargs;
      args = SwigType_templateargs(nname);
      qargs = Swig_symbol_type_qualify(args, null);
      Append(prefix, qargs);
      Delete(nname);
      Delete(args);
      Delete(qargs);
      nname = prefix;
    }
    return nname;
  }

  /* Use typedef name as class name */

  private static void add_typedef_name(Node n, Node declnode, Doh oldName, Symtab cscope, Doh scpname) {
    Doh class_rename = null;
    SwigType decl = Getattr(declnode, "decl");
    if (decl == null || Len(decl) == 0) {
      Doh cname;
      Doh tdscopename;
      Doh class_scope = Swig_symbol_qualifiedscopename(cscope);
      Doh name = Getattr(declnode, "name");
      cname = Copy(name);
      Setattr(n, "tdname", cname);
      tdscopename = class_scope != null ? NewStringf("%s::%s", class_scope, name) : Copy(name);
      class_rename = Getattr(n, "class_rename");
      if (class_rename != null && Strcmp(class_rename, oldName) == 0)
        Setattr(n, "class_rename", NewString(name));
      if (classes_typedefs == null) classes_typedefs = NewHash();
      if (!Equal(scpname, tdscopename) && Getattr(classes_typedefs, tdscopename) == null) {
        Setattr(classes_typedefs, tdscopename, n);
      }
      Setattr(n, "decl", decl);
      Delete(class_scope);
      Delete(cname);
      Delete(tdscopename);
    }
  }

  /* If the class name is qualified.  We need to create or lookup namespace entries */

  private static Symtab set_scope_to_global() {
    Symtab symtab = Swig_symbol_global_scope();
    Swig_symbol_setscope(symtab);
    return symtab;
  }

  /* Remove the block braces, { and }, if the 'noblock' attribute is set.
   * Node *kw can be either a Hash or Parmlist. */
  private static Doh remove_block(Node kw, Doh inputcode) {
    Doh modified_code = null;
    while (kw != null) {
      Doh name = Getattr(kw, "name");
      if (name != null && Cmp(name, "noblock") == 0 && GetFlag(kw, "value")) {
        string cstr = Char(inputcode);
        int c0 = 0; // C pointer cstr is the string from index c0 on
        int len = Len(inputcode);
        if (len != 0 && cstr[c0] == '{') {
          --len; ++c0;
          if (len != 0 && cstr[c0 + len - 1] == '}') { --len; }
          /* we now remove the extra spaces */
          while (len != 0 && isspace((int)cstr[c0])) { --len; ++c0; }
          while (len != 0 && isspace((int)cstr[c0 + len - 1])) { --len; }
          modified_code = NewStringWithSize(cstr.Substring(c0, len), len);
          break;
        }
      }
      kw = nextSibling(kw);
    }
    return modified_code;
  }

  /*
  #define RESOLVE_DEBUG 1
  */
  private static Node nscope = null;
  private static Node nscope_inner = null;

  /* Remove the scope prefix from cname and return the base name without the prefix.
   * The scopes required for the symbol name are resolved and/or created, if required.
   * For example AA::BB::CC as input returns CC and creates the namespace AA then inner 
   * namespace BB in the current scope. */
  private static Doh resolve_create_node_scope(Doh cname_in, int is_class_definition, out int errored) {
    Symtab gscope = null;
    Node cname_node = null;
    Doh cname = cname_in;
    Doh last = Swig_scopename_last(cname);
    nscope = null;
    nscope_inner = null;
    errored = 0;

    if (Strncmp(cname, "::", 2) == 0) {
      if (is_class_definition != 0) {
        Swig_error(cparse_file, cparse_line, "Using the unary scope operator :: in class definition '%s' is invalid.\n", SwigType_namestr(cname));
        errored = 1;
        return last;
      }
      cname = NewString(Char(cname).Substring(2));
    }
    if (is_class_definition != 0) {
      /* Only lookup symbols which are in scope via a using declaration but not via a using directive.
         For example find y via 'using x::y' but not y via a 'using namespace x'. */
      cname_node = Swig_symbol_clookup_no_inherit(cname, null);
      if (cname_node == null) {
        Node full_lookup_node = Swig_symbol_clookup(cname, null);
        if (full_lookup_node != null) {
          /* This finds a symbol brought into scope via both a using directive and a using declaration. */
          Node last_node = Swig_symbol_clookup_no_inherit(last, null);
          if (last_node == full_lookup_node)
            cname_node = last_node;
        }
      }
    } else {
      /* For %template, the template needs to be in scope via any means. */
      cname_node = Swig_symbol_clookup(cname, null);
    }
#if RESOLVE_DEBUG
    if (cname_node == null)
      Printf(stdout, "symbol does not yet exist (%d): [%s]\n", is_class_definition, cname_in);
    else
      Printf(stdout, "symbol does exist (%d): [%s]\n", is_class_definition, cname_in);
#endif

    if (cname_node != null) {
      /* The symbol has been defined already or is in another scope.
         If it is a weak symbol, it needs replacing and if it was brought into the current scope,
         the scope needs adjusting appropriately for the new symbol.
         Similarly for defined templates. */
      Symtab symtab = Getattr(cname_node, "sym:symtab");
      Node sym_weak = Getattr(cname_node, "sym:weak");
      if ((symtab != null && sym_weak != null) || Equal(nodeType(cname_node), "template")) {
        /* Check if the scope is the current scope */
        Doh current_scopename = Swig_symbol_qualifiedscopename(null);
        Doh found_scopename = Swig_symbol_qualifiedscopename(symtab);
        if (current_scopename == null)
          current_scopename = NewString("");
        if (found_scopename == null)
          found_scopename = NewString("");

        {
          int fail = 1;
          List current_scopes = Swig_scopename_tolist(current_scopename);
          List found_scopes = Swig_scopename_tolist(found_scopename);
          Iterator cit = First(current_scopes);
          Iterator fit = First(found_scopes);
#if RESOLVE_DEBUG
          Printf(stdout, "comparing current: [%s] found: [%s]\n", current_scopename, found_scopename);
#endif
          for (; fit.item != null && cit.item != null; fit = Next(fit), cit = Next(cit)) {
            Doh current = cit.item;
            Doh found = fit.item;
#if RESOLVE_DEBUG
            Printf(stdout, "  looping %s %s\n", current, found);
#endif
            if (Strcmp(current, found) != 0)
              break;
          }

          if (cit.item == null) {
            Doh subscope = NewString("");
            for (; fit.item != null; fit = Next(fit)) {
              if (Len(subscope) > 0)
                Append(subscope, "::");
              Append(subscope, fit.item);
            }
            if (Len(subscope) > 0)
              cname = NewStringf("%s::%s", subscope, last);
            else
              cname = Copy(last);
#if RESOLVE_DEBUG
            Printf(stdout, "subscope to create: [%s] cname: [%s]\n", subscope, cname);
#endif
            fail = 0;
            Delete(subscope);
          } else {
            if (is_class_definition != 0) {
              if (fit.item == null) {
                /* It is valid to define a new class with the same name as one forward declared in a parent scope */
                fail = 0;
              } else if (Swig_scopename_check(cname)) {
                /* Classes defined with scope qualifiers must have a matching forward declaration in matching scope */
                fail = 1;
              } else {
                /* This may let through some invalid cases */
                fail = 0;
              }
#if RESOLVE_DEBUG
              Printf(stdout, "scope for class definition, fail: %d\n", fail);
#endif
            } else {
#if RESOLVE_DEBUG
              Printf(stdout, "no matching base scope for template\n");
#endif
              fail = 1;
            }
          }

          Delete(found_scopes);
          Delete(current_scopes);

          if (fail != 0) {
            Doh cname_resolved = NewStringf("%s::%s", found_scopename, last);
            Swig_error(cparse_file, cparse_line, "'%s' resolves to '%s' and was incorrectly instantiated in scope '%s' instead of within scope '%s'.\n",
              SwigType_namestr(cname_in), SwigType_namestr(cname_resolved), SwigType_namestr(current_scopename), SwigType_namestr(found_scopename));
            errored = 1;
            Delete(cname_resolved);
          }
        }
        Delete(current_scopename);
        Delete(found_scopename);
      }
    } else if (is_class_definition == 0) {
      /* A template instantiation requires a template to be found in scope */
      Swig_error(cparse_file, cparse_line, "Template '%s' undefined.\n", SwigType_namestr(cname_in));
      errored = 1;
    }

    if (errored != 0)
      return last;

    if (Swig_scopename_check(cname) && errored == 0) {
      Node ns;
      Doh prefix = Swig_scopename_prefix(cname);
      if (Len(prefix) == 0) {
        Doh @base = Copy(last);
        /* Use the global scope, but we need to add a 'global' namespace.  */
        if (gscope == null) gscope = set_scope_to_global();
        /* note that this namespace is not the "unnamed" one,
           and we don't use Setattr(nscope,"name", ""),
           because the unnamed namespace is private */
        nscope = new_node("namespace");
        Setattr(nscope, "symtab", gscope);
        nscope_inner = nscope;
        Delete(last);
        return @base;
      }
      /* Try to locate the scope */
      ns = Swig_symbol_clookup(prefix, null);
      if (ns == null) {
        Swig_error(cparse_file, cparse_line, "Undefined scope '%s'\n", SwigType_namestr(prefix));
        errored = 1;
      } else {
        Symtab nstab = Getattr(ns, "symtab");
        if (nstab == null) {
          Swig_error(cparse_file, cparse_line, "'%s' is not defined as a valid scope.\n", SwigType_namestr(prefix));
          errored = 1;
          ns = null;
        } else {
          /* Check if the node scope is the current scope */
          Doh tname = Swig_symbol_qualifiedscopename(null);
          Doh nname = Swig_symbol_qualifiedscopename(nstab);
          if (tname != null && Strcmp(tname, nname) == 0) {
            ns = null;
            cname = Copy(last);
          }
          Delete(tname);
          Delete(nname);
        }
        if (ns != null) {
          /* we will try to create a new node using the namespaces we
             can find in the scope name */
          List scopes = Swig_scopename_tolist(prefix);
          Doh sname;
          Iterator si;

          for (si = First(scopes); si.item != null; si = Next(si)) {
            Node ns1, ns2;
            sname = si.item;
            ns1 = Swig_symbol_clookup(sname, null);
            System.Diagnostics.Trace.Assert(ns1 != null);
            if (Strcmp(nodeType(ns1), "namespace") == 0) {
              if (Getattr(ns1, "alias") != null) {
                ns1 = Getattr(ns1, "namespace");
              }
            } else {
              /* now this last part is a class */
              si = Next(si);
              /*  or a nested class tree, which is unrolled here */
              for (; si.item != null; si = Next(si)) {
                if (si.item != null) {
                  Printf(sname, "::%s", si.item);
                }
              }
              /* we get the 'inner' class */
              nscope_inner = Swig_symbol_clookup(sname, null);
              /* set the scope to the inner class */
              Swig_symbol_setscope(Getattr(nscope_inner, "symtab"));
              /* save the last namespace prefix */
              Delete(Namespaceprefix);
              Namespaceprefix = Swig_symbol_qualifiedscopename(null);
              /* and return the node name, including the inner class prefix */
              break;
            }
            /* here we just populate the namespace tree as usual */
            ns2 = new_node("namespace");
            Setattr(ns2, "name", sname);
            Setattr(ns2, "symtab", Getattr(ns1, "symtab"));
            add_symbols(ns2);
            Swig_symbol_setscope(Getattr(ns1, "symtab"));
            Delete(Namespaceprefix);
            Namespaceprefix = Swig_symbol_qualifiedscopename(null);
            if (nscope_inner != null) {
              if (Getattr(nscope_inner, "symtab") != Getattr(ns2, "symtab")) {
                appendChild(nscope_inner, ns2);
                Delete(ns2);
              }
            }
            nscope_inner = ns2;
            if (nscope == null) nscope = ns2;
          }
          cname = Copy(last);
          Delete(scopes);
        }
      }
      Delete(prefix);
    }
    Delete(last);

    return cname;
  }

  /* look for simple typedef name in typedef list */
  private static Doh try_to_find_a_name_for_unnamed_structure(String storage, Node decls) {
    Doh name = null;
    Node n = decls;
    if (storage != null && Equal(storage, "typedef")) {
      for (; n != null; n = nextSibling(n)) {
        if (Len(Getattr(n, "decl")) == 0) {
          name = Copy(Getattr(n, "name"));
          break;
        }
      }
    }
    return name;
  }

  // Local extension: %feature("unnamedtype", "Type") keeps the fields of an unnamed nested type. The type stays out of the tree,
  // in the attribute nested:unnamedtype of each field. Returns null without the feature.
  private static Node unnamed_type_fields(Node type, Node fields, String storage) {
    if (currentOuterClass == null || storage != null || Getattr(type, "feature:unnamedtype") == null)
      return null;
    set_nextSibling(type, null);
    set_previousSibling(fields, null);
    Setattr(type, "name", Copy(Getattr(type, "unnamed")));
    for (Node n = fields; n != null; n = nextSibling(n))
      Setattr(n, "type", Copy(Getattr(type, "name")));
    Delete(Namespaceprefix);
    Namespaceprefix = Swig_symbol_qualifiedscopename(null);
    add_symbols(fields);
    return fields;
  }

  /* traverse copied tree segment, and update outer class links*/
  private static void update_nested_classes(Node n) {
    Node c = firstChild(n);
    while (c != null) {
      if (Getattr(c, "nested:outer") != null)
        Setattr(c, "nested:outer", n);
      update_nested_classes(c);
      c = nextSibling(c);
    }
  }

  /* -----------------------------------------------------------------------------
   * mark_nested_ignore()
   *
   * Mark the type definitions nested inside an ignored nested class (such as a nested
   * enum or class) to be ignored too, so that the target languages treat references to
   * them the same as when the nested class was a forward declaration. Function and
   * variable declarations (cdecl) are left alone, so that, for example, a method brought
   * into a derived class by a using declaration is still wrapped.
   * ----------------------------------------------------------------------------- */

  private static void mark_nested_ignore(Node n, int set_nested_ignore) {
    Node c;
    for (c = firstChild(n); c != null; c = nextSibling(c)) {
      if (!Equal(nodeType(c), "cdecl")) {
        SetFlag(c, "feature:ignore");
        if (set_nested_ignore != 0)
          SetFlag(c, "nested:ignore");
      }
      mark_nested_ignore(c, set_nested_ignore);
    }
  }

  /* -----------------------------------------------------------------------------
   * nested_forward_declaration()
   *
   * Nested struct handling for C++ code if the nested classes are disabled.
   * Create the nested class/struct/union as a forward declaration.
   * ----------------------------------------------------------------------------- */

  private static Node nested_forward_declaration(String storage, String kind, String sname, String name, Node cpp_opt_declarators) {
    Node nn = null;

    if (sname != null) {
      /* Add forward declaration of the nested type */
      Node n = new_node("classforward");
      Setattr(n, "kind", kind);
      Setattr(n, "name", sname);
      Setattr(n, "storage", storage);
      Setattr(n, "sym:weak", "1");
      SetFlag(n, "nested:forward");
      add_symbols(n);
      nn = n;
    }

    /* Add any variable instances. Also add in any further typedefs of the nested type.
       Note that anonymous typedefs (eg typedef struct {...} a, b;) are treated as class forward declarations */
    if (cpp_opt_declarators != null) {
      int storage_typedef = (storage != null && Equal(storage, "typedef")) ? 1 : 0;
      int variable_of_anonymous_type = (sname == null && storage_typedef == 0) ? 1 : 0;
      if (variable_of_anonymous_type == 0) {
        int anonymous_typedef = (sname == null && storage_typedef != 0) ? 1 : 0;
        Node n = cpp_opt_declarators;
        SwigType type = name;
        while (n != null) {
          Setattr(n, "type", type);
          Setattr(n, "storage", storage);
          if (anonymous_typedef != 0) {
            Setattr(n, "nodeType", "classforward");
            Setattr(n, "sym:weak", "1");
          }
          n = nextSibling(n);
        }
        add_symbols(cpp_opt_declarators);

        if (nn != null) {
          set_nextSibling(nn, cpp_opt_declarators);
        } else {
          nn = cpp_opt_declarators;
        }
      }
    }

    if (currentOuterClass == null || !GetFlag(currentOuterClass, "nested")) {
      if (nn != null && Equal(nodeType(nn), "classforward")) {
        Node n = nn;
        if (!GetFlag(n, "feature:ignore")) {
          String warnfilter = SWIG_WARN_NODE_BEGIN(n);
          Swig_warning(WARN_PARSE_NAMED_NESTED_CLASS, cparse_file, cparse_line, "Nested %s not currently supported (%s ignored)\n", kind, SwigType_namestr(sname != null ? sname : name));
          SWIG_WARN_NODE_END(warnfilter);
        }
      } else {
        Swig_warning(WARN_PARSE_UNNAMED_NESTED_CLASS, cparse_file, cparse_line, "Nested %s not currently supported (ignored).\n", kind);
      }
    }

    return nn;
  }

  public static Node Swig_cparse(File f) {
    scanner_file(f);
    top = null;
    if (yyparse() == 2) {
      Swig_error(cparse_file, cparse_line, "Parser exceeded stack depth or ran out of memory\n");
      Exit(EXIT_FAILURE);
    }
    return top;
  }

  /* The declarator that a %rename, %ignore or %feature matches: 'decl', keyed on the directive's requires-clause
   * 'constraint' as well if it has one, so that it names only the function template with that constraint. */
  private static SwigType directive_decl(SwigType decl, Node constraint) {
    SwigType constrained = constraint != null ? Swig_name_constrained_decl(decl, constraint, null) : null;
    if (constrained == null)
      return decl;
    Delete(decl);
    return constrained;
  }

  /* A requires-clause in a directive can only follow a function declarator, 'type' being the declarator's type. */
  private static void directive_constraint_check(SwigType type, Node constraint) {
    if (constraint != null && !(type != null && SwigType_isfunction(type)))
      Swig_error(cparse_file, cparse_line, "A requires-clause in a directive must follow a function declarator.\n");
  }

  private static void single_new_feature(string featurename, String val, Hash featureattribs, string declaratorid, SwigType type, ParmList declaratorparms, String qualifier, Node constraint) {
    String fname;
    String name;
    String fixname;
    SwigType t = Copy(type);

    /* Printf(stdout, "single_new_feature: [%s] [%s] [%s] [%s] [%s] [%s]\n", featurename, val, declaratorid, t, ParmList_str_defaultargs(declaratorparms), qualifier); */

    fname = NewStringf("feature:%s", featurename);
    if (declaratorid != null) {
      fixname = feature_identifier_fix(declaratorid);
    } else {
      fixname = NewStringEmpty();
    }
    if (Namespaceprefix != null) {
      name = NewStringf("%s::%s", Namespaceprefix, fixname);
    } else {
      name = fixname;
    }

    if (declaratorparms != null) Setmeta(val, "parms", declaratorparms);
    if (Len(t) == 0) t = null;
    if (t != null) {
      if (qualifier != null) SwigType_push(t, qualifier);
      if (SwigType_isfunction(t)) {
        SwigType decl = directive_decl(SwigType_pop_function(t), constraint);
        if (SwigType_ispointer(t)) {
          String nname = NewStringf("*%s", name);
          Swig_feature_set(Swig_cparse_features(), nname, decl, fname, val, featureattribs);
          Delete(nname);
        } else {
          Swig_feature_set(Swig_cparse_features(), name, decl, fname, val, featureattribs);
        }
        Delete(decl);
      } else if (SwigType_ispointer(t)) {
        String nname = NewStringf("*%s", name);
        Swig_feature_set(Swig_cparse_features(), nname, null, fname, val, featureattribs);
        Delete(nname);
      }
    } else {
      /* Global feature, that is, feature not associated with any particular symbol */
      Swig_feature_set(Swig_cparse_features(), name, null, fname, val, featureattribs);
    }
    Delete(fname);
    Delete(name);
  }

  /* Add a new feature to the Hash. Additional features are added if the feature has a parameter list (declaratorparms)
   * and one or more of the parameters have a default argument. An extra feature is added for each defaulted parameter,
   * simulating the equivalent overloaded method. */
  private static void new_feature(string featurename, String val, Hash featureattribs, string declaratorid, SwigType type, ParmList declaratorparms, String qualifier, Node constraint) {

    ParmList declparms = declaratorparms;

    /* remove the { and } braces if the noblock attribute is set */
    String newval = remove_block(featureattribs, val);
    val = newval != null ? newval : val;

    directive_constraint_check(type, constraint);

    /* Add the feature */
    single_new_feature(featurename, val, featureattribs, declaratorid, type, declaratorparms, qualifier, constraint);

    /* Add extra features if there are default parameters in the parameter list */
    if (type != null) {
      while (declparms != null) {
        if (ParmList_has_defaultargs(declparms)) {

          /* Create a parameter list for the new feature by copying all
             but the last (defaulted) parameter */
          ParmList newparms = CopyParmListMax(declparms, ParmList_len(declparms) - 1);

          /* Create new declaration - with the last parameter removed */
          SwigType newtype = Copy(type);
          Delete(SwigType_pop_function(newtype)); /* remove the old parameter list from newtype */
          SwigType_add_function(newtype, newparms);

          single_new_feature(featurename, Copy(val), featureattribs, declaratorid, newtype, newparms, qualifier, constraint);
          declparms = newparms;
        } else {
          declparms = null;
        }
      }
    }
  }

  /* check if a function declaration is a plain C object */
  private static bool is_cfunction(Node n) {
    if (cparse_cplusplus == 0 || cparse_externc != 0)
      return true;
    if (Swig_storage_isexternc(n)) {
      return true;
    }
    return false;
  }

  /* If the Node is a function with parameters, check to see if any of the parameters
   * have default arguments. If so create a new function for each defaulted argument. 
   * The additional functions form a linked list of nodes with the head being the original Node n. */
  private static void default_arguments(Node n) {
    Node function = n;

    if (function != null) {
      ParmList varargs = Getattr(function, "feature:varargs");
      if (varargs != null) {
        /* Handles the %varargs directive by looking for "feature:varargs" and 
         * substituting ... with an alternative set of arguments.  */
        Parm p = Getattr(function, "parms");
        Parm pp = null;
        while (p != null) {
          SwigType t = Getattr(p, "type");
          if (Strcmp(t, "v(...)") == 0) {
            if (pp != null) {
              ParmList cv = Copy(varargs);
              set_nextSibling(pp, cv);
              Delete(cv);
            } else {
              ParmList cv = Copy(varargs);
              Setattr(function, "parms", cv);
              Delete(cv);
            }
            break;
          }
          pp = p;
          p = nextSibling(p);
        }
      }

      /* Do not add in functions if kwargs is being used or if user wants old default argument wrapping
         (one wrapped method per function irrespective of number of default arguments) */
      if (compact_default_args != 0
          || is_cfunction(function)
          || GetFlag(function, "feature:compactdefaultargs")
          || (GetFlag(function, "feature:kwargs") && kwargs_supported != 0)) {
        ParmList p = Getattr(function, "parms");
        if (p != null)
          Setattr(p, "compactdefargs", "1"); /* mark parameters for special handling */
        function = null; /* don't add in extra methods */
      }
    }

    while (function != null) {
      ParmList parms = Getattr(function, "parms");
      if (ParmList_has_defaultargs(parms)) {

        /* Create a parameter list for the new function by copying all
           but the last (defaulted) parameter */
        ParmList newparms = CopyParmListMax(parms, ParmList_len(parms) - 1);

        /* Create new function and add to symbol table */
        {
          SwigType ntype = Copy(nodeType(function));
          string cntype = Char(ntype);
          Node new_function = new_node(ntype);
          SwigType decl = SwigType_replace_function_parms(Copy(Getattr(function, "decl")), newparms);
          String ccode = Copy(Getattr(function, "code"));
          String cstorage = Copy(Getattr(function, "storage"));
          String cvalue = Copy(Getattr(function, "value"));
          SwigType ctype = Copy(Getattr(function, "type"));
          String cthrow = Copy(Getattr(function, "throw"));

          Setattr(new_function, "name", Getattr(function, "name"));
          Setattr(new_function, "code", ccode);
          Setattr(new_function, "decl", decl);
          Setattr(new_function, "refqualifier", Getattr(function, "refqualifier"));
          Setattr(new_function, "parms", newparms);
          Setattr(new_function, "storage", cstorage);
          Setattr(new_function, "value", cvalue);
          Setattr(new_function, "type", ctype);
          Setattr(new_function, "throw", cthrow);

          Delete(ccode);
          Delete(cstorage);
          Delete(cvalue);
          Delete(ctype);
          Delete(cthrow);
          Delete(decl);

          {
            Node throws = Getattr(function, "throws");
            ParmList pl = CopyParmList(throws);
            if (throws != null) Setattr(new_function, "throws", pl);
            Delete(pl);
          }

          /* copy specific attributes for global (or in a namespace) template functions - these are not class template methods */
          if (strcmp(cntype, "template") == 0) {
            Node templatetype = Getattr(function, "templatetype");
            Node symtypename = Getattr(function, "sym:typename");
            Parm templateparms = Getattr(function, "templateparms");
            if (templatetype != null) {
              Node tmp = Copy(templatetype);
              Setattr(new_function, "templatetype", tmp);
              Delete(tmp);
            }
            if (symtypename != null) {
              Node tmp = Copy(symtypename);
              Setattr(new_function, "sym:typename", tmp);
              Delete(tmp);
            }
            if (templateparms != null) {
              Parm tmp = CopyParmList(templateparms);
              Setattr(new_function, "templateparms", tmp);
              Delete(tmp);
            }
          } else if (strcmp(cntype, "constructor") == 0) {
            /* only copied for constructors as this is not a user defined feature - it is hard coded in the parser */
            if (GetFlag(function, "feature:new")) SetFlag(new_function, "feature:new");
          }

          add_symbols(new_function);
          /* mark added functions as ones with overloaded parameters and point to the parsed method */
          Setattr(new_function, "defaultargs", n);

          /* Point to the new function, extending the linked list */
          set_nextSibling(function, new_function);
          Delete(new_function);
          function = new_function;

          Delete(ntype);
        }
      } else {
        function = null;
      }
    }
  }

  /* -----------------------------------------------------------------------------
   * mark_nodes_as_extend()
   *
   * Used by the %extend to mark subtypes with "feature:extend".
   * template instances declared within %extend are skipped
   * ----------------------------------------------------------------------------- */

  private static void mark_nodes_as_extend(Node n) {
    for (; n != null; n = nextSibling(n)) {
      if (Getattr(n, "template") != null && Strcmp(nodeType(n), "class") == 0)
        continue;
      /* Fix me: extend is not a feature. Replace with isextendmember? */
      Setattr(n, "feature:extend", "1");
      mark_nodes_as_extend(firstChild(n));
    }
  }

  /* -----------------------------------------------------------------------------
   * add_qualifier_to_declarator()
   *
   * The qualifier after a declarator belongs to the function type whose parameter list it follows, which is the last
   * function type in the declarator's type.  It is the declared function's, as for the 'f(void).' of
   *   double f(void) const;
   * or that of the function pointed to by a pointer to member function, for example:
   *   typedef double (Cls::*pmf)(void) const;
   * The qualifier is  : q(const).
   * The declarator is : m(Cls).f(void).
   * We need           : m(Cls).q(const).f(void).
   * The qualifier is pushed on to the front of a type without a function type.
   * ----------------------------------------------------------------------------- */

  private static String add_qualifier_to_declarator(SwigType type, SwigType qualifier) {
    List elements = SwigType_split(type);
    int last_function = -1;
    int i;
    String decl;
    System.Diagnostics.Trace.Assert(qualifier != null);

    for (i = 0; i < Len(elements); i++) {
      if (SwigType_isfunction(Getitem(elements, i)))
        last_function = i;
    }
    if (last_function < 0) {
      decl = Copy(type);
      SwigType_push(decl, qualifier);
    } else {
      decl = NewStringEmpty();
      for (i = 0; i < Len(elements); i++) {
        if (i == last_function)
          Append(decl, qualifier);
        Append(decl, Getitem(elements, i));
      }
    }
    Delete(elements);
    return decl;
  }

  /* Return the qualifiers of a function type, a cv-qualifier and ref-qualifier such as 'r.q(const).' or 0 for none, with
     'noexcept' added for its noexcept-specifier, nexcept, which is 0 for none, 'true' or the expression in parentheses.  It
     goes with the cv-qualifiers, which follow any ref-qualifier, as in 'r.q(const noexcept).'.  A 'noexcept(false)' adds
     nothing. */
  private static SwigType add_noexcept_qualifier(SwigType qualifier, String nexcept) {
    SwigType qualifiers;
    String refqualifier = null;
    if (nexcept == null || Equal(nexcept, "false"))
      return qualifier;
    qualifiers = qualifier != null ? Copy(qualifier) : NewStringEmpty();
    if (SwigType_isanyreference(qualifiers))
      refqualifier = SwigType_pop(qualifiers);
    SwigType_add_qualifier(qualifiers, "noexcept");
    if (refqualifier != null) {
      SwigType_push(qualifiers, refqualifier);
      Delete(refqualifier);
    }
    return qualifiers;
  }

  /* The parse of a part of a declaration. 'tok' selects the start rule. */
  private static Doh cparse_string(String ns, int tok) {
    Seek(ns, 0, SEEK_SET);
    scanner_file(ns);
    top = null;
    scanner_next_token(tok);
    if (yyparse() == 2) {
      Swig_error(cparse_file, cparse_line, "Parser exceeded stack depth or ran out of memory\n");
      Exit(EXIT_FAILURE);
    }
    return top;
  }

  public static SwigType Swig_cparse_type(String s) => cparse_string(NewString(s), PARSETYPE);

  public static Parm Swig_cparse_parm(String s) {
    String ns = NewString(s);
    Parm p = cparse_string(ns, PARSEPARM);
    Delete(ns);
    return p;
  }

  public static ParmList Swig_cparse_parms(String s, Node file_line_node) {
    String ns;
    string cs = Char(s);
    if (cs != null && At(cs, 0) != '(') {
      ns = NewStringf("(%s)", s);
    } else {
      ns = NewString(s);
    }
    Setfile(ns, Getfile(file_line_node));
    Setline(ns, Getline(file_line_node));
    return cparse_string(ns, PARSEPARMS);
  }
}
