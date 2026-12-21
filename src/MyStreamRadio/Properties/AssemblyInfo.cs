using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

using MediaPortal.Common.Utils;
// MediaPortal 1.39 port - uses .NET 4.7.2 assemblies
[assembly: CompatibleVersion("1.39.0.0")]
// Allgemeine Informationen über eine Assembly werden über die folgenden 
// Attribute gesteuert. Ändern Sie diese Attributwerte, um die Informationen zu ändern,
// die mit einer Assembly verknüpft sind.
[assembly: AssemblyTitle("MyStreamRadio")]
[assembly: AssemblyDescription("by Mark Koenig")]
[assembly: AssemblyConfiguration("")]
[assembly: AssemblyCompany("")]
[assembly: AssemblyProduct("MyStreamRadio")]
[assembly: AssemblyCopyright("Copyright ©  2008")]
[assembly: AssemblyTrademark("")]
[assembly: AssemblyCulture("")]

// Durch Festlegen von ComVisible auf "false" werden die Typen in dieser Assembly unsichtbar 
// für COM-Komponenten. Wenn Sie auf einen Typ in dieser Assembly von 
// COM zugreifen müssen, legen Sie das ComVisible-Attribut für diesen Typ auf "true" fest.
[assembly: ComVisible(false)]

// Die folgende GUID bestimmt die ID der Typbibliothek, wenn dieses Projekt für COM verfügbar gemacht wird
[assembly: Guid("98eb9c4d-769d-4143-a569-61d9cf52b6e9")]

// Versionsinformationen für eine Assembly bestehen aus den folgenden vier Werten:
//
//      Hauptversion
//      Nebenversion 
//      Buildnummer
//      Revision
//
// Sie können alle Werte angeben oder die standardmäßigen Revisions- und Buildnummern 
// übernehmen, indem Sie "*" eingeben:
[assembly: AssemblyVersion("0.6.5.999")]
[assembly: AssemblyFileVersion("0.6.5.999")]

// Tell MediaPortal which subsystems this plugin will use, so it can check for compatiblity
[assembly: UsesSubsystem("MP.SkinEngine")]
[assembly: UsesSubsystem("MP.Plugins.Music")]
[assembly: UsesSubsystem("MP.Config")]
[assembly: UsesSubsystem("MP.Externals.BASS")]
