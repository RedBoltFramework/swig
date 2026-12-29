global using static Swig.utils_cxx;

namespace Swig;

/* -----------------------------------------------------------------------------
 * This file is part of SWIG, which is licensed as a whole under version 3
 * (or any later version) of the GNU General Public License. Some additional
 * terms also apply to certain portions of SWIG. The full details of the SWIG
 * license and copyrights can be found in the LICENSE and COPYRIGHT files
 * included with the SWIG source code as distributed by the SWIG developers
 * and at https://www.swig.org/legal.html.
 *
 * utils.cxx
 *
 * Various utility functions.
 * ----------------------------------------------------------------------------- */

public static partial class utils_cxx {

  /* -----------------------------------------------------------------------------
   * is_non_negative_integer()
   *
   * Checks that a typemap attribute value is written as a non-negative integer.
   * GetInt() uses atoi(), which quietly turns anything unparseable into zero, so a
   * value has to be checked with this before being read with GetInt().
   * ----------------------------------------------------------------------------- */

  public static bool is_non_negative_integer(String value) {
    string c = value != null ? Char(value) : null;
    if (c == null || c.Length == 0)
      return false;
    for (int i = 0; i < c.Length; i++) {
      if ((c[i] < '0') || (c[i] > '9'))
        return false;
    }
    return true;
  }

  public static bool is_public(Node n) {
    String access = Getattr(n, "access");
    return access == null || Cmp(access, "public") == 0;
  }

  public static bool is_private(Node n) {
    String access = Getattr(n, "access");
    return access != null && Cmp(access, "private") == 0;
  }

  public static bool is_protected(Node n) {
    String access = Getattr(n, "access");
    return access != null && Cmp(access, "protected") == 0;
  }

  private static bool is_member_director_helper(Node parentnode, Node member) {
    bool parent_nodirector = GetFlag(parentnode, "feature:nodirector");
    if (parent_nodirector)
      return false;
    bool parent_director = Swig_director_mode() && GetFlag(parentnode, "feature:director");
    bool cdecl_director = parent_director || GetFlag(member, "feature:director");
    bool cdecl_nodirector = GetFlag(member, "feature:nodirector");
    return cdecl_director && !cdecl_nodirector && !GetFlag(member, "feature:extend");
  }

  public static bool is_member_director(Node parentnode, Node member) {
    if (parentnode != null && checkAttribute(member, "storage", "virtual")) {
      return is_member_director_helper(parentnode, member);
    } else {
      return false;
    }
  }

  public static bool is_member_director(Node member) {
    return is_member_director(Getattr(member, "parentNode"), member);
  }

  // Identifies the additional protected members that are generated when the allprotected option is used.
  // This does not include protected virtual methods as they are turned on with the dirprot option.
  public static bool is_non_virtual_protected_access(Node n) {
    bool result = false;
    if (Swig_director_mode() && Swig_director_protected_mode() && Swig_all_protected_mode() && is_protected(n) && !checkAttribute(n, "storage", "virtual")) {
      Node parentNode = Getattr(n, "parentNode");
      // When vtable is empty, the director class does not get emitted, so a check for an empty vtable should be done.
      // However, vtable is set in Language and so is not yet set when methods in Typepass call clean_overloaded()
      // which calls is_non_virtual_protected_access. So commented out below.
      // Moving the director vtable creation into Typepass should solve this problem.
      if (is_member_director_helper(parentNode, n) /* && Getattr(parentNode, "vtable")*/)
        result = true;
    }
    return result;
  }

  /* -----------------------------------------------------------------------------
   * clean_overloaded()
   *
   * Clean overloaded list.  Removes templates, ignored, and errors.
   * ----------------------------------------------------------------------------- */

  public static void clean_overloaded(Node n) {
    Node nn = Getattr(n, "sym:overloaded");
    Node first = null;
    while (nn != null) {
      String ntype = nodeType(nn);
      if ((GetFlag(nn, "feature:ignore")) || (Getattr(nn, "error") != null) || (Strcmp(ntype, "template") == 0) ||
          ((Strcmp(ntype, "cdecl") == 0) && is_protected(nn) && !is_member_director(nn) && !is_non_virtual_protected_access(n))) {
        /* Remove from overloaded list */
        Node ps = Getattr(nn, "sym:previousSibling");
        Node ns = Getattr(nn, "sym:nextSibling");
        if (ps != null) {
          Setattr(ps, "sym:nextSibling", ns);
        }
        if (ns != null) {
          Setattr(ns, "sym:previousSibling", ps);
        }
        Delattr(nn, "sym:previousSibling");
        Delattr(nn, "sym:nextSibling");
        Delattr(nn, "sym:overloaded");
        Delattr(nn, "sym:overname");
        nn = ns;
        continue;
      } else {
        if (first == null)
          first = nn;
        Setattr(nn, "sym:overloaded", first);
      }
      nn = Getattr(nn, "sym:nextSibling");
    }
    if (first == null || (first != null && Getattr(first, "sym:nextSibling") == null)) {
      if (Getattr(n, "sym:overloaded") != null)
        Delattr(n, "sym:overloaded");
    }

    Swig_symbol_fix_overname(Getattr(n, "sym:overloaded"));
  }

  /* -----------------------------------------------------------------------------
   * Swig_set_max_hash_expand()
   *
   * Controls how many Hash objects are displayed when displaying nested Hash objects.
   * Makes DohSetMaxHashExpand an externally callable function (for debugger).
   * ----------------------------------------------------------------------------- */

  public static void Swig_set_max_hash_expand(int count) {
    SetMaxHashExpand(count);
  }

  // C has an 'extern "C"' block here. C# has no such block, so the functions are plain static members.

  /* -----------------------------------------------------------------------------
   * Swig_get_max_hash_expand()
   *
   * Returns how many Hash objects are displayed when displaying nested Hash objects.
   * Makes DohGetMaxHashExpand an externally callable function (for debugger).
   * ----------------------------------------------------------------------------- */

  public static int Swig_get_max_hash_expand() {
    return GetMaxHashExpand();
  }

  /* -----------------------------------------------------------------------------
   * Swig_to_doh_string()
   *
   * DOH version of Swig_to_string()
   * ----------------------------------------------------------------------------- */

  private static String Swig_to_doh_string(Doh @object, int count) {
    int old_count = Swig_get_max_hash_expand();
    if (count >= 0)
      Swig_set_max_hash_expand(count);

    String debug_string = @object != null ? NewStringf("%s", @object) : NewString("NULL");

    Swig_set_max_hash_expand(old_count);
    return debug_string;
  }

  /* -----------------------------------------------------------------------------
   * Swig_to_doh_string_with_location()
   *
   * DOH version of Swig_to_string_with_location()
   * ----------------------------------------------------------------------------- */

  private static String Swig_to_doh_string_with_location(Doh @object, int count) {
    int old_count = Swig_get_max_hash_expand();
    if (count >= 0)
      Swig_set_max_hash_expand(count);

    String debug_string = Swig_stringify_with_location(@object);

    Swig_set_max_hash_expand(old_count);
    return debug_string;
  }

  /* -----------------------------------------------------------------------------
   * Swig_to_string()
   *
   * Swig debug - return C string representation of any DOH type.
   * Nested Hash types expand count is value of Swig_get_max_hash_expand when count<0
   * Note: leaks memory.
   * ----------------------------------------------------------------------------- */

  public static string Swig_to_string(Doh @object, int count = -1) {
    return Char(Swig_to_doh_string(@object, count));
  }

  /* -----------------------------------------------------------------------------
   * Swig_to_string_with_location()
   *
   * Swig debug - return C string representation of any DOH type, within [] brackets
   * for Hash and List types, prefixed by line and file information.
   * Nested Hash types expand count is value of Swig_get_max_hash_expand when count<0
   * Note: leaks memory.
   * ----------------------------------------------------------------------------- */

  public static string Swig_to_string_with_location(Doh @object, int count = -1) {
    return Char(Swig_to_doh_string_with_location(@object, count));
  }

  /* -----------------------------------------------------------------------------
   * Swig_print()
   *
   * Swig debug - display string representation of any DOH type.
   * Nested Hash types expand count is value of Swig_get_max_hash_expand when count<0
   * ----------------------------------------------------------------------------- */

  public static void Swig_print(Doh @object, int count = -1) {
    String output = Swig_to_doh_string(@object, count);
    Printf(stdout, "%s\n", output);
    Delete(output);
  }

  /* -----------------------------------------------------------------------------
   * Swig_to_string_with_location()
   *
   * Swig debug - display string representation of any DOH type, within [] brackets
   * for Hash and List types, prefixed by line and file information.
   * Nested Hash types expand count is value of Swig_get_max_hash_expand when count<0
   * ----------------------------------------------------------------------------- */

  public static void Swig_print_with_location(Doh @object, int count = -1) {
    String output = Swig_to_doh_string_with_location(@object, count);
    Printf(stdout, "%s\n", output);
    Delete(output);
  }
}
