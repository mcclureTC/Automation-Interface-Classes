// =============================================================================
// ActiveObject.cs - Replacement for Marshal.GetActiveObject
// =============================================================================
// Marshal.GetActiveObject() was removed in .NET Core / .NET 5+.
// It only exists in .NET Framework 4.x.
//
// This class replicates its behaviour using P/Invoke (direct calls into
// native Windows DLLs), which works on all .NET versions.
//
// BEGINNER NOTE - What is the Running Object Table (ROT)?
// Windows keeps a system-wide registry of currently running COM objects.
// When TcXaeShell starts, it registers itself there under its CLSID.
// GetInstance<T>() looks up that entry and returns a reference to the
// already-running instance rather than launching a new one.
//
// BEGINNER NOTE - What is P/Invoke?
// P/Invoke (Platform Invocation Services) lets C# call functions that live
// in native Windows DLLs. The [DllImport] attribute tells the runtime
// where to find the function and how to convert parameters between
// managed C# types and native C types.
// =============================================================================

using System;
using System.Runtime.InteropServices;
using System.Security;

namespace TcAutomationInterface.VisualStudio
{
    /// <summary>
    /// Retrieves a running COM instance from the Windows Running Object Table.
    /// Replaces <c>Marshal.GetActiveObject()</c> which was removed in .NET 5+.
    /// </summary>
    internal static class ActiveObject
    {
        // -----------------------------------------------------------------------
        // P/Invoke declarations
        //
        // CLSIDFromProgID  — converts "TcXaeShell.DTE.17.0" to a CLSID Guid
        // GetActiveObject  — looks up that CLSID in the ROT and returns the
        //                    live COM instance registered there
        //
        // PreserveSig = false: if the native function returns a failed HRESULT,
        // throw a COMException automatically instead of returning the error code.
        // -----------------------------------------------------------------------

        [DllImport("ole32.dll", PreserveSig = false)]
        [SuppressUnmanagedCodeSecurity]
        private static extern void CLSIDFromProgID(
            [MarshalAs(UnmanagedType.LPWStr)] string progId,
            out Guid clsid);

        [DllImport("oleaut32.dll", PreserveSig = false)]
        [SuppressUnmanagedCodeSecurity]
        private static extern void GetActiveObject(
            ref Guid rclsid,
            IntPtr reserved,
            [MarshalAs(UnmanagedType.Interface)] out object instance);

        // -----------------------------------------------------------------------
        // Public API
        // -----------------------------------------------------------------------

        /// <summary>
        /// Returns the currently running COM instance for the given ProgID,
        /// cast to <typeparamref name="T"/>.
        ///
        /// Throws <see cref="COMException"/> (MK_E_UNAVAILABLE) if no instance
        /// of the given ProgID is currently running.
        /// Call <see cref="IsRunning"/> first if you want to avoid the exception.
        /// </summary>
        /// <typeparam name="T">The COM interface type to cast the result to.</typeparam>
        /// <param name="progId">
        /// The ProgID of the running COM server, e.g. "TcXaeShell.DTE.17.0"
        /// </param>
        public static T GetInstance<T>(string progId) where T : class
        {
            if (string.IsNullOrWhiteSpace(progId))
                throw new ArgumentException("ProgID cannot be empty.", nameof(progId));

            // Step 1: Convert the human-readable ProgID to an internal CLSID Guid.
            CLSIDFromProgID(progId, out Guid clsid);

            // Step 2: Look up that CLSID in the Running Object Table.
            // Throws COMException if no instance is registered.
            GetActiveObject(ref clsid, IntPtr.Zero, out object instance);

            // Step 3: Cast to the requested interface type.
            if (instance is not T result)
                throw new InvalidCastException(
                    $"The running instance of '{progId}' could not be cast to {typeof(T).Name}.");

            return result;
        }

        /// <summary>
        /// Returns true if a COM instance for the given ProgID is currently running.
        /// Use this to check before calling <see cref="GetInstance{T}"/> to avoid
        /// handling a COMException for the ordinary "not running yet" case.
        /// </summary>
        public static bool IsRunning(string progId)
        {
            try
            {
                CLSIDFromProgID(progId, out Guid clsid);
                GetActiveObject(ref clsid, IntPtr.Zero, out _);
                return true;
            }
            catch (COMException)
            {
                return false;
            }
        }
    }
}