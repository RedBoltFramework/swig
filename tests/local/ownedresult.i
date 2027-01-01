// An owned result has the attribute OwnedResult of the module class.
%module(imclassname="Native") ownedresult
%newobject make;
%newobject makeRef;
%typemap(cstype, outattributes="[global::System.Obsolete]") short "short"
%constant short Marked = 1;
%include <std_unique_ptr.i>
%unique_ptr(Thing)
%csattributes documented "[global::System.Obsolete]"
%csattributes Holder::field "[global::System.Obsolete]"
%csattributes Second "[global::System.Obsolete]"
%typemap(csclassmodifiers, kind="value") Plain "public unsafe partial struct"
%typemap(csfield) int "int"
%{
#include <memory>
%}
%inline %{
struct Plain { int x; };
Plain byValuePlain() { return Plain(); }
struct Thing { int x; };
Thing byValue() { return Thing(); }
Thing *make() { return new Thing(); }
Thing *borrow() { return 0; }
Thing &makeRef() { return *new Thing(); }
std::unique_ptr<Thing> makeUnique() { return std::unique_ptr<Thing>(new Thing()); }
/** Makes a documented thing. */
Thing documented() { return Thing(); }
struct Holder {
  /** A documented field. */
  int field;
};
enum Kind {
  /** The first kind. */
  First,
  /** The second kind. */
  Second
};
%}
