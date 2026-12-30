   %module extra
struct A { int x; };
   #ifdef EXTRA
struct B { int y; };
#endif
int f1(int a); int f2(int a);
