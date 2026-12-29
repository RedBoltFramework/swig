global using static Swig.swigtree_h;

namespace Swig;

public static class swigtree_h {
  public static Doh nodeType(Node x) => Getattr(x, "nodeType");
  public static Doh parentNode(Node x) => Getattr(x, "parentNode");
  public static Doh previousSibling(Node x) => Getattr(x, "previousSibling");
  public static Doh nextSibling(Node x) => Getattr(x, "nextSibling");
  public static Doh firstChild(Node x) => Getattr(x, "firstChild");
  public static Doh lastChild(Node x) => Getattr(x, "lastChild");

  public static int set_nodeType(Node x, Doh v) => Setattr(x, "nodeType", v);
  public static int set_parentNode(Node x, Doh v) => Setattr(x, "parentNode", v);
  public static int set_previousSibling(Node x, Doh v) => Setattr(x, "previousSibling", v);
  public static int set_nextSibling(Node x, Doh v) => Setattr(x, "nextSibling", v);
  public static int set_firstChild(Node x, Doh v) => Setattr(x, "firstChild", v);
  public static int set_lastChild(Node x, Doh v) => Setattr(x, "lastChild", v);
}
