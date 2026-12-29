global using static Swig.csharp_cxx;

namespace Swig;

#pragma warning disable CS0169, CS0414, CS0649 // The unported members use the fields. Remove this line when the file is ported.

public class CSHARP : Language {
  private static string usage = "C# Options (available with -csharp)\n     -dllimport <dl> - Override DllImport attribute name to <dl>\n     -namespace <nm> - Generate wrappers into C# namespace <nm>\n     -noproxy        - Generate the low-level functional interface instead\n                       of proxy classes\n     -oldvarnames    - Old intermediary method names for variable wrappers\n     -outfile <file> - Write all C# into a single <file> located in the output directory\n\n";
  private String empty_string;
  private String public_string;
  private String protected_string;
  private Hash swig_types_hash;
  private File f_begin;
  private File f_runtime;
  private File f_runtime_h;
  private File f_header;
  private File f_wrappers;
  private File f_init;
  private File f_directors;
  private File f_directors_h;
  private File f_single_out;
  private List filenames_list;
  private bool proxy_flag;
  private bool native_function_flag;
  private bool enum_constant_flag;
  private bool static_flag;
  private bool variable_wrapper_flag;
  private bool wrapping_member_flag;
  private bool global_variable_flag;
  private bool old_variable_names;
  private bool generate_property_declaration_flag;
  private bool doxygen;
  private String imclass_name;
  private String module_class_name;
  private String imclass_class_code;
  private String proxy_class_def;
  private String proxy_class_code;
  private String interface_class_code;
  private String module_class_code;
  private String proxy_class_name;
  private String full_imclass_name;
  private String variable_name;
  private String proxy_class_constants_code;
  private String module_class_constants_code;
  private String common_begin_code;
  private String enum_code;
  private String dllimport;
  private String namespce;
  private String imclass_imports;
  private String module_imports;
  private String imclass_baseclass;
  private String module_baseclass;
  private String imclass_interfaces;
  private String module_interfaces;
  private String imclass_class_modifiers;
  private String module_class_modifiers;
  private String upcasts_code;
  private String imclass_cppcasts_code;
  private String director_callback_typedefs;
  private String director_callbacks;
  private String director_delegate_callback;
  private String director_delegate_definitions;
  private String director_delegate_instances;
  private String director_method_types;
  private String director_connect_parms;
  private String destructor_call;
  private String output_file;
  private List dmethods_seq;
  private Hash dmethods_table;
  private int n_dmethods;
  private int n_directors;
  private int first_class_dmethod;
  private int curr_class_dmethod;
  private int nesting_depth;

  public enum EnumFeature { SimpleEnum, TypeunsafeEnum, TypesafeEnum, ProperEnum }

  public CSHARP() {
    empty_string = NewString("");
    public_string = NewString("public");
    protected_string = NewString("protected");
    proxy_flag = true;
    /* for now, multiple inheritance in directors is disabled */
    director_multiple_inheritance = 0;
    directorLanguage();
  }

  public String getProxyName(SwigType t) => throw new NotImplementedException("CSHARP::getProxyName");
  public override void main(int argc, string[] argv) {

    SWIG_library_directory("csharp");

    int doxygen_translator_flags = 0;

    // Look for certain command line options
    for (int i = 1; i < argc; i++) {
      if (argv[i] != null) {
        if (strcmp(argv[i], "-dllimport") == 0) {
          if (argv[i + 1] != null) {
            dllimport = NewString("");
            Printf(dllimport, argv[i + 1]);
            Swig_mark_arg(i);
            Swig_mark_arg(i + 1);
            i++;
          } else {
            Swig_arg_error();
          }
        } else if (strcmp(argv[i], "-namespace") == 0) {
          if (argv[i + 1] != null) {
            namespce = NewString("");
            Printf(namespce, argv[i + 1]);
            if (Len(namespce) == 0) {
              Delete(namespce);
              namespce = null;
            }
            Swig_mark_arg(i);
            Swig_mark_arg(i + 1);
            i++;
          } else {
            Swig_arg_error();
          }
        } else if ((strcmp(argv[i], "-noproxy") == 0)) {
          Swig_mark_arg(i);
          proxy_flag = false;
        } else if (strcmp(argv[i], "-oldvarnames") == 0) {
          Swig_mark_arg(i);
          old_variable_names = true;
        } else if (strcmp(argv[i], "-outfile") == 0) {
          if (argv[i + 1] != null) {
            output_file = NewString("");
            Printf(output_file, argv[i + 1]);
            Swig_mark_arg(i);
            Swig_mark_arg(i + 1);
            i++;
          } else {
            Swig_arg_error();
          }
        } else if (strcmp(argv[i], "-doxygen") == 0) {
          doxygen = true;
          scan_doxygen_comments = 1;
          Swig_mark_arg(i);
        } else if (strcmp(argv[i], "-debug-doxygen-translator") == 0) {
          doxygen_translator_flags |= DoxygenTranslator.debug_translator;
          Swig_mark_arg(i);
        } else if (strcmp(argv[i], "-debug-doxygen-parser") == 0) {
          doxygen_translator_flags |= DoxygenTranslator.debug_parser;
          Swig_mark_arg(i);
        } else if (strcmp(argv[i], "-help") == 0) {
          Printf(stdout, "%s", usage);
        }
      }
    }

    if (doxygen)
      doxygenTranslator = new CSharpDocConverter(doxygen_translator_flags);

    // Add a symbol to the parser for conditional compilation
    Preprocessor_define("SWIGCSHARP 1", 0);

    SWIG_config_file("csharp.swg");

    allow_overloading();
    Swig_interface_feature_enable();
  }
  public override int top(Node n) => throw new NotImplementedException("CSHARP::top");
  public void emitBanner(File f) => throw new NotImplementedException("CSHARP::emitBanner");
  public File getOutputFile(String dir, String name) => throw new NotImplementedException("CSHARP::getOutputFile");
  public Doh addUpcallMethod(String imclass_method, String class_method, String decl, String overloaded_name) => throw new NotImplementedException("CSHARP::addUpcallMethod");
  public override int nativeWrapper(Node n) => throw new NotImplementedException("CSHARP::nativeWrapper");
  public override int functionWrapper(Node n) => throw new NotImplementedException("CSHARP::functionWrapper");
  public override int variableWrapper(Node n) => throw new NotImplementedException("CSHARP::variableWrapper");
  public override int globalvariableHandler(Node n) => throw new NotImplementedException("CSHARP::globalvariableHandler");
  public String getCurrentScopeName(String nspace) => throw new NotImplementedException("CSHARP::getCurrentScopeName");
  public override int enumDeclaration(Node n) => throw new NotImplementedException("CSHARP::enumDeclaration");
  public override int enumvalueDeclaration(Node n) => throw new NotImplementedException("CSHARP::enumvalueDeclaration");
  public override int constantWrapper(Node n) => throw new NotImplementedException("CSHARP::constantWrapper");
  public override int insertDirective(Node n) => throw new NotImplementedException("CSHARP::insertDirective");
  public override int pragmaDirective(Node n) => throw new NotImplementedException("CSHARP::pragmaDirective");
  public String getQualifiedInterfaceName(Node n) => throw new NotImplementedException("CSHARP::getQualifiedInterfaceName");
  public String getInterfaceName(SwigType t, bool qualified) => throw new NotImplementedException("CSHARP::getInterfaceName");
  public void addInterfaceNameAndUpcasts(SwigType smart, String interface_list, String interface_upcasts, List base_list, SwigType c_classname) => throw new NotImplementedException("CSHARP::addInterfaceNameAndUpcasts");
  public void upcastsCode(SwigType smart, SwigType bsmart, String upcast_method_name, SwigType c_classname, SwigType c_baseclassname) => throw new NotImplementedException("CSHARP::upcastsCode");
  public void emitProxyClassDefAndCPPCasts(Node n) => throw new NotImplementedException("CSHARP::emitProxyClassDefAndCPPCasts");
  public void emitInterfaceDeclaration(Node n, String interface_name, File f_interface) => throw new NotImplementedException("CSHARP::emitInterfaceDeclaration");
  public override int classHandler(Node n) => throw new NotImplementedException("CSHARP::classHandler");
  public void printArgumentDeclaration(Node n, Parm p, String param_type, String arg, String code) => throw new NotImplementedException("CSHARP::printArgumentDeclaration");
  public override int memberfunctionHandler(Node n) => throw new NotImplementedException("CSHARP::memberfunctionHandler");
  public override int staticmemberfunctionHandler(Node n) => throw new NotImplementedException("CSHARP::staticmemberfunctionHandler");
  public void proxyClassFunctionHandler(Node n) => throw new NotImplementedException("CSHARP::proxyClassFunctionHandler");
  public override int constructorHandler(Node n) => throw new NotImplementedException("CSHARP::constructorHandler");
  public override int destructorHandler(Node n) => throw new NotImplementedException("CSHARP::destructorHandler");
  public override int membervariableHandler(Node n) => throw new NotImplementedException("CSHARP::membervariableHandler");
  public override int staticmembervariableHandler(Node n) => throw new NotImplementedException("CSHARP::staticmembervariableHandler");
  public override int memberconstantHandler(Node n) => throw new NotImplementedException("CSHARP::memberconstantHandler");
  public String getOverloadedName(Node n) => throw new NotImplementedException("CSHARP::getOverloadedName");
  public void moduleClassFunctionHandler(Node n) => throw new NotImplementedException("CSHARP::moduleClassFunctionHandler");
  public override void replaceSpecialVariables(String method, String tm, Parm parm) => throw new NotImplementedException("CSHARP::replaceSpecialVariables");
  public EnumFeature decodeEnumFeature(Node n) => throw new NotImplementedException("CSHARP::decodeEnumFeature");
  public String enumValue(Node n) => throw new NotImplementedException("CSHARP::enumValue");
  public String getEnumName(SwigType t) => throw new NotImplementedException("CSHARP::getEnumName");
  public bool substituteClassname(SwigType pt, String tm) => throw new NotImplementedException("CSHARP::substituteClassname");
  public void substituteClassnameSpecialVariable(SwigType classnametype, String tm, string classnamespecialvariable) => throw new NotImplementedException("CSHARP::substituteClassnameSpecialVariable");
  public void substituteInterfacenameSpecialVariable(SwigType interfacenametype, String tm, string interfacenamespecialvariable, bool qualified) => throw new NotImplementedException("CSHARP::substituteInterfacenameSpecialVariable");
  public void emitTypeWrapperClass(String classname, SwigType type) => throw new NotImplementedException("CSHARP::emitTypeWrapperClass");
  public String typemapLookup(Node n, Doh tmap_method, SwigType type, int warning, Node typemap_attributes = null) => throw new NotImplementedException("CSHARP::typemapLookup");
  public String typemapExists(Node n, Doh tmap_method, SwigType type) => throw new NotImplementedException("CSHARP::typemapExists");
  public void canThrow(Node n, Doh typemap, Node parameter) => throw new NotImplementedException("CSHARP::canThrow");
  public void excodeSubstitute(Node n, String code, String typemap, Node parameter) => throw new NotImplementedException("CSHARP::excodeSubstitute");
  public void addOpenNamespace(String nspace, File file) => throw new NotImplementedException("CSHARP::addOpenNamespace");
  public void addCloseNamespace(String nspace, File file) => throw new NotImplementedException("CSHARP::addCloseNamespace");
  public String outputDirectory(String nspace) => throw new NotImplementedException("CSHARP::outputDirectory");
  public void emitDirectorUpcalls() => throw new NotImplementedException("CSHARP::emitDirectorUpcalls");
  public void emitDirectorExtraMethods(Node n) => throw new NotImplementedException("CSHARP::emitDirectorExtraMethods");
  public override int classDirectorMethod(Node n, Node parent, String super) => throw new NotImplementedException("CSHARP::classDirectorMethod");
  public override int classDirectorConstructor(Node n) => throw new NotImplementedException("CSHARP::classDirectorConstructor");
  public override int classDirectorDefaultConstructor(Node n) => throw new NotImplementedException("CSHARP::classDirectorDefaultConstructor");
  public override int classDirectorInit(Node n) => throw new NotImplementedException("CSHARP::classDirectorInit");
  public override int classDeclaration(Node n) => throw new NotImplementedException("CSHARP::classDeclaration");
  public override int classDirectorDestructor(Node n) => throw new NotImplementedException("CSHARP::classDirectorDestructor");
  public override int classDirectorEnd(Node n) => throw new NotImplementedException("CSHARP::classDirectorEnd");
  public override int classDirectorDisown(Node n) => throw new NotImplementedException("CSHARP::classDirectorDisown");
  protected override bool extraDirectorProtectedCPPMethodsRequired() => throw new NotImplementedException("CSHARP::extraDirectorProtectedCPPMethodsRequired");
  public void directorDeclaration(Node n) => throw new NotImplementedException("CSHARP::directorDeclaration");
  public bool have_docstring(Node n) => throw new NotImplementedException("CSHARP::have_docstring");
  public String docstring(Node n, string indent = "") => throw new NotImplementedException("CSHARP::docstring");
  public String indent_docstring(String code, string indent) => throw new NotImplementedException("CSHARP::indent_docstring");
  public override NestedClassSupport nestedClassesSupport() {
    return NestedClassSupport.NCS_Full;
  }
}

public static partial class csharp_cxx {
  public static Language swig_csharp() => throw new NotImplementedException("swig_csharp");
}
