// The option -ownedresult gives a different attribute.
%module(imclassname="Native") ownedresult_override
%newobject make;
%inline %{
struct Thing { int x; };
Thing byValue() { return Thing(); }
Thing *make() { return new Thing(); }
Thing *borrow() { return 0; }
%}
