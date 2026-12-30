// %feature("cs:constresolve", "value"): the word long in a value without a number is an error.
%module constvalue_bad
%csconst(1);
%feature("cs:constresolve", "value");
%csconstvalue("8") Given;
enum Sizes { SIZE = sizeof(long), CAST = (long long)5, Given = sizeof(long) };
struct Holder { static const int member = sizeof(unsigned long); };
