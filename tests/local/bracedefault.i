// The default arguments T{} and T{}.Field. The parser accepts them without an extension.
%module bracedefault
%feature("compactdefaultargs") compact;
struct Desc {
  int Size;
  bool Flag;
  constexpr Desc() noexcept {}
  constexpr explicit Desc(int size, bool flag = Desc{}.Flag) noexcept : Size{size}, Flag{flag} {}
};
namespace N { template <class T> struct Box { T Value; }; }
void f(int id, const Desc& desc = Desc{}, int size = Desc{}.Size);
void compact(int size = Desc{}.Size, int box = N::Box<int>{1}.Value + 1, Desc desc = Desc{});
