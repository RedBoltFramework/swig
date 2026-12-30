// A ';' in the body of a lambda does not end the initializer of a member.
%module lambdainit
%inline %{
struct B { float G() const { return 1; } };
struct A {
  using F = void (*)(int &);
  using G = void (*)(unsigned int, float &, const B &);
  F first = [](int &x) { x = 1; x = 2; };
  int c;
  G second = [](unsigned int, float &x, const B &b)
  { float f = b.G(); x = x * f; };
  int e;
};
%}
