// %typemap(csclassmodifiers, kind="value"): a blittable struct with the fields of the C++ class.
%module(imclassname="Native") valueclass
%rename("$ignore", %$isconstructor) "";
%nodefaultctor;
%nodefaultdtor;
%typemap(csclassmodifiers, kind="value") SWIGTYPE "public unsafe partial struct"
%typemap(csbody) SWIGTYPE %{
  public $csclassname() { fixed ($csclassname* p = &this) $imclassname.$csclazznameInit(p); }
%}
%typemap(imtype) SWIGTYPE* "void*"
%typemap(csinterfaces) SWIGTYPE ""
%typemap(csdispose) SWIGTYPE ""
%typemap(csdisposing, methodname="Dispose", methodmodifiers="//", parameters="") SWIGTYPE ""
%typemap(csfield) int "int"
%typemap(csfield) float "float"
%typemap(csfield) unsigned char "byte"
%typemap(csfield) SWIGTYPE, enum SWIGTYPE "$csclassname"
%typemap(csfield) SWIGTYPE* "$csclassname*"
%typemap(csfield) int[ANY] "global::System.Runtime.CompilerServices.InlineArray$1_dim0<int>"
%typemap(csfield) int Special "uint"

%ignore N::Base::Shared;
%csconst(1) N::Color;
%csconst(1) N::Blue;
%feature("cs:constresolve", "1") N::Blue;
%rename(Crimson) N::Red;   // the size of Leaf::Counted uses the C++ name
%inline %{
namespace N {
  enum Color { Red = 1, Green, Blue = (Red + 3) * 2, Count };
  struct Base {
    int Id = 5;
    unsigned char Flag = 1;
    static int Shared;
    int sum(int other) const { return Id + other; }   // pins the struct
  };
  struct Middle : public Base {
    float Weight = 2.5f;
    int Special = 9;
  };
  class Leaf : public Middle {
    void hidden();
  public:
    Leaf() {}
    Color Tint = Green;
    int Id = 6;          // hides Base::Id
    int Values[3] = {1, 2, 3};
    int Counted[Count - 0x4 + 1];   // the size is an expression: 6
    int Named[Color::Count];        // the enum is unscoped: 9
    Leaf *Next = nullptr;
    Base Nested;
  };
}
%}
%{
int N::Base::Shared = 0;
%}
