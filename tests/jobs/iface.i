%module iface
%include "swiginterface.i"
%interface_custom("P1", "Same", A)
%interface_custom("P2", "Same", B)
// The friends put A and B in one group.
struct A { int x; friend void fr(A *); };
struct B { %typemap(cstype, warning="999:zork") int zork "ZORK"
  int y; friend void fr(B *); };
int f1(int zork); int f2(int zork); int f3(int zork); int f4(int zork);
