using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;

namespace Swig;

// Local extension: %feature("cs:defaultargs", "convert"). PORTING.md has the rules.
// A C++ default argument becomes a C# default argument, or a shorter overload gives its value.
public partial class CSHARP {
  // The parameters of the current function. Value is the C# text of the default, or null. An omitted parameter is only in the longer overloads.
  private readonly List<(string Type, string Name, string Value, bool Omitted)> default_params = new();

  private static bool hasConvertedDefaults(Node n) => Equal(Getattr(n, "feature:cs:defaultargs"), "convert");

  private void printConvertedArgument(Node n, Parm p, String param_type, String arg, String code) {
    bool only_optional = true;  // C# has no required parameter after an optional parameter.
    for (Parm q = nextSibling(p); q != null; q = nextSibling(q)) {
      if (convertDefault(n, q, out bool q_omitted) == null || q_omitted)
        only_optional = false;
    }
    string value = convertDefault(n, p, out bool omitted);
    if (!ReferenceEquals(code, interface_class_code))  // The interface repeats the parameters of the class.
      default_params.Add((Char(param_type), Char(arg), value, omitted));
    Printf(code, only_optional && value != null && !omitted ? "%s %s = %s" : "%s %s", param_type, arg, value);
  }

  // Adds one overload for each omitted parameter. Each overload has one less of them, and it calls the function with all parameters.
  private void appendShorterOverloads(Node n, String function_code, String name) {
    var parms = default_params.ToArray();
    int omitted = 0;
    foreach (var parm in parms)
      omitted += parm.Omitted ? 1 : 0;
    if (omitted == 0)
      return;
    string text = Char(function_code);
    string start = text[..text.IndexOf(" " + Char(name) + "(", System.StringComparison.Ordinal)];
    start = start[(start.LastIndexOf('\n') + 1)..];  // without the comment and the attributes
    for (int kept = omitted - 1; kept >= 0; kept--) {
      StringBuilder declaration = new(), call = new();
      int last_required = -1, seen = 0;
      for (int i = 0; i < parms.Length; i++) {
        if (parms[i].Omitted ? seen++ < kept : parms[i].Value == null)
          last_required = i;
      }
      seen = 0;
      for (int i = 0; i < parms.Length; i++) {
        var (type, arg, value, is_omitted) = parms[i];
        bool declared = !is_omitted || seen++ < kept;
        if (declared)
          declaration.Append(declaration.Length == 0 ? "" : ", ").Append(type).Append(' ').Append(arg).Append(i > last_required ? " = " + value : "");
        string modifier = type.StartsWith("ref ") ? "ref " : type.StartsWith("out ") ? "out " : type.StartsWith("in ") ? "in " : "";
        call.Append(i == 0 ? "" : ", ").Append(declared ? modifier + arg : value);
      }
      bool is_constructor = Equal(name, proxy_class_name);
      string target = is_constructor ? $" : this({call}) {{}}" : $" => {(start.Contains(" ref ") ? "ref " : "")}{Char(name)}({call});";
      Append(function_code, $"{start} {Char(name)}({declaration}){target}\n{(is_constructor ? "" : "\n")}");
    }
  }

  // Returns the C# text of the default argument of p, or null. omitted: the text is not a C# constant, or a caller needs "unsafe" for its type.
  private string convertDefault(Node n, Parm p, out bool omitted) {
    omitted = false;
    if (Getattr(p, "value") == null || Getattr(p, "tmap:cstype") == null)
      return null;
    string value = Char(Getattr(p, "value")).Trim();
    String cstype = Copy(Getattr(p, "tmap:cstype"));
    substituteClassname(Getattr(p, "type"), cstype);
    string type = Char(cstype);
    bool is_empty = Regex.IsMatch(value, @"^\{\s*\}$");
    bool is_null = is_empty || value is "NULL" or "nullptr" or "0";
    bool is_pointer = type.EndsWith('*');
    if (type.StartsWith("ref ")) {
      omitted = true;
      return is_null ? $"ref global::System.Runtime.CompilerServices.Unsafe.NullRef<{type[4..]}>()" : unknownDefault(p, value);
    }
    if (type.StartsWith("in "))
      type = type[3..];
    if (is_pointer && is_null) {
      omitted = true;
      return $"({type})null";
    }
    if (value.StartsWith('"')) {
      omitted = true;  // The compiler puts the literal into static data, so its address stays valid.
      return !is_pointer ? value + "u8" : $"({type})global::System.Runtime.CompilerServices.Unsafe.AsPointer(ref global::System.Runtime.InteropServices.MemoryMarshal.GetReference({value}u8))";
    }
    SwigType resolved = SwigType_strip_qualifiers(SwigType_typedef_resolve_all(Getattr(p, "type")));
    if (SwigType_isenum(resolved))
      return is_null ? "0" : constantText(n, value) is string number ? $"({type})({number})" : unknownDefault(p, value);
    if (value is "NULL" or "nullptr")
      return "default";
    if (is_empty) {
      if (Getattr(p, "tmap:csin:empty") is String empty)
        return Char(empty);
      SwigType target = SwigType_isreference(resolved) ? SwigType_strip_qualifiers(SwigType_del_reference(Copy(resolved))) : resolved;
      if (!Equal(getProxyName(target), type))
        return "default";
      if (classKind(classLookup(target)) is "handle" or "fieldhandle")
        return unknownDefault(p, value);  // The object needs an owner.
      omitted = true;  // The constructor can set other values than 0.
      return $"new {type}()";
    }
    Match construction = Regex.Match(value, @"^([A-Za-z_][\w:]*) *\((.*)\)$");
    if (construction.Success && SwigType_typedef_resolve_all(NewString(construction.Groups[1].Value)) is SwigType constructed &&
        Equal(constructed, SwigType_isreference(resolved) ? SwigType_strip_qualifiers(SwigType_del_reference(Copy(resolved))) : resolved)) {
      string arguments = constantText(n, construction.Groups[2].Value);
      if (arguments == null)
        return unknownDefault(p, value);
      String proxy = getProxyName(constructed);
      if (proxy != null && Equal(proxy, type) && classKind(classLookup(constructed)) is "handle" or "fieldhandle")
        return unknownDefault(p, value);  // The object needs an owner.
      // The constructor of a class of this module can set other values than 0.
      if ((proxy == null || !Equal(proxy, type)) && Regex.IsMatch(arguments, @"^[ 0.f,]*$"))
        return "default";
      omitted = true;
      return $"new {type}({arguments})";
    }
    return constantText(n, value) ?? unknownDefault(p, value);
  }

  private string unknownDefault(Parm p, string value) {
    Swig_warning(WARN_CSHARP_TYPEMAP_CSWTYPE_UNDEF, input_file, line_number, "No C# default for '%s' of the parameter %s.\n", value, Getattr(p, "name"));
    return null;
  }

  // Changes the names in a C++ constant expression to C# names. Returns null if a name has no C# name.
  private string constantText(Node n, string value) {
    bool known = true;
    string text = Regex.Replace(value, @"(?<![\w.])[A-Za-z_][\w:]*", m => {
      switch (m.Value) {
        case "true" or "false" or "sizeof" or "int" or "float" or "double":
          return m.Value;
        case "FLT_MAX" or "DBL_MAX":
          return m.Value == "FLT_MAX" ? "float.MaxValue" : "double.MaxValue";
        case "FLT_MIN":
          return "1.17549435E-38f";
      }
      Node item = Swig_symbol_clookup(NewString(m.Value), Getattr(n, "sym:symtab"));
      if (item != null && Equal(nodeType(item), "enumitem")) {
        Node parent = parentNode(item);
        String enum_name = getEnumName(NewStringf("enum %s", Getattr(parent, "name")));
        if (enum_name != null && Getattr(item, "sym:name") != null)
          return $"{Char(enum_name)}.{Char(Getattr(item, "sym:name"))}";
      }
      SwigType resolved = SwigType_typedef_resolve_all(NewString(m.Value));
      if (item != null && !Equal(resolved, m.Value) && Swig_typemap_lookup("cstype", NewParm(resolved, null, item), "", null) is String tm && !Char(tm).Contains('$'))
        return Char(tm);
      known = false;
      return m.Value;
    });
    return known ? Regex.Replace(text, @"(?<=\d)\.(?=f\b|$)", ".0") : null;
  }
}
