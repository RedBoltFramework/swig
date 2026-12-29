namespace Swig;

public abstract class DoxygenTranslator {
  public const int debug_parser = 1;
  public const int debug_translator = 2;

  public DoxygenTranslator(int flags = 0) => throw new NotImplementedException("DoxygenTranslator::DoxygenTranslator");

  public String getDocumentation(Node node, Doh indentationString) => throw new NotImplementedException("DoxygenTranslator::getDocumentation");
  public bool hasDocumentation(Node node) => throw new NotImplementedException("DoxygenTranslator::hasDocumentation");
  protected abstract String makeDocumentation(Node node);
}
