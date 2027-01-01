// The mirror structs of the static_assert: Size and Pack of the C# struct, the type below an enum, and an external C# type.
%module(imclassname="Native") layout_model
%nodefaultctor;
%nodefaultdtor;
%typemap(csclassmodifiers, kind="value") SWIGTYPE "public unsafe partial struct"
%typemap(csbody) SWIGTYPE ""
%typemap(csinterfaces) SWIGTYPE ""
%typemap(csdispose) SWIGTYPE ""
%typemap(csdisposing, methodname="Dispose", methodmodifiers="//", parameters="") SWIGTYPE ""
%typemap(csfield) int "int"
%typemap(csfield) char "byte"
%typemap(csfield) enum SWIGTYPE "$csclassname"
%typemap(csfield) Vec "global::Types.Vec"
%typemap(csfield) Wire, Wide "$csclassname"
%typemap(csfield) Small [ANY] "InlineArray$1_dim0<Small>"
%typemap(csattributes) Wire "[global::System.Runtime.InteropServices.StructLayout(global::System.Runtime.InteropServices.LayoutKind.Sequential, Pack = 1)]"
%typemap(csattributes) Wide "[global::System.Runtime.InteropServices.StructLayout(global::System.Runtime.InteropServices.LayoutKind.Sequential, Size = 16)]"
%pragma(csharp) externlayout="global::Types.Vec=float[3]"
%ignore Vec;

%{
enum Small : unsigned char { SmallA };
struct Vec { float x, y, z; };
#pragma pack(push, 1)
struct Wire { char tag; int value; };
#pragma pack(pop)
struct alignas(16) Wide { int value; };
struct Item { Small kind; Small kinds[2]; Vec position; Wire wire; const Small last = SmallA; };
%}
enum Small : unsigned char { SmallA };
struct Vec { float x, y, z; };
struct Wire { char tag; int value; };
struct Wide { int value; };
struct Item { Small kind; Small kinds[2]; Vec position; Wire wire; const Small last = SmallA; };
