/* -----------------------------------------------------------------------------
 * This file is part of SWIG, which is licensed as a whole under version 3
 * (or any later version) of the GNU General Public License. Some additional
 * terms also apply to certain portions of SWIG. The full details of the SWIG
 * license and copyrights can be found in the LICENSE and COPYRIGHT files
 * included with the SWIG source code as distributed by the SWIG developers
 * and at https://www.swig.org/legal.html.
 *
 * main.cxx
 *
 * Main entry point to the SWIG core.
 * ----------------------------------------------------------------------------- */

global using static Swig.main_cxx;

using System.Runtime.InteropServices;
using System.Threading;

namespace Swig;

internal static class Program {
  // The recursive functions of the parser and the type system need a large stack.
  private const int STACK_SIZE = 256 * 1024 * 1024;

  private static int Main(string[] args) {
    reexec(args);
    Shard.Init(args);
    int status = 1;
    Thread thread = new Thread(() => {
      // An unhandled exception does not raise ProcessExit, thus flush here to keep the output.
      try { status = run(args); } catch { Shard.AtExit(); fflush(null); throw; }
    }, STACK_SIZE);
    thread.Start();
    thread.Join();
    return status;
  }

  [DllImport("libc")]
  private static extern int setenv(string name, string value, int overwrite);
  [DllImport("libc")]
  private static extern int execv(string path, string[] argv);

  // A gen0 budget of 256 MB removes most collections. The GC reads it only from the environment,
  // at startup, thus start the program again. A value of the user wins.
  // shortcut: not on Windows, which has no exec. Start a child process there if the time matters.
  private static void reexec(string[] args) {
    if (OperatingSystem.IsWindows() || Environment.GetEnvironmentVariable("DOTNET_GCgen0size") != null)
      return;
    string path = Environment.ProcessPath;
    string[] argv = [path, .. args, null];
    if (System.IO.Path.GetFileNameWithoutExtension(path) == "dotnet")
      argv = [path, typeof(Program).Assembly.Location, .. args, null];
    setenv("DOTNET_GCgen0size", "0x10000000", 1);
    execv(path, argv);   // Returns only on failure. Then continue with the small budget.
  }

  private static int run(string[] args) {
    if (args.Length == 1 && args[0] == "-selfcheck")
      return selfcheck() ? 0 : 1;
    // C argv starts with the program name and ends with NULL.
    string[] argv = new string[args.Length + 2];
    argv[0] = "swig";
    for (int i = 0; i < args.Length; i++)
      argv[i + 1] = from_os(args[i]);
    return swigmain_cxx.main(args.Length + 1, argv);
  }

  // `==` on Doh is reference equality, also for equal text and through an alias.
  private static bool selfcheck() {
    String a = "x";
    String b = "x";
    Doh c = a;
    return !(a == b) && a != b && a == c && (String)(string)null == null && check_putrun();
  }

  // putrun must equal the Putc loop: at the end, in the text, across the end and after the end.
  private static bool check_putrun() {
    foreach (int pos in new[] { 0, 2, 5, 8 }) {
      foreach (string run in new[] { "", "x", "a\n\u0141\u010a\0b\n" }) {
        DohString x = new("ab\ncd"), y = new("ab\ncd");
        if (pos > 5) {
          x.doh_clear();
          y.doh_clear();
        }
        x.sp = y.sp = pos;
        x.putrun(run);
        foreach (char c in run)
          y.doh_putc(c);
        if (x.len != y.len || x.sp != y.sp || x.line != y.line || !x.text.SequenceEqual(y.text))
          return false;
      }
    }
    return true;
  }
}

public static partial class main_cxx {

// Global variables

private static Language lang = null;  // Language method
public static int CPlusPlus = 0;
public static int Extend = 0;       // Extend flag
public static int ForceExtern = 0;  // Force extern mode
public static int Verbose = 0;
public static int AddExtern = 0;
public static int NoExcept = 0;
private static int jobs = 1;  // The option -jobs, see shard.cs
public static int UseWrapperSuffix = 0;  // If 1, append suffix to non-overloaded functions too.

/* Suppress warning messages for private inheritance, etc by default.
   These are enabled by command line option -Wextra.

   WARN_PARSE_PRIVATE_INHERIT                   309
   WARN_PARSE_BUILTIN_NAME                      321
   WARN_PARSE_REDUNDANT                         322
   WARN_TYPE_ABSTRACT                           403
   WARN_TYPE_RVALUE_REF_QUALIFIER_IGNORED       405
   WARN_LANG_OVERLOAD_CONST                     512
 */
private const string EXTRA_WARNINGS = "309,403,405,512,321,322";

// extern ModuleName, ignore_nested_classes and kwargs_supported: defined elsewhere, no declaration here.

/* usage string split into multiple parts otherwise string is too big for some compilers */
/* naming conventions for commandline options - no underscores, no capital letters, join words together
 * except when using a common prefix, then use '-' to separate, eg the debug-xxx options */
private const string usage1 = "\nGeneral Options\n" +
"     -addextern      - Add extra extern declarations (deprecated)\n" +
"     -c++            - Enable C++ processing\n" +
"     -co <file>      - Check <file> out of the SWIG library\n" +
"     -copyctor       - Automatically generate copy constructors wherever possible\n" +
"     -cpperraswarn   - Treat the preprocessor #error statement as #warning (default)\n" +
"     -cppext <ext>   - Change file extension of generated C++ files to <ext>\n" +
"                       (default is cxx)\n" +
"     -copyright      - Display copyright notices\n" +
"     -debug-classes  - Display information about the classes found in the interface\n" +
"     -debug-module <n>- Display module parse tree at stages 1-4, <n> is a csv list of stages\n" +
"     -debug-symtabs  - Display symbol tables information\n" +
"     -debug-symbols  - Display target language symbols in the symbol tables\n" +
"     -debug-csymbols - Display C symbols in the symbol tables\n" +
"     -debug-lsymbols - Display target language layer symbols\n" +
"     -debug-quiet    - Display less parse tree node debug info when using other -debug options\n" +
"     -debug-tags     - Display information about the tags found in the interface\n" +
"     -debug-template - Display information for debugging templates\n" +
"     -debug-top <n>  - Display entire parse tree at stages 1-4, <n> is a csv list of stages\n" +
"     -debug-typedef  - Display information about the types and typedefs in the interface\n" +
"     -debug-typemap  - Display typemap debugging information\n" +
"     -debug-tmsearch - Display typemap search debugging information\n" +
"     -debug-tmused   - Display typemaps used debugging information\n" +
"     -directors      - Turn on director mode for all the classes, mainly for testing\n" +
"     -dirprot        - Turn on wrapping of protected members for director classes (default)\n" +
"     -D<symbol>[=<value>] - Define symbol <symbol> (for conditional compilation)\n" +
"";

private const string usage2 = "     -E              - Preprocess only, does not generate wrapper code\n" +
"     -external-runtime [file] - Export the SWIG runtime stack\n" +
"     -fakeversion <v>- Make SWIG fake the program version number to <v>\n" +
"     -fcompact       - Compile in compact mode\n" +
"     -features <list>- Set global features, where <list> is a comma separated list of\n" +
"                       features, eg -features directors,autodoc=1\n" +
"                       If no explicit value is given to the feature, a default of 1 is used\n" +
"     -fastdispatch   - Enable fast dispatch mode to produce faster overload dispatcher code\n" +
"     -Fmicrosoft     - Display error/warning messages in Microsoft format\n" +
"     -Fstandard      - Display error/warning messages in commonly used format\n" +
"     -fvirtual       - Compile in virtual elimination mode\n" +
"     -help           - Display help\n" +
"     -I-             - Don't search the current directory\n" +
"     -I<dir>         - Look for SWIG files in directory <dir>\n" +
"     -ignoremissing  - Ignore missing include files\n" +
"     -importall      - Follow all #include statements as imports\n" +
"     -includeall     - Follow all #include statements\n" +
"     -l<ifile>       - Include SWIG library file <ifile>\n" +
"";

private const string usage3 = "     -macroerrors    - Report errors inside macros\n" +
"     -M              - List all dependencies\n" +
"     -MD             - Is equivalent to `-M -MF <file>', except `-E' is not implied\n" +
"     -MF <file>      - Generate dependencies into <file> and continue generating wrappers\n" +
"     -MM             - List dependencies, but omit files in SWIG library\n" +
"     -MMD            - Like `-MD', but omit files in SWIG library\n" +
"     -module <name>  - Set module name to <name>\n" +
"     -MP             - Generate phony targets for all dependencies\n" +
"     -MT <target>    - Set the target of the rule emitted by dependency generation\n" +
"     -nocontract     - Turn off contract checking\n" +
"     -nocpperraswarn - Do not treat the preprocessor #error statement as #warning\n" +
"     -nodefaultctor  - Do not generate implicit default constructors\n" +
"     -nodefaultdtor  - Do not generate implicit default destructors\n" +
"     -nodirprot      - Do not wrap director protected members\n" +
"     -noexcept       - Do not wrap exception specifiers\n" +
"     -nofastdispatch - Disable fast dispatch mode (default)\n" +
"     -nopreprocess   - Skip the preprocessor step\n" +
"     -notemplatereduce - Disable reduction of the typedefs in templates\n" +
"";

private const string usage4 = "     -O              - Enable the optimization options:\n" +
"                        -fastdispatch -fvirtual\n" +
"     -o <outfile>    - Set name of C/C++ output file to <outfile>\n" +
"     -oh <headfile>  - Set name of C++ output header file for directors to <headfile>\n" +
"     -outcurrentdir  - Set default output dir to current dir instead of input file's path\n" +
"     -outdir <dir>   - Set language specific files output directory to <dir>\n" +
"     -pcreversion    - Display PCRE2 version information\n" +
"     -small          - Compile in virtual elimination and compact mode\n" +
"     -std=<standard> - Set the C or C++ language <standard> for inputs\n" +
"     -swiglib        - Report location of SWIG library and exit\n" +
"     -templatereduce - Reduce all the typedefs in templates\n" +
"     -U<symbol>      - Undefine symbol <symbol>\n" +
"     -v              - Run in verbose mode\n" +
"     -version        - Display SWIG version number\n" +
"     -Wall           - Remove all warning suppression, also implies -Wextra\n" +
"     -Wallkw         - Enable keyword warnings for all the supported languages\n" +
"     -Werror         - Treat warnings as errors\n" +
"     -Wextra         - Adds the following additional warnings: " + EXTRA_WARNINGS + "\n" +
"     -w<list>        - Suppress/add warning messages, eg -w401,+321 - see Warnings.html\n" +
"     -xmlout <file>  - Write XML version of the parse tree to <file> after normal processing\n" +
"\n" +
"Options can also be defined using the SWIG_FEATURES environment variable, for example:\n" +
"\n" +
"  $ SWIG_FEATURES=\"-Wall\"\n" +
"  $ export SWIG_FEATURES\n" +
"  $ swig -python interface.i\n" +
"\n" +
"is equivalent to:\n" +
"\n" +
"  $ swig -Wall -python interface.i\n" +
"\n" +
"Arguments may also be passed in a file, separated by whitespace. For example:\n" +
"\n" +
"  $ echo \"-Wall -python interface.i\" > args.txt\n" +
"  $ swig @args.txt\n" +
"\n";

private const int STAGE1 = 1;
private const int STAGE2 = 2;
private const int STAGE3 = 4;
private const int STAGE4 = 8;
private const int STAGEOVERFLOW = 16;

// Local variables
private static String LangSubDir = null;      // Target language library subdirectory
private static String SwigLib = null;         // Library directory
private static String SwigLibWinUnix = null;  // Extra library directory on Windows
private static int freeze = 0;
private static String lang_config = null;
private static string hpp_extension = "h";
private static string cpp_extension = "cxx";
private static string depends_extension = "d";
private static String outdir = null;
private static String xmlout = null;
private static int outcurrentdir = 0;
private static int help = 0;
private static int checkout = 0;
private static int cpp_only = 0;
private static int no_cpp = 0;
private static String outfile_name = null;
private static String outfile_name_h = null;
private static int tm_debug = 0;
private static int dump_symtabs = 0;
private static int dump_symbols = 0;
private static int dump_csymbols = 0;
private static int dump_lang_symbols = 0;
private static int dump_tags = 0;
private static int dump_module = 0;
private static int dump_top = 0;
private static int dump_typedef = 0;
private static int dump_classes = 0;
private static int werror = 0;
private static int depend = 0;
private static int depend_only = 0;
private static int depend_phony = 0;
private static int memory_debug = 0;
private static int allkw = 0;
private static DOH cpps = null;
private static String dependencies_file = null;
private static String dependencies_target = null;
private static int external_runtime = 0;
private static String external_runtime_name = null;
private static List libfiles = null;
private static List all_output_files = null;
private static string stdcpp_define = null;
private static string stdc_define = null;

/* -----------------------------------------------------------------------------
 * check_extension()
 *
 * Checks the extension of a file to see if we should emit extern declarations.
 * ----------------------------------------------------------------------------- */

private static bool check_extension(String filename) {
  bool wanted = false;
  string name = Char(filename);
  if (name == null)
    return false;
  String extension = Swig_file_extension(name);
  string c = Char(extension);
  if ((c == ".c") || (c == ".C") || (c == ".cc") || (c == ".cxx") || (c == ".c++") || (c == ".cpp")) {
    wanted = true;
  }
  Delete(extension);
  return wanted;
}

/* -----------------------------------------------------------------------------
 * decode_numbers_list()
 *
 * Decode comma separated list into a binary number of the inputs or'd together
 * eg list="1,4" will return (2^0 || 2^3) = 0x1001
 * ----------------------------------------------------------------------------- */

private static uint decode_numbers_list(String numlist) {
  uint decoded_number = 0;
  if (numlist != null) {
    List numbers = Split(numlist, ',', int.MaxValue);
    if (numbers != null && Len(numbers) > 0) {
      for (Iterator it = First(numbers); it.item != null; it = Next(it)) {
        String numstring = it.item;
        // TODO: check that it is a number
        int number = atoi(Char(numstring));
        if (number > 0 && number <= 16) {
          decoded_number |= (uint)(1 << (number - 1));
        }
      }
    }
  }
  return decoded_number;
}

/* -----------------------------------------------------------------------------
 * Sets the output directory for language specific (proxy) files from the
 * C wrapper file if not set and corrects the directory name and adds a trailing
 * file separator if necessary.
 * ----------------------------------------------------------------------------- */

private static void configure_outdir(String c_wrapper_outfile) {

  // Use the C wrapper file's directory if the output directory has not been set by user
  if (outdir == null || Len(outdir) == 0)
    outdir = Swig_file_dirname(c_wrapper_outfile);

  Swig_filename_correct(outdir);

  // Add trailing file delimiter if not present in output directory name
  if (Len(outdir) > 0) {
    string outd = Char(outdir);
    if (!outd.EndsWith(SWIG_FILE_DELIMITER, StringComparison.Ordinal))
      Printv(outdir, SWIG_FILE_DELIMITER, NIL);
  }
}

/* This function sets the name of the configuration file */
public static void SWIG_config_file(Doh filename) {
  lang_config = NewString(filename);
}

/* Sets the target language subdirectory name */
public static void SWIG_library_directory(string subdirectory) {
  LangSubDir = NewString(subdirectory);
}

// Returns the directory for generating language specific files (non C/C++ files)
public static String SWIG_output_directory() {
  System.Diagnostics.Trace.Assert(outdir != null);
  return outdir;
}

public static void SWIG_config_cppext(string ext) {
  cpp_extension = ext;
}

public static List SWIG_output_files() {
  System.Diagnostics.Trace.Assert(all_output_files != null);
  return all_output_files;
}

private static void SWIG_setfeature(string cfeature, string cvalue) {
  Hash features_hash = Swig_cparse_features();
  String name = NewString("");
  String fname = NewString(cfeature);
  String fvalue = NewString(cvalue);
  Swig_feature_set(features_hash, name, null, fname, fvalue, null);
  Delete(name);
  Delete(fname);
  Delete(fvalue);
}

private static void SWIG_setfeatures(string c) {
  char[] feature = new char[64];
  int fb = 0;
  int fe = 63;
  string s = c + '\0';  // the NUL keeps the C loop tests in range
  int p = 0;
  Hash features_hash = Swig_cparse_features();
  String name = NewString("");
  /* Printf(stderr,"all features %s\n", c); */
  while (s[p] != '\0') {
    int f = fb;
    String fname = NewString("feature:");
    String fvalue = NewString("");
    while ((f != fe) && s[p] != '=' && s[p] != ',' && s[p] != '\0') {
      feature[f++] = s[p++];
    }
    feature[f] = '\0';
    Printf(fname, "%s", new string(feature, 0, f));
    if (s[p] != '\0' && s[p++] == '=') {
      char[] value = new char[64];
      int v = 0;
      int ve = 63;
      while ((v != ve) && s[p] != ',' && s[p] != '\0' && !isspace(s[p])) {
        value[v++] = s[p++];
      }
      value[v] = '\0';
      Printf(fvalue, "%s", new string(value, 0, v));
    } else {
      Printf(fvalue, "1");
    }
    /* Printf(stderr,"%s %s\n", fname, fvalue);  */
    Swig_feature_set(features_hash, name, null, fname, fvalue, null);
    Delete(fname);
    Delete(fvalue);
  }
  Delete(name);
}

/* This function handles the -external-runtime command option */
private static void SWIG_dump_runtime() {
  String outfile;
  File runtime;
  String s;

  outfile = external_runtime_name;
  if (outfile == null) {
    outfile = lang.defaultExternalRuntimeFilename();
    if (outfile == null) {
      Printf(stderr, "*** Please provide a filename for the external runtime\n");
      Exit(EXIT_FAILURE);
    }
  }

  runtime = NewFile(outfile, "w", SWIG_output_files());
  if (runtime == null) {
    FileErrorDisplay(outfile);
    Exit(EXIT_FAILURE);
  }

  Swig_banner(runtime);
  Printf(runtime, "\n");

  /* include guard begin */
  Printf(runtime, "#ifndef SWIG_RUNTIME_HEADER_\n");
  Printf(runtime, "#define SWIG_RUNTIME_HEADER_\n");
  Printf(runtime, "\n");

  s = Swig_include_sys("swigcompat.swg");
  if (s == null) {
    Printf(stderr, "*** Unable to open 'swigcompat.swg'\n");
    Delete(runtime);
    Exit(EXIT_FAILURE);
  }
  Printf(runtime, "%s", s);
  Delete(s);

  s = Swig_include_sys("swiglabels.swg");
  if (s == null) {
    Printf(stderr, "*** Unable to open 'swiglabels.swg'\n");
    Delete(runtime);
    Exit(EXIT_FAILURE);
  }
  Printf(runtime, "%s", s);
  Delete(s);

  s = Swig_include_sys("swigerrors.swg");
  if (s == null) {
    Printf(stderr, "*** Unable to open 'swigerrors.swg'\n");
    Delete(runtime);
    Exit(EXIT_FAILURE);
  }
  Printf(runtime, "%s", s);
  Delete(s);

  s = Swig_include_sys("swigrun.swg");
  if (s == null) {
    Printf(stderr, "*** Unable to open 'swigrun.swg'\n");
    Delete(runtime);
    Exit(EXIT_FAILURE);
  }
  Printf(runtime, "%s", s);
  Delete(s);

  s = lang.runtimeCode();
  Printf(runtime, "%s", s);
  Delete(s);

  s = Swig_include_sys("runtime.swg");
  if (s == null) {
    Printf(stderr, "*** Unable to open 'runtime.swg'\n");
    Delete(runtime);
    Exit(EXIT_FAILURE);
  }
  Printf(runtime, "%s", s);

  /* include guard end */
  Printf(runtime, "\n");
  Printf(runtime, "#endif /* SWIG_RUNTIME_HEADER_ */\n");

  Delete(s);

  Delete(runtime);
  Exit(EXIT_SUCCESS);
}

private static void getoptions(int argc, string[] argv) {
  int i;
  // Get options
  for (i = 1; i < argc; i++) {
    if (argv[i] != null && !Swig_check_marked(i)) {
      if (argv[i].StartsWith("-I-", StringComparison.Ordinal)) {
        // Don't push/pop directories
        Swig_set_push_dir(0);
        Swig_mark_arg(i);
      } else if (argv[i].StartsWith("-I", StringComparison.Ordinal)) {
        // Add a new directory search path
        Swig_add_directory(argv[i].Substring(2));
        Swig_mark_arg(i);
      } else if (argv[i].StartsWith("-D", StringComparison.Ordinal)) {
        String d = NewString(argv[i].Substring(2));
        if (Replace(d, "=", " ", DOH_REPLACE_FIRST) == 0) {
          // Match C preprocessor behaviour whereby -DFOO sets FOO=1.
          Append(d, " 1");
        }
        // Create a symbol
        Preprocessor_define(d, 0);
        Delete(d);
        Swig_mark_arg(i);
      } else if (argv[i].StartsWith("-U", StringComparison.Ordinal)) {
        Preprocessor_undef(argv[i].Substring(2));
        Swig_mark_arg(i);
      } else if (argv[i] == "-E") {
        cpp_only = 1;
        Swig_mark_arg(i);
      } else if (argv[i] == "-nopreprocess") {
        no_cpp = 1;
        Swig_mark_arg(i);
      } else if ((argv[i] == "-verbose") || (argv[i] == "-v")) {
        Verbose = 1;
        Swig_mark_arg(i);
      } else if (argv[i] == "-c++") {
        CPlusPlus = 1;
        Swig_cparse_cplusplus(1);
        Swig_mark_arg(i);
      } else if (argv[i] == "-c++out") {
        // Undocumented
        Swig_cparse_cplusplusout(1);
        Swig_mark_arg(i);
      } else if (argv[i].StartsWith("-std=c", StringComparison.Ordinal)) {
        string std = argv[i].Substring(6);
        if (std.StartsWith("++", StringComparison.Ordinal)) {
          std = std.Substring(2);
          if (std == "98" || std == "03") {
            stdcpp_define = "__cplusplus 199711L";
          } else if (std == "11") {
            stdcpp_define = "__cplusplus 201103L";
          } else if (std == "14") {
            stdcpp_define = "__cplusplus 201402L";
          } else if (std == "17") {
            stdcpp_define = "__cplusplus 201703L";
          } else if (std == "20") {
            stdcpp_define = "__cplusplus 202002L";
          } else if (std == "23") {
            stdcpp_define = "__cplusplus 202302L";
          } else {
            Printf(stderr, "Unrecognised C++ standard version in option '%s'\n", argv[i]);
            Exit(EXIT_FAILURE);
          }
        } else {
          if (std == "89" || std == "90") {
            stdc_define = null;
          } else if (std == "95") {
            stdc_define = "__STDC_VERSION__ 199409L";
          } else if (std == "99") {
            stdc_define = "__STDC_VERSION__ 199901L";
          } else if (std == "11") {
            stdc_define = "__STDC_VERSION__ 201112L";
          } else if (std == "17" || std == "18") {
            // Both GCC and clang accept -std=c18 as well as -std=c17.
            stdc_define = "__STDC_VERSION__ 201710L";
          } else if (std == "23") {
            stdc_define = "__STDC_VERSION__ 202311L";
          } else {
            Printf(stderr, "Unrecognised C standard version in option '%s'\n", argv[i]);
            Exit(EXIT_FAILURE);
          }
        }
        Swig_mark_arg(i);
      } else if (argv[i] == "-fcompact") {
        Wrapper_compact_print_mode_set(1);
        Swig_mark_arg(i);
      } else if (argv[i] == "-fvirtual") {
        Wrapper_virtual_elimination_mode_set(1);
        Swig_mark_arg(i);
      } else if (argv[i] == "-fastdispatch") {
        Wrapper_fast_dispatch_mode_set(1);
        Swig_mark_arg(i);
      } else if (argv[i] == "-nofastdispatch") {
        Wrapper_fast_dispatch_mode_set(0);
        Swig_mark_arg(i);
      } else if (argv[i] == "-naturalvar") {
        Wrapper_naturalvar_mode_set(1);
        Swig_mark_arg(i);
      } else if (argv[i] == "-directors") {
        SWIG_setfeature("feature:director", "1");
        Wrapper_director_mode_set(1);
        Swig_mark_arg(i);
      } else if (argv[i] == "-dirprot") {
        Wrapper_director_protected_mode_set(1);
        Swig_mark_arg(i);
      } else if (argv[i] == "-nodirprot") {
        Wrapper_director_protected_mode_set(0);
        Swig_mark_arg(i);
      } else if (argv[i] == "-pcreversion") {
        String version = Swig_pcre_version();
        Printf(stdout, "%s\n", version);
        Delete(version);
        Swig_mark_arg(i);
        Exit(EXIT_SUCCESS);
      } else if (argv[i] == "-small") {
        Wrapper_compact_print_mode_set(1);
        Wrapper_virtual_elimination_mode_set(1);
        Swig_mark_arg(i);
      } else if (argv[i] == "-external-runtime") {
        external_runtime = 1;
        Swig_mark_arg(i);
        if (i + 1 < argc && argv[i + 1] != null) {
          external_runtime_name = NewString(argv[i + 1]);
          Swig_mark_arg(i + 1);
          i++;
        }
      } else if (argv[i] == "-nodefaultctor") {
        SWIG_setfeature("feature:nodefaultctor", "1");
        Swig_mark_arg(i);
      } else if (argv[i] == "-nodefaultdtor") {
        SWIG_setfeature("feature:nodefaultdtor", "1");
        Swig_mark_arg(i);
      } else if (argv[i] == "-copyctor") {
        SWIG_setfeature("feature:copyctor", "1");
        Swig_mark_arg(i);
      } else if (argv[i] == "-noexcept") {
        NoExcept = 1;
        Swig_mark_arg(i);
      } else if (argv[i] == "-addextern") {
        AddExtern = 1;
        Swig_mark_arg(i);
      } else if (argv[i] == "-debug-template") {
        Swig_cparse_debug_templates(1);
        Swig_mark_arg(i);
      } else if (argv[i] == "-templatereduce") {
        SWIG_cparse_template_reduce(1);
        Swig_mark_arg(i);
      } else if (argv[i] == "-notemplatereduce") {
        SWIG_cparse_template_reduce(0);
        Swig_mark_arg(i);
      } else if (argv[i] == "-macroerrors") {
        Swig_cparse_follow_locators(1);
        Swig_mark_arg(i);
      } else if (argv[i] == "-swiglib") {
        Printf(stdout, "%s\n", SwigLib);
        if (SwigLibWinUnix != null)
          Printf(stdout, "%s\n", SwigLibWinUnix);
        Exit(EXIT_SUCCESS);
      } else if (argv[i] == "-o") {
        Swig_mark_arg(i);
        if (i + 1 < argc && argv[i + 1] != null) {
          outfile_name = NewString(argv[i + 1]);
          Swig_filename_correct(outfile_name);
          if (outfile_name_h == null || dependencies_file == null) {
            string on = Char(outfile_name);
            int ext = on.LastIndexOf('.');
            String basename = ext >= 0 ? NewStringWithSize(on, ext) : NewString(outfile_name);
            if (dependencies_file == null) {
              dependencies_file = NewStringf("%s.%s", basename, depends_extension);
            }
            if (outfile_name_h == null) {
              Printf(basename, ".%s", hpp_extension);
              outfile_name_h = NewString(basename);
            }
            Delete(basename);
          }
          Swig_mark_arg(i + 1);
          i++;
        } else {
          Swig_arg_error();
        }
      } else if (argv[i] == "-oh") {
        Swig_mark_arg(i);
        if (i + 1 < argc && argv[i + 1] != null) {
          outfile_name_h = NewString(argv[i + 1]);
          Swig_filename_correct(outfile_name_h);
          Swig_mark_arg(i + 1);
          i++;
        } else {
          Swig_arg_error();
        }
      } else if (argv[i] == "-fakeversion") {
        Swig_mark_arg(i);
        if (i + 1 < argc && argv[i + 1] != null) {
          Swig_set_fakeversion(argv[i + 1]);
          Swig_mark_arg(i + 1);
          i++;
        } else {
          Swig_arg_error();
        }
      } else if (argv[i] == "-version" || argv[1] == "--version") {
        Printf(stdout, "\nSWIG Version %s\n", Swig_package_version());
        Printf(stdout, "\nCompiled with %s [%s]\n", SWIG_CXX, SWIG_PLATFORM);
        Printf(stdout, "\nConfigured options: %cpcre\n", '+');
        Printf(stdout, "\nPlease see %s for reporting bugs and further information\n", PACKAGE_BUGREPORT);
        Exit(EXIT_SUCCESS);
      } else if (argv[i] == "-copyright") {
        Printf(stdout, "\nSWIG Version %s\n", Swig_package_version());
        Printf(stdout, "Copyright (c) 1995-1998\n");
        Printf(stdout, "University of Utah and the Regents of the University of California\n");
        Printf(stdout, "Copyright (c) 1998-2005\n");
        Printf(stdout, "University of Chicago\n");
        Printf(stdout, "Copyright (c) 2005-2006\n");
        Printf(stdout, "Arizona Board of Regents (University of Arizona)\n");
        Exit(EXIT_SUCCESS);
      } else if (argv[i].StartsWith("-l", StringComparison.Ordinal)) {
        // Add a new directory search path
        Append(libfiles, argv[i].Substring(2));
        Swig_mark_arg(i);
      } else if (argv[i] == "-co") {
        checkout = 1;
        Swig_mark_arg(i);
      } else if (argv[i] == "-features") {
        Swig_mark_arg(i);
        if (i + 1 < argc && argv[i + 1] != null) {
          SWIG_setfeatures(argv[i + 1]);
          Swig_mark_arg(i + 1);
        } else {
          Swig_arg_error();
        }
      } else if (argv[i] == "-freeze") {
        freeze = 1;
        Swig_mark_arg(i);
      } else if (argv[i] == "-includeall") {
        Preprocessor_include_all(1);
        Swig_mark_arg(i);
      } else if (argv[i] == "-importall") {
        Preprocessor_import_all(1);
        Swig_mark_arg(i);
      } else if (argv[i] == "-ignoremissing") {
        Preprocessor_ignore_missing(1);
        Swig_mark_arg(i);
      } else if (argv[i] == "-cpperraswarn") {
        Preprocessor_error_as_warning(1);
        Swig_mark_arg(i);
      } else if (argv[i] == "-nocpperraswarn") {
        Preprocessor_error_as_warning(0);
        Swig_mark_arg(i);
      } else if (argv[i] == "-cppext") {
        Swig_mark_arg(i);
        if (i + 1 < argc && argv[i + 1] != null) {
          SWIG_config_cppext(argv[i + 1]);
          Swig_mark_arg(i + 1);
          i++;
        } else {
          Swig_arg_error();
        }
      } else if (argv[i] == "-debug-typemap") {
        tm_debug = 1;
        Swig_mark_arg(i);
      } else if (argv[i] == "-debug-tmsearch") {
        Swig_typemap_search_debug_set();
        Swig_mark_arg(i);
      } else if (argv[i] == "-debug-tmused") {
        Swig_typemap_used_debug_set();
        Swig_mark_arg(i);
      } else if (argv[i] == "-jobs") {
        Swig_mark_arg(i);
        if (i + 1 < argc && argv[i + 1] != null) {
          // More processes give no more speed, because each process runs the full front end.
          if (argv[i + 1] == "auto")
            jobs = Math.Min(Environment.ProcessorCount, 8);
          else if (!int.TryParse(argv[i + 1], out jobs) || jobs < 1)
            Swig_arg_error();
          Swig_mark_arg(i + 1);
          i++;
        } else {
          Swig_arg_error();
        }
      } else if (argv[i] == "-module") {
        Swig_mark_arg(i);
        if (i + 1 < argc && argv[i + 1] != null) {
          ModuleName = NewString(argv[i + 1]);
          Swig_mark_arg(i + 1);
        } else {
          Swig_arg_error();
        }
      } else if (argv[i] == "-M") {
        depend = 1;
        depend_only = 1;
        Swig_mark_arg(i);
      } else if (argv[i] == "-MM") {
        depend = 2;
        depend_only = 1;
        Swig_mark_arg(i);
      } else if (argv[i] == "-MF") {
        Swig_mark_arg(i);
        if (i + 1 < argc && argv[i + 1] != null) {
          dependencies_file = NewString(argv[i + 1]);
          Swig_mark_arg(i + 1);
        } else {
          Swig_arg_error();
        }
      } else if (argv[i] == "-MD") {
        depend = 1;
        Swig_mark_arg(i);
      } else if (argv[i] == "-MMD") {
        depend = 2;
        Swig_mark_arg(i);
      } else if (argv[i] == "-MP") {
        depend_phony = 1;
        Swig_mark_arg(i);
      } else if (argv[i] == "-MT") {
        Swig_mark_arg(i);
        if (i + 1 < argc && argv[i + 1] != null) {
          if (dependencies_target == null)
            dependencies_target = NewString(argv[i + 1]);
          else
            Printf(dependencies_target, " %s", argv[i + 1]);
          Swig_mark_arg(i + 1);
        } else {
          Swig_arg_error();
        }
      } else if (argv[i] == "-outdir") {
        Swig_mark_arg(i);
        if (i + 1 < argc && argv[i + 1] != null) {
          outdir = NewString(argv[i + 1]);
          Swig_mark_arg(i + 1);
        } else {
          Swig_arg_error();
        }
      } else if (argv[i] == "-outcurrentdir") {
        Swig_mark_arg(i);
        outcurrentdir = 1;
      } else if (argv[i] == "-Wall") {
        Swig_mark_arg(i);
        Swig_warnall();
      } else if (argv[i] == "-Wallkw") {
        allkw = 1;
        Swig_mark_arg(i);
      } else if (argv[i] == "-Werror") {
        werror = 1;
        Swig_mark_arg(i);
      } else if (argv[i] == "-Wextra") {
        Swig_mark_arg(i);
        Swig_warnfilter(EXTRA_WARNINGS, 0);
      } else if (argv[i].StartsWith("-w", StringComparison.Ordinal)) {
        Swig_mark_arg(i);
        Swig_warnfilter(argv[i].Substring(2), 1);
      } else if (argv[i] == "-debug-quiet") {
        Swig_print_quiet(1);
        Swig_mark_arg(i);
      } else if (argv[i] == "-debug-symtabs") {
        dump_symtabs = 1;
        Swig_mark_arg(i);
      } else if (argv[i] == "-debug-symbols") {
        dump_symbols = 1;
        Swig_mark_arg(i);
      } else if (argv[i] == "-debug-csymbols") {
        dump_csymbols = 1;
        Swig_mark_arg(i);
      } else if (argv[i] == "-debug-lsymbols") {
        dump_lang_symbols = 1;
        Swig_mark_arg(i);
      } else if (argv[i] == "-debug-tags") {
        dump_tags = 1;
        Swig_mark_arg(i);
      } else if (argv[i] == "-debug-top") {
        Swig_mark_arg(i);
        if (i + 1 < argc && argv[i + 1] != null) {
          String dump_list = NewString(argv[i + 1]);
          dump_top = (int)decode_numbers_list(dump_list);
          if (dump_top < STAGE1 || dump_top >= STAGEOVERFLOW)
            Swig_arg_error();
          else
            Swig_mark_arg(i + 1);
          Delete(dump_list);
        } else {
          Swig_arg_error();
        }
      } else if (argv[i] == "-debug-module") {
        Swig_mark_arg(i);
        if (i + 1 < argc && argv[i + 1] != null) {
          String dump_list = NewString(argv[i + 1]);
          dump_module = (int)decode_numbers_list(dump_list);
          if (dump_module < STAGE1 || dump_module >= STAGEOVERFLOW)
            Swig_arg_error();
          else
            Swig_mark_arg(i + 1);
          Delete(dump_list);
        } else {
          Swig_arg_error();
        }
      } else if (argv[i] == "-xmlout") {
        Swig_mark_arg(i);
        if (i + 1 < argc && argv[i + 1] != null) {
          xmlout = NewString(argv[i + 1]);
          Swig_mark_arg(i + 1);
        } else {
          Swig_arg_error();
        }
      } else if (argv[i] == "-nocontract") {
        Swig_mark_arg(i);
        Swig_contract_mode_set(0);
      } else if (argv[i] == "-debug-typedef") {
        dump_typedef = 1;
        Swig_mark_arg(i);
      } else if (argv[i] == "-debug-classes") {
        dump_classes = 1;
        Swig_mark_arg(i);
      } else if (argv[i] == "-debug-memory") {
        memory_debug = 1;
        Swig_mark_arg(i);
      } else if (argv[i] == "-Fstandard") {
        Swig_error_msg_format(ErrorMessageFormat.EMF_STANDARD);
        Swig_mark_arg(i);
      } else if (argv[i] == "-Fmicrosoft") {
        Swig_error_msg_format(ErrorMessageFormat.EMF_MICROSOFT);
        Swig_mark_arg(i);
      } else if (argv[i] == "-O") {
        Wrapper_virtual_elimination_mode_set(1);
        Wrapper_fast_dispatch_mode_set(1);
        Swig_mark_arg(i);
      } else if (argv[i] == "-help") {
        Printf(stdout, "%s", usage1);
        Printf(stdout, "%s", usage2);
        Printf(stdout, "%s", usage3);
        Printf(stdout, "%s", usage4);
        Swig_mark_arg(i);
        help = 1;
      }
    }
  }
}

// C forward declaration of SWIG_exit_handler: C# needs no prototype.

public static int SWIG_main(int argc, string[] argv, TargetLanguageModule tlm) {
  string c;

  /* Set function for Exit() to call. */
  SetExitHandler(SWIG_exit_handler);

  /* Initialize the SWIG core */
  Swig_init();

  // Default warning suppression
  Swig_warnfilter(EXTRA_WARNINGS, 1);

  // Initialize the preprocessor
  Preprocessor_init();

  // Set lang to a dummy value if no target language was specified so we
  // can process options enough to handle -version, etc.
  lang = tlm != null ? tlm.fac() : new Language();

  Swig_contract_mode_set(1);

  /* Turn off directors mode */
  Wrapper_director_mode_set(0);
  Wrapper_director_protected_mode_set(1);

  // Inform the parser if the nested classes should be ignored unless explicitly told otherwise via feature:flatnested
  ignore_nested_classes = lang.nestedClassesSupport() == Language.NestedClassSupport.NCS_Unknown ? 1 : 0;

  kwargs_supported = lang.kwargsSupport() ? 1 : 0;

  // Create Library search directories

  // Check for SWIG_LIB environment variable
  c = getenv("SWIG_LIB");
  if (c == null || c.Length == 0) {
    SwigLib = NewString(SWIG_LIB);
  } else {
    SwigLib = NewString(c);
  }

  libfiles = NewList();
  all_output_files = NewList();

  getoptions(argc, argv);

  // Parse language dependent options
  lang.main(argc, argv);

  if (help != 0) {
    Printf(stdout, "\nNote: 'swig -<lang> -help' displays options for a specific target language.\n\n");
    Exit(EXIT_SUCCESS);  // Exit if we're in help mode
  }

  // Check all of the options to make sure we're cool.
  // Don't check for an input file if -external-runtime is passed
  Swig_check_options(external_runtime != 0 ? 0 : 1);

  if (CPlusPlus != 0 && cparse_cplusplusout != 0) {
    Printf(stderr, "The -c++out option is for C input but C++ input has been requested via -c++\n");
    Exit(EXIT_FAILURE);
  }

  if (tlm != null && help == 0)
    Shard.Start(jobs, argv);

  // Set up some default symbols (available in both SWIG interface files
  // and C files).  Define all predefined symbols after option parsing so
  // that attempts to use `-U` to undefine them are consistently handled.

  Preprocessor_define("SWIG 1", 0);
  Preprocessor_define("__STDC__ 1", 0);

  if (CPlusPlus != 0) {
    // Default to C++98.
    if (stdcpp_define == null)
      stdcpp_define = "__cplusplus 199711L";
    Preprocessor_define(stdcpp_define, 0);
  } else {
    if (stdcpp_define != null) {
      Printf(stderr, "Option -std=c++XX was used without -c++\n");
      Exit(EXIT_FAILURE);
    }
  }

  if (CPlusPlus == 0) {
    // Default to C90 which didn't define __STDC_VERSION__.
    if (stdc_define != null) {
      Preprocessor_define(stdc_define, 0);
    }
  } else {
    if (stdc_define != null) {
      Printf(stderr, "Option -std=cXX was used with -c++\n");
      Exit(EXIT_FAILURE);
    }
  }

  String vers = Swig_package_version_hex();
  Preprocessor_define(vers, 0);
  Delete(vers);

  // Add language dependent directory to the search path
  {
    String rl = NewString("");
    Printf(rl, ".%sswig_lib%s%s", SWIG_FILE_DELIMITER, SWIG_FILE_DELIMITER, LangSubDir);
    Swig_add_directory(rl);
    if (SwigLibWinUnix != null) {
      rl = NewString("");
      Printf(rl, "%s%s%s", SwigLibWinUnix, SWIG_FILE_DELIMITER, LangSubDir);
      Swig_add_directory(rl);
    }
    rl = NewString("");
    Printf(rl, "%s%s%s", SwigLib, SWIG_FILE_DELIMITER, LangSubDir);
    Swig_add_directory(rl);
  }

  Swig_add_directory("." + SWIG_FILE_DELIMITER + "swig_lib");
  if (SwigLibWinUnix != null)
    Swig_add_directory(SwigLibWinUnix);
  Swig_add_directory(SwigLib);

  if (Verbose != 0) {
    Printf(stdout, "Language subdirectory: %s\n", LangSubDir);
    Printf(stdout, "Search paths:\n");
    List sp = Swig_search_path();
    Iterator s;
    for (s = First(sp); s.item != null; s = Next(s)) {
      Printf(stdout, "   %s\n", s.item);
    }
  }
  // handle the -external-runtime argument
  if (external_runtime != 0)
    SWIG_dump_runtime();

  // If we made it this far, looks good. go for it....

  input_file = NewString(argv[argc - 1]);
  Swig_filename_correct(input_file);

  // If the user has requested to check out a file, handle that
  if (checkout != 0) {
    DOH s;
    String outfile = input_file;
    if (outfile_name != null)
      outfile = outfile_name;

    if (Verbose != 0)
      Printf(stdout, "Handling checkout...\n");

    s = Swig_include(input_file);
    if (s == null) {
      Printf(stderr, "Unable to locate '%s' in the SWIG library.\n", input_file);
    } else {
      File f = Swig_open(outfile);
      if (f != null) {
        Delete(f);
        Printf(stderr, "File '%s' already exists. Checkout aborted.\n", outfile);
      } else {
        File f_outfile = NewFile(outfile, "w", SWIG_output_files());
        if (f_outfile == null) {
          FileErrorDisplay(outfile);
          Exit(EXIT_FAILURE);
        } else {
          if (Verbose != 0)
            Printf(stdout, "'%s' checked out from the SWIG library.\n", outfile);
          Printv(f_outfile, s, NIL);
          Delete(f_outfile);
        }
      }
    }
  } else {
    // Run the preprocessor
    if (Verbose != 0)
      Printf(stdout, "Preprocessing...\n");

    {
      int i;
      String fs = NewString("");
      File df = Swig_open(input_file);
      if (df == null) {
        string cfile = Char(input_file);
        if (cfile != null && cfile.StartsWith("-", StringComparison.Ordinal)) {
          Printf(stderr, "Unable to find option or file '%s', ", input_file);
          Printf(stderr, "Use 'swig -help' for more information.\n");
        } else {
          Printf(stderr, "Unable to find file '%s'.\n", input_file);
        }
        Exit(EXIT_FAILURE);
      }

      if (tlm == null) {
        Printf(stderr, "No target language specified.\n");
        Printf(stderr, "Use 'swig -help' for more information.\n");
        Exit(EXIT_FAILURE);
      }

      if (no_cpp == 0) {
        Delete(df);
        Printf(fs, "%%include <swig.swg>\n");
        if (allkw != 0) {
          Printf(fs, "%%include <allkw.swg>\n");
        }
        if (lang_config != null) {
          Printf(fs, "\n%%include <%s>\n", lang_config);
        }
        Printf(fs, "%%include(maininput=\"%s\") \"%s\"\n", Swig_filename_escape(input_file), Swig_filename_escape(Swig_last_file()));
        for (i = 0; i < Len(libfiles); i++) {
          Printf(fs, "\n%%include \"%s\"\n", Swig_filename_escape(Getitem(libfiles, i)));
        }
        Seek(fs, 0, SEEK_SET);
        cpps = ForEachClass.Expand(Preprocessor_parse(fs));
        Delete(fs);
      } else {
        cpps = Swig_read_file(df);
        Delete(df);
      }
      Shard.Input(argv, cpps);
      if (Swig_error_count() != 0) {
        Exit(EXIT_FAILURE);
      }
      if (cpp_only != 0) {
        Printf(stdout, "%s", cpps);
        Exit(EXIT_SUCCESS);
      }
      if (depend != 0) {
        if (no_cpp == 0) {
          String outfile;
          File f_dependencies_file = null;

          String inputfile_filename = outcurrentdir != 0 ? Swig_file_filename(input_file) : Copy(input_file);
          String basename = Swig_file_basename(inputfile_filename);
          if (outfile_name == null) {
            if (CPlusPlus != 0 || lang.cplus_runtime_mode()) {
              outfile = NewStringf("%s_wrap.%s", basename, cpp_extension);
            } else {
              outfile = NewStringf("%s_wrap.c", basename);
            }
          } else {
            outfile = NewString(outfile_name);
          }
          if (dependencies_file != null && Len(dependencies_file) != 0) {
            f_dependencies_file = NewFile(dependencies_file, "w", SWIG_output_files());
            if (f_dependencies_file == null) {
              FileErrorDisplay(dependencies_file);
              Exit(EXIT_FAILURE);
            }
          } else if (depend_only == 0) {
            String filename = NewStringf("%s_wrap.%s", basename, depends_extension);
            f_dependencies_file = NewFile(filename, "w", SWIG_output_files());
            if (f_dependencies_file == null) {
              FileErrorDisplay(filename);
              Exit(EXIT_FAILURE);
            }
          } else
            f_dependencies_file = stdout;
          if (dependencies_target != null) {
            Printf(f_dependencies_file, "%s: ", Swig_filename_escape_space(dependencies_target));
          } else {
            Printf(f_dependencies_file, "%s: ", Swig_filename_escape_space(outfile));
          }
          List files = Preprocessor_depend();
          List phony_targets = NewList();
          for (i = 0; i < Len(files); i++) {
            int use_file = 1;
            if (depend == 2) {
              if ((Strncmp(Getitem(files, i), SwigLib, Len(SwigLib)) == 0) ||
                  (SwigLibWinUnix != null && Strncmp(Getitem(files, i), SwigLibWinUnix, Len(SwigLibWinUnix)) == 0))
                use_file = 0;
            }
            if (use_file != 0) {
              Printf(f_dependencies_file, "\\\n  %s ", Swig_filename_escape_space(Getitem(files, i)));
              if (depend_phony != 0)
                Append(phony_targets, Getitem(files, i));
            }
          }
          Printf(f_dependencies_file, "\n");
          if (depend_phony != 0) {
            for (i = 0; i < Len(phony_targets); i++) {
              Printf(f_dependencies_file, "\n%s:\n", Swig_filename_escape_space(Getitem(phony_targets, i)));
            }
          }

          if (f_dependencies_file != stdout)
            Delete(f_dependencies_file);
          if (depend_only != 0)
            Exit(EXIT_SUCCESS);
          Delete(inputfile_filename);
          Delete(basename);
          Delete(phony_targets);
        } else {
          Printf(stderr, "Cannot generate dependencies with -nopreprocess\n");
          // Actually we could but it would be inefficient when just generating dependencies, as it would be done after Swig_cparse
          Exit(EXIT_FAILURE);
        }
      }
      Seek(cpps, 0, SEEK_SET);
    }

    /* Register a null file with the file handler */
    Swig_register_filebyname("null", NewString(""));

    // Pass control over to the specific language interpreter
    if (Verbose != 0) {
      Printf(stdout, "Starting language-specific parse...\n");
      fflush(stdout);
    }

    Node top = Swig_cparse(cpps);

    if ((dump_top & STAGE1) != 0) {
      Printf(stdout, "debug-top stage 1\n");
      Swig_print_tree(top);
    }
    if ((dump_module & STAGE1) != 0) {
      Printf(stdout, "debug-module stage 1\n");
      Swig_print_tree(Getattr(top, "module"));
    }
    if (CPlusPlus == 0) {
      if (Verbose != 0)
        Printf(stdout, "Processing unnamed structs...\n");
      Swig_nested_name_unnamed_c_structs(top);
    }
    Swig_extend_unused_check();

    if (Verbose != 0) {
      Printf(stdout, "Processing types...\n");
    }
    Swig_process_types(top);

    if ((dump_top & STAGE2) != 0) {
      Printf(stdout, "debug-top stage 2\n");
      Swig_print_tree(top);
    }
    if ((dump_module & STAGE2) != 0) {
      Printf(stdout, "debug-module stage 2\n");
      Swig_print_tree(Getattr(top, "module"));
    }

    if (Verbose != 0) {
      Printf(stdout, "C++ analysis...\n");
    }
    Swig_default_allocators(top);

    if (CPlusPlus != 0) {
      if (Verbose != 0)
        Printf(stdout, "Processing nested classes...\n");
      Swig_nested_process_classes(top);
    }

    if ((dump_top & STAGE3) != 0) {
      Printf(stdout, "debug-top stage 3\n");
      Swig_print_tree(top);
    }
    if (top != null && (dump_module & STAGE3) != 0) {
      Printf(stdout, "debug-module stage 3\n");
      Swig_print_tree(Getattr(top, "module"));
    }

    if (Verbose != 0) {
      Printf(stdout, "Generating wrappers...\n");
    }

    if (top != null && dump_classes != 0) {
      Hash classes = Getattr(top, "classes");
      if (classes != null) {
        Printf(stdout, "Classes\n");
        Printf(stdout, "------------\n");
        Iterator ki;
        for (ki = First(classes); ki.key != null; ki = Next(ki)) {
          Printf(stdout, "%s\n", ki.key);
        }
      }
    }

    if (dump_typedef != 0) {
      SwigType_print_scope();
    }

    if (dump_symtabs != 0) {
      Swig_symbol_print_tables(Swig_symbol_global_scope());
      Swig_symbol_print_tables_summary();
    }

    if (dump_symbols != 0) {
      Swig_symbol_print_symbols();
    }

    if (dump_csymbols != 0) {
      Swig_symbol_print_csymbols();
    }

    if (dump_tags != 0) {
      Swig_print_tags(top, null);
    }
    if (top != null) {
      if (Getattr(top, "name") == null) {
        Printf(stderr, "No module name specified using %%module or -module.\n");
        Exit(EXIT_FAILURE);
      } else {
        /* Set some filename information on the object */
        String infile = scanner_get_main_input_file();
        if (infile == null) {
          Printf(stderr, "Missing input file in preprocessed output.\n");
          Exit(EXIT_FAILURE);
        }
        Setattr(top, "infile", infile);  // Note: if nopreprocess then infile is the original input file, otherwise input_file
        Setattr(top, "inputfile", input_file);

        String infile_filename = outcurrentdir != 0 ? Swig_file_filename(infile) : Copy(infile);
        String basename = Swig_file_basename(infile_filename);
        if (outfile_name == null) {
          if (CPlusPlus != 0 || lang.cplus_runtime_mode()) {
            Setattr(top, "outfile", NewStringf("%s_wrap.%s", basename, cpp_extension));
          } else {
            Setattr(top, "outfile", NewStringf("%s_wrap.c", basename));
          }
        } else {
          Setattr(top, "outfile", outfile_name);
        }
        if (outfile_name_h == null) {
          Setattr(top, "outfile_h", NewStringf("%s_wrap.%s", basename, hpp_extension));
        } else {
          Setattr(top, "outfile_h", outfile_name_h);
        }
        configure_outdir(Getattr(top, "outfile"));
        if (Swig_contract_mode_get()) {
          Swig_contracts(top);
        }

        // Check the extension for a c/c++ file.  If so, we're going to declare everything we see as "extern"
        ForceExtern = check_extension(input_file) ? 1 : 0;

        if (tlm.status == Status.Experimental) {
          Swig_warning(WARN_LANG_EXPERIMENTAL,
                       "SWIG",
                       1,
                       "Experimental target language. " +
                       "Target language %s specified by %s is an experimental language. " +
                       "See the 'Target Languages' section in the Introduction chapter of the SWIG documentation.\n",
                       tlm.help != null ? tlm.help : "",
                       tlm.name);
        } else if (tlm.status == Status.Deprecated) {
          Swig_warning(WARN_LANG_DEPRECATED,
                       "SWIG",
                       1,
                       "Deprecated target language. " +
                       "Target language %s specified by %s is a deprecated target language. " +
                       "It will be removed in the next release of SWIG unless a new maintainer steps forward to bring it up to at least experimental status. " +
                       "See the 'Target Languages' section in the Introduction chapter of the SWIG documentation.\n",
                       tlm.help != null ? tlm.help : "",
                       tlm.name);
        }

        if (AddExtern != 0) {
          Swig_warning(
            WARN_DEPRECATED_ADDEXTERN, "SWIG", 1, "-addextern command line option is deprecated, add the declarations to the wrapper code instead.\n");
        }

        lang.top(top);
        if (CSharpFormat.enabled)
          CSharpFormat.Apply(SWIG_output_files());

        Delete(infile_filename);
        Delete(basename);
      }
    }
    if (dump_lang_symbols != 0) {
      lang.dumpSymbols();
    }
    if ((dump_top & STAGE4) != 0) {
      Printf(stdout, "debug-top stage 4\n");
      Swig_print_tree(top);
    }
    if ((dump_module & STAGE4) != 0) {
      Printf(stdout, "debug-module stage 4\n");
      Swig_print_tree(Getattr(top, "module"));
    }
    if (xmlout != null && top != null) {
      // Swig_print_xml is not ported (PORTING.md), so its call is removed.
      // delete lang: a C++ destructor has no port (PORTING.md).
      lang = null;
    }
    Delete(top);
  }
  if (tm_debug != 0)
    Swig_typemap_debug();
  if (memory_debug != 0)
    DohMemoryDebug();

  string outfiles = getenv("CCACHE_OUTFILES");
  if (outfiles != null) {
    File f_outfiles = NewFile(outfiles, "w", null);
    if (f_outfiles == null) {
      Printf(stderr, "Failed to write list of output files to the filename '%s' specified in CCACHE_OUTFILES environment variable - ", outfiles);
      FileErrorDisplay(outfiles);
      Exit(EXIT_FAILURE);
    } else {
      int i;
      for (i = 0; i < Len(all_output_files); i++)
        Printf(f_outfiles, "%s\n", Getitem(all_output_files, i));
      Delete(f_outfiles);
    }
  }

  // Deletes
  Delete(libfiles);
  Preprocessor_delete();

  while (freeze != 0) {
  }

  // delete lang: a C++ destructor has no port (PORTING.md).

  int error_count = werror != 0 ? Swig_warn_count() : 0;
  error_count += Swig_error_count();

  if (error_count != 0)
    Exit(EXIT_FAILURE);

  return 0;
}

/* -----------------------------------------------------------------------------
 * SWIG_exit_handler()
 *
 * Cleanup and either freeze or exit
 * ----------------------------------------------------------------------------- */

private static void SWIG_exit_handler(int status) {
  while (freeze != 0) {
  }

  if (status > 0) {
    CloseAllOpenFiles();

    /* Remove all generated files */
    if (all_output_files != null) {
      for (int i = 0; i < Len(all_output_files); i++) {
        String filename = Getitem(all_output_files, i);
        int removed = remove(Char(filename));
        if (removed == -1)
          Printf(stderr, "On exit, could not delete file %s: %s\n", Char(filename), strerror(errno));
      }
    }
  }
}

}
