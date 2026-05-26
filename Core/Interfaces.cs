// =============================================================================
// TcAutomationInterface - Core Interfaces
// =============================================================================
// SOLID PRINCIPLE: Interface Segregation Principle (ISP)
//
// Instead of one giant interface that every class must implement, we define
// small, focused interfaces. Each class only depends on the methods it needs.
//
// Think of it like a job description: a "Driver" interface only needs Drive()
// and Park(). It shouldn't also require Weld() or Cook() just because some
// workers happen to do those things too.
// =============================================================================

using System;
using TCatSysManagerLib;            // ITcSysManager18, ITcSmTreeItem
using TcAutomationInterface.PLC;   // PouSearchResult

namespace TcAutomationInterface.Core
{
    // -------------------------------------------------------------------------
    // IDisposable reminder:
    // Any class that holds COM objects MUST implement IDisposable so that COM
    // references are released when we're done. Forgetting this causes memory
    // leaks and locked processes.
    // -------------------------------------------------------------------------

    /// <summary>
    /// Implemented by any manager that holds a TwinCAT system manager reference.
    /// Separating this allows other classes to depend only on this contract,
    /// not on a concrete implementation.
    /// </summary>
    public interface ITwinCATManager : IDisposable
    {
        /// <summary>True if a configuration is currently open.</summary>
        bool IsOpen { get; }

        /// <summary>The underlying system manager. Exposed for advanced use.</summary>
        ITcSysManager18 SysManager { get; }
    }

    /// <summary>
    /// Manages opening, saving, and closing TwinCAT project configurations.
    /// </summary>
    public interface IProjectManager
    {
        void NewConfiguration();
        void OpenConfiguration(string filePath);
        void SaveConfiguration(string filePath);
    }

    /// <summary>
    /// Manages PLC nodes within a TwinCAT project.
    /// </summary>
    public interface IPlcManager
    {
        ITcSmTreeItem AddPlcProject(string name, string templateNameOrPath);
        ITcSmTreeItem GetPlcNode(string plcName);
    }

    /// <summary>
    /// Manages PLC code objects: POUs, GVLs, interfaces, methods, properties.
    /// </summary>
    public interface IPlcCodeManager
    {
        ITcSmTreeItem AddProgram(string plcName, string pouName, string language = IecLanguage.ST);
        ITcSmTreeItem AddFunctionBlock(string plcName, string functionBlockName, string language = IecLanguage.ST);
        ITcSmTreeItem AddFunction(string plcName, string fnName, string returnType, string language = IecLanguage.ST);
        ITcSmTreeItem AddGvl(string plcName, string gvlName, string declarationText = "", string folderPath = "GVLs");
        ITcSmTreeItem AddInterface(string plcName, string interfaceName);
        ITcSmTreeItem AddMethod(string plcName, string pouPath, string methodName, string returnType = "", string accessModifier = "PUBLIC", string language = IecLanguage.ST);
        ITcSmTreeItem AddProperty(string plcName, string pouPath, string propName, string returnType, string accessModifier = "PUBLIC", string language = IecLanguage.ST);
        void SetDeclaration(ITcSmTreeItem item, string declarationText);
        void SetImplementation(ITcSmTreeItem item, string implementationText);

        /// <summary>
        /// Searches the entire PLC tree for the first POU whose name matches
        /// the given name (case-insensitive). Returns null if not found.
        /// The result can be passed directly to GetDeclaration/SetDeclaration.
        /// </summary>
        PouSearchResult GetPouByName(string pouName);
    }

    /// <summary>
    /// Manages PLC library references.
    /// </summary>
    public interface ILibraryManager
    {
        void AddLibrary(string plcName, string libraryName, string version = "*", string distributor = "Beckhoff Automation GmbH");
        void RemoveLibrary(string plcName, string libraryName);
        void AddPlaceholder(string plcName, string placeholderName);
    }

    /// <summary>
    /// Manages building, loading, and running PLC projects.
    /// </summary>
    public interface IPlcBuildManager
    {
        /// <summary>
        /// Checks all objects in the PLC project.
        /// Returns true if successful, false if compile errors exist.
        /// Errors are only visible in the TwinCAT XAE Error List window —
        /// use IXaeBuildManager.GetErrors() for programmatic error access.
        /// </summary>
        bool Build(string plcName);
        void Login(string plcName);
        void Logout(string plcName);
        void StartPlc(string plcName);
        void StopPlc(string plcName);
        void ResetCold(string plcName);
        void ResetOrigin(string plcName);
        void GenerateBootProject(string plcName, bool autostart = true);
    }

    /// <summary>
    /// Manages TwinCAT system-level operations: activate, restart, status.
    /// </summary>
    public interface ISystemManager
    {
        void ActivateConfiguration();
        void RestartTwinCAT();
        bool IsTwinCATRunning();
        void SetTargetNetId(string netId);
        string GetTargetNetId();
    }

    /// <summary>
    /// Manages ADS route operations.
    /// </summary>
    public interface IRouteManager
    {
        void AddRoute(string routeName, string netId, string ipOrHostName);
        void RemoveRoute(string routeName);
        string BroadcastSearch();
    }

    /// <summary>
    /// Manages I/O device configuration.
    /// </summary>
    public interface IIoManager
    {
        ITcSmTreeItem AddEtherCatMaster(string name);
        ITcSmTreeItem AddEtherCatTerminal(string masterName, string terminalName, string productRevision);
        void ScanDevices();
    }
}