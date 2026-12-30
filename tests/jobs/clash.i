%module clash
%include nspace.i
%nspace A::K; %nspace A::k; %nspace A::L;
%rename(Dup) Two;
%rename(FooBar) foobar;

struct One { int a; }; struct Dup { int b; }; struct Two { int c; }; struct Foobar { int x; }; struct foobar { int y; };
int g(int x); int Dup_b_get(int);
namespace A { struct K { int z; }; struct k { int z; }; struct L { struct K { int z; }; }; }
