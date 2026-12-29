namespace Swig;

public class CSharpDocConverter : DoxygenTranslator {
  public CSharpDocConverter(int flags = 0) : base(flags) => throw new NotImplementedException("CSharpDocConverter::CSharpDocConverter");

  protected override String makeDocumentation(Node node) => throw new NotImplementedException("CSharpDocConverter::makeDocumentation");
}
