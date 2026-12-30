// kind="value": an array size that has no value is an error.
%module arraysize_bad
%typemap(csclassmodifiers, kind="value") SWIGTYPE "public unsafe partial struct"
%typemap(csfield) char[ANY] "Bytes<$1_dim0>"
struct Unknown { char a[sizeof(Unknown *) + SOME_MACRO]; };
