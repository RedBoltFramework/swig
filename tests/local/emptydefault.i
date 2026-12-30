// %feature("cs:defaultargs", "convert"): the default argument {}
%module(imclassname="Native") emptydefault
%feature("compactdefaultargs");
%feature("cs:defaultargs", "convert");
%nodefaultctor;
%nodefaultdtor;
%typemap(csclassmodifiers, kind="handle") SWIGTYPE "public readonly unsafe partial struct"
%typemap(csclassmodifiers, kind="value") Value "public unsafe partial struct"
%typemap(csfield) int "int"
%typemap(csbody) SWIGTYPE ""
%typemap(csinterfaces) SWIGTYPE ""
%typemap(csdispose) SWIGTYPE ""
%typemap(csdisposing, methodname="Dispose", methodmodifiers="//", parameters="") SWIGTYPE ""
%typemap(cstype) const SWIGTYPE& "$csclassname"
%typemap(cstype) const Value& "in $csclassname"
%typemap(cstype) int* "int*"
%typemap(csin) const SWIGTYPE& "$csinput.Pointer"
%typemap(csin, empty="default") const Filter& "$csinput.Pointer"
%inline %{
enum Mode { Off, On };
struct Filter { virtual ~Filter() {} };
struct Handle { int a = 1; };
struct Value { int a = 1; };
void filter(int a, const Filter &f = { }) {}
void handle(int a, const Handle &h = {}) {}   // warning 832: a null reference is not a default
void value(int a, const Value &v = {}) {}
void scalars(int a = {}, unsigned int b = { }, Mode mode = {}, int *pointer = {}) {}
%}
