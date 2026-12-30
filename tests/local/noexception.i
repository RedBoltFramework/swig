// SWIG_CSHARP_NO_EXCEPTION_HELPER also removes the function SWIG_CSharpException.
%module noexception
%fragment("SWIG_exception");
void f(int a);
