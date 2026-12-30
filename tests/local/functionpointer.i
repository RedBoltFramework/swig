// $csfunctionpointer: the C# function pointer type of a C function pointer
%module(imclassname="Native") functionpointer
%nodefaultctor;
%nodefaultdtor;
%typemap(csclassmodifiers, kind="value") SWIGTYPE "public unsafe partial struct"
%typemap(csclassmodifiers) SWIGTYPE*, SWIGTYPE (*)(ANY) "public class"
%typemap(csbody) SWIGTYPE ""
%typemap(csinterfaces) SWIGTYPE ""
%typemap(csdispose) SWIGTYPE ""
%typemap(csdisposing, methodname="Dispose", methodmodifiers="//", parameters="") SWIGTYPE ""
%typemap(csfield) int "int"
%typemap(csfield) unsigned int, Mask "uint"
%typemap(csfield) Id "MyId"               // The name of a typedef has its own typemap.
%typemap(csfield) float "float"
%typemap(csfield) float*, const float* "float*"
%typemap(csfield) char* "byte*"
%typemap(csfield) void* "void*"
%typemap(csfield) Item, enum SWIGTYPE "$csclassname"
%typemap(csfield) SWIGTYPE* "$csclassname*"
%typemap(csfield) SWIGTYPE (*)(ANY) "$csfunctionpointer"
%typemap(csfield) SWIGTYPE (*[ANY])(ANY) "global::System.Runtime.CompilerServices.InlineArray$1_dim0<nint>"
%typemap(csfield) SWIGTYPE (**)(ANY) "$csfunctionpointer*"
%typemap(imtype) SWIGTYPE (*)(ANY) "$csfunctionpointer"
%typemap(cstype) SWIGTYPE (*)(ANY) "$csfunctionpointer"
%typemap(csin) SWIGTYPE (*)(ANY) "$csinput"
%typemap(csout, excode="") SWIGTYPE (*)(ANY) { return ($csfunctionpointer)$imcall; }
%typemap(csvarout, excode="") SWIGTYPE (*)(ANY) " get => ($csfunctionpointer)$imcall; "
%typemap(imtype) SWIGTYPE (**)(ANY) "$csfunctionpointer*"
%typemap(cstype) SWIGTYPE (**)(ANY) "$csfunctionpointer*"
%typemap(csin) SWIGTYPE (**)(ANY) "$csinput"
%pragma(csharp) imclassclassmodifiers="public unsafe class"
%pragma(csharp) moduleclassmodifiers="public unsafe class"

%{
#include <cstdarg>
%}
%inline %{
typedef unsigned int Mask;
typedef unsigned int Id;
typedef float Matrix[16];
enum Mode { Off, On };
struct Item { int value; };
typedef void (*Simple)(int);
typedef Simple Alias;
typedef void Function(int code);          // Box2D: a typedef of the function
typedef Item *(*Find)(const char *name, Mode mode, Item value, const Item &reference, void *data);
typedef long long (*Fallback)(long long); // no csfield: cstype
typedef float (*Arrays)(const float point[3], Matrix matrix, Mask mask, Id id);
typedef void (*Log)(const char *format, ...);
typedef void (*Nested)(Simple first, Function *second, void (*third)(void), Log log, Simple *fourth);
struct Callbacks {
  Simple simple;
  Alias alias;
  Function *function;
  Find find;
  Fallback fallback;
  Arrays arrays;
  Log log;
  Nested nested;
  Simple *pointer;
  Simple table[4];
  int (*direct)(void);
};
extern Simple variable;
Simple exchange(Function *callback, Simple *pointer);
%}
void log(void (*callback)(const char *format, va_list arguments));
%{
Simple variable;
Simple exchange(Function *callback, Simple *) { return callback; }
void log(void (*)(const char *, va_list)) {}
%}
