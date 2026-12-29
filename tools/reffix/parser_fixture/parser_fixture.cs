using System;
using System.IO;
using System.Linq;
using System.Text;
using Swig;

// Runs yyparse on token streams and compares the reductions with the trace of the C parser.
// Each line of tokens.txt is a stream of token numbers. The same line of expected.txt is the trace:
// "r<rule>:<yyval.intvalue>" for each reduction, then the result and the number of syntax errors.
string dir = args.Length > 0 ? args[0] : throw new ArgumentException("usage: parser_fixture <directory>");
string[] streams = File.ReadAllLines(Path.Combine(dir, "tokens.txt"));
string[] expected = File.ReadAllLines(Path.Combine(dir, "expected.txt"));
if (streams.Length == 0 || streams.Length != expected.Length)
  throw new InvalidDataException("tokens.txt and expected.txt must have the same number of lines");

int failures = 0;
for (int i = 0; i < streams.Length; i++) {
  int[] tokens = streams[i].Split(' ').Select(int.Parse).ToArray();
  var trace = new StringBuilder();
  int pos = 0;
  int errors = parser_y.yynerrs;
  int result = parser_y.yyparse(
    () => {
      parser_y.yylval.intvalue = ++pos;
      return pos <= tokens.Length ? tokens[pos - 1] : parser_h.END;
    },
    rule => {
      trace.Append($" r{rule}:{parser_y.yyval.intvalue}");
      if (rule % 97 == 0)
        parser_y.yyclearin();
    });
  trace.Append($" = {result} {parser_y.yynerrs - errors}");
  if (trace.ToString() != expected[i]) {
    failures++;
    Console.WriteLine($"line {i + 1}: the trace is different\n  C: {expected[i]}\n  C#:{trace}");
  }
}
Console.WriteLine($"{streams.Length} streams, {failures} failures");
return failures == 0 ? 0 : 1;
