global using static Swig.symbol_c;

namespace Swig;

public static partial class symbol_c {
  private static Hash current;
  private static Hash ccurrent;
  private static Hash current_symtab;
  private static Hash symtabs;
  private static Hash global_scope;
  public static void Swig_symbol_print_tables(Symtab symtab) => throw new NotImplementedException("Swig_symbol_print_tables");
  public static void Swig_symbol_print_tables_summary() => throw new NotImplementedException("Swig_symbol_print_tables_summary");
  public static void Swig_symbol_print_symbols() => throw new NotImplementedException("Swig_symbol_print_symbols");
  public static void Swig_symbol_print_csymbols() => throw new NotImplementedException("Swig_symbol_print_csymbols");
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
  public static void Swig_symbol_setscopename(Doh name) => throw new NotImplementedException("Swig_symbol_setscopename");
  public static String Swig_symbol_getscopename() => throw new NotImplementedException("Swig_symbol_getscopename");
  public static Symtab Swig_symbol_getscope(Doh name) => throw new NotImplementedException("Swig_symbol_getscope");
  public static String Swig_symbol_qualifiedscopename(Symtab symtab) => throw new NotImplementedException("Swig_symbol_qualifiedscopename");
  public static String Swig_symbol_qualified_language_scopename(Symtab n) => throw new NotImplementedException("Swig_symbol_qualified_language_scopename");
  public static Symtab Swig_symbol_newscope() => throw new NotImplementedException("Swig_symbol_newscope");
  public static Symtab Swig_symbol_setscope(Symtab sym) => throw new NotImplementedException("Swig_symbol_setscope");
  public static Symtab Swig_symbol_popscope() => throw new NotImplementedException("Swig_symbol_popscope");
  public static Symtab Swig_symbol_global_scope() => throw new NotImplementedException("Swig_symbol_global_scope");
  public static Symtab Swig_symbol_current() => throw new NotImplementedException("Swig_symbol_current");
  public static void Swig_symbol_alias(Doh aliasname, Symtab s) => throw new NotImplementedException("Swig_symbol_alias");
  public static void Swig_symbol_inherit(Symtab s) => throw new NotImplementedException("Swig_symbol_inherit");
  public static void Swig_symbol_cadd(Doh name, Node n) => throw new NotImplementedException("Swig_symbol_cadd");
  public static Node Swig_symbol_add(Doh symname, Node n) => throw new NotImplementedException("Swig_symbol_add");
  public static void Swig_symbol_conflict_warn(Node n, Node c, String symname, int inclass) => throw new NotImplementedException("Swig_symbol_conflict_warn");
  public static Node Swig_symbol_clookup_resolve_typedef(Doh name, Symtab n) => throw new NotImplementedException("Swig_symbol_clookup_resolve_typedef");
  public static Node Swig_symbol_clookup(Doh name, Symtab n) => throw new NotImplementedException("Swig_symbol_clookup");
  public static Node Swig_symbol_clookup_check(Doh name, Symtab n, Func<Node, Node> checkfunc) => throw new NotImplementedException("Swig_symbol_clookup_check");
  public static Node Swig_symbol_clookup_local(Doh name, Symtab n) => throw new NotImplementedException("Swig_symbol_clookup_local");
  public static Node Swig_symbol_clookup_local_check(Doh name, Symtab n, Func<Node, Node> checkfunc) => throw new NotImplementedException("Swig_symbol_clookup_local_check");
  public static Node Swig_symbol_clookup_no_inherit(Doh name, Symtab n) => throw new NotImplementedException("Swig_symbol_clookup_no_inherit");
  public static Symtab Swig_symbol_cscope(Doh name, Symtab symtab) => throw new NotImplementedException("Swig_symbol_cscope");
  public static void Swig_symbol_remove(Node n) => throw new NotImplementedException("Swig_symbol_remove");
  public static void Swig_symbol_fix_overname(Node n) => throw new NotImplementedException("Swig_symbol_fix_overname");
  public static String Swig_symbol_qualified(Node n) => throw new NotImplementedException("Swig_symbol_qualified");
  public static Node Swig_symbol_isoverloaded(Node n) => throw new NotImplementedException("Swig_symbol_isoverloaded");
  public static SwigType Swig_symbol_type_qualify(SwigType t, Symtab st) => throw new NotImplementedException("Swig_symbol_type_qualify");
  public static SwigType Swig_symbol_typedef_reduce(SwigType ty, Symtab tab) => throw new NotImplementedException("Swig_symbol_typedef_reduce");
  public static String Swig_symbol_string_qualify(String s, Symtab st) => throw new NotImplementedException("Swig_symbol_string_qualify");
  public static ParmList Swig_symbol_template_defargs(Parm parms, Parm targs, Symtab tscope, Symtab tsdecl) => throw new NotImplementedException("Swig_symbol_template_defargs");
  public static SwigType Swig_symbol_template_deftype(SwigType type, Symtab tscope) => throw new NotImplementedException("Swig_symbol_template_deftype");
  public static SwigType Swig_symbol_template_param_eval(SwigType p, Symtab symtab) => throw new NotImplementedException("Swig_symbol_template_param_eval");
  public static bool Swig_symbol_isvalid(String s) => throw new NotImplementedException("Swig_symbol_isvalid");
}
