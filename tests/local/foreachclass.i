// %foreach_class calls a macro for each class that a rule selects. The position of the definition has no effect.
%module foreachclass
#pragma SWIG nowarn=401
%define HANDLE(T, NAME)
%typemap(cstype) T* "Handle_" #NAME
struct T {};
%enddef
%define REF(T, NAME)
%extend T { int ref_##NAME() { return 1; } }
%enddef
%define FOREIGN(T)
%typemap(cstype) T* "void*"
%enddef
%{ struct not_a_declaration; %}
FOREIGN(foreign_t)
%foreach_class(HANDLE, incomplete)
%foreach_class(REF, "^(N::)?Counted<|^N::Root$")
// Not a directive: %foreach_class(REF, "^N::")

typedef struct opaque_t opaque_t;
struct forward_t;
typedef struct tag_T* pointer_t;
struct later_t;
void use(opaque_t* a, struct forward_t* b, pointer_t c, struct foreign_t* d, struct later_t* e, struct parameter_t* f);
struct later_t { int a; };
#define TEXT "struct text_t; {"

namespace N {
template <class T> class Counted {};
struct Root { void method(struct Nested* p); struct Nested { int b; }; };
class Plain { friend class Friend; };
class Direct final : private Plain, public Counted<Direct> { public: int c; };
}
%rename(OtherRoot) M::Root;   // not N::Root: the rule does not select it
namespace M {
%typemap(cscode) Derived %{ %}
struct Derived : N::Root {};
struct Last : public virtual Derived { enum class Kind { A }; };
struct Root {};
struct Other : Root {};
}
