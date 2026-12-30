%module dep
%fragment("f1", "header", fragment="nofragment") %{ /* f1 */ %}
%typemap(in, fragment="f1") long { $1 = $input; }
void a(long); void b(long); void c(long); void d(long); void e(long);
