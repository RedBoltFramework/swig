namespace Swig;

public struct Define {
  public String val;
  public String stringval;
  public String numval;
  public int type;
  public int unary_arg_type;
  public String qualifier;
  public String refqualifier;
  public String bitfield;
  public Parm throws;
  public String throwf;
  public String nexcept;
  public String final;
  public Node constraint_node;
  public SwigType newtype;
  public int untyped;
  public String idexpr;
  public String unparenthesised;
  public int literal;
  public int literalprefix;
}

public struct YYloc {
  public String filename;
  public int line;
}

public struct Decl {
  public string id;
  public SwigType type;
  public String defarg;
  public String stringdefarg;
  public String numdefarg;
  public ParmList parms;
  public int have_parms;
  public ParmList last_parms;
  public SwigType explicit_object_type;
  public ParmList throws;
  public String throwf;
  public String nexcept;
  public String final;
  public Node constraint_node;
  public int parmonly_array;
  public SwigType qualifier;
  public String refqualifier;
}

public struct YYtmap {
  public String method;
  public Hash kwargs;
}

public struct YYptype {
  public String type;
  public String us;
}

public struct YYautotype {
  public String qualifier;
  public String conceptid;
  public int isdecltypeauto;
}

public struct YYgroup {
  public String text;
  public BracketDepth depth;
}

public struct Literal {
  public String text;
  public int prefix;
  public String widetext;
}

public struct YYpbuilder {
  public Parm parms;
  public Parm last;
}

public struct YYarraydim {
  public String dim;
  public int parmonly;
}

public struct YYnodebuilder {
  public Node node;
  public Node last;
}

// The C union. Each member has its own storage here.
public struct YYSTYPE {
  public string id;
  public List bases;
  public Define dtype;
  public YYloc loc;
  public Decl decl;
  public Parm tparms;
  public YYtmap tmap;
  public YYptype ptype;
  public YYautotype autotype;
  public SwigType type;
  public String str;
  public YYgroup group;
  public Literal literal;
  public Parm p;
  public ParmList pl;
  public int intvalue;
  public int includetype;
  public Node node;
  public YYpbuilder pbuilder;
  public YYarraydim arraydim;
  public YYnodebuilder nodebuilder;
}

// Parser.g.cs holds the tokens. Only parser.cs, cscanner.cs and the parser files import this class, as in C.
public static partial class parser_h {
  public const int LITERAL_NONE = 0;
  public const int LITERAL_STRING = 1;
  public const int LITERAL_CHARACTER = 2;

  public const int INCLUDE_INCLUDE = 0;
  public const int INCLUDE_IMPORT = 1;
}
