/* -----------------------------------------------------------------------------
 * This file is part of SWIG, which is licensed as a whole under version 3
 * (or any later version) of the GNU General Public License. Some additional
 * terms also apply to certain portions of SWIG. The full details of the SWIG
 * license and copyrights can be found in the LICENSE and COPYRIGHT files
 * included with the SWIG source code as distributed by the SWIG developers
 * and at https://www.swig.org/legal.html.
 *
 * parser.y
 *
 * Bison parser for SWIG.   The grammar is a somewhat broken subset of C/C++.
 * This file is a bit of a mess and probably needs to be rewritten at
 * some point.  Beware.
 * ----------------------------------------------------------------------------- */

%require "3.5"

/* There are a small number of known shift-reduce conflicts in this file, fail
   compilation if any more are introduced.

   Please don't increase the number of the conflicts if at all possible. And if
   you really have no choice but to do it, make sure you clearly document each
   new conflict in this file.
 */
%expect 7

/* Make the internal token numbers the same as the external token numbers
 * which saves Bison generating a lookup table to map between them, giving
 * a smaller and faster generated parser.
 */
%define api.token.raw


%union {
  const char  *id;
  List  *bases;
  struct Define {
    // The value of the expression as C/C++ code.
    String *val;
    // If type is a string or char type, this is the actual value of that
    // string or char type as a String (in cases where SWIG can determine
    // it - currently that means for literals).  This is useful in cases where
    // we want to emit a string or character literal in the target language -
    // we could just try emitting the C/C++ code for the literal, but that
    // won't always be correct in most target languages.
    //
    // SWIG's scanner reads the string or character literal in the source code
    // and interprets quoting and escape sequences.  Concatenation of adjacent
    // string literals is currently handled here in the parser (though
    // technically it should happen before parsing).
    //
    // stringval holds the actual value of the string (from the scanner,
    // taking into account concatenation of adjacent string literals).
    // Then val is created by escaping stringval using SWIG's %(escape)s
    // Printf specification, and adding the appropriate quotes (and
    // an L-prefix for wide literals).  So val is also a C/C++ source
    // representation of the string, but may not be the same representation
    // as in the source code (it should be equivalent though).
    //
    // Some examples:
    //
    // C/C++ source  stringval   val       Notes
    // ------------- ----------- --------- -------
    // "bar"         bar         "bar"
    // "b\x61r"      bar         "bar"
    // "b\141r"      bar         "bar"
    // "b" "ar"      bar         "bar"
    // u8"bar"       bar         "bar"     C++11
    // R"bar"        bar         "bar"     C++11
    // "\228\22"     "8"         "\"8\""
    // "\\\"\'"      \"'         "\\\"\'"
    // R"(\"')"      \"'         "\\\"\'"  C++11
    // L"bar"        bar         L"bar"
    // L"b" L"ar"    bar         L"bar"
    // L"b" "ar"     bar         L"bar"    C++11
    // "b" L"ar"     bar         L"bar"    C++11
    // 'x'           x           'x'
    // '\"'          "           '\"'
    // '\42'         "           '\"'
    // '\042'        "           '\"'
    // '\x22'        "           '\"'
    //
    // Zero bytes are allowed in stringval (DOH's String can hold a string
    // with embedded zero bytes), but handling may currently be buggy in
    // places.
    String *stringval;
    // If type is an integer or boolean type, this is the actual value of that
    // type as a base 10 integer in a String (in cases where SWIG can determine
    // this value - currently that means for literals).  This is useful in
    // cases where we want to emit an integer or boolean literal in the target
    // language - we could just try emitting the C/C++ code for the literal,
    // but that won't always be correct in most target languages.
    //
    // SWIG doesn't attempt to evaluate constant expressions, except that it
    // can handle unary - (because a negative integer literal is actually
    // syntactically unary minus applied to a positive integer literal),
    // unary + (for consistency with unary -) and parentheses (because
    // literals in #define are often in parentheses).  These operators are
    // handled in the parser so whitespace is also handled within such
    // expressions.
    //
    // Some examples:
    //
    // C/C++ source  numval      val       Notes
    // ------------- ----------- --------- -------
    // 123           123         123
    // 0x7b          123         0x7b
    // 0x7B          123         0x7B
    // 0173          123         0173
    // 0b1111011     123         0b1111011 C++14
    // -10           -10         -10	   numval not set for unsigned type
    // -0x00a        -10         -0x00a    numval not set for unsigned type
    // -012          -10         -012      numval not set for unsigned type
    // -0b1010       -10         -0b1010   C++14; numval not set for unsigned
    // (42)          42          (42)
    // +42           42          +42
    // +(42)         42          +(42)
    // -(42)         -42         -(42)     numval not set for unsigned type
    // (-(42))       -42         (-(42))   numval not set for unsigned type
    // false         0           false
    // (false)       0           (false)
    // true          1           true
    // (true)        1           (true)
    String *numval;
    int     type;
    /* The type code for the argument when the top level operator is unary.
     * This is useful because our grammar parses cases such as (7)*6 as a
     * cast applied to an unary operator.
     */
    int	    unary_arg_type;
    String *qualifier;
    String *refqualifier;
    String *bitfield;
    Parm   *throws;
    String *throwf;
    String *nexcept;
    String *final;
    /* C++20 trailing requires-clause attached to this declaration's qualifiers, as a structured constraint subtree. */
    Node *constraint_node;
    /* The expression's type where the grammar works out one the T_* code in 'type' cannot describe, such as a
     * new-expression's pointer type; 'untyped' says there is none to deduce, as for the address of an overloaded function. */
    SwigType *newtype;
    short untyped;
    /* The expression's form, which its value text does not reliably show: 'idexpr' is the name of an id-expression and
     * 'literal' the kind of a string or character literal, parenthesised or not, with 'literalprefix' its SWIG_LITERAL_*
     * prefix, and 'unparenthesised' is the text inside parentheses enclosing all of it.  See clear_expression_form(). */
    String *idexpr;
    String *unparenthesised;
    enum { LITERAL_NONE, LITERAL_STRING, LITERAL_CHARACTER } literal;
    int literalprefix;
  } dtype;
  struct {
    String *filename;
    int   line;
  } loc;
  struct Decl {
    char      *id;
    SwigType  *type;
    String    *defarg;
    String    *stringdefarg;
    String    *numdefarg;
    ParmList  *parms;
    short      have_parms;
    /* The parameters of the function declarator written last, which is not the one parms has when there is another
     * before it, as for the list of locals after the typemap pattern 'int (*)(int)' in:
     *   %typemap(in) int (*)(int) (int temp) "..."  */
    ParmList  *last_parms;
    /* The type of the C++23 explicit object parameter, that is a leading 'this' parameter on the function declarator,
     * or 0 when there is none.  The type is what carries the value category of the object. */
    SwigType  *explicit_object_type;
    ParmList  *throws;
    String    *throwf;
    String    *nexcept;
    String    *final;
    /* C++20 trailing requires-clause on a constructor. */
    Node      *constraint_node;
    /* SWIG_ARRAY_* bits for C99 syntax in the declarator's array brackets that only a function parameter can have. */
    int        parmonly_array;
    /* The cv-qualifier and ref-qualifier, or 0, of a member function returning a pointer or reference to a function,
     * which are written inside the declarator's parentheses:
     *   int (*f() const)(int);
     * The type member already has them. They are kept for what else c_decl does with the qualifiers of a member
     * function. An exception specification written there is kept in throws, throwf and nexcept. In ctor_end, they
     * are the qualifiers of a function whose name is in parentheses, see parenthesised_name_function_end(). */
    SwigType  *qualifier;
    String    *refqualifier;
  } decl;
  Parm         *tparms;
  struct {
    String     *method;
    Hash       *kwargs;
  } tmap;
  struct {
    String     *type;
    String     *us;
  } ptype;
  struct {
    /* An 'auto' placeholder, optionally cv-qualified and type-constrained, e.g. 'const Numeric auto'.
     * 'isdecltypeauto' marks the C++14 'decltype(auto)' spelling, which takes neither a cv-qualifier
     * nor a type-constraint. */
    String     *qualifier;
    String     *conceptid;
    int         isdecltypeauto;
  } autotype;
  SwigType     *type;
  String       *str;
  /* The opening bracket of a group the grammar parses: the raw text of the group, brackets included, and the bracket
   * depth outside it, for skip_to_bracket_depth() to recover from a syntax error inside the group. */
  struct {
    String     *text;
    struct BracketDepth depth;
  } group;
  /* A string or character literal: its decoded text, its encoding prefix, a SWIG_LITERAL_* value, and for an ordinary
   * string literal, its text as a wide literal, from Scanner_literal_wide_text(), or 0 if that is the same. */
  struct Literal {
    String     *text;
    int         prefix;
    String     *widetext;
  } literal;
  Parm         *p;
  ParmList     *pl;
  int           intvalue;
  enum { INCLUDE_INCLUDE, INCLUDE_IMPORT } includetype;
  Node         *node;
  struct {
    Parm       *parms;
    Parm       *last;
  } pbuilder;
  /* The contents of an array declarator's brackets: the size ("" if there is none) and the SWIG_ARRAY_* bits. */
  struct {
    String     *dim;
    int         parmonly;
  } arraydim;
  struct {
    Node       *node;
    Node       *last;
  } nodebuilder;
};

/* Define special token END for end of input. */
%token END 0

%token <id> ID
%token <str> HBLOCK
%token <id> POUND 
%token <literal> STRING WSTRING
%token INCLUDE IMPORT INSERT
%token <literal> CHARCONST WCHARCONST
%token <dtype> NUM_INT NUM_DOUBLE NUM_FLOAT NUM_LONGDOUBLE NUM_UNSIGNED NUM_LONG NUM_ULONG NUM_LONGLONG NUM_ULONGLONG NUM_BOOL
%token TYPEDEF
%token <type> TYPE_INT TYPE_UNSIGNED TYPE_SHORT TYPE_LONG TYPE_FLOAT TYPE_DOUBLE TYPE_CHAR TYPE_WCHAR TYPE_VOID TYPE_SIGNED TYPE_BOOL TYPE_COMPLEX TYPE_NON_ISO_INT8 TYPE_NON_ISO_INT16 TYPE_NON_ISO_INT32 TYPE_NON_ISO_INT64
%token LPAREN RPAREN COMMA SEMI EXTERN LBRACE RBRACE PERIOD ELLIPSIS
%token CONST_QUAL VOLATILE REGISTER STRUCT UNION EQUAL SIZEOF ALIGNOF MODULE LBRACKET RBRACKET
%token BEGINFILE ENDOFFILE
%token CONSTANT
%token RENAME NAMEWARN EXTEND PRAGMA FEATURE VARARGS
%token ENUM
%token CLASS TYPENAME PRIVATE PUBLIC PROTECTED COLON STATIC VIRTUAL FRIEND THROW CATCH EXPLICIT
%token STATIC_ASSERT CONSTEXPR THREAD_LOCAL DECLTYPE AUTO NOEXCEPT /* C++11 keywords */
%token OVERRIDE FINAL /* C++11 identifiers with special meaning */
%token CONCEPT REQUIRES /* C++20 keywords */
%token THIS /* C++ keyword, for the C++23 explicit object parameter and for 'this' in an expression */
%token ARRAY_QUALIFIER /* C99 'static' or type qualifier at the start of an array declarator's brackets */
%token USING
%token NAMESPACE
%token NATIVE INLINE
%token <loc> TYPEMAP
%token ECHO APPLY CLEAR SWIGTEMPLATE FRAGMENT
%token WARN 
%token LESSTHAN GREATERTHAN DELETE_KW NEW_KW DEFAULT
%token LESSTHANOREQUALTO GREATERTHANOREQUALTO EQUALTO NOTEQUALTO LESSEQUALGREATER
%token ARROW
%token QUESTIONMARK
%token TYPES PARMS
%token NONID DSTAR DCNOT
%token TEMPLATE
%token <str> OPERATOR
%token <str> CONVERSIONOPERATOR
%token PARSETYPE PARSEPARM PARSEPARMS

%token <str> DOXYGENSTRING
%token <str> DOXYGENPOSTSTRING

%left  QUESTIONMARK
%left  LOR
%left  LAND
%left  OR
%left  XOR
%left  AND
%left  EQUALTO NOTEQUALTO
/* We don't currently allow < and > in any context where the associativity or
 * precedence matters and Bison warns about that.
 */
%left  /* GREATERTHAN LESSTHAN */ GREATERTHANOREQUALTO LESSTHANOREQUALTO
%left  LESSEQUALGREATER
%left  LSHIFT RSHIFT
%left  PLUS MINUS
%left  STAR SLASH MODULO
%precedence UMINUS NOT LNOT CAST
/* A '{' after the type-id of a new-expression is its braced initialiser, as in 'new int{5}', rather than a '{' after
   the declaration the new-expression initialises, so the empty initialiser gives way to it. */
%precedence NO_NEW_INITIALIZER
/* A '{' after a type in an expression is a functional cast such as 'Pt{1, 2}', so the type gives way to it.  After a
   C++20 bit-field width, as in 'int x : W {5};', the initialiser is then read into the width, which SWIG keeps as text. */
%precedence EXPR_TYPE
%precedence LBRACE
/* A '[' after a name starting a template argument, as in 'X<T[3]>', begins the array declarator of a type-id rather than
   a subscript: C++ resolves an ambiguity between a type-id and an expression to the type-id, and the grammar cannot tell
   whether the name is a type. */
%precedence LBRACKET
%precedence NAME_AS_TYPE
/* The '=' after 'class T' or 'typename T' in a template parameter list starts the type-id default of a type template
   parameter, see templateparameter, so the 'T' is not reduced as the name of a type for a parameter of type 'class T'. */
%precedence EQUAL
%token DCOLON

%type <node>     program interface declaration swig_directive ;

/* SWIG directives */
%type <node>     extend_directive apply_directive clear_directive constant_directive ;
%type <node>     echo_directive fragment_directive include_directive inline_directive ;
%type <node>     insert_directive module_directive native_directive ;
%type <node>     pragma_directive rename_directive feature_directive varargs_directive typemap_directive ;
%type <node>     types_directive template_directive warn_directive ;

/* C declarations */
%type <node>     c_declaration c_decl c_decl_tail c_decl_list_tail auto_decl_tail c_enum_decl c_enum_forward_decl c_constructor_decl deduction_guide;
%type <type>     c_enum_inherit;
%type <node>     enumlist enumlist_item edecl_with_dox edecl;
%type <id>       c_enum_key;

/* C++ declarations */
%type <node>     cpp_declaration cpp_class_decl cpp_forward_class_decl cpp_template_decl;
%type <node>     cpp_members cpp_member cpp_member_no_dox;
%type <nodebuilder> cpp_members_builder;
%type <node>     cpp_constructor_decl cpp_destructor_decl cpp_protection_decl cpp_conversion_operator cpp_static_assert cpp_concept_decl;
%type <node>     cpp_swig_directive cpp_template_possible cpp_opt_declarators ;
%type <node>     cpp_using_decl cpp_namespace_decl cpp_catch_decl cpp_lambda_decl;
%type <node>     kwargs options;
%type <nodebuilder> kwargs_builder;

/* Misc */
%type <id>       identifier;
%type <dtype>    initializer cpp_const exception_specification cv_ref_qualifier qualifiers_exception_specification;
%type <dtype>    exception_specification_no_virt_specifier function_qualifiers;
%type <str>      storage_class;
%type <intvalue> storage_class_raw storage_class_list;
%type <pl>       parms fn_parms rawparms varargs_parms ;
%type <p>        parm_no_dox parm valparm valparms;
%type <pbuilder> valparms_builder;
%type <p>        typemap_parm tm_list;
%type <pbuilder> tm_list_builder;
%type <p>        templateparameter ;
%type <type>     templcpptype cpptype;
%type            classkey classkeyopt;
%type <id>       access_specifier;
%type <node>     base_specifier;
%type <intvalue> variadic_opt;
%type <type>     type rawtype qualified_type type_right keyword_type anon_bitfield_type decltype cpp_alternate_rettype explicit_instantiation_rettype trailing_rettype;
%type <type>     array_type_id array_element_type type_id type_id_default;
%type <group>    decltype_prefix;
%type <type>     conversion_declarator;
%type <str>      structured_binding_names;
%type <bases>    base_list inherit raw_inherit;
%type <dtype>    definetype def_args etype default_delete deleted_definition explicit_default;
%type <dtype>    new_expression new_expression_head auto_initializer;
%type <type>     new_type_id new_array_declarator;
%type <str>      new_keyword new_placement new_initializer_opt new_auto_holder;
%type <group>    new_auto_lparen new_auto_lbrace;
%type            deleted_reason;
%type <dtype>    expr exprnum exprstring exprsimple exprcompound valexpr exprmem sizeof_paren;
%type <id>       ename ;
%type <str>      less_valparms_greater;
%type <str>      type_qualifier;
%type <arraydim> array_dimension;
%type <intvalue> array_qualifiers_opt;
%type <autotype> auto_type_holder;
%type <str>      ref_qualifier;
%type <node>     requires_clause_opt;
%type <node>     constraint concept_constraint constraint_or constraint_and constraint_primary;
%type <node>     requires_expression requirement_body;
%type <pl>       requirement_parameter_list_opt;
%type <id>       type_qualifier_raw;
%type <id>       idstring idstringopt;
%type <id>       pragma_lang;
%type <str>      pragma_arg;
%type <includetype> includetype;
%type <type>     pointer primitive_type type_id_pointer;
%type <decl>     declarator direct_declarator notso_direct_declarator parameter_declarator plain_declarator;
%type <decl>     qualified_direct_declarator qualified_notso_direct_declarator;
%type <decl>     qualified_function_declarator qualified_declarator;
%type <decl>     abstract_declarator abstract_declarator_no_memberpointer direct_abstract_declarator qualified_direct_abstract_declarator ctor_end;
%type <tmap>     typemap_type;
%type <str>      idcolon idcolontail idcolonnt idcolontailnt idtemplate idtemplatetemplate stringbrace stringbracesemi;
%type <str>      using_conversion using_scope;
%type <str>      string stringnum;
%type <literal>  string_literal wstring;
%type <tparms>   template_parms;
%type <pbuilder> template_parms_builder;
%type <dtype>    cpp_vend;
%type <intvalue> rename_namewarn;
%type <ptype>    type_specifier primitive_type_list ;
%type <node>     fname stringtype;
%type <node>     featattr;
%type            lambda_introducer lambda_body lambda_parms lambda_template lambda_tail;
%type <str>      virt_specifier_seq virt_specifier_seq_opt;
%type <str>      class_virt_specifier_opt;


%%

/* ======================================================================
 *                          High-level Interface file
 *
 * An interface is just a sequence of declarations which may be SWIG directives
 * or normal C declarations.
 * ====================================================================== */

program        :  interface { throw new NotImplementedException("parser.y:3880"); }
               | PARSETYPE parm END { throw new NotImplementedException("parser.y:3892"); }
               | PARSETYPE error { throw new NotImplementedException("parser.y:3896"); }
               | PARSEPARM parm END { throw new NotImplementedException("parser.y:3899"); }
               | PARSEPARM error { throw new NotImplementedException("parser.y:3902"); }
               | PARSEPARMS LPAREN parms RPAREN END { throw new NotImplementedException("parser.y:3905"); }
               | PARSEPARMS error { throw new NotImplementedException("parser.y:3909"); }
               ;

interface      : interface[in] declaration { throw new NotImplementedException("parser.y:3914"); }
               | interface[in] DOXYGENSTRING { throw new NotImplementedException("parser.y:3923"); }
               | interface[in] DOXYGENPOSTSTRING { throw new NotImplementedException("parser.y:3928"); }
               | %empty { throw new NotImplementedException("parser.y:3937"); }
               ;

declaration    : swig_directive
               | c_declaration
               | cpp_declaration
               | SEMI { throw new NotImplementedException("parser.y:3945"); }
               | error { throw new NotImplementedException("parser.y:3946"); }
/* Out of class constructor/destructor declarations */
               | c_constructor_decl { throw new NotImplementedException("parser.y:3955"); }              

/* Out of class conversion operator.  For example:
     inline A::operator char *() const { ... }.

   This is nearly impossible to parse normally.  We just let the
   first part generate a syntax error and then resynchronize on the
   CONVERSIONOPERATOR token---discarding the rest of the definition. Ugh.

 */

               | error CONVERSIONOPERATOR { throw new NotImplementedException("parser.y:3972"); }
               ;

/* ======================================================================
 *                           SWIG DIRECTIVES 
 * ====================================================================== */
  
swig_directive : extend_directive
               | apply_directive
 	       | clear_directive
               | constant_directive
               | echo_directive
               | fragment_directive
               | include_directive
               | inline_directive
               | insert_directive
               | module_directive
               | native_directive
               | pragma_directive
               | rename_directive
               | feature_directive
               | varargs_directive
               | typemap_directive
               | types_directive
               | template_directive
               | warn_directive
               ;

/* ------------------------------------------------------------
   %extend classname { ... } 
   ------------------------------------------------------------ */

extend_directive : EXTEND options classkeyopt idcolon LBRACE { throw new NotImplementedException("parser.y:4008"); } cpp_members RBRACE { throw new NotImplementedException("parser.y:4048"); }
             ;

/* ------------------------------------------------------------
   %apply
   ------------------------------------------------------------ */

apply_directive : APPLY typemap_parm LBRACE tm_list RBRACE { throw new NotImplementedException("parser.y:4090"); };

/* ------------------------------------------------------------
   %clear
   ------------------------------------------------------------ */

clear_directive : CLEAR tm_list SEMI { throw new NotImplementedException("parser.y:4100"); }
               ;

/* ------------------------------------------------------------
   %constant name = value;
   %constant type name = value;

   Note: Source/Preprocessor/cpp.c injects `%constant X = Y;` for
   each `#define X Y` so that's handled here too.
   ------------------------------------------------------------ */

constant_directive :  CONSTANT identifier EQUAL definetype SEMI { throw new NotImplementedException("parser.y:4114"); }
               | CONSTANT type declarator def_args SEMI { throw new NotImplementedException("parser.y:4132"); }
	       /* Member function pointers with qualifiers. eg.
	         %constant short (Funcs::*pmf)(bool) const = &Funcs::F; */
               | CONSTANT type direct_declarator LPAREN fn_parms RPAREN cv_ref_qualifier def_args SEMI { throw new NotImplementedException("parser.y:4151"); }
               | CONSTANT error SEMI { throw new NotImplementedException("parser.y:4171"); }
	       | CONSTANT error END { throw new NotImplementedException("parser.y:4175"); }
               ;

/* ------------------------------------------------------------
   %echo "text"
   %echo %{ ... %}
   ------------------------------------------------------------ */

echo_directive : ECHO HBLOCK { throw new NotImplementedException("parser.y:4186"); }
               | ECHO string { throw new NotImplementedException("parser.y:4195"); }
               ;

/* fragment keyword arguments */
stringtype    : string LBRACE parm RBRACE { throw new NotImplementedException("parser.y:4208"); }
               ;

fname         : string { throw new NotImplementedException("parser.y:4215"); }
              | stringtype
              ;

/* ------------------------------------------------------------
   %fragment(name, section) %{ ... %}
   %fragment("name" {type}, "section") %{ ... %}
   %fragment("name", "section", fragment="fragment1", fragment="fragment2") %{ ... %}
   Also as above but using { ... }
   %fragment("name");
   ------------------------------------------------------------ */

fragment_directive: FRAGMENT LPAREN fname COMMA kwargs RPAREN HBLOCK { throw new NotImplementedException("parser.y:4230"); }
                 | FRAGMENT LPAREN fname COMMA kwargs RPAREN LBRACE { throw new NotImplementedException("parser.y:4240"); }
                 | FRAGMENT LPAREN fname RPAREN SEMI { throw new NotImplementedException("parser.y:4255"); }
                 ;

/* ------------------------------------------------------------
   %includefile(option1="xyz", ...) "filename" [ declarations ] 
   %importfile(option1="xyz", ...) "filename" [ declarations ]
   ------------------------------------------------------------ */

include_directive: includetype options string BEGINFILE <loc>{ $$ = default; throw new NotImplementedException("parser.y:4268"); }[loc] interface ENDOFFILE { throw new NotImplementedException("parser.y:4277"); }
               ;

includetype    : INCLUDE { throw new NotImplementedException("parser.y:4329"); }
	       | IMPORT  { throw new NotImplementedException("parser.y:4330"); }
	       ;

/* ------------------------------------------------------------
   %inline %{ ... %}
   ------------------------------------------------------------ */

inline_directive : INLINE HBLOCK { throw new NotImplementedException("parser.y:4337"); }
               | INLINE LBRACE { throw new NotImplementedException("parser.y:4355"); }
                ;

/* ------------------------------------------------------------
   %{ ... %}
   %insert(section) "filename"
   %insert("section") "filename"
   %insert(section) %{ ... %}
   %insert("section") %{ ... %}
   %insert(section) { ... }
   %insert("section") { ... }
   ------------------------------------------------------------ */

insert_directive : HBLOCK { throw new NotImplementedException("parser.y:4389"); }
               | INSERT LPAREN idstring RPAREN string { throw new NotImplementedException("parser.y:4394"); }
               | INSERT LPAREN idstring RPAREN HBLOCK { throw new NotImplementedException("parser.y:4404"); }
               | INSERT LPAREN idstring RPAREN LBRACE { throw new NotImplementedException("parser.y:4410"); }
               ;
      
/* ------------------------------------------------------------
    %module modname
    %module "modname"
   ------------------------------------------------------------ */

module_directive: MODULE options idstring { throw new NotImplementedException("parser.y:4428"); }
               ;

/* ------------------------------------------------------------
   %native(scriptname) name;
   %native(scriptname) type name (parms);
   ------------------------------------------------------------ */

native_directive : NATIVE LPAREN identifier[name] RPAREN storage_class identifier[wrap_name] SEMI { throw new NotImplementedException("parser.y:4471"); }
               | NATIVE LPAREN identifier RPAREN storage_class type declarator SEMI { throw new NotImplementedException("parser.y:4478"); }
               ;

/* ------------------------------------------------------------
   %pragma(lang) name=value
   %pragma(lang) name
   %pragma name = value
   %pragma name
   ------------------------------------------------------------ */

pragma_directive : PRAGMA pragma_lang identifier EQUAL pragma_arg { throw new NotImplementedException("parser.y:4505"); }
              | PRAGMA pragma_lang identifier { throw new NotImplementedException("parser.y:4511"); }
              ;

pragma_arg    : string
              | HBLOCK
              ;

pragma_lang   : LPAREN identifier RPAREN { $$ = $identifier; }
              | %empty { throw new NotImplementedException("parser.y:4523"); }
              ;

/* ------------------------------------------------------------
   %rename(newname) identifier;
   ------------------------------------------------------------ */

rename_directive : rename_namewarn declarator idstring SEMI { throw new NotImplementedException("parser.y:4530"); }
              | rename_namewarn LPAREN kwargs RPAREN declarator cpp_const SEMI { throw new NotImplementedException("parser.y:4576"); }
              | rename_namewarn LPAREN kwargs RPAREN string SEMI { throw new NotImplementedException("parser.y:4623"); }
              ;

rename_namewarn : RENAME { throw new NotImplementedException("parser.y:4634"); } 
                | NAMEWARN { throw new NotImplementedException("parser.y:4637"); };


/* ------------------------------------------------------------
   Feature targeting a symbol name (non-global feature):

     %feature(featurename) name "val";
     %feature(featurename, val) name;

   where "val" could instead be the other bracket types, that is,
   { val } or %{ val %} or indeed omitted whereupon it defaults to "1".
   Or, the global feature which does not target a symbol name:

     %feature(featurename) "val";
     %feature(featurename, val);

   An empty val (empty string) clears the feature.
   Any number of feature attributes can optionally be added, for example
   a non-global feature with 2 attributes:

     %feature(featurename, attrib1="attribval1", attrib2="attribval2") name "val";
     %feature(featurename, val, attrib1="attribval1", attrib2="attribval2") name;
   ------------------------------------------------------------ */

                  /* Non-global feature */
feature_directive : FEATURE LPAREN idstring featattr RPAREN declarator cpp_const stringbracesemi { throw new NotImplementedException("parser.y:4664"); }
                  | FEATURE LPAREN idstring COMMA stringnum featattr RPAREN declarator cpp_const SEMI { throw new NotImplementedException("parser.y:4670"); }

                  /* Global feature */
                  | FEATURE LPAREN idstring featattr RPAREN stringbracesemi { throw new NotImplementedException("parser.y:4678"); }
                  | FEATURE LPAREN idstring COMMA stringnum featattr RPAREN SEMI { throw new NotImplementedException("parser.y:4684"); }
                  ;

stringbracesemi : stringbrace
                | SEMI { throw new NotImplementedException("parser.y:4693"); }
                | PARMS LPAREN parms RPAREN SEMI { $$ = $parms; } 
                ;

featattr        : COMMA idstring EQUAL stringnum featattr[in] { throw new NotImplementedException("parser.y:4697"); }
		| %empty { throw new NotImplementedException("parser.y:4703"); }
		;

/* %varargs() directive. */

varargs_directive : VARARGS LPAREN varargs_parms RPAREN declarator cpp_const SEMI { throw new NotImplementedException("parser.y:4710"); };

varargs_parms   : parms
                | NUM_INT COMMA parm { throw new NotImplementedException("parser.y:4747"); }
               ;


/* ------------------------------------------------------------
   %typemap(method) type { ... }
   %typemap(method) type "..."
   %typemap(method) type;    - typemap deletion
   %typemap(method) type1,type2,... = type;    - typemap copy
   ------------------------------------------------------------ */

typemap_directive :  TYPEMAP LPAREN typemap_type RPAREN tm_list stringbrace { throw new NotImplementedException("parser.y:4781"); }
               | TYPEMAP LPAREN typemap_type RPAREN tm_list SEMI { throw new NotImplementedException("parser.y:4802"); }
               | TYPEMAP LPAREN typemap_type RPAREN tm_list EQUAL typemap_parm SEMI { throw new NotImplementedException("parser.y:4814"); }
               ;

/* typemap method and optional kwargs */

typemap_type   : kwargs { throw new NotImplementedException("parser.y:4831"); }
               ;

tm_list        : tm_list_builder { throw new NotImplementedException("parser.y:4853"); }
               ;

tm_list_builder: typemap_parm { throw new NotImplementedException("parser.y:4858"); }
	       | tm_list_builder[in] COMMA typemap_parm { throw new NotImplementedException("parser.y:4861"); }
               ;

typemap_parm   : type plain_declarator { throw new NotImplementedException("parser.y:4872"); }
               | LPAREN parms RPAREN { throw new NotImplementedException("parser.y:4886"); }
               | LPAREN parms[pattern] RPAREN LPAREN parms[in] RPAREN { throw new NotImplementedException("parser.y:4892"); }
               ;

/* ------------------------------------------------------------
   %types(parmlist); 
   %types(parmlist) %{ ... %}
   ------------------------------------------------------------ */

types_directive : TYPES LPAREN parms RPAREN stringbracesemi { throw new NotImplementedException("parser.y:4906"); }
               ;

/* ------------------------------------------------------------
   %template(name) tname<args>;
   ------------------------------------------------------------ */

template_directive: SWIGTEMPLATE LPAREN idstringopt RPAREN idcolonnt LESSTHAN valparms GREATERTHAN SEMI { throw new NotImplementedException("parser.y:4918"); }
               ;

/* ------------------------------------------------------------
   %warn "text"
   ------------------------------------------------------------ */

warn_directive : WARN string { throw new NotImplementedException("parser.y:5170"); }
               ;

/* ======================================================================
 *                              C Parsing
 * ====================================================================== */

c_declaration   : c_decl { throw new NotImplementedException("parser.y:5180"); }
                | c_enum_decl
                | c_enum_forward_decl
                | deduction_guide

/* An extern C type declaration, disable cparse_cplusplus if needed. */

                | EXTERN string LBRACE { throw new NotImplementedException("parser.y:5193"); } interface RBRACE { throw new NotImplementedException("parser.y:5197"); }
                | cpp_lambda_decl { throw new NotImplementedException("parser.y:5226"); }
                | USING idcolon EQUAL type plain_declarator SEMI { throw new NotImplementedException("parser.y:5232"); }
                /* Alias declaration for a function type written with the C++11 alternate function syntax, such as
                   'using FP = auto (*)(int) -> int;'.  A 'noexcept' before the '->' is in the abstract declarator's type. */
                | USING idcolon EQUAL auto_type_holder abstract_declarator ARROW cpp_alternate_rettype SEMI { throw new NotImplementedException("parser.y:5244"); }
                | TEMPLATE LESSTHAN template_parms GREATERTHAN requires_clause_opt USING idcolon EQUAL type plain_declarator SEMI { throw new NotImplementedException("parser.y:5255"); }
                /* Alias template for a function type written with the C++11 alternate function syntax. */
                | TEMPLATE LESSTHAN template_parms GREATERTHAN requires_clause_opt USING idcolon EQUAL auto_type_holder abstract_declarator ARROW cpp_alternate_rettype SEMI { throw new NotImplementedException("parser.y:5270"); }
                | cpp_static_assert
                ;

/* ------------------------------------------------------------
   A C global declaration of some kind (may be variable, function, typedef, etc.)
   ------------------------------------------------------------ */

c_decl  : storage_class type declarator cpp_const initializer { throw new NotImplementedException("parser.y:5292"); } c_decl_tail { throw new NotImplementedException("parser.y:5294"); }
	   | storage_class type declarator cpp_const EQUAL error SEMI { throw new NotImplementedException("parser.y:5385"); }
           /* Alternate function syntax introduced in C++11, with the C++20 constrained placeholder allowed too:
            *   auto funcName(int x, int y) -> int;
            *   Numeric auto fn(int x) -> int { return x; }
            *   auto fn(T t) -> T requires Numeric<T> { return t; }
            * The trailing return type is what SWIG wraps; the concept-id is captured as a
            * 'concept-id' atom on the 'constraint' attribute for downstream inspection.  A cv-qualifier on the
            * placeholder is not valid C++ here, the declared type has to be the placeholder on its own.
            * The trailing requires-clause comes after the trailing return type, that being the end of the
            * declarator, and is conjoined with any type-constraint on the placeholder. */
           | storage_class auto_type_holder declarator cpp_const ARROW { throw new NotImplementedException("parser.y:5439"); } trailing_rettype { throw new NotImplementedException("parser.y:5443"); } requires_clause_opt virt_specifier_seq_opt initializer c_decl_tail { throw new NotImplementedException("parser.y:5445"); }
           /* C++14 allows the trailing return type to be omitted.  It's
            * probably not feasible for SWIG to deduce it but we should
            * at least support parsing this so that the rest of an API
            * can be wrapped.  This also means you can provide declaration
            * with an explicit return type in the interface file for SWIG
            * to wrap.
            *
            * The braces are a braced initialiser rather than a function body when the declarator is not a
            * function declarator, as in the C++11 variable declaration 'auto v{42};'.  A single element braced
            * initialiser deduces the type of that element from C++17 onwards, which is also what the compilers
            * that implement N3922 do for C++11 and C++14.
            */
           | storage_class auto_type_holder declarator cpp_const LBRACE { throw new NotImplementedException("parser.y:5540"); }
	   // C++14.  Like the previous case but a declaration rather than a
	   // definition.  A C++ compiler will deduce the return type when it
	   // sees the corresponding definition, but SWIG may never see that
	   // definition.
           | storage_class auto_type_holder declarator cpp_const SEMI { throw new NotImplementedException("parser.y:5613"); }
           /* C++11 auto variable declaration.  The declarator carries any '&', '&&', '*' and cv-qualifiers applied
              to the placeholder, so 'auto&& r = 42;' has type 'int' and decl 'z.'.  A cv-qualifier on the
              placeholder itself is kept on the deduced type, so 'const auto x = 42;' has type 'q(const).int'.

              The same rule takes a function declarator, which is how the C++20 defaulted comparison operator
              'auto operator<=>(const S&) const = default;' and the deleted function 'auto m() = delete;' are
              parsed.  A cv-qualifier or noexcept-specifier there belongs to the function, not the placeholder. */
           | storage_class auto_type_holder declarator cpp_const EQUAL auto_initializer auto_decl_tail { throw new NotImplementedException("parser.y:5661"); }
           /* C++11 copy-list-initialisation, as in 'auto values = {1, 2};', deduces a 'std::initializer_list', which is only a
              stub in Lib/swigcommon.swg, so the variable is ignored.  The warning names no element type, as an empty or mixed list
              and a 'decltype(auto)' variable, being ill-formed, deduce none. */
           | storage_class auto_type_holder declarator cpp_const EQUAL LBRACE { throw new NotImplementedException("parser.y:5697"); } braced_initialiser_end { throw new NotImplementedException("parser.y:5699"); }
	   /* C++11 auto variable declaration for which we can't parse the initialiser. */
           | storage_class auto_type_holder declarator cpp_const EQUAL error SEMI { throw new NotImplementedException("parser.y:5708"); }
           /* C++17 structured binding, such as 'auto [a, b] = pt;'.  The names are bound to the members of the
              initialiser, which SWIG would have to know the layout of to give each name a type, so the whole
              declaration is ignored with a warning.  The initialiser, in any form, is skipped balancing brackets, so a
              ';' in a lambda body does not end it.  The skip starts after the ']', which relies on no other rule sharing
              this prefix: one would make the parser read a lookahead token first and the skip start a token late. */
           | storage_class auto_type_holder structured_binding_ref LBRACKET structured_binding_names RBRACKET { throw new NotImplementedException("parser.y:5728"); }
	   ;

/* The reference decoration a structured binding may carry, as in 'auto& [a, b]' and 'auto&& [a, b]'.  A cv-qualifier
   is part of the placeholder itself and so is matched by auto_type_holder. */
structured_binding_ref : %empty
           | AND
           | LAND
           ;

/* The identifier list of a structured binding, kept as written for the warning that reports it ignored. */
structured_binding_names : ID { throw new NotImplementedException("parser.y:5746"); }
           | structured_binding_names[in] COMMA ID { throw new NotImplementedException("parser.y:5749"); }
           ;

/* Allow lists of variables and functions to be built up */

/* The declarators following the first one in a declaration that declares more than one, such as the ', y = 2'
   of 'int x = 1, y = 2;'.  Split out of c_decl_tail so that the C++11 'auto' variable declaration can reuse it
   without also reaching c_decl_tail's error alternative, which turns an initialiser SWIG cannot parse into a
   fatal error rather than into the ignored declaration an 'auto' variable gets. */
c_decl_list_tail : COMMA declarator cpp_const initializer c_decl_tail[in] { throw new NotImplementedException("parser.y:5761"); }
                 ;

c_decl_tail    : SEMI { throw new NotImplementedException("parser.y:5810"); }
               | c_decl_list_tail
               | LBRACE { throw new NotImplementedException("parser.y:5815"); }
               | error { throw new NotImplementedException("parser.y:5819"); }
              ;

/* The end of a C++11 'auto' variable declaration: the semicolon, or the remaining declarators when the
   declaration declares more than one variable. */
auto_decl_tail : SEMI { throw new NotImplementedException("parser.y:5832"); }
               | c_decl_list_tail
               ;

/* The end of a copy-list-initialised 'auto' declaration: the semicolon, or the declarators that follow it.  None is wrapped, so the rest is skipped. */
braced_initialiser_end : SEMI
               | COMMA { throw new NotImplementedException("parser.y:5841"); }
               ;

initializer   : def_args
	      | COLON expr { throw new NotImplementedException("parser.y:5847"); }
              ;

/* Every spelling of the 'auto' placeholder: plain, cv-qualified in either order, and with a C++20 type-constraint,
   e.g. 'auto', 'const auto', 'auto const', 'Numeric auto', 'const Numeric auto', 'Numeric auto const'.  AUTO is
   deliberately not an alternative of type_right as it would collide with the declarator that follows the placeholder,
   so the placeholder gets a rule of its own which every use site shares.  The cv-qualifier orderings are equivalent
   and produce the same type.  The C++14 'decltype(auto)' takes a type-constraint too, 'Numeric decltype(auto)'. */
auto_type_holder : AUTO { throw new NotImplementedException("parser.y:5858"); }
                 | type_qualifier AUTO { throw new NotImplementedException("parser.y:5863"); }
                 | AUTO type_qualifier { throw new NotImplementedException("parser.y:5868"); }
                 | idcolon AUTO { throw new NotImplementedException("parser.y:5873"); }
                 | type_qualifier idcolon AUTO { throw new NotImplementedException("parser.y:5878"); }
                 | idcolon AUTO type_qualifier { throw new NotImplementedException("parser.y:5883"); }
                 | decltype_prefix AUTO RPAREN { throw new NotImplementedException("parser.y:5888"); }
                 | idcolon decltype_prefix AUTO RPAREN { throw new NotImplementedException("parser.y:5894"); }
                 ;

/* The trailing return type of a function declared with the C++11 alternate function syntax is a type-id, that is any
   type followed by an optional abstract declarator, so 'int', 'const Pt *', 'int &', 'int (*)(int)' and 'int (&)[3]'
   are all valid here.  The abstract declarator used is the one without the pointer to member alternatives, for the
   reason given where abstract_declarator is split below, so SWIG requires a pointer to member return type to be
   written with parentheses, 'auto member() -> int (S::*);'.  That spelling works because the parentheses are a
   direct_abstract_declarator, inside which the full abstract_declarator is reachable again.  C++ accepts the
   unparenthesised 'auto member() -> int S::*;' as well, but SWIG does not. */
cpp_alternate_rettype : type
              | type abstract_declarator_no_memberpointer[abstract_declarator] { throw new NotImplementedException("parser.y:5910"); }
              ;

/* The return type in an explicit instantiation of a function template, such as 'template int max<int>(int, int);',
   matched by 'TEMPLATE explicit_instantiation_rettype idcolon LPAREN parms RPAREN' in cpp_template_decl below.
   The types are enumerated by hand instead of using 'type' because of the neighbouring rule for an explicit
   instantiation of a class template, 'TEMPLATE cpptype idcolon', such as 'template class Foo<int>;'.  The 'type'
   nonterminal matches 'class Foo<int>' too, through the 'cpptype idcolon' alternative of type_right, so having read
   'template class Foo<int>' the parser would have to choose, on one token of lookahead, between reducing a finished
   class template instantiation and carrying on with a function template instantiation whose return type happens to
   be 'class Foo<int>', as in 'template class Foo<int> make<int>(int);'.  Both are valid C++ and a lookahead such as
   ID fits either, so using 'type' here gives 16 reduce/reduce conflicts, 8 in the TEMPLATE state and 8 in the
   EXTERN TEMPLATE one.  The enumeration below therefore leaves out the elaborated 'cpptype idcolon' form, which is
   what keeps the two TEMPLATE productions apart; the 'enum E' form stays, there being no class template
   instantiation rule for an enum.  The type is discarded, the whole declaration being ignored with a warning. */
explicit_instantiation_rettype : primitive_type
              | TYPE_BOOL
              | TYPE_VOID
              | c_enum_key idcolon { throw new NotImplementedException("parser.y:5932"); }
              | idcolon { $$ = $idcolon; }
              | idcolon AND { throw new NotImplementedException("parser.y:5937"); }
              | idcolon LAND { throw new NotImplementedException("parser.y:5941"); }
              | CONST_QUAL idcolon AND { throw new NotImplementedException("parser.y:5945"); }
              | CONST_QUAL idcolon LAND { throw new NotImplementedException("parser.y:5950"); }
              | decltype
              ;

/* ------------------------------------------------------------
   Lambda functions and expressions, such as:
   auto myFunc = [] { return something; };
   auto myFunc = [](int x, int y) { return x+y; };
   auto myFunc = [](int x, int y) -> int { return x+y; };
   auto myFunc = [](int x, int y) throw() -> int { return x+y; };
   auto six = [](int x, int y) { return x+y; }(4, 2);
   auto&& myFunc = [](int x) { return x; };

   The declarator is shared with the C++11 'auto' variable declaration in c_decl: both rules have the same
   'storage_class auto_type_holder declarator cpp_const EQUAL' prefix, so each part of it has to be the same
   nonterminal in each.  The cpp_const is always empty for a lambda, a variable declarator not being able to
   carry a cv-qualifier, but it is what the declaration of a defaulted or deleted function uses, and the two
   cannot be told apart until the token after the '='.
   ------------------------------------------------------------ */
cpp_lambda_decl : storage_class auto_type_holder declarator cpp_const[unused] EQUAL lambda_introducer lambda_template requires_clause_opt lambda_parms cpp_const lambda_body lambda_tail { throw new NotImplementedException("parser.y:5973"); }
                | storage_class auto_type_holder declarator cpp_const[unused] EQUAL lambda_introducer lambda_template requires_clause_opt lambda_parms cpp_const ARROW trailing_rettype requires_clause_opt lambda_body lambda_tail { throw new NotImplementedException("parser.y:5979"); }
                | storage_class auto_type_holder declarator cpp_const[unused] EQUAL lambda_introducer lambda_template requires_clause_opt lambda_body lambda_tail { throw new NotImplementedException("parser.y:5986"); }
                ;

/* A lambda's parameter list, which C++23 allows to start with an explicit object parameter.  A lambda is wrapped
   as an opaque object, so the parameters are only parsed, never used. */
lambda_parms : LPAREN fn_parms RPAREN
             ;

/* An explicit trailing return type, shared by a function and a lambda.  As well as any type-id, C++ allows it to be
   a placeholder, either the 'auto' of C++11 or the 'decltype(auto)' of C++14, the return type then being deduced
   from the body just as it is when the trailing return type is left out altogether.  The placeholder is not reachable
   through cpp_alternate_rettype because a deduced return type is ill-formed in the alias declaration that also uses
   it, so the two alternatives are kept here. */
trailing_rettype : cpp_alternate_rettype
             | auto_type_holder { throw new NotImplementedException("parser.y:6005"); }
             | auto_type_holder abstract_declarator_no_memberpointer[abstract_declarator] { throw new NotImplementedException("parser.y:6008"); }
             ;

lambda_introducer : LBRACKET { throw new NotImplementedException("parser.y:6015"); }
		;

lambda_template : LESSTHAN { throw new NotImplementedException("parser.y:6020"); }
		| %empty
		;

lambda_body : LBRACE { throw new NotImplementedException("parser.y:6026"); }

lambda_tail :	SEMI
		| LPAREN { throw new NotImplementedException("parser.y:6031"); } SEMI { }
		;

/* ------------------------------------------------------------
   enum
   or
   enum class
   ------------------------------------------------------------ */

c_enum_key : ENUM { throw new NotImplementedException("parser.y:6043"); }
	      | ENUM CLASS { throw new NotImplementedException("parser.y:6046"); }
	      | ENUM STRUCT { throw new NotImplementedException("parser.y:6049"); }
	      ;

/* ------------------------------------------------------------
   base enum type (eg. unsigned short)
   ------------------------------------------------------------ */

c_enum_inherit : COLON type_right { $$ = $type_right; }
              | %empty { throw new NotImplementedException("parser.y:6061"); }
              ;
/* ------------------------------------------------------------
   enum [class] Name;
   enum [class] Name [: base_type];
   ------------------------------------------------------------ */

c_enum_forward_decl : storage_class c_enum_key ename c_enum_inherit SEMI { throw new NotImplementedException("parser.y:6068"); }
              ;

/* ------------------------------------------------------------
   enum [class] Name [: base_type] { ... };
   or
   enum [class] Name [: base_type] { ... } MyEnum [= ...];
 * ------------------------------------------------------------ */

c_enum_decl :  storage_class c_enum_key ename c_enum_inherit LBRACE enumlist RBRACE SEMI { throw new NotImplementedException("parser.y:6091"); }
	       | storage_class c_enum_key ename c_enum_inherit LBRACE enumlist RBRACE declarator cpp_const initializer c_decl_tail { throw new NotImplementedException("parser.y:6120"); }
               ;

c_constructor_decl : storage_class type LPAREN parms RPAREN ctor_end { throw new NotImplementedException("parser.y:6219"); }
                ;

/* C++17 deduction-guide ([temp.deduct.guide]).  A user-defined deduction guide for class template
 * argument deduction, e.g. 'Box(T) -> Box<T>;' or, when itself generic, written under a template
 * head: 'template<typename T> Box(T) -> Box<T>;'.  A deduction guide is not a function, has no
 * body and emits no symbol - it only steers argument deduction at compile time - so there is
 * nothing for SWIG to wrap.  Parse it and discard it.  The optional 'explicit' specifier is
 * absorbed by storage_class and the C++20 trailing requires-clause by requires_clause_opt. */
deduction_guide : storage_class type LPAREN parms RPAREN ARROW type requires_clause_opt SEMI { throw new NotImplementedException("parser.y:6252"); }
                ;

/* ======================================================================
 *                       C++ Support
 * ====================================================================== */

cpp_declaration : cpp_class_decl
                | cpp_forward_class_decl
                | cpp_template_decl
                | cpp_using_decl
                | cpp_namespace_decl
                | cpp_catch_decl
                ;


/* A simple class/struct/union definition */

/* Note that class_virt_specifier_opt for supporting final classes introduces one shift-reduce conflict
   with C style variable declarations, such as: struct X final; */

cpp_class_decl: storage_class cpptype idcolon class_virt_specifier_opt inherit LBRACE <node>{ $$ = default; throw new NotImplementedException("parser.y:6276"); }[node] cpp_members RBRACE cpp_opt_declarators { throw new NotImplementedException("parser.y:6369"); }

/* An unnamed struct, possibly with a typedef */

             | storage_class cpptype inherit LBRACE <node>{ $$ = default; throw new NotImplementedException("parser.y:6549"); }[node] cpp_members RBRACE cpp_opt_declarators { throw new NotImplementedException("parser.y:6592"); }
             ;

cpp_opt_declarators :  SEMI { throw new NotImplementedException("parser.y:6705"); }
                    |  declarator cpp_const initializer c_decl_tail { throw new NotImplementedException("parser.y:6706"); }
                    ;
/* ------------------------------------------------------------
   class Name;
   ------------------------------------------------------------ */

cpp_forward_class_decl : storage_class cpptype idcolon SEMI { throw new NotImplementedException("parser.y:6719"); }
             ;

/* ------------------------------------------------------------
   template<...> decl
   ------------------------------------------------------------ */

cpp_template_decl : TEMPLATE LESSTHAN template_parms GREATERTHAN requires_clause_opt { throw new NotImplementedException("parser.y:6738"); } cpp_template_possible { throw new NotImplementedException("parser.y:6743"); }

		/* Class template explicit instantiation definition */
                | TEMPLATE cpptype idcolon { throw new NotImplementedException("parser.y:6957"); }

		/* Function template explicit instantiation definition */
                | TEMPLATE explicit_instantiation_rettype idcolon LPAREN parms RPAREN { throw new NotImplementedException("parser.y:6963"); }

                /* Function template explicit instantiation definition with a trailing return type */
                | TEMPLATE AUTO idcolon LPAREN parms RPAREN ARROW cpp_alternate_rettype SEMI { throw new NotImplementedException("parser.y:6969"); }

		/* Class template explicit instantiation declaration (extern template) */
		| EXTERN TEMPLATE cpptype idcolon { throw new NotImplementedException("parser.y:6976"); }

		/* Function template explicit instantiation declaration (extern template) */
                | EXTERN TEMPLATE explicit_instantiation_rettype idcolon LPAREN parms RPAREN { throw new NotImplementedException("parser.y:6982"); }

                /* Function template explicit instantiation declaration with a trailing return type */
                | EXTERN TEMPLATE AUTO idcolon LPAREN parms RPAREN ARROW cpp_alternate_rettype SEMI { throw new NotImplementedException("parser.y:6988"); }
		;

cpp_template_possible:  c_decl
                | cpp_class_decl
                | cpp_constructor_decl
                | cpp_template_decl { throw new NotImplementedException("parser.y:6998"); }
                | cpp_forward_class_decl
                | cpp_conversion_operator
                | cpp_concept_decl
                | deduction_guide
                ;

/* ------------------------------------------------------------
   C++20 concept declaration: "concept Name = constraint-expression;".
   Always appears after a template head, so attached via cpp_template_possible.
   The wrapping cpp_template_decl rule converts the resulting node to a
   "template" node with templatetype "concept", and registers it in the symbol
   table.  The constraint subtree is stored in the "constraint" attribute.

   A constraint-expression is any logical-or-expression, so it is not always a
   chain of concept-ids, parenthesised primaries and requires-expressions, which
   is all the constraint subgrammar models, e.g. "concept C = sizeof(T) > 0;".
   The body text is therefore captured before parsing it, and kept as a single
   opaque expression atom when the structural parse does not work out.
   ------------------------------------------------------------ */
cpp_concept_decl : CONCEPT idcolon EQUAL <str>{ $$ = default; throw new NotImplementedException("parser.y:7020"); }[body] concept_constraint SEMI { throw new NotImplementedException("parser.y:7022"); }
                ;

concept_constraint : constraint
                | error { throw new NotImplementedException("parser.y:7040"); }
                ;

template_parms : template_parms_builder { throw new NotImplementedException("parser.y:7047"); }
	       | %empty { throw new NotImplementedException("parser.y:7050"); }
	       ;

template_parms_builder : templateparameter { throw new NotImplementedException("parser.y:7055"); }
		  | template_parms_builder[in] COMMA templateparameter { throw new NotImplementedException("parser.y:7058"); }
		  ;

/* The default of a type template parameter is a type-id, such as 'int S::*' or 'int (*)(int)', which def_args cannot parse
   as an expression.  A named one is told apart from 'parm' by the precedence of EQUAL, 'parm' still matching 'class T'. */
templateparameter : templcpptype type_id_default { throw new NotImplementedException("parser.y:7071"); }
                  | cpptype identifier EQUAL type_id { throw new NotImplementedException("parser.y:7077"); }
                  | cpptype identifier EQUAL type LBRACE { throw new NotImplementedException("parser.y:7094"); }
		  | TEMPLATE LESSTHAN template_parms GREATERTHAN cpptype idcolon def_args { throw new NotImplementedException("parser.y:7107"); }
		  | TEMPLATE LESSTHAN template_parms GREATERTHAN cpptype def_args { throw new NotImplementedException("parser.y:7116"); }
		  | parm { throw new NotImplementedException("parser.y:7125"); }
                  ;

/* Namespace support */

cpp_using_decl : USING idcolon SEMI { throw new NotImplementedException("parser.y:7192"); }
             | USING using_conversion SEMI { throw new NotImplementedException("parser.y:7203"); }
             | USING idcolon ELLIPSIS SEMI { throw new NotImplementedException("parser.y:7214"); }
	     | USING TYPENAME idcolon SEMI { throw new NotImplementedException("parser.y:7226"); }
             | USING TYPENAME idcolon ELLIPSIS SEMI { throw new NotImplementedException("parser.y:7236"); }
             | USING NAMESPACE idcolon SEMI { throw new NotImplementedException("parser.y:7248"); }
             ;

/* An inherited conversion operator named in a using-declaration, e.g. "Base::operator int". The
   scope qualifier is kept separate from the shared idcolon rule because the CONVERSIONOPERATOR
   token (and the scanner re-feeding its conversion type) does not fit idcolon: idcolon would
   greedily consume the trailing scope qualifier and never reach CONVERSIONOPERATOR. */
using_conversion : using_scope CONVERSIONOPERATOR type { throw new NotImplementedException("parser.y:7283"); }
             ;

using_scope  : idtemplate DCOLON { throw new NotImplementedException("parser.y:7293"); }
             ;

cpp_namespace_decl : NAMESPACE idcolon LBRACE <node>{ $$ = default; throw new NotImplementedException("parser.y:7299"); }[node] interface RBRACE { throw new NotImplementedException("parser.y:7342"); } 
             | NAMESPACE LBRACE <node>{ $$ = default; throw new NotImplementedException("parser.y:7357"); }[node] interface RBRACE { throw new NotImplementedException("parser.y:7369"); }
             | NAMESPACE identifier EQUAL idcolon SEMI { throw new NotImplementedException("parser.y:7379"); }
             ;

cpp_members : cpp_members_builder { throw new NotImplementedException("parser.y:7406"); }
	       | cpp_members_builder DOXYGENSTRING { throw new NotImplementedException("parser.y:7409"); }
	       | %empty { throw new NotImplementedException("parser.y:7414"); }
	       | DOXYGENSTRING { throw new NotImplementedException("parser.y:7417"); }
	       | error { throw new NotImplementedException("parser.y:7422"); }
	       ;

cpp_members_builder : cpp_member { throw new NotImplementedException("parser.y:7428"); }
	   | cpp_members_builder[in] cpp_member { throw new NotImplementedException("parser.y:7431"); }
	   ;

/* ======================================================================
 *                         C++ Class members
 * ====================================================================== */

/* A class member.  May be data or a function. Static or virtual as well */

cpp_member_no_dox : c_declaration
             | cpp_constructor_decl { throw new NotImplementedException("parser.y:7462"); }
             | cpp_destructor_decl
             | cpp_protection_decl
             | cpp_swig_directive
             | cpp_conversion_operator
             | cpp_forward_class_decl
	     | cpp_class_decl
             | storage_class idcolon SEMI { throw new NotImplementedException("parser.y:7485"); }
             | cpp_using_decl
             | cpp_template_decl
             | cpp_catch_decl
	     | include_directive
             | template_directive
             | warn_directive
             | anonymous_bitfield { throw new NotImplementedException("parser.y:7492"); }
             | fragment_directive
             | types_directive
             | SEMI { throw new NotImplementedException("parser.y:7495"); }

cpp_member   : cpp_member_no_dox
             | DOXYGENSTRING cpp_member_no_dox { throw new NotImplementedException("parser.y:7498"); }
             | cpp_member_no_dox DOXYGENPOSTSTRING { throw new NotImplementedException("parser.y:7502"); }
	     | EXTEND LBRACE { throw new NotImplementedException("parser.y:7506"); } cpp_members RBRACE { throw new NotImplementedException("parser.y:7511"); }
             ;

/* Possibly a constructor */
/* Note: the use of 'type' is here to resolve a shift-reduce conflict.  For example:
            typedef Foo ();
            typedef Foo (*ptr)();
*/
  
cpp_constructor_decl : storage_class type LPAREN parms RPAREN ctor_end { throw new NotImplementedException("parser.y:7525"); }
              ;

/* A destructor */

cpp_destructor_decl : storage_class NOT idtemplate LPAREN parms RPAREN cpp_vend { throw new NotImplementedException("parser.y:7572"); }
              ;


/* C++ type conversion operator */
cpp_conversion_operator : storage_class CONVERSIONOPERATOR type pointer LPAREN parms RPAREN cpp_vend { throw new NotImplementedException("parser.y:7613"); }
               | storage_class CONVERSIONOPERATOR type AND LPAREN parms RPAREN cpp_vend { throw new NotImplementedException("parser.y:7634"); }
               | storage_class CONVERSIONOPERATOR type LAND LPAREN parms RPAREN cpp_vend { throw new NotImplementedException("parser.y:7657"); }

               | storage_class CONVERSIONOPERATOR type pointer AND LPAREN parms RPAREN cpp_vend { throw new NotImplementedException("parser.y:7681"); }

              | storage_class CONVERSIONOPERATOR type LPAREN parms RPAREN cpp_vend { throw new NotImplementedException("parser.y:7706"); }
              /* C++14 conversion function with a deduced return type, such as 'operator auto()' or 'operator const auto&()',
               * which add_symbols() reports as it does any other 'auto' return type that cannot be deduced from the body. */
              | storage_class CONVERSIONOPERATOR auto_type_holder conversion_declarator LPAREN parms RPAREN cpp_vend { throw new NotImplementedException("parser.y:7729"); }
              ;

/* The optional ptr-operators following the placeholder in a conversion function with a deduced return type. */
conversion_declarator : %empty { throw new NotImplementedException("parser.y:7753"); }
              | pointer
              | AND { throw new NotImplementedException("parser.y:7757"); }
              | LAND { throw new NotImplementedException("parser.y:7761"); }
              | pointer AND { throw new NotImplementedException("parser.y:7765"); }
              | pointer LAND { throw new NotImplementedException("parser.y:7769"); }
              ;

/* isolated catch clause. */

cpp_catch_decl : CATCH LPAREN parms RPAREN LBRACE { throw new NotImplementedException("parser.y:7777"); }
               ;

/* static_assert(bool, const char*); (C++11)
 * static_assert(bool); (C++17) */
cpp_static_assert : STATIC_ASSERT LPAREN { throw new NotImplementedException("parser.y:7785"); }
              ;

/* public: */
cpp_protection_decl : PUBLIC COLON { throw new NotImplementedException("parser.y:7792"); }

/* private: */
              | PRIVATE COLON { throw new NotImplementedException("parser.y:7799"); }

/* protected: */

              | PROTECTED COLON { throw new NotImplementedException("parser.y:7807"); }
              ;
/* These directives can be included inside a class definition */

cpp_swig_directive: pragma_directive

/* A constant (includes #defines) inside a class */
             | constant_directive

             | rename_directive
             | feature_directive
             | varargs_directive
             | insert_directive
             | typemap_directive
             | apply_directive
             | clear_directive
             | echo_directive
             ;

cpp_vend       : cpp_const SEMI { throw new NotImplementedException("parser.y:7830"); }
               | cpp_const EQUAL definetype SEMI { throw new NotImplementedException("parser.y:7834"); }
               | cpp_const LBRACE { throw new NotImplementedException("parser.y:7839"); }
               ;


anonymous_bitfield :  storage_class anon_bitfield_type COLON expr SEMI { throw new NotImplementedException("parser.y:7846"); };

/* Equals type_right without the ENUM keyword and cpptype (templates etc.): */
anon_bitfield_type : primitive_type
               | TYPE_BOOL
               | TYPE_VOID

               | idcolon { $$ = $idcolon; }
               ;

/* ====================================================================== 
 *                       PRIMITIVES
 * ====================================================================== */
storage_class  : storage_class_list { throw new NotImplementedException("parser.y:7859"); }
	       | %empty { throw new NotImplementedException("parser.y:7901"); }
	       ;

storage_class_list: storage_class_raw
	       | storage_class_list[in] storage_class_raw { throw new NotImplementedException("parser.y:7905"); }
	       ;

storage_class_raw  : EXTERN { throw new NotImplementedException("parser.y:7913"); }
	       | EXTERN string { throw new NotImplementedException("parser.y:7914"); }
	       | STATIC { throw new NotImplementedException("parser.y:7924"); }
	       | TYPEDEF { throw new NotImplementedException("parser.y:7925"); }
	       | VIRTUAL { throw new NotImplementedException("parser.y:7926"); }
	       | FRIEND { throw new NotImplementedException("parser.y:7927"); }
	       | EXPLICIT { throw new NotImplementedException("parser.y:7928"); }
	       | CONSTEXPR { throw new NotImplementedException("parser.y:7929"); }
	       | THREAD_LOCAL { throw new NotImplementedException("parser.y:7930"); }
	       ;

/* ------------------------------------------------------------------------------
   Function parameter lists
   ------------------------------------------------------------------------------ */

parms          : rawparms { throw new NotImplementedException("parser.y:7937"); }
    	       ;

/* A function declarator's parameter list, which C++23 allows to start with an explicit object parameter.  rawparms
   accepts 'this' elsewhere in any parameter list, so that a misplaced one is diagnosed rather than a syntax error. */
fn_parms       : parms
               | THIS parms[in] { throw new NotImplementedException("parser.y:7951"); }
               ;

/* rawparms constructs parameter lists and deal with quirks of doxygen post strings (after the parameter's comma */
rawparms	: parm { $$ = $parm; }
		| parm DOXYGENPOSTSTRING { throw new NotImplementedException("parser.y:7958"); }
		| parm DOXYGENSTRING { throw new NotImplementedException("parser.y:7962"); }
                | parm COMMA fn_parms[tail] { throw new NotImplementedException("parser.y:7967"); }
                | parm DOXYGENPOSTSTRING COMMA fn_parms[tail] { throw new NotImplementedException("parser.y:7974"); }
                | parm COMMA DOXYGENPOSTSTRING fn_parms[tail] { throw new NotImplementedException("parser.y:7982"); }
		| %empty { throw new NotImplementedException("parser.y:7990"); }
		;

parm_no_dox	: rawtype parameter_declarator { throw new NotImplementedException("parser.y:7995"); }
                | auto_type_holder parameter_declarator { throw new NotImplementedException("parser.y:8007"); }
                | auto_type_holder ELLIPSIS parameter_declarator { throw new NotImplementedException("parser.y:8022"); }
                | ELLIPSIS { throw new NotImplementedException("parser.y:8036"); }
		;

parm		: parm_no_dox
		| DOXYGENSTRING parm_no_dox { throw new NotImplementedException("parser.y:8045"); }
		;

valparms : valparms_builder { throw new NotImplementedException("parser.y:8051"); }
	       | %empty { throw new NotImplementedException("parser.y:8059"); }
	       ;

valparms_builder : valparm { throw new NotImplementedException("parser.y:8064"); }
		  | valparms_builder[in] COMMA valparm { throw new NotImplementedException("parser.y:8067"); }
		  ;

valparm        : parm { throw new NotImplementedException("parser.y:8078"); }
               | valexpr { throw new NotImplementedException("parser.y:8108"); }
               ;

def_args       : EQUAL definetype { $$ = $definetype; }
               | EQUAL array_type_id { throw new NotImplementedException("parser.y:8122"); }
               | EQUAL expr type_id_pointer { throw new NotImplementedException("parser.y:8127"); }
               | EQUAL expr type_id_pointer new_array_declarator { throw new NotImplementedException("parser.y:8136"); }
               | EQUAL LBRACE { throw new NotImplementedException("parser.y:8146"); }
               | EQUAL new_expression { $$ = $new_expression; }
               | %empty { throw new NotImplementedException("parser.y:8155"); }
               ;

/* The pointer and reference declarator of a type-id following a type parsed as an expression in 'def_args'.  It is right
   recursive, unlike 'pointer', so that the token after each '*' decides between a pointer and a multiplication or a
   dereference, such as 'int **' and 'a * *b'. */
type_id_pointer : STAR { throw new NotImplementedException("parser.y:8164"); }
                | STAR type_qualifier { throw new NotImplementedException("parser.y:8168"); }
                | STAR type_id_pointer[in] { throw new NotImplementedException("parser.y:8173"); }
                | STAR type_qualifier type_id_pointer[in] { throw new NotImplementedException("parser.y:8179"); }
                | AND { throw new NotImplementedException("parser.y:8186"); }
                | LAND { throw new NotImplementedException("parser.y:8190"); }
                ;

/* A new-expression such as 'new int(5)', 'new (buffer) Widget{1, 2}' or 'new double[n]', typed as the pointer it creates.
   Parsed only at the start of an initialiser or default argument, see new_expression_dtype() for the rest. */
new_expression : new_expression_head { throw new NotImplementedException("parser.y:8198"); }
               ;

/* The new-expression itself, of which the grammar parses only the type-id and an 'auto' initialiser, skipping the placement
   and other initialisers as raw text.  A parenthesised type-id, 'new (int *[3])', reads as a placement and has no type. */
new_expression_head : new_keyword new_type_id new_initializer_opt { throw new NotImplementedException("parser.y:8207"); }
               | new_keyword new_placement new_type_id new_initializer_opt { throw new NotImplementedException("parser.y:8210"); }
               | new_keyword new_placement new_initializer_opt { throw new NotImplementedException("parser.y:8213"); }
               /* C++11 'new auto(e)', whose type is deduced from 'e' as for an 'auto' variable.  An 'e' the expression grammar
                  cannot parse, such as a lambda, is a syntax error recovered from by skipping the rest of the initialiser,
                  whose raw text is then the value, and the token the error was found at is discarded. */
               | new_keyword new_auto_holder new_auto_lparen expr RPAREN { throw new NotImplementedException("parser.y:8219"); }
               | new_keyword new_auto_holder new_auto_lparen error { throw new NotImplementedException("parser.y:8223"); }
               | new_keyword new_auto_holder new_auto_lbrace expr RBRACE { throw new NotImplementedException("parser.y:8228"); }
               | new_keyword new_auto_holder new_auto_lbrace error { throw new NotImplementedException("parser.y:8232"); }
               ;

/* The bracket opening the initialiser of 'new auto', at which the raw text of the initialiser and the bracket depth outside
   it are taken in case it does not parse.  Rules of their own, reduced before any token of the initialiser is read, see
   decltype_prefix. */
new_auto_lparen : LPAREN { throw new NotImplementedException("parser.y:8242"); }
               ;

new_auto_lbrace : LBRACE { throw new NotImplementedException("parser.y:8249"); }
               ;

/* The 'auto' placeholder of a new-expression, whose value is the cv-qualifier in front of it, or 0. */
new_auto_holder : AUTO { throw new NotImplementedException("parser.y:8257"); }
               | type_qualifier AUTO { $$ = $type_qualifier; }
               ;

/* The 'new' or '::new' that starts a new-expression. */
new_keyword    : NEW_KW { throw new NotImplementedException("parser.y:8266"); }
               /* The scanner gives a '::' that does not follow a name as NONID DCOLON. */
               | NONID DCOLON NEW_KW { throw new NotImplementedException("parser.y:8270"); }
               ;

/* The type-id of a new-expression, which is a type followed by any pointer and array declarators but not the
   parentheses of a function declarator, those being the initialiser. */
new_type_id    : type
               | type pointer { throw new NotImplementedException("parser.y:8278"); }
               | type new_array_declarator { throw new NotImplementedException("parser.y:8282"); }
               | type pointer new_array_declarator { throw new NotImplementedException("parser.y:8286"); }
               ;

/* The array bounds of a new-expression type-id, the first of which can be any expression, as in 'new int[n][3]', and of
   an array of pointers type-id default in 'def_args', as in 'int *[][3]'. */
new_array_declarator : LBRACKET expr RBRACKET { throw new NotImplementedException("parser.y:8295"); }
               | LBRACKET RBRACKET { throw new NotImplementedException("parser.y:8299"); }
               | new_array_declarator[in] LBRACKET expr RBRACKET { throw new NotImplementedException("parser.y:8303"); }
               ;

new_placement  : LPAREN { throw new NotImplementedException("parser.y:8312"); }
               ;

new_initializer_opt : LPAREN { throw new NotImplementedException("parser.y:8320"); }
               | LBRACE { throw new NotImplementedException("parser.y:8326"); }
               | %empty %prec NO_NEW_INITIALIZER { throw new NotImplementedException("parser.y:8332"); }
               ;

/* The initialiser of the first variable an 'auto' declaration declares. */
auto_initializer : definetype
               | new_expression
               ;

parameter_declarator : declarator def_args { throw new NotImplementedException("parser.y:8342"); }
            | abstract_declarator def_args { throw new NotImplementedException("parser.y:8348"); }
            | def_args { throw new NotImplementedException("parser.y:8354"); }
	    /* Member function pointers with qualifiers. eg.
	      int f(short (Funcs::*parm)(bool) const); */
            | direct_declarator LPAREN fn_parms RPAREN qualifiers_exception_specification def_args { throw new NotImplementedException("parser.y:8362"); }
            ;

plain_declarator : declarator { $$ = $declarator; }
            | abstract_declarator { $$ = $abstract_declarator; }
	    /* Member function pointers with qualifiers. eg.
	      int f(short (Funcs::*parm)(bool) const) */
            | direct_declarator LPAREN fn_parms RPAREN cv_ref_qualifier { throw new NotImplementedException("parser.y:8381"); }
            | %empty { throw new NotImplementedException("parser.y:8386"); }
            ;

declarator :  pointer notso_direct_declarator { throw new NotImplementedException("parser.y:8391"); }
           | pointer AND notso_direct_declarator { throw new NotImplementedException("parser.y:8399"); }
           | pointer LAND notso_direct_declarator { throw new NotImplementedException("parser.y:8408"); }
           | direct_declarator { throw new NotImplementedException("parser.y:8417"); }
           | AND notso_direct_declarator { throw new NotImplementedException("parser.y:8421"); }
           | LAND notso_direct_declarator { throw new NotImplementedException("parser.y:8430"); }
           | idcolon DSTAR notso_direct_declarator { throw new NotImplementedException("parser.y:8441"); } 
           | pointer idcolon DSTAR notso_direct_declarator { throw new NotImplementedException("parser.y:8452"); }
           | pointer idcolon DSTAR AND notso_direct_declarator { throw new NotImplementedException("parser.y:8464"); }
           | idcolon DSTAR AND notso_direct_declarator { throw new NotImplementedException("parser.y:8474"); }
           
           /* Variadic versions eg. MyClasses&... myIds */
           
           |  pointer ELLIPSIS notso_direct_declarator { throw new NotImplementedException("parser.y:8488"); }
           | pointer AND ELLIPSIS notso_direct_declarator { throw new NotImplementedException("parser.y:8497"); }
           | pointer LAND ELLIPSIS notso_direct_declarator { throw new NotImplementedException("parser.y:8507"); }
           | AND ELLIPSIS notso_direct_declarator { throw new NotImplementedException("parser.y:8517"); }
           | LAND ELLIPSIS notso_direct_declarator { throw new NotImplementedException("parser.y:8527"); }
           | idcolon DSTAR ELLIPSIS notso_direct_declarator { throw new NotImplementedException("parser.y:8539"); } 
           | pointer idcolon DSTAR ELLIPSIS notso_direct_declarator { throw new NotImplementedException("parser.y:8551"); }
           | pointer idcolon DSTAR AND ELLIPSIS notso_direct_declarator { throw new NotImplementedException("parser.y:8564"); }
           | pointer idcolon DSTAR LAND ELLIPSIS notso_direct_declarator { throw new NotImplementedException("parser.y:8575"); }
           | idcolon DSTAR AND ELLIPSIS notso_direct_declarator { throw new NotImplementedException("parser.y:8586"); }
           | idcolon DSTAR LAND ELLIPSIS notso_direct_declarator { throw new NotImplementedException("parser.y:8598"); }
           ;

notso_direct_declarator : idcolon { throw new NotImplementedException("parser.y:8612"); }
                  | NOT idcolon { throw new NotImplementedException("parser.y:8617"); }

/* This generates a shift-reduce conflict with constructors */
                 | LPAREN idcolon RPAREN { throw new NotImplementedException("parser.y:8623"); }

/*
                  | LPAREN AND idcolon RPAREN {
		     $$ = default_decl;
                     $$.id = Char($idcolon);
                  }
*/
/* Technically, this should be LPAREN declarator RPAREN, but we get reduce/reduce conflicts */
                  | LPAREN pointer qualified_notso_direct_declarator[in] RPAREN { throw new NotImplementedException("parser.y:8635"); }
                  /* A reference to a pointer, such as the reference to a pointer to a function in 'int *(*&r)(int)' */
                  | LPAREN pointer AND qualified_notso_direct_declarator[in] RPAREN { throw new NotImplementedException("parser.y:8644"); }
                  | LPAREN pointer LAND qualified_notso_direct_declarator[in] RPAREN { throw new NotImplementedException("parser.y:8653"); }
                  /* A reference to what the inner declarator yields, such as the return type in 'int *(&f())(int)' */
                  | LPAREN AND qualified_notso_direct_declarator[in] RPAREN { throw new NotImplementedException("parser.y:8663"); }
                  | LPAREN LAND qualified_notso_direct_declarator[in] RPAREN { throw new NotImplementedException("parser.y:8673"); }
                  | LPAREN idcolon DSTAR qualified_notso_direct_declarator[in] RPAREN { throw new NotImplementedException("parser.y:8683"); }
                  | notso_direct_declarator[in] LBRACKET array_dimension RBRACKET { throw new NotImplementedException("parser.y:8694"); }
                  | notso_direct_declarator[in] LPAREN fn_parms RPAREN { throw new NotImplementedException("parser.y:8698"); }
                  ;

/* The declarator in the parentheses of a member function returning a pointer or reference to a function, which ends
   in the function's cv-qualifier, ref-qualifier and exception specification, if any, such as the 'f() const' in:
     int (*f() const)(int);
   Outside parentheses, the qualifiers follow the whole declarator and are matched by cpp_const. */
qualified_notso_direct_declarator : notso_direct_declarator
                  | notso_direct_declarator[in] LPAREN fn_parms RPAREN function_qualifiers { throw new NotImplementedException("parser.y:8709"); }
                  ;

qualified_direct_declarator : direct_declarator
                  | qualified_function_declarator
                  ;

qualified_function_declarator : direct_declarator[in] LPAREN fn_parms RPAREN function_qualifiers { throw new NotImplementedException("parser.y:8719"); }
                  ;

/* The declarator after a pointer to member in the parentheses of a member function returning a pointer to a member
   function, which can end in the function's qualifiers too, such as the 'f() const' in:
     int (C::*f() const)(int) const;
   Any declarator can go there, which already includes a direct_declarator, so it is qualified_function_declarator
   that is added to it rather than qualified_direct_declarator. */
qualified_declarator : declarator
                  | qualified_function_declarator
                  ;

direct_declarator : idcolon { throw new NotImplementedException("parser.y:8734"); }
                  
                  | NOT idcolon { throw new NotImplementedException("parser.y:8740"); }

/* This generate a shift-reduce conflict with constructors */
/*
                  | LPAREN idcolon RPAREN {
		  $$ = default_decl;
                  $$.id = Char($idcolon);
                  }
*/
/* Technically, this should be LPAREN declarator RPAREN, but we get reduce/reduce conflicts */
                  | LPAREN pointer qualified_direct_declarator[in] RPAREN { throw new NotImplementedException("parser.y:8753"); }
                  /* A reference to a pointer, such as the reference to a pointer to a function in 'int (*&r)(int)' */
                  | LPAREN pointer AND qualified_direct_declarator[in] RPAREN { throw new NotImplementedException("parser.y:8762"); }
                  | LPAREN pointer LAND qualified_direct_declarator[in] RPAREN { throw new NotImplementedException("parser.y:8771"); }
                  /* The reference applies to what the inner declarator yields, such as the return type in 'int (&f())(int)' */
                  | LPAREN AND qualified_direct_declarator[in] RPAREN { throw new NotImplementedException("parser.y:8781"); }
                  | LPAREN LAND qualified_direct_declarator[in] RPAREN { throw new NotImplementedException("parser.y:8791"); }
                  | LPAREN idcolon DSTAR qualified_declarator[in] RPAREN { throw new NotImplementedException("parser.y:8801"); }
                  | LPAREN idcolon DSTAR type_qualifier qualified_declarator[in] RPAREN { throw new NotImplementedException("parser.y:8812"); }
                  | LPAREN idcolon DSTAR abstract_declarator RPAREN { throw new NotImplementedException("parser.y:8824"); }
                  | LPAREN idcolon DSTAR type_qualifier abstract_declarator RPAREN { throw new NotImplementedException("parser.y:8835"); }
                  | direct_declarator[in] LBRACKET array_dimension RBRACKET { throw new NotImplementedException("parser.y:8847"); }
                  /* C++23 explicit object parameter: 'this' declares the first parameter of a member function to be
                   * the object the function is called on, in place of the implicit object parameter.  It is not one
                   * of the function's arguments, so it is dropped from both the parameter list and the declarator and
                   * the member function is wrapped with the arguments that follow it. */
                  | direct_declarator[in] LPAREN fn_parms RPAREN { throw new NotImplementedException("parser.y:8855"); }
                 /* User-defined string literals. eg.
                    int operator""_mySuffix(const char* val, int length) {...}
                    The whitespace form 'operator "" _suffix' is deprecated by CWG2521 (applied to
                    C++23), so SWIG emits the joined form: 'operator ""_suffix'. */
		 /* This produces one S/R conflict. */
                 | OPERATOR ID LPAREN parms RPAREN { throw new NotImplementedException("parser.y:8864"); }
                  ;

/* An abstract declarator, split so that the alternatives starting with a pointer to member can be excluded where
   they are ambiguous.  A pointer to member starts with a scope name, which can be spelt 'override' or 'final' as
   those are contextual keywords, and that clashes with the virt-specifier ending a member function declaration. */
abstract_declarator : abstract_declarator_no_memberpointer
                  | idcolon DSTAR { throw new NotImplementedException("parser.y:8876"); }
                  | idcolon DSTAR type_qualifier { throw new NotImplementedException("parser.y:8881"); }
                  | pointer idcolon DSTAR { throw new NotImplementedException("parser.y:8887"); }
                  | pointer idcolon DSTAR qualified_direct_abstract_declarator { throw new NotImplementedException("parser.y:8895"); }
                  ;

abstract_declarator_no_memberpointer : pointer variadic_opt { throw new NotImplementedException("parser.y:8906"); }
                  | pointer qualified_direct_abstract_declarator { throw new NotImplementedException("parser.y:8911"); }
                  | pointer AND variadic_opt { throw new NotImplementedException("parser.y:8917"); }
                  | pointer LAND variadic_opt { throw new NotImplementedException("parser.y:8923"); }
                  | pointer AND qualified_direct_abstract_declarator { throw new NotImplementedException("parser.y:8929"); }
                  | pointer LAND qualified_direct_abstract_declarator { throw new NotImplementedException("parser.y:8938"); }
                  | qualified_direct_abstract_declarator
                  | AND qualified_direct_abstract_declarator { throw new NotImplementedException("parser.y:8948"); }
                  | LAND qualified_direct_abstract_declarator { throw new NotImplementedException("parser.y:8957"); }
                  | AND variadic_opt { throw new NotImplementedException("parser.y:8966"); }
                  | LAND variadic_opt { throw new NotImplementedException("parser.y:8972"); }
                  ;

direct_abstract_declarator : direct_abstract_declarator[in] LBRACKET array_dimension RBRACKET { throw new NotImplementedException("parser.y:8980"); }
                  | LBRACKET array_dimension RBRACKET { throw new NotImplementedException("parser.y:8984"); }
                  | LPAREN abstract_declarator RPAREN { $$ = $abstract_declarator; }
                  | direct_abstract_declarator[in] LPAREN parms RPAREN { throw new NotImplementedException("parser.y:8991"); }
                  | direct_abstract_declarator[in] LPAREN parms RPAREN cv_ref_qualifier { throw new NotImplementedException("parser.y:8995"); }
                  | LPAREN parms RPAREN { throw new NotImplementedException("parser.y:8999"); }
                  ;

/* A direct_abstract_declarator, which can also end in a function declarator with an exception specification.  No
   other declarator follows one, so that a '(' after 'noexcept' always starts its expression.  An abstract declarator
   does not declare a function, so a 'noexcept' is part of the function type, as for a named function pointer
   parameter, and a 'throw' exception specification is dropped.  For example, the parameter type of:
     void f(int (*)(int) noexcept);
   is 'p.q(noexcept).f(int).int'. */
qualified_direct_abstract_declarator : direct_abstract_declarator
                  | direct_abstract_declarator[in] LPAREN parms RPAREN exception_specification_no_virt_specifier { throw new NotImplementedException("parser.y:9012"); }
                  | direct_abstract_declarator[in] LPAREN parms RPAREN cv_ref_qualifier exception_specification_no_virt_specifier { throw new NotImplementedException("parser.y:9016"); }
                  | LPAREN parms RPAREN exception_specification_no_virt_specifier { throw new NotImplementedException("parser.y:9021"); }
                  ;

/* The contents of an array declarator's brackets: the array's dimension, or "" if it is not specified.  C99 also allows
   'static', type qualifiers and '*' (a variable length array of unspecified size) in the brackets of a function
   parameter's array, such as 'int a[static const 3]'.  'static' and the type qualifiers do not change the function's
   type, so they are dropped.  '*' is kept as the dimension for a typemap, see Swig_vla_star_parms().  It is removed
   from a declaration's parameters, see Swig_vla_unsize_parms(). */
array_dimension : array_qualifiers_opt { throw new NotImplementedException("parser.y:9032"); }
                | array_qualifiers_opt expr { throw new NotImplementedException("parser.y:9036"); }
                | array_qualifiers_opt STAR { throw new NotImplementedException("parser.y:9040"); }
                ;

array_qualifiers_opt : array_qualifiers_opt ARRAY_QUALIFIER { throw new NotImplementedException("parser.y:9046"); }
                | %empty { throw new NotImplementedException("parser.y:9049"); }
                ;

pointer    : pointer[in] STAR type_qualifier { throw new NotImplementedException("parser.y:9054"); }
	   | pointer[in] STAR { throw new NotImplementedException("parser.y:9059"); }
	   | STAR type_qualifier { throw new NotImplementedException("parser.y:9063"); }
           | STAR { throw new NotImplementedException("parser.y:9068"); }
           ;

/* cv-qualifier plus C++11 ref-qualifier for non-static member functions */
cv_ref_qualifier : type_qualifier { throw new NotImplementedException("parser.y:9075"); }
	       | type_qualifier ref_qualifier { throw new NotImplementedException("parser.y:9078"); }
	       | ref_qualifier { throw new NotImplementedException("parser.y:9083"); }
	       ;

ref_qualifier : AND { throw new NotImplementedException("parser.y:9090"); }
	       | LAND { throw new NotImplementedException("parser.y:9094"); }
	       ;

type_qualifier : type_qualifier_raw { throw new NotImplementedException("parser.y:9100"); }
               | type_qualifier[in] type_qualifier_raw { throw new NotImplementedException("parser.y:9104"); }
               ;

type_qualifier_raw :  CONST_QUAL { throw new NotImplementedException("parser.y:9110"); }
                   |  VOLATILE { throw new NotImplementedException("parser.y:9111"); }
                   |  REGISTER { throw new NotImplementedException("parser.y:9112"); }
                   ;

/* Data type must be a built in type or an identifier for user-defined types
   This type can be preceded by a modifier. */

type            : rawtype %expect 4 { throw new NotImplementedException("parser.y:9118"); }
                ;

rawtype        : qualified_type
	       | type_right
	       | rawtype[in] ELLIPSIS { throw new NotImplementedException("parser.y:9126"); }
               ;

qualified_type : type_qualifier type_right { throw new NotImplementedException("parser.y:9132"); }
               | type_right type_qualifier { throw new NotImplementedException("parser.y:9136"); }
               | type_qualifier[type_qualifier1] type_right type_qualifier[type_qualifier2] { throw new NotImplementedException("parser.y:9140"); }
               ;

type_right     : keyword_type
               | idcolon %prec NAME_AS_TYPE %expect 1 { $$ = $idcolon; }
               ;

/* Each type_right but a name, all starting with a keyword. */
keyword_type   : primitive_type
               | TYPE_BOOL
               | TYPE_VOID
               | c_enum_key idcolon { throw new NotImplementedException("parser.y:9157"); }
               | cpptype idcolon %expect 1 { throw new NotImplementedException("parser.y:9158"); }
               | decltype
               ;

/* A type followed by an optional abstract declarator, such as 'int', 'int S::*' or 'int (*)(int)'. */
type_id        : type
               | type abstract_declarator { throw new NotImplementedException("parser.y:9166"); }
               ;

/* The optional default of an unnamed type template parameter. */
type_id_default : EQUAL type_id { $$ = $type_id; }
               | %empty { throw new NotImplementedException("parser.y:9175"); }
               ;

/* The type-id of an array type, as in 'template<Concept T = int[2]>', where the bounds are skipped as text.  A plain name
   followed by '[' is a subscript instead, which gives 'T[3]' the same text. */
array_type_id  : array_element_type LBRACKET { throw new NotImplementedException("parser.y:9180"); }
               | array_type_id[in] LBRACKET { throw new NotImplementedException("parser.y:9185"); }
               ;

array_element_type : keyword_type
               | qualified_type
               ;

/* The 'decltype(' that opens both 'decltype(expr)' and the 'decltype(auto)' placeholder matched by
   auto_type_holder.  The raw text of the operand is captured in this shared rule rather than in a mid-rule
   action of either alternative: a mid-rule action would run only after the parser had looked ahead one token
   to tell the two apart, and the captured text would then be missing the first token of the operand.  The bracket
   depth for recovering from a syntax error in the operand is taken here too. */
decltype_prefix : DECLTYPE LPAREN { throw new NotImplementedException("parser.y:9201"); }
               ;

decltype       : decltype_prefix[prefix] expr RPAREN { throw new NotImplementedException("parser.y:9209"); }
               /* An operand the expression grammar cannot parse, such as a lambda, is a syntax error recovered from by
                  skipping the rest of the operand, and the token the error was found at is discarded. */
               | decltype_prefix[prefix] error { throw new NotImplementedException("parser.y:9217"); }
               ;

primitive_type : primitive_type_list { throw new NotImplementedException("parser.y:9226"); }
               ;

primitive_type_list : type_specifier
               | type_specifier primitive_type_list[in] { throw new NotImplementedException("parser.y:9253"); }
               ; 


type_specifier : TYPE_INT { throw new NotImplementedException("parser.y:9307"); }
               | TYPE_SHORT { throw new NotImplementedException("parser.y:9311"); }
               | TYPE_LONG { throw new NotImplementedException("parser.y:9315"); }
               | TYPE_CHAR { throw new NotImplementedException("parser.y:9319"); }
               | TYPE_WCHAR { throw new NotImplementedException("parser.y:9323"); }
               | TYPE_FLOAT { throw new NotImplementedException("parser.y:9327"); }
               | TYPE_DOUBLE { throw new NotImplementedException("parser.y:9331"); }
               | TYPE_SIGNED { throw new NotImplementedException("parser.y:9335"); }
               | TYPE_UNSIGNED { throw new NotImplementedException("parser.y:9339"); }
               | TYPE_COMPLEX { throw new NotImplementedException("parser.y:9343"); }
               | TYPE_NON_ISO_INT8 { throw new NotImplementedException("parser.y:9347"); }
               | TYPE_NON_ISO_INT16 { throw new NotImplementedException("parser.y:9351"); }
               | TYPE_NON_ISO_INT32 { throw new NotImplementedException("parser.y:9355"); }
               | TYPE_NON_ISO_INT64 { throw new NotImplementedException("parser.y:9359"); }
               ;

definetype     : expr
               | default_delete
               ;

default_delete : deleted_definition
                | explicit_default
		;

/* For C++ deleted definition '= delete', optionally followed by the C++26 reason, such as '= delete("use g() instead")'.
   The value produced is always just "delete", so every rule reaching a deleted definition via 'default_delete' or
   'definetype' - including any rule added later, such as one for an 'auto' return type - accepts both spellings. */
deleted_definition : DELETE_KW deleted_reason { throw new NotImplementedException("parser.y:9376"); }
                ;

/* The C++26 reason for a deleted definition is diagnostic only, so it is parsed and discarded */
deleted_reason : LPAREN string RPAREN { throw new NotImplementedException("parser.y:9384"); }
               | %empty
               ;

/* For C++ explicitly defaulted functions '= default' */
explicit_default : DEFAULT { throw new NotImplementedException("parser.y:9391"); }
		;

/* Some stuff for handling enums */

ename          :  identifier
	       |  %empty { throw new NotImplementedException("parser.y:9401"); }
	       ;

constant_directives : constant_directive
		| constant_directive constant_directives
		;

optional_ignored_defines
		: constant_directives
		| %empty
		;

/* Enum lists - any #define macros (constant directives) within the enum list are ignored. Trailing commas accepted. */

/*
   Note that "_last" attribute is not supposed to be set on the last enum element, as might be expected from its name, but on the _first_ one, and _only_ on it,
   so we propagate it back to the first item while parsing and reset it on all the subsequent ones.
 */

enumlist	: enumlist_item { throw new NotImplementedException("parser.y:9420"); }
		| enumlist_item DOXYGENPOSTSTRING { throw new NotImplementedException("parser.y:9424"); }
		| enumlist_item DOXYGENSTRING { throw new NotImplementedException("parser.y:9429"); }
		| enumlist_item COMMA enumlist[in] { throw new NotImplementedException("parser.y:9435"); }
		| enumlist_item DOXYGENPOSTSTRING COMMA enumlist[in] { throw new NotImplementedException("parser.y:9445"); }
		| enumlist_item COMMA DOXYGENPOSTSTRING enumlist[in] { throw new NotImplementedException("parser.y:9456"); }
		| optional_ignored_defines { throw new NotImplementedException("parser.y:9467"); }
		;

enumlist_item	: optional_ignored_defines edecl_with_dox optional_ignored_defines { $$ = $edecl_with_dox; }
		;

edecl_with_dox	: edecl
		| DOXYGENSTRING edecl { throw new NotImplementedException("parser.y:9478"); }
		;

edecl          :  identifier { throw new NotImplementedException("parser.y:9484"); }
                 | identifier EQUAL etype { throw new NotImplementedException("parser.y:9492"); }
                 ;

etype            : expr { throw new NotImplementedException("parser.y:9520"); }
               ;

/* Arithmetic expressions.  Used for constants, C++ templates, and other cool stuff. */

expr           : valexpr
               | type %prec EXPR_TYPE { throw new NotImplementedException("parser.y:9539"); }
	       ;

/* member access expressions and function calls */
exprmem        : idcolon ARROW ID { throw new NotImplementedException("parser.y:9576"); }
               | THIS ARROW ID { throw new NotImplementedException("parser.y:9581"); }
	       | exprmem[in] ARROW ID { throw new NotImplementedException("parser.y:9589"); }
	       | idcolon PERIOD ID { throw new NotImplementedException("parser.y:9594"); }
	       | exprmem[in] PERIOD ID { throw new NotImplementedException("parser.y:9599"); }
               /* A subscript, whose index is skipped as text, see subscript_dtype().  Where a type-id can start, a name
                  followed by '[' is a type instead, see NAME_AS_TYPE. */
               | idcolon LBRACKET { throw new NotImplementedException("parser.y:9606"); }
               | exprmem[in] LBRACKET { throw new NotImplementedException("parser.y:9614"); }
               | exprstring LBRACKET { throw new NotImplementedException("parser.y:9618"); }
               /* The rare 'i[a]' spelling of 'a[i]'. */
               | exprnum LBRACKET { throw new NotImplementedException("parser.y:9623"); }
	       | exprmem[in] LPAREN { throw new NotImplementedException("parser.y:9627"); }
	       | type LPAREN { throw new NotImplementedException("parser.y:9634"); }
	       /* The C++11 functional cast with a braced initialiser, such as 'long{3}' or 'Pt{1, 2}'.  Unlike the
		* parenthesised form it is never a function call. */
	       | type LBRACE { throw new NotImplementedException("parser.y:9675"); }
	       ;

/* ------------------------------------------------------------
   C++20 constraint-expression and requires-expression productions.

   The constraint grammar has its own logical-or / logical-and / primary
   layering, distinct from the regular C++ expression grammar (which uses
   '||' and '&&' too but reaches them through valexpr).  Keeping the two
   subgrammars disjoint avoids shift/reduce conflicts: nothing in the
   constraint subgrammar reduces from valexpr or vice versa.

   constraint_primary uses idcolon directly for concept-ids; idcolon's
   existing 'identifier less_valparms_greater' alternative covers
   concept-id template-argument-lists like 'Numeric<T>' without needing
   a separate LESSTHAN production here.

   The requirement-body of a requires-expression is captured opaquely at
   the scanner level: SWIG does not need to evaluate the individual
   requirements, and reusing valexpr inside the requirement grammar
   would reintroduce expression vs constraint conflicts.  parse_requirement_seq()
   in cscanner.c walks the captured text and returns a chain of structured
   "requirement" nodes (kind="simple"/"type"/"compound"/"nested").
   ------------------------------------------------------------ */
constraint     : constraint_or
               ;

constraint_or  : constraint_and
               | constraint_or LOR constraint_and { throw new NotImplementedException("parser.y:9719"); }
               ;

constraint_and : constraint_primary
               | constraint_and LAND constraint_primary { throw new NotImplementedException("parser.y:9725"); }
               ;

constraint_primary : idcolon { throw new NotImplementedException("parser.y:9730"); }
               | LPAREN <node>{ $$ = default; throw new NotImplementedException("parser.y:9736"); }[atom] { $$ = $atom; }
               | NUM_BOOL { throw new NotImplementedException("parser.y:9754"); }
               | requires_expression { throw new NotImplementedException("parser.y:9760"); }
               ;

requires_expression : REQUIRES requirement_parameter_list_opt requirement_body { throw new NotImplementedException("parser.y:9766"); }
               ;

requirement_parameter_list_opt : LPAREN parms RPAREN { $$ = $parms; }
               | %empty { throw new NotImplementedException("parser.y:9786"); }
               ;

requirement_body : LBRACE { throw new NotImplementedException("parser.y:9791"); }
               ;

/* Non-compound expression */
exprsimple     : exprnum
               | exprmem
               /* SWIG's scanner used to hand 'this' to the parser as an ordinary identifier and now returns a
                  keyword token for it, so the expression grammar needs the token where the identifier used to
                  arrive: a default member initialiser such as 'Node *parent = this;'.  SWIG has no value for it,
                  only the text. */
               | THIS { throw new NotImplementedException("parser.y:9805"); }
               | exprstring
	       | CHARCONST { throw new NotImplementedException("parser.y:9816"); }
	       | WCHARCONST { throw new NotImplementedException("parser.y:9830"); }

               | sizeof_paren
	       /* alignof(T) always has type size_t. */
	       | ALIGNOF LPAREN { throw new NotImplementedException("parser.y:9848"); }
	       /* noexcept(X) always has type bool. */
	       | NOEXCEPT LPAREN { throw new NotImplementedException("parser.y:9856"); }
	       | SIZEOF ELLIPSIS LPAREN identifier RPAREN { throw new NotImplementedException("parser.y:9863"); }
	       /* `sizeof expr` without parentheses is valid for an expression,
		* but not for a type.  This doesn't support `sizeof x` (or
		* `sizeof <unaryop> x` but that's unlikely to be seen in real
		* code).
		*/
	       | SIZEOF exprsimple[in] { throw new NotImplementedException("parser.y:9873"); }
               ;

/* In 'sizeof(X)' X can be a type or an expression.  X is not parsed, as the type of sizeof is always size_t, which SWIG
   handles as T_ULONG, so the text up to the closing ')' is skipped and used in the value of the expression.  A subscript
   or member access after it, as in the array count 'sizeof(a) / sizeof(a)[0]' or in 'sizeof (p)->m', is part of the
   operand, 'sizeof((a)[0])' or 'sizeof((p)->m)'. */
sizeof_paren   : SIZEOF LPAREN { throw new NotImplementedException("parser.y:9884"); }
               | sizeof_paren[in] LBRACKET { throw new NotImplementedException("parser.y:9891"); }
               | sizeof_paren[in] PERIOD ID { throw new NotImplementedException("parser.y:9896"); }
               | sizeof_paren[in] ARROW ID { throw new NotImplementedException("parser.y:9900"); }
               ;

valexpr        : exprsimple
	       | exprcompound

/* ------------------------------------------------------------
   C++20 requires-expression as a primary.  The structured node is built by
   the requires_expression production but its children do not affect the
   value position semantics: SWIG cannot evaluate the requirement body, so
   the val rendered for downstream is an empty string typed as bool, and
   the C++ compiler decides at instantiation time whether the expression
   is true or false.
   ------------------------------------------------------------ */
               | requires_expression { throw new NotImplementedException("parser.y:9917"); }

/* grouping */
               |  LPAREN expr RPAREN %prec CAST { throw new NotImplementedException("parser.y:9925"); }
               /* A subscript of a parenthesised expression, not an exprmem, which would make 'sizeof (x)[0]' ambiguous. */
               | LPAREN expr RPAREN LBRACKET { throw new NotImplementedException("parser.y:9939"); }

/* A few common casting operations */

               | LPAREN expr[lhs] RPAREN expr[rhs] %prec CAST { throw new NotImplementedException("parser.y:9948"); }
               | LPAREN expr[lhs] pointer RPAREN expr[rhs] %prec CAST { throw new NotImplementedException("parser.y:9993"); }
               | LPAREN expr[lhs] AND RPAREN expr[rhs] %prec CAST { throw new NotImplementedException("parser.y:10008"); }
               | LPAREN expr[lhs] LAND RPAREN expr[rhs] %prec CAST { throw new NotImplementedException("parser.y:10021"); }
               | LPAREN expr[lhs] pointer AND RPAREN expr[rhs] %prec CAST { throw new NotImplementedException("parser.y:10034"); }
               | LPAREN expr[lhs] pointer LAND RPAREN expr[rhs] %prec CAST { throw new NotImplementedException("parser.y:10048"); }
               | AND expr { throw new NotImplementedException("parser.y:10062"); }
               | STAR expr { throw new NotImplementedException("parser.y:10091"); }
	       ;

exprnum        :  NUM_INT
               |  NUM_DOUBLE
               |  NUM_FLOAT
               |  NUM_LONGDOUBLE
               |  NUM_UNSIGNED
               |  NUM_LONG
               |  NUM_ULONG
               |  NUM_LONGLONG
               |  NUM_ULONGLONG
               |  NUM_BOOL
               ;

exprstring     : string_literal { throw new NotImplementedException("parser.y:10132"); }
               | wstring { throw new NotImplementedException("parser.y:10141"); }
               ;

exprcompound   : expr[lhs] PLUS expr[rhs] { throw new NotImplementedException("parser.y:10151"); }
               | expr[lhs] MINUS expr[rhs] { throw new NotImplementedException("parser.y:10156"); }
               | expr[lhs] STAR expr[rhs] { throw new NotImplementedException("parser.y:10161"); }
               | expr[lhs] SLASH expr[rhs] { throw new NotImplementedException("parser.y:10166"); }
               | expr[lhs] MODULO expr[rhs] { throw new NotImplementedException("parser.y:10171"); }
               | expr[lhs] AND expr[rhs] { throw new NotImplementedException("parser.y:10176"); }
               | expr[lhs] OR expr[rhs] { throw new NotImplementedException("parser.y:10181"); }
               | expr[lhs] XOR expr[rhs] { throw new NotImplementedException("parser.y:10186"); }
               | expr[lhs] LSHIFT expr[rhs] { throw new NotImplementedException("parser.y:10191"); }
               | expr[lhs] RSHIFT expr[rhs] { throw new NotImplementedException("parser.y:10196"); }
               | expr[lhs] LAND expr[rhs] { throw new NotImplementedException("parser.y:10201"); }
               | expr[lhs] LOR expr[rhs] { throw new NotImplementedException("parser.y:10206"); }
               | expr[lhs] EQUALTO expr[rhs] { throw new NotImplementedException("parser.y:10211"); }
               | expr[lhs] NOTEQUALTO expr[rhs] { throw new NotImplementedException("parser.y:10216"); }
	       /* Trying to parse `>` in the general case results in conflicts
		* in the parser, but all user-reported cases are actually inside
		* parentheses and we can handle that case.
		*/
	       | LPAREN expr[lhs] GREATERTHAN expr[rhs] RPAREN { throw new NotImplementedException("parser.y:10225"); }

	       /* Similarly for `<` except trying to handle exprcompound on the
		* left side gives a shift/reduce conflict, so also restrict
		* handling to non-compound subexpressions there.  Again this
		* covers all user-reported cases.
		*/
               | LPAREN exprsimple[lhs] LESSTHAN expr[rhs] RPAREN { throw new NotImplementedException("parser.y:10236"); }
               | expr[lhs] GREATERTHANOREQUALTO expr[rhs] { throw new NotImplementedException("parser.y:10241"); }
               | expr[lhs] LESSTHANOREQUALTO expr[rhs] { throw new NotImplementedException("parser.y:10246"); }

	       // C++17 fold expressions.
	       //
	       // We don't handle unary left fold currently, since the obvious
	       // approach introduces shift/reduce conflicts.  (Binary folds
	       // should be handled by composition of expressions.)
	       //
	       // Fold expressions using the following operators are not
	       // currently handled (because we don't actually seem to handle
	       // these operators in expressions at all!):
	       //
	       // = += -= *= /= %= ^= &= |= <<= >>= , .* ->*.
	       | expr[lhs] PLUS ELLIPSIS { throw new NotImplementedException("parser.y:10263"); }
	       | expr[lhs] MINUS ELLIPSIS { throw new NotImplementedException("parser.y:10268"); }
	       | expr[lhs] STAR ELLIPSIS { throw new NotImplementedException("parser.y:10273"); }
	       | expr[lhs] SLASH ELLIPSIS { throw new NotImplementedException("parser.y:10278"); }
	       | expr[lhs] MODULO ELLIPSIS { throw new NotImplementedException("parser.y:10283"); }
	       | expr[lhs] AND ELLIPSIS { throw new NotImplementedException("parser.y:10288"); }
	       | expr[lhs] OR ELLIPSIS { throw new NotImplementedException("parser.y:10293"); }
	       | expr[lhs] XOR ELLIPSIS { throw new NotImplementedException("parser.y:10298"); }
	       | expr[lhs] LSHIFT ELLIPSIS { throw new NotImplementedException("parser.y:10303"); }
	       | expr[lhs] RSHIFT ELLIPSIS { throw new NotImplementedException("parser.y:10308"); }
	       | expr[lhs] LAND ELLIPSIS { throw new NotImplementedException("parser.y:10313"); }
	       | expr[lhs] LOR ELLIPSIS { throw new NotImplementedException("parser.y:10318"); }
	       | expr[lhs] EQUALTO ELLIPSIS { throw new NotImplementedException("parser.y:10323"); }
	       | expr[lhs] NOTEQUALTO ELLIPSIS { throw new NotImplementedException("parser.y:10328"); }
	       /* Trying to parse `>` in the general case results in conflicts
		* in the parser, but all user-reported cases are actually inside
		* parentheses and we can handle that case.
		*/
	       | LPAREN expr[lhs] GREATERTHAN ELLIPSIS RPAREN { throw new NotImplementedException("parser.y:10337"); }
	       /* Similarly for `<` except trying to handle exprcompound on the
		* left side gives a shift/reduce conflict, so also restrict
		* handling to non-compound subexpressions there.  Again this
		* covers all user-reported cases.
		*/
	       | LPAREN exprsimple[lhs] LESSTHAN ELLIPSIS RPAREN { throw new NotImplementedException("parser.y:10347"); }
	       | expr[lhs] GREATERTHANOREQUALTO ELLIPSIS { throw new NotImplementedException("parser.y:10352"); }
	       | expr[lhs] LESSTHANOREQUALTO ELLIPSIS { throw new NotImplementedException("parser.y:10357"); }

	       | expr[lhs] LESSEQUALGREATER expr[rhs] { throw new NotImplementedException("parser.y:10363"); }
	       | expr[expr1] QUESTIONMARK expr[expr2] COLON expr[expr3] %prec QUESTIONMARK { throw new NotImplementedException("parser.y:10378"); }
               | MINUS expr[in] %prec UMINUS { throw new NotImplementedException("parser.y:10385"); }
               | PLUS expr[in] %prec UMINUS { throw new NotImplementedException("parser.y:10411"); }
               | NOT expr[in] { throw new NotImplementedException("parser.y:10422"); }
               | LNOT expr[in] { throw new NotImplementedException("parser.y:10427"); }
               ;

variadic_opt  : ELLIPSIS { throw new NotImplementedException("parser.y:10434"); }
	      | %empty { throw new NotImplementedException("parser.y:10437"); }
	      ;

inherit        : raw_inherit
               ;

raw_inherit     : COLON { throw new NotImplementedException("parser.y:10445"); } base_list { throw new NotImplementedException("parser.y:10445"); }
                | %empty { throw new NotImplementedException("parser.y:10446"); }
                ;

base_list      : base_specifier { throw new NotImplementedException("parser.y:10449"); }

               | base_list[in] COMMA base_specifier { throw new NotImplementedException("parser.y:10466"); }
               ;

base_specifier : opt_virtual <intvalue>{ $$ = default; throw new NotImplementedException("parser.y:10475"); }[line] idcolon variadic_opt { throw new NotImplementedException("parser.y:10477"); }
	       | opt_virtual access_specifier <intvalue>{ $$ = default; throw new NotImplementedException("parser.y:10494"); }[line] opt_virtual idcolon variadic_opt { throw new NotImplementedException("parser.y:10496"); }
               ;

access_specifier :  PUBLIC { throw new NotImplementedException("parser.y:10513"); }
               | PRIVATE { throw new NotImplementedException("parser.y:10514"); }
               | PROTECTED { throw new NotImplementedException("parser.y:10515"); }
               ;

templcpptype   : CLASS variadic_opt { throw new NotImplementedException("parser.y:10518"); }
               | TYPENAME variadic_opt { throw new NotImplementedException("parser.y:10523"); }
               ;

cpptype        : templcpptype
               | STRUCT { throw new NotImplementedException("parser.y:10531"); }
               | UNION { throw new NotImplementedException("parser.y:10535"); }
               ;

classkey       : CLASS { throw new NotImplementedException("parser.y:10541"); }
               | STRUCT { throw new NotImplementedException("parser.y:10544"); }
               | UNION { throw new NotImplementedException("parser.y:10547"); }
               ;

classkeyopt    : classkey
               | %empty
               ;

opt_virtual    : VIRTUAL
               | %empty
               ;

virt_specifier_seq : OVERRIDE { throw new NotImplementedException("parser.y:10560"); }
	       | FINAL { throw new NotImplementedException("parser.y:10563"); }
	       | FINAL OVERRIDE { throw new NotImplementedException("parser.y:10566"); }
	       | OVERRIDE FINAL { throw new NotImplementedException("parser.y:10569"); }
               ;

virt_specifier_seq_opt : virt_specifier_seq
               | %empty { throw new NotImplementedException("parser.y:10575"); }
               ;

/* ------------------------------------------------------------
   Optional C++20 prefix requires-clause that may appear between the closing
   '>' of a template parameter list and the constrained declaration.  The
   constraint expression is parsed structurally as a constraint subtree, so
   the wrapping cpp_template_decl rule can attach it to the resulting node.
   Returns NULL when no clause is present.
   ------------------------------------------------------------ */
requires_clause_opt : REQUIRES constraint { $$ = $constraint; }
               | %empty { throw new NotImplementedException("parser.y:10590"); }
               ;

class_virt_specifier_opt : FINAL { throw new NotImplementedException("parser.y:10595"); }
               | %empty { throw new NotImplementedException("parser.y:10598"); }
               ;

/* A 'throw' or 'noexcept' specifier, which is exception_specification without its virt-specifiers, for the end of a
   function declarator in the parentheses of another declarator or in an abstract declarator. */
exception_specification_no_virt_specifier : THROW LPAREN parms RPAREN { throw new NotImplementedException("parser.y:10605"); }
               | NOEXCEPT { throw new NotImplementedException("parser.y:10610"); }
               | NOEXCEPT LPAREN expr RPAREN { throw new NotImplementedException("parser.y:10614"); }
               ;

exception_specification : exception_specification_no_virt_specifier
	       | virt_specifier_seq { throw new NotImplementedException("parser.y:10621"); }
	       | THROW LPAREN parms RPAREN virt_specifier_seq { throw new NotImplementedException("parser.y:10625"); }
	       | NOEXCEPT virt_specifier_seq { throw new NotImplementedException("parser.y:10631"); }
	       ;	

/* The qualifiers that can end a function declarator in the parentheses of another declarator, as for the member
   function f in:
     int (*f() const noexcept)(int);
   They are those of qualifiers_exception_specification except for a virt-specifier, which follows the whole declarator. */
function_qualifiers : cv_ref_qualifier { throw new NotImplementedException("parser.y:10642"); }
               | exception_specification_no_virt_specifier
               | cv_ref_qualifier exception_specification_no_virt_specifier { throw new NotImplementedException("parser.y:10648"); }
               ;

qualifiers_exception_specification : cv_ref_qualifier { throw new NotImplementedException("parser.y:10655"); }
               | exception_specification { $$ = $exception_specification; }
               | cv_ref_qualifier exception_specification { throw new NotImplementedException("parser.y:10663"); }
               ;

/* A virt-specifier-seq follows a trailing requires-clause, as in 'int m() requires C<T> final;', never precedes it.
 * Without a requires-clause it comes through qualifiers_exception_specification, as it always has. */
cpp_const      : qualifiers_exception_specification
               | qualifiers_exception_specification REQUIRES constraint virt_specifier_seq_opt { throw new NotImplementedException("parser.y:10673"); }
               | REQUIRES constraint virt_specifier_seq_opt { throw new NotImplementedException("parser.y:10679"); }
               | %empty { throw new NotImplementedException("parser.y:10684"); }
               ;

ctor_end       : cpp_const ctor_initializer SEMI { throw new NotImplementedException("parser.y:10689"); }
               | cpp_const ctor_initializer LBRACE { throw new NotImplementedException("parser.y:10700"); }
               | LPAREN parms RPAREN cpp_const def_args SEMI { throw new NotImplementedException("parser.y:10711"); }
               | LPAREN parms RPAREN cpp_const LBRACE { throw new NotImplementedException("parser.y:10718"); }
               | EQUAL definetype SEMI { throw new NotImplementedException("parser.y:10722"); }
               | exception_specification EQUAL default_delete SEMI { throw new NotImplementedException("parser.y:10728"); }
               ;

ctor_initializer : COLON mem_initializer_list
               | %empty
               ;

mem_initializer_list : mem_initializer
               | mem_initializer_list COMMA mem_initializer
               | mem_initializer ELLIPSIS
               | mem_initializer_list COMMA mem_initializer ELLIPSIS
               ;

mem_initializer : idcolon LPAREN { throw new NotImplementedException("parser.y:10752"); }
                /* Uniform initialization in C++11.
		   Example:
                   struct MyStruct {
                     MyStruct(int x, double y) : x_{x}, y_{y} {}
                     int x_;
                     double y_;
                   };
                */
                | idcolon LBRACE { throw new NotImplementedException("parser.y:10764"); }
                ;

less_valparms_greater : LESSTHAN valparms GREATERTHAN { throw new NotImplementedException("parser.y:10770"); }
		;

/* Identifiers including the C++11 identifiers with special meaning */
identifier     : ID
	       | OVERRIDE { throw new NotImplementedException("parser.y:10780"); }
	       | FINAL { throw new NotImplementedException("parser.y:10781"); }
	       ;

idstring       : identifier
               | default_delete { throw new NotImplementedException("parser.y:10785"); }
               | string { throw new NotImplementedException("parser.y:10786"); }
               ;

idstringopt    : idstring
               | %empty { throw new NotImplementedException("parser.y:10790"); }
               ;

idcolon        : idtemplate idcolontail { throw new NotImplementedException("parser.y:10793"); }
               | NONID DCOLON idtemplatetemplate idcolontail { throw new NotImplementedException("parser.y:10797"); }
               | idtemplate { throw new NotImplementedException("parser.y:10801"); }
               | NONID DCOLON idtemplatetemplate { throw new NotImplementedException("parser.y:10804"); }
               | OPERATOR %expect 1 { $$ = $OPERATOR; }
               | OPERATOR less_valparms_greater { throw new NotImplementedException("parser.y:10810"); }
               | NONID DCOLON OPERATOR { throw new NotImplementedException("parser.y:10815"); }
               ;

idcolontail    : DCOLON idtemplatetemplate idcolontail[in] { throw new NotImplementedException("parser.y:10821"); }
               | DCOLON idtemplatetemplate { throw new NotImplementedException("parser.y:10825"); }
               | DCOLON OPERATOR { throw new NotImplementedException("parser.y:10828"); }
               | DCNOT idtemplate { throw new NotImplementedException("parser.y:10832"); }
               ;


idtemplate    : identifier %prec NAME_AS_TYPE { throw new NotImplementedException("parser.y:10838"); }
	      | identifier less_valparms_greater { throw new NotImplementedException("parser.y:10841"); }
              ;

idtemplatetemplate : idtemplate
	      | TEMPLATE identifier less_valparms_greater { throw new NotImplementedException("parser.y:10849"); }
              ;

/* Identifier, but no templates */
idcolonnt     : identifier idcolontailnt { throw new NotImplementedException("parser.y:10857"); }
               | NONID DCOLON identifier idcolontailnt { throw new NotImplementedException("parser.y:10861"); }
               | identifier { throw new NotImplementedException("parser.y:10865"); }     
               | NONID DCOLON identifier { throw new NotImplementedException("parser.y:10868"); }
               | OPERATOR { $$ = $OPERATOR; }
               | NONID DCOLON OPERATOR { throw new NotImplementedException("parser.y:10874"); }
               ;

idcolontailnt   : DCOLON identifier idcolontailnt[in] { throw new NotImplementedException("parser.y:10880"); }
               | DCOLON identifier { throw new NotImplementedException("parser.y:10884"); }
               | DCOLON OPERATOR { throw new NotImplementedException("parser.y:10887"); }
               | DCNOT identifier { throw new NotImplementedException("parser.y:10891"); }
               ;

/* Concatenated strings.  A directive only needs the text, while an expression also needs the encoding prefix. */
string         : string_literal { throw new NotImplementedException("parser.y:10897"); }
               ;
string_literal : string_literal[in] STRING { throw new NotImplementedException("parser.y:10902"); }
	       | STRING
	       ;
wstring	       : wstring[in] WSTRING { throw new NotImplementedException("parser.y:10908"); }
	       | wstring[in] STRING { throw new NotImplementedException("parser.y:10913"); }
               | string_literal[in] WSTRING { throw new NotImplementedException("parser.y:10918"); }
	       | WSTRING
	       ;

stringbrace    : string
               | LBRACE { throw new NotImplementedException("parser.y:10927"); }
              | HBLOCK
               ;

options        : LPAREN kwargs RPAREN { throw new NotImplementedException("parser.y:10934"); }   
               | %empty { throw new NotImplementedException("parser.y:10947"); };

 
/* Keyword arguments */
kwargs	       : kwargs_builder { throw new NotImplementedException("parser.y:10951"); }
	       ;

kwargs_builder : idstring EQUAL stringnum { throw new NotImplementedException("parser.y:10956"); }
	       | kwargs_builder[in] COMMA idstring EQUAL stringnum { throw new NotImplementedException("parser.y:10963"); }
	       | idstring { throw new NotImplementedException("parser.y:10972"); }
	       | kwargs_builder[in] COMMA idstring { throw new NotImplementedException("parser.y:10977"); }
	       | idstring EQUAL stringtype { throw new NotImplementedException("parser.y:10984"); }
	       | kwargs_builder[in] COMMA idstring EQUAL stringtype { throw new NotImplementedException("parser.y:10989"); }
	       ;

stringnum      : string
               | exprnum { throw new NotImplementedException("parser.y:10999"); }
               ;

