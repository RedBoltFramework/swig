// The errors of a union with kind="value"
%module valueunion_bad
%feature("unnamedtype", "Type");
%typemap(csclassmodifiers, kind="value") SWIGTYPE "public unsafe partial struct"
%typemap(csfield) int "int"
union Bits { int a : 3; int b; };
struct Outer { union { int a : 3; int b; } bits; };
