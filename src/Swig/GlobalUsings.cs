// The C typedef names of doh.h and swig.h. An alias wins over a type from a `using` namespace.
// Each ported file declares its own `global using static`. See PORTING.md.
global using System;

global using DOH = Swig.Doh;
global using File = Swig.Doh;
global using Hash = Swig.Doh;
global using Iterator = Swig.DohIterator;
global using List = Swig.Doh;
global using Node = Swig.Doh;
global using Parm = Swig.Doh;
global using ParmList = Swig.Doh;
global using String = Swig.Doh;
global using SwigType = Swig.Doh;
global using Symtab = Swig.Doh;
global using Typetab = Swig.Doh;
