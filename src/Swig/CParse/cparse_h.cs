global using static Swig.cparse_h;

namespace Swig;

// The number of '(' and of '{' brackets that the parser has read and not yet seen closed.
public struct BracketDepth {
  public int paren;
  public int brace;
}

public static class cparse_h {
  // SWIG_WARN_NODE_END needs the result.
  public static String SWIG_WARN_NODE_BEGIN(Node node) {
    String wrnfilter = node != null ? Getattr(node, "feature:warnfilter") : null;
    if (wrnfilter != null)
      Swig_warnfilter(wrnfilter, 1);
    return wrnfilter;
  }

  public static void SWIG_WARN_NODE_END(String wrnfilter) {
    if (wrnfilter != null)
      Swig_warnfilter(wrnfilter, 0);
  }
}
