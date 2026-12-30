using System.Collections.Generic;
using System.Text;

namespace Swig;

// Local extension: the attribute kind of the typemap csclassmodifiers. PORTING.md has the rules.
// kind="value": the proxy is a blittable struct with the fields of the C++ class.
// kind="generic": a class template becomes a generic value struct, without %template.
// kind="handle": the proxy is a struct with one pointer. It has a copy of each base method, because a struct has no base.
// kind="fieldhandle": a handle with a property for each field. The nested struct Layout has the fields.
public partial class CSHARP {
  private bool has_class_kinds;                         // The input has a csclassmodifiers typemap with the attribute kind
  private string class_kind;                            // The kind of the current class, or null
  private List<(string name, string code)> class_methods;  // The methods and the properties of the current handle class
  private readonly Dictionary<Node, List<(string name, string code)>> handle_methods = new(ReferenceEqualityComparer.Instance);
  private String layout_native_code;   // One row for each value class: the size and the offsets in C++
  private String layout_managed_code;  // One check for each value class
  private String inline_arrays;        // One line for each inline array: its length
  private string inline_array_modifiers;  // The value of %pragma(csharp) inlinearrays, or null
  private bool microsoft_bitfields;       // %pragma(csharp) bitfields="microsoft"

  // All processes of -jobs use this before the generation. At that time a typemap lookup does not give the kind.
  public static bool hasClassKinds(Node n) {
    if (Equal(nodeType(n), "typemap") && Equal(Getattr(n, "method"), "csclassmodifiers")) {
      for (Parm p = Getattr(n, "kwargs"); p != null; p = nextSibling(p)) {
        if (Equal(Getattr(p, "name"), "kind"))
          return true;
      }
    }
    for (Node c = firstChild(n); c != null; c = nextSibling(c)) {
      if (hasClassKinds(c))
        return true;
    }
    return false;
  }

  private string classKind(Node n) {
    if (!has_class_kinds || !proxy_flag)
      return null;
    Node attributes = NewHash();
    typemapLookup(n, "csclassmodifiers", Getattr(n, "name"), WARN_NONE, attributes);
    String kind = Getattr(attributes, "tmap:csclassmodifiers:kind");
    return kind != null ? Char(kind) : null;
  }

  private const string EXPLICIT_LAYOUT = "[global::System.Runtime.InteropServices.StructLayout(global::System.Runtime.InteropServices.LayoutKind.Explicit)]";
  private const string UNION_FIELD = "[global::System.Runtime.InteropServices.FieldOffset(0)] ";

  private static bool isUnion(Node n) => Equal(Getattr(n, "kind"), "union");

  // The base class that emitProxyClassDefAndCPPCasts() uses
  private Node proxyBase(Node n) {
    for (Iterator i = First(Getattr(n, "bases")); i.item != null; i = Next(i)) {
      if (!GetFlag(i.item, "feature:ignore") && !GetFlag(i.item, "feature:interface") && getProxyName(Getattr(i.item, "name")) != null)
        return i.item;
    }
    return null;
  }

  private void beginLocalClass(Node n) {
    class_kind = classKind(n);
    class_methods = null;
    if (class_kind is "handle" or "fieldhandle")
      handle_methods[n] = class_methods = new();
    else if (class_kind != null && class_kind != "value")
      Swig_error(Getfile(n), Getline(n), "Unknown kind '%s' in the csclassmodifiers typemap for %s.\n", class_kind, SwigType_namestr(Getattr(n, "name")));
    if (class_kind is "value" or "fieldhandle" && cparse_cplusplus == 0)
      Swig_error(Getfile(n), Getline(n), "The %s class %s needs the option -c++.\n", class_kind, proxy_class_name);
  }

  private void endLocalClass(Node n) {
    if (class_kind is "value" or "fieldhandle")
      emitFields(n);
    if (class_kind is "handle" or "fieldhandle")
      emitHandleClass(n);
  }

  // A value class and a fieldhandle class have no native accessor for a field. A variable from %extend is not a field.
  private bool isValueField(Node n) {
    return class_kind is "value" or "fieldhandle" && Extend == 0 && SmartPointer == 0;
  }

  private static List<Node> valueFields(Node n) {
    List<Node> fields = new();
    bool is_public = !Equal(Getattr(n, "kind"), "class");
    for (Node c = firstChild(n); c != null; c = nextSibling(c)) {
      if (Equal(nodeType(c), "access"))
        is_public = Equal(Getattr(c, "kind"), "public");
      else if (is_public && Equal(nodeType(c), "cdecl") && Equal(Getattr(c, "kind"), "variable") && !Swig_storage_isstatic(c) && !GetFlag(c, "feature:ignore") &&
               Getattr(c, "sym:name") != null)
        fields.Add(c);
    }
    return fields;
  }

  // Returns the value of a C integer expression, or null. A name can be an enum item or a constant.
  private static long? constantValue(string text, Node scope = null) => evaluateAll(text, scope) is Constant value ? (long)value.Value : null;

  private static int long_bits, pointer_bits;  // The data model of evaluate()

  // The output has no target. Returns null if the value is different on Linux, on Windows or on wasm32.
  private static Constant? evaluateAll(string text, Node scope) {
    var old = (long_bits, pointer_bits);
    Constant? result = null;
    foreach (var model in new[] { (32, 32), (32, 64), (64, 64) }) {
      (long_bits, pointer_bits) = model;
      Constant? value = evaluate(text, scope);
      if (value == null || (result != null && value?.Value != result?.Value)) {
        result = null;
        break;
      }
      result = value;
    }
    (long_bits, pointer_bits) = old;
    return result;
  }

  // A C integer with its type. A type with less than 32 bits becomes int in an operation.
  private readonly record struct Constant(System.Int128 Value, int Bits, bool Signed) {
    public Constant To(int bits, bool signed) {
      System.Int128 low = Value & ((System.Int128.One << bits) - 1);
      return new(signed && (low >> (bits - 1)) != 0 ? low - (System.Int128.One << bits) : low, bits, signed);
    }
    public Constant Promote() => Bits < 32 ? new(Value, 32, true) : this;
    public static Constant Bool(bool value) => new(value ? 1 : 0, 32, true);
  }

  private static readonly string[][] BINARY_OPERATORS = [["||"], ["&&"], ["|"], ["^"], ["&"], ["==", "!="], ["<=", ">=", "<", ">"], ["<<", ">>"], ["+", "-"], ["*", "/", "%"]];

  private static (int bits, bool signed) scalarType(string text) {
    if (text.Contains('*') || text.Trim().StartsWith("p."))
      return (pointer_bits, false);
    SwigType type = NewString(text.Trim());
    (int bits, bool signed) = integerType(type);
    return bits != 0 ? (bits, signed) : Char(SwigType_str(SwigType_typedef_resolve_all(type), null)) switch {
      "long" => (long_bits, true),
      "unsigned long" => (long_bits, false),
      _ => (0, false)
    };
  }

  private static Constant? evaluate(string text, Node scope, int depth = 0) {
    int at = 0;
    if (depth > 32)  // A name refers to itself.
      return null;
    Constant? result = conditional();
    skipSpaces();
    return at == text.Length ? result : null;

    void skipSpaces() {
      while (at < text.Length && char.IsWhiteSpace(text[at]))
        at++;
    }
    bool accept(string s) {
      skipSpaces();
      if (string.CompareOrdinal(text, at, s, 0, s.Length) != 0)
        return false;
      // "&" is not the start of "&&", and "<" is not the start of "<<".
      if (s is "&" or "|" or "<" or ">" && at + 1 < text.Length && text[at + 1] == s[0])
        return false;
      at += s.Length;
      return true;
    }
    Constant? conditional() {
      Constant? condition = binary(0);
      if (!accept("?"))
        return condition;
      Constant? yes = conditional();
      if (!accept(":"))
        return null;
      Constant? no = conditional();
      return condition is Constant c ? (c.Value != 0 ? yes : no) : null;
    }
    Constant? binary(int level) {
      if (level == BINARY_OPERATORS.Length)
        return unary();
      Constant? left = binary(level + 1);
      while (System.Array.Find(BINARY_OPERATORS[level], accept) is string op)
        left = operate(op, left, binary(level + 1));
      return left;
    }
    Constant? operate(string op, Constant? left, Constant? right) {
      if (left?.Promote() is not Constant a || right?.Promote() is not Constant b)
        return null;
      if (op is "<<" or ">>") {
        if (b.Value < 0 || b.Value >= a.Bits)
          return null;
        return new Constant(op == "<<" ? a.Value << (int)b.Value : a.Value >> (int)b.Value, 0, false).To(a.Bits, a.Signed);
      }
      if (op is "&&" or "||")
        return Constant.Bool(op == "&&" ? a.Value != 0 && b.Value != 0 : a.Value != 0 || b.Value != 0);
      int bits = System.Math.Max(a.Bits, b.Bits);
      bool signed = (a.Bits < bits || a.Signed) && (b.Bits < bits || b.Signed);
      System.Int128 x = a.To(bits, signed).Value, y = b.To(bits, signed).Value;
      if (op is "/" or "%" && y == 0)
        return null;
      return op switch {
        "==" => Constant.Bool(x == y), "!=" => Constant.Bool(x != y), "<" => Constant.Bool(x < y), ">" => Constant.Bool(x > y),
        "<=" => Constant.Bool(x <= y), ">=" => Constant.Bool(x >= y),
        _ => new Constant(op switch { "|" => x | y, "^" => x ^ y, "&" => x & y, "+" => x + y, "-" => x - y, "*" => x * y, "/" => x / y, _ => x % y }, 0, false).To(bits, signed)
      };
    }
    Constant? unary() {
      if (accept("+"))
        return unary()?.Promote();
      if (accept("-"))
        return unary()?.Promote() is Constant n ? new Constant(-n.Value, 0, false).To(n.Bits, n.Signed) : null;
      if (accept("~"))
        return unary()?.Promote() is Constant n ? new Constant(~n.Value, 0, false).To(n.Bits, n.Signed) : null;
      if (accept("!"))
        return unary() is Constant n ? Constant.Bool(n.Value == 0) : null;
      if (accept("(")) {
        int close = text.IndexOf(')', at);
        if (close > 0 && System.Text.RegularExpressions.Regex.IsMatch(text[at..close], @"^\s*[A-Za-z_][\w:\s]*$") && scalarType(text[at..close]) is (> 0, _) type) {
          bool is_bool = Equal(SwigType_typedef_resolve_all(NewString(text[at..close].Trim())), "bool");
          at = close + 1;
          return unary() is Constant n ? (is_bool ? new Constant(n.Value != 0 ? 1 : 0, 8, false) : n.To(type.bits, type.signed)) : null;
        }
        Constant? inner = conditional();
        return accept(")") ? inner : null;
      }
      if (at < text.Length && text[at] == '\'')
        return character();
      int start = at;
      while (at < text.Length && (char.IsLetterOrDigit(text[at]) || text[at] == '_' || text[at] == ':' && (at + 1 < text.Length && text[at + 1] == ':' || at > start && text[at - 1] == ':')))
        at++;
      string word = text[start..at];
      if (word.Length == 0)
        return null;
      if (char.IsDigit(word[0]))
        return number(word);
      if (word == "sizeof" && accept("(")) {
        int close = text.IndexOf(')', at);
        if (close < 0)
          return null;
        string type = text[at..close];
        at = close + 1;
        int size = type.Trim() switch { "float" => 32, "double" => 64, _ => scalarType(type).bits };
        return size != 0 ? new Constant(size / 8, pointer_bits, false) : null;
      }
      return named(word);
    }
    Constant? named(string word) {
      if (word is "true" or "false")
        return Constant.Bool(word == "true");
      Node item = enumItem(word, scope);
      if (enumItemValue(item) is long value)
        return value is >= int.MinValue and <= int.MaxValue ? new Constant(value, 32, true) : value is >= 0 and <= uint.MaxValue ? new Constant(value, 32, false) : new Constant(value, 64, true);
      if (item == null || Getattr(item, "value") == null)
        return null;
      string constant = Getattr(item, "stringval") != null ? $"'{Char(Getattr(item, "stringval"))}'" : Char(Getattr(item, "value"));
      if (Equal(nodeType(item), "constant"))
        return SwigType_type(Getattr(item, "type")) == T_STRING ? null : evaluate(constant, Getattr(item, "sym:symtab"), depth + 1);
      if (!Equal(nodeType(item), "cdecl") || !Char(Getattr(item, "type")).StartsWith("q(const)") || Len(Getattr(item, "decl")) != 0)
        return null;
      (int bits, bool signed) = scalarType(Char(SwigType_strip_qualifiers(Getattr(item, "type"))));
      return bits != 0 ? evaluate(constant, Getattr(item, "sym:symtab"), depth + 1)?.To(bits, signed) : null;
    }
    static Constant? number(string word) {
      string digits = word.TrimEnd('u', 'U', 'l', 'L');
      string suffix = word[digits.Length..].ToUpperInvariant();
      ulong value = 0;
      int radix = digits.StartsWith("0x", System.StringComparison.OrdinalIgnoreCase) ? 16 : digits.StartsWith("0b", System.StringComparison.OrdinalIgnoreCase) ? 2 : digits[0] == '0' ? 8 : 10;
      foreach (char c in radix is 16 or 2 ? digits[2..] : digits) {
        int digit = char.IsAsciiHexDigit(c) ? System.Convert.ToInt32(c.ToString(), 16) : 99;
        if (digit >= radix)
          return null;
        value = value * (ulong)radix + (ulong)digit;
      }
      bool unsigned = suffix.Contains('U');
      int bits = suffix.Contains("LL") || (suffix.Contains('L') && long_bits == 64) || value > uint.MaxValue || (value > int.MaxValue && radix == 10 && !unsigned) ? 64 : 32;
      return new Constant(value, bits, !unsigned && value <= (bits == 64 ? (ulong)long.MaxValue : int.MaxValue));
    }
    // The text of a character is a C literal, or the character itself between quotes.
    Constant? character() {
      var m = System.Text.RegularExpressions.Regex.Match(text[at..], @"^'(?:\\(?:x([0-9A-Fa-f]+)|([0-7]{1,3})|(.))|([\s\S]))'");
      if (!m.Success)
        return null;
      at += m.Length;
      int code = m.Groups[1].Success ? System.Convert.ToInt32(m.Groups[1].Value, 16) : m.Groups[2].Success ? System.Convert.ToInt32(m.Groups[2].Value, 8)
                 : m.Groups[4].Success ? m.Groups[4].Value[0] : m.Groups[3].Value[0] switch { 'n' => 10, 't' => 9, 'r' => 13, 'a' => 7, 'b' => 8, 'f' => 12, 'v' => 11, char c => c };
      return new Constant(code, 0, false).To(8, true);
    }
  }

  // C# accepts the C text "sizeof(long)", but its long always has 64 bits.
  private static void checkLong(Node n, string text) {
    if (System.Text.RegularExpressions.Regex.IsMatch(text, @"\blong\b"))
      Swig_error(Getfile(n), Getline(n), "The value %s of %s has no number for all targets. Write its C# value with %%csconstvalue.\n", text, Getattr(n, "name"));
  }

  // The C# text of a number that has the C# type 'type', or null if the value or the type is not known. For %feature("cs:constresolve", "value").
  private static string constantText(string text, Node scope, string type) {
    if (evaluateAll(text, scope) is not Constant constant)
      return null;
    System.Int128 value = constant.Value;
    if (type.EndsWith("CULong"))
      return value >= 0 && value <= uint.MaxValue ? $"new({value}U)" : null;
    if (type.EndsWith("CLong"))
      return value >= int.MinValue && value <= int.MaxValue ? $"new({value})" : null;
    if (type == "bool")
      return value == 0 ? "false" : value == 1 ? "true" : null;  // SWIG gives "a > b ? 8 : 0" the type bool.
    int bits = type switch { "sbyte" or "byte" => 8, "short" or "ushort" => 16, "int" or "uint" => 32, "long" or "ulong" => 64, _ => 0 };
    if (bits == 0 || value < -(System.Int128.One << (bits - 1)) || value >= System.Int128.One << bits)
      return null;  // The cast would remove bits. The C# compiler reports the C text.
    return new Constant(value, 0, false).To(bits, type is "sbyte" or "short" or "int" or "long").Value == value ? value.ToString() : $"unchecked(({type})({value}))";
  }

  // SWIG does not find "E::X" if E is an unscoped enum.
  private static Node enumItem(string name, Node scope) {
    Node item = Swig_symbol_clookup(NewString(name), scope);
    int at = name.LastIndexOf("::");
    if (item != null || at < 0)
      return item;
    Node owner = Swig_symbol_clookup(NewString(name[..at]), scope);
    if (owner == null || !Equal(nodeType(owner), "enum"))
      return null;
    for (item = firstChild(owner); item != null && !Equal(Getattr(item, "name"), name[(at + 2)..]); item = nextSibling(item)) { }
    return item;
  }

  private static readonly Dictionary<Node, long?> enum_values = new(ReferenceEqualityComparer.Instance);

  private static long? enumItemValue(Node item) {
    if (item == null || !Equal(nodeType(item), "enumitem"))
      return null;
    if (enum_values.TryGetValue(item, out long? value))
      return value;
    enum_values[item] = null;  // A name can refer to itself.
    String text = Getattr(item, "cs:cppenumvalue") ?? Getattr(item, "enumvalue");
    if (text != null) {
      value = constantValue(Char(text), Getattr(item, "sym:symtab"));
    } else {
      Node previous = firstChild(parentNode(item));  // An enum item has no attribute previousSibling.
      while (!ReferenceEquals(previous, item) && !ReferenceEquals(nextSibling(previous), item))
        previous = nextSibling(previous);
      value = ReferenceEquals(previous, item) ? 0 : enumItemValue(previous) + 1;
    }
    return enum_values[item] = value;
  }

  // Returns the text of the typemap csfield, for example "int". property is the text of its attribute property, or null.
  private string fieldType(Node n, Node field, out string property) {
    property = null;
    SwigType type = Copy(Getattr(field, "type"));
    SwigType_push(type, Getattr(field, "decl"));
    for (int i = 0; i < SwigType_array_ndim(type); i++) {
      // "InlineArray$1_dim0" needs a number.
      if (constantValue(Char(SwigType_array_getdim(type, i)), Getattr(field, "sym:symtab")) is long dimension)
        SwigType_array_setdim(type, i, NewStringf("%d", (int)dimension));
      else if (Len(SwigType_array_getdim(type, i)) != 0)
        Swig_error(Getfile(field), Getline(field), "The array size %s of the field %s is not known.\n", SwigType_array_getdim(type, i), Getattr(field, "name"));
    }
    Parm parm = NewParm(type, Getattr(field, "name"), field);
    String tm = Swig_typemap_lookup("csfield", parm, "", null);
    if (tm == null) {
      Swig_error(Getfile(field), Getline(field), "No csfield typemap defined for %s in the %s class %s.\n", SwigType_str(type, Getattr(field, "name")), class_kind, SwigType_namestr(Getattr(n, "name")));
      return "";
    }
    substituteClassname(type, tm);
    String attribute = Getattr(parm, "tmap:csfield:property");
    if (attribute != null) {
      substituteClassname(type, attribute);
      property = Char(attribute);
    }
    foreach (System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches(Char(tm), @"\bInlineArray(\d+)<|\bPointer<")) {
      string entry = m.Groups[1].Success ? m.Groups[1].Value : "*";
      if (!("\n" + Char(inline_arrays)).Contains($"\n{entry}\n"))
        Append(inline_arrays, entry + "\n");
    }
    return Char(tm);
  }

  // The field type of an argument of a class template, or the type of a field in it. A type parameter keeps its name.
  private string genericFieldType(Node n, Node field, SwigType type, HashSet<string> parameters) {
    int pointers = 0;
    SwigType element = Copy(type);
    for (; SwigType_ispointer(element); pointers++)
      SwigType_del_pointer(element);
    if (parameters.Contains(Char(element)))
      return Char(element) + new string('*', pointers);
    var old = generic_parameters;
    generic_parameters = parameters;
    Node node = NewHash();
    Setfile(node, Getfile(field));
    Setline(node, Getline(field));
    Setattr(node, "name", Getattr(field, "name"));
    Setattr(node, "sym:name", Getattr(field, "sym:name"));
    Setattr(node, "type", type);
    string text = fieldType(n, node, out _);
    generic_parameters = old;
    return text;
  }

  private HashSet<string> generic_parameters = new();

  private bool substituteFunctionPointer(SwigType type, String tm) {
    if (Strstr(tm, "$csfunctionpointer") < 0)
      return false;
    Replaceall(tm, "$csfunctionpointer", functionPointer(type) ?? "void*");
    return true;
  }

  // The value of $csfunctionpointer: "delegate* unmanaged<int, void>" for void (*)(int). A pointer to it gives the same text.
  // Returns "void*" if the function has variable arguments, or null if the type is not a function pointer.
  private string functionPointer(SwigType declared) {
    SwigType type = Copy(declared);
    while (!SwigType_isfunction(type)) {
      if (SwigType_ispointer(type) || SwigType_isarray(type) || SwigType_isqualifier(type) || SwigType_isreference(type)) {
        Delete(SwigType_pop(type));
      } else {
        type = SwigType_typedef_resolve(type);
        if (type == null)
          return null;
      }
    }
    SwigType function = SwigType_pop_function(type);
    StringBuilder arguments = new();
    for (Parm p = SwigType_function_parms(function, null); p != null; p = nextSibling(p)) {
      SwigType argument = Getattr(p, "type");
      if (SwigType_isvarargs(argument) || Equal(argument, "va_list"))
        return "void*";
      if (!Equal(argument, "void"))
        arguments.Append(functionPointerArgument(argument)).Append(", ");
    }
    return $"delegate* unmanaged<{arguments}{(Equal(type, "void") ? "void" : functionPointerArgument(type))}>";
  }

  // The C# type of an argument or a result of a function pointer: the typemap csfield, or else cstype. An array and a reference are a pointer.
  private string functionPointerArgument(SwigType declared) {
    static bool isAddress(SwigType t) => SwigType_isarray(t) || SwigType_isreference(t) || SwigType_isrvalue_reference(t);
    SwigType type = Copy(declared);
    SwigType resolved = SwigType_strip_qualifiers(SwigType_typedef_resolve_all(type));
    if (isAddress(resolved)) {
      if (!isAddress(type))
        type = resolved;  // A typedef of an array
      Delete(SwigType_pop(type));
      SwigType_add_pointer(type);
      resolved = SwigType_strip_qualifiers(SwigType_typedef_resolve_all(type));
    }
    if (SwigType_isfunction(resolved) || SwigType_isfunctionpointer(resolved))
      return functionPointer(type);
    Parm parm = NewParm(type, null, null);
    String tm = Swig_typemap_lookup("csfield", parm, "", null) ?? Swig_typemap_lookup("cstype", parm, "", null) ?? NewString("$csclassname");
    substituteClassname(type, tm);
    return Char(tm);
  }

  private readonly Dictionary<string, string> unnamed_types = new();  // The C# name of each unnamed type that a field uses

  private bool isGeneric(Node n) => n != null && Equal(nodeType(n), "template") && Equal(Getattr(n, "templatetype"), "class") && classKind(n) == "generic";

  // The C# name of an instance of a class template with kind="generic", for example "ImVector<int>", of an unnamed type, or of an enum behind a pointer, or null
  private String genericName(SwigType type) {
    SwigType instance = SwigType_base(type);
    if (unnamed_types.TryGetValue(Char(instance), out string unnamed))
      return NewString(unnamed);
    if (has_class_kinds && SwigType_isenum(instance))
      return getEnumName(instance);
    if (!SwigType_istemplate(instance))
      return null;
    Node template = Swig_symbol_clookup(SwigType_templateprefix(instance), null);
    if (!isGeneric(template))
      return null;
    List<string> names = new();
    List arguments = SwigType_parmlist(SwigType_templateargs(instance));
    int i = 0;
    for (Parm p = Getattr(template, "templateparms"); p != null; p = nextSibling(p), i++) {
      if (typeParameter(p) == null)
        continue;
      string name = genericFieldType(template, template, Getitem(arguments, i), generic_parameters);
      names.Add(name.EndsWith('*') ? $"Pointer<{name[..^1]}>" : name);  // C# does not accept a pointer as a type argument.
    }
    return NewStringf("%s<%s>", Getattr(template, "sym:name"), string.Join(", ", names));
  }

  // Returns the name of a template parameter that is a type, or null.
  private static string typeParameter(Parm p) {
    string text = Char(Getattr(p, "type"));
    return text.StartsWith("typename ") || text.StartsWith("class ") ? text[(text.IndexOf(' ') + 1)..] : text is "typename" or "class" ? Char(Getattr(p, "name")) : null;
  }

  // Writes one generic struct for each class template with kind="generic".
  private void emitGenericStructs(Node n) {
    if (!has_class_kinds || !proxy_flag)
      return;
    for (Node c = firstChild(n); c != null; c = nextSibling(c)) {
      emitGenericStructs(c);
      if (!isGeneric(c) || GetFlag(c, "feature:ignore") || Getattr(c, "sym:name") == null)
        continue;
      HashSet<string> parameters = new();
      for (Parm p = Getattr(c, "templateparms"); p != null; p = nextSibling(p)) {
        if (typeParameter(p) is string parameter)
          parameters.Add(parameter);
      }
      if (parameters.Count == 0)
        continue;
      class_kind = "value";
      StringBuilder fields = new();
      foreach (Node field in valueFields(c)) {
        SwigType type = Copy(Getattr(field, "type"));
        SwigType_push(type, Getattr(field, "decl"));
        fields.Append($"  public {genericFieldType(c, field, type, parameters)} {Char(Getattr(field, "sym:name"))};\n");
      }
      class_kind = null;
      string constraints = "";
      foreach (string parameter in parameters)
        constraints += $" where {parameter} : unmanaged";
      string name = Char(Getattr(c, "sym:name"));
      String code = Copy(typemapLookup(c, "cscode", Getattr(c, "name"), WARN_NONE)) ?? NewString("");
      writeStruct(name, $"public unsafe partial struct {name}<{string.Join(", ", parameters)}>{constraints} {{\n{fields}{Char(code)}}}\n");
    }
  }

  private void writeStruct(string name, string code) {
    File file = getOutputFile(SWIG_output_directory(), NewString(name));
    addOpenNamespace(null, file);
    Printv(file, code, NIL);
    addCloseNamespace(null, file);
    if (file != f_single_out)
      Delete(file);
  }

  // .NET has InlineArray2 to InlineArray16.
  private void emitInlineArrays() {
    if (inline_array_modifiers == null)
      return;
    SortedSet<int> lengths = new();
    foreach (string line in new HashSet<string>(Char(inline_arrays).Split('\n', System.StringSplitOptions.RemoveEmptyEntries))) {
      if (line == "*")
        writeStruct("Pointer", $"/// <summary>A pointer that can be a type argument. C# does not accept T* there.</summary>\n{inline_array_modifiers} unsafe struct Pointer<T> where T : unmanaged {{\n  public T* Value;\n}}\n");
      else if (int.Parse(line) is < 2 or > 16)
        lengths.Add(int.Parse(line));
    }
    foreach (int length in lengths)
      writeStruct($"InlineArray{length}", $"[global::System.Runtime.CompilerServices.InlineArray({length})]\n{inline_array_modifiers} struct InlineArray{length}<T> {{\n  private T _element;\n}}\n");
  }

  // The position of a bitfield in the storage fields of its struct: the bytes "_bits<First>" to "_bits<First + Bytes - 1>".
  // End is the number of storage bytes after this bitfield: Microsoft also reserves the bits of the unit that no bitfield uses.
  private readonly record struct BitField(int First, int Bytes, int Shift, int Width, bool Signed, int End);

  // Returns the size of an integer type in bits, or 0. An enum has the size of int here. VerifyLayout() finds a different one.
  private static (int size, bool signed) integerType(SwigType declared) {
    SwigType type = SwigType_typedef_resolve_all(declared);
    if (SwigType_isenum(type))
      return (32, false);
    return Char(SwigType_str(type, null)) switch {
      "bool" or "unsigned char" => (8, false), "char" or "signed char" => (8, true),
      "unsigned short" => (16, false), "short" => (16, true),
      "unsigned int" => (32, false), "int" => (32, true),
      "unsigned long long" => (64, false), "long long" => (64, true),
      _ => (0, false)
    };
  }

  // Returns the position of each bitfield in fields, or null after an error. The layout is that of the Itanium C++ ABI: a bitfield is at the next bit, also in
  // the unit of the field before it, unless it then crosses a unit of its type.
  // In the Microsoft layout, a run of bitfields with the same size shares units. A different size starts a new unit.
  private Dictionary<Node, BitField> layoutBitFields(string classname, List<Node> fields) {
    Dictionary<Node, BitField> result = new(ReferenceEqualityComparer.Instance);
    long position = 0;  // The offset in the struct in bits, modulo 64
    int bytes = 0;      // The number of storage bytes
    long unit_end = 0;  // Microsoft: the end of the current unit in bits
    int unit_size = 0;  // Microsoft: the size of the current unit in bits
    bool in_run = false;
    foreach (Node field in fields) {
      SwigType type = Copy(Getattr(field, "type"));
      (int size, bool signed) = integerType(type);
      if (Getattr(field, "bitfield") == null) {
        if (in_run && microsoft_bitfields)
          position = unit_end;
        in_run = false;
        SwigType_push(type, Getattr(field, "decl"));
        long count = 1;
        for (int i = 0; i < SwigType_array_ndim(type); i++)
          count *= constantValue(Char(SwigType_array_getdim(type, i)), Getattr(field, "sym:symtab")) ?? 0;
        if (size == 0)
          size = integerType(SwigType_array_type(type)).size;
        // A field of a different type has the largest alignment here. VerifyLayout() finds a different one.
        position = size == 0 || count == 0 || SwigType_ispointer(SwigType_typedef_resolve_all(type)) ? 0 : ((position + size - 1) / size * size + count * size) % 64;
        continue;
      }
      if (!int.TryParse(Char(Getattr(field, "bitfield")), out int width) || width < 1 || width > size) {
        Swig_error(Getfile(field), Getline(field), "The %s class %s cannot have the bitfield %s: its type or its width is not known.\n", class_kind, classname, Getattr(field, "sym:name"));
        return null;
      }
      long end = in_run && microsoft_bitfields ? unit_end : (position + 7) / 8 * 8;  // The first bit that is not in the storage
      if (!in_run)
        position = end;
      if (microsoft_bitfields) {
        if (!in_run || unit_size != size || position + width > unit_end)
          position = (end + size - 1) / size * size;
        unit_size = size;
        unit_end = (position + width + size - 1) / size * size;
      } else if (position / size != (position + width - 1) / size) {
        position = (position + size - 1) / size * size;
      }
      in_run = true;
      int first = bytes + (int)(position / 8 - end / 8);
      int shift = (int)(position % 8);
      int used = (shift + width + 7) / 8;
      bytes = microsoft_bitfields ? bytes + (int)(unit_end - end) / 8 : first + used;
      result[field] = new BitField(first, used, shift, width, signed, bytes);
      position += width;
    }
    return result;
  }

  private static string bitFieldCode(string type, string name, BitField bits) {
    int register = bits.Bytes > 4 ? 64 : 32;
    string unsigned = register == 64 ? "ulong" : "uint";
    ulong mask = ulong.MaxValue >> (64 - bits.Width);
    StringBuilder all = new(), stores = new();
    for (int i = 0; i < bits.Bytes; i++) {
      string storage = $"_bits{bits.First + i}";
      all.Append(i == 0 ? "" : " | ").Append($"({unsigned}){storage}").Append(i == 0 ? "" : $" << {8 * i}");
      ulong used = mask << bits.Shift >> (8 * i) & 0xff;
      stores.Append($" {storage} = (byte)({storage} & 0x{0xff ^ used:x} | (byte)(bits{(i == 0 ? "" : $" >> {8 * i}")}));");
    }
    string hex = $"0x{mask:x}{(register == 64 ? "UL" : "U")}";
    string value = bits.Signed ? $"({(register == 64 ? "long" : "int")})(({all}) << {register - bits.Shift - bits.Width}) >> {register - bits.Width}" : $"(({all}) >> {bits.Shift}) & {hex}";
    string getter = type == "bool" ? $"({value}) != 0" : $"({type})({value})";
    string number = type == "bool" ? "(value ? 1U : 0U)" : $"(({unsigned})value & {hex})";
    return $"  public {type} {name} {{\n    readonly get => {getter};\n    set {{ {unsigned} bits = {number} << {bits.Shift};{stores} }}\n  }}\n";
  }

  private void emitFields(Node n) {
    string classname = Char(SwigType_namestr(Getattr(n, "name")));
    string proxyname = Char(getProxyName(Getattr(n, "name")));
    bool is_handle = class_kind == "fieldhandle";
    StringBuilder refs = new();
    string fields = structFields(n, classname, proxyname, is_handle, refs);
    if (fields == null)
      return;
    if (is_handle) {
      Insert(proxy_class_code, 0, $"{refs}\n{(isUnion(n) ? $"  {EXPLICIT_LAYOUT}\n" : "")}  public struct Layout {{\n{fields}  }}\n\n");
      return;
    }
    Insert(proxy_class_code, 0, $"{fields}{refs}\n");

    String init_name = Swig_name_member(getNSpace(), getClassPrefix(), "Init");
    String wname = Swig_name_wrapper(init_name);
    Printv(imclass_cppcasts_code, "\n  [global::System.Runtime.InteropServices.DllImport(\"", dllimport, "\", EntryPoint=\"", wname, "\")]\n", NIL);
    Printf(imclass_cppcasts_code, "  public static extern unsafe void %s(void* jarg1);\n", init_name);
    Printv(upcasts_code, "SWIGEXPORT void SWIGSTDCALL ", wname, "(void *jarg1) {\n    new (jarg1) ", classname, "{};\n}\n\n", NIL);
  }

  // Returns the fields of the struct n and adds its check to VerifyLayout(), or returns null after an error. classname is a C++ type.
  // refs gets the properties of a field handle and of the base classes.
  private string structFields(Node n, string classname, string proxyname, bool is_handle, StringBuilder refs) {
    string layout = is_handle ? ".Layout" : "";
    string union_field = isUnion(n) ? UNION_FIELD : "";
    StringBuilder fields = new(), native = new(), managed = new();
    StringBuilder bit_values = new();
    HashSet<string> names = new();
    string path = "";
    for (Node c = n; c != null; path += "Base.") {
      List<Node> class_fields = valueFields(c);
      Dictionary<Node, BitField> bitfields = layoutBitFields(classname, class_fields);
      if (bitfields == null)
        return null;
      if (bitfields.Count > 0 && isUnion(c)) {
        Swig_error(Getfile(c), Getline(c), "The %s union %s cannot have a bitfield.\n", class_kind, classname);
        return null;
      }
      int storage = 0;
      int union_count = 0;
      StringBuilder union = null;
      for (int index = 0; index < class_fields.Count; index++) {
        Node field = class_fields[index];
        // The members of an anonymous union have a symbol table of their own. If the others are ignored, a member is a normal field.
        Node scope = Getattr(field, "sym:symtab");
        bool in_union = !ReferenceEquals(scope, Getattr(c, "symtab")) && class_fields.FindAll(other => ReferenceEquals(Getattr(other, "sym:symtab"), scope)).Count > 1;
        if (in_union && union == null) {
          union = new();
          union_count++;
        }
        string name = Char(Getattr(field, "sym:name"));
        bool is_bitfield = bitfields.TryGetValue(field, out BitField bits);
        for (; is_bitfield && c == n && storage < bits.End; storage++)
          fields.Append($"  private byte _bits{storage};\n");
        if (!names.Add(name))  // A field of a derived class hides it.
          continue;
        if (Getattr(field, "nested:unnamedtype") is Node unnamed) {
          string unnamed_name = name + Char(Getattr(unnamed, "feature:unnamedtype"));  // Two declarators can share the type. The first one gives the name.
          string unnamed_proxy = $"{Char(c == n ? NewString(proxyname) : getProxyName(Getattr(c, "name")))}{layout}.{unnamed_name}";
          if (unnamed_types.TryAdd(Char(Getattr(unnamed, "name")), unnamed_proxy) && c == n) {
            string unnamed_class = $"decltype({classname}::{Char(Getattr(field, "name"))})";
            if (Len(Getattr(field, "decl")) != 0)
              unnamed_class = $"std::remove_pointer_t<std::remove_all_extents_t<{unnamed_class}>>";
            string unnamed_fields = structFields(unnamed, unnamed_class, unnamed_proxy, false, new());
            if (unnamed_fields == null)
              return null;
            fields.Append($"{(isUnion(unnamed) ? $"  {EXPLICIT_LAYOUT}\n" : "")}  public unsafe struct {unnamed_name} {{\n  {unnamed_fields.TrimEnd('\n').Replace("\n", "\n  ")}\n  }}\n");
          }
        }
        string type = fieldType(n, field, out string property);
        string docs = have_docstring(field) ? Char(docstring(field, tab2)) : "";
        string member_path = in_union ? $"_union{union_count}.{name}" : name;
        string target = $"((Layout*)swigCPtr)->{path}{member_path}";
        if (is_bitfield) {
          if (c == n)
            fields.Append(is_handle ? "" : docs).Append(bitFieldCode(type, name, bits));
          if (is_handle)
            refs.Append(docs).Append($"  public {type} {name} {{ get => {target}; set => {target} = value; }}\n");
          else if (c != n)
            refs.Append($"  public {type} {name} {{ readonly get => Base.{name}; set => Base.{name} = value; }}\n");
          // offsetof() does not accept a bitfield. Compare the position of its first bit.
          string member = Char(Getattr(field, "name"));
          native.Append($", SWIG_FirstBit<{classname}>([]({classname} &value) {{ value.{member} = (decltype(value.{member}))1; }})");
          managed.Append($", FirstBit((byte*)&{name}_, sizeof({proxyname}{layout}))");
          bit_values.Append($"{proxyname}{layout} {name}_ = default; {name}_.{path}{name} = {(type == "bool" ? "true" : $"({type})1")}; ");
          continue;
        }
        native.Append($", offsetof({classname}, {Char(Getattr(field, "name"))})");
        managed.Append($", (byte*)&value.{path}{member_path} - start");
        if (in_union && c == n) {
          union.Append($"    {UNION_FIELD}public {type} {name};\n");
          fields.Append(is_handle ? "" : docs).Append($"  [global::System.Diagnostics.CodeAnalysis.UnscopedRef] public ref {type} {name} => ref {member_path};\n");
          if (index + 1 == class_fields.Count || !ReferenceEquals(Getattr(class_fields[index + 1], "sym:symtab"), scope)) {
            fields.Append($"  {union_field}internal Union{union_count} _union{union_count};\n");
            fields.Append($"  {EXPLICIT_LAYOUT}\n  internal struct Union{union_count} {{\n{union}  }}\n");
          }
        }
        if (in_union && (index + 1 == class_fields.Count || !ReferenceEquals(Getattr(class_fields[index + 1], "sym:symtab"), scope)))
          union = null;
        if (!in_union && c == n)
          fields.Append(is_handle ? "" : docs).Append($"  {union_field}public {type} {name};\n");
        if (is_handle)
          refs.Append(docs).Append($"  public {property?.Replace("$name", name).Replace("$field", target) ?? $"ref {type} {name} => ref {target};"}\n");
        else if (c != n)
          refs.Append($"  [System.Diagnostics.CodeAnalysis.UnscopedRef] public ref {type} {name} => ref Base.{name};\n");
      }
      List bases = Getattr(c, "bases");
      if (Len(bases) == 0)
        break;
      Node @base = proxyBase(c);
      if (Len(bases) > 1 || @base == null || classKind(@base) != class_kind) {
        if (c == n)
          Swig_error(Getfile(n), Getline(n), "The %s class %s must have only one base class, which must be a %s class.\n", class_kind, classname, class_kind);
        break;
      }
      if (c == n)
        fields.Insert(0, $"  public {Char(getProxyName(Getattr(@base, "name")))}{layout} Base;\n");
      c = @base;
    }
    // shortcut: a class name with a comma is not a valid argument of the macro offsetof, use a typedef when a template needs it
    Append(layout_native_code, $"    sizeof({classname}){native},\n");
    Append(layout_managed_code, $"    {{ {bit_values}{proxyname}{layout} value = default; byte* start = (byte*)&value; CheckLayout(ref native, \"{proxyname}\", sizeof({proxyname}{layout}){managed}); }}\n");
    return fields.ToString();
  }

  private void emitHandleClass(Node n) {
    StringBuilder conversions = new(), methods = new();
    HashSet<string> names = new();
    foreach (var (name, _) in class_methods)
      names.Add(name);
    // A copied member and csbaseconv use the pointer of the derived class.
    if (class_kind == "handle" && proxyBase(n) is Node first && cparse_cplusplus != 0) {
      string derived_type = Char(SwigType_namestr(Getattr(n, "name"))), base_type = Char(SwigType_namestr(Getattr(first, "name")));
      Append(layout_native_code, $"    (const char *)static_cast<{derived_type} *>(reinterpret_cast<{base_type} *>(0x1000)) - (const char *)0x1000,\n");
      Append(layout_managed_code, $"    if (*native++ != 0) throw new global::System.InvalidOperationException(\"{Char(getProxyName(Getattr(n, "name")))}: the base class {Char(getProxyName(Getattr(first, "name")))} is not at offset 0.\");\n");
    }
    for (Node c = proxyBase(n); c != null; c = proxyBase(c)) {
      if (!handle_methods.TryGetValue(c, out var base_methods)) {
        Swig_error(Getfile(n), Getline(n), "The base class %s of the handle class %s must be a handle class of this module.\n", SwigType_namestr(Getattr(c, "name")),
                   SwigType_namestr(Getattr(n, "name")));
        break;
      }
      String tm = Copy(typemapLookup(n, "csbaseconv", Getattr(n, "name"), WARN_NONE));
      Replaceall(tm, "$csbaseclassname", getProxyName(Getattr(c, "name")));
      conversions.Append(Char(tm));
      foreach (var (name, code) in base_methods) {
        if (!names.Contains(name))
          methods.Append(code);
      }
      foreach (var (name, _) in base_methods)
        names.Add(name);
    }
    Insert(proxy_class_code, 0, conversions.ToString());
    Append(proxy_class_code, methods.ToString());
  }

  private void addClassMethod(String name, String comment, String code) {
    if (class_methods == null || SmartPointer != 0)
      return;
    String text = NewStringf("%s%s", comment, code);
    Replaceall(text, "$csclazzname", Swig_name_member(getNSpace(), getClassPrefix(), ""));  // The copy still calls the function of this class.
    class_methods.Add((Char(name), Char(text)));
  }

  // The text of a property is in proxy_class_code after start.
  private void addClassProperty(int start) {
    if (class_kind == "handle")
      addClassMethod(variable_name, "", Char(proxy_class_code)[start..]);
  }

  // %pragma(csharp) checksize="<C++ type>=<C# type>"
  private void checkSize(string types) {
    string[] pair = types.Split('=', System.StringSplitOptions.TrimEntries);
    if (pair.Length != 2 || pair[0] == "" || pair[1] == "") {
      Swig_error(input_file, line_number, "The pragma checksize needs \"<C++ type>=<C# type>\".\n");
    } else if (proxy_flag) {
      Append(layout_native_code, $"    sizeof({pair[0]}),\n");
      Append(layout_managed_code, $"    CheckLayout(ref native, \"{pair[0]} ({pair[1]})\", sizeof({pair[1]}));\n");
    }
  }

  // The native table of all value classes, and the function of the module class that compares it with the C# structs
  private void emitLayout() {
    if (Len(layout_native_code) == 0)
      return;
    String name = NewStringf("%s_Layout", module_class_name);
    String wname = Swig_name_wrapper(name);
    Printf(f_header, "#include <cstddef>\n#include <new>\n");
    if (Char(layout_native_code).Contains("std::remove_pointer_t"))
      Append(f_header, "#include <type_traits>\n");
    bool has_bitfields = Char(layout_native_code).Contains("SWIG_FirstBit");
    if (has_bitfields)
      Append(f_header, """
template <class T, class F> static std::ptrdiff_t SWIG_FirstBit(F set) {
  alignas(T) unsigned char bytes[sizeof(T)] = {};
  set(*(T *)bytes);
  std::ptrdiff_t bit = 0;
  while (bit < (std::ptrdiff_t)sizeof(T) * 8 && !(bytes[bit / 8] >> (bit % 8) & 1))
    bit++;
  return bit;
}

""");
    Printv(upcasts_code, "SWIGEXPORT const void * SWIGSTDCALL ", wname, "() {\n  static const std::ptrdiff_t table[] = {\n", layout_native_code, "  };\n  return table;\n}\n\n", NIL);
    Printv(imclass_cppcasts_code, "\n  [global::System.Runtime.InteropServices.DllImport(\"", dllimport, "\", EntryPoint=\"", wname, "\")]\n", NIL);
    Printf(imclass_cppcasts_code, "  public static extern unsafe void* %s();\n", name);
    Printv(module_class_code, "  /// <summary>Compares the size and the field offsets of each struct with the native library.</summary>\n",
           "  public static unsafe void VerifyLayout() {\n    nint* native = (nint*)", imclass_name, ".", name, "();\n", layout_managed_code, "  }\n\n", NIL);
    if (has_bitfields)
      Append(module_class_code, """
  private static unsafe long FirstBit(byte* bytes, int size) {
    long bit = 0;
    while (bit < size * 8L && (bytes[bit / 8] >> (int)(bit % 8) & 1) == 0)
      bit++;
    return bit;
  }


""");
    Append(module_class_code, """
  private static unsafe void CheckLayout(ref nint* native, string type, params long[] managed) {
    for (int i = 0; i < managed.Length; i++, native++) {
      if (*native != managed[i])
        throw new global::System.InvalidOperationException(type + ": " + (i == 0 ? "the size" : "the offset of field " + (i - 1)) + " is " + managed[i] + ", but C++ has " + *native + ".");
    }
  }


""");
  }
}
