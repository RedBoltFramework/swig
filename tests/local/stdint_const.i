// The cast of a pointer argument has the declared type: uint64_t is not "unsigned long long" on each platform.
%module stdint_const
%include <stdint.i>
%{
typedef uint64_t Flags;
void f(const uint64_t* a, const int64_t* b, const Flags* c, uint64_t* d, const uint64_t e[2]) {}
%}
typedef uint64_t Flags;
void f(const uint64_t* a, const int64_t* b, const Flags* c, uint64_t* d, const uint64_t e[2]);
