global using static Swig.getopt_c;

namespace Swig;

public static partial class getopt_c {
  private static string[] args;
  private static int numargs;
  private static int[] marked;

  /* -----------------------------------------------------------------------------
   * Swig_init_args()
   *
   * Initialize the argument list handler.
   * ----------------------------------------------------------------------------- */

  public static void Swig_init_args(int argc, string[] argv) {
    System.Diagnostics.Trace.Assert(argc > 0);
    System.Diagnostics.Trace.Assert(argv != null);

    numargs = argc;
    args = argv;
    marked = new int[numargs];
    marked[0] = 1;
  }

  /* -----------------------------------------------------------------------------
   * Swig_mark_arg()
   *
   * Marks an argument as being parsed.
   * ----------------------------------------------------------------------------- */

  public static void Swig_mark_arg(int n) {
    System.Diagnostics.Trace.Assert(marked != null);
    System.Diagnostics.Trace.Assert((n >= 0) && (n < numargs));
    marked[n] = 1;
  }

  /* -----------------------------------------------------------------------------
   * Swig_check_marked()
   *
   * Checks to see if argument has been picked up.
   * ----------------------------------------------------------------------------- */

  public static bool Swig_check_marked(int n) {
    System.Diagnostics.Trace.Assert((n >= 0) && (n < numargs));
    return marked[n] != 0;
  }

  /* -----------------------------------------------------------------------------
   * Swig_check_options()
   *
   * Checkers for unprocessed command line options and errors.
   * ----------------------------------------------------------------------------- */

  public static void Swig_check_options(int check_input) {
    int error = 0;
    int i;
    int max = check_input != 0 ? numargs - 1 : numargs;
    System.Diagnostics.Trace.Assert(marked != null);
    for (i = 1; i < max; i++) {
      if (marked[i] == 0) {
        Printf(stderr, "swig error : Unrecognized option %s\n", args[i]);
        error = 1;
      }
    }
    if (error != 0) {
      Printf(stderr, "Use 'swig -help' for available options.\n");
      Exit(EXIT_FAILURE); // REVIEW: C macro EXIT_FAILURE, not defined in the project
    }
    if (check_input != 0 && marked[numargs - 1] != 0) {
      Printf(stderr, "Must specify an input file. Use -help for available options.\n");
      Exit(EXIT_FAILURE); // REVIEW: C macro EXIT_FAILURE, not defined in the project
    }
  }

  /* -----------------------------------------------------------------------------
   * Swig_arg_error()
   *
   * Generates a generic error message and exits.
   * ----------------------------------------------------------------------------- */

  public static void Swig_arg_error() {
    Printf(stderr, "SWIG : Unable to parse command line options.\n");
    Printf(stderr, "Use 'swig -help' for available options.\n");
    Exit(EXIT_FAILURE); // REVIEW: C macro EXIT_FAILURE, not defined in the project
  }
}
