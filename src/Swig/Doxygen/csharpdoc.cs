namespace Swig;

public class CSharpDocConverter : DoxygenTranslator {
  public CSharpDocConverter(int flags = 0) : base(flags) {
    // The port of makeDocumentation must add fillStaticTables() here.
  }

  protected override String makeDocumentation(Node node) => throw new NotImplementedException("CSharpDocConverter::makeDocumentation");
}
