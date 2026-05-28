// =============================================================================
// XaeBuildManager.cs - IDE Build Manager with Structured Error Access
// =============================================================================
// Implements IXaeBuildManager using the DTE2.ToolWindows.ErrorList to provide
// structured access to build errors and warnings after a CheckAllObjects() call.
//
// SOLID PRINCIPLE: Single Responsibility Principle (SRP)
// XaeBuildManager has one job: build operations and error reporting via the IDE.
// It does not manage solutions, projects, or PLC tree operations.
//
// SOLID PRINCIPLE: Dependency Inversion Principle (DIP)
// XaeBuildManager receives IXaeContext — it does not create the DTE connection.
//
// WHY DTE2 AND NOT DTE:
// The ErrorList is exposed via DTE2.ToolWindows.ErrorList (EnvDTE80).
// EnvDTE.DTE does not provide ToolWindows — that was added in EnvDTE80.
// XaeContext obtains DTE2 via QueryInterface from DTE at construction time.
//
// ERROR ACCESS FLOW:
//   1. Call Build() — runs ITcPlcIECProject7.CheckAllObjects()
//   2. Returns false if errors exist
//   3. Call GetErrors() — reads EnvDTE80.ErrorItems from the IDE Error List
//   4. Each IdeErrorItem contains Description, FileName, Line, Column, Project
// =============================================================================

using System;
using System.Collections.Generic;
using EnvDTE80;
using TCatSysManagerLib;
using TcAutomationInterface.Core;
using TcAutomationInterface.PLC;

namespace TcAutomationInterface.VisualStudio
{
    /// <summary>
    /// IDE-based build manager that provides structured access to compile errors
    /// and warnings via the Visual Studio DTE2 ErrorList.
    ///
    /// Example usage:
    ///   using var ctx = XaeContext.Launch();
    ///   using (ComMessageFilter.Register())
    ///   {
    ///       ctx.OpenSolution(@"C:\Projects\MyMachine\MyMachine.sln");
    ///       var buildManager = new XaeBuildManager(ctx);
    ///
    ///       bool success = buildManager.Build("MyController");
    ///       if (!success)
    ///       {
    ///           IdeErrorItem[] errors = buildManager.GetErrors();
    ///           foreach (IdeErrorItem error in errors)
    ///               Console.WriteLine(error);
    ///       }
    ///   }
    /// </summary>
    public class XaeBuildManager : IXaeBuildManager
    {
        private readonly IXaeContext _context;

        // -----------------------------------------------------------------------
        // Tracks whether the last build succeeded.
        // Set by Build() and read by LastBuildSucceeded.
        // -----------------------------------------------------------------------
        private bool _lastBuildSucceeded;

        /// <param name="context">
        /// The shared IDE context. Must be an XaeContext with a solution open.
        /// </param>
        public XaeBuildManager(IXaeContext context)
        {
            _context = context
                ?? throw new ArgumentNullException(nameof(context),
                    "IXaeContext cannot be null.");
        }

        // -----------------------------------------------------------------------
        // IXaeBuildManager implementation
        // -----------------------------------------------------------------------

        /// <inheritdoc/>
        /// <remarks>
        /// IMPORTANT — Instance state: <c>LastBuildSucceeded</c> reflects the result
        /// of the most recent <see cref="BuildProject"/> call on <em>this specific instance</em>.
        /// Creating a new <c>XaeBuildManager</c> resets it to <c>false</c>.
        /// Always call <c>BuildProject</c> and read <c>LastBuildSucceeded</c> on the
        /// same instance — do not create a fresh instance between the two calls.
        /// </remarks>
        public bool LastBuildSucceeded => _lastBuildSucceeded;

        /// <summary>
        /// Checks all objects in the named PLC project using
        /// ITcPlcIECProject7.CheckAllObjects().
        ///
        /// Returns true if all objects compiled without errors.
        /// Returns false if compile errors exist — call GetErrors() afterwards
        /// to retrieve the structured error list from the IDE Error List window.
        /// </summary>
        public bool BuildProject(string projectName)
        {
            // Navigate to the PLC project node and cast to ITcPlcIECProject7.
            // LookupTreeItem uses the standard TIPC path convention.
            string projectPath = $"TIPC^{projectName}^{projectName} Project";
            ITcSmTreeItem projectNode = _context.SysManager.LookupTreeItem(projectPath);

            if (projectNode == null)
                throw new InvalidOperationException(
                    $"PLC project '{projectName}' not found in the tree.\n" +
                    $"Check that the project name matches exactly as shown in Solution Explorer.");

            if (projectNode is not ITcPlcIECProject7 iecProject7)
                throw new InvalidOperationException(
                    $"PLC project '{projectName}' does not support ITcPlcIECProject7.\n" +
                    $"Ensure TwinCAT 3.1 Build 4026 or later is installed.");

            _lastBuildSucceeded = iecProject7.CheckAllObjects();
            return _lastBuildSucceeded;
        }

        /// <summary>
        /// Builds all PLC projects in the solution by iterating the TIPC container.
        /// Returns the total number of build errors across all projects. 0 = success.
        /// </summary>
        public int BuildSolution()
        {
            // Use the DTE SolutionBuild to trigger a full solution build.
            // This is equivalent to pressing F7 in the IDE.
            _context.Dte.Solution.SolutionBuild.Build(WaitForBuildToFinish: true);
            int errors = _context.Dte.Solution.SolutionBuild.LastBuildInfo;
            _lastBuildSucceeded = errors == 0;
            return errors;
        }

        /// <summary>
        /// Cleans the solution build output.
        /// Equivalent to Build → Clean Solution in the IDE.
        /// </summary>
        public void CleanSolution()
        {
            _context.Dte.Solution.SolutionBuild.Clean(WaitForCleanToFinish: true);
        }

        /// <summary>
        /// Returns all error and warning items from the IDE Error List.
        ///
        /// BEGINNER NOTE - Why both High and Medium?
        /// TwinCAT PLC compile errors are reported at vsBuildErrorLevelMedium
        /// (warning level) in the Visual Studio Error List, not at
        /// vsBuildErrorLevelHigh as you might expect. This is TwinCAT-specific
        /// behaviour — both levels are therefore included so that all compile
        /// errors are captured regardless of how TwinCAT classifies them.
        /// </summary>
        public IdeErrorItem[] GetErrors()
        {
            IdeErrorItem[] high = ReadErrorItems(vsBuildErrorLevel.vsBuildErrorLevelHigh);
            IdeErrorItem[] medium = ReadErrorItems(vsBuildErrorLevel.vsBuildErrorLevelMedium);

            // Combine both levels into a single array.
            // BEGINNER NOTE - array concatenation in C#:
            // Arrays have a fixed size so we can't just append — we create a new
            // array large enough for both and copy each into it.
            IdeErrorItem[] combined = new IdeErrorItem[high.Length + medium.Length];
            Array.Copy(high, 0, combined, 0, high.Length);
            Array.Copy(medium, 0, combined, high.Length, medium.Length);
            return combined;
        }

        /// <summary>
        /// Returns only informational message items from the IDE Error List.
        /// These are low-severity items that do not indicate build failures.
        /// </summary>
        public IdeErrorItem[] GetWarnings()
            => ReadErrorItems(vsBuildErrorLevel.vsBuildErrorLevelLow);

        // -----------------------------------------------------------------------
        // Private helpers
        // -----------------------------------------------------------------------

        /// <summary>
        /// Clears all items from the IDE Error List.
        /// Note: The VS Error List has no direct programmatic Clear() method.
        /// This method attempts a best-effort clear via DTE commands.
        /// For precise error checking, use GetErrorsFor() to filter by filename.
        /// </summary>
        public void ClearErrors()
        {
            try
            {
                // Executing the Build.Cancel command resets the error list state
                _context.Dte.ExecuteCommand("Build.Cancel");
            }
            catch
            {
                // Non-critical — best effort
            }
        }

        /// <summary>
        /// Returns errors from the IDE Error List that are associated with
        /// the given filename substring. Useful when you want to check only
        /// the errors from a specific POU after a targeted build.
        /// </summary>
        public IdeErrorItem[] GetErrorsFor(string fileNameSubstring)
        {
            IdeErrorItem[] all = GetErrors();
            var filtered = new System.Collections.Generic.List<IdeErrorItem>();
            foreach (IdeErrorItem item in all)
            {
                if (!string.IsNullOrEmpty(item.FileName) &&
                    item.FileName.IndexOf(fileNameSubstring,
                        StringComparison.OrdinalIgnoreCase) >= 0)
                    filtered.Add(item);
            }
            return filtered.ToArray();
        }
        ///
        /// vsBuildErrorLevel values:
        ///   vsBuildErrorLevelHigh   = standard errors   (red icons)
        ///   vsBuildErrorLevelMedium = TwinCAT PLC errors shown as warnings (yellow icons)
        ///   vsBuildErrorLevelLow    = informational messages (blue icons)
        ///
        /// BEGINNER NOTE - COM collections are 1-based:
        /// COM collections in Visual Studio use 1-based indexing — a legacy
        /// convention from Visual Basic. The loop runs from 1 to Count inclusive,
        /// unlike a C# array or List which starts at index 0.
        /// </summary>
        private IdeErrorItem[] ReadErrorItems(vsBuildErrorLevel level)
        {
            ErrorList errorList = _context.Dte2.ToolWindows.ErrorList;
            ErrorItems errorItems = errorList.ErrorItems;

            var results = new List<IdeErrorItem>();

            for (int i = 1; i <= errorItems.Count; i++)
            {
                ErrorItem item;
                try
                {
                    item = errorItems.Item(i);
                }
                catch (System.Runtime.InteropServices.COMException)
                {
                    continue;
                }

                if (item.ErrorLevel != level)
                    continue;

                string severity = level switch
                {
                    vsBuildErrorLevel.vsBuildErrorLevelHigh => "Error",
                    // TwinCAT reports PLC compile errors at Medium level (warning
                    // icons in the VS Error List) — we relabel them as "Error"
                    // since they prevent a successful build.
                    vsBuildErrorLevel.vsBuildErrorLevelMedium => "Error",
                    vsBuildErrorLevel.vsBuildErrorLevelLow => "Message",
                    _ => "Unknown"
                };

                // BEGINNER NOTE - Why copy into IdeErrorItem?
                // EnvDTE.ErrorItem is a live COM object valid only while the IDE
                // holds that state. Copying the data into a plain C# class means
                // you can store, log, or pass errors freely without worrying about
                // COM object lifetime.
                results.Add(new IdeErrorItem
                {
                    Severity = severity,
                    Description = item.Description,
                    FileName = item.FileName,
                    Line = item.Line,
                    Column = item.Column,
                    Project = item.Project,
                    ErrorCode = "" // EnvDTE.ErrorItem does not expose ErrorCode directly
                });
            }

            return results.ToArray();
        }
    }
}