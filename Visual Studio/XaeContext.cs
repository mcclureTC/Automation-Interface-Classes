// =============================================================================
// XaeContext.cs - IDE Connection Context
// =============================================================================
// XaeContext is the IDE equivalent of TcContext (Core/TcContext.cs).
//
// COMPARISON:
//
//   TcContext                        XaeContext
//   ──────────────────────────────   ──────────────────────────────
//   Wraps ITcSysManagerRM            Wraps DTE (EnvDTE)
//   Created via factory methods      Created via factory methods
//   OpenConfiguration(.tsproj)       OpenSolution(.sln)
//   SaveConfiguration(.tsproj)       SaveSolution / SaveSolutionAs
//   Single project always            Supports multiple projects
//   No UI                            Has IDE window
//   No [STAThread] needed            [STAThread] required on calling thread
//   No ComMessageFilter needed       ComMessageFilter strongly recommended
//
// SOLID PRINCIPLE: Single Responsibility Principle (SRP)
// XaeContext has one job: manage the lifetime of the DTE connection and
// expose the ITcSysManager18 for the active project. It does not know
// about PLCs, I/O, or routes — those are handled by the manager classes.
//
// SOLID PRINCIPLE: Open/Closed Principle (OCP)
// Factory methods (Launch, Attach, AttachOrLaunch) can be added without
// changing the class internals or the IXaeContext interface.
//
// SOLID PRINCIPLE: Dependency Inversion Principle (DIP)
// Manager classes receive IXaeContext (or ITwinCATManager) rather than
// creating their own DTE connection. This means:
//   - One XaeContext is shared across all managers
//   - Managers work identically whether given a TcContext or XaeContext
//   - The connection strategy is decided at the call site, not inside managers
// =============================================================================

using System;
using System.IO;
using System.Runtime.InteropServices;
using EnvDTE;
using EnvDTE80;
using TCatSysManagerLib;   // ITcSysManager18
using TcAutomationInterface.Core;

namespace TcAutomationInterface.VisualStudio
{
    /// <summary>
    /// Holds the TcXaeShell IDE connection, the active VS Project, and the
    /// ITcSysManager18 for the active TwinCAT project.
    ///
    /// Create one XaeContext per session and share it with all manager classes.
    /// Always use inside a 'using' block or call Dispose() when finished.
    ///
    /// Usage — create a new solution:
    ///   using var ctx = XaeContext.Launch();
    ///   ctx.CreateSolution(@"C:\Projects", "MyMachine");
    ///   var plcManager = new PlcManager(ctx);
    ///   plcManager.AddPlcProject("MyController");
    ///
    /// Usage — open an existing solution:
    ///   using var ctx = XaeContext.Launch();
    ///   ctx.OpenSolution(@"C:\Projects\MyMachine\MyMachine.sln");
    ///   var sysManager = ctx.SysManager;
    /// </summary>
    public sealed class XaeContext : IXaeContext
    {
        // -----------------------------------------------------------------------
        // Constants
        // -----------------------------------------------------------------------

        private const string ProgId = "TcXaeShell.DTE.17.0";

        /// <summary>
        /// Standard Beckhoff TwinCAT project template path.
        /// Used by CreateSolution() when adding the first project to a new solution.
        /// </summary>
        public const string ProjectTemplatePath =
            @"C:\Program Files (x86)\Beckhoff\TwinCAT\3.1\Components\Base\PrjTemplate\TwinCAT Project.tsproj";

        // -----------------------------------------------------------------------
        // Private fields
        // -----------------------------------------------------------------------

        private DTE _dte;
        private DTE2 _dte2;   // EnvDTE80 — provides ToolWindows access
        private Project _activeProject;
        private ITcSysManager18 _sysManager;
        private bool _disposed;
        private bool _isOpen;

        // Polling settings for waiting on async project load
        private readonly TimeSpan _loadTimeout = TimeSpan.FromSeconds(15);
        private readonly TimeSpan _loadPollInterval = TimeSpan.FromMilliseconds(200);

        // -----------------------------------------------------------------------
        // Private constructor — force use of factory methods
        // -----------------------------------------------------------------------

        private XaeContext(DTE dte)
        {
            _dte = dte ?? throw new ArgumentNullException(nameof(dte));

            // QueryInterface — DTE2 extends DTE and is always supported by
            // TcXaeShell.DTE.17.0. Gives access to ToolWindows and ErrorList.
            _dte2 = (DTE2)_dte;
        }

        // -----------------------------------------------------------------------
        // Factory methods
        //
        // BEGINNER NOTE - Why factory methods instead of constructors?
        // A constructor can only be named after the class. Factory methods
        // have descriptive names (Launch, Attach, AttachOrLaunch) that make
        // the calling code self-documenting:
        //
        //   new XaeContext()              ← unclear: does it launch or attach?
        //   XaeContext.Launch()           ← obvious: always launches a new shell
        //   XaeContext.Attach()           ← obvious: attaches to running shell
        //   XaeContext.AttachOrLaunch()   ← obvious: attach if running, else launch
        // -----------------------------------------------------------------------

        /// <summary>
        /// Launches a new TcXaeShell instance.
        /// </summary>
        /// <param name="showWindow">
        /// Whether to make the IDE window visible immediately.
        /// Pass false for background/CI scenarios.
        /// </param>
        public static XaeContext Launch(bool showWindow = true)
        {
            var shellType = Type.GetTypeFromProgID(ProgId)
                ?? throw new InvalidOperationException(
                    $"'{ProgId}' is not registered.\n" +
                    $"Check that TwinCAT XAE (64-bit, VS2022 shell) is installed.");

            var dte = (DTE)Activator.CreateInstance(shellType);
            dte.SuppressUI = !showWindow;
            dte.UserControl = false;

            if (showWindow)
                dte.MainWindow.Visible = true;

            return new XaeContext(dte);
        }

        /// <summary>
        /// Attaches to an already-running TcXaeShell instance.
        /// Throws InvalidOperationException if no instance is running.
        /// </summary>
        public static XaeContext Attach()
        {
            if (!ActiveObject.IsRunning(ProgId))
                throw new InvalidOperationException(
                    $"No running instance of '{ProgId}' was found.\n" +
                    $"Start TcXaeShell first, or use XaeContext.Launch() instead.");

            var dte = ActiveObject.GetInstance<DTE>(ProgId);
            return new XaeContext(dte);
        }

        /// <summary>
        /// Attaches to a running TcXaeShell instance if one exists,
        /// otherwise launches a new one.
        /// This is the safest option when the shell state is unknown.
        /// </summary>
        public static XaeContext AttachOrLaunch(bool showWindow = true)
        {
            return ActiveObject.IsRunning(ProgId)
                ? Attach()
                : Launch(showWindow);
        }

        // -----------------------------------------------------------------------
        // IXaeContext — IDE-specific members
        // -----------------------------------------------------------------------

        /// <inheritdoc/>
        public DTE Dte
        {
            get
            {
                ThrowIfDisposed();
                return _dte;
            }
        }

        /// <summary>
        /// The EnvDTE80.DTE2 interface — extends DTE with ToolWindows access.
        /// Use this to reach the Error List, Output window, and other tool windows.
        ///
        /// BEGINNER NOTE - Why DTE2 instead of DTE?
        /// DTE is the original Visual Studio automation interface (EnvDTE).
        /// DTE2 (EnvDTE80) is an extended version that adds ToolWindows,
        /// which is needed to read the Error List after a build.
        /// The underlying COM object is the same — DTE2 is obtained via
        /// QueryInterface from DTE and always succeeds for TcXaeShell.DTE.17.0.
        /// </summary>
        public DTE2 Dte2
        {
            get
            {
                ThrowIfDisposed();
                return _dte2;
            }
        }

        /// <inheritdoc/>
        public Project ActiveProject
        {
            get
            {
                ThrowIfDisposed();
                return _activeProject;
            }
        }

        /// <inheritdoc/>
        public void SetActiveProject(int projectIndex)
        {
            ThrowIfDisposed();
            _activeProject = WaitForProject(projectIndex);
            _sysManager = WaitForSysManager(_activeProject);
        }

        /// <inheritdoc/>
        public void SetActiveProjectByName(string projectName)
        {
            ThrowIfDisposed();

            // Search through all projects for a name match.
            // Projects collection is 1-based.
            for (int i = 1; i <= _dte.Solution.Projects.Count; i++)
            {
                var candidate = _dte.Solution.Projects.Item(i);
                if (string.Equals(candidate.Name, projectName, StringComparison.OrdinalIgnoreCase))
                {
                    _activeProject = candidate;
                    _sysManager = WaitForSysManager(_activeProject);
                    return;
                }
            }

            throw new InvalidOperationException(
                $"No project named '{projectName}' was found in the solution.\n" +
                $"Check Solution Explorer for the exact project name.");
        }

        // -----------------------------------------------------------------------
        // ITwinCATManager — shared contract members
        // -----------------------------------------------------------------------

        /// <inheritdoc/>
        public bool IsOpen => _isOpen;

        /// <inheritdoc/>
        public ITcSysManager18 SysManager
        {
            get
            {
                ThrowIfDisposed();

                if (_sysManager == null)
                    throw new InvalidOperationException(
                        "No project is active. Call CreateSolution() or OpenSolution() first.");

                return _sysManager;
            }
        }

        // -----------------------------------------------------------------------
        // Solution management
        // These methods are on XaeContext directly (not a separate class) because
        // they affect the core state: which project is active and what SysManager
        // points to. They mirror OpenConfiguration/SaveConfiguration on TcContext.
        // -----------------------------------------------------------------------

        /// <summary>
        /// Creates a new solution at the given location and adds a TwinCAT
        /// project from the standard Beckhoff template.
        ///
        /// After this call:
        ///   - A .sln file exists at solutionDirectory\solutionName\solutionName.sln
        ///   - A .tsproj exists at solutionDirectory\solutionName\solutionName\solutionName.tsproj
        ///   - SysManager and ActiveProject are set and ready to use
        /// </summary>
        public void CreateSolution(string solutionDirectory, string solutionName)
        {
            ThrowIfDisposed();

            if (string.IsNullOrWhiteSpace(solutionDirectory))
                throw new ArgumentException("Solution directory cannot be empty.", nameof(solutionDirectory));
            if (string.IsNullOrWhiteSpace(solutionName))
                throw new ArgumentException("Solution name cannot be empty.", nameof(solutionName));
            if (!File.Exists(ProjectTemplatePath))
                throw new FileNotFoundException(
                    $"TwinCAT project template not found: {ProjectTemplatePath}\n" +
                    $"Check that TwinCAT 3.1 is installed at the expected location.");

            // The solution lives in a subfolder named after the solution.
            // e.g. solutionDirectory = @"C:\Projects"
            //      solutionName      = "MyMachine"
            //      solution folder   = @"C:\Projects\MyMachine"
            string solutionFolder = Path.Combine(solutionDirectory, solutionName);
            Directory.CreateDirectory(solutionFolder);

            // Step 1: Create the empty .sln container.
            // Solution.Create() creates the .sln file but does NOT add any projects.
            _dte.Solution.Create(solutionFolder, solutionName);

            // Step 2: Add a TwinCAT project from the Beckhoff template.
            // AddFromTemplate() copies the template .tsproj to a subfolder
            // and registers it in the .sln.
            //
            // Parameters:
            //   templatePath  = source .tsproj template
            //   destination   = folder where the project files will be created
            //   projectName   = used for both the subfolder name and .tsproj filename
            //   exclusive     = false means add to the current solution
            string projectFolder = Path.Combine(solutionFolder, solutionName);
            Directory.CreateDirectory(projectFolder);

            Project project = _dte.Solution.AddFromTemplate(
                ProjectTemplatePath,
                projectFolder,
                solutionName,
                false);

            // AddFromTemplate can return null if VS deferred loading.
            // WaitForProject handles this by polling until the project appears.
            _activeProject = project ?? WaitForProject(1);
            _sysManager = WaitForSysManager(_activeProject);

            // Step 3: Save the solution so the .sln file is written to disk.
            _dte.Solution.SaveAs(Path.Combine(solutionFolder, $"{solutionName}.sln"));

            _isOpen = true;
        }

        /// <summary>
        /// Opens an existing .sln file and waits until all TwinCAT projects
        /// inside it are fully loaded.
        /// </summary>
        public void OpenSolution(string solutionPath)
        {
            ThrowIfDisposed();

            if (!File.Exists(solutionPath))
                throw new FileNotFoundException($"Solution file not found: {solutionPath}");

            _dte.Solution.Open(solutionPath);

            // VS loads projects asynchronously — poll until the first project
            // is available and its system manager is initialised.
            _activeProject = WaitForProject(1);
            _sysManager = WaitForSysManager(_activeProject);
            _isOpen = true;
        }

        /// <summary>
        /// Saves the currently open solution to its existing location.
        /// </summary>
        public void SaveSolution()
        {
            ThrowIfDisposed();
            _dte.Solution.SaveAs(_dte.Solution.FullName);
        }

        /// <summary>
        /// Saves the currently open solution to a new location.
        /// </summary>
        public void SaveSolutionAs(string solutionPath)
        {
            ThrowIfDisposed();
            _dte.Solution.SaveAs(solutionPath);
        }

        /// <summary>
        /// Closes the currently open solution.
        /// </summary>
        public void CloseSolution(bool saveFirst = true)
        {
            ThrowIfDisposed();
            _dte.Solution.Close(SaveFirst: saveFirst);
            _activeProject = null;
            _sysManager = null;
            _isOpen = false;
        }

        /// <summary>
        /// Returns the last error messages from the active project's system manager.
        /// </summary>
        public string GetLastErrors()
        {
            ThrowIfDisposed();
            return _sysManager?.GetLastErrorMessages() ?? string.Empty;
        }

        /// <summary>
        /// Closes the TcXaeShell instance.
        /// </summary>
        public void Quit(bool saveAll = true)
        {
            ThrowIfDisposed();

            if (saveAll && _dte.Solution.IsOpen)
                _dte.Solution.SaveAs(_dte.Solution.FullName);

            _dte.Quit();
        }

        // -----------------------------------------------------------------------
        // IDisposable
        //
        // BEGINNER NOTE - COM object release order matters:
        // Release in reverse order of acquisition:
        //   _sysManager    was obtained from _activeProject
        //   _activeProject was obtained from _dte.Solution
        //   _dte           is the root — release last
        //
        // Do NOT call _dte.Quit() here — Dispose() only releases our reference.
        // The shell keeps running unless Quit() is called explicitly.
        // -----------------------------------------------------------------------

        /// <inheritdoc/>
        public void Dispose()
        {
            if (!_disposed)
            {
                if (_sysManager != null)
                {
                    Marshal.ReleaseComObject(_sysManager);
                    _sysManager = null;
                }

                if (_activeProject != null)
                {
                    Marshal.ReleaseComObject(_activeProject);
                    _activeProject = null;
                }

                // Release DTE2 before DTE — DTE2 was obtained from DTE via
                // QueryInterface so it must be released first.
                if (_dte2 != null)
                {
                    Marshal.ReleaseComObject(_dte2);
                    _dte2 = null;
                }

                if (_dte != null)
                {
                    Marshal.ReleaseComObject(_dte);
                    _dte = null;
                }

                _isOpen = false;
                _disposed = true;
            }
        }

        // -----------------------------------------------------------------------
        // Private helpers — async project load polling
        // -----------------------------------------------------------------------

        /// <summary>
        /// Polls until the project at the given 1-based index appears in the
        /// solution's Projects collection. Returns it when ready.
        /// </summary>
        private Project WaitForProject(int projectIndex)
        {
            var deadline = DateTime.Now + _loadTimeout;

            while (DateTime.Now < deadline)
            {
                try
                {
                    if (_dte.Solution.Projects.Count >= projectIndex)
                    {
                        var candidate = _dte.Solution.Projects.Item(projectIndex);
                        if (candidate != null)
                            return candidate;
                    }
                }
                catch (COMException)
                {
                    // Project collection not ready yet — retry after poll interval.
                }

                System.Threading.Thread.Sleep(_loadPollInterval);
            }

            throw new TimeoutException(
                $"Timed out after {_loadTimeout.TotalSeconds}s waiting for project " +
                $"index {projectIndex} to appear in the solution.\n" +
                $"Check that the solution contains a TwinCAT project at that index.");
        }

        /// <summary>
        /// Polls until project.Object is non-null and castable to ITcSysManager18.
        /// VS populates project.Object asynchronously after the project appears
        /// in the Projects collection.
        /// </summary>
        private ITcSysManager18 WaitForSysManager(Project project)
        {
            var deadline = DateTime.Now + _loadTimeout;

            while (DateTime.Now < deadline)
            {
                try
                {
                    // project.Object returns the COM object as 'object'.
                    // We cast to the base ITcSysManager first (QueryInterface),
                    // then let TcContext perform the QueryInterface to ITcSysManager18
                    // internally. Splitting it this way means WaitForSysManager
                    // succeeds as soon as ANY version of the system manager is ready,
                    // and the version requirement is enforced in one place (TcContext).
                    if (project.Object is ITcSysManager baseSysManager)
                    {
                        // Perform the QueryInterface to ITcSysManager18 here so
                        // XaeContext._sysManager is typed correctly for its own use.
                        if (baseSysManager is ITcSysManager18 sysManager18)
                            return sysManager18;
                    }
                }
                catch (COMException)
                {
                    // Object not ready yet — retry after poll interval.
                }

                System.Threading.Thread.Sleep(_loadPollInterval);
            }

            throw new TimeoutException(
                $"Timed out after {_loadTimeout.TotalSeconds}s waiting for the " +
                $"TwinCAT system manager to initialise for project '{project.Name}'.\n" +
                $"Ensure TcXaeShell.DTE.17.0 (not plain Visual Studio) is being used.");
        }

        private void ThrowIfDisposed()
        {
            if (_disposed)
                throw new ObjectDisposedException(nameof(XaeContext),
                    "This XaeContext has been disposed. Create a new one.");
        }
    }
}