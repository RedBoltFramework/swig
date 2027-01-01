// %feature("cs:constresolve", "value"): a constant is a number. The array sizes of a value struct use the same expressions.
%module(imclassname="Native") constvalue
%include <stdint.i>
%csconst(1);
%feature("cs:constresolve", "value");
%nodefaultctor;
%nodefaultdtor;
%typemap(csclassmodifiers, kind="value") SWIGTYPE "public unsafe partial struct"
%typemap(csbody) SWIGTYPE ""
%typemap(csinterfaces) SWIGTYPE ""
%typemap(csdispose) SWIGTYPE ""
%typemap(csdisposing, methodname="Dispose", methodmodifiers="//", parameters="") SWIGTYPE ""
%typemap(csfield) char[ANY] "Bytes<$1_dim0>"
%pragma(csharp) externlayout="Bytes<16416>=char[16416]"
%pragma(csharp) externlayout="Bytes<32768>=char[32768]"
%pragma(csharp) externlayout="Bytes<56>=char[56]"
%pragma(csharp) externlayout="Bytes<8>=char[8]"
%pragma(csharp) externlayout="Bytes<3>=char[3]"
%pragma(csharp) externlayout="Bytes<12>=char[12]"
%typemap(csbase) Large "uint"
%typemap(cstype) char "sbyte"
%typemap(cstype) long "global::System.Runtime.InteropServices.CLong"
%typemap(cstype) unsigned long "global::System.Runtime.InteropServices.CULong"
%typemap(imtype) const enum SWIGTYPE** "void*"
%typemap(cstype) const enum SWIGTYPE** "$*csclassname**"
%typemap(csin) const enum SWIGTYPE** "$csinput"

%csconstvalue("4") CHAIN_LONG;
%inline %{
typedef uint32_t hb_tag_t;
#define HB_TAG(c1,c2,c3,c4) ((hb_tag_t)((((uint32_t)(c1)&0xFF)<<24)|(((uint32_t)(c2)&0xFF)<<16)|(((uint32_t)(c3)&0xFF)<<8)|((uint32_t)(c4)&0xFF)))
#define MAKE_VERSION(major, minor, patch) ((((major) & 0xffffULL) << 48) | (((minor) & 0xffffULL) << 32) | ((patch) & 0xffffffffULL))
#define TAG HB_TAG('w','g','h','t')
#define ALL_BITS 0xFFFFFFFF
#define VERSION MAKE_VERSION(1, 1, 36)
#define SIX (2 + 0x4)
#define FROM_NAME (SIX * 2 - ITEM_TWO)
#define OCTAL 010
#define NEGATIVE (-(SIX) / 4)
#define CHOICE (1 ? SIX << 3 : 0)
#define LONG_FIVE 5L
#define ULONG_ALL (~0UL)
#define TOO_LARGE 0x100000000        // an error of the C# compiler
#define POINTER_SIZE sizeof(void *)
#define LETTER 'a'
#define LINE '\n'
#define PI 3.5f
#define TEXT "a \"text\"\n"
enum Item { ITEM_ONE = 'a', ITEM_TWO = (uint8_t)0x102, ITEM_THREE, ITEM_TAG = HB_TAG(1, 2, 3, 4), ITEM_ALL = 0xffffffff, ITEM_SUM = ITEM_ONE | (1 << 10), ITEM_SEQUENCE };
enum Chain { CHAIN_A, CHAIN_B = CHAIN_A + 3, CHAIN_C, CHAIN_D = CHAIN_C * 2, CHAIN_LONG = sizeof(long) };
enum Large { LARGE_BIT = 1u << 31, LARGE_ALL = ~0u };
const int typed = SIX << 1;
struct Sizes {
  char a[((1UL << (14)) + 32)];
  char b[1 << 15];
  char c[sizeof(void *) <= 8 ? 56 : sizeof(void *) == 16 ? 64 : 3 * sizeof(void *)];
  char d[ITEM_TWO + SIX];
  char e[sizeof(uint32_t) * 3 % 5 + !0];
  char f[typed];
  char g[CHAIN_D];
};
void items(const Item **list) {}
%}
