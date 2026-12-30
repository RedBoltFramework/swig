// %typemap(csclassmodifiers, kind="handle"): a struct with one pointer. It has a copy of the methods of each base class.
%module(imclassname="Native") handleclass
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
struct IRoot {
  int Field = 7;
  int Hidden = 8;
  static int Shared;
  virtual int GetId() { return 1; }
  virtual int GetId(int offset) { return 1 + offset; }
  virtual int Root() { return 10; }
  virtual IRoot *Self() { return this; }
  static int Count() { return 3; }
};
struct IMiddle : public IRoot {
  virtual int GetId() { return 2; }   // hides both functions IRoot::GetId
  virtual int Middle(int a) { return 20 + a; }
};
struct IOther { virtual int Other() { return 0; } };
struct ILeaf : public IMiddle {
  float Hidden = 9;                   // hides IRoot::Hidden
  virtual int Root() { return 30; }
  int Leaf() { return 40; }
};
struct ITwo : public IRoot, public IOther { };   // warning 833: IOther is ignored
ILeaf *CreateLeaf() { static ILeaf leaf; return &leaf; }
%}
%{
int IRoot::Shared = 6;
%}
