// %pragma(csharp) checksize: VerifyLayout() compares a C++ type and a C# type that has no proxy class.
%module(imclassname="Native") checksize
%define CONVERTED(T, CS)
%pragma(csharp) checksize="T=CS"
%enddef
%{
#include <utility>
struct Vec { float x, y, z; };
%}
CONVERTED(Vec, global::Types.Vector3)
CONVERTED(Vec, global::Types.Vector3)
CONVERTED(%arg(std::pair<int, float>), long)
int first();
int second();
%{
int first() { return 1; }
int second() { return 2; }
%}
