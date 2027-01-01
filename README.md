# SWIG C# port

This project is a port of the SWIG 4.6.0 C# backend from C/C++ to C#.
It reads a SWIG interface file for C or C++ code.
It writes a C or C++ wrapper file and C# source files.

C# is the only target language. The other SWIG target languages are not available.
Without the local extensions and with `-DSWIG_CSHARP_NO_OWNED_RESULT`, the output is equal to the output of the reference `swig`.
See [PORTING.md](PORTING.md).

## Requirements

- .NET SDK 10.
- A C or C++ compiler for the wrapper file.
- Bison 3.8.2, only if you change `src/Swig/CParse/parser.y`.

## Build

```sh
dotnet build swig.slnx -c Release
```

The program is `src/Swig/bin/Release/net10.0/Swig.dll`.

## Run

Set `SWIG_LIB` to the `Lib` directory of this repository.
The build makes `Lib/swigwarn.swg`, thus build before the first run.

Save this text as `example.i` in an empty directory:

```swig
%module example
%{
struct Point { int x; int y; };
static int add(int a, int b) { return a + b; }
%}
struct Point { int x; int y; };
int add(int a, int b);
```

Run these commands in that directory. The commands are for Linux.

```sh
repo=/path/to/this/repository
mkdir out
SWIG_LIB=$repo/Lib dotnet $repo/src/Swig/bin/Release/net10.0/Swig.dll \
  -csharp -namespace Example -dllimport example -outdir out -o example_wrap.c example.i
gcc -shared -fPIC example_wrap.c -o libexample.so
```

The directory `out` contains `example.cs`, `examplePINVOKE.cs` and `Point.cs`.
Add these files to a C# project. Then `Example.example.add(2, 3)` returns 5.
The program must find `libexample.so` at run time, for example through `LD_LIBRARY_PATH`.

For C++ input, add `-c++`. For the list of options, use `-help` and `-csharp -help`.

## Local extensions

The reference `swig` does not have these extensions.
[PORTING.md, "Local extensions"](PORTING.md#local-extensions) gives the full list and the rules.

- `-msstyle` writes C# with Allman braces. With `-doxygen`, the comments are Microsoft XML.
- `-ownedresult <type>` sets the attribute type that marks an owned result. The mark is on by default.
- `%typemap(csclassmodifiers, kind="...")` makes a struct proxy: `value`, `generic`, `handle` or `fieldhandle`.
  The C++ wrapper checks the layout of the value and field structs with `static_assert`.
- `%pragma(csharp)` options: `inlinearrays`, `bitfields`, `checksize` and `externlayout`.
- `%feature` options: `cs:defaultargs`, `cs:constresolve`, `enumtypedef` and `unnamedtype`.
- `#pragma SWIG macroredefine=1` lets a new `#define` replace a macro.

`-jobs <N|auto>` uses more than one process. `-help` does not show it.
See [PORTING.md, "Parallel generation"](PORTING.md#parallel-generation).

## Tests

Build first. Then run:

```sh
tools/local-check.sh
```

The script compares the output for `tests/local/*.i` with `tests/local/expected`.

## Environment variables

| Variable | Effect |
|---|---|
| `SWIG_LIB` | The library directory. The default is `/usr/local/share/swig/4.6.0`. |
| `SWIG_FEATURES` | Options that the program adds to the command line. |
| `SWIG_JOBS_LOG` | A log file for the runs with `-jobs`. |
| `CCACHE_OUTFILES` | A file that receives the list of the output files. |
| `DOTNET_GCgen0size` | Not on Windows, the program sets it to 256 MB and starts again. Your value has priority. |

## Licence

- [LICENSE](LICENSE): the summary. The program is GPL version 3 or later. `Lib` and `Examples` have permissive terms.
- [LICENSE-GPL](LICENSE-GPL): the GNU General Public License version 3.
- [LICENSE-UNIVERSITIES](LICENSE-UNIVERSITIES): the terms for some portions.
- [COPYRIGHT](COPYRIGHT): the authors and the copyright notices.
