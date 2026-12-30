global using static Swig.swigmain_cxx;

namespace Swig;

// The port registers only the csharp module of swigmain.cxx.
public static partial class swigmain_cxx {
  private static readonly TargetLanguageModule[] modules = {
    new TargetLanguageModule { name = "-csharp", fac = () => new CSHARP(), help = "C#", status = Status.Supported },
  };

  private static void SWIG_merge_envopt(string env, int oargc, string[] oargv, out int nargc, out string[] nargv) {
    if (env == null) {
      nargc = oargc;
      nargv = (string[])oargv.Clone();
      return;
    }

    int argc = 1;
    int arge = oargc + 1024;
    string[] argv = new string[arge + 1];
    int b = 0;
    const int be = 1023;
    int c = 0;
    while ((b != be) && At(env, c) != '\0' && (argc < arge)) {
      while (isspace(At(env, c)) && At(env, c) != '\0')
        ++c;
      int start = c;
      while ((b != be) && At(env, c) != '\0' && !isspace(At(env, c))) {
        ++b;
        ++c;
      }
      if (c > start || At(env, start) != '\0')
        argv[argc++] = env.Substring(start, c - start);
      b++;
    }

    argv[0] = oargv[0];
    for (int i = 1; (i < oargc) && (argc < arge); ++i, ++argc) {
      argv[argc] = oargv[i];
    }
    argv[argc] = null;

    nargc = argc;
    nargv = argv;
  }

  private static void merge_options_files(ref int argc, ref string[] argv) {
    const int BUFFER_SIZE = 4096;
    System.Text.StringBuilder buffer = new System.Text.StringBuilder();
    int i;
    int insert;
    System.Collections.Generic.List<string> new_argv = new(argv[..argc]);
    File f;

    i = 1;
    while (i < new_argv.Count) {
      if (At(new_argv[i], 0) == '@' && (f = NewFile(new_argv[i].Substring(1), "r", null)) != null) {
        int ci;
        int quote = 0;
        bool escape = false;

        new_argv.RemoveAt(i);
        insert = i;
        buffer.Clear();

        while ((ci = Getc(f)) != EOF) {
          char c = (char)ci;
          if (escape) {
            if (buffer.Length != BUFFER_SIZE)
              buffer.Append(c);
            escape = false;
          } else if (c == '\\') {
            escape = true;
          } else if (quote == 0 && (c == '\'' || c == '"')) {
            quote = c;
          } else if (quote != 0 && c == quote) {
            quote = 0;
          } else if (isspace(c) && quote == 0) {
            if (buffer.Length != 0) {
              new_argv.Insert(insert, buffer.ToString());
              insert++;

              buffer.Clear();
            }
          } else if (buffer.Length != BUFFER_SIZE) {
            buffer.Append(c);
          }
        }
        if (buffer.Length != 0)
          new_argv.Insert(insert, buffer.ToString());
        Delete(f);
      } else {
        ++i;
      }
    }

    argc = new_argv.Count;
    new_argv.Add(null);
    argv = new_argv.ToArray();
  }

  public static int main(int margc, string[] margv) {
    int i;
    TargetLanguageModule language_module = null;

    int argc;
    string[] argv;

    /* Check for SWIG_FEATURES environment variable */

    SWIG_merge_envopt(getenv("SWIG_FEATURES"), margc, margv, out argc, out argv);
    if (!Shard.Expanded)
      merge_options_files(ref argc, ref argv);

    Swig_init_args(argc, argv);

    /* Get options */
    for (i = 1; i < argc; i++) {
      if (argv[i] != null) {
        bool is_target_language_module = false;
        foreach (TargetLanguageModule module in modules) {
          if (strcmp(module.name, argv[i]) == 0) {
            if (language_module == null) {
              language_module = module;
              is_target_language_module = true;
            } else {
              Printf(stderr, "Only one target language can be supported at a time (both %s and %s were specified).\n", language_module.name, argv[i]);
              Exit(EXIT_FAILURE);
            }
          }
        }
        if (is_target_language_module) {
          Swig_mark_arg(i);
        } else if ((strcmp(argv[i], "-help") == 0) || (strcmp(argv[i], "--help") == 0)) {
          argv[i] = "-help";
          Printf(stdout, "Supported Target Language Options\n");
          foreach (TargetLanguageModule module in modules)
            Printf(stdout, "     %-15s - Generate %s wrappers\n", module.name, module.help);
          // Swig_mark_arg not called as the general -help options also need to be displayed later on
        }
      }
    }

    return SWIG_main(argc, argv, language_module);
  }
}
