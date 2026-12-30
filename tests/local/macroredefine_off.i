// macroredefine=0 is the default: a different value is an error.
%module macroredefine_off
#pragma SWIG macroredefine=1
#define NAME First
#define NAME Second
#pragma SWIG macroredefine=0
#define NAME Third
