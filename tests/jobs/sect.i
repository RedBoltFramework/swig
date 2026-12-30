%module sect
%fragment("f1","nosuch") %{ /* f1 */ %}
%fragment("f2","header") %{ /* f2 */ %}
%typemap(in, fragment="f1,f2") long { $1 = $input; }
void a(long); void b(int); void c(long); void d(long);
struct K { void z(long); };
