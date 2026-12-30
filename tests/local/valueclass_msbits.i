// %pragma(csharp) bitfields="microsoft": the layout of valueclass_bits.i with "gcc -mms-bitfields"
%module(imclassname="Native") valueclass_msbits
%pragma(csharp) bitfields="microsoft"
%include "valueclass_bits.i"
