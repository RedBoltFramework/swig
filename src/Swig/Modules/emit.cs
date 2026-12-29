global using static Swig.emit_cxx;

namespace Swig;

/* -----------------------------------------------------------------------------
 * This file is part of SWIG, which is licensed as a whole under version 3
 * (or any later version) of the GNU General Public License. Some additional
 * terms also apply to certain portions of SWIG. The full details of the SWIG
 * license and copyrights can be found in the LICENSE and COPYRIGHT files
 * included with the SWIG source code as distributed by the SWIG developers
 * and at https://www.swig.org/legal.html.
 *
 * emit.cxx
 *
 * Useful functions for emitting various pieces of code.
 * ----------------------------------------------------------------------------- */

public static partial class emit_cxx {

  /* -----------------------------------------------------------------------------
   * emit_return_variable()
   *
   * Emits a variable declaration for a function return value.
   * The variable name is always called result.
   * n => Node of the method being wrapped
   * rt => the return type
   * f => the wrapper to generate code into
   * ----------------------------------------------------------------------------- */

  public static void emit_return_variable(Node n, SwigType rt, Wrapper f) {

    if (!GetFlag(n, "tmap:out:optimal")) {
      if (rt != null && (SwigType_type(rt) != T_VOID)) {
        SwigType vt = cplus_value_type(rt);
        SwigType tt = vt != null ? vt : rt;
        SwigType lt = SwigType_ltype(tt);
        String lstr = SwigType_str(lt, Swig_cresult_name());
        if (SwigType_ispointer(lt)) {
          Wrapper_add_localv(f, Swig_cresult_name(), lstr, "= 0", NIL);
        } else {
          Wrapper_add_local(f, Swig_cresult_name(), lstr);
        }
        if (vt != null) {
          Delete(vt);
        }
        Delete(lt);
        Delete(lstr);
      }
    }
  }

  /* -----------------------------------------------------------------------------
   * emit_parameter_variables()
   *
   * Emits a list of variable declarations for function parameters.
   * The variable names are always called arg1, arg2, etc...
   * l => the parameter list
   * f => the wrapper to generate code into
   * ----------------------------------------------------------------------------- */

  public static void emit_parameter_variables(ParmList l, Wrapper f) {

    Parm p;
    String tm;

    /* Emit function arguments */
    Swig_cargs(f, l);

    /* Attach typemaps to parameters */
    Swig_typemap_attach_parms("default", l, f);
    Swig_typemap_attach_parms("arginit", l, f);

    /* Apply the arginit and default */
    p = l;
    while (p != null) {
      tm = Getattr(p, "tmap:arginit");
      if (tm != null) {
        Printv(f.code, tm, "\n", NIL);
        p = Getattr(p, "tmap:arginit:next");
      } else {
        p = nextSibling(p);
      }
    }

    /* Apply the default typemap */
    p = l;
    while (p != null) {
      tm = Getattr(p, "tmap:default");
      if (tm != null) {
        Printv(f.code, tm, "\n", NIL);
        p = Getattr(p, "tmap:default:next");
      } else {
        p = nextSibling(p);
      }
    }
  }

  /* -----------------------------------------------------------------------------
   * emit_attach_parm_typemaps()
   *
   * Attach the standard parameter related typemaps.
   * ----------------------------------------------------------------------------- */

  public static void emit_attach_parm_typemaps(ParmList l, Wrapper f) {
    Swig_typemap_attach_parms("in", l, f);
    Swig_typemap_attach_parms("typecheck", l, null);
    Swig_typemap_attach_parms("argout", l, f);
    Swig_typemap_attach_parms("check", l, f);
    Swig_typemap_attach_parms("freearg", l, f);

    /* Perform a sanity check on "in" and "freearg" typemaps.  These
       must exactly match to avoid chaos.  If a mismatch occurs, we
       nuke the freearg typemap */
    {
      Parm p = l;
      Parm npin, npfreearg;
      while (p != null) {
        npin = Getattr(p, "tmap:in:next");

        if (Getattr(p, "tmap:freearg") != null) {
          npfreearg = Getattr(p, "tmap:freearg:next");
          if (npin != npfreearg) {
            while (p != npin) {
              Delattr(p, "tmap:freearg");
              Delattr(p, "tmap:freearg:next");
              p = nextSibling(p);
            }
          }
        }
        p = npin;
      }
    }

    /* Check for variable length arguments with no input typemap.
       If no input is defined, we print a message.
     */
    {
      Parm p = l;
      Parm lp = null;
      while (p != null) {
        if (!checkAttribute(p, "tmap:in:numinputs", "0")) {
          lp = p;
          p = Getattr(p, "tmap:in:next");
          continue;
        }
        if (SwigType_isvarargs(Getattr(p, "type"))) {
          Swig_warning(WARN_LANG_VARARGS, input_file, line_number, "Variable length arguments discarded.\n");
        }
        lp = null;
        p = nextSibling(p);
      }

      /* Check if last input argument is variable length argument */
      if (lp != null) {
        p = lp;
        while (p != null) {
          if (SwigType_isvarargs(Getattr(p, "type"))) {
            // Mark the head of the ParmList that it has varargs
            Setattr(l, "emit:varargs", lp);
            // Printf(stdout, "setting emit:varargs %s ... %s +++ %s\n", Getattr(l, "emit:varargs"), Getattr(l, "type"), Getattr(p, "type"));
            break;
          }
          p = nextSibling(p);
        }
      }
    }

    /*
     * An equivalent type can be used in the typecheck typemap for SWIG to detect the overloading of equivalent
     * target language types. This is primarily for the smartptr feature, where a pointer and a smart pointer
     * are seen as equivalent types in the target language.
     */
    {
      Parm p = l;
      while (p != null) {
        String tm = Getattr(p, "tmap:typecheck");
        if (tm != null) {
          String equivalent = Getattr(p, "tmap:typecheck:equivalent");
          if (equivalent != null) {
            String precedence = Getattr(p, "tmap:typecheck:precedence");
            if (precedence != null && Strcmp(precedence, "0") != 0)
              Swig_error(Getfile(tm),
                         Getline(tm),
                         "The 'typecheck' typemap for %s contains an 'equivalent' attribute for a 'precedence' that is not set to SWIG_TYPECHECK_POINTER or 0.\n",
                         SwigType_str(Getattr(p, "type"), null));
            SwigType cpt = Swig_cparse_type(equivalent);
            if (cpt != null) {
              Setattr(p, "equivtype", cpt);
              Delete(cpt);
            } else {
              Swig_error(Getfile(tm),
                         Getline(tm),
                         "Invalid type (%s) in 'equivalent' attribute in 'typecheck' typemap for type %s.\n",
                         equivalent,
                         SwigType_str(Getattr(p, "type"), null));
            }
          }
          p = Getattr(p, "tmap:typecheck:next");
        } else {
          p = nextSibling(p);
        }
      }
    }
  }

  /* -----------------------------------------------------------------------------
   * emit_ignored_in_typemaps()
   *
   * Emit into 'code' the code of the "in" typemaps with numinputs=0, whose parameters take no target language argument,
   * for the parameters from 'p' up to the next parameter that takes one, which is returned.  A target language module
   * calls this in the loop that converts the arguments, before converting each one and once more after the last one, so
   * that the code comes in parameter order and can use the arguments converted before it:
   *
   *   for (i = 0, p = l; i < num_arguments; i++) {
   *     p = emit_ignored_in_typemaps(p, code);
   *     ... emit the "in" typemap for p into code ...
   *     p = Getattr(p, "tmap:in:next");
   *   }
   *   p = emit_ignored_in_typemaps(p, code);
   *
   * A loop that runs until there are no more parameters, rather than for the number of arguments, only needs the first
   * call, followed by a check for the end of the parameters.
   * ----------------------------------------------------------------------------- */

  public static Parm emit_ignored_in_typemaps(Parm p, String code) {
    while (p != null && checkAttribute(p, "tmap:in:numinputs", "0")) {
      Printv(code, Getattr(p, "tmap:in"), "\n", NIL);
      p = Getattr(p, "tmap:in:next");
    }
    return p;
  }

  /* -----------------------------------------------------------------------------
   * emit_num_arguments()
   *
   * Calculate the total number of arguments.   This function is safe for use
   * with multi-argument typemaps which may change the number of arguments in
   * strange ways.
   * ----------------------------------------------------------------------------- */

  public static int emit_num_arguments(ParmList parms) {
    Parm p = parms;
    int nargs = 0;

    while (p != null) {
      if (Getattr(p, "tmap:in") != null) {
        nargs += GetInt(p, "tmap:in:numinputs");
        p = Getattr(p, "tmap:in:next");
      } else {
        p = nextSibling(p);
      }
    }

    /* DB 04/02/2003: Not sure this is necessary with tmap:in:numinputs */
    /*
       if (parms && (p = Getattr(parms,"emit:varargs"))) {
       if (!nextSibling(p)) {
       nargs--;
       }
       }
     */
    return nargs;
  }

  /* -----------------------------------------------------------------------------
   * emit_output_summary()
   *
   * Works out which values a wrapped function returns to the target language.
   *
   * The first is the function's own return value, unless the 'out' typemap declares
   * numoutputs=0 to suppress it. Each matched 'argout' typemap then does one of three
   * things, according to its attributes:
   *
   *   numoutputs=1   - appends one value to those returned so far. This is the default
   *                    and what the typemaps.i OUTPUT family does.
   *   numoutputs=0   - returns nothing. Used by a typemap that writes back through the
   *                    parameter, or that only turns an error code into an exception.
   *   overwrite=1    - returns one value, discarding everything returned before it,
   *                    including the function return value. Used by a typemap that
   *                    assigns $result rather than appending to it. A 'container'
   *                    attribute on it names the container it assigns, which the argout
   *                    typemaps after it then append into.
   *
   * The parameter list to analyse is passed in so that a caller working on a copy of
   * the parameters, such as one that has attached its own typemaps to the copy, gets
   * back parameters from that same copy.
   *
   * 'warn_container_mismatch' says whether to warn when the 'argout' typemaps do not
   * all build the same container. A target language passes false when the interface
   * has supplied the type of the values returned by hand, as it then already knows
   * what the warning would be telling it.
   *
   * Sets the following attributes on n:
   *
   *   wrap:returnsurvives  - set when the function return value is one of the values
   *                          returned to the target language
   *   wrap:outputparms     - List of the parameters contributing a returned value, in
   *                          the order the values are returned
   *   wrap:outputcontainer - the container the argout typemaps append into, from their
   *                          'container' attribute, or "unknown" when they disagree
   *   wrap:outputcontainerbuilt
   *                        - set when an overwriting argout typemap builds the container
   *                          itself, so that a single value is in it too. A container
   *                          that is only appended into holds a single value bare.
   * ----------------------------------------------------------------------------- */

  public static void emit_output_summary(Node n, ParmList parms, bool warn_container_mismatch) {
    Parm p;
    List outputs = NewList();
    String container = null;
    String clashing_container = null;
    int container_built = 0;
    bool returnsurvives;

    /* A void function has no return value to return and an 'out' typemap declaring
       numoutputs=0 says not to return the one there is. */
    returnsurvives = !Equal(Getattr(n, "type"), "void");
    if (returnsurvives && Getattr(n, "tmap:out:numoutputs") != null)
      returnsurvives = GetInt(n, "tmap:out:numoutputs") > 0;

    for (p = parms; p != null; p = nextSibling(p)) {
      int numoutputs;
      if (Getattr(p, "tmap:argout:match_type") == null)
        continue;

      numoutputs = Getattr(p, "tmap:argout:numoutputs") != null ? GetInt(p, "tmap:argout:numoutputs") : 1;

      String tm_container = Getattr(p, "tmap:argout:container");

      if (GetFlag(p, "tmap:argout:overwrite")) {
        /* Everything returned so far is thrown away by this typemap. */
        Clear(outputs);
        returnsurvives = false;
        Delete(container);
        container = numoutputs > 0 ? Copy(tm_container) : null;
        container_built = container != null ? 1 : 0;
        Delete(clashing_container);
        clashing_container = null;
      } else if (numoutputs > 0) {
        string want = tm_container != null ? Char(tm_container) : "list";
        if (container == null) {
          container = NewString(want);
        } else if (!Equal(container, want) && clashing_container == null) {
          clashing_container = NewString(want);
        }
      }

      if (numoutputs > 0)
        Append(outputs, p);
    }

    if (returnsurvives)
      SetFlag(n, "wrap:returnsurvives");
    else
      Delattr(n, "wrap:returnsurvives");

    Setattr(n, "wrap:outputparms", outputs);
    Delete(outputs);

    if (clashing_container != null) {
      if (warn_container_mismatch)
        Swig_warning(WARN_TYPEMAP_ARGOUT_CONTAINER_MISMATCH,
                     Getfile(n),
                     Getline(n),
                     "The argout typemaps for '%s' append into different containers, '%s' and '%s', so the type of the values returned cannot be worked out " +
                     "and a catch-all type is used for the return type instead. " +
                     "Check the container attribute in each argout typemap used by this function, noting that it defaults to 'list'.\n",
                     SwigType_namestr(Getattr(n, "name")),
                     container,
                     clashing_container);
      Setattr(n, "wrap:outputcontainer", "unknown");
    } else if (container != null) {
      Setattr(n, "wrap:outputcontainer", container);
    } else {
      Delattr(n, "wrap:outputcontainer");
    }

    if (container_built != 0 && clashing_container == null)
      SetFlag(n, "wrap:outputcontainerbuilt");
    else
      Delattr(n, "wrap:outputcontainerbuilt");

    Delete(container);
    Delete(clashing_container);
  }

  /* -----------------------------------------------------------------------------
   * emit_isvoid_special_variables()
   *
   * Substitutes the $isvoid and $isvoidresult special variables in the wrapper code.
   *
   * $isvoid says whether the C++ return type is void. $isvoidresult says whether the
   * wrapper has a return value for the 'argout' typemaps to append to, which a void
   * return does not and neither does a return value that an 'out' typemap has
   * suppressed with numoutputs=0.
   *
   * Pass n as 0 where there is no 'out' typemap to consult, such as a director
   * method, and $isvoidresult is then the same as $isvoid.
   * ----------------------------------------------------------------------------- */

  public static void emit_isvoid_special_variables(Node n, String code, bool isvoid) {
    bool isvoidresult = isvoid || (n != null && checkAttribute(n, "tmap:out:numoutputs", "0"));
    Replaceall(code, "$isvoidresult", isvoidresult ? "1" : "0");
    Replaceall(code, "$isvoid", isvoid ? "1" : "0");
  }

  /* -----------------------------------------------------------------------------
   * emit_num_required()
   *
   * Computes the number of required arguments.  This function is safe for
   * use with multi-argument typemaps and knows how to skip over everything
   * properly. Note that parameters with default values are counted unless
   * the compact default args option is on.
   * ----------------------------------------------------------------------------- */

  public static int emit_num_required(ParmList parms) {
    Parm p = parms;
    int nargs = 0;
    Parm first_default_arg = null;
    bool compactdefargs = ParmList_is_compactdefargs(p);

    while (p != null) {
      if (Getattr(p, "tmap:in") != null && checkAttribute(p, "tmap:in:numinputs", "0")) {
        p = Getattr(p, "tmap:in:next");
      } else {
        if (Getattr(p, "tmap:default") != null)
          break;
        if (Getattr(p, "value") != null) {
          if (first_default_arg == null)
            first_default_arg = p;
          if (compactdefargs)
            break;
        }
        nargs += GetInt(p, "tmap:in:numinputs");
        if (Getattr(p, "tmap:in") != null) {
          p = Getattr(p, "tmap:in:next");
        } else {
          p = nextSibling(p);
        }
      }
    }

    /* Print error message for non-default arguments following default arguments */
    /* The error message is printed more than once with most language modules, this ought to be fixed */
    if (first_default_arg != null) {
      p = first_default_arg;
      while (p != null) {
        if (Getattr(p, "tmap:in") != null && checkAttribute(p, "tmap:in:numinputs", "0")) {
          p = Getattr(p, "tmap:in:next");
        } else {
          if (Getattr(p, "value") == null && Getattr(p, "tmap:default") == null) {
            Swig_error(Getfile(p), Getline(p), "Non-optional argument '%s' follows an optional argument.\n", Getattr(p, "name"));
          }
          if (Getattr(p, "tmap:in") != null) {
            p = Getattr(p, "tmap:in:next");
          } else {
            p = nextSibling(p);
          }
        }
      }
    }

    /* DB 04/02/2003: Not sure this is necessary with tmap:in:numinputs */
    /*
       if (parms && (p = Getattr(parms,"emit:varargs"))) {
       if (!nextSibling(p)) {
       nargs--;
       }
       }
     */
    return nargs;
  }

  /* -----------------------------------------------------------------------------
   * emit_isvarargs()
   *
   * Checks if a ParmList is a parameter list containing varargs.
   * This function requires emit_attach_parm_typemaps to have been called beforehand.
   * ----------------------------------------------------------------------------- */

  public static bool emit_isvarargs(ParmList p) {
    if (p == null)
      return false;
    if (Getattr(p, "emit:varargs") != null)
      return true;
    return false;
  }

  /* -----------------------------------------------------------------------------
   * emit_isvarargs_function()
   *
   * Checks for varargs in a function/constructor (can be overloaded)
   * ----------------------------------------------------------------------------- */

  public static bool emit_isvarargs_function(Node n) {
    bool has_varargs = false;
    Node over = Getattr(n, "sym:overloaded");
    if (over != null) {
      for (Node sibling = over; sibling != null; sibling = Getattr(sibling, "sym:nextSibling")) {
        if (ParmList_has_varargs(Getattr(sibling, "parms"))) {
          has_varargs = true;
          break;
        }
      }
    } else {
      has_varargs = ParmList_has_varargs(Getattr(n, "parms")) ? true : false;
    }
    return has_varargs;
  }

  /* -----------------------------------------------------------------------------
   * void emit_mark_vararg_parms()
   *
   * Marks the vararg parameters which are to be ignored.
   * Vararg parameters are marked as ignored if there is no 'in' varargs (...)
   * typemap.
   * ----------------------------------------------------------------------------- */

  public static void emit_mark_varargs(ParmList l) {
    Parm p = l;
    while (p != null) {
      if (SwigType_isvarargs(Getattr(p, "type")))
        if (Getattr(p, "tmap:in") == null)
          Setattr(p, "varargs:ignore", "1");
      p = nextSibling(p);
    }
  }

#if false
  /* replace_contract_args.  This function replaces argument names in contract
     specifications.   Used in conjunction with the %contract directive. */

  private static void replace_contract_args(Parm cp, Parm rp, String s) {
    while (cp != null && rp != null) {
      String n = Getattr(cp, "name");
      if (n != null) {
        Replace(s, n, Getattr(rp, "lname"), DOH_REPLACE_ID);
      }
      cp = nextSibling(cp);
      rp = nextSibling(rp);
    }
  }
#endif

  /* -----------------------------------------------------------------------------
   * emit_action_code()
   *
   * Emits action code for a wrapper. Adds in exception handling code (%exception).
   * eaction -> the action code to emit
   * wrappercode -> the emitted code (output)
   * ----------------------------------------------------------------------------- */
  public static bool emit_action_code(Node n, String wrappercode, String eaction) {
    System.Diagnostics.Trace.Assert(Getattr(n, "wrap:name") != null);

    /* Look for except feature (%exception) */
    String tm = GetFlagAttr(n, "feature:except");
    if (tm != null)
      tm = Copy(tm);
    if ((tm != null) && Len(tm) != 0 && Strcmp(tm, "1") != 0) {
      if (Strchr(tm, '$') >= 0) {
        Swig_replace_special_variables(n, parentNode(n), tm);
        Replaceall(tm, "$action", eaction);
      }
      Printv(wrappercode, tm, "\n", NIL);
      Delete(tm);
      return true;
    } else {
      Printv(wrappercode, eaction, "\n", NIL);
      return false;
    }
  }

  /* -----------------------------------------------------------------------------
   * emit_throws_locals()
   *
   * Declares the local variables of the 'throws' typemap for exception 'ep' in its catch block, as the typemap is looked
   * up without a wrapper to declare them in.
   * ----------------------------------------------------------------------------- */

  private static void emit_throws_locals(String eaction, Parm ep) {
    for (Parm lp = Getattr(ep, "tmap:throws:locals"); lp != null; lp = nextSibling(lp)) {
      String name = Getattr(lp, "name");
      if (Len(name) > 0) {
        SwigType type = Getattr(lp, "type");
        SwigType alttype = SwigType_alttype(type, 1);
        String value = Getattr(lp, "value");
        String decl = SwigType_str(alttype != null ? alttype : type, name);
        Printv(eaction, "\n", decl, value != null ? " = " : "", value != null ? value : "", ";\n", NIL);
        Delete(decl);
        Delete(alttype);
      }
    }
  }

  /* -----------------------------------------------------------------------------
   * int emit_action()
   *
   * Emits the call to the wrapped function.
   * Adds in exception specification exception handling and %exception code.
   * ----------------------------------------------------------------------------- */
  public static String emit_action(Node n) {
    String actioncode = NewStringEmpty();
    String tm;
    String action;
    String wrap;
    ParmList catchlist = Getattr(n, "catchlist");

    /* Look for fragments */
    {
      String fragment = Getattr(n, "feature:fragment");
      if (fragment != null) {
        string c, tok;
        String t = Copy(fragment);
        c = Char(t);
        tok = strtok(c, ",");
        while (tok != null) {
          String fname = NewString(tok);
          Setfile(fname, Getfile(n));
          Setline(fname, Getline(n));
          Swig_fragment_emit(fname);
          Delete(fname);
          tok = strtok(null, ",");
        }
        Delete(t);
      }
    }

    /* Emit wrapper code (if any) */
    wrap = Getattr(n, "wrap:code");
    if (wrap != null && Swig_filebyname("header") != Getattr(n, "wrap:code:done")) {
      File f_code = Swig_filebyname("header");
      if (f_code != null) {
        Printv(f_code, wrap, NIL);
      }
      Setattr(n, "wrap:code:done", f_code);
    }

    action = Getattr(n, "feature:action");
    if (action == null)
      action = Getattr(n, "wrap:action");
    System.Diagnostics.Trace.Assert(action != null);

    /* Emit contract code (if any) */
    if (Swig_contract_mode_get()) {
      /* Preassertion */
      tm = Getattr(n, "contract:preassert");
      if (Len(tm) != 0) {
        Printv(actioncode, tm, "\n", NIL);
      }
    }
    /* Exception handling code */

    /* saves action -> eaction for postcatching exception */
    String eaction = NewString("");

    /* If we are in C++ mode and there is an exception specification. We're going to
       enclose the block in a try block */
    if (catchlist != null) {
      Printf(eaction, "try {\n");
    }

    String preaction = Getattr(n, "wrap:preaction");
    if (preaction != null)
      Printv(eaction, preaction, NIL);

    Printv(eaction, action, NIL);

    String postaction = Getattr(n, "wrap:postaction");
    if (postaction != null)
      Printv(eaction, postaction, NIL);

    if (catchlist != null) {
      int unknown_catch = 0;
      int has_varargs = 0;
      Printf(eaction, "}");
      for (Parm ep = catchlist; ep != null; ep = nextSibling(ep)) {
        String em = Swig_typemap_lookup("throws", ep, "_e", null);
        if (em != null) {
          SwigType et = Getattr(ep, "type");
          SwigType etr = SwigType_typedef_resolve_all(et);
          if (SwigType_isreference(etr) || SwigType_ispointer(etr) || SwigType_isarray(etr)) {
            Printf(eaction, " catch(%s) {", SwigType_str(et, "_e"));
          } else if (SwigType_isvarargs(etr)) {
            Printf(eaction, " catch(...) {");
            has_varargs = 1;
          } else {
            Printf(eaction, " catch(%s) {", SwigType_str(et, "&_e"));
          }
          emit_throws_locals(eaction, ep);
          Printv(eaction, em, "\n", NIL);
          Printf(eaction, "}");
        } else {
          Swig_warning(WARN_TYPEMAP_THROW, Getfile(n), Getline(n), "No 'throws' typemap defined for exception type '%s'\n", SwigType_str(Getattr(ep, "type"), null));
          unknown_catch = 1;
        }
      }
      if (unknown_catch != 0 && has_varargs == 0) {
        Printf(eaction, " catch(...) {\nthrow;\n}");
      }
    }

    /* emit the except feature code */
    emit_action_code(n, actioncode, eaction);

    Delete(eaction);

    /* Emit contract code (if any) */
    if (Swig_contract_mode_get()) {
      /* Postassertion */
      tm = Getattr(n, "contract:postassert");
      if (Len(tm) != 0) {
        Printv(actioncode, tm, "\n", NIL);
      }
    }

    return actioncode;
  }
}
