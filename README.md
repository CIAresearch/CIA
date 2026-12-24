# CIA Background Check Integration 1.8.1

This branch contains CIA 1.8.1 for Rock RMS 17.7. The plugin DLL file version is
1.8.1.0. This patch fixes a CIA Settings compilation error and displays the file
version of the CIA assembly loaded by Rock. Outgoing order XML keeps its
RockRMS 1.8 source value.

## Build the Rock 17 package

On Windows, use PowerShell 7 with Roslyn and the .NET Framework 4.x runtime.
Use a copy of a Rock 17.7 site's Bin directory as the build references, including
the site's Quartz assembly. Obtain the source at tag
[106.15.0](https://github.com/restsharp/RestSharp/tree/106.15.0).

    pwsh -File build/Build-Rock17.ps1 -RockBin <Rock-Bin> -RestSharpSource <RestSharp-src-directory> -OutputDirectory <output-directory>

Pass the upstream checkout's src/RestSharp folder to -RestSharpSource.
This build embeds that source under a CIA-specific namespace inside
CIAResearch.dll. The IIS blocks use the provider's API and can load alongside
Rock's existing dependencies.

Pair the DLL with the four CIA Web Forms block files and icon under
com_ciaresearch/BackgroundCheck when building a Rock Shop upgrade package.
Include upstream RestSharp's Apache-2.0 license and a modification notice with
the package. Rock applies CIA's database migration during startup.
