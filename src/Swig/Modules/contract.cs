global using static Swig.contract_cxx;

namespace Swig;

public static partial class contract_cxx {
  private static int Contract_Mode;
  public static void Swig_contract_mode_set(int flag) {
    Contract_Mode = flag;
  }
  public static bool Swig_contract_mode_get() => throw new NotImplementedException("Swig_contract_mode_get");
  public static void Swig_contracts(Node n) => throw new NotImplementedException("Swig_contracts");
}
