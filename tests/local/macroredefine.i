// #pragma SWIG macroredefine=1: a new #define replaces the macro.
%module macroredefine
#pragma SWIG macroredefine=1
#define NAME First
void NAME(int);
#define NAME Second
void NAME(int);
#define NAME(x) x##Third
void NAME(Is)(int);
%define NAME
void Fourth(int);
%enddef
NAME
