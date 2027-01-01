// The option -msstyle: braces, indentation, literals, comments and doc comments.
%module format

%pragma(csharp) modulecode=%{
  public static string Literals(int x) {
    // a { brace } in a comment
#region it's {
    // voilà
#endregion
    /* {
     * } */
    string a = "{ \\" }"; char b = '{'; string c = @"{
   "" }
}"; string d = $"{{ {x} {"}"} }}"; string e = """
    { " }
    """;
    string f = $"""
      {x} {"{"}
    """;
    switch (x) { case 0: x++; break; default: { break; } }
    if (x > 0 &&
        x < 2) { x++; } else { x--; }
    var g = new int[] { 1, 2 };
#if DEBUG
    do { x++; } while (x < 0);
#endif
    return a + b + c + d + e + f + g.Length;
  }

  public int P { get; set; } public void E() { }
%}

%inline %{
/// \brief A point with <x> & "y".
///
/// Second paragraph.
struct Point {
  int x = 1; ///< the x value
};

enum Kind {
  KindA, ///< first
  KindB = /**< dropped: the grammar has no place for it */
      2,
};

/**
 * Adds a < b && c.
 *
 * More text, voilà
 * @param a the first
 * @return the sum
 * @see Point, Kind
 */
inline int add(int a) { return a; }
%}
