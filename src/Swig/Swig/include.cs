global using static Swig.include_c;

namespace Swig;

/* -----------------------------------------------------------------------------
 * This file is part of SWIG, which is licensed as a whole under version 3
 * (or any later version) of the GNU General Public License. Some additional
 * terms also apply to certain portions of SWIG. The full details of the SWIG
 * license and copyrights can be found in the LICENSE and COPYRIGHT files
 * included with the SWIG source code as distributed by the SWIG developers
 * and at https://www.swig.org/legal.html.
 *
 * include.c
 *
 * The functions in this file are used to manage files in the SWIG library.
 * General purpose functions for opening, including, and retrieving pathnames
 * are provided.
 * ----------------------------------------------------------------------------- */

// REVIEW: fopen, fread, fseek, fclose, assert, SWIG_FILE_DELIMITER and Swig_filebyname are not in src/Swig/DOH. Check their owner and signature.
public static partial class include_c {

private static List directories = null;  /* List of include directories */
private static String lastpath = null;   /* Last file that was included */
private static List pdirectories = null; /* List of pushed directories  */
private static int dopush = 1;         /* Whether to push directories */
private static int file_debug = 0;

/* This functions determine whether to push/pop dirs in the preprocessor */
public static void Swig_set_push_dir(int push) {
  dopush = push;
}

public static int Swig_get_push_dir() {
  return dopush;
}

/* -----------------------------------------------------------------------------
 * Swig_add_directory()
 *
 * Adds a directory to the SWIG search path.
 * ----------------------------------------------------------------------------- */

public static List Swig_add_directory(Doh dirname) {
  String adirname;
  if (directories == null)
    directories = NewList();
  System.Diagnostics.Trace.Assert(directories != null);
  if (dirname != null) {
    adirname = NewString(dirname);
    Append(directories, adirname);
    Delete(adirname);
  }
  return directories;
}

/* -----------------------------------------------------------------------------
 * Swig_push_directory()
 *
 * Inserts a directory at the front of the SWIG search path.  This is used by
 * the preprocessor to grab files in the same directory as other included files.
 * ----------------------------------------------------------------------------- */

public static void Swig_push_directory(Doh dirname) {
  String pdirname;
  if (Swig_get_push_dir() == 0)
    return;
  if (pdirectories == null)
    pdirectories = NewList();
  System.Diagnostics.Trace.Assert(pdirectories != null);
  pdirname = NewString(dirname);
  System.Diagnostics.Trace.Assert(pdirname != null);
  Insert(pdirectories, 0, pdirname);
  Delete(pdirname);
}

/* -----------------------------------------------------------------------------
 * Swig_pop_directory()
 *
 * Pops a directory off the front of the SWIG search path.  This is used by
 * the preprocessor.
 * ----------------------------------------------------------------------------- */

public static void Swig_pop_directory() {
  if (Swig_get_push_dir() == 0)
    return;
  if (pdirectories == null)
    return;
  Delitem(pdirectories, 0);
}

/* -----------------------------------------------------------------------------
 * Swig_last_file()
 *
 * Returns the full pathname of the last file opened.
 * ----------------------------------------------------------------------------- */

public static String Swig_last_file() {
  System.Diagnostics.Trace.Assert(lastpath != null);
  return lastpath;
}

/* -----------------------------------------------------------------------------
 * Swig_search_path_any()
 *
 * Returns a list of the current search paths.
 * ----------------------------------------------------------------------------- */

private static List Swig_search_path_any(int syspath) {
  String filename;
  List slist;
  int i;
  int ilen;

  slist = NewList();
  System.Diagnostics.Trace.Assert(slist != null);
  filename = NewStringEmpty();
  System.Diagnostics.Trace.Assert(filename != null);
  Printf(filename, ".%s", SWIG_FILE_DELIMITER);
  Append(slist, filename);
  Delete(filename);

  /* If there are any pushed directories.  Add them first */
  if (pdirectories != null) {
    ilen = Len(pdirectories);
    for (i = 0; i < ilen; i++) {
      filename = NewString(Getitem(pdirectories, i));
      Append(filename, SWIG_FILE_DELIMITER);
      Append(slist, filename);
      Delete(filename);
    }
  }
  /* Add system directories next */
  ilen = Len(directories);
  for (i = 0; i < ilen; i++) {
    filename = NewString(Getitem(directories, i));
    Append(filename, SWIG_FILE_DELIMITER);
    if (syspath != 0) {
      /* If doing a system include, put the system directories first */
      Insert(slist, i, filename);
    } else {
      /* Otherwise, just put the system directories after the pushed directories (if any) */
      Append(slist, filename);
    }
    Delete(filename);
  }
  return slist;
}

public static List Swig_search_path() {
  return Swig_search_path_any(0);
}

/* -----------------------------------------------------------------------------
 * Swig_open()
 *
 * open a file, optionally looking for it in the include path.  Returns an open
 * FILE * on success.
 * ----------------------------------------------------------------------------- */

private static File Swig_open_file(Doh name, int sysfile, int use_include_path) {
  File f;
  String filename;
  List spath = null;
  string cname;
  int i;
  int ilen;
  int nbytes;
  char[] bom = new char[3];

  if (directories == null)
    directories = NewList();
  System.Diagnostics.Trace.Assert(directories != null);

  cname = Char(name);
  filename = NewString(cname);
  System.Diagnostics.Trace.Assert(filename != null);
  if (file_debug != 0) {
    Printf(stdout, "  Open: %s\n", filename);
  }
  f = NewFile(filename, "r", null);
  if (f == null && use_include_path != 0) {
    spath = Swig_search_path_any(sysfile);
    ilen = Len(spath);
    for (i = 0; i < ilen; i++) {
      Clear(filename);
      Printf(filename, "%s%s", Getitem(spath, i), cname);
      f = NewFile(filename, "r", null);
      if (f != null)
        break;
    }
    Delete(spath);
  }
  if (f != null) {
    Delete(lastpath);
    lastpath = filename;

    /* Skip the UTF-8 BOM if it's present */
    nbytes = Read(f, bom, 3);
    if (nbytes == 3 && bom[0] == (char)0xEF && bom[1] == (char)0xBB && bom[2] == (char)0xBF) {
      /* skip */
    } else {
      Seek(f, 0, SEEK_SET);
    }
  }
  return f;
}

/* Open a file - searching the include paths to find it */
public static File Swig_include_open(Doh name) {
  return Swig_open_file(name, 0, 1);
}

/* Open a file - does not use include paths to find it */
public static File Swig_open(Doh name) {
  return Swig_open_file(name, 0, 0);
}

/* -----------------------------------------------------------------------------
 * Swig_read_file()
 *
 * Reads data from an open FILE * and returns it as a string.
 * ----------------------------------------------------------------------------- */

public static String Swig_read_file(File f) {
  int len;
  char[] buffer = new char[4096];
  String str = NewStringEmpty();

  System.Diagnostics.Trace.Assert(str != null);
  while (true) {
    int c = Read(f, buffer, buffer.Length);
    if (c > 0)
      Write(str, buffer, c);
    if (c < buffer.Length)
      break;
  }
  len = Len(str);
  /* Add a newline if not present on last line -- the preprocessor seems to
   * rely on \n and not EOF terminating lines */
  if (len != 0) {
    string cstr = Char(str);
    if (cstr[len - 1] != '\n') {
      Append(str, "\n");
    }
  }
  return str;
}

/* -----------------------------------------------------------------------------
 * Swig_include()
 *
 * Opens a file and returns it as a string.
 * ----------------------------------------------------------------------------- */

private static String Swig_include_any(Doh name, int sysfile) {
  File f;
  String str;
  String file;

  f = Swig_open_file(name, sysfile, 1);
  if (f == null)
    return null;
  str = Swig_read_file(f);
  Delete(f);
  Seek(str, 0, SEEK_SET);
  file = Copy(Swig_last_file());
  Setfile(str, file);
  Delete(file);
  Setline(str, 1);
  return str;
}

public static String Swig_include(Doh name) {
  return Swig_include_any(name, 0);
}

public static String Swig_include_sys(Doh name) {
  return Swig_include_any(name, 1);
}

/* -----------------------------------------------------------------------------
 * Swig_insert_file()
 *
 * Copies the contents of a file into another file
 * ----------------------------------------------------------------------------- */

public static int Swig_insert_file(Doh filename, File outfile) {
  char[] buffer = new char[4096];
  int nbytes;
  File f = Swig_include_open(filename);

  if (f == null)
    return -1;
  while ((nbytes = Read(f, buffer, 4096)) > 0) {
    Write(outfile, buffer, nbytes);
  }
  Delete(f);
  return 0;
}

/* -----------------------------------------------------------------------------
 * Swig_register_filebyname()
 *
 * Register a "named" file with the core.  Named files can become targets
 * for %insert directives and other SWIG operations.  This function takes
 * the place of the f_header, f_wrapper, f_init, and other global variables
 * in SWIG1.1
 * ----------------------------------------------------------------------------- */

private static Hash named_files = null;

public static void Swig_register_filebyname(Doh filename, File outfile) {
  if (named_files == null)
    named_files = NewHash();
  Setattr(named_files, filename, outfile);
}

/* -----------------------------------------------------------------------------
 * Swig_filebyname()
 *
 * Get a named file
 * ----------------------------------------------------------------------------- */

public static File Swig_filebyname(Doh filename) {
  if (named_files == null)
    return null;
  return Getattr(named_files, filename);
}

/* -----------------------------------------------------------------------------
 * Swig_file_extension()
 *
 * Returns the extension of a file
 * ----------------------------------------------------------------------------- */

public static String Swig_file_extension(Doh filename) {
  String name = Swig_file_filename(filename);
  int c = strrchr(Char(name), '.');
  String extension = c >= 0 ? NewString(Char(name).Substring(c)) : NewString("");
  Delete(name);
  return extension;
}

/* -----------------------------------------------------------------------------
 * Swig_file_basename()
 *
 * Returns the filename with the extension removed.
 * ----------------------------------------------------------------------------- */

public static String Swig_file_basename(Doh filename) {
  String extension = Swig_file_extension(filename);
  String basename = NewStringWithSize(filename, Len(filename) - Len(extension));
  Delete(extension);
  return basename;
}

/* -----------------------------------------------------------------------------
 * Swig_file_filename()
 *
 * Return the file name with any leading path stripped off
 * ----------------------------------------------------------------------------- */

public static String Swig_file_filename(Doh filename) {
  string delim = SWIG_FILE_DELIMITER;
  int c = strrchr(Char(filename), delim[0]);
  return c >= 0 ? NewString(Char(filename).Substring(c + 1)) : NewString(filename);
}

/* -----------------------------------------------------------------------------
 * Swig_file_dirname()
 *
 * Return the name of the directory associated with a file
 * ----------------------------------------------------------------------------- */

public static String Swig_file_dirname(Doh filename) {
  string delim = SWIG_FILE_DELIMITER;
  int c = strrchr(Char(filename), delim[0]);
  return c >= 0 ? NewStringWithSize(filename, c + 1) : NewString("");
}

/*
 * Swig_file_debug()
 */
public static void Swig_file_debug_set() {
  file_debug = 1;
}

}
