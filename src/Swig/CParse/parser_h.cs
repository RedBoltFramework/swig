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

// The tokens have the numbers of the reference build. Only parser.cs and cscanner.cs import this class, as in C.
public static class parser_h {
  public const int YYEMPTY = -2;
  public const int END = 0;
  public const int YYerror = 1;
  public const int YYUNDEF = 2;
  public const int ID = 3;
  public const int HBLOCK = 4;
  public const int POUND = 5;
  public const int STRING = 6;
  public const int WSTRING = 7;
  public const int INCLUDE = 8;
  public const int IMPORT = 9;
  public const int INSERT = 10;
  public const int CHARCONST = 11;
  public const int WCHARCONST = 12;
  public const int NUM_INT = 13;
  public const int NUM_DOUBLE = 14;
  public const int NUM_FLOAT = 15;
  public const int NUM_LONGDOUBLE = 16;
  public const int NUM_UNSIGNED = 17;
  public const int NUM_LONG = 18;
  public const int NUM_ULONG = 19;
  public const int NUM_LONGLONG = 20;
  public const int NUM_ULONGLONG = 21;
  public const int NUM_BOOL = 22;
  public const int TYPEDEF = 23;
  public const int TYPE_INT = 24;
  public const int TYPE_UNSIGNED = 25;
  public const int TYPE_SHORT = 26;
  public const int TYPE_LONG = 27;
  public const int TYPE_FLOAT = 28;
  public const int TYPE_DOUBLE = 29;
  public const int TYPE_CHAR = 30;
  public const int TYPE_WCHAR = 31;
  public const int TYPE_VOID = 32;
  public const int TYPE_SIGNED = 33;
  public const int TYPE_BOOL = 34;
  public const int TYPE_COMPLEX = 35;
  public const int TYPE_NON_ISO_INT8 = 36;
  public const int TYPE_NON_ISO_INT16 = 37;
  public const int TYPE_NON_ISO_INT32 = 38;
  public const int TYPE_NON_ISO_INT64 = 39;
  public const int LPAREN = 40;
  public const int RPAREN = 41;
  public const int COMMA = 42;
  public const int SEMI = 43;
  public const int EXTERN = 44;
  public const int LBRACE = 45;
  public const int RBRACE = 46;
  public const int PERIOD = 47;
  public const int ELLIPSIS = 48;
  public const int CONST_QUAL = 49;
  public const int VOLATILE = 50;
  public const int REGISTER = 51;
  public const int STRUCT = 52;
  public const int UNION = 53;
  public const int EQUAL = 54;
  public const int SIZEOF = 55;
  public const int ALIGNOF = 56;
  public const int MODULE = 57;
  public const int LBRACKET = 58;
  public const int RBRACKET = 59;
  public const int BEGINFILE = 60;
  public const int ENDOFFILE = 61;
  public const int CONSTANT = 62;
  public const int RENAME = 63;
  public const int NAMEWARN = 64;
  public const int EXTEND = 65;
  public const int PRAGMA = 66;
  public const int FEATURE = 67;
  public const int VARARGS = 68;
  public const int ENUM = 69;
  public const int CLASS = 70;
  public const int TYPENAME = 71;
  public const int PRIVATE = 72;
  public const int PUBLIC = 73;
  public const int PROTECTED = 74;
  public const int COLON = 75;
  public const int STATIC = 76;
  public const int VIRTUAL = 77;
  public const int FRIEND = 78;
  public const int THROW = 79;
  public const int CATCH = 80;
  public const int EXPLICIT = 81;
  public const int STATIC_ASSERT = 82;
  public const int CONSTEXPR = 83;
  public const int THREAD_LOCAL = 84;
  public const int DECLTYPE = 85;
  public const int AUTO = 86;
  public const int NOEXCEPT = 87;
  public const int OVERRIDE = 88;
  public const int FINAL = 89;
  public const int CONCEPT = 90;
  public const int REQUIRES = 91;
  public const int THIS = 92;
  public const int ARRAY_QUALIFIER = 93;
  public const int USING = 94;
  public const int NAMESPACE = 95;
  public const int NATIVE = 96;
  public const int INLINE = 97;
  public const int TYPEMAP = 98;
  public const int ECHO = 99;
  public const int APPLY = 100;
  public const int CLEAR = 101;
  public const int SWIGTEMPLATE = 102;
  public const int FRAGMENT = 103;
  public const int WARN = 104;
  public const int LESSTHAN = 105;
  public const int GREATERTHAN = 106;
  public const int DELETE_KW = 107;
  public const int NEW_KW = 108;
  public const int DEFAULT = 109;
  public const int LESSTHANOREQUALTO = 110;
  public const int GREATERTHANOREQUALTO = 111;
  public const int EQUALTO = 112;
  public const int NOTEQUALTO = 113;
  public const int LESSEQUALGREATER = 114;
  public const int ARROW = 115;
  public const int QUESTIONMARK = 116;
  public const int TYPES = 117;
  public const int PARMS = 118;
  public const int NONID = 119;
  public const int DSTAR = 120;
  public const int DCNOT = 121;
  public const int TEMPLATE = 122;
  public const int OPERATOR = 123;
  public const int CONVERSIONOPERATOR = 124;
  public const int PARSETYPE = 125;
  public const int PARSEPARM = 126;
  public const int PARSEPARMS = 127;
  public const int DOXYGENSTRING = 128;
  public const int DOXYGENPOSTSTRING = 129;
  public const int LOR = 130;
  public const int LAND = 131;
  public const int OR = 132;
  public const int XOR = 133;
  public const int AND = 134;
  public const int LSHIFT = 135;
  public const int RSHIFT = 136;
  public const int PLUS = 137;
  public const int MINUS = 138;
  public const int STAR = 139;
  public const int SLASH = 140;
  public const int MODULO = 141;
  public const int UMINUS = 142;
  public const int NOT = 143;
  public const int LNOT = 144;
  public const int CAST = 145;
  public const int NO_NEW_INITIALIZER = 146;
  public const int EXPR_TYPE = 147;
  public const int NAME_AS_TYPE = 148;
  public const int DCOLON = 149;

  public const int LITERAL_NONE = 0;
  public const int LITERAL_STRING = 1;
  public const int LITERAL_CHARACTER = 2;

  public const int INCLUDE_INCLUDE = 0;
  public const int INCLUDE_IMPORT = 1;
}
