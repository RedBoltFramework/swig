# Porting rules

This project is a port of the SWIG C# backend from C/C++ to C#.
The generated output must be byte-identical to the output of the reference C++ `swig`.
These rules are Contract 1. All increments obey them.

## Contract

- Only an engineer commit on `main` changes a contract signature.
- A contract signature is a public type, field or function that a different file can use.
- If a signature is wrong, stop and report it. Do not add a second version.
- An unported function has the body `throw new NotImplementedException("<C name>")`.
- The build has 0 errors and 0 warnings.

## Layout

- There is one project for the port (`src/Swig`) and one namespace (`Swig`). `tools/reffix` holds the test projects.
- The directories are `DOH`, `Swig`, `Preprocessor`, `CParse`, `Modules` and `Doxygen`.

| C/C++ source | C# file | Class for the free functions |
|---|---|---|
| `Source/X/name.c` | `src/Swig/X/name.cs` | `public static partial class name_c` |
| `Source/X/name.cxx` | `src/Swig/X/name.cs` | `public static partial class name_cxx` |
| `Source/CParse/parser.y` | `src/Swig/CParse/parser.cs` | `public static partial class parser_y` |
| `Source/CParse/parser.y`, the rules | `src/Swig/CParse/parser.y`, which generates `Parser.g.cs` | `parser_y` |
| Header `name.h` | `src/Swig/X/name_h.cs` | `public static class name_h` |
| `Source/Include/name.h` | `src/Swig/Swig/name_h.cs` | `public static class name_h` |

- A header class holds the macros and the constants, for example `swig_h`, `doh_h`, `swigwarn_h`, `cparse_h`.
- A function belongs to the class of its `.c` file, not to the class of the header.
- A header type that has a `.c` file is in the C# file of that `.c` file, for example `Wrapper` in `wrapfunc.cs`.
- `parser_h` has no global import, because its tokens have short names. Only `parser.cs`, `cscanner.cs`, `ParserDriver.cs` and `Parser.g.cs` import it.
- `libc_h` in `DOH/libc.cs` holds the C library functions.

Each file imports its own class for the full project. The first line of the file is, for example:

```csharp
global using static Swig.name_c;

namespace Swig;
```

Thus parallel increments do not edit `GlobalUsings.cs`. That file holds only the aliases and `System`.

## Names

- Functions keep the C name and the C parameter order.
- A C++ class keeps its name: `Dispatcher`, `Language`, `CSHARP`, `TypePass`, `Allocate`, `Contracts`, `DoxygenParser`, `DoxygenTranslator`, `CSharpDocConverter`.
- A file static is a `private static` member with the same name.
- A function static is a `private static` field with the name `<function>_<variable>`.
- An extern global is a `public static` field in the class of the file that defines it.
- Use `@` for a name that is a C# keyword, for example `@out`.
- A class member hides an imported function with the same name. In that case, write the class name: `base_c.Clear(x)`.

`doh.h` gives most functions a short macro name. The port has only the short name: `DohGetattr` is `Getattr`.
A function without a short macro keeps the prefix: `DohCheck`, `DohIntern`, `DohIncref`, `DohIsString`, `DohIsFile`, `DohIsMapping`, `DohIsSequence`, `DohEncoding`, `DohMemoryDebug`.
There is no `Malloc`, `Realloc`, `Calloc` or `Free`. Use `new`, and remove the `Free` call.

## Type aliases

- `String`, `Hash`, `List`, `File`, `Node`, `SwigType`, `Parm`, `ParmList`, `Symtab`, `Typetab` and `DOH` are global aliases of `Doh`.
- `Iterator` is a global alias of `DohIterator`.
- An alias wins over a type from a `using` namespace. `String` is thus always `Doh`.
- Write `string` for the .NET string. Write `string.Join`, not `String.Join`.
- Write `System.IO.File` for the .NET class.
- `List<T>` is the .NET list. It has no clash with `List`. The file needs `using System.Collections.Generic;`.
- Do not declare a type with the name of an alias in namespace `Swig`. Such a type wins over the alias.

## Types

| C | C# |
|---|---|
| `DOH *` and its typedefs | `Doh` or the alias |
| `const_String_or_char_ptr` | `Doh`. A `string` converts to a new `DohString`. |
| `char *`, `const char *`, `std::string` | `string` |
| `char *` that C changes in place | `char[]` or `StringBuilder` |
| `void *` | `object` |
| `long`, `long long` | `long` |
| `unsigned long`, `size_t` in number calculations | `ulong` |
| `int` or `bool` function that returns only 0 or 1 | `bool` |
| A function that also takes the old value back, for example `Swig_print_quiet` | `int` |
| `SWIG_OK`, `SWIG_ERROR` and `SWIG_NOWRAP` as a result | `int` |
| An `int` parameter, field or global, also if it holds only 0 or 1 | `int` |
| `short` | `int` |
| `unsigned int` | `uint` |
| A different `int` | `int` |
| `FILE *` | `File`. `stdout` and `stderr` are `File` objects. |
| Function pointer | `Func<...>`, `Action<...>` or `Comparison<Doh>` |

- A pointer parameter that is only a result is `out`. Set it to 0 or null at the start of the function.
- Write `out _` where the C code gives NULL for an `out` parameter.
- `virtual_destructor` in `unrollVirtualMethods` is `ref`, because the function does not always write it.
- `argv` has a null element at `argv[argc]`, as in C.
- `Swig_save` and `Swig_require` take `string` arguments. Keep `NIL` at the end.
- A C# default value cannot be a `Doh` text. Thus `addSymbol`, `addInterfaceSymbol` and `symbolLookup` have an overload without `scope`.
- An enum value needs the enum name: `Status.Disabled`, `AccessMode.PUBLIC`, `ErrorMessageFormat.EMF_STANDARD`.
- `SaveValue` is a `ref struct`: `using var x = new SaveValue<int>(ref field);`.
- `SWIG_WARN_NODE_BEGIN(n)` returns the filter. Give the filter to `SWIG_WARN_NODE_END`.
- `Define`, `Decl` and `YYSTYPE` are structs, thus an assignment copies them as in C.
- Arithmetic is `unchecked`. This is the project default.
- `Doh` has no conversion to `bool`. Write `x != null`.

## DOH objects

- `Doh` is the abstract base. The subclasses are `DohString`, `DohHash`, `DohList`, `DohFile` and `DohVoid`.
- The virtual functions `doh_*` are the C table `DohObjInfo`. Only `src/Swig/DOH` calls them.
- An operation on the wrong type does not throw. It returns the value that `base.c` returns: null, 0 or -1.
- `==` and `!=` on `Doh` are reference equality. Use `Equal`, `Cmp` or `Strcmp` for the text.
- `Doh == string` does not compile. This is intentional.
- `Delete(x)` does nothing, but for a `DohFile` it flushes and closes the file.
- C closes a file only when the last reference goes away. Check each `Delete` of a file that a Hash or a List still holds.
- `Exit` flushes the open files.
- `%p` prints `0x` and the serial number of the object in hexadecimal. It prints `(nil)` for null.

`DohHash`:

- It copies `hash.c` exactly: initial size 7, resize rule, insert position in the chain and iteration order.
- The hash value is the one of `String_hash`: djb2 over the first 50 bytes.
- The hash holds the reference to the key. It does not copy the key.
- Do not replace a Hash with `Dictionary` where C iterates it.

## Text

- The text is Latin-1. One `char` is one byte. All file input and output is Latin-1.
- All text operations are ordinal and ASCII. Do not use a culture API.
- Do not use `char.IsLetter`, `char.IsWhiteSpace`, `string.ToUpper` or `string.Trim()`. Use the `libc_h` functions.
- Give `StringComparison.Ordinal` to `IndexOf(string)`, `StartsWith(string)` and `EndsWith(string)`. A `char` argument is always ordinal.
- `Char(x)` returns a snapshot of the text. Do not use a snapshot after a change of its `DohString`. Call `Char(x)` again.
- C code that writes through `Char(x)` needs a new DOH operation or a `char[]`. A snapshot is read-only.
- `Main` and each .NET call for a path use UTF-16. `from_os` changes such text to the Latin-1 form, and `to_os` changes it back.
- `NewFile`, `getenv` and `remove` do this conversion. Do it by hand for the program arguments and for `System.IO`.
- A C# string has no terminating NUL. Use `At(s, i)` where C can read the NUL. `At` returns `'\0'` at the end and after it.
- `Char(x) + n` becomes `Char(x).Substring(n)`.
- For a loop over a `DohString`, take one snapshot before the loop, or use `At(x, i)`.

A C function that returns a pointer into its argument returns an index. The value is -1 where C returns NULL.
This applies to `Strstr`, `Strchr`, `strstr`, `strchr` and `strrchr`:

```csharp
if (Strstr(code, "$source") >= 0)   // C: if (Strstr(code, "$source"))
```

Do not compare the result with 0 or null as C does. Index 0 is a match.

## Strings as arguments

- The hot functions have `string` overloads: `Getattr`, `Setattr`, `GetFlag`, `GetFlagAttr`, `Equal`, `Cmp`, `Insert`, `Append`, `Push`, `Replace`, `Replaceall`, `Replaceid`.
- The other functions accept a `string` through the implicit conversion.
- A literal `null` selects the `string` overload. A null `string` has the same effect as a null `Doh`.
- `DohCheck(x)` is false only for null. C also uses it to find a plain `char *`. Port such a test by hand, for example `symbol_lookup` in `symbol.c`. The DOH branch is then always correct.

## Printf

- `Printf`, `NewStringf` and `snprintf` accept `Doh`, `string`, `char`, `bool`, integers and `double`.
- A `bool` prints as 0 or 1 with `%d`.
- A `char` has a sign in a number format, as in C. Use `(byte)c` for the C cast `(unsigned char)c`.
- `%s` with null prints an empty text. `%s` stops at a NUL, as C does.
- `format_arg` in `libc.cs` does all C number formats. Do not use a .NET format string.
- `Printv` stops at the first null argument. Keep `NIL` at the end.
- `Printf(f, "%s", null)` with a literal `null` gives a null array. It counts as one null argument.

## Parser

- `src/Swig/CParse/parser.y` holds the upstream declarations and rules with C# actions. Do not change a rule or a declaration.
  One local rule: `ignored_initializer`. A `;` in the body of a lambda does not end the initializer of a member. `tests/local/lambdainit.i` tests it.
- `%union` keeps its C text, but nothing uses it. `YYSTYPE` in `parser_h.cs` is the C# type.
- `Parser.g.cs` holds the tokens, the tables and the actions. Do not edit it. Commit it together with `parser.y`.
- `ParserDriver.cs` is the port of `yyparse`. `parser.cs` holds the prologue and the epilogue of the upstream file.

Generate `Parser.g.cs` again after each change of `parser.y`. The version of bison must be 3.8.2:

```sh
bison -Wall -Wno-midrule-values -Werror --no-lines -o /tmp/parser.tab.c src/Swig/CParse/parser.y
dotnet run --project tools/BisonToCs -- /tmp/parser.tab.c src/Swig/CParse/Parser.g.cs
```

After a merge conflict in `Parser.g.cs`, merge `parser.y` and generate `Parser.g.cs` again.

To write an action, find the stub `throw new NotImplementedException("parser.y:<line>")`.
The line is the start of the C action in the upstream file. Replace the text between the braces with the C# code.
The stub of a typed mid-rule action also has `$$ = default;`. Replace that too, but set `$$` in the new action.
When there are no stubs, remove `-Wno-midrule-values` from the command.

| In the action | Meaning | In `Parser.g.cs` |
|---|---|---|
| `$$` | The result | `yyval.<tag>` |
| `$1`, `$2` | A value by position | `yyvs[yyvsp + (N)].<tag>` |
| `$parms`, `$in` for `interface[in]` | A value by name | `yyvs[yyvsp + (N)].<tag>` |
| `$$.last`, `$declarator.id` | A field of a struct value | `yyval.<tag>.last` |
| `ref $$`, `ref $declarator` | The C text `&$$`, `&$declarator` | `ref yyval.<tag>` |

- Keep the names that the C action uses. The tag comes from `%token` and `%type`.
- Keep `<tag>` before the `{` and `[name]` after the `}` of a mid-rule action.
- Each action is one method. Thus `return;` ends the action, and a local variable is visible only in that action.
- For `yyclearin;` write `yyclearin();`. `yychar`, `yylval` and `yynerrs` are static fields. Compare `yychar` with a token name.
- There is no `YYERROR`, `YYABORT`, `YYACCEPT` or `yyerrok`, because no upstream action uses them.
- Do not write `$"..."`, `@"..."`, `"""` or `@name` in an action. Bison reads `$` and `@` outside of a string as a reference. Use `NewStringf`.
- `$` in an ordinary string is safe, for example `"$file"`.
- Do not start a parse in an action. The parser is not reentrant, as in C.
- `yyval` starts as a copy of `$1`, as in C. In an empty rule it is an old stack slot. Set all of `$$` before you read a field of it.
- In C, the members of the union share storage. If a path does not set `$$`, C gives it the bytes of `$1`. Set `$$` by hand there.
- A rule without an action copies `$1`. If the tags are different, bison reports a type clash. No upstream rule has this problem.

`dotnet run --project tools/reffix/parser_fixture -- tools/reffix/parser_fixture` compares the reductions with a trace of the C tables.
It does not run the actions.

## Not ported

- `Swig_print_xml` has no declaration, because `xml.cxx` is not ported. Remove its call from `main.cxx`.
- The global `start_line` of `swigmod.h` has no declaration, because no C file defines it.
- A C++ destructor has no port. `delete lang` in `main.cxx` has no other effect than to free memory.

## Entry point

- `Main` runs the program on a thread with a stack of 256 MB.
- The exit of the process flushes `stdout` and the open files, with or without `Exit`.
- The reference `swig` has no asserts (`NDEBUG`). Do not port an `assert` that can fail in normal use.
- `Swig -selfcheck` tests the reference equality of `Doh`.

## Parallel generation

- `-jobs N` uses N processes, and `-jobs auto` uses one for each processor, up to 8. The default is one process. The reference `swig` does not have this option, thus `-help` does not show it.
- The files, `stdout`, `stderr` and the exit code are equal to those of the serial run. The code is in `src/Swig/Modules/shard.cs`.
- Each process runs the full front end. It emits only its own units. A unit is a class, function, enum or constant outside a class.
- All processes emit the other nodes. The parent merges the text of the units in the serial order and writes the files.
- One process emits all units that read the results of each other: an overload family, a smart pointer class and its target, and a director class and its bases.
- For a class of a different process, `SkipClass` sets the attributes that a derived class reads. It also runs the typemap directives in the class.
- A class that contains a different directive, for example `%fragment`, is a unit of all processes.
- New code in the generation must not read a value that a different unit writes. If it does, add a `Link` in `Shard.Plan`.
- Use `Shard.Here` and `Shard.Once` for a text that the serial run emits only at the first use.
- Add each new shared text buffer to `Shard.Begin`.
- If the result cannot be safe, the parent runs the serial generation as a new process. The causes are:
  - Two processes use the same target language symbol, or one unit reports a name clash.
  - The text of the common nodes is different in two processes.
  - A process calls `Exit` in the generation, or it stops with an exception.
  - A fragment has no section or an unknown section, or it is not found.
  - The options or the preprocessed text are different in two processes, because a file changed.
  - The generation opens an empty file or a pipe for input.
  - The parent cannot open an output file.
- `-outfile`, `-v`, `-E`, `-M`, `-MM`, `-co`, `-external-runtime` and `-debug-*` always use the serial generation.
- An input file that is a pipe also gives a serial run, because only one process can read it.
- The children and the serial rerun get the options after the expansion of `SWIG_FEATURES` and of the options files.
- The variable `SWIG_JOBS_LOG` is the name of a log file. Each run with `-jobs` appends its mode and the cause of a serial run.
- `tools/jobs-check.sh` compares `-jobs` with the serial run. For the test suite, add `-jobs 4` to the `--port` command of `diff final`.

## Local extensions

These extensions are not in the reference `swig`. Each one is opt-in, except the owned result mark and the cast of an argument.
Without them and with `-DSWIG_CSHARP_NO_OWNED_RESULT`, the output is equal to the reference output, but for this cast:
the call of a function casts an argument to its declared type. The reference casts `const uint64_t *` to `unsigned long long const *`,
which is not correct where `uint64_t` is `unsigned long`. The code is in `Swig_cfunction_call` in `cwrap.cs`.
`tools/local-check.sh` compares the output of `tests/local/<name>.i` with `tests/local/expected/<name>/`, with `-jobs 1` and `-jobs 3`.

| Extension | Effect | Code |
|---|---|---|
| `SWIG_CSHARP_NO_EXCEPTION_HELPER` | Also makes the fragment `SWIG_CSharpException` empty | `Lib/csharp/exception.swg` |
| `#pragma SWIG macroredefine=1` | A new `#define` replaces the macro without an error. The value 0 is the default | `cpp.cs` |
| `%(pascalcase)s` | `TEX_FORMAT_RGBA8` becomes `TexFormatRgba8`. A word with a lowercase letter changes only its first letter | `misc.cs` |
| `%typemap(csclassmodifiers, kind="value")`, `kind="generic"`, `kind="handle"` or `kind="fieldhandle"` | A struct proxy, see below | `csharp_local.cs` |
| `%feature("cs:defaultargs", "convert")` | A C++ default argument becomes a C# default argument or a shorter overload, see below | `csharp_defaults.cs` |
| `%feature("enumtypedef", "_")` | `typedef int X;` has the type `enum X_`, if that enum exists. The value is the suffix | `typepass.cs` |
| `%feature("unnamedtype", "Type")` | Keeps a field with an unnamed struct or union type in a value or field handle struct. The value is the suffix of the C# type name, see below | `unnamed_type_fields` in `parser.cs`, `structFields` in `csharp_local.cs` |
| `$csfunctionpointer` in a C# typemap | The type `delegate* unmanaged<A, B, R>` of a function pointer, see below | `functionPointer` in `csharp_local.cs` |
| `%pragma(csharp) inlinearrays="public"` | Writes the types `InlineArray<N>` and `Pointer<T>` that the output uses. The value is the access modifier | `emitInlineArrays` in `csharp_local.cs` |
| `%pragma(csharp) bitfields="microsoft"` | Value and field handle structs have the bitfield layout of MSVC and MinGW | `layoutBitFields` in `csharp_local.cs` |
| `%pragma(csharp) checksize="<C++ type>=<C# type>"` | A `static_assert` also compares the sizes of these two types. Use it for a C# type without a proxy class. The C++ type must be complete | `checkSize` in `csharp_local.cs` |
| `%pragma(csharp) externlayout="<C# type>=<C++ type>[<count>]"` | Gives the layout of a C# type that the module does not write, for example `"Vector3=float[3]"`. The count is optional | `externLayout` in `csharp_local.cs` |
| `%feature("cs:constresolve", "1")` | Changes the names in the value of an enum item to C# names. The value `"value"` writes numbers, see below | `resolveEnumValue` in `csharp.cs` |
| `%foreach_class(MACRO, RULE)` | Calls a macro for each class that a rule selects, see below | `foreachclass.cs` |
| `-ownedresult <type>`, `$csownedresult` | The mark of an owned result, on by default, see below | `printOutAttributes` in `csharp.cs` |
| `-msstyle` | The C# output has Allman braces and 4-space indentation. With `-doxygen`, the comments are Microsoft XML | `csharpformat.cs`, `csharpdoc.cs` |

With `-doxygen`, the parser drops a doc comment at a position that the grammar does not accept. The reference `swig` gives a syntax error there.

Rules of `%foreach_class(MACRO, RULE)`:

- SWIG replaces the directive with one call `MACRO(<full C++ name>, <last part of the name>)` for each class. The macro needs its definition at the end of the input.
- It works on the preprocessed text, before the parser. Thus the macro can contain each directive, also `%extend` and `%feature`, and a class after the directive counts.
- The rule `incomplete` selects each `struct X`, `class X` or `union X` without a definition. A type with its own `%typemap` does not count: it is a type of a different library.
- A rule `"<regex>"` selects each class whose full name, or the written name of one of its base classes, matches. It also selects all derived classes.
  The text of a template base has no spaces: `"^RefTarget<"`.
- A class template is not selected. Its name in a friend declaration or in a template parameter does not count.
- A rule that selects nothing is not an error.

Rules of the owned result mark:

- A class result by value gets the attribute. A pointer or reference result with `%newobject` also gets it. A `std::unique_ptr` or `std::auto_ptr` result by value also gets it.
- A `kind="value"` or `kind="generic"` result is a copy without an owner. It does not get the attribute.
- By default, the attribute is the nested class `OwnedResultAttribute` of the module class.
- `-ownedresult <type>` gives a different attribute type, for example `global::RedBolt.Core.OwnedResult`.
- In your own `cstype` typemap, write `outattributes="$csownedresult"`. `$csnewresult` marks only with `%newobject`.
- `-DSWIG_CSHARP_NO_OWNED_RESULT` removes the mark from the default typemaps.

Rules of `cs:constresolve`:

- It has an effect only on an enum item with `%csconst(1)`. `%csconstvalue` has priority.
- An item of the same enum gets its C# name. An item of a different enum becomes `(int)<Enum>.<name>`.
- An item of an anonymous or simple enum becomes `<class>.<name>`, where the class contains the constant.
- A name that is not an enum item, and an ignored item, do not change.
- The suffix `u` goes away from a shift count. If the C# base type is `int` or smaller, it goes away from each number.
- The parser writes `N::X` for an `X` that is also in the scope `N`. In a scoped enum with its own `X`, the text does not change.
  The C# compiler then gives an error. Use `%csconstvalue` for that item.

Rules of `cs:constresolve` with the value `"value"`:

- With `%csconst(1)`, an enum item and a constant get the number of the C expression. The value `"1"` does not change.
- The expression can have integer and character literals, the C operators, casts to scalar types, `sizeof` of a scalar or a pointer, enum items and constants.
- The value is not known if it depends on the size of `long` or of a pointer, for example `~0UL` or `sizeof(void *)`.
  If its text contains the word `long`, it is an error, because C# accepts `sizeof(long)`. `%csconstvalue` gives the value.
- A number with the bits of the C# type but a different sign becomes `unchecked((int)(...))`. A number with more bits is not known.
- A macro constant with the C type `unsigned int` and a value larger than `int.MaxValue` is `uint`, also if SWIG gives it the type `int`.
- A constant with the C# type `CLong` or `CULong` is `static readonly`.
- A string constant is `static ReadOnlySpan<byte> X => "text"u8`. The typemap `cstype` has no effect on it.
- If the value is not known, for example of a `float`, the text is that of the value `"1"`.

Rules of `cs:defaultargs` with the value `convert`:

- Also set `%feature("compactdefaultargs")`. The native function gets all arguments.
- A C# default is a number, `true`, `false`, an enum item, `FLT_MAX`, a `sizeof`, or `default` for a null handle.
- `T()` and `T(0, 0)` are `default` if `T` is not a proxy class. For a value class, the argument is omitted. A handle class has no default.
- `{}` has the rules of `T()`. The attribute `empty` of the typemap `csin` gives a different C# default: `%typemap(csin, empty="default") const T& "..."`.
- An argument is omitted if its value is not a C# constant, or if its C# type is a pointer or `ref`. A string literal is an example.
- For each omitted argument there is one more overload, without it. The last omitted argument goes first.
- A caller does not need `unsafe` for the shortest overload if all its other types are safe.
- A default that has no C# form gives warning 832, and the parameter is then required.

Rules of `$csfunctionpointer`:

- Write it in `%typemap(cstype) SWIGTYPE (*)(ANY) "$csfunctionpointer"`, and also in the other C# typemaps of the type.
- The type of each argument and of the result is the typemap `csfield`, or else `cstype`. An array and a reference are a pointer.
- A function pointer in the arguments is a nested `delegate* unmanaged<...>`. A function with `...` or `va_list` gives `void*`.
- The typemap `csfield SWIGTYPE` also matches a scalar. Thus each scalar in a function pointer needs its own `csfield`, as in a struct.
- The variable is not available in the `imtype` of a director method.
- The type can be a typedef of the pointer or of the function.
- A pointer to a function pointer gives the text of the function pointer. Write `$csfunctionpointer*` for `SWIGTYPE (**)(ANY)`.

Rules of `enumtypedef`:

- The C# enum needs the name of the typedef. Rename the enum, and ignore the typedef: `%rename("$ignore", %$istypedef) "";`.

The attribute `kind` of the typemap `csclassmodifiers` selects the form of the proxy of a class. The code is in `src/Swig/Modules/csharp_local.cs`.
Without the attribute, nothing changes. `%typemap(csclassmodifiers) T "..."` without `kind` removes the kind for `T`.
A proxy with a kind has no C# base class. It uses `csbody`, not `csbody_derived`. Its methods do not get `virtual`, `override` or `new`.

`kind="value"`: a blittable struct. It needs `-c++`.

- Each public non-static member variable is a field `public <csfield> <name>;`, without accessors. The typemap `csfield` gives the C# type. If there is no typemap, it is an error.
- A base class is the first field, `Base`. Each inherited field is a `ref` property. The base class must also be a value class. Two base classes are an error.
- A method pins the struct in the variable `swigCPtr` during the call. Do not declare `swigCPtr` in `csbody`.
- A bitfield is a property. Its storage is in private byte fields `_bits<n>`. The layout is that of the Itanium C++ ABI.
  MSVC and MinGW start a new unit for each bitfield type of a different size. `%pragma(csharp) bitfields="microsoft"` selects that layout.
  A struct where only a bitfield has the largest alignment has a wrong size. The `static_assert` of the size finds these cases.
  No assertion compares the position of a bitfield. `offsetof` does not accept a bitfield.
  An enum bitfield is unsigned.
- The variables `$1_dim0`, ... of `csfield` are numbers, also when the size is an expression, as for `cs:constresolve`. A size without a known value is an error. `E::X` is also correct for an unscoped enum `E`.
- The C# compiler must support `UnscopedRef` for the inherited fields (.NET 7).
- The intermediary class gets `<T>_Init(void *)`, which does `new (p) T{}`. In `csbody`, write `$imclassname.$csclazznameInit(p)`.
- The C++ wrapper has a `static_assert` for the size of each struct and for the offset of each field. There is no check at run time.
  The wrapper writes a C++ mirror struct with the C# field types, thus the C++ compiler gives the values of each target.
  `StructLayout` with `Size` or `Pack` is a part of the mirror. `Size` must be a multiple of the alignment.
  The layout of `kind="fieldhandle"` ignores these attributes.
- A private field and an ignored field are not in the struct. The `static_assert` finds a wrong size or offset.
- The members of an anonymous union are `ref` properties. If only one member is not ignored, it is a normal field. Their storage is the field `_union<n>` with an explicit layout.
- A union with a name has an explicit layout, with all fields at offset 0. It cannot have a bitfield.
- `union { ... } info;` needs `%feature("unnamedtype", "Type")`. Without the feature, the field is not in the output.
  The type is the nested struct `infoType`: the C# name of the first field, and the value of the feature. The type can contain more unnamed types.
  An array of an unnamed type and a pointer to one use the usual `csfield` typemaps.
  The nested struct has only fields. A class template, and a named type in an unnamed type, are not supported.
  A class without `kind` still ignores the field.
- `$*csclassname` of a pointer to an enum pointer is the name of the enum. This applies to the full input if it has a `kind`.
- .NET has `InlineArray2` to `InlineArray16`. The pragma `inlinearrays` writes the other lengths that `csfield` uses.

`kind="generic"`: a class template becomes a generic value struct. It does not need `%template`.

- Give the typemap to the name of the template: `%typemap(csclassmodifiers, kind="generic") Vec "public unsafe partial struct"`.
- Each public field is a field, as for `kind="value"`. The typemap `cscode` adds text. Methods are not in the output.
- In all typemaps, `$csclassname` of an instance is `Vec<A>`. `A` is the `csfield` type of the argument. A pointer `A*` is `Pointer<A>`.
- An argument that is not a type is not in the C# name. The layout of the fields must not depend on it.
- A `static_assert` compares an instance of a generic struct only as a field of a different struct.

`kind="handle"`: a struct with one pointer.

- For each base class of the chain, the text of the typemap `csbaseconv` goes into the proxy. `$csbaseclassname` is the C# name of the base class.
- The proxy gets a copy of each base method and property, unless a class nearer to it has a member with the same name.
- Only the first base class counts. Each other base class gives warning 833, and its methods are not copied.
- Each base class must also be a handle class of the same module.
- A copied method gives the pointer of the derived class to the function of the base class. Thus the base class must be at offset 0.
  A `static_assert` fails if only the derived class has virtual functions. The generator gives an error if the base class is not the first one.
  An unknown or ignored base class before it is also an error.
  A virtual, protected or private base class is an error.
- With `-jobs`, one process emits a class and its base classes if the input has a `kind` attribute.

`kind="fieldhandle"`: a handle with a property for each field. It needs `-c++`. The rules of `kind="handle"` also apply.

- The nested struct `public struct Layout` has the fields, with the rules of `kind="value"`. The base classes must have the same kind.
- The `static_assert` compares `Layout` with C++. There is no `<T>_Init` function.
- The property of a field is `public ref <csfield> <name> => ref ...;`. It refers to the C++ object in the variable `swigCPtr`, which `csbody` declares.
- The attribute `property` of the typemap `csfield` replaces the text after `public`. `$name` is the name, and `$field` is the field as an lvalue.
  Use it for a field that contains a different `fieldhandle` class. Its storage type is `$csclassname.Layout`:
  `%typemap(csfield, property="$csclassname $name => new(&$field);") SWIGTYPE "$csclassname.Layout"`.
- A bitfield has a `get` and a `set`, and no `ref`.

The parser accepts the default arguments `T{}` and `T{}.Field` without an extension. `tests/local/bracedefault.i` keeps this behaviour.

## Test run

- The build of `swig.slnx` makes `Lib/swigwarn.swg` from `src/Swig/Swig/swigwarn.h`. Change `swigwarn.h` and `swigwarn_h.cs` together.
- `tools/get-boost.sh` downloads the Boost headers to `.boost/`. Without them, the e2e run skips the Boost tests.
- `ref/build/swig` is necessary only for `diff` and for `e2e --swig`.

## Reference fixtures

- The repository contains no C code. The C fixtures and their scripts are in `ref/reffix`, which git ignores.
- `ref/reffix/run_doh_fixture.sh <checkout>` compares the DOH port with the C code (gate G0).
- `ref/reffix/doh_fixture.c` and `tools/reffix/doh_fixture/doh_fixture.cs` have the same content. Change both files together.

## Assert

C `assert` is `System.Diagnostics.Trace.Assert`, so it stays active in release builds. Do not use `Debug.Assert`.
