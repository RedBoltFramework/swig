using System.Collections.Generic;

namespace Swig;

/*
 * This is a base class for translator classes. It defines the basic interface
 * for translators, which convert Doxygen comments into alternative formats for
 * target languages.
 */
public abstract class DoxygenTranslator {
  /*
   * Bit flags for the translator ctor.
   *
   * Derived classes may define additional flags.
   */
  // Use DoxygenParser in "noisy" mode.
  public const int debug_parser = 1;

  // Output results of translating Doxygen comments.
  public const int debug_translator = 2;

  // The flags passed to the ctor.
  protected readonly int m_flags;

  protected readonly DoxygenParser parser;

  /*
   * Constructor
   */
  public DoxygenTranslator(int flags = 0) {
    m_flags = flags;
    parser = new DoxygenParser((flags & debug_parser) != 0);
  }


  /*
   * Return the documentation for a given node formatted for the correct
   * documentation system.
   */
  public String getDocumentation(Node node, Doh indentationString) {

    if (!hasDocumentation(node)) {
      return NewString("");
    }

    String documentation = makeDocumentation(node);
    extraIndentation(documentation, indentationString);
    return documentation;
  }

  /*
   * Returns true if the specified node has comment attached.
   */
  public bool hasDocumentation(Node node) {
    return getDoxygenComment(node) != null;
  }

  /*
   * Get original comment string in Doxygen-format.
   */
  public String getDoxygenComment(Node node) {
    return Getattr(node, "doxygen");
  }

  /*
   * Returns the documentation formatted for a target language.
   */
  protected abstract String makeDocumentation(Node node);

  /*
   * Prints the details of a parsed entity list to stdout (for debugging).
   */
  protected void printTree(List<DoxygenEntity> entityList) {

    foreach (DoxygenEntity p in entityList) {
      p.printEntity(0);
    }
  }

  /*
   * Indent all lines in the comment by given indentation string
   */
  protected void extraIndentation(String comment, Doh indentationString) {
    if (indentationString != null || Len(indentationString) > 0) {
      int len = Len(comment);
      bool trailing_newline = len > 0 && At(comment, len - 1) == '\n';
      Insert(comment, 0, indentationString);
      String replace = NewStringf("\n%s", indentationString);
      Replaceall(comment, "\n", replace);
      if (trailing_newline) {
        len = Len(comment);
        Delslice(comment, len - 2, len); // Remove added trailing spaces on last line
      }
      Delete(replace);
    }
  }
}
