// =============================================================================
// XaeSolutionManager.cs - Solution Management for TcXaeShell
// =============================================================================
// Implements IXaeSolutionManager by delegating to XaeContext.
//
// SOLID PRINCIPLE: Single Responsibility Principle (SRP)
// XaeSolutionManager has one job: solution file lifecycle operations.
// It delegates the actual COM work to XaeContext, which owns the DTE reference.
//
// SOLID PRINCIPLE: Dependency Inversion Principle (DIP)
// XaeSolutionManager receives IXaeContext — it does not create the DTE itself.
// This means the same XaeContext (and its underlying DTE connection) can be
// shared with PlcManager, LibraryManager, SystemManager, and so on.
//
// BEGINNER NOTE - Delegation vs Inheritance:
// XaeSolutionManager does not inherit from XaeContext. It HOLDS a reference
// to an IXaeContext and calls methods on it. This is called composition or
// delegation. It is preferred over inheritance when you want to add behaviour
// around an existing object without changing that object's class hierarchy.
//
// Compare:
//   Inheritance:  XaeSolutionManager : XaeContext   ← "is a" XaeContext
//   Composition:  XaeSolutionManager has IXaeContext ← "uses a" XaeContext
//
// Composition is more flexible because XaeSolutionManager works with ANY
// IXaeContext implementation, including mock implementations for testing.
// =============================================================================

using System;
using System.IO;
using EnvDTE;
using TCatSysManagerLib;   // ITcSysManager18

namespace TcAutomationInterface.VisualStudio
{
    /// <summary>
    /// Manages the Visual Studio solution (.sln) lifecycle: create, open,
    /// save, and close. Works with the TcXaeShell IDE via an IXaeContext.
    ///
    /// Example — create a new solution:
    ///   using var ctx = XaeContext.Launch();
    ///   using (ComMessageFilter.Register())
    ///   {
    ///       var solutionManager = new XaeSolutionManager(ctx);
    ///       solutionManager.CreateSolution(@"C:\Projects", "MyMachine");
    ///
    ///       // ctx.SysManager is now ready — add PLCs, I/O, routes etc.
    ///       var plcManager = new PlcManager(ctx);
    ///       plcManager.AddPlcProject("MyController");
    ///
    ///       solutionManager.SaveSolution();
    ///   }
    ///
    /// Example — open an existing solution:
    ///   using var ctx = XaeContext.AttachOrLaunch();
    ///   using (ComMessageFilter.Register())
    ///   {
    ///       var solutionManager = new XaeSolutionManager(ctx);
    ///       solutionManager.OpenSolution(@"C:\Projects\MyMachine\MyMachine.sln");
    ///   }
    /// </summary>
    public class XaeSolutionManager : IXaeSolutionManager
    {
        // -----------------------------------------------------------------------
        // The context is stored as IXaeContext (the interface), not XaeContext
        // (the concrete class). This means XaeSolutionManager works with any
        // implementation of IXaeContext — real or mock.
        // -----------------------------------------------------------------------
        private readonly IXaeContext _context;

        /// <summary>
        /// Creates a new solution manager using the given IDE context.
        /// The context must already have a DTE connection established via
        /// XaeContext.Launch(), XaeContext.Attach(), or XaeContext.AttachOrLaunch().
        /// </summary>
        public XaeSolutionManager(IXaeContext context)
        {
            _context = context ?? throw new ArgumentNullException(nameof(context),
                "IXaeContext cannot be null. Create one with XaeContext.Launch().");
        }

        // -----------------------------------------------------------------------
        // IXaeSolutionManager implementation
        // -----------------------------------------------------------------------

        /// <inheritdoc/>
        public bool IsSolutionOpen => _context.Dte.Solution.IsOpen;

        /// <inheritdoc/>
        public string SolutionPath
            => _context.Dte.Solution.IsOpen ? _context.Dte.Solution.FullName : string.Empty;

        /// <inheritdoc/>
        /// <remarks>
        /// Delegates to XaeContext.CreateSolution() which handles:
        ///   - Creating directory structure
        ///   - Solution.Create() + Solution.AddFromTemplate()
        ///   - Waiting for async project load
        ///   - Saving the .sln to disk
        /// After this returns, ctx.SysManager is ready to use.
        /// </remarks>
        public IXaeContext CreateSolution(string solutionDirectory, string solutionName,
            bool deleteIfExists = false)
        {
            ValidateNotEmpty(solutionDirectory, nameof(solutionDirectory));
            ValidateNotEmpty(solutionName, nameof(solutionName));

            string solutionFolder = Path.Combine(solutionDirectory, solutionName);
            string expectedSlnPath = Path.Combine(solutionFolder, $"{solutionName}.sln");

            if (File.Exists(expectedSlnPath))
            {
                if (!deleteIfExists)
                    throw new InvalidOperationException(
                        $"A solution already exists at: {expectedSlnPath}\n" +
                        $"Pass deleteIfExists: true to overwrite it, or choose a " +
                        $"different name or directory.");

                // Close the solution if it is currently open in the IDE
                // before deleting the files — otherwise VS holds file locks.
                if (_context.Dte.Solution.IsOpen)
                {
                    ((XaeContext)_context).CloseSolution(saveFirst: false);
                    // Brief pause to let the IDE settle after closing
                    System.Threading.Thread.Sleep(1000);
                }

                // Delete the entire solution folder and recreate it below.
                Directory.Delete(solutionFolder, recursive: true);
            }

            // Delegate all COM work to the context.
            ((XaeContext)_context).CreateSolution(solutionDirectory, solutionName);

            return _context;
        }

        /// <inheritdoc/>
        /// <remarks>
        /// Delegates to XaeContext.OpenSolution() which handles:
        ///   - Solution.Open()
        ///   - Waiting for async project load (DteProjectLoader pattern)
        ///   - Setting ctx.SysManager to the loaded project's system manager
        /// </remarks>
        public IXaeContext OpenSolution(string solutionPath)
        {
            ValidateNotEmpty(solutionPath, nameof(solutionPath));

            if (!File.Exists(solutionPath))
                throw new FileNotFoundException(
                    $"Solution file not found: {solutionPath}");

            if (!solutionPath.EndsWith(".sln", StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException(
                    $"Expected a .sln file but received: {solutionPath}\n" +
                    $"Pass the full path to the solution file, not the project folder.");

            ((XaeContext)_context).OpenSolution(solutionPath);

            return _context;
        }

        /// <inheritdoc/>
        public void SaveSolution()
        {
            ThrowIfNoSolutionOpen();
            ((XaeContext)_context).SaveSolution();
        }

        /// <inheritdoc/>
        public void SaveSolutionAs(string solutionPath)
        {
            ValidateNotEmpty(solutionPath, nameof(solutionPath));
            ThrowIfNoSolutionOpen();

            // Ensure the destination directory exists before saving.
            string directory = Path.GetDirectoryName(solutionPath);
            if (!string.IsNullOrEmpty(directory))
                Directory.CreateDirectory(directory);

            ((XaeContext)_context).SaveSolutionAs(solutionPath);
        }

        /// <inheritdoc/>
        public void CloseSolution(bool saveFirst = true)
        {
            ThrowIfNoSolutionOpen();
            ((XaeContext)_context).CloseSolution(saveFirst);
        }

        // -----------------------------------------------------------------------
        // Private helpers
        // -----------------------------------------------------------------------

        private void ThrowIfNoSolutionOpen()
        {
            if (!IsSolutionOpen)
                throw new InvalidOperationException(
                    "No solution is currently open. " +
                    "Call CreateSolution() or OpenSolution() first.");
        }

        private static void ValidateNotEmpty(string value, string paramName)
        {
            if (string.IsNullOrWhiteSpace(value))
                throw new ArgumentException($"'{paramName}' cannot be empty.", paramName);
        }
    }
}