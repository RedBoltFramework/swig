// kind="value": a named union, and a field with an unnamed struct or union type. SDL, OpenXR and Box2D have them.
%module(imclassname="Native") valueunion
%pragma(csharp) inlinearrays="public"
%nodefaultctor;
%nodefaultdtor;
%feature("unnamedtype", "Type");   // The C# name of an unnamed type is the name of its field and "Type".
%typemap(csclassmodifiers, kind="value") SWIGTYPE "public unsafe partial struct"
%typemap(csbody) SWIGTYPE ""
%typemap(csinterfaces) SWIGTYPE ""
%typemap(csdispose) SWIGTYPE ""
%typemap(csdisposing, methodname="Dispose", methodmodifiers="//", parameters="") SWIGTYPE ""
%typemap(csfield) unsigned int "uint"
%typemap(csfield) int "int"
%typemap(csfield) float "float"
%typemap(csfield) double "double"
%typemap(csfield) void* "void*"
%typemap(csfield) SWIGTYPE "$csclassname"
%typemap(csfield) SWIGTYPE* "$csclassname*"
%typemap(csfield) Hidden* "void*"
%typemap(csfield) enum SWIGTYPE "$csclassname"
%typemap(csfield) SWIGTYPE (*)(ANY) "void*"
%typemap(csfield) unsigned char[ANY] "InlineArray$1_dim0<byte>"
%typemap(csfield) SWIGTYPE[ANY] "global::System.Runtime.CompilerServices.InlineArray$1_dim0<$csclassname>"
%typemap(csclassmodifiers, kind="fieldhandle") N::Handle "public unsafe partial struct"
%typemap(csbody) N::Handle "  private void* swigCPtr;"
%typemap(csclassmodifiers) N::Plain "public class"
%typemap(csbody) N::Plain %{
  private global::System.Runtime.InteropServices.HandleRef swigCPtr;
%}

%inline %{
struct Hidden;                      // incomplete
typedef struct KeyEvent { unsigned int type; int key; } KeyEvent;
struct WheelEvent { unsigned int type; float x, y; };
typedef void (*Callback)(int code, void *data);

typedef union Event {               // SDL_Event
  unsigned int type;
  KeyEvent key;
  WheelEvent wheel;
  KeyEvent keys[3];                 // an array of structs
  double number;                    // the largest alignment
  unsigned char padding[128];
} Event;

typedef struct WindowInfo {         // SDL_SysWMinfo
  int version;
  union {
    struct {
      void *display;
      unsigned int window;
    } x11;
    struct {
      Hidden *surface;
      union { int a; float b; } deep;
      KeyEvent keys[2];
    } wl;
    int dummy;
  } info;
  struct { int x, y; } points[4];   // an array of an unnamed type
  struct { int first; } *pointer;
  int last;
} WindowInfo;

struct Nested {
  struct Named { int v; } named;    // a nested type with a name
  union Choice { int i; double d; } choice;
  struct { int w; union { int p; float q; }; } mixed;  // an anonymous union in an unnamed struct
  int end;
};

struct Callbacks {
  void (*direct)(int code, void *data);
  Callback alias;
  Hidden *hidden;
  int tail;
};

namespace N {
  enum Mode { Off, On };
  struct Item { int value; };
  struct Base {
    union { Mode mode; struct Item item; } first, second;  // two fields with one type, and names from N
  };
  struct Derived : public Base {
    struct { unsigned int low : 3; unsigned int high : 5; unsigned int rest; } bits;
  };
  struct Handle {                   // kind="fieldhandle"
    int id;
    union { int i; double d; } data;
  };
  struct Plain {                    // no kind: the field has no accessor
    int id;
    union { int i; double d; } data;
  };
}
%}
