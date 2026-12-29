global using static Swig.lang_cxx;

namespace Swig;

#pragma warning disable CS0169, CS0414, CS0649 // The unported members use the fields. Remove this line when the file is ported.

public abstract class Dispatcher {
  public enum AccessMode { PUBLIC, PRIVATE, PROTECTED }

  public virtual int emit_one(Node n) => throw new NotImplementedException("Dispatcher::emit_one");
  public virtual int emit_children(Node n) => throw new NotImplementedException("Dispatcher::emit_children");
  public virtual int defaultHandler(Node n) => throw new NotImplementedException("Dispatcher::defaultHandler");
  public abstract int top(Node n);
  public virtual int applyDirective(Node n) => throw new NotImplementedException("Dispatcher::applyDirective");
  public virtual int clearDirective(Node n) => throw new NotImplementedException("Dispatcher::clearDirective");
  public virtual int constantDirective(Node n) => throw new NotImplementedException("Dispatcher::constantDirective");
  public virtual int extendDirective(Node n) => throw new NotImplementedException("Dispatcher::extendDirective");
  public virtual int fragmentDirective(Node n) => throw new NotImplementedException("Dispatcher::fragmentDirective");
  public virtual int importDirective(Node n) => throw new NotImplementedException("Dispatcher::importDirective");
  public virtual int includeDirective(Node n) => throw new NotImplementedException("Dispatcher::includeDirective");
  public virtual int insertDirective(Node n) => throw new NotImplementedException("Dispatcher::insertDirective");
  public virtual int moduleDirective(Node n) => throw new NotImplementedException("Dispatcher::moduleDirective");
  public virtual int nativeDirective(Node n) => throw new NotImplementedException("Dispatcher::nativeDirective");
  public virtual int pragmaDirective(Node n) => throw new NotImplementedException("Dispatcher::pragmaDirective");
  public virtual int typemapDirective(Node n) => throw new NotImplementedException("Dispatcher::typemapDirective");
  public virtual int typemapitemDirective(Node n) => throw new NotImplementedException("Dispatcher::typemapitemDirective");
  public virtual int typemapcopyDirective(Node n) => throw new NotImplementedException("Dispatcher::typemapcopyDirective");
  public virtual int typesDirective(Node n) => throw new NotImplementedException("Dispatcher::typesDirective");
  public virtual int cDeclaration(Node n) => throw new NotImplementedException("Dispatcher::cDeclaration");
  public virtual int externDeclaration(Node n) => throw new NotImplementedException("Dispatcher::externDeclaration");
  public virtual int enumDeclaration(Node n) => throw new NotImplementedException("Dispatcher::enumDeclaration");
  public virtual int enumvalueDeclaration(Node n) => throw new NotImplementedException("Dispatcher::enumvalueDeclaration");
  public virtual int enumforwardDeclaration(Node n) => throw new NotImplementedException("Dispatcher::enumforwardDeclaration");
  public virtual int classDeclaration(Node n) => throw new NotImplementedException("Dispatcher::classDeclaration");
  public virtual int classforwardDeclaration(Node n) => throw new NotImplementedException("Dispatcher::classforwardDeclaration");
  public virtual int constructorDeclaration(Node n) => throw new NotImplementedException("Dispatcher::constructorDeclaration");
  public virtual int destructorDeclaration(Node n) => throw new NotImplementedException("Dispatcher::destructorDeclaration");
  public virtual int accessDeclaration(Node n) => throw new NotImplementedException("Dispatcher::accessDeclaration");
  public virtual int usingDeclaration(Node n) => throw new NotImplementedException("Dispatcher::usingDeclaration");
  public virtual int namespaceDeclaration(Node n) => throw new NotImplementedException("Dispatcher::namespaceDeclaration");
  public virtual int templateDeclaration(Node n) => throw new NotImplementedException("Dispatcher::templateDeclaration");
  public virtual int lambdaDeclaration(Node n) => throw new NotImplementedException("Dispatcher::lambdaDeclaration");
  protected AccessMode cplus_mode;
  protected AccessMode accessModeFromString(String access) => throw new NotImplementedException("Dispatcher::accessModeFromString");
  protected bool abstractClassTest(Node n) => throw new NotImplementedException("Dispatcher::abstractClassTest");
}

public class Language : Dispatcher {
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
  public override int emit_one(Node n) => throw new NotImplementedException("Language::emit_one");
  public String directorClassName(Node n) => throw new NotImplementedException("Language::directorClassName");
  public virtual void main(int argc, string[] argv) => throw new NotImplementedException("Language::main");
  public override int top(Node n) => throw new NotImplementedException("Language::top");
  public override int applyDirective(Node n) => throw new NotImplementedException("Language::applyDirective");
  public override int clearDirective(Node n) => throw new NotImplementedException("Language::clearDirective");
  public override int constantDirective(Node n) => throw new NotImplementedException("Language::constantDirective");
  public override int extendDirective(Node n) => throw new NotImplementedException("Language::extendDirective");
  public override int fragmentDirective(Node n) => throw new NotImplementedException("Language::fragmentDirective");
  public override int importDirective(Node n) => throw new NotImplementedException("Language::importDirective");
  public override int includeDirective(Node n) => throw new NotImplementedException("Language::includeDirective");
  public override int insertDirective(Node n) => throw new NotImplementedException("Language::insertDirective");
  public override int moduleDirective(Node n) => throw new NotImplementedException("Language::moduleDirective");
  public override int nativeDirective(Node n) => throw new NotImplementedException("Language::nativeDirective");
  public override int pragmaDirective(Node n) => throw new NotImplementedException("Language::pragmaDirective");
  public override int typemapDirective(Node n) => throw new NotImplementedException("Language::typemapDirective");
  public override int typemapcopyDirective(Node n) => throw new NotImplementedException("Language::typemapcopyDirective");
  public override int typesDirective(Node n) => throw new NotImplementedException("Language::typesDirective");
  public override int cDeclaration(Node n) => throw new NotImplementedException("Language::cDeclaration");
  public override int externDeclaration(Node n) => throw new NotImplementedException("Language::externDeclaration");
  public override int enumDeclaration(Node n) => throw new NotImplementedException("Language::enumDeclaration");
  public override int enumvalueDeclaration(Node n) => throw new NotImplementedException("Language::enumvalueDeclaration");
  public override int enumforwardDeclaration(Node n) => throw new NotImplementedException("Language::enumforwardDeclaration");
  public override int classDeclaration(Node n) => throw new NotImplementedException("Language::classDeclaration");
  public override int classforwardDeclaration(Node n) => throw new NotImplementedException("Language::classforwardDeclaration");
  public override int constructorDeclaration(Node n) => throw new NotImplementedException("Language::constructorDeclaration");
  public override int destructorDeclaration(Node n) => throw new NotImplementedException("Language::destructorDeclaration");
  public override int accessDeclaration(Node n) => throw new NotImplementedException("Language::accessDeclaration");
  public override int namespaceDeclaration(Node n) => throw new NotImplementedException("Language::namespaceDeclaration");
  public override int usingDeclaration(Node n) => throw new NotImplementedException("Language::usingDeclaration");
  public virtual int functionHandler(Node n) => throw new NotImplementedException("Language::functionHandler");
  public virtual int globalfunctionHandler(Node n) => throw new NotImplementedException("Language::globalfunctionHandler");
  public virtual int memberfunctionHandler(Node n) => throw new NotImplementedException("Language::memberfunctionHandler");
  public virtual int staticmemberfunctionHandler(Node n) => throw new NotImplementedException("Language::staticmemberfunctionHandler");
  public virtual int callbackfunctionHandler(Node n) => throw new NotImplementedException("Language::callbackfunctionHandler");
  public virtual int variableHandler(Node n) => throw new NotImplementedException("Language::variableHandler");
  public virtual int globalvariableHandler(Node n) => throw new NotImplementedException("Language::globalvariableHandler");
  public virtual int membervariableHandler(Node n) => throw new NotImplementedException("Language::membervariableHandler");
  public virtual int staticmembervariableHandler(Node n) => throw new NotImplementedException("Language::staticmembervariableHandler");
  public virtual int memberconstantHandler(Node n) => throw new NotImplementedException("Language::memberconstantHandler");
  public virtual int constructorHandler(Node n) => throw new NotImplementedException("Language::constructorHandler");
  public virtual int copyconstructorHandler(Node n) => throw new NotImplementedException("Language::copyconstructorHandler");
  public virtual int destructorHandler(Node n) => throw new NotImplementedException("Language::destructorHandler");
  public virtual int classHandler(Node n) => throw new NotImplementedException("Language::classHandler");
  public virtual int typedefHandler(Node n) => throw new NotImplementedException("Language::typedefHandler");
  public virtual int constantWrapper(Node n) => throw new NotImplementedException("Language::constantWrapper");
  public virtual int variableWrapper(Node n) => throw new NotImplementedException("Language::variableWrapper");
  public virtual int functionWrapper(Node n) => throw new NotImplementedException("Language::functionWrapper");
  public virtual int nativeWrapper(Node n) => throw new NotImplementedException("Language::nativeWrapper");
  public virtual int classDirector(Node n) => throw new NotImplementedException("Language::classDirector");
  public virtual int classDirectorInit(Node n) => throw new NotImplementedException("Language::classDirectorInit");
  public virtual int classDirectorEnd(Node n) => throw new NotImplementedException("Language::classDirectorEnd");
  public virtual int unrollVirtualMethods(Node n, Node parent, List vm, ref int virtual_destructor, int protectedbase = 0) => throw new NotImplementedException("Language::unrollVirtualMethods");
  public virtual int classDirectorConstructor(Node n) => throw new NotImplementedException("Language::classDirectorConstructor");
  public virtual int classDirectorDefaultConstructor(Node n) => throw new NotImplementedException("Language::classDirectorDefaultConstructor");
  public virtual int classDirectorMethod(Node n, Node parent, String super) => throw new NotImplementedException("Language::classDirectorMethod");
  public virtual int classDirectorConstructors(Node n) => throw new NotImplementedException("Language::classDirectorConstructors");
  public virtual int classDirectorDestructor(Node n) => throw new NotImplementedException("Language::classDirectorDestructor");
  public virtual int classDirectorMethods(Node n) => throw new NotImplementedException("Language::classDirectorMethods");
  public virtual int classDirectorDisown(Node n) => throw new NotImplementedException("Language::classDirectorDisown");
  public virtual bool validIdentifier(String s) => throw new NotImplementedException("Language::validIdentifier");
  public virtual bool addSymbol(String s, Node n, Doh scope) => throw new NotImplementedException("Language::addSymbol");
  public bool addSymbol(String s, Node n) => addSymbol(s, n, "");
  public virtual bool addInterfaceSymbol(String interface_name, Node n, Doh scope) => throw new NotImplementedException("Language::addInterfaceSymbol");
  public bool addInterfaceSymbol(String interface_name, Node n) => addInterfaceSymbol(interface_name, n, "");
  public virtual void dumpSymbols() => throw new NotImplementedException("Language::dumpSymbols");
  public virtual Node symbolLookup(String s, Doh scope) => throw new NotImplementedException("Language::symbolLookup");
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
  public virtual Hash symbolScopePseudoSymbolLookup(Doh scope) => throw new NotImplementedException("Language::symbolScopePseudoSymbolLookup");
  public static Node classLookup(SwigType s) => throw new NotImplementedException("Language::classLookup");
  public static Node enumLookup(SwigType s) => throw new NotImplementedException("Language::enumLookup");
  public virtual bool is_immutable(Node n) => throw new NotImplementedException("Language::is_immutable");
  public virtual String runtimeCode() => throw new NotImplementedException("Language::runtimeCode");
  public virtual String defaultExternalRuntimeFilename() => throw new NotImplementedException("Language::defaultExternalRuntimeFilename");
  public virtual void replaceSpecialVariables(String method, String tm, Parm parm) => throw new NotImplementedException("Language::replaceSpecialVariables");
  public virtual String composeOutputType(Node n, List types) => throw new NotImplementedException("Language::composeOutputType");
  public void enable_cplus_runtime_mode() => throw new NotImplementedException("Language::enable_cplus_runtime_mode");
  public bool cplus_runtime_mode() => throw new NotImplementedException("Language::cplus_runtime_mode");
  public void directorLanguage(int val = 1) {
    director_language = val;
  }
  public void allow_directors(int val = 1) => throw new NotImplementedException("Language::allow_directors");
  public void allow_dirprot(int val = 1) => throw new NotImplementedException("Language::allow_dirprot");
  public void allow_allprotected(int val = 0) => throw new NotImplementedException("Language::allow_allprotected");
  public bool dirprot_mode() => throw new NotImplementedException("Language::dirprot_mode");
  public bool need_nonpublic_ctor(Node n) => throw new NotImplementedException("Language::need_nonpublic_ctor");
  public bool need_nonpublic_member(Node n) => throw new NotImplementedException("Language::need_nonpublic_member");
  public void setSubclassInstanceCheck(String s) => throw new NotImplementedException("Language::setSubclassInstanceCheck");
  public void setOverloadResolutionTemplates(String argc, String argv) => throw new NotImplementedException("Language::setOverloadResolutionTemplates");
  public static bool isStaticFunction(Node n) => throw new NotImplementedException("Language::isStaticFunction");
  public static Language instance() => throw new NotImplementedException("Language::instance");
  protected void allow_multiple_input(int val = 1) => throw new NotImplementedException("Language::allow_multiple_input");
  protected void allow_overloading(int val = 1) {
    overloading = val;
  }
  protected bool is_wrapping_class() => throw new NotImplementedException("Language::is_wrapping_class");
  protected Node getCurrentClass() => throw new NotImplementedException("Language::getCurrentClass");
  protected String getNSpace() => throw new NotImplementedException("Language::getNSpace");
  protected String getClassName() => throw new NotImplementedException("Language::getClassName");
  protected Hash getClassHash() => throw new NotImplementedException("Language::getClassHash");
  protected String getClassPrefix() => throw new NotImplementedException("Language::getClassPrefix");
  protected String getEnumClassPrefix() => throw new NotImplementedException("Language::getEnumClassPrefix");
  protected String getClassType() => throw new NotImplementedException("Language::getClassType");
  protected int is_smart_pointer() => throw new NotImplementedException("Language::is_smart_pointer");
  protected virtual String makeParameterName(Node n, Parm p, int arg_num, bool setter = false) => throw new NotImplementedException("Language::makeParameterName");
  protected virtual bool extraDirectorProtectedCPPMethodsRequired() => throw new NotImplementedException("Language::extraDirectorProtectedCPPMethodsRequired");
  public virtual NestedClassSupport nestedClassesSupport() {
    return NestedClassSupport.NCS_Unknown;
  }
  public virtual bool kwargsSupport() {
    return false;
  }
  protected bool isNonVirtualProtectedAccess(Node n) => throw new NotImplementedException("Language::isNonVirtualProtectedAccess");
  protected int use_naturalvar_mode(Node n) => throw new NotImplementedException("Language::use_naturalvar_mode");
  protected String none_comparison;
  protected String director_ctor_code;
  protected String director_prot_ctor_code;
  protected int director_multiple_inheritance;
  protected DoxygenTranslator doxygenTranslator;
  private void unrollOneVirtualMethod(String classname, Node n, Node parent, List vm, ref int virtual_destructor, int protectedbase) => throw new NotImplementedException("Language::unrollOneVirtualMethod");
  private Hash symtabs;
  private int overloading;
  private int multiinput;
  private int cplus_runtime;
  private static int director_language;
  private static Language this_;
}

public static partial class lang_cxx {
  public static int Abstract;
  public static int ImportMode;
  public static int IsVirtual;
  public static int line_number;
  public static String input_file;
  public static int SmartPointer;

  public static bool Swig_directors_enabled() => throw new NotImplementedException("Swig_directors_enabled");
  private static int director_mode;
  private static int director_protected_mode;
  public static void Wrapper_director_mode_set(int flag) {
    director_mode = flag;
  }
  public static void Wrapper_director_protected_mode_set(int flag) {
    director_protected_mode = flag;
  }
  public static void Wrapper_all_protected_mode_set(int flag) => throw new NotImplementedException("Wrapper_all_protected_mode_set");
  public static void Wrapper_naturalvar_mode_set(int flag) => throw new NotImplementedException("Wrapper_naturalvar_mode_set");
  public static bool Swig_director_mode() => throw new NotImplementedException("Swig_director_mode");
  public static bool Swig_director_protected_mode() => throw new NotImplementedException("Swig_director_protected_mode");
  public static bool Swig_all_protected_mode() => throw new NotImplementedException("Swig_all_protected_mode");
  public static void Language_replace_special_variables(String method, String tm, Parm parm) => throw new NotImplementedException("Language_replace_special_variables");
  public static SwigType cplus_value_type(SwigType t) => throw new NotImplementedException("cplus_value_type");
}
