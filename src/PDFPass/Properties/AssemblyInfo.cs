using System.Reflection;
using System.Runtime.CompilerServices;
#if WINDOWS
using System.Runtime.Versioning;
#endif


[assembly: AssemblyVersion("2026.20.19")]
[assembly: AssemblyDescription("Free PDF Encryption Utility")]
[assembly: AssemblyProduct("PDFPass")]
#if WINDOWS
[assembly: SupportedOSPlatform("windows")]
#endif
[assembly: InternalsVisibleTo("PDFPass.Tests")]
