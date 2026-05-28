// =============================================================================
// LibraryManager - PLC Library Reference Management
// =============================================================================
using System;
using TCatSysManagerLib;
using TcAutomationInterface.Core;

namespace TcAutomationInterface.PLC
{
    /// <summary>
    /// Adds, removes, and manages PLC library references.
    /// </summary>
    public class LibraryManager : TcManagerBase, ILibraryManager
    {
        public LibraryManager(TcContext context) : base(context) { }

        public void AddLibrary(
            string plcName,
            string libraryName,
            string version = "*",
            string distributor = "Beckhoff Automation GmbH")
        {
            ITcPlcLibraryManager libManager = GetLibraryManager(plcName);
            libManager.AddLibrary(libraryName, version, distributor);
        }

        /// <summary>
        /// Returns true if a library with the given name is already referenced
        /// by the PLC project. Checks by iterating the child nodes of the
        /// References tree item — each added library appears as a child whose
        /// Name contains the library name.
        ///
        /// Use this before <see cref="AddLibrary"/> to avoid the
        /// ArgumentException TwinCAT throws for duplicate library references.
        /// </summary>
        /// <example>
        /// if (!libraryManager.LibraryExists(plcName, "Tc2_MC2"))
        ///     libraryManager.AddLibrary(plcName, "Tc2_MC2");
        /// </example>
        public bool LibraryExists(string plcName, string libraryName)
        {
            ITcSmTreeItem referencesNode = Lookup(PlcReferencesPath(plcName));

            // Each library reference is a child node of the References node.
            // The Name of each child contains the library name, version, and
            // distributor — e.g. "Tc2_MC2, * (Beckhoff Automation GmbH)".
            // We check for a case-insensitive substring match on the library name.
            for (int i = 1; i <= referencesNode.ChildCount; i++)
            {
                try
                {
                    ITcSmTreeItem child = referencesNode.Child[i];
                    if (child != null &&
                        child.Name.IndexOf(libraryName,
                            StringComparison.OrdinalIgnoreCase) >= 0)
                        return true;
                }
                catch (System.Runtime.InteropServices.COMException)
                {
                    // Child not accessible — skip
                }
            }

            return false;
        }

        /// <summary>
        /// Adds a library reference only if it does not already exist.
        /// Equivalent to checking <see cref="LibraryExists"/> before calling
        /// <see cref="AddLibrary"/>.
        /// </summary>
        public void AddLibraryIfNotExists(
            string plcName,
            string libraryName,
            string version = "*",
            string distributor = "Beckhoff Automation GmbH")
        {
            if (!LibraryExists(plcName, libraryName))
                AddLibrary(plcName, libraryName, version, distributor);
        }

        public void RemoveLibrary(string plcName, string libraryName)
        {
            ITcPlcLibraryManager libManager = GetLibraryManager(plcName);
            libManager.RemoveReference(libraryName);
        }

        /// <summary>
        /// Adds a placeholder library reference to the PLC project.
        ///
        /// A placeholder is a named slot that can be resolved to a specific
        /// library version at deployment time, allowing the same project to
        /// target different library versions in different environments.
        ///
        /// IMPORTANT: The <paramref name="placeholderName"/> must match the name
        /// of a placeholder defined in an installed library repository.
        /// Passing an arbitrary name that does not exist in any repository will
        /// throw <see cref="ArgumentException"/>.
        /// </summary>
        public void AddPlaceholder(string plcName, string placeholderName)
        {
            ITcPlcLibraryManager libManager = GetLibraryManager(plcName);
            libManager.AddPlaceholder(placeholderName);
        }

        /// <summary>
        /// Returns the effective (resolved) version of an installed library reference.
        /// When a library is added with version <c>"*"</c>, TwinCAT resolves it to
        /// the highest installed version. This method reads the resolved version
        /// from the <c>&lt;EffectiveVersion&gt;</c> element in the library's XML.
        /// </summary>
        /// <returns>
        /// The effective version string, e.g. <c>"3.3.72.0"</c>.
        /// Returns null if the library is not found.
        /// </returns>
        public string GetLibraryVersion(string plcName, string libraryName)
        {
            ITcSmTreeItem referencesNode = Lookup(PlcReferencesPath(plcName));

            for (int i = 1; i <= referencesNode.ChildCount; i++)
            {
                try
                {
                    ITcSmTreeItem child = referencesNode.Child[i];
                    if (child == null) continue;

                    if (child.Name.IndexOf(libraryName,
                            StringComparison.OrdinalIgnoreCase) < 0)
                        continue;

                    string xml = child.ProduceXml(false);

                    const string openTag = "<EffectiveVersion>";
                    const string closeTag = "</EffectiveVersion>";
                    int start = xml.IndexOf(openTag, StringComparison.OrdinalIgnoreCase);
                    if (start < 0) return null;

                    start += openTag.Length;
                    int end = xml.IndexOf(closeTag, start,
                        StringComparison.OrdinalIgnoreCase);
                    if (end < 0) return null;

                    return xml.Substring(start, end - start).Trim();
                }
                catch (System.Runtime.InteropServices.COMException)
                {
                    continue;
                }
            }

            return null;
        }

        public void InstallLibrary(string plcName, string repositoryName, string libraryFilePath)
        {
            ITcPlcLibraryManager libManager = GetLibraryManager(plcName);
            libManager.InstallLibrary(repositoryName, libraryFilePath, false);
        }

        private ITcPlcLibraryManager GetLibraryManager(string plcName)
        {
            ITcSmTreeItem referencesNode = Lookup(PlcReferencesPath(plcName));

            if (referencesNode is not ITcPlcLibraryManager libManager)
                throw new InvalidOperationException(
                    $"The References node for PLC '{plcName}' does not support " +
                    $"ITcPlcLibraryManager. Ensure the project is fully loaded.");

            return libManager;
        }
    }
}


// =============================================================================
// PlcOnlineCommands - XML Command Constants for PLC Online Operations
// =============================================================================
// These are the exact XML strings passed to ITcSmTreeItem.ConsumeXml() to
// control the PLC runtime. All strings verified against live TwinCAT XAE.
//
// Source: https://infosys.beckhoff.com/content/1033/tc3_automationinterface/242730891.html
//
// PLC COMMAND SEQUENCES:
//
//   Normal start:
//     Login → Start
//
//   Stop then resume (code stays in memory):
//     Stop → Start
//
//   Cold reset (code stays in memory, values reset to initial):
//     ResetCold → Start
//
//   Origin reset (code removed from memory, must reload):
//     Login → ResetOrigin → Login → Start
//     NOTE: A Login is required BEFORE ResetOrigin as well as after.
//
// TWINCAT ADS ROUTER vs PLC DISTINCTION:
//   ADS Router commands — ITcSysManager18 methods:
//     ActivateConfiguration() — deploys the project to the runtime
//     StartRestartTwinCAT()   — places the ADS Router into Run mode
//
//   PLC program commands — ConsumeXml() on the PLC project node:
//     Login, Logout, Start, Stop, ResetCold, ResetOrigin
//
// NOTE: CheckAllObjects() is NOT a ConsumeXml command.
// It is a direct method call on ITcPlcIECProject2.
// See PlcBuildManager.Build() for the correct implementation.
// =============================================================================

namespace TcAutomationInterface.PLC
{
    /// <summary>
    /// XML command strings for PLC online operations via ConsumeXml().
    /// All strings verified against live TwinCAT XAE.
    /// </summary>
    public static class PlcOnlineCommands
    {
        /// <summary>
        /// Logs into the PLC runtime, loading the PLC code into the target
        /// ADS port (851 by default).
        /// Required before Start, Stop, ResetCold, and ResetOrigin.
        /// Must be called again after ResetOrigin since that removes the
        /// PLC code from memory.
        /// </summary>
        public const string Login =
            "<TreeItem><IECProjectDef><OnlineSettings><Commands>" +
            "<LoginCmd>true</LoginCmd>" +
            "</Commands></OnlineSettings></IECProjectDef></TreeItem>";

        /// <summary>Logs out of the PLC runtime.</summary>
        public const string Logout =
            "<TreeItem><IECProjectDef><OnlineSettings><Commands>" +
            "<LogoutCmd>true</LogoutCmd>" +
            "</Commands></OnlineSettings></IECProjectDef></TreeItem>";

        /// <summary>
        /// Starts PLC program execution.
        /// Login must have been called first.
        /// Also used to resume execution after Stop or ResetCold.
        /// </summary>
        public const string Start =
            "<TreeItem><IECProjectDef><OnlineSettings><Commands>" +
            "<StartCmd>true</StartCmd>" +
            "</Commands></OnlineSettings></IECProjectDef></TreeItem>";

        /// <summary>
        /// Stops PLC program execution.
        /// The PLC code remains loaded in memory.
        /// Issue Start to resume — Login is not required.
        /// </summary>
        public const string Stop =
            "<TreeItem><IECProjectDef><OnlineSettings><Commands>" +
            "<StopCmd>true</StopCmd>" +
            "</Commands></OnlineSettings></IECProjectDef></TreeItem>";

        /// <summary>
        /// Stops PLC execution and resets all variable values to their
        /// initial values. The PLC code remains loaded in memory.
        /// Issue Start to resume — Login is not required.
        ///
        /// Sequence: ResetCold → Start
        /// </summary>
        public const string ResetCold =
            "<TreeItem><IECProjectDef><OnlineSettings><Commands>" +
            "<ResetColdCmd>true</ResetColdCmd>" +
            "</Commands></OnlineSettings></IECProjectDef></TreeItem>";

        /// <summary>
        /// Removes the PLC code from memory entirely.
        /// A Login must be executed BEFORE this command as well as after.
        /// After ResetOrigin, Login reloads the code into the target ADS
        /// port (851 by default), then Start begins execution again.
        ///
        /// Sequence: Login → ResetOrigin → Login → Start
        /// </summary>
        public const string ResetOrigin =
            "<TreeItem><IECProjectDef><OnlineSettings><Commands>" +
            "<ResetOriginCmd>true</ResetOriginCmd>" +
            "</Commands></OnlineSettings></IECProjectDef></TreeItem>";
    }
}


// =============================================================================
// PlcBuildManager - Build, Login, Start, Stop, Reset, Boot Project
// =============================================================================
namespace TcAutomationInterface.PLC
{
    /// <summary>
    /// Manages PLC build, login/logout, start/stop, reset, and boot project.
    ///
    /// BEGINNER NOTE - TwinCAT ADS Router vs PLC:
    ///
    ///   TwinCAT ADS Router commands use ITcSysManager18 methods directly
    ///   (see SystemManager.cs):
    ///     ActivateConfiguration() — deploys the project to the runtime
    ///     StartRestartTwinCAT()   — places the ADS Router into Run mode
    ///
    ///   PLC program commands use ConsumeXml() on the PLC project tree node:
    ///     Login, Start, Stop, Logout, ResetCold, ResetOrigin
    ///
    ///   CheckAllObjects() uses a direct method call on ITcPlcIECProject7.
    ///
    /// BEGINNER NOTE - Build error access:
    ///   The Automation Interface does not expose compile errors programmatically
    ///   in the headless path. Errors are sent to the TwinCAT XAE Error List
    ///   window only. Build() returns false when errors exist — use the IDE path
    ///   (IXaeBuildManager.GetErrors()) for structured error output.
    /// </summary>
    public class PlcBuildManager : TcManagerBase, IPlcBuildManager
    {
        public PlcBuildManager(TcContext context) : base(context) { }

        /// <summary>
        /// Checks all objects in the PLC project, including objects that are
        /// not yet instantiated. Typically used when creating libraries, or
        /// when writing code that is not yet wired up in the project.
        ///
        /// Uses ITcPlcIECProject7.CheckAllObjects() — a direct method call
        /// on the project node, not a ConsumeXml() command.
        ///
        /// IMPORTANT — Error visibility:
        /// The Automation Interface does not expose compile errors as a string
        /// or collection in the headless path. When this returns false, errors
        /// are visible in the TwinCAT XAE Error List window only.
        /// For programmatic error access use the IDE path (XaeBuildManager)
        /// which reads errors from the Visual Studio DTE ErrorList.
        ///
        /// Returns true if all objects compiled without errors, false otherwise.
        /// </summary>
        public bool Build(string plcName)
        {
            ITcSmTreeItem projectNode = Lookup(PlcProjectPath(plcName));

            if (projectNode is not ITcPlcIECProject7 iecProject7)
                throw new InvalidOperationException(
                    $"PLC project '{plcName}' does not support ITcPlcIECProject7.\n" +
                    $"Ensure TwinCAT 3.1 Build 4026 or later is installed.");

            return iecProject7.CheckAllObjects();
        }

        /// <summary>
        /// Logs into the PLC runtime, loading the PLC code into the target
        /// ADS port (851 by default).
        /// Must be called before Start, Stop, ResetCold, and ResetOrigin.
        ///
        /// PREREQUISITE: TwinCAT must be in Run mode (ADS state 5) before Login.
        /// Call SystemManager.WaitForTwinCATRunning() after ActivateConfiguration
        /// and RestartTwinCAT to ensure the system is ready.
        /// </summary>
        public void Login(string plcName)
        {
            ValidateNotEmpty(plcName, nameof(plcName));
            ApplyCommand(plcName, PlcOnlineCommands.Login);
        }

        /// <summary>Logs out of the PLC runtime.</summary>
        public void Logout(string plcName)
        {
            ValidateNotEmpty(plcName, nameof(plcName));
            ApplyCommand(plcName, PlcOnlineCommands.Logout);
        }

        /// <summary>
        /// Starts PLC program execution.
        /// Login must have been called first.
        /// Also used to resume after Stop or ResetCold.
        /// </summary>
        public void StartPlc(string plcName)
        {
            ValidateNotEmpty(plcName, nameof(plcName));
            ApplyCommand(plcName, PlcOnlineCommands.Start);
        }

        /// <summary>
        /// Stops PLC program execution.
        /// PLC code remains in memory — Start can be issued without Login.
        /// </summary>
        public void StopPlc(string plcName)
        {
            ValidateNotEmpty(plcName, nameof(plcName));
            ApplyCommand(plcName, PlcOnlineCommands.Stop);
        }

        /// <summary>
        /// Stops PLC execution and resets all variable values to initial values.
        /// PLC code remains in memory — issue Start to resume.
        ///
        /// Sequence: ResetCold → Start
        /// </summary>
        public void ResetCold(string plcName)
        {
            ValidateNotEmpty(plcName, nameof(plcName));
            ApplyCommand(plcName, PlcOnlineCommands.ResetCold);
        }

        /// <summary>
        /// Removes the PLC code from memory entirely.
        /// A Login must be executed before AND after this command.
        ///
        /// Sequence: Login → ResetOrigin → Login → Start
        /// </summary>
        public void ResetOrigin(string plcName)
        {
            ValidateNotEmpty(plcName, nameof(plcName));
            ApplyCommand(plcName, PlcOnlineCommands.ResetOrigin);
        }

        /// <summary>
        /// Generates a boot project so the PLC loads automatically
        /// when TwinCAT starts.
        /// </summary>
        public void GenerateBootProject(string plcName, bool autostart = true)
        {
            ITcSmTreeItem plcRoot = Lookup(PlcPath(plcName));

            if (plcRoot is not ITcPlcProject plcProject)
                throw new InvalidOperationException(
                    $"Cannot cast PLC root '{plcName}' to ITcPlcProject.");

            plcProject.BootProjectAutostart = autostart;
            plcProject.GenerateBootProject(true);
        }

        /// <summary>
        /// Saves the PLC project as a library file (.library).
        /// </summary>
        /// <param name="plcName">Name of the PLC project.</param>
        /// <param name="libraryFilePath">Full path for the output .library file.</param>
        /// <param name="installAfterSave">
        /// If true, installs the library to the default repository after saving.
        /// </param>
        public void SaveAsLibrary(string plcName, string libraryFilePath,
            bool installAfterSave = false)
        {
            ITcSmTreeItem projectNode = Lookup(PlcProjectPath(plcName));

            if (projectNode is not ITcPlcIECProject iecProject)
                throw new InvalidOperationException(
                    $"PLC project '{plcName}' does not support ITcPlcIECProject.");

            iecProject.SaveAsLibrary(libraryFilePath, installAfterSave);
        }

        // -----------------------------------------------------------------------
        // Private helper
        // -----------------------------------------------------------------------

        private void ApplyCommand(string plcName, string xml)
        {
            ITcSmTreeItem projectNode = Lookup(PlcProjectPath(plcName));
            projectNode.ConsumeXml(xml);
        }
    }
}