%module c1
struct A { %typemap(cstype) int zork "ZORK"
int x; int y; };
int f1(int zork); int f2(int zork); int f3(int zork);
