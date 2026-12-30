// %typemap(csclassmodifiers, kind="value"): a blittable struct with the fields of the C++ class.
%module(imclassname="Native") valueclass
%rename("$ignore", %$isconstructor) "";
%nodefaultctor;
%nodefaultdtor;
%typemap(csclassmodifiers, kind="value") SWIGTYPE "public unsafe partial struct"
%typemap(csbody) SWIGTYPE %{
  public $csclassname() { fixed ($csclassname* p = &this) $imclassname.$csclazznameInit(p); }
%}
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
%inline %{
namespace N {
  enum Color { Red = 1, Green };
  struct Base {
    int Id = 5;
    unsigned char Flag = 1;
    static int Shared;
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
    Leaf *Next = nullptr;
    Base Nested;
  };
}
%}
%{
int N::Base::Shared = 0;
%}
