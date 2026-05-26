// =============================================================================
// IdeInterfaces.cs - Interface Contracts for TcXaeShell IDE Operations
// =============================================================================
// These interfaces define the contracts for working through the TcXaeShell
// Visual Studio IDE, as opposed to the headless TcSysManRMLib approach.
//
// RELATIONSHIP TO Core/Interfaces.cs:
//
//   Core/Interfaces.cs          This file
//   ──────────────────          ──────────────────────────────
//   ITwinCATManager        ←─── IXaeContext extends it
//   IProjectManager        ←─── IXaeSolutionManager (solution-level equivalent)
//   IPlcManager            ←─── shared — works with both contexts
//   IPlcCodeManager        ←─── shared — works with both contexts
//   ILibraryManager        ←─── shared — works with both contexts
//   IPlcBuildManager       ←─── IXaeBuildManager (IDE adds structured errors)
//   ISystemManager         ←─── shared — works with both contexts
//   IRouteManager          ←─── shared — works with both contexts
//   IIoManager             ←─── shared — works with both contexts
//
// SOLID PRINCIPLE: Interface Segregation Principle (ISP)
// Each interface covers exactly one area of concern. A class that only
// needs to open solutions depends only on IXaeSolutionManager, not on
// shell control, build management, or project management.
//
// SOLID PRINCIPLE: Liskov Substitution Principle (LSP)
// IXaeContext extends ITwinCATManager, so any code written against
// ITwinCATManager works identically with TcContext (headless) or
// XaeContext (IDE). The downstream managers never need to know which
// type of context they received.
//
// BEGINNER NOTE - Why two contexts at all?
//
//   TcContext (headless)         XaeContext (IDE)
//   ─────────────────────────    ─────────────────────────────
//   No window                    Has a visible IDE window
//   Works directly with .tsproj  Works with .sln containing .tsproj
//   Single project only          Multiple projects per solution
//   Fastest for CI/CD            Required for IDE-only features
//   No EnvDTE dependency         Requires EnvDTE COM reference
// =============================================================================

using System;
using EnvDTE;
using EnvDTE80;
using TCatSysManagerLib;   // ITcSysManager18

namespace TcAutomationInterface.VisualStudio
{
    // =========================================================================
    // IXaeContext - The IDE equivalent of TcContext
    // =========================================================================

    /// <summary>
    /// The shared context for all IDE-based manager classes.
    /// Extends <see cref="Core.ITwinCATManager"/> with IDE-specific members
    /// so that downstream managers work with either a headless or IDE context.
    ///
    /// BEGINNER NOTE - Interface inheritance:
    /// IXaeContext : Core.ITwinCATManager means XaeContext must implement
    /// everything in ITwinCATManager (IsOpen, SysManager, Dispose) PLUS
    /// everything defined here (Dte, ActiveProject, SetActiveProject).
    ///
    /// Any method that accepts ITwinCATManager will also accept an XaeContext
    /// because XaeContext IS an ITwinCATManager. This is the Liskov
    /// Substitution Principle — the derived type always stands in for the base.
    /// </summary>
    public interface IXaeContext : Core.ITwinCATManager
    {
        /// <summary>
        /// The Visual Studio DTE (Development Tools Environment) automation object.
        /// This is the root of the entire VS automation model.
        /// Exposed for advanced operations not covered by the manager classes.
        /// </summary>
        DTE Dte { get; }

        /// <summary>
        /// The EnvDTE80.DTE2 interface — extends DTE with ToolWindows access.
        /// Use this to reach the Error List after a build operation.
        /// </summary>
        DTE2 Dte2 { get; }

        /// <summary>
        /// The currently active TwinCAT project in the solution.
        /// In a single-project solution this is always the first project.
        /// Call SetActiveProject() to switch in a multi-project solution.
        /// </summary>
        Project ActiveProject { get; }

        /// <summary>
        /// Switches the active project (and updates SysManager) to the
        /// project at the given 1-based index in the solution.
        ///
        /// BEGINNER NOTE - When do you need this?
        /// Only in solutions with multiple TwinCAT projects. For the typical
        /// single-project solution, index 1 is always set automatically and
        /// you never need to call this.
        /// </summary>
        void SetActiveProject(int projectIndex);

        /// <summary>
        /// Switches the active project by name rather than index.
        /// The name must match the project name shown in Solution Explorer.
        /// </summary>
        void SetActiveProjectByName(string projectName);
    }


    // =========================================================================
    // IXaeShellManager - Shell process lifecycle
    // =========================================================================

    /// <summary>
    /// Controls the TcXaeShell process: launching, attaching, and closing.
    ///
    /// BEGINNER NOTE - Why is this separate from solution management?
    /// The shell can be running with no solution open (e.g. at the start screen).
    /// Keeping shell control separate from solution management lets you:
    ///   1. Attach to a running shell
    ///   2. Check whether a solution is already open
    ///   3. Decide whether to open, create, or reuse what is already there
    /// </summary>
    public interface IXaeShellManager : IDisposable
    {
        /// <summary>The underlying DTE object.</summary>
        DTE Dte { get; }

        /// <summary>True if the TcXaeShell process is currently running.</summary>
        bool IsRunning { get; }

        /// <summary>
        /// Controls whether the IDE window is visible on screen.
        /// Set false for background or CI operations.
        /// Set true for interactive or debugging sessions.
        /// </summary>
        bool IsVisible { get; set; }

        /// <summary>
        /// Launches a new TcXaeShell instance.
        /// </summary>
        /// <param name="showWindow">
        /// Whether to make the IDE window visible immediately.
        /// Pass false for background/CI scenarios.
        /// </param>
        void Launch(bool showWindow = true);

        /// <summary>
        /// Attaches to an already-running TcXaeShell instance.
        /// Throws InvalidOperationException if no instance is running.
        /// Call ActiveObject.IsRunning() first if you are unsure.
        /// </summary>
        void Attach();

        /// <summary>
        /// Attaches to a running TcXaeShell instance if one exists,
        /// otherwise launches a new one.
        /// This is the safest option when the shell state is unknown.
        /// </summary>
        void AttachOrLaunch(bool showWindow = true);

        /// <summary>
        /// Closes the TcXaeShell instance.
        /// </summary>
        /// <param name="saveAll">Save all unsaved documents before closing.</param>
        void Quit(bool saveAll = true);
    }


    // =========================================================================
    // IXaeSolutionManager - Solution (.sln) lifecycle
    // =========================================================================

    /// <summary>
    /// Manages Visual Studio solution files (.sln) that contain one or more
    /// TwinCAT projects (.tsproj).
    ///
    /// BEGINNER NOTE - Solution file structure on disk after CreateSolution():
    ///
    ///   C:\Projects\                     ← solutionDirectory
    ///     MyMachine\                     ← created automatically (solutionName)
    ///       MyMachine.sln                ← solution file
    ///       MyMachine\                   ← project subfolder
    ///         MyMachine.tsproj           ← TwinCAT project file
    ///
    /// BEGINNER NOTE - Why does CreateSolution return IXaeContext?
    /// After creating a solution you almost always want to work with it
    /// immediately. Returning IXaeContext saves the separate GetSysManager()
    /// call and gives you everything you need in one step.
    /// </summary>
    public interface IXaeSolutionManager
    {
        /// <summary>True if a solution is currently open in the shell.</summary>
        bool IsSolutionOpen { get; }

        /// <summary>
        /// Full path to the currently open .sln file.
        /// Returns an empty string if no solution is open.
        /// </summary>
        string SolutionPath { get; }

        /// <summary>
        /// Creates a new solution and adds a TwinCAT project from the
        /// standard Beckhoff project template.
        ///
        /// Steps performed:
        ///   1. Creates solutionDirectory\solutionName\ if it does not exist
        ///   2. Creates an empty .sln via Solution.Create()
        ///   3. Adds a .tsproj via Solution.AddFromTemplate()
        ///   4. Waits until the TwinCAT project is fully loaded
        ///   5. Saves the solution
        ///   6. Returns a ready-to-use IXaeContext
        /// </summary>
        /// <param name="solutionDirectory">
        /// Parent folder. A subfolder named solutionName is created inside it.
        /// Example: @"C:\Projects"
        /// </param>
        /// <param name="solutionName">
        /// Name for the solution and project subfolder.
        /// Example: "MyMachine"
        /// Result: C:\Projects\MyMachine\MyMachine.sln
        /// </param>
        /// <param name="deleteIfExists">
        /// If true and a solution already exists at the target path, deletes it
        /// before creating. If false (default), throws if it already exists.
        /// </param>
        IXaeContext CreateSolution(string solutionDirectory, string solutionName,
            bool deleteIfExists = false);

        /// <summary>
        /// Opens an existing .sln file and waits until all TwinCAT projects
        /// inside it are fully loaded before returning.
        /// </summary>
        /// <param name="solutionPath">Full path to the .sln file.</param>
        /// <returns>A ready-to-use IXaeContext pointing at the first project.</returns>
        IXaeContext OpenSolution(string solutionPath);

        /// <summary>
        /// Saves the currently open solution and all modified project files.
        /// </summary>
        void SaveSolution();

        /// <summary>
        /// Saves the currently open solution to a new location.
        /// </summary>
        /// <param name="solutionPath">Full path including .sln filename.</param>
        void SaveSolutionAs(string solutionPath);

        /// <summary>
        /// Closes the currently open solution.
        /// </summary>
        /// <param name="saveFirst">Save changes before closing.</param>
        void CloseSolution(bool saveFirst = true);
    }


    // =========================================================================
    // IXaeTcProjectManager - TwinCAT projects within a solution
    // =========================================================================

    /// <summary>
    /// Manages TwinCAT projects (.tsproj) within an already-open solution.
    ///
    /// BEGINNER NOTE - IXaeSolutionManager vs IXaeTcProjectManager:
    ///   IXaeSolutionManager  = the .sln container (create, open, save, close)
    ///   IXaeTcProjectManager = the .tsproj files inside it (add, get, save)
    ///
    /// For the typical workflow (one solution, one project):
    ///   CreateSolution() returns an IXaeContext already pointing at project 1.
    ///   You rarely need IXaeTcProjectManager directly.
    ///
    /// For multi-project solutions:
    ///   Use AddProject() to add additional projects.
    ///   Use GetSysManager(index) or GetSysManagerByName() to switch between them.
    /// </summary>
    public interface IXaeTcProjectManager
    {
        /// <summary>Number of TwinCAT projects in the open solution.</summary>
        int ProjectCount { get; }

        /// <summary>
        /// Adds a new TwinCAT project to the open solution using the
        /// standard Beckhoff project template.
        /// </summary>
        /// <param name="projectName">
        /// Name of the new project as it will appear in Solution Explorer.
        /// Also used as the .tsproj filename.
        /// </param>
        /// <param name="projectDirectory">
        /// Folder for the .tsproj file.
        /// Leave empty to use the default location (a subfolder named projectName
        /// inside the solution folder, matching standard VS convention).
        /// </param>
        /// <returns>The ITcSysManager18 for the newly added project.</returns>
        ITcSysManager18 AddProject(string projectName, string projectDirectory = "");

        /// <summary>
        /// Gets the system manager for the project at the given 1-based index.
        /// Waits until the project is fully loaded before returning.
        /// Use index 1 for the typical single-project solution.
        /// </summary>
        ITcSysManager18 GetSysManager(int projectIndex = 1);

        /// <summary>
        /// Gets the system manager for the project with the given name.
        /// The name must match exactly as shown in Solution Explorer.
        /// Waits until the project is fully loaded before returning.
        /// </summary>
        ITcSysManager18 GetSysManagerByName(string projectName);

        /// <summary>Saves all projects in the solution.</summary>
        void SaveAll();
    }


    // =========================================================================
    // IXaeBuildManager - Solution-level IDE build operations
    // =========================================================================

    /// <summary>
    /// Controls Visual Studio solution-level build operations and provides
    /// access to structured build output.
    ///
    /// BEGINNER NOTE - IXaeBuildManager vs PlcBuildManager:
    ///
    ///   IXaeBuildManager (IDE)           PlcBuildManager (headless)
    ///   ──────────────────────────────   ──────────────────────────
    ///   Builds all projects in solution  Builds one PLC project at a time
    ///   Uses VS SolutionBuild object     Uses ConsumeXml() on tree nodes
    ///   Returns structured error list    Returns raw error string
    ///   Requires IDE running             Fully headless, no GUI needed
    ///
    /// For CI/CD pipelines that only compile and deploy, PlcBuildManager is
    /// lighter. For workflows that inspect or report on build output,
    /// IXaeBuildManager provides structured access to each error and warning.
    /// </summary>
    public interface IXaeBuildManager
    {
        /// <summary>True if the last build completed with no errors.</summary>
        bool LastBuildSucceeded { get; }

        /// <summary>
        /// Builds all projects in the solution using VS SolutionBuild.
        /// Waits for completion before returning.
        /// </summary>
        /// <returns>Number of build errors. 0 means success.</returns>
        int BuildSolution();

        /// <summary>
        /// Checks all objects in a specific PLC project by name using
        /// ITcPlcIECProject7.CheckAllObjects(). Includes objects that are
        /// not yet instantiated — useful when creating libraries.
        /// Call GetErrors() afterwards to retrieve structured error details.
        /// </summary>
        /// <param name="projectName">
        /// PLC project name as shown in Solution Explorer.
        /// </param>
        /// <returns>True if no errors, false if compile errors exist.</returns>
        bool BuildProject(string projectName);

        /// <summary>Cleans all generated build output in the solution.</summary>
        void CleanSolution();

        /// <summary>Best-effort clear of the IDE Error List.</summary>
        void ClearErrors();

        /// <summary>
        /// Returns errors whose FileName contains the given substring.
        /// Use this to isolate errors from a specific POU after a build.
        /// </summary>
        IdeErrorItem[] GetErrorsFor(string fileNameSubstring);

        /// <summary>
        /// Returns all compile errors and warnings from the IDE Error List.
        ///
        /// NOTE: TwinCAT PLC compile errors are reported at warning level
        /// (vsBuildErrorLevelMedium) in the Visual Studio Error List, not at
        /// error level as you might expect. Both levels are therefore included
        /// so that all compile errors are captured regardless of classification.
        ///
        /// Call after BuildSolution() or BuildProject() to inspect failures.
        /// </summary>
        IdeErrorItem[] GetErrors();

        /// <summary>
        /// Returns informational message items from the IDE Error List
        /// (vsBuildErrorLevelLow). These do not indicate build failures.
        /// </summary>
        IdeErrorItem[] GetWarnings();
    }


    // =========================================================================
    // IdeErrorItem - Plain model for one IDE Error List entry
    // =========================================================================

    /// <summary>
    /// An immutable copy of one item from the Visual Studio Error List.
    ///
    /// BEGINNER NOTE - Why copy instead of using EnvDTE.ErrorItem directly?
    /// EnvDTE.ErrorItem is a live COM object valid only while the IDE holds
    /// that state. Copying the data into this plain class means you can:
    ///   - Store errors for later inspection after the build window changes
    ///   - Pass them freely between methods without COM lifetime concerns
    ///   - Log them after the IDE has closed
    ///   - Write tests against error-handling code without a real IDE
    ///
    /// 'init' (C# 9+): properties can only be set during object initialisation.
    /// The object is immutable after construction.
    /// </summary>
    public sealed class IdeErrorItem
    {
        /// <summary>"Error" or "Warning".</summary>
        public string Severity { get; init; }

        /// <summary>The full message text.</summary>
        public string Description { get; init; }

        /// <summary>Source file containing the issue.</summary>
        public string FileName { get; init; }

        /// <summary>Line number in the source file.</summary>
        public int Line { get; init; }

        /// <summary>Column number in the source file.</summary>
        public int Column { get; init; }

        /// <summary>Project the file belongs to.</summary>
        public string Project { get; init; }

        /// <summary>
        /// Compiler error code, e.g. "C0032".
        /// Empty if the build system did not assign one.
        /// </summary>
        public string ErrorCode { get; init; }

        /// <summary>
        /// Formats as a single readable line.
        ///
        /// Examples:
        ///   With location:  Error - MAIN.TcPOU (Impl)(1,1) in Plc.plcproj: Identifier 'Counter' not defined
        ///   Without location (e.g. license error): Error - No license found
        ///
        /// NOTE: FileName, Line, Column, and Project are not always populated.
        /// General TwinCAT messages such as license errors are not linked to a
        /// specific file or line number.
        /// </summary>
        public override string ToString()
        {
            // Build location string only if file information is available.
            bool hasLocation = !string.IsNullOrEmpty(FileName) || Line > 0;
            bool hasProject = !string.IsNullOrEmpty(Project);

            string errorCode = string.IsNullOrEmpty(ErrorCode) ? "" : $" {ErrorCode}";

            if (hasLocation && hasProject)
                return $"{Severity}{errorCode} - {FileName}({Line},{Column}) in {Project}: {Description}";

            if (hasLocation)
                return $"{Severity}{errorCode} - {FileName}({Line},{Column}): {Description}";

            if (hasProject)
                return $"{Severity}{errorCode} - {Project}: {Description}";

            return $"{Severity}{errorCode} - {Description}";
        }
    }
}