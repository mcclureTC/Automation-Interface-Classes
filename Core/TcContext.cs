// =============================================================================
// TcContext - Shared Connection Context
// =============================================================================
// SOLID PRINCIPLE: Single Responsibility Principle (SRP)
//
// TcContext has ONE job: hold the ITcSysManager18 instance and manage
// its lifetime. It does not know about PLCs, routes, or I/O.
//
// SOLID PRINCIPLE: Dependency Inversion Principle (DIP)
//
// All manager classes receive a TcContext rather than obtaining their own
// ITcSysManager18. This means:
//   - One context is shared across all managers in a session
//   - Managers depend on the abstraction (ITwinCATManager), not the
//     concrete connection mechanism
//
// Think of TcContext like a database connection object — create it once,
// pass it to your repositories/services, and dispose it at the end.
// =============================================================================

using System;
using System.Runtime.InteropServices;
using TCatSysManagerLib;
using TcAutomationInterface.Core;

namespace TcAutomationInterface.Core
{
    /// <summary>
    /// Holds an ITcSysManager18 instance and exposes it to all manager classes.
    /// Create one TcContext per session and share it across all managers.
    ///
    /// Usage:
    ///   using var ctx = new TcContext(sysManager);
    ///   ctx.OpenConfiguration(@"C:\Projects\MyProject.tsproj");
    ///   var plcManager = new PlcManager(ctx);
    ///   plcManager.AddPlcProject("MyController");
    /// </summary>
    public sealed class TcContext : ITwinCATManager
    {
        // -----------------------------------------------------------------------
        // Private fields
        // 'sealed' on the class + private fields = encapsulation.
        // Nothing outside this class can accidentally modify these references.
        // -----------------------------------------------------------------------
        private ITcSysManager18 _sysManager;
        private bool _disposed = false;
        private bool _isOpen = false;

        // -----------------------------------------------------------------------
        // Constructor
        //
        // Accepts the base ITcSysManager interface so that any caller holding
        // any version of the system manager can construct a TcContext.
        //
        // Internally we perform a QueryInterface (COM cast) to ITcSysManager18
        // so that all current API members are available throughout the class.
        //
        // BEGINNER NOTE - What is QueryInterface?
        // Every COM object implements IUnknown, which has a method called
        // QueryInterface. It answers the question: "do you support interface X?"
        // In C# COM interop, a cast between COM interfaces calls QueryInterface
        // automatically. If the underlying COM object supports the requested
        // interface, the cast succeeds. If not, InvalidCastException is thrown.
        //
        // Because ITcSysManager18 extends ITcSysManager, any COM object that
        // implements ITcSysManager18 will successfully answer QueryInterface
        // for ITcSysManager18, even if the caller only held ITcSysManager.
        //
        // BEGINNER NOTE - Why accept ITcSysManager instead of ITcSysManager18?
        // Accepting the base interface makes TcContext more flexible — any code
        // holding any version of the system manager can pass it in. The internal
        // cast then either succeeds (correct TwinCAT version installed) or fails
        // immediately with a clear, actionable error message. This is better than
        // forcing the caller to perform the cast themselves, which would scatter
        // version-checking logic across the codebase.
        // -----------------------------------------------------------------------

        /// <summary>
        /// Creates a TcContext from any version of the TwinCAT system manager.
        /// Internally performs a QueryInterface to ITcSysManager18.
        /// Throws <see cref="InvalidCastException"/> if the installed TwinCAT
        /// version does not support ITcSysManager18.
        /// </summary>
        /// <param name="sysManager">
        /// Any ITcSysManager instance, typically obtained by casting
        /// project.Object in the IDE path via XaeContext.
        /// </param>
        public TcContext(ITcSysManager sysManager)
        {
            ArgumentNullException.ThrowIfNull(sysManager, nameof(sysManager));

            // QueryInterface — ask the COM object whether it supports ITcSysManager18.
            // Succeeds as long as TwinCAT XAE build 4026 or later is installed.
            _sysManager = sysManager as ITcSysManager18
                ?? throw new InvalidCastException(
                    $"The system manager does not implement ITcSysManager18.\n" +
                    $"Ensure TwinCAT XAE build 4026 or later is installed.\n" +
                    $"Actual type: {sysManager.GetType().Name}");
        }

        // -----------------------------------------------------------------------
        // ITwinCATManager implementation
        // -----------------------------------------------------------------------

        /// <inheritdoc/>
        public bool IsOpen => _isOpen;

        /// <inheritdoc/>
        public ITcSysManager18 SysManager
        {
            get
            {
                ThrowIfDisposed();
                return _sysManager;
            }
        }

        // -----------------------------------------------------------------------
        // Configuration management
        // -----------------------------------------------------------------------

        /// <summary>Opens an existing .tsproj file as the current configuration.</summary>
        public void OpenConfiguration(string filePath)
        {
            ThrowIfDisposed();
            _sysManager.OpenConfiguration(filePath);
            _isOpen = true;
        }

        /// <summary>Creates a blank new configuration in memory.</summary>
        public void NewConfiguration()
        {
            ThrowIfDisposed();
            _sysManager.NewConfiguration();
            _isOpen = true;
        }

        /// <summary>
        /// Loads a template .tsproj as the starting configuration.
        /// Open it, then call SaveConfiguration() to write it to a new path.
        /// </summary>
        public void OpenFromTemplate(string templatePath)
        {
            ThrowIfDisposed();
            _sysManager.OpenConfiguration(templatePath);
            _isOpen = true;
        }

        /// <summary>Saves the current configuration to the specified path.</summary>
        public void SaveConfiguration(string filePath)
        {
            ThrowIfDisposed();
            _sysManager.SaveConfiguration(filePath);
        }

        /// <summary>Returns last error messages from the system manager.</summary>
        public string GetLastErrors()
        {
            ThrowIfDisposed();
            return _sysManager.GetLastErrorMessages();
        }

        // -----------------------------------------------------------------------
        // IDisposable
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
                _disposed = true;
            }
        }

        // -----------------------------------------------------------------------
        // Private helpers
        // -----------------------------------------------------------------------

        private void ThrowIfDisposed()
        {
            if (_disposed)
                throw new ObjectDisposedException(nameof(TcContext),
                    "This TcContext has been disposed. Create a new one.");
        }
    }
}