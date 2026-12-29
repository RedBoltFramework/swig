global using static Swig.error_c;

namespace Swig;

/* -----------------------------------------------------------------------------
 * This file is part of SWIG, which is licensed as a whole under version 3
 * (or any later version) of the GNU General Public License. Some additional
 * terms also apply to certain portions of SWIG. The full details of the SWIG
 * license and copyrights can be found in the LICENSE and COPYRIGHT files
 * included with the SWIG source code as distributed by the SWIG developers
 * and at https://www.swig.org/legal.html.
 *
 * error.c
 *
 * Error handling functions.   These are used to issue warnings and
 * error messages.
 * ----------------------------------------------------------------------------- */

// REVIEW: ErrorMessageFormat, ErrorMessageFormat.EMF_STANDARD, ErrorMessageFormat.EMF_MICROSOFT, assert and Swig_error_msg_format are not in src/Swig/DOH. Check their owner and signature.
public static partial class error_c {

/* -----------------------------------------------------------------------------
 * Commentary on the warning filter.
 *
 * The warning filter is a string of numbers prefaced by (-) or (+) to
 * indicate whether or not a warning message is displayed.  For example:
 *
 *      "-304-201-140+210+201"
 *
 * The filter string is scanned left to right and the first occurrence
 * of a warning number is used to determine printing behavior.
 *
 * The same number may appear more than once in the string.  For example, in the
 * above string, "201" appears twice.  This simply means that warning 201
 * was disabled after it was previously enabled.  This may only be temporary
 * setting--the first number may be removed later in which case the warning
 * is reenabled.
 * ----------------------------------------------------------------------------- */

#if _WIN32
private const ErrorMessageFormat DEFAULT_ERROR_MSG_FORMAT = ErrorMessageFormat.EMF_MICROSOFT;
#else
private const ErrorMessageFormat DEFAULT_ERROR_MSG_FORMAT = ErrorMessageFormat.EMF_STANDARD;
#endif
private static ErrorMessageFormat msg_format = DEFAULT_ERROR_MSG_FORMAT;
private static int silence = 0;    /* Silent operation */
private static String filter = null; /* Warning filter */
private static int warnall = 0;
private static int nwarning = 0;
private static int nerrors = 0;

private static int init_fmt = 0;
// REVIEW: The C buffers hold 64 bytes each. The port keeps the whole text. snprintf does not cut it.
private static string wrn_wnum_fmt;
private static string wrn_nnum_fmt;
private static string err_line_fmt;
private static string err_eof_fmt;
private static string diag_line_fmt;
private static string diag_eof_fmt;

/* -----------------------------------------------------------------------------
 * Swig_warning()
 *
 * Issue a warning message on stderr.
 * ----------------------------------------------------------------------------- */

public static void Swig_warning(int wnum, Doh filename, int line, string fmt, params object[] ap) {
  String @out;
  string msg;
  int wrn = 1;
  if (silence != 0)
    return;
  if (init_fmt == 0)
    Swig_error_msg_format(DEFAULT_ERROR_MSG_FORMAT);

  @out = NewStringEmpty();
  vPrintf(@out, fmt, ap);

  msg = Char(@out);
  if (isdigit(At(msg, 0))) {
    int end;
    ulong result = strtoul(msg, out end, 10);
    msg = msg.Substring(end);
    if (end != 0) {
      // REVIEW: C moves msg one byte past the number. Substring throws when no text follows the number.
      msg = msg.Substring(1);
      wnum = (int)result;
    }
  }

  /* Check in the warning filter */
  if (filter != null) {
    string temp;
    int c;
    string f = Char(filter);
    int fi = 0;
    temp = snprintf("%d", wnum);
    // REVIEW: When the number is at index 0, At(f, c - 1) reads index -1. C reads the byte before the text.
    while (At(f, fi) != '\0' && (c = f.IndexOf(temp, fi, StringComparison.Ordinal)) >= 0) {
      if (At(f, c - 1) == '-') {
        wrn = 0; /* Warning disabled */
        break;
      }
      if (At(f, c - 1) == '+') {
        wrn = 1; /* Warning enabled */
        break;
      }
      fi += temp.Length;
    }
  }
  if (warnall != 0 || wrn != 0) {
    String formatted_filename = format_filename(filename);
    String full_message = NewString("");
    if (wnum != 0) {
      Printf(full_message, wrn_wnum_fmt, formatted_filename, line, wnum);
    } else {
      Printf(full_message, wrn_nnum_fmt, formatted_filename, line);
    }
    Printf(full_message, "%s", msg);
    Printv(stderr, full_message, NIL);
    nwarning++;
    Delete(full_message);
    Delete(formatted_filename);
  }
  Delete(@out);
}

/* -----------------------------------------------------------------------------
 * Swig_error()
 *
 * Issue an error message on stderr.
 * ----------------------------------------------------------------------------- */

public static void Swig_error(Doh filename, int line, string fmt, params object[] ap) {
  String formatted_filename = null;
  String full_message = null;

  if (silence != 0)
    return;
  if (init_fmt == 0)
    Swig_error_msg_format(DEFAULT_ERROR_MSG_FORMAT);

  formatted_filename = format_filename(filename);
  full_message = NewString("");
  if (line > 0) {
    Printf(full_message, err_line_fmt, formatted_filename, line);
  } else {
    Printf(full_message, err_eof_fmt, formatted_filename);
  }
  vPrintf(full_message, fmt, ap);
  Printv(stderr, full_message, NIL);
  nerrors++;
  Delete(full_message);
  Delete(formatted_filename);
}

/* -----------------------------------------------------------------------------
 * Swig_error_count()
 *
 * Returns number of errors received.
 * ----------------------------------------------------------------------------- */

public static int Swig_error_count() {
  return nerrors;
}

/* -----------------------------------------------------------------------------
 * Swig_error_silent()
 *
 * Set silent flag
 * ----------------------------------------------------------------------------- */

public static void Swig_error_silent(int s) {
  silence = s;
}

/* -----------------------------------------------------------------------------
 * Swig_warnfilter()
 *
 * Takes a comma separate list of warning numbers and puts in the filter.
 * ----------------------------------------------------------------------------- */

public static void Swig_warnfilter(Doh wlist, int add) {
  string c;
  string cw;
  String s;
  if (filter == null)
    filter = NewStringEmpty();

  s = NewString("");
  cw = Char(wlist);
  int cwi = 0;
  while (At(cw, cwi) != '\0') {
    if (At(cw, cwi) != ' ') {
      Putc(At(cw, cwi), s);
    }
    ++cwi;
  }
  c = Char(s);
  c = strtok(c, ", ");
  while (c != null) {
    if (isdigit(At(c, 0)) || (At(c, 0) == '+') || (At(c, 0) == '-')) {
      /* Even if c is a digit, the rest of the string might not be, eg in the case of typemap
       * warnings (a bit odd really), eg: %warnfilter(SWIGWARN_TYPEMAP_CHARLEAK_MSG) */
      if (add != 0) {
        Insert(filter, 0, c);
        if (isdigit(At(c, 0))) {
          Insert(filter, 0, "-");
        }
      } else {
        string temp;
        if (isdigit(At(c, 0))) {
          temp = snprintf("-%s", c);
        } else {
          temp = c;
        }
        Replace(filter, temp, "", DOH_REPLACE_FIRST);
      }
    }
    c = strtok(null, ", ");
  }
  Delete(s);
}

public static void Swig_warnall() {
  warnall = 1;
}

/* -----------------------------------------------------------------------------
 * Swig_warn_count()
 *
 * Return the number of warnings
 * ----------------------------------------------------------------------------- */

public static int Swig_warn_count() {
  return nwarning;
}

/* -----------------------------------------------------------------------------
 * Swig_error_msg_format()
 *
 * Set the type of error/warning message display
 * ----------------------------------------------------------------------------- */

public static void Swig_error_msg_format(ErrorMessageFormat format) {
  const string error = "Error";
  const string warning = "Warning";

  string fmt_eof = null;
  string fmt_line = null;

  /* here 'format' could be directly a string instead of an enum, but
     by now a switch is used to translated into one. */
  switch (format) {
  case ErrorMessageFormat.EMF_MICROSOFT:
    fmt_line = "%s(%d) ";
    fmt_eof = "%s(999999) "; /* Is there a special character for EOF? Just use a large number. */
    break;
  case ErrorMessageFormat.EMF_STANDARD:
  default:
    fmt_line = "%s:%d";
    fmt_eof = "%s:EOF";
    break;
  }

  wrn_wnum_fmt = snprintf("%s: %s %%d: ", fmt_line, warning);
  wrn_nnum_fmt = snprintf("%s: %s: ", fmt_line, warning);
  err_line_fmt = snprintf("%s: %s: ", fmt_line, error);
  err_eof_fmt = snprintf("%s: %s: ", fmt_eof, error);
  diag_line_fmt = snprintf("%s: ", fmt_line);
  diag_eof_fmt = snprintf("%s: ", fmt_eof);

  msg_format = format;
  init_fmt = 1;
}

/* -----------------------------------------------------------------------------
 * format_filename()
 *
 * Remove double backslashes in Windows filename paths for display
 * ----------------------------------------------------------------------------- */
private static String format_filename(Doh filename) {
  String formatted_filename = NewString(filename);
#if _WIN32
  Replaceall(formatted_filename, "\\\\", "\\");
#endif
  return formatted_filename;
}

/* -----------------------------------------------------------------------------
 * Swig_stringify_with_location()
 *
 * Return a string representation of any DOH object with line and file location
 * information in the appropriate error message format. The string representation
 * is enclosed within [] brackets after the line and file information.
 * ----------------------------------------------------------------------------- */

public static String Swig_stringify_with_location(Doh @object) {
  String str = NewStringEmpty();

  if (init_fmt == 0)
    Swig_error_msg_format(DEFAULT_ERROR_MSG_FORMAT);

  if (@object != null) {
    int line = Getline(@object);
    String formatted_filename = format_filename(Getfile(@object));
    if (line > 0) {
      Printf(str, diag_line_fmt, formatted_filename, line);
    } else {
      Printf(str, diag_eof_fmt, formatted_filename);
    }
    if (Len(@object) == 0) {
      Printf(str, "[EMPTY]");
    } else {
      Printf(str, "[%s]", @object);
    }
    Delete(formatted_filename);
  } else {
    Printf(str, "[NULL]");
  }

  return str;
}

/* -----------------------------------------------------------------------------
 * Swig_diagnostic()
 *
 * Issue a diagnostic message on stdout.
 * ----------------------------------------------------------------------------- */

public static void Swig_diagnostic(Doh filename, int line, string fmt, params object[] ap) {
  String formatted_filename = null;

  if (init_fmt == 0)
    Swig_error_msg_format(DEFAULT_ERROR_MSG_FORMAT);

  formatted_filename = format_filename(filename);
  if (line > 0) {
    Printf(stdout, diag_line_fmt, formatted_filename, line);
  } else {
    Printf(stdout, diag_eof_fmt, formatted_filename);
  }
  vPrintf(stdout, fmt, ap);
  Delete(formatted_filename);
}

}
