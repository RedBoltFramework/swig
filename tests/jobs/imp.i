%module imp
%import "tm.i"
struct Y : C { int x; }; struct Y2 : D { int x; }; struct Y3 : Dir { int x; };
%include std_vector.i
%include std_string.i
%template(VI) std::vector<int>; %template(VS) std::vector<std::string>;
std::vector<int> &z1(); struct W { std::vector<std::string> v; void m(std::string s); };
