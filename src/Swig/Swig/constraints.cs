global using static Swig.constraints_c;

namespace Swig;

public static partial class constraints_c {
  public static Node Constraint_new_atom(Doh kind) => throw new NotImplementedException("Constraint_new_atom");
  public static Node Constraint_new_op(Doh op) => throw new NotImplementedException("Constraint_new_op");
  public static Node Constraint_new_requires_expression() => throw new NotImplementedException("Constraint_new_requires_expression");
  public static Node Constraint_new_requirement(Doh kind) => throw new NotImplementedException("Constraint_new_requirement");
  public static Node Constraint_combine(Doh op, Node lhs, Node rhs) => throw new NotImplementedException("Constraint_combine");
  public static String Constraint_str(Node n) => throw new NotImplementedException("Constraint_str");
  public static String Constraint_signature_str(Node n) => throw new NotImplementedException("Constraint_signature_str");
  public static bool Constraint_signatures_equal(Node a, Node b) => throw new NotImplementedException("Constraint_signatures_equal");
  public static bool Constraint_has_any(Node n) => throw new NotImplementedException("Constraint_has_any");
  public static bool Constraint_differently_constrained(Node a, Node b) => throw new NotImplementedException("Constraint_differently_constrained");
  public static String Constraint_display_str(Node n) => throw new NotImplementedException("Constraint_display_str");
  public static String Constraint_match_str(Node constraint, ParmList templateparms) => throw new NotImplementedException("Constraint_match_str");
}
