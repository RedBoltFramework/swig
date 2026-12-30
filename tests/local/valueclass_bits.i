// kind="value": a bitfield becomes a property with private storage bytes. VerifyLayout() compares the position of each bitfield.
%module(imclassname="Native") valueclass_bits
%nodefaultctor;
%nodefaultdtor;
%typemap(csclassmodifiers, kind="value") SWIGTYPE "public unsafe partial struct"
%typemap(csbody) SWIGTYPE ""
%typemap(csinterfaces) SWIGTYPE ""
%typemap(csdispose) SWIGTYPE ""
%typemap(csdisposing, methodname="Dispose", methodmodifiers="//", parameters="") SWIGTYPE ""
%typemap(csfield) bool "bool"
%typemap(csfield) int "int"
%typemap(csfield) signed char "sbyte"
%typemap(csfield) unsigned char "byte"
%typemap(csfield) unsigned int "uint"
%typemap(csfield) unsigned long long "ulong"
%typemap(csfield) enum SWIGTYPE "$csclassname"

%inline %{
typedef unsigned int Authority;
enum Mode { Off, On };
struct Bits {
  int Before;
  Authority A : 3;            // The run has two types.
  Authority B : 3;
  bool Visible : 1;
  bool Closed : 1;
  bool Third : 1;
  int After;
  signed char Order : 2;      // signed
  unsigned char Count : 4;
  unsigned char Next : 4;     // does not fit in the first byte
  unsigned long long Wide : 40;
  Mode Kind : 8;
  int Last;
  bool Alone;
  int Packed : 16;            // at the byte after Alone, not aligned
  bool End;
  unsigned long long Aligned; // C# gives the struct the alignment of this field, not that of Wide
};
struct Derived : public Bits {
  unsigned int Extra : 31;
  unsigned int Second : 2;    // a new unit
};
%}
