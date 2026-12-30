// The errors of kind="value" and of a different kind
%module valueclass_bad
%typemap(csclassmodifiers, kind="value") SWIGTYPE "public unsafe partial struct"
%typemap(csfield) int "int"
struct A { int a; };
struct B { int b; };
struct TwoBases : A, B { int c; };
struct Bitfield { long double a : 3; };
struct NoTypemap { double a; };
%typemap(csclassmodifiers) Plain "public class"
struct Plain { int a; };
struct PlainBase : Plain { int b; };
%typemap(csclassmodifiers, kind="other") Unknown "public class"
struct Unknown { };
