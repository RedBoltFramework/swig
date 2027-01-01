// A handle class must have its base class at offset 0.
%module(imclassname="Native") handlebase_bad
%nodefaultctor;
%nodefaultdtor;
%typemap(csclassmodifiers, kind="handle") SWIGTYPE "public readonly unsafe partial struct"
%typemap(csbody) SWIGTYPE %{
  public readonly void* Pointer;
  public $csclassname(void* pointer) { Pointer = pointer; }
  private void* swigCPtr => Pointer;
%}
%typemap(csbaseconv) SWIGTYPE "  public static implicit operator $csbaseclassname($csclassname value) => new(value.Pointer);\n"
%typemap(csinterfaces) SWIGTYPE ""
%typemap(csdispose) SWIGTYPE ""
%typemap(csdisposing, methodname="Dispose", methodmodifiers="//", parameters="") SWIGTYPE ""
%typemap(imtype) SWIGTYPE* "void*"
%typemap(cstype) SWIGTYPE* "$csclassname"
%typemap(csin) SWIGTYPE* "$csinput.Pointer"
%typemap(csout, excode="") SWIGTYPE* { return new $csclassname($imcall); }
%pragma(csharp) imclassclassmodifiers="internal unsafe partial class"
%pragma(csharp) moduleclassmodifiers="public unsafe partial class"

%inline %{
struct B { int a; };
struct P { int p; };
%}
%{
struct Unknown { int u; };
%}
%inline %{
struct D : public Unknown, public B { };
struct Protected : public B, protected P { };
struct Private : public B, private P { };
struct Virtual : virtual public B { };
struct VirtualAfter : public virtual B { };
%}
