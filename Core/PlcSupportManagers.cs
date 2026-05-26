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

        public void RemoveLibrary(string plcName, string libraryName)
        {
            ITcPlcLibraryManager libManager = GetLibraryManager(plcName);
            libManager.RemoveReference(libraryName);
        }

        public void AddPlaceholder(string plcName, string placeholderName)
        {
            ITcPlcLibraryManager libManager = GetLibraryManager(plcName);
            libManager.AddPlaceholder(placeholderName);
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
        /// </summary>
        public void Login(string plcName)
        {
            ApplyCommand(plcName, PlcOnlineCommands.Login);
        }

        /// <summary>Logs out of the PLC runtime.</summary>
        public void Logout(string plcName)
        {
            ApplyCommand(plcName, PlcOnlineCommands.Logout);
        }

        /// <summary>
        /// Starts PLC program execution.
        /// Login must have been called first.
        /// Also used to resume after Stop or ResetCold.
        /// </summary>
        public void StartPlc(string plcName)
        {
            ApplyCommand(plcName, PlcOnlineCommands.Start);
        }

        /// <summary>
        /// Stops PLC program execution.
        /// PLC code remains in memory — Start can be issued without Login.
        /// </summary>
        public void StopPlc(string plcName)
        {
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