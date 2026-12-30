// The extensions for a C++ header without %template: kind="generic", enumtypedef, converted default arguments, anonymous unions and inline arrays.
%module(imclassname="Native") direct
%nodefaultctor;
%nodefaultdtor;
%feature("compactdefaultargs");
%feature("cs:defaultargs", "convert");
%feature("enumtypedef", "_");
%pragma(csharp) inlinearrays="public"
%pragma(csharp) moduleclassmodifiers="public static unsafe partial class"
%pragma(csharp) imclassclassmodifiers="internal static unsafe partial class"
%typemap(csimports) SWIGTYPE "using System.Runtime.CompilerServices;"
%rename("$ignore", %$istypedef) "";
%rename("%(pascalcase)s", %$isenum) "";
%typemap(csclassmodifiers, kind="value") SWIGTYPE "public unsafe partial struct"
%typemap(csbody) SWIGTYPE ""
%typemap(csconstruct) SWIGTYPE " { this = *($csclassname*)$imcall; }\n"
%typemap(csinterfaces) SWIGTYPE ""
%typemap(csdispose) SWIGTYPE ""
%typemap(csdisposing, methodname="Dispose", methodmodifiers="//", parameters="") SWIGTYPE ""
%typemap(csclassmodifiers, kind="generic") Vec "public unsafe partial struct"
%typemap(cscode) Vec "  public readonly ref T this[int index] => ref Data[index];\n"
%typemap(csfield) int "int"
%typemap(csfield) float "float"
%typemap(csfield) const char* "byte*"
%typemap(csfield) SWIGTYPE, enum SWIGTYPE "$csclassname"
%typemap(csfield) SWIGTYPE* "$csclassname*"
%typemap(csfield) int[ANY] "InlineArray$1_dim0<int>"
%typemap(cstype) const char* "byte*"
%typemap(csin) const char* "$csinput"
%typemap(cstype) int* "ref int"
%typemap(csin, pre="    fixed (int* p_$csinput = &$csinput)") int* "p_$csinput"
%typemap(cstype) const Part& "in $csclassname"
%typemap(csin, pre="    fixed (Part* p_$csinput = &$csinput)") const Part& "(global::System.IntPtr)p_$csinput"
%typemap(imtype) const Part& "global::System.IntPtr"
%typemap(in) const Part& "$1 = ($1_ltype)$input;"
%typemap(imtype) const char* "byte*"
%typemap(imtype) int* "int*"
%typemap(csout, excode="") int "{ return $imcall; }"

%{
#include <cfloat>
%}
%inline %{
template <typename T> struct Vec { int Size; T *Data; };
template <typename T, int N> struct Pool { Vec<T *> Blocks; };
typedef int Mode;
enum Mode_ { Mode_A, Mode_B };
struct Part {
  int X;
  Part(int x = 0) : X(x) {}
};
struct Item {
  Mode Kind;
  union { int I; float F; };
  union { Part *P; const char *S; };
  Vec<int> Numbers;
  Vec<Part> Parts;
  Vec<Part *> Pointers;
  Vec<const char *> Names;
  Vec<Mode> Modes;
  int Small[3], Large[20];
};
inline int constants(int a = -1, float b = 1.f, float c = FLT_MAX, Mode d = 0, Mode e = 1, Mode f = Mode_B, bool g = true, const Part &i = Part()) { return a; }
inline int shorter(int a, const char *text = "%d", int b = 2, int *p = NULL, const Part &c = Part(7), int d = 0) { return a; }
%}
