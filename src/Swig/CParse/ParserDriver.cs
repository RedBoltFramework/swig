using System.Collections.Generic;
using static Swig.parser_h;

namespace Swig;

// The port of yyparse from the bison skeleton yacc.c. Parser.g.cs holds the tables and the actions.
public static partial class parser_y {
  public static int yychar;
  public static YYSTYPE yylval;
  public static int yynerrs;

  // yyparse is not reentrant: the parses share the stacks. No action starts a parse.
  // yyparse does not clear the popped slots, because an empty rule reads such a slot.
  private static readonly YYSTYPE[] yyvs = new YYSTYPE[YYMAXDEPTH];
  private static int yyvsp;
  private static readonly int[] yyss = new int[YYMAXDEPTH];
  private static int yyhigh;   // The highest used slot of the two stacks, for all parses.
  internal static YYSTYPE yyval;

  internal static void yyclearin() => yychar = YYEMPTY;

  public static int yyparse() => yyparse(yylex, yyreduce);

  // The test gives its own scanner and actions.
  internal static int yyparse(Func<int> yylex, Action<int> yyaction) {
    int yystate = 0;
    int yyerrstatus = 0;
    int yyssp = 0;
    int yyn;
    int yytoken;
    int yylen;

    Array.Clear(yyvs, 0, yyhigh + 1);   // Thus a parse does not depend on the values of the parse before it.
    yyvsp = 0;
    yychar = YYEMPTY;
    goto yysetstate;

  yynewstate:
    yyssp++;

  yysetstate:
    yyss[yyssp] = yystate;
    yyhigh = Math.Max(yyhigh, yyssp);
    if (YYMAXDEPTH - 1 <= yyssp) {
      yyerror("memory exhausted");
      return 2;
    }
    if (yystate == YYFINAL)
      return 0;

    yyn = yypact[yystate];
    if (yypact_value_is_default(yyn))
      goto yydefault;

    if (yychar == YYEMPTY) {
      // The grammar does not accept a doc comment at each position. Drop such a comment; it is not a syntax error.
      do yychar = yylex();
      while (yychar is DOXYGENSTRING or DOXYGENPOSTSTRING && !yyaccepts(yyssp, yychar));
    }

    if (yychar <= END) {
      yychar = END;
      yytoken = END;
    } else if (yychar == YYerror) {
      yychar = YYUNDEF;
      goto yyerrlab1;
    } else {
      yytoken = yychar;
    }

    yyn += yytoken;
    if (yyn < 0 || YYLAST < yyn || yycheck[yyn] != yytoken)
      goto yydefault;
    yyn = yytable[yyn];
    if (yyn <= 0) {
      if (yytable_value_is_error(yyn))
        goto yyerrlab;
      yyn = -yyn;
      goto yyreduce;
    }

    if (yyerrstatus != 0)
      yyerrstatus--;

    yystate = yyn;
    yyvs[++yyvsp] = yylval;
    yychar = YYEMPTY;
    goto yynewstate;

  yydefault:
    yyn = yydefact[yystate];
    if (yyn == 0)
      goto yyerrlab;

  yyreduce:
    yylen = yyr2[yyn];
    yyval = yyvs[yyvsp + 1 - yylen];
    yyaction(yyn);

    yyvsp -= yylen;
    yyssp -= yylen;
    yyvs[++yyvsp] = yyval;

    {
      int yylhs = yyr1[yyn] - YYNTOKENS;
      int yyi = yypgoto[yylhs] + yyss[yyssp];
      yystate = 0 <= yyi && yyi <= YYLAST && yycheck[yyi] == yyss[yyssp] ? yytable[yyi] : yydefgoto[yylhs];
    }
    goto yynewstate;

  yyerrlab:
    if (yyerrstatus == 0) {
      ++yynerrs;
      yyerror("syntax error");
    }

    if (yyerrstatus == 3) {
      // The parser did not use the lookahead token after an error, thus discard it.
      if (yychar <= END) {
        if (yychar == END)
          return 1;
      } else {
        yychar = YYEMPTY;
      }
    }

  yyerrlab1:
    yyerrstatus = 3;

    for (;;) {
      yyn = yypact[yystate];
      if (!yypact_value_is_default(yyn)) {
        yyn += YYerror;
        if (0 <= yyn && yyn <= YYLAST && yycheck[yyn] == YYerror) {
          yyn = yytable[yyn];
          if (0 < yyn)
            break;
        }
      }
      if (yyssp == 0)
        return 1;
      yyvsp--;
      yyssp--;
      yystate = yyss[yyssp];
    }

    yyvs[++yyvsp] = yylval;
    yystate = yyn;
    goto yynewstate;
  }

  // Runs the reductions on a copy of the state stack, to find if the parser can shift the token.
  private static bool yyaccepts(int yyssp, int yytoken) {
    var states = new List<int>(yyss[..(yyssp + 1)]);
    for (;;) {
      int yyn = yypact[states[^1]];
      int yyi = yyn + yytoken;
      if (!yypact_value_is_default(yyn) && 0 <= yyi && yyi <= YYLAST && yycheck[yyi] == yytoken) {
        if (yytable[yyi] > 0)
          return true;
        if (yytable_value_is_error(yytable[yyi]))
          return false;
        yyn = -yytable[yyi];
      } else if ((yyn = yydefact[states[^1]]) == 0) {
        return false;
      }
      states.RemoveRange(states.Count - yyr2[yyn], yyr2[yyn]);
      int yylhs = yyr1[yyn] - YYNTOKENS;
      int yyg = yypgoto[yylhs] + states[^1];
      states.Add(0 <= yyg && yyg <= YYLAST && yycheck[yyg] == states[^1] ? yytable[yyg] : yydefgoto[yylhs]);
    }
  }
}
