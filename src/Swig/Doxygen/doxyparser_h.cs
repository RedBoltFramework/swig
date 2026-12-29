using System.Collections.Generic;

namespace Swig;

public partial class DoxygenParser {
  private enum DoxyCommandEnum {
    NONE = -1,
    SIMPLECOMMAND,
    COMMANDWORD,
    COMMANDLINE,
    COMMANDPARAGRAPH,
    COMMANDENDCOMMAND,
    COMMANDWORDPARAGRAPH,
    COMMANDWORDLINE,
    COMMANDWORDOWORDWORD,
    COMMANDOWORD,
    COMMANDERRORTHROW,
    COMMANDUNIQUE,
    COMMAND_HTML,
    COMMAND_HTML_ENTITY,
    COMMAND_ALIAS,
    COMMAND_IGNORE,
    END_LINE,
    PARAGRAPH_END,
    PLAINSTRING,
    COMMAND
  }

  private class Token {
    public DoxyCommandEnum m_tokenType;
    public string m_tokenString; /* the data , such as param for @param */

    public Token(DoxyCommandEnum tType, string tString) {
      m_tokenType = tType;
      m_tokenString = tString;
    }

    public string toString() {
      switch (m_tokenType) {
      case DoxyCommandEnum.END_LINE:
        return "{END OF LINE}";
      case DoxyCommandEnum.PARAGRAPH_END:
        return "{END OF PARAGRAPH}";
      case DoxyCommandEnum.PLAINSTRING:
        return "{PLAINSTRING :" + m_tokenString + "}";
      case DoxyCommandEnum.COMMAND:
        return "{COMMAND : " + m_tokenString + "}";
      default:
        return "";
      }
    }
  }

  private readonly List<Token> m_tokenList = new();
  private int m_tokenListIt;

  private bool m_isVerbatimText; // used to handle \htmlonly and \verbatim commands
  private bool m_isInQuotedString;

  private Node m_node;
  private string m_fileName = "";
  private int m_fileLineNo;

  private readonly bool noisy;
}
