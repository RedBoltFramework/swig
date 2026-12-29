namespace Swig;

public abstract class DoxygenTranslator {
  public const int debug_parser = 1;
  public const int debug_translator = 2;
  protected int m_flags;

  public DoxygenTranslator(int flags = 0) {
    m_flags = flags;
  }

  public String getDocumentation(Node node, Doh indentationString) => throw new NotImplementedException("DoxygenTranslator::getDocumentation");
  public bool hasDocumentation(Node node) => throw new NotImplementedException("DoxygenTranslator::hasDocumentation");
  protected abstract String makeDocumentation(Node node);
}
