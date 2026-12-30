// The parameters of a property setter and of an interface declaration are not parameters of a shorter overload.
%module(imclassname="Native") defaultparams
%feature("compactdefaultargs");
%feature("cs:defaultargs", "convert");
%include <swiginterface.i>
%interface(Shape)
%inline %{
struct Part {
  int X;
  Part(int x = 0) : X(x) {}
};
struct Shape {
  int Size;
  virtual ~Shape() {}
  virtual int area(int a, const Part &part = Part(7), int b = 2) { return a; }
};
%}
