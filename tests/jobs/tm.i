%module(directors="1") tm
%{
#include <string>
%}
struct P0 { int q; };
struct A {
  %typemap(cstype) int zork "ZORK"
  %fragment("fa","header") %{ /* fa */ %}
  int f(int zork);
};
struct B { int g(int zork); void h(short s); %proxycode %{ // hi %} };
%apply int { short s };
struct C { int g(int zork); void h(short s); };
struct D : B { struct N { int v; }; };
struct E1 : D::N { int w; };
%fragment("f1","header") %{ /* f1 */ %}
%fragment("f2","header",fragment="f1") %{ /* f2 */ %}
%fragment("f0","begin") %{ /* f0 */ %}
%typemap(in, fragment="f2,f0", warning="999:warned $1_name") long (long t) { $1 = $input; }
%typemap(in, fragment="f1") float { $1 = $input; }
%feature("director") Dir; %feature("director") Dir2;
struct Dir { virtual ~Dir(); virtual void m(int, long x); virtual void n(Unk *u); };
struct Dir2 : Dir { virtual void o(long k); Unk2 *z(); };
float u1(float); void u2(long); int u3(Unk *, Unk3 &); void u4(float, long);
void ov(int); struct Q { friend void ov(double); int unk(Unk4); }; void ov(long); void ov(unsigned char);
