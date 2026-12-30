// kind="fieldhandle": a handle with a property for each field. The nested struct Layout has the fields.
%module(imclassname="Native") fieldhandle
%nodefaultctor;
%nodefaultdtor;
%typemap(csclassmodifiers, kind="fieldhandle") SWIGTYPE "public readonly unsafe partial struct"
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
%typemap(csfield) int "int"
%typemap(csfield) bool "bool"
%typemap(csfield) SWIGTYPE* "$csclassname"
%typemap(csfield, property="$csclassname $name => new(&$field);") SWIGTYPE "$csclassname.Layout"
%typemap(csfield, property="($csclassname First, int Length) $name => (new(&$field), $1_dim0);") SWIGTYPE[ANY] "global::System.Runtime.CompilerServices.InlineArray$1_dim0<$csclassname.Layout>"

%inline %{
struct Part { int Value; };
struct Base {
  int Id;
  bool Open : 1;
  bool Dirty : 1;
  int Sum(int other) const { return Id + other; }
};
struct Leaf : public Base {
  int Id;           // hides Base::Id
  Leaf *Next;       // a handle
  Part Nested;      // a handle of the storage in this struct
  Part Parts[3];
  int Bits : 5;
};
%}
