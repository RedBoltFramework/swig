# Prints one line for each C# test case: kind, name, SWIGOPT, CSHARPFLAGSSPECIAL, CSHARPSRCS_EXTRA_RUN.
# Run it through tools/manifest.sh. UP is the SWIG source root.
# The command line of tools/manifest.sh replaces the @...@ placeholders of Makefile.in.
include $(UP)/Examples/test-suite/csharp/Makefile.in

define emit
@printf '%s\t%s\t%s\t%s\t%s\n' '$(1)' '$*' "$(strip $(SWIGOPT))" "$$(echo $(CSHARPFLAGSSPECIAL))" "$$(echo $(CSHARPSRCS_EXTRA_RUN))"
endef

%.cpptest:
	$(call emit,cpptest)

%.ctest:
	$(call emit,ctest)

%.multicpptest:
	$(call emit,multicpptest)
