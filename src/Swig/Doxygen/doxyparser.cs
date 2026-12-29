global using static Swig.doxyparser_cxx;

using System;
using System.Collections.Generic;

namespace Swig;

// Port of Source/Doxygen/doxyparser.cxx. The declarations of doxyparser.h are in doxyparser_h.cs.
// An iterator into a TokenList is an int index. end() is Count. npos is -1.
public static partial class doxyparser_cxx {
  // This constant defines the (only) characters valid inside a Doxygen "word".
  // It includes some unusual ones because of the commands such as \f[, \f{, \f],
  // \f} and \f$.
  internal const string DOXYGEN_WORD_CHARS = "abcdefghijklmnopqrstuvwxyz" +
                                            "ABCDEFGHIJKLMNOPQRSTUVWXYZ" +
                                            "0123456789" +
                                            "$[]{}";

  public static string getBaseCommand(string cmd) {
    if (cmd.StartsWith("param", StringComparison.Ordinal))
      return "param";
    else if (cmd.StartsWith("code", StringComparison.Ordinal))
      return "code";
    else
      return cmd;
  }

  // Find the first position beyond the word command.  Extra logic is
  // used to avoid putting the characters "," and "." in
  // DOXYGEN_WORD_CHARS.
  internal static int getEndOfWordCommand(string line, int pos) {
    string charSet = DOXYGEN_WORD_CHARS;
    if (line.Substring(pos).StartsWith("param[", StringComparison.Ordinal))
      // include ",", which can appear in param[in,out]
      charSet = DOXYGEN_WORD_CHARS + ",";
    else if (line.Substring(pos).StartsWith("code{", StringComparison.Ordinal))
      // include ".", which can appear in e.g. code{.py}
      charSet = DOXYGEN_WORD_CHARS + ".";
    int endOfWordPos = -1;  // npos
    for (int i = pos; i < line.Length; i++) {
      if (charSet.IndexOf(line[i]) < 0) {
        endOfWordPos = i;
        break;
      }
    }
    return endOfWordPos;
  }

}

public partial class DoxygenParser {
  // Define static class members
  private static SortedDictionary<string, DoxyCommandEnum> doxygenCommands = new(StringComparer.Ordinal);
  private static SortedSet<string> doxygenSectionIndicators = new(StringComparer.Ordinal);

  private const int TOKENSPERLINE = 8;  // change this to change the printing behaviour of the token list
  private const string END_HTML_TAG_MARK = "/";

  // C++ constructor DoxygenParser(bool noisy) : noisy(noisy).
  public DoxygenParser(bool noisy_arg) {
    noisy = noisy_arg;
    fillTables();
  }

  // C++ destructor ~DoxygenParser() has no port. See PORTING.md.

  private void fillTables() {
    // run it only once
    if (doxygenCommands.Count != 0)
      return;

    // fill in tables with data from doxycommands.h
    for (int i = 0; i < simpleCommandsSize; i++)
      doxygenCommands[simpleCommands[i]] = DoxyCommandEnum.SIMPLECOMMAND;

    for (int i = 0; i < commandWordsSize; i++)
      doxygenCommands[commandWords[i]] = DoxyCommandEnum.COMMANDWORD;

    for (int i = 0; i < commandLinesSize; i++)
      doxygenCommands[commandLines[i]] = DoxyCommandEnum.COMMANDLINE;

    for (int i = 0; i < commandParagraphSize; i++)
      doxygenCommands[commandParagraph[i]] = DoxyCommandEnum.COMMANDPARAGRAPH;

    for (int i = 0; i < commandEndCommandsSize; i++)
      doxygenCommands[commandEndCommands[i]] = DoxyCommandEnum.COMMANDENDCOMMAND;

    for (int i = 0; i < commandWordParagraphsSize; i++)
      doxygenCommands[commandWordParagraphs[i]] = DoxyCommandEnum.COMMANDWORDPARAGRAPH;

    for (int i = 0; i < commandWordLinesSize; i++)
      doxygenCommands[commandWordLines[i]] = DoxyCommandEnum.COMMANDWORDLINE;

    for (int i = 0; i < commandWordOWordOWordsSize; i++)
      doxygenCommands[commandWordOWordOWords[i]] = DoxyCommandEnum.COMMANDWORDOWORDWORD;

    for (int i = 0; i < commandOWordsSize; i++)
      doxygenCommands[commandOWords[i]] = DoxyCommandEnum.COMMANDOWORD;

    for (int i = 0; i < commandErrorThrowingsSize; i++)
      doxygenCommands[commandErrorThrowings[i]] = DoxyCommandEnum.COMMANDERRORTHROW;

    for (int i = 0; i < commandUniquesSize; i++)
      doxygenCommands[commandUniques[i]] = DoxyCommandEnum.COMMANDUNIQUE;

    for (int i = 0; i < commandHtmlSize; i++)
      doxygenCommands[commandHtml[i]] = DoxyCommandEnum.COMMAND_HTML;

    for (int i = 0; i < commandHtmlEntitiesSize; i++)
      doxygenCommands[commandHtmlEntities[i]] = DoxyCommandEnum.COMMAND_HTML_ENTITY;

    // fill section indicators command set
    for (int i = 0; i < sectionIndicatorsSize; i++)
      doxygenSectionIndicators.Add(sectionIndicators[i]);
  }

  private string stringToLower(string stringToConvert) {

    char[] result = new char[stringToConvert.Length];

    for (int i = 0; i < result.Length; i++) {
      result[i] = tolower(stringToConvert[i]);
    }

    return new string(result);
  }

  private bool isSectionIndicator(string smallString) {

    return doxygenSectionIndicators.Contains(stringToLower(smallString));
  }

  private void printTree(List<DoxygenEntity> rootList) {
    int p = 0;
    while (p != rootList.Count) {
      rootList[p].printEntity(0);
      p++;
    }
  }

  private DoxyCommandEnum commandBelongs(string theCommand) {
    if (doxygenCommands.TryGetValue(stringToLower(getBaseCommand(theCommand)), out DoxyCommandEnum found)) {
      return found;
    }
    // Check if this command is defined as an alias.
    if (Getattr(m_node, "feature:doxygen:alias:" + theCommand) != null) {
      return DoxyCommandEnum.COMMAND_ALIAS;
    }
    // Check if this command should be ignored.
    String ignore = getIgnoreFeature(theCommand);
    if (ignore != null) {
      // Check that no value is specified for this feature ("1" is the implicit
      // one given to it by SWIG itself), we may use the value in the future, but
      // for now we only use the attributes.
      if (Strcmp(ignore, "1") != 0) {
        Swig_warning(WARN_DOXYGEN_IGNORE_VALUE,
                     m_fileName,
                     m_fileLineNo,
                     "Feature \"doxygen:ignore\" value ignored for Doxygen command \"%s\".\n",
                     theCommand);
      }
      // Also ensure that the matching end command, if any, will be recognized.
      string endCommand = getIgnoreFeatureEndCommand(theCommand);
      if (endCommand.Length != 0) {
        Setattr(m_node, "feature:doxygen:ignore:" + endCommand, "1");
      }

      return DoxyCommandEnum.COMMAND_IGNORE;
    }

    return DoxyCommandEnum.NONE;
  }

  private string trim(string text) {
    return text.Trim(' ', '\t');
  }

  private bool isEndOfLine() {
    if (m_tokenListIt == m_tokenList.Count) {
      return false;
    }
    Token nextToken = m_tokenList[m_tokenListIt];
    return nextToken.m_tokenType == DoxyCommandEnum.END_LINE;
  }

  private void skipWhitespaceTokens() {
    if (m_tokenListIt == m_tokenList.Count) {
      return;
    }

    while (m_tokenListIt != m_tokenList.Count && (m_tokenList[m_tokenListIt].m_tokenType == DoxyCommandEnum.END_LINE || trim(m_tokenList[m_tokenListIt].m_tokenString).Length == 0)) {

      m_tokenListIt++;
    }
  }

  private string getNextToken() {

    if (m_tokenListIt == m_tokenList.Count) {
      return "";
    }

    if (m_tokenList[m_tokenListIt].m_tokenType == DoxyCommandEnum.PLAINSTRING) {
      return m_tokenList[m_tokenListIt++].m_tokenString;
    }

    return "";
  }

  private string getNextWord() {

    /*    if (m_tokenListIt == m_tokenList.Count) {
     return "";
     }
   */
    while (m_tokenListIt != m_tokenList.Count && (m_tokenList[m_tokenListIt].m_tokenType == DoxyCommandEnum.PLAINSTRING)) {
      // handle quoted strings as words
      string token = m_tokenList[m_tokenListIt].m_tokenString;
      if (token == "\"") {

        string word = m_tokenList[m_tokenListIt].m_tokenString;
        m_tokenListIt++;
        while (true) {
          string nextWord = getNextToken();
          if (nextWord.Length == 0) {  // maybe report unterminated string error
            return word;
          }
          word += nextWord;
          if (nextWord == "\"") {
            return word;
          }
        }
      }

      string tokenStr = trim(m_tokenList[m_tokenListIt].m_tokenString);
      m_tokenListIt++;
      if (tokenStr.Length != 0) {
        return tokenStr;
      }
    }

    return "";
  }

  private int getOneLine(List<Token> tokList) {

    int endOfLineIt = m_tokenListIt;

    while (endOfLineIt != tokList.Count) {
      if (tokList[endOfLineIt].m_tokenType == DoxyCommandEnum.END_LINE) {
        return endOfLineIt;
      }
      endOfLineIt++;
    }

    return tokList.Count;
  }

  private string getStringTilCommand(List<Token> tokList) {

    if (m_tokenListIt == tokList.Count) {
      return "";
    }

    string description = "";

    // C++ has no end check. It reads past end() there.
    while (m_tokenListIt != tokList.Count && tokList[m_tokenListIt].m_tokenType == DoxyCommandEnum.PLAINSTRING) {
      Token currentToken = tokList[m_tokenListIt++];
      if (currentToken.m_tokenType == DoxyCommandEnum.PLAINSTRING) {
        description = description + currentToken.m_tokenString;  // + " ";
      }
    }
    return description;
  }

  private string getStringTilEndCommand(string theCommand, List<Token> tokList) {

    if (m_tokenListIt == tokList.Count) {
      return "";
    }

    string description = "";
    while (m_tokenListIt != tokList.Count) {

      if (tokList[m_tokenListIt].m_tokenType == DoxyCommandEnum.PLAINSTRING) {
        description += tokList[m_tokenListIt].m_tokenString;
      } else if (tokList[m_tokenListIt].m_tokenType == DoxyCommandEnum.END_LINE) {
        description += "\n";
      } else if (tokList[m_tokenListIt].m_tokenString == theCommand) {
        m_tokenListIt++;
        return description;
      }

      m_tokenListIt++;
    }

    printListError(WARN_DOXYGEN_COMMAND_EXPECTED, "Expected Doxygen command: " + theCommand + ".");

    return description;
  }

  private int getEndOfParagraph(List<Token> tokList) {

    int endOfParagraph = m_tokenListIt;

    while (endOfParagraph != tokList.Count) {
      // If \code or \verbatim is encountered within a paragraph, then
      // go all the way to the end of that command, since the content
      // could contain empty lines that would appear to be paragraph
      // ends:
      if (tokList[endOfParagraph].m_tokenType == DoxyCommandEnum.COMMAND && (tokList[endOfParagraph].m_tokenString == "code" || tokList[endOfParagraph].m_tokenString == "verbatim")) {
        string theCommand = tokList[endOfParagraph].m_tokenString;
        endOfParagraph = getEndCommand("end" + theCommand, tokList);
        endOfParagraph++;  // Move after the end command
        return endOfParagraph;
      }
      if (tokList[endOfParagraph].m_tokenType == DoxyCommandEnum.END_LINE) {
        endOfParagraph++;
        if (endOfParagraph != tokList.Count && tokList[endOfParagraph].m_tokenType == DoxyCommandEnum.END_LINE) {
          endOfParagraph++;
          // cout << "ENCOUNTERED END OF PARA" << endl;
          return endOfParagraph;
        }

      } else if (tokList[endOfParagraph].m_tokenType == DoxyCommandEnum.COMMAND) {

        if (isSectionIndicator(getBaseCommand(tokList[endOfParagraph].m_tokenString))) {
          return endOfParagraph;
        } else {
          endOfParagraph++;
        }

      } else if (tokList[endOfParagraph].m_tokenType == DoxyCommandEnum.PLAINSTRING) {
        endOfParagraph++;
      } else {
        return tokList.Count;
      }
    }

    return tokList.Count;
  }

  private int getEndOfSection(string theCommand, List<Token> tokList) {

    int endOfParagraph = m_tokenListIt;

    while (endOfParagraph != tokList.Count) {
      if (tokList[endOfParagraph].m_tokenType == DoxyCommandEnum.COMMAND) {
        if (theCommand == tokList[endOfParagraph].m_tokenString)
          return endOfParagraph;
        else
          endOfParagraph++;
      } else if (tokList[endOfParagraph].m_tokenType == DoxyCommandEnum.PLAINSTRING) {
        endOfParagraph++;
      } else if (tokList[endOfParagraph].m_tokenType == DoxyCommandEnum.END_LINE) {
        endOfParagraph++;
        // C++ has no end check. It reads past end() there.
        if (endOfParagraph != tokList.Count && tokList[endOfParagraph].m_tokenType == DoxyCommandEnum.END_LINE) {
          endOfParagraph++;
          return endOfParagraph;
        }
      }
    }
    return tokList.Count;
  }

  private int getEndCommand(string theCommand, List<Token> tokList) {

    int endOfCommand = m_tokenListIt;

    while (endOfCommand != tokList.Count) {
      endOfCommand++;
      // C++ has no end check. It reads past end() when no command follows.
      if (endOfCommand != tokList.Count && tokList[endOfCommand].m_tokenType == DoxyCommandEnum.COMMAND) {
        if (theCommand == tokList[endOfCommand].m_tokenString) {
          return endOfCommand;
        }
      }
    }
    // End command not found
    return tokList.Count;
  }

  private void skipEndOfLine() {
    if (m_tokenListIt != m_tokenList.Count && m_tokenList[m_tokenListIt].m_tokenType == DoxyCommandEnum.END_LINE) {
      m_tokenListIt++;
    }
  }

  private void addSimpleCommand(string theCommand, List<DoxygenEntity> doxyList) {
    if (noisy)
      Printf(stdout, "Parsing %s\n", theCommand);

    doxyList.Add(new DoxygenEntity(theCommand));
  }

  private void addCommandWord(string theCommand, List<Token> tokList, List<DoxygenEntity> doxyList) {
    if (noisy)
      Printf(stdout, "Parsing %s\n", theCommand);

    if (isEndOfLine()) {
      // handles cases when command is at the end of line (for example "\c\nreally"
      skipWhitespaceTokens();
      doxyList.Add(new DoxygenEntity("plainstd::endl"));
    }
    string name = getNextWord();
    if (name.Length != 0) {
      List<DoxygenEntity> aNewList = new();
      aNewList.Add(new DoxygenEntity("plainstd::string", name));
      doxyList.Add(new DoxygenEntity(theCommand, aNewList));
    } else {
      printListError(WARN_DOXYGEN_COMMAND_ERROR, "Error parsing Doxygen command " + theCommand + ": No word followed the command. Command ignored.");
    }
  }

  private void addCommandLine(string theCommand, List<Token> tokList, List<DoxygenEntity> doxyList) {
    if (noisy)
      Printf(stdout, "Parsing %s\n", theCommand);
    int endOfLine = getOneLine(tokList);
    List<DoxygenEntity> aNewList = parse(endOfLine, tokList);
    doxyList.Add(new DoxygenEntity(theCommand, aNewList));
    skipEndOfLine();
  }

  private void addCommandParagraph(string theCommand, List<Token> tokList, List<DoxygenEntity> doxyList) {
    if (noisy)
      Printf(stdout, "Parsing %s\n", theCommand);

    int endOfParagraph = getEndOfParagraph(tokList);
    List<DoxygenEntity> aNewList = new();
    aNewList = parse(endOfParagraph, tokList);
    doxyList.Add(new DoxygenEntity(theCommand, aNewList));
  }

  private void addCommandEndCommand(string theCommand, List<Token> tokList, List<DoxygenEntity> doxyList) {
    if (noisy)
      Printf(stdout, "Parsing %s\n", theCommand);
    int endCommand = getEndCommand("end" + theCommand, tokList);
    if (endCommand == tokList.Count) {
      printListError(WARN_DOXYGEN_COMMAND_EXPECTED, "Expected Doxygen command: end" + theCommand + ".");
      return;
    }
    List<DoxygenEntity> aNewList = new();
    aNewList = parse(endCommand, tokList);
    m_tokenListIt++;
    doxyList.Add(new DoxygenEntity(theCommand, aNewList));
  }

  private void addCommandWordParagraph(string theCommand, List<Token> tokList, List<DoxygenEntity> doxyList) {
    if (noisy)
      Printf(stdout, "Parsing %s\n", theCommand);

    string name = getNextWord();

    if (name.Length == 0) {
      printListError(WARN_DOXYGEN_COMMAND_ERROR, "Error parsing Doxygen command " + theCommand + ": No word followed the command. Command ignored.");
      return;
    }
    int endOfParagraph = getEndOfParagraph(tokList);
    List<DoxygenEntity> aNewList = new();
    aNewList = parse(endOfParagraph, tokList);
    aNewList.Insert(0, new DoxygenEntity("plainstd::string", name));
    doxyList.Add(new DoxygenEntity(theCommand, aNewList));
  }

  private void addCommandWordLine(string theCommand, List<Token> tokList, List<DoxygenEntity> doxyList) {
    if (noisy)
      Printf(stdout, "Parsing %s\n", theCommand);
    string name = getNextWord();
    if (name.Length == 0) {
      printListError(WARN_DOXYGEN_COMMAND_ERROR, "Error parsing Doxygen command " + theCommand + ": No word followed the command. Command ignored.");
      return;
    }

    int endOfLine = getOneLine(tokList);
    List<DoxygenEntity> aNewList = new();
    aNewList = parse(endOfLine, tokList);
    aNewList.Insert(0, new DoxygenEntity("plainstd::string", name));
    doxyList.Add(new DoxygenEntity(theCommand, aNewList));
    // else cout << "No line followed " << theCommand <<  " command. Not added" << endl;
  }

  private void addCommandWordOWordOWord(string theCommand, List<Token> tokList, List<DoxygenEntity> doxyList) {
    if (noisy)
      Printf(stdout, "Parsing %s\n", theCommand);

    string name = getNextWord();
    if (name.Length == 0) {
      printListError(WARN_DOXYGEN_COMMAND_ERROR, "Error parsing Doxygen command " + theCommand + ": No word followed the command. Command ignored.");
      return;
    }
    string headerfile = getNextWord();
    string headername = getNextWord();
    List<DoxygenEntity> aNewList = new();
    aNewList.Add(new DoxygenEntity("plainstd::string", name));
    if (headerfile.Length != 0)
      aNewList.Add(new DoxygenEntity("plainstd::string", headerfile));
    if (headername.Length != 0)
      aNewList.Add(new DoxygenEntity("plainstd::string", headername));
    doxyList.Add(new DoxygenEntity(theCommand, aNewList));
  }

  private void addCommandOWord(string theCommand, List<Token> tokList, List<DoxygenEntity> doxyList) {
    if (noisy)
      Printf(stdout, "Parsing %s\n", theCommand);

    string name = getNextWord();
    List<DoxygenEntity> aNewList = new();
    aNewList.Add(new DoxygenEntity("plainstd::string", name));
    doxyList.Add(new DoxygenEntity(theCommand, aNewList));
  }

  private void addCommandErrorThrow(string theCommand, List<Token> tokList, List<DoxygenEntity> doxyList) {

    printListError(WARN_DOXYGEN_COMMAND_ERROR, "Error parsing Doxygen command " + theCommand + ": Unexpectedly encountered this command.");
    m_tokenListIt = getOneLine(tokList);
  }

  private void addCommandHtml(string theCommand, List<Token> tokList, List<DoxygenEntity> doxyList) {
    if (noisy)
      Printf(stdout, "Parsing %s\n", theCommand);

    string htmlTagArgs = getNextToken();
    doxyList.Add(new DoxygenEntity(theCommand, htmlTagArgs));
  }

  private void addCommandHtmlEntity(string theCommand, List<Token> tokList, List<DoxygenEntity> doxyList) {
    if (noisy)
      Printf(stdout, "Parsing %s\n", theCommand);

    List<DoxygenEntity> aNewList = new();
    doxyList.Add(new DoxygenEntity(theCommand, aNewList));
  }

  private static SortedDictionary<string, string> addCommandUnique_endCommands = new(StringComparer.Ordinal);

  // The branches are exclusive and the outer list is still empty, so each branch uses the outer list.
  private void addCommandUnique(string theCommand, List<Token> tokList, List<DoxygenEntity> doxyList) {

    List<DoxygenEntity> aNewList = new();
    if (theCommand == "arg" || theCommand == "li") {
      int endOfSection = getEndOfSection(theCommand, tokList);
      aNewList = parse(endOfSection, tokList);
      doxyList.Add(new DoxygenEntity(theCommand, aNewList));
    }
    // \xrefitem <key> "(heading)" "(std::list title)" {text}
    else if (theCommand == "xrefitem") {
      if (noisy)
        Printf(stdout, "Parsing %s\n", theCommand);
      string key = getNextWord();
      if (key.Length == 0) {
        printListError(WARN_DOXYGEN_COMMAND_ERROR, "Error parsing Doxygen command " + theCommand + ": No key followed the command. Command ignored.");
        return;
      }
      string heading = getNextWord();
      // C++ checks key here, not heading.
      if (key.Length == 0) {
        printListError(WARN_DOXYGEN_COMMAND_ERROR, "Error parsing Doxygen command " + theCommand + ": No heading followed the command. Command ignored.");
        return;
      }
      string title = getNextWord();
      if (title.Length == 0) {
        printListError(WARN_DOXYGEN_COMMAND_ERROR, "Error parsing Doxygen command " + theCommand + ": No title followed the command. Command ignored.");
        return;
      }
      int endOfParagraph = getEndOfParagraph(tokList);
      aNewList = parse(endOfParagraph, tokList);
      aNewList.Insert(0, new DoxygenEntity("plainstd::string", title));
      aNewList.Insert(0, new DoxygenEntity("plainstd::string", heading));
      aNewList.Insert(0, new DoxygenEntity("plainstd::string", key));
      doxyList.Add(new DoxygenEntity(theCommand, aNewList));
    }
    // \ingroup (<groupname> [<groupname> <groupname>])
    else if (theCommand == "ingroup") {
      string name = getNextWord();
      aNewList.Add(new DoxygenEntity("plainstd::string", name));
      name = getNextWord();
      if (name.Length != 0)
        aNewList.Add(new DoxygenEntity("plainstd::string", name));
      name = getNextWord();
      if (name.Length != 0)
        aNewList.Add(new DoxygenEntity("plainstd::string", name));
      doxyList.Add(new DoxygenEntity(theCommand, aNewList));
    }
    // \par [(paragraph title)] { paragraph }
    else if (theCommand == "par") {
      int endOfLine = getOneLine(tokList);
      aNewList = parse(endOfLine, tokList);
      List<DoxygenEntity> aNewList2 = new();
      int endOfParagraph = getEndOfParagraph(tokList);
      aNewList2 = parse(endOfParagraph, tokList);
      aNewList.AddRange(aNewList2);
      doxyList.Add(new DoxygenEntity(theCommand, aNewList));
    }
    // \headerfile <header-file> [<header-name>]
    else if (theCommand == "headerfile") {
      string name = getNextWord();
      aNewList.Add(new DoxygenEntity("plainstd::string", name));
      name = getNextWord();
      if (name.Length != 0)
        aNewList.Add(new DoxygenEntity("plainstd::string", name));
      doxyList.Add(new DoxygenEntity(theCommand, aNewList));
    }
    // \overload [(function declaration)]
    else if (theCommand == "overload") {
      int endOfLine = getOneLine(tokList);
      if (endOfLine != m_tokenListIt) {
        aNewList = parse(endOfLine, tokList);
        doxyList.Add(new DoxygenEntity(theCommand, aNewList));
      } else
        doxyList.Add(new DoxygenEntity(theCommand));
    }
    // \weakgroup <name> [(title)]
    else if (theCommand == "weakgroup") {
      if (noisy)
        Printf(stdout, "Parsing %s\n", theCommand);
      string name = getNextWord();
      if (name.Length == 0) {
        printListError(WARN_DOXYGEN_COMMAND_ERROR, "Error parsing Doxygen command " + theCommand + ": No word followed the command. Command ignored.");
        return;
      }
      int endOfLine = getOneLine(tokList);
      if (endOfLine != m_tokenListIt) {
        aNewList = parse(endOfLine, tokList);
      }
      aNewList.Insert(0, new DoxygenEntity("plainstd::string", name));
      doxyList.Add(new DoxygenEntity(theCommand, aNewList));
    }
    // \ref <name> ["(text)"]
    else if (theCommand == "ref") {
      if (noisy)
        Printf(stdout, "Parsing %s\n", theCommand);
      string name = getNextWord();
      if (name.Length == 0) {
        printListError(WARN_DOXYGEN_COMMAND_ERROR, "Error parsing Doxygen command " + theCommand + ": No key followed the command. Command ignored.");
        return;
      }
      aNewList.Insert(0, new DoxygenEntity("plainstd::string", name));
      // int endOfLine = getOneLine(tokList);
      // if (endOfLine != m_tokenListIt) {
      //   aNewList = parse(endOfLine, tokList);
      //}
      int tmpIt = m_tokenListIt;
      string refTitle = getNextWord();
      // If title is following the ref tag, it must be quoted. Otherwise
      // doxy puts link on ref id.
      if (refTitle.Length > 1 && refTitle[0] == '"') {
        // remove quotes
        refTitle = refTitle.Substring(1, refTitle.Length - 2);
        aNewList.Add(new DoxygenEntity("plainstd::string", refTitle));
      } else {
        // no quoted string is following, so we have to restore iterator
        m_tokenListIt = tmpIt;
      }
      doxyList.Add(new DoxygenEntity(theCommand, aNewList));
    }
    // \subpage <name> ["(text)"]
    else if (theCommand == "subpage") {
      if (noisy)
        Printf(stdout, "Parsing %s\n", theCommand);
      string name = getNextWord();
      if (name.Length == 0) {
        printListError(WARN_DOXYGEN_COMMAND_ERROR, "Error parsing Doxygen command " + theCommand + ": No name followed the command. Command ignored.");
        return;
      }
      string text = getNextWord();
      aNewList.Add(new DoxygenEntity("plainstd::string", name));
      if (text.Length != 0)
        aNewList.Add(new DoxygenEntity("plainstd::string", text));
      doxyList.Add(new DoxygenEntity(theCommand, aNewList));
    }
    // \code ... \endcode
    // \verbatim ... \endverbatim
    // \dot dotcode \enddot
    // \msc msccode \endmsc
    // \f[ ... \f]
    // \f{ ... \f}
    // \f{env}{ ... \f}
    // \f$ ... \f$
    else if (getBaseCommand(theCommand) == "code" || theCommand == "verbatim" || theCommand == "dot" || theCommand == "msc" || theCommand == "f[" ||
             theCommand == "f{" || theCommand == "f$") {
      if (addCommandUnique_endCommands.Count == 0) {
        // fill in static table of end commands
        addCommandUnique_endCommands["f["] = "f]";
        addCommandUnique_endCommands["f{"] = "f}";
        addCommandUnique_endCommands["f$"] = "f$";
      }
      if (noisy)
        Printf(stdout, "Parsing %s\n", theCommand);

      string endCommand;
      if (addCommandUnique_endCommands.TryGetValue(theCommand, out string mapped))
        endCommand = mapped;
      else
        endCommand = "end" + getBaseCommand(theCommand);

      string content = getStringTilEndCommand(endCommand, tokList);
      aNewList.Add(new DoxygenEntity("plainstd::string", content));
      doxyList.Add(new DoxygenEntity(theCommand, aNewList));
    }
    // \dotfile <file> ["caption"]
    // \mscfile <file> ["caption"]
    else if (theCommand == "dotfile" || theCommand == "mscfile") {
      if (noisy)
        Printf(stdout, "Parsing %s\n", theCommand);
      string file = getNextWord();
      if (file.Length == 0) {
        printListError(WARN_DOXYGEN_COMMAND_ERROR, "Error parsing Doxygen command " + theCommand + ": No file followed the command. Command ignored.");
        return;
      }
      string caption = getNextWord();
      aNewList.Add(new DoxygenEntity("plainstd::string", file));
      if (caption.Length != 0)
        aNewList.Add(new DoxygenEntity("plainstd::string", caption));
      doxyList.Add(new DoxygenEntity(theCommand, aNewList));
    }
    // \image <format> <file> ["caption"] [<sizeindication>=<size>]
    else if (theCommand == "image") {
      if (noisy)
        Printf(stdout, "Parsing %s\n", theCommand);
      string format = getNextWord();
      if (format.Length == 0) {
        printListError(WARN_DOXYGEN_COMMAND_ERROR, "Error parsing Doxygen command " + theCommand + ": No format followed the command. Command ignored.");
        return;
      }
      string file = getNextWord();
      if (file.Length == 0) {
        printListError(WARN_DOXYGEN_COMMAND_ERROR, "Error parsing Doxygen command " + theCommand + ": No name followed the command. Command ignored.");
        return;
      }
      string caption = getNextWord();
      string size = getNextWord();

      aNewList.Add(new DoxygenEntity("plainstd::string", format));
      aNewList.Add(new DoxygenEntity("plainstd::string", file));
      if (caption.Length != 0)
        aNewList.Add(new DoxygenEntity("plainstd::string", caption));
      if (size.Length != 0)
        aNewList.Add(new DoxygenEntity("plainstd::string", size));
      doxyList.Add(new DoxygenEntity(theCommand, aNewList));
    }
    // \addtogroup <name> [(title)]
    else if (theCommand == "addtogroup") {
      if (noisy)
        Printf(stdout, "Parsing %s\n", theCommand);
      string name = getNextWord();
      if (name.Length == 0) {
        printListError(WARN_DOXYGEN_COMMAND_ERROR,
                       "Error parsing Doxygen command " + theCommand + ": There should be at least one word following the command. Command ignored.");
        return;
      }
      int endOfLine = getOneLine(tokList);
      if (endOfLine != m_tokenListIt) {
        aNewList = parse(endOfLine, tokList);
      }
      aNewList.Insert(0, new DoxygenEntity("plainstd::string", name));
      doxyList.Add(new DoxygenEntity(theCommand, aNewList));
      skipEndOfLine();
    }
    // \if <cond> [\else ...] [\elseif <cond> ...] \endif
    else if (theCommand == "if" || theCommand == "ifnot" || theCommand == "else" || theCommand == "elseif") {
      if (noisy)
        Printf(stdout, "Parsing %s\n", theCommand);

      string cond = "";
      bool skipEndif = false;  // if true then we skip endif after parsing block of code
      bool needsCond = (theCommand == "if" || theCommand == "ifnot" || theCommand == "elseif");
      if (needsCond) {
        cond = getNextWord();
        if (cond.Length == 0) {
          printListError(WARN_DOXYGEN_COMMAND_ERROR, "Error parsing Doxygen command " + theCommand + ": No word followed the command. Command ignored.");
          return;
        }
      }

      int nestedCounter = 1;
      int endCommand = tokList.Count;

      // go through the commands and find closing endif or else or elseif
      for (int it = m_tokenListIt; it != tokList.Count; it++) {
        if (tokList[it].m_tokenType == DoxyCommandEnum.COMMAND) {
          if (tokList[it].m_tokenString == "if" || tokList[it].m_tokenString == "ifnot")
            nestedCounter++;
          else if (tokList[it].m_tokenString == "endif")
            nestedCounter--;
          if (nestedCounter == 1 && (tokList[it].m_tokenString == "else" || tokList[it].m_tokenString == "elseif")) {  // else found
            endCommand = it;
            break;
          }
          if (nestedCounter == 0) {  // endif found
            endCommand = it;
            skipEndif = true;
            break;
          }
        }
      }

      if (endCommand == tokList.Count) {
        printListError(WARN_DOXYGEN_COMMAND_EXPECTED, "Expected Doxygen command: endif.");
        return;
      }

      aNewList = parse(endCommand, tokList);
      if (skipEndif)
        m_tokenListIt++;
      if (needsCond)
        aNewList.Insert(0, new DoxygenEntity("plainstd::string", cond));
      doxyList.Add(new DoxygenEntity(theCommand, aNewList));
    }
  }
}

public partial class DoxygenParser {

  private void aliasCommand(string theCommand, List<Token> tokList /* tokList */, List<DoxygenEntity> doxyList) {
    String alias = Getattr(m_node, "feature:doxygen:alias:" + theCommand);
    if (alias == null)
      return;

    doxyList.Add(new DoxygenEntity("plainstd::string", Char(alias)));
  }

  private String getIgnoreFeature(string theCommand, string argument = null) {
    string feature_name = "feature:doxygen:ignore:" + theCommand;
    if (argument != null) {
      feature_name += ':';
      feature_name += argument;
    }

    return Getattr(m_node, feature_name);
  }

  private string getIgnoreFeatureEndCommand(string theCommand) {
    // We may be dealing either with a simple command or with the starting command
    // of a block, as indicated by the value of "range" starting with "end".
    string endCommand = "";
    String range = getIgnoreFeature(theCommand, "range");
    if (range != null) {
      string p = Char(range);
      if (strncmp(p, "end", 3) == 0) {
        if (At(p, 3) == ':') {
          // Normally the end command name follows after the colon.
          endCommand = p.Substring(4);  // C: p + 4
        } else if (At(p, 3) == '\0') {
          // But it may be omitted in which case the default Doxygen convention of
          // using "something"/"endsomething" is used.
          endCommand = "end" + theCommand;
        }
      }
    }

    return endCommand;
  }

  private void ignoreCommand(string theCommand, List<Token> tokList, List<DoxygenEntity> doxyList) {
    string endCommand = getIgnoreFeatureEndCommand(theCommand);
    if (endCommand.Length != 0) {
      int itEnd = getEndCommand(endCommand, tokList);
      if (itEnd == tokList.Count) {
        printListError(WARN_DOXYGEN_COMMAND_EXPECTED, "Expected Doxygen command: " + endCommand + ".");
        return;
      }
      // If we ignore the command, also ignore any whitespace preceding it as we
      // want to avoid having lines consisting of whitespace only or trailing
      // whitespace in general (at least Python, with its pep8 tool, really
      // doesn't like it).
      if (doxyList.Count != 0) {
        int i = doxyList.Count - 1;
        if (doxyList[i].typeOfEntity == "plainstd::string" && doxyList[i].data.Trim(' ', '\t').Length == 0) {
          doxyList.RemoveAt(i);
        }
      }
      // Determine what to do with the part of the comment between the start and
      // end commands: by default, we simply throw it away, but "contents"
      // attribute may be used to change this.
      String contents = getIgnoreFeature(theCommand, "contents");
      if (contents != null) {
        // Currently only "parse" is supported but we may need to add "copy" to
        // handle custom tags which contain text that is supposed to be copied
        // verbatim in the future.
        if (Strcmp(contents, "parse") == 0) {
          List<DoxygenEntity> aNewList = parse(itEnd, tokList);
          doxyList.AddRange(aNewList);  // C++ splice
        } else {
          Swig_error(m_fileName, m_fileLineNo, "Invalid \"doxygen:ignore\" feature \"contents\" attribute \"%s\".\n", Char(contents));
          return;
        }
      }

      m_tokenListIt = itEnd;
      m_tokenListIt++;
    } else {
      String range = getIgnoreFeature(theCommand, "range");
      if (range != null) {
        // Currently we only support "line" but, in principle, we should also
        // support "word" and "paragraph" for consistency with the built-in Doxygen
        // commands which can have either of these three ranges (which are indicated
        // using <word-arg>, (line-arg) and {para-arg} respectively in Doxygen
        // documentation).
        if (Strcmp(range, "line") == 0) {
          // Consume everything until the end of line.
          m_tokenListIt = getOneLine(tokList);
          skipEndOfLine();
        } else {
          Swig_error(m_fileName, m_fileLineNo, "Invalid \"doxygen:ignore\" feature \"range\" attribute \"%s\".\n", Char(range));
          return;
        }
      }
    }
  }

  private void addCommand(string commandString, List<Token> tokList, List<DoxygenEntity> doxyList) {

    string theCommand = stringToLower(commandString);

    if (theCommand == "plainstd::string") {
      string nextPhrase = getStringTilCommand(tokList);
      if (noisy)
        Printf(stdout, "Parsing plain std::string :%s\n", nextPhrase);
      doxyList.Add(new DoxygenEntity("plainstd::string", nextPhrase));
      return;
    }

    switch (commandBelongs(commandString)) {
      case DoxyCommandEnum.SIMPLECOMMAND:
        addSimpleCommand(theCommand, doxyList);
        break;
      case DoxyCommandEnum.COMMANDWORD:
        addCommandWord(theCommand, tokList, doxyList);
        break;
      case DoxyCommandEnum.COMMANDLINE:
        addCommandLine(theCommand, tokList, doxyList);
        break;
      case DoxyCommandEnum.COMMANDPARAGRAPH:
        addCommandParagraph(theCommand, tokList, doxyList);
        break;
      case DoxyCommandEnum.COMMANDENDCOMMAND:
        addCommandEndCommand(theCommand, tokList, doxyList);
        break;
      case DoxyCommandEnum.COMMANDWORDPARAGRAPH:
        addCommandWordParagraph(theCommand, tokList, doxyList);
        break;
      case DoxyCommandEnum.COMMANDWORDLINE:
        addCommandWordLine(theCommand, tokList, doxyList);
        break;
      case DoxyCommandEnum.COMMANDWORDOWORDWORD:
        addCommandWordOWordOWord(theCommand, tokList, doxyList);
        break;
      case DoxyCommandEnum.COMMANDOWORD:
        addCommandOWord(theCommand, tokList, doxyList);
        break;
      case DoxyCommandEnum.COMMANDERRORTHROW:
        addCommandErrorThrow(theCommand, tokList, doxyList);
        break;
      case DoxyCommandEnum.COMMANDUNIQUE:
        addCommandUnique(theCommand, tokList, doxyList);
        break;
      case DoxyCommandEnum.COMMAND_HTML:
        addCommandHtml(theCommand, tokList, doxyList);
        break;
      case DoxyCommandEnum.COMMAND_HTML_ENTITY:
        addCommandHtmlEntity(theCommand, tokList, doxyList);
        break;
      case DoxyCommandEnum.COMMAND_ALIAS:
        aliasCommand(commandString, tokList, doxyList);
        break;
      case DoxyCommandEnum.COMMAND_IGNORE:
        ignoreCommand(commandString, tokList, doxyList);
        break;
      case DoxyCommandEnum.NONE:
      case DoxyCommandEnum.END_LINE:
      case DoxyCommandEnum.PARAGRAPH_END:
      case DoxyCommandEnum.PLAINSTRING:
      case DoxyCommandEnum.COMMAND:
        // TODO: Ensure that these values either are correctly ignored here or can't happen.
        break;
    }
  }

  /*
   * This method converts TokenList to DoxygenEntryList.
   */
  private List<DoxygenEntity> parse(int endParsingIndex, List<Token> tokList, bool root = false) {
    // if we are root, than any strings should be added as 'partofdescription', else as 'plainstd::string'
    string currPlainstringCommandType = root ? "partofdescription" : "plainstd::string";
    List<DoxygenEntity> aNewList = new();

    // Less than check (instead of not equal) is a safeguard in case the
    // iterator is incremented past the end
    while (m_tokenListIt < endParsingIndex) {

      Token currToken = tokList[m_tokenListIt];

      if (noisy)
        Printf(stdout, "Parsing for phrase starting in:%s\n", currToken.toString());

      if (currToken.m_tokenType == DoxyCommandEnum.END_LINE) {
        aNewList.Add(new DoxygenEntity("plainstd::endl"));
        m_tokenListIt++;
      } else if (currToken.m_tokenType == DoxyCommandEnum.COMMAND) {
        m_tokenListIt++;
        addCommand(currToken.m_tokenString, tokList, aNewList);
      } else if (currToken.m_tokenType == DoxyCommandEnum.PLAINSTRING) {
        addCommand(currPlainstringCommandType, tokList, aNewList);
      }

      // If addCommand above misbehaves, it can move the iterator past endParsingIndex
      if (m_tokenListIt > endParsingIndex)
        printListError(WARN_DOXYGEN_UNEXPECTED_ITERATOR_VALUE, "Unexpected iterator value in DoxygenParser::parse");

      if (endParsingIndex != tokList.Count && m_tokenListIt == tokList.Count) {
        // this could happen if we can't reach the original endParsingIndex
        printListError(WARN_DOXYGEN_UNEXPECTED_END_OF_COMMENT, "Unexpected end of Doxygen comment encountered.");
        break;
      }
    }
    return aNewList;
  }

  public List<DoxygenEntity> createTree(Node node, String documentation) {
    m_node = node;

    tokenizeDoxygenComment(Char(documentation), Char(Getfile(documentation)), Getline(documentation));

    if (noisy) {
      Printf(stdout, "---TOKEN LIST---\n");
      printList();
    }

    List<DoxygenEntity> rootList = parse(m_tokenList.Count, m_tokenList, true);

    if (noisy) {
      Printf(stdout, "PARSED LIST\n");
      printTree(rootList);
    }
    return rootList;
  }

  /*
   * Splits 'text' on 'separator' chars. Separator chars are not part of the
   * strings.
   */
  private List<string> split(string text, char separator) {
    List<string> lines = new();
    int prevPos = 0, pos = 0;

    while (pos != -1) {
      pos = text.IndexOf(separator, prevPos);
      lines.Add(text.Substring(prevPos, (pos == -1 ? text.Length : pos) - prevPos));
      prevPos = pos + 1;
    }

    return lines;
  }

  /*
   * Returns true, if 'c' is one of doxygen comment block start
   * characters: *, /, or !
   */
  private bool isStartOfDoxyCommentChar(char c) {
    return strchr("*/!", c) >= 0;
  }

  /*
   * Adds token with Doxygen command to token list, but only if command is one of
   * Doxygen commands. In that case true is returned. If the command is not
   * recognized as a doxygen command, it is ignored and false is returned.
   */
  private bool addDoxyCommand(List<Token> tokList, string cmd) {
    if (commandBelongs(cmd) != DoxyCommandEnum.NONE) {
      tokList.Add(new Token(DoxyCommandEnum.COMMAND, cmd));
      return true;
    } else {
      if (cmd.Length == 0) {
        // This actually indicates a bug in the code in this file, as this
        // function shouldn't be called at all in this case.
        printListError(WARN_DOXYGEN_UNKNOWN_COMMAND, "Unexpected empty Doxygen command.");
        return false;
      }

      // This function is called for the special Doxygen commands, but also for
      // HTML commands (or anything that looks like them, actually) and entities.
      // We don't recognize all of those, so just ignore them and pass them
      // through, but warn about unknown Doxygen commands as ignoring them will
      // often result in wrong output being generated.
      char ch = cmd[0];
      if (ch != '<' && ch != '&') {
        // Before calling printListError() we must ensure that m_tokenListIt used
        // by it is valid.
        int itSave = m_tokenListIt;
        m_tokenListIt = m_tokenList.Count;

        printListError(WARN_DOXYGEN_UNKNOWN_COMMAND, "Unknown Doxygen command: " + cmd + ".");

        m_tokenListIt = itSave;
      }
    }

    return false;
  }

  /*
   * This method copies comment text to output as it is - no processing is
   * done, Doxygen commands are ignored. It is used for commands \verbatim,
   * \htmlonly, \f$, \f[, and \f{.
   */
  private int processVerbatimText(int pos, string line) {
    if (line[pos] == '\\' || line[pos] == '@') {  // check for end commands

      pos++;
      int endOfWordPos = line.AsSpan(pos).IndexOfAnyExcept(DOXYGEN_WORD_CHARS) switch { -1 => -1, int r => pos + r };
      string cmd = line.Substring(pos, (endOfWordPos == -1 ? line.Length : endOfWordPos) - pos);

      if (cmd == CMD_END_HTML_ONLY || cmd == CMD_END_VERBATIM || cmd == CMD_END_LATEX_1 || cmd == CMD_END_LATEX_2 || cmd == CMD_END_LATEX_3 ||
          cmd == CMD_END_CODE) {

        m_isVerbatimText = false;
        addDoxyCommand(m_tokenList, cmd);

      } else {

        m_tokenList.Add(new Token(DoxyCommandEnum.PLAINSTRING,
                                  // include '\' or '@'
                                  line.Substring(pos - 1, (endOfWordPos == -1 ? line.Length : endOfWordPos) - pos + 1)));
      }

      pos = endOfWordPos;

    } else {

      // whitespaces are stored as plain strings
      int startOfPossibleEndCmd = line.IndexOfAny(new[] { '\\', '@' }, pos);
      m_tokenList.Add(new Token(DoxyCommandEnum.PLAINSTRING, line.Substring(pos, (startOfPossibleEndCmd == -1 ? line.Length : startOfPossibleEndCmd) - pos)));
      pos = startOfPossibleEndCmd;
    }

    return pos;
  }

  /*
   * Processes doxy commands for escaped characters: \$ \@ \\ \& \~ \< \> \# \% \" \. \::
   * Handling this separately supports documentation text like \@someText.
   */
  private bool processEscapedChars(ref int pos, string line) {
    if ((pos + 1) < line.Length) {

      // \ and @ with trailing whitespace or quoted get to output as plain string
      string whitespaces = " '\t\n";
      if (whitespaces.IndexOf(line[pos + 1]) >= 0) {
        m_tokenList.Add(new Token(DoxyCommandEnum.PLAINSTRING, line.Substring(pos, 1)));
        pos++;
        return true;
      }
      // these chars can be escaped for doxygen
      string escapedChars = "$@\\&~<>#%\".";
      if (escapedChars.IndexOf(line[pos + 1]) >= 0) {

        addDoxyCommand(m_tokenList, line.Substring(pos + 1, 1));
        pos += 2;
        return true;

      } else if ((pos + 2) < line.Length && line[pos + 1] == ':' && line[pos + 2] == ':') {

        // add command \:: - handling this separately supports documentation
        // text like \::someText
        addDoxyCommand(m_tokenList, line.Substring(pos + 1, 2));
        pos += 3;
        return true;
      }
    }
    return false;
  }

  /*
   * Processes word doxygen commands, like \arg, \c, \b, \return, ...
   */
  private void processWordCommands(ref int pos, string line) {
    pos++;
    int endOfWordPos = getEndOfWordCommand(line, pos);

    string cmd = line.Substring(pos, (endOfWordPos == -1 ? line.Length : endOfWordPos) - pos);
    if (cmd.Length == 0) {
      // This was a bare backslash, just ignore it.
      return;
    }

    addDoxyCommand(m_tokenList, cmd);

    // A flag for whether we want to skip leading spaces after the command
    bool skipLeadingSpace = true;

    if (cmd == CMD_HTML_ONLY || cmd == CMD_VERBATIM || cmd == CMD_LATEX_1 || cmd == CMD_LATEX_2 || cmd == CMD_LATEX_3 || getBaseCommand(cmd) == CMD_CODE) {

      m_isVerbatimText = true;

      // Skipping leading space is necessary with inline \code command,
      // and it won't hurt anything for block \code (TODO: are the other
      // commands also compatible with skip leading space?  If so, just
      // do it every time.)
      if (getBaseCommand(cmd) == CMD_CODE)
        skipLeadingSpace = true;
      else
        skipLeadingSpace = false;
    } else if (cmd.StartsWith("end", StringComparison.Ordinal)) {
      // If processing an "end" command such as "endlink", don't skip
      // the space before the next string
      skipLeadingSpace = false;
    }

    if (skipLeadingSpace) {
      // skip any possible spaces after command, because some commands have parameters,
      // and spaces between command and parameter must be ignored.
      if (endOfWordPos != -1) {
        endOfWordPos = line.AsSpan(endOfWordPos).IndexOfAnyExcept(" \t") switch { -1 => -1, int r => endOfWordPos + r };
      }
    }

    pos = endOfWordPos;
  }

  private void processHtmlTags(ref int pos, string line) {
    bool isEndHtmlTag = false;
    pos++;
    if (line.Length > pos && line[pos] == '/') {
      isEndHtmlTag = true;
      pos++;
    }

    int endHtmlPos = line.IndexOfAny(new[] { '\t', ' ', '>' }, pos);

    string cmd = line.Substring(pos, (endHtmlPos == -1 ? line.Length : endHtmlPos) - pos);
    pos = endHtmlPos;

    // prepend '<' to distinguish HTML tags from doxygen commands
    if (cmd.Length != 0 && addDoxyCommand(m_tokenList, "<" + cmd)) {
      // it is a valid HTML command
      if (pos == -1) {
        pos = line.Length;
      }
      if (At(line, pos) != '>') {
        // it should be HTML tag with args,
        // for example <A ...>, <IMG ...>, ...
        if (isEndHtmlTag) {
          m_tokenListIt = m_tokenList.Count;
          printListError(WARN_DOXYGEN_HTML_ERROR, "Doxygen HTML error for tag " + cmd + ": Illegal end HTML tag without greater-than ('>') found.");
        }

        endHtmlPos = line.IndexOf('>', pos);
        if (endHtmlPos == -1) {
          m_tokenListIt = m_tokenList.Count;
          printListError(WARN_DOXYGEN_HTML_ERROR, "Doxygen HTML error for tag " + cmd + ": HTML tag without greater-than ('>') found.");
        }
        // add args of HTML command, like link URL, image URL, ...
        m_tokenList.Add(new Token(DoxyCommandEnum.PLAINSTRING, line.Substring(pos, (endHtmlPos == -1 ? line.Length : endHtmlPos) - pos)));
        pos = endHtmlPos;
      } else {
        if (isEndHtmlTag) {
          m_tokenList.Add(new Token(DoxyCommandEnum.PLAINSTRING, END_HTML_TAG_MARK));
        } else {
          // it is a simple tag, so push empty string
          m_tokenList.Add(new Token(DoxyCommandEnum.PLAINSTRING, ""));
        }
      }

      if (pos != -1 && pos < line.Length) {
        pos++;  // skip '>'
      }
    } else {
      // the command is not HTML supported by Doxygen, < and > will be
      // replaced by HTML entities &lt; and &gt; respectively,
      addDoxyCommand(m_tokenList, "&lt");
      m_tokenList.Add(new Token(DoxyCommandEnum.PLAINSTRING, cmd));
    }
  }

  private void processHtmlEntities(ref int pos, string line) {
    int endOfWordPos = line.AsSpan(pos + 1).IndexOfAnyExcept("abcdefghijklmnopqrstuvwxyz") switch { -1 => -1, int r => pos + 1 + r };

    if (endOfWordPos != -1) {

      if (line[endOfWordPos] == ';' && (endOfWordPos - pos) > 1) {
        // if entity is not recognized by Doxygen (not in the list of
        // commands) nothing is added (here and in Doxygen).
        addDoxyCommand(m_tokenList, line.Substring(pos, endOfWordPos - pos));
        endOfWordPos++;  // skip ';'
      } else {
        // it is not an entity - add entity for ampersand and the rest of string
        addDoxyCommand(m_tokenList, "&amp");
        m_tokenList.Add(new Token(DoxyCommandEnum.PLAINSTRING, line.Substring(pos + 1, endOfWordPos - pos - 1)));
      }
    }
    pos = endOfWordPos;
  }

  /*
   * This method processes normal comment, which has to be tokenized.
   */
  private int processNormalComment(int pos, string line) {
    switch (line[pos]) {
      case '\\':
      case '@':
        if (processEscapedChars(ref pos, line)) {
          break;
        }
        // handle word commands \arg, \c, \return, ... and \f[, \f$, ... commands
        processWordCommands(ref pos, line);
        break;

      case ' ':  // whitespace
      case '\t':
        {
          // whitespaces are stored as plain strings
          int startOfNextWordPos = line.AsSpan(pos + 1).IndexOfAnyExcept(" \t") switch { -1 => -1, int r => pos + 1 + r };
          m_tokenList.Add(new Token(DoxyCommandEnum.PLAINSTRING, line.Substring(pos, (startOfNextWordPos == -1 ? line.Length : startOfNextWordPos) - pos)));
          pos = startOfNextWordPos;
        }
        break;

      case '<':
        processHtmlTags(ref pos, line);
        break;
      case '>':  // this char is detected here only when it is not part of HTML tag
        addDoxyCommand(m_tokenList, "&gt");
        pos++;
        break;
      case '&':
        processHtmlEntities(ref pos, line);
        break;
      case '"':
        m_isInQuotedString = true;
        m_tokenList.Add(new Token(DoxyCommandEnum.PLAINSTRING, "\""));
        pos++;
        break;
      default:
        m_tokenListIt = m_tokenList.Count;
        printListError(WARN_DOXYGEN_UNKNOWN_CHARACTER, "Unknown special character in Doxygen comment: " + line[pos] + ".");
        break;
    }

    return pos;
  }

  /*
   * This is the main method, which tokenizes Doxygen comment to words and
   * doxygen commands.
   */
  private void tokenizeDoxygenComment(string doxygenComment, string fileName, int fileLine) {
    m_isVerbatimText = false;
    m_isInQuotedString = false;
    m_tokenList.Clear();
    m_fileLineNo = fileLine;
    m_fileName = fileName;

    List<string> lines = split(doxygenComment, '\n');

    // remove trailing spaces, because they cause additional new line at the end
    // comment, which is wrong, because these spaces are space preceding
    // end of comment :  '  */'
    if (doxygenComment.Length != 0 && doxygenComment[doxygenComment.Length - 1] == ' ') {

      string lastLine = lines[lines.Count - 1];

      if (trim(lastLine).Length == 0) {
        lines.RemoveAt(lines.Count - 1);  // remove trailing empty line
      }
    }

    foreach (string line in lines) {
      int pos = line.AsSpan().IndexOfAnyExcept(" \t");

      if (pos == -1) {
        m_tokenList.Add(new Token(DoxyCommandEnum.END_LINE, "\n"));
        continue;
      }
      // skip sequences of '*', '/', and '!' of any length
      bool isStartOfCommentLineCharFound = false;
      while (pos < line.Length && isStartOfDoxyCommentChar(line[pos])) {
        pos++;
        isStartOfCommentLineCharFound = true;
      }

      if (pos == line.Length) {
        m_tokenList.Add(new Token(DoxyCommandEnum.END_LINE, "\n"));
        continue;
      }
      // if 'isStartOfCommentLineCharFound' then preserve leading spaces, so
      // ' *    comment' gets translated to ' *    comment', not ' * comment'
      // This is important to keep formatting for comments translated to Python.
      if (isStartOfCommentLineCharFound && line[pos] == ' ') {
        pos++;  // points to char after ' * '
        if (pos == line.Length) {
          m_tokenList.Add(new Token(DoxyCommandEnum.END_LINE, "\n"));
          continue;
        }
      }
      // line[pos] may be ' \t' or start of word, it there was no '*', '/' or '!'
      // at beginning of the line. Make sure it points to start of the first word
      // in the line.
      if (isStartOfCommentLineCharFound) {
        int firstWordPos = line.AsSpan(pos).IndexOfAnyExcept(" \t") switch { -1 => -1, int r => pos + r };
        if (firstWordPos == -1) {
          m_tokenList.Add(new Token(DoxyCommandEnum.END_LINE, "\n"));
          continue;
        }

        if (firstWordPos > pos) {
          m_tokenList.Add(new Token(DoxyCommandEnum.PLAINSTRING, line.Substring(pos, firstWordPos - pos)));
          pos = firstWordPos;
        }
      } else {
        m_tokenList.Add(new Token(DoxyCommandEnum.PLAINSTRING, line.Substring(0, pos)));
      }

      while (pos != -1) {
        // find the end of the word
        int doxyCmdOrHtmlTagPos = line.IndexOfAny(new[] { '\\', '@', '<', '>', '&', '"', ' ', '\t' }, pos);
        if (doxyCmdOrHtmlTagPos != pos) {
          // plain text found
          // if the last char is punctuation, make it a separate word, otherwise
          // it may be included with word also when not appropriate, for example:
          //   colors are \b red, green, and blue --> colors are <b>red,</b> green, and blue
          // instead of (comma not bold):
          //   colors are \b red, green, and blue --> colors are <b>red</b>, green, and blue
          // In Python it looks even worse:
          //   colors are \b red, green, and blue --> colors are 'red,' green, and blue
          string text = line.Substring(pos, (doxyCmdOrHtmlTagPos == -1 ? line.Length : doxyCmdOrHtmlTagPos) - pos);
          string punctuations = ".,:";
          int textSize = text.Length;

          if (text.Length != 0 && punctuations.IndexOf(text[text.Length - 1]) >= 0 &&
              // but do not break ellipsis (...)
              !(textSize > 1 && text[textSize - 2] == '.')) {
            m_tokenList.Add(new Token(DoxyCommandEnum.PLAINSTRING, text.Substring(0, text.Length - 1)));
            m_tokenList.Add(new Token(DoxyCommandEnum.PLAINSTRING, text.Substring(text.Length - 1)));
          } else {
            m_tokenList.Add(new Token(DoxyCommandEnum.PLAINSTRING, text));
          }
        }

        pos = doxyCmdOrHtmlTagPos;
        if (pos != -1) {
          if (m_isVerbatimText) {
            pos = processVerbatimText(pos, line);

          } else if (m_isInQuotedString) {

            if (line[pos] == '"') {
              m_isInQuotedString = false;
            }
            m_tokenList.Add(new Token(DoxyCommandEnum.PLAINSTRING, line.Substring(pos, 1)));
            pos++;

          } else {
            pos = processNormalComment(pos, line);
          }
        }
      }
      m_tokenList.Add(new Token(DoxyCommandEnum.END_LINE, "\n"));  // add when pos == npos - end of line
    }

    m_tokenListIt = 0;
  }

  private void printList() {

    int tokNo = 0;
    for (int it = 0; it != m_tokenList.Count; it++, tokNo++) {

      Printf(stdout, "%s ", m_tokenList[it].toString());

      if ((tokNo % TOKENSPERLINE) == 0) {
        Printf(stdout, "\n");
      }
    }
  }

  private void printListError(int warningType, string message) {
    int curLine = m_fileLineNo;
    for (int it = 0; it != m_tokenListIt; it++) {
      if (m_tokenList[it].m_tokenType == DoxyCommandEnum.END_LINE) {
        curLine++;
      }
    }

    Swig_warning(warningType, m_fileName, curLine, "%s\n", message);
  }
}
