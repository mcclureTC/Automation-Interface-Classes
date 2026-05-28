// =============================================================================
// TcManagerBase - Abstract Base Class for All Managers
// =============================================================================
// SOLID PRINCIPLE: Don't Repeat Yourself (DRY) + Open/Closed Principle
//
// Every manager needs access to the TcContext and needs to call
// LookupTreeItem(). Rather than copy that code into every class, we put the
// shared logic in one base class.
//
// 'abstract' means you cannot do: new TcManagerBase() - it must be subclassed.
// This enforces that TcManagerBase is only ever used as a foundation, never
// on its own.
//
// BEGINNER NOTE - Inheritance vs Composition:
// We use inheritance here because ALL managers genuinely ARE a kind of
// "thing that talks to TwinCAT via a shared context". If you find yourself
// using inheritance just to reuse a method, prefer composition instead.
// =============================================================================

using System;
using TCatSysManagerLib;   // ITcSmTreeItem, ITcPlcDeclaration, ITcPlcImplementation

namespace TcAutomationInterface.Core
{
    /// <summary>
    /// Abstract base for all TwinCAT Automation Interface manager classes.
    /// Provides shared access to the TcContext and common helper methods.
    /// </summary>
    public abstract class TcManagerBase
    {
        // -----------------------------------------------------------------------
        // 'protected' = visible to this class AND its subclasses, but NOT
        // to outside code. This gives subclasses what they need without
        // exposing internal details publicly.
        // -----------------------------------------------------------------------
        protected readonly TcContext Context;

        /// <summary>
        /// Constructor. All subclasses must provide a TcContext.
        /// </summary>
        /// <param name="context">The shared TwinCAT connection context.</param>
        protected TcManagerBase(TcContext context)
        {
            // Null check - fail fast with a clear message rather than a
            // confusing NullReferenceException later.
            Context = context ?? throw new ArgumentNullException(nameof(context),
                "TcContext cannot be null. Create one with TcContext.CreateHeadless().");
        }

        // -----------------------------------------------------------------------
        // Protected helpers available to all subclasses
        // -----------------------------------------------------------------------

        /// <summary>
        /// Navigates the TwinCAT tree to find a node by its path.
        /// Paths use '^' as separator, e.g. "TIPC^MyPlc^MyPlc Project^POUs"
        ///
        /// Throws a clear exception if the node is not found, rather than
        /// returning null and causing a confusing error later.
        /// </summary>
        protected ITcSmTreeItem Lookup(string path)
        {
            if (!Context.SysManager.TryLookupTreeItem(path, out ITcSmTreeItem item) || item == null)
                throw new InvalidOperationException(
                    $"Tree item not found: '{path}'. " +
                    $"Check that the project is open and the path is correct.");
            return item;
        }

        /// <summary>
        /// Navigates the tree and returns null if not found, instead of throwing.
        /// Use this when a node may legitimately not exist.
        /// </summary>
        protected ITcSmTreeItem TryLookup(string path)
        {
            Context.SysManager.TryLookupTreeItem(path, out ITcSmTreeItem item);
            return item;
        }

        /// <summary>
        /// Builds the standard path to a named PLC container node.
        /// e.g. PlcPath("MyPLC") = "TIPC^MyPLC"
        /// </summary>
        protected static string PlcPath(string plcName)
            => $"TIPC^{plcName}";

        /// <summary>
        /// Builds the path to the PLC project node (the nested project).
        /// e.g. PlcProjectPath("MyPLC") = "TIPC^MyPLC^MyPLC Project"
        /// </summary>
        protected static string PlcProjectPath(string plcName)
            => $"TIPC^{plcName}^{plcName} Project";

        /// <summary>
        /// Builds the path to the POUs folder of a PLC project.
        /// </summary>
        protected static string PlcPouPath(string plcName)
            => $"TIPC^{plcName}^{plcName} Project^POUs";

        /// <summary>
        /// Builds the path to the References folder of a PLC project.
        /// </summary>
        protected static string PlcReferencesPath(string plcName)
            => $"TIPC^{plcName}^{plcName} Project^References";

        /// <summary>
        /// Builds the path to the GVLs folder of a PLC project.
        /// </summary>
        protected static string PlcGvlPath(string plcName)
            => $"TIPC^{plcName}^{plcName} Project^GVLs";

        /// <summary>
        /// Builds the path to the DUTs folder of a PLC project.
        /// </summary>
        protected static string PlcDutPath(string plcName)
            => $"TIPC^{plcName}^{plcName} Project^DUTs";

        /// <summary>
        /// Throws <see cref="ArgumentException"/> if the value is null, empty,
        /// or whitespace. Used to guard public method parameters.
        /// </summary>
        protected static void ValidateNotEmpty(string value, string paramName)
        {
            if (string.IsNullOrWhiteSpace(value))
                throw new ArgumentException(
                    $"'{paramName}' cannot be null or empty.", paramName);
        }
    }
}