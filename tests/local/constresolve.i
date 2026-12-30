// %feature("cs:constresolve"): the names of enum items in a value of a different item.
%module constresolve
%csconst(1);
%feature("cs:constresolve", "1");
%rename("%(pascalcase)s", %$isenumitem) "";
%rename(Renamed) N::Original;
%typemap(csbase) N::Wide "uint"
%ignore N::HIDDEN;

namespace N {
  enum Narrow : unsigned char { NARROW_ONE = 1u, NARROW_TWO = NARROW_ONE << 1u, NARROW_ALL = NARROW_ONE | N::NARROW_TWO | 0x10u };
  enum class Scoped { FIRST = 3, SECOND = FIRST, THIRD };
  enum Later { LATER_ONE = 7, LATER_CHAR = 'N' | 0x100 };
  enum Wide { WIDE_BIT = 1u << 31u, WIDE_BOTH = WIDE_BIT | 1u, WIDE_LATER = LATER_ONE };
  enum Original { ORIGINAL_ONE = 5, HIDDEN = 6 };
  struct Outer {
    enum Inner { INNER_ONE = NARROW_ONE | WIDE_LATER, INNER_TWO = (int)Scoped::SECOND, INNER_THREE = Inner::INNER_ONE };
    enum { OUTER_CONST = INNER_TWO };
  };
}
enum { GLOBAL_CONST = N::NARROW_TWO, GLOBAL_NEXT = GLOBAL_CONST };
namespace N {
  enum Last { LAST_INNER = Outer::INNER_ONE, LAST_RENAMED = Original::ORIGINAL_ONE, LAST_CONST = Outer::OUTER_CONST, LAST_GLOBAL = GLOBAL_CONST + 1 };
}
%csenum(simple) Simple;
%typemap(cstype) Simple "int"
enum Simple { SIMPLE_ONE = 2, SIMPLE_TWO = SIMPLE_ONE | N::LATER_ONE };
enum User { USER_ONE = SIMPLE_TWO };

// Without the feature, the value is the C++ text.
%feature("cs:constresolve", "0") RAW_ONE;
enum Raw { RAW_ONE = N::NARROW_ONE };

// The parser gives the same text for NARROW_ONE and N::NARROW_ONE here. The value does not change, because it is ambiguous.
%feature("cs:constresolve", "1");
namespace N { enum class Ambiguous { NARROW_ONE = 3, SECOND = NARROW_ONE }; }
