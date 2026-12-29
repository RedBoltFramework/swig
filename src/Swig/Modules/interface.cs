global using static Swig.interface_cxx;

namespace Swig;

#pragma warning disable CS0414 // The unported members read the field. Remove this line when the file is ported.

public static partial class interface_cxx {
  private static bool interface_feature_enabled;
  public static void Swig_interface_propagate_methods(Node n) => throw new NotImplementedException("Swig_interface_propagate_methods");
  public static void Swig_interface_feature_enable() {
    interface_feature_enabled = true;
  }
}
