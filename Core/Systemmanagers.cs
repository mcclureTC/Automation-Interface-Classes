// =============================================================================
// SystemManager - TwinCAT System-Level Operations
// =============================================================================
using System;
using System.Runtime.InteropServices;
using TCatSysManagerLib;         // ITcSmTreeItem
using TcAutomationInterface.Core;
// TwinCAT.Ads — required for IsTwinCATRunning() ADS state check.
// Add via NuGet: Install-Package TwinCAT.Ads

namespace TcAutomationInterface.SystemControl
{
    /// <summary>
    /// Controls TwinCAT system operations: activate configuration, restart,
    /// check status, set target NetId.
    ///
    /// Example usage:
    ///   var sys = new SystemManager(ctx);
    ///   sys.SetTargetNetId("192.168.1.10.1.1");  // target a remote PLC
    ///   sys.ActivateConfiguration();
    ///   sys.RestartTwinCAT();
    /// </summary>
    public class SystemManager : TcManagerBase, ISystemManager
    {
        public SystemManager(TcContext context) : base(context) { }

        /// <summary>
        /// Activates the current TwinCAT configuration on the target system.
        /// This deploys the project to the runtime. Must be called before
        /// the PLC program can run.
        /// </summary>
        public void ActivateConfiguration()
        {
            Context.SysManager.ActivateConfiguration();
        }

        /// <summary>
        /// Restarts TwinCAT on the target system in Run mode.
        /// After this call, TwinCAT will load and execute the active configuration.
        /// </summary>
        public void RestartTwinCAT()
        {
            Context.SysManager.StartRestartTwinCAT();
        }

        /// <summary>
        /// Returns true if TwinCAT is in Run mode (ADS state 5) on the target system.
        ///
        /// BEGINNER NOTE - Why ADS and not IsTwinCATStarted()?
        /// IsTwinCATStarted() only checks if the TwinCAT service process is running.
        /// It returns true even when TwinCAT is in Config mode, which means it cannot
        /// tell you whether the PLC is actually executing.
        ///
        /// ADS (Automation Device Specification) is the TwinCAT communication protocol.
        /// Reading the ADS state via TwinCAT.Ads gives the exact router state:
        ///   ADSSTATE_RUN    = 5  ← TwinCAT is running, PLC can be started
        ///   ADSSTATE_CONFIG = 15 ← TwinCAT is in Config mode
        ///   ADSSTATE_STOP   = 0  ← TwinCAT is stopped
        ///
        /// Requires the TwinCAT.Ads NuGet package.
        /// </summary>
        public bool IsTwinCATRunning()
        {
            try
            {
                // ADS port 10000 is the TwinCAT system service port.
                // Reading its state tells us the overall TwinCAT router state.
                string netId = Context.SysManager.GetTargetNetId();

                using TwinCAT.Ads.AdsClient client = new TwinCAT.Ads.AdsClient();

                // Empty string means local machine — use AmsNetId.Local
                if (string.IsNullOrEmpty(netId))
                    client.Connect(TwinCAT.Ads.AmsNetId.Local, 10000);
                else
                    client.Connect(new TwinCAT.Ads.AmsNetId(netId), 10000);

                // ReadStateAsync returns ResultReadDeviceState.
                // Use GetAwaiter().GetResult() to call async from sync context.
                TwinCAT.Ads.ResultReadDeviceState result =
                    client.ReadStateAsync(System.Threading.CancellationToken.None)
                          .GetAwaiter().GetResult();

                if (!result.Succeeded)
                    return false;

                // AdsState 5 = ADSSTATE_RUN
                return (int)result.State.AdsState == 5;
            }
            catch
            {
                // ADS connection failed — TwinCAT not reachable yet
                return false;
            }
        }

        /// <summary>
        /// Waits until TwinCAT is in Run mode (ADS state 5) or a timeout is reached.
        /// Call this after RestartTwinCAT() to ensure the system is ready before
        /// issuing PLC Login and Start commands.
        /// </summary>
        /// <param name="timeoutSeconds">How long to wait before giving up.</param>
        /// <returns>True if TwinCAT reached Run mode within the timeout.</returns>
        /// <summary>
        /// Waits until TwinCAT is in Run mode (ADS state 5) or a timeout is reached.
        /// Call this after RestartTwinCAT() to ensure the system is ready before
        /// issuing PLC Login and Start commands.
        /// </summary>
        /// <param name="timeoutSeconds">How long to wait before giving up.</param>
        /// <returns>True if TwinCAT reached Run mode within the timeout.</returns>
        public bool WaitForTwinCATRunning(int timeoutSeconds = 30)
        {
            DateTime deadline = DateTime.Now.AddSeconds(timeoutSeconds);
            while (DateTime.Now < deadline)
            {
                if (IsTwinCATRunning()) return true;
                global::System.Threading.Thread.Sleep(1000);
            }
            return false;
        }

        /// <summary>
        /// Returns the current ADS state of the TwinCAT system as an integer.
        /// Useful for diagnostics when WaitForTwinCATRunning times out.
        ///
        /// Common values:
        ///   0  = Invalid / Stop
        ///   5  = Run
        ///   15 = Config
        ///   16 = Reconfig
        /// </summary>
        public int GetTwinCATState()
        {
            try
            {
                string netId = Context.SysManager.GetTargetNetId();

                using TwinCAT.Ads.AdsClient client = new TwinCAT.Ads.AdsClient();

                if (string.IsNullOrEmpty(netId))
                    client.Connect(TwinCAT.Ads.AmsNetId.Local, 10000);
                else
                    client.Connect(new TwinCAT.Ads.AmsNetId(netId), 10000);

                TwinCAT.Ads.ResultReadDeviceState result =
                    client.ReadStateAsync(System.Threading.CancellationToken.None)
                          .GetAwaiter().GetResult();

                return result.Succeeded ? (int)result.State.AdsState : -1;
            }
            catch
            {
                return -1;
            }
        }

        /// <summary>
        /// Sets the AMS NetId of the target system.
        ///
        /// BEGINNER NOTE - What is an AMS NetId?
        /// Every TwinCAT system has a unique 6-part address, e.g. "192.168.1.10.1.1"
        /// The first 4 parts are usually the IP address. The last two are always "1.1".
        /// Use "" or "127.0.0.1.1.1" to target the local system.
        /// You must set this BEFORE ActivateConfiguration() when targeting a remote machine.
        /// </summary>
        public void SetTargetNetId(string netId)
        {
            Context.SysManager.SetTargetNetId(netId);
        }

        /// <summary>Returns the AMS NetId of the currently targeted system.</summary>
        public string GetTargetNetId()
        {
            return Context.SysManager.GetTargetNetId();
        }
    }
}


// =============================================================================
// RouteManager - ADS Route Management
// =============================================================================
namespace TcAutomationInterface.SystemControl
{
    /// <summary>
    /// Manages ADS routes: add, remove, broadcast search.
    ///
    /// BEGINNER NOTE - What are ADS Routes?
    /// ADS (Automation Device Specification) routes define network connections
    /// between TwinCAT systems. Before you can communicate with or deploy to
    /// a remote PLC, a route must exist between your engineering PC and
    /// that PLC.
    ///
    /// Routes are stored in: TIRR (TwinCAT Internal Route Registry)
    /// </summary>
    public class RouteManager : TcManagerBase, IRouteManager
    {
        public RouteManager(TcContext context) : base(context) { }

        /// <summary>
        /// Returns the raw ProduceXml output from the Routes node.
        /// Verified XML structure:
        /// <code>
        /// &lt;RoutePrj&gt;
        ///   &lt;Target&gt;local AmsNetId&lt;/Target&gt;
        ///   &lt;UseRelativeNetIds&gt;false&lt;/UseRelativeNetIds&gt;
        ///   &lt;ActualRoutes&gt;
        ///     &lt;Route&gt;&lt;Name&gt;DCC1&lt;/Name&gt;&lt;NetId&gt;192.168.8.101.1.1&lt;/NetId&gt;&lt;/Route&gt;
        ///   &lt;/ActualRoutes&gt;
        ///   &lt;StaticRoutes&gt;
        ///     &lt;Route&gt;&lt;Name&gt;...&lt;/Name&gt;&lt;Address&gt;...&lt;/Address&gt;
        ///             &lt;NetId&gt;...&lt;/NetId&gt;&lt;Type&gt;TCP_IP&lt;/Type&gt;
        ///             &lt;Flags&gt;32&lt;/Flags&gt;&lt;Tls ...&gt;[cert]&lt;/Tls&gt;&lt;/Route&gt;
        ///   &lt;/StaticRoutes&gt;
        /// &lt;/RoutePrj&gt;
        /// </code>
        /// </summary>
        public string GetRoutesXml()
        {
            ITcSmTreeItem routeNode = Lookup(TreePath.Routes);
            return routeNode.ProduceXml(false);
        }

        /// <summary>
        /// Adds an ADS route to the configuration by IP address.
        ///
        /// This adds a "project route" - a route stored within the .tsproj file
        /// rather than the system's static routes.
        /// </summary>
        /// <param name="routeName">A friendly name for the route.</param>
        /// <param name="netId">The AMS NetId of the target, e.g. "192.168.1.10.1.1"</param>
        /// <param name="ipOrHostName">The IP address or hostname of the target.</param>
        public void AddRoute(string routeName, string netId, string ipOrHostName)
        {
            // Routes are configured via XML on the TIRR node.
            // This is the standard TwinCAT AI pattern for tree items that
            // don't expose direct method calls.
            string xml =
                "<TreeItem>" +
                "  <RoutePrj>" +
                "    <AddProjectRoute>" +
                $"      <Name>{routeName}</Name>" +
                $"      <NetId>{netId}</NetId>" +
                $"      <IpAddr>{ipOrHostName}</IpAddr>" +
                "    </AddProjectRoute>" +
                "  </RoutePrj>" +
                "</TreeItem>";

            ITcSmTreeItem routeNode = Lookup(TreePath.Routes);
            routeNode.ConsumeXml(xml);
        }

        /// <summary>
        /// Adds an ADS route specified by hostname instead of IP.
        /// </summary>
        public void AddRouteByHostName(string routeName, string netId, string hostName)
        {
            string xml =
                "<TreeItem>" +
                "  <RoutePrj>" +
                "    <AddProjectRoute>" +
                $"      <Name>{routeName}</Name>" +
                $"      <NetId>{netId}</NetId>" +
                $"      <HostName>{hostName}</HostName>" +
                "    </AddProjectRoute>" +
                "  </RoutePrj>" +
                "</TreeItem>";

            ITcSmTreeItem routeNode = Lookup(TreePath.Routes);
            routeNode.ConsumeXml(xml);
        }

        /// <summary>
        /// Removes a route by name.
        /// </summary>
        public void RemoveRoute(string routeName)
        {
            string xml =
                "<TreeItem>" +
                "  <RoutePrj>" +
                "    <DeleteProjectRoute>" +
                $"      <Name>{routeName}</Name>" +
                "    </DeleteProjectRoute>" +
                "  </RoutePrj>" +
                "</TreeItem>";

            ITcSmTreeItem routeNode = Lookup(TreePath.Routes);
            routeNode.ConsumeXml(xml);
        }

        /// <summary>
        /// Triggers a broadcast search for available TwinCAT systems on the network.
        /// Returns the XML result containing all found systems.
        /// Parse the returned XML to extract NetIds and hostnames.
        /// </summary>
        public string BroadcastSearch()
        {
            string xml =
                "<TreeItem>" +
                "  <RoutePrj>" +
                "    <TargetList>" +
                "      <BroadcastSearch>true</BroadcastSearch>" +
                "    </TargetList>" +
                "  </RoutePrj>" +
                "</TreeItem>";

            ITcSmTreeItem routeNode = Lookup(TreePath.Routes);
            routeNode.ConsumeXml(xml);

            // ProduceXml reads back the current state of the node,
            // which now includes the broadcast search results.
            return routeNode.ProduceXml(false);
        }
    }
}


// =============================================================================
// IoManager - I/O Device Management
// =============================================================================
namespace TcAutomationInterface.SystemControl
{
    /// <summary>
    /// Manages I/O device configuration: EtherCAT masters, terminals, device scanning.
    ///
    /// BEGINNER NOTE - Offline vs Online configuration:
    /// Creating devices via the AI creates an "offline" configuration.
    /// Devices don't have real hardware addresses yet.
    /// To get real addresses, call ScanDevices() when connected to a live system,
    /// then read addresses from ProduceXml() and apply with ConsumeXml().
    /// </summary>
    public class IoManager : TcManagerBase, IIoManager
    {
        public IoManager(TcContext context) : base(context) { }

        /// <summary>
        /// Adds an EtherCAT Master device to the I/O configuration.
        /// </summary>
        /// <param name="name">Name for the device in the tree, e.g. "EtherCAT Master"</param>
        public ITcSmTreeItem AddEtherCatMaster(string name)
        {
            ITcSmTreeItem ioNode = Lookup(TreePath.Io);
            return ioNode.CreateChild(name, IoSubType.EtherCatMaster, null, (object)null);
        }

        /// <summary>
        /// Adds an EtherCAT terminal or box to a master.
        /// </summary>
        /// <param name="masterName">Name of the EtherCAT master device.</param>
        /// <param name="terminalName">Display name for the terminal in the tree.</param>
        /// <param name="productRevision">
        /// Product revision string, e.g. "EL2004-0000-0017" or just "EL2004"
        /// (TwinCAT will automatically use the latest revision if you omit the revision number).
        /// </param>
        public ITcSmTreeItem AddEtherCatTerminal(
            string masterName, string terminalName, string productRevision)
        {
            string masterPath = $"{TreePath.Io}^{masterName}";
            ITcSmTreeItem masterNode = Lookup(masterPath);
            return masterNode.CreateChild(terminalName, IoSubType.EtherCatDevice, "", (object)productRevision);
        }

        /// <summary>
        /// Triggers a device scan on the live target system.
        /// Requires TwinCAT to be running on the target.
        /// After scanning, use ProduceXml() on the device nodes to read actual addresses.
        /// </summary>
        public void ScanDevices()
        {
            string xml =
                "<TreeItem>" +
                "  <DeviceGrp>" +
                "    <ScanDevices>true</ScanDevices>" +
                "  </DeviceGrp>" +
                "</TreeItem>";

            ITcSmTreeItem ioNode = Lookup(TreePath.Io);
            ioNode.ConsumeXml(xml);
        }

        /// <summary>
        /// Reads the current XML configuration of a device node.
        /// Use this to inspect addresses after a device scan.
        /// </summary>
        /// <param name="devicePath">Full tree path to the device, e.g. "TIID^EtherCAT Master"</param>
        public string GetDeviceXml(string devicePath)
        {
            ITcSmTreeItem deviceNode = Lookup(devicePath);
            return deviceNode.ProduceXml(false);
        }
    }

    // =========================================================================
    // BootSettings model
    // =========================================================================

    /// <summary>
    /// Represents the TwinCAT Boot settings readable and writable via
    /// ProduceXml / ConsumeXml on the System node.
    ///
    /// From official documentation, the XML structure is:
    /// <code>
    /// &lt;TreeItem&gt;
    ///   &lt;System&gt;
    ///     &lt;BootSettings&gt;
    ///       &lt;AutoRun&gt;true&lt;/AutoRun&gt;
    ///       &lt;AutoLogon&gt;true&lt;/AutoLogon&gt;
    ///       &lt;LogonUserName&gt;UserName&lt;/LogonUserName&gt;
    ///       &lt;LogonPassword&gt;Password&lt;/LogonPassword&gt;
    ///       &lt;BootFileEncryptionType&gt;None&lt;/BootFileEncryptionType&gt;
    ///     &lt;/BootSettings&gt;
    ///   &lt;/System&gt;
    /// &lt;/TreeItem&gt;
    /// </code>
    /// </summary>
    public class BootSettings
    {
        /// <summary>
        /// Whether TwinCAT starts automatically when the system boots.
        /// </summary>
        public bool AutoRun { get; set; }

        /// <summary>
        /// Whether the system logs on automatically on boot.
        /// </summary>
        public bool AutoLogon { get; set; }

        /// <summary>
        /// Username used for automatic logon.
        /// Only relevant when AutoLogon is true.
        /// </summary>
        public string LogonUserName { get; set; } = "";

        /// <summary>
        /// Password used for automatic logon.
        /// Only relevant when AutoLogon is true.
        /// </summary>
        public string LogonPassword { get; set; } = "";

        /// <summary>
        /// Boot file encryption type.
        /// Known values from documentation: "None"
        /// </summary>
        public string BootFileEncryptionType { get; set; } = "None";

        public override string ToString() =>
            $"AutoRun={AutoRun}, AutoLogon={AutoLogon}, " +
            $"User={LogonUserName}, Encryption={BootFileEncryptionType}";
    }

    // =========================================================================
    // BootSettingsManager
    // =========================================================================

    /// <summary>
    /// Reads and writes TwinCAT Boot settings via the System node (TIRC)
    /// using ProduceXml / ConsumeXml.
    ///
    /// Verified: System node path is "TIRC" (Name="SYSTEM", ItemType=0).
    /// The node is only present after ActivateConfiguration has been called.
    ///
    /// ProduceXml returns AmsAddress and BootSettings structure.
    /// ConsumeXml on the same node applies changes.
    /// </summary>
    public class BootSettingsManager : TcManagerBase
    {
        public BootSettingsManager(TcContext context) : base(context) { }

        /// <summary>
        /// Returns the System node path if reachable, null if not present.
        /// Verified path is "TIRC" (Name="SYSTEM", ItemType=0).
        /// Only present after ActivateConfiguration has been called.
        /// </summary>
        public string FindSystemNodePath()
        {
            // TIRC is the verified path — fallback to name-based "SYSTEM" lookup
            string[] candidates = { "TIRC", "SYSTEM" };
            foreach (var candidate in candidates)
            {
                var node = TryLookup(candidate);
                if (node != null) return candidate;
            }
            return null;
        }

        /// <summary>
        /// Checks whether the System node is reachable at the expected path.
        /// Returns true if found, false if not present.
        /// </summary>
        public bool VerifySystemNodePath()
        {
            return FindSystemNodePath() != null;
        }

        /// <summary>
        /// Reads the current Boot settings from the System node.
        /// Returns null if the System node is not present.
        /// </summary>
        public BootSettings GetBootSettings()
        {
            var node = TryLookup(TreePath.System);
            if (node == null) return null;

            string xml = node.ProduceXml(false);
            return ParseBootSettings(xml);
        }

        /// <summary>
        /// Writes Boot settings to the System node via ConsumeXml.
        /// </summary>
        public void SetBootSettings(BootSettings settings)
        {
            if (settings == null) throw new ArgumentNullException(nameof(settings));

            ITcSmTreeItem node = Lookup(TreePath.System);

            string xml =
                "<TreeItem>" +
                "<System>" +
                "<BootSettings>" +
                $"<AutoRun>{settings.AutoRun.ToString().ToLower()}</AutoRun>" +
                $"<AutoLogon>{settings.AutoLogon.ToString().ToLower()}</AutoLogon>" +
                $"<LogonUserName>{SecurityEncode(settings.LogonUserName)}</LogonUserName>" +
                $"<LogonPassword>{SecurityEncode(settings.LogonPassword)}</LogonPassword>" +
                $"<BootFileEncryptionType>{settings.BootFileEncryptionType}</BootFileEncryptionType>" +
                "</BootSettings>" +
                "</System>" +
                "</TreeItem>";

            node.ConsumeXml(xml);
        }

        /// <summary>
        /// Returns the raw ProduceXml output from the System node.
        /// Useful for discovering additional settings not yet modelled.
        /// </summary>
        public string GetSystemXml()
        {
            ITcSmTreeItem node = Lookup(TreePath.System);
            return node.ProduceXml(false);
        }

        // -----------------------------------------------------------------------
        // Private helpers
        // -----------------------------------------------------------------------

        private static BootSettings ParseBootSettings(string xml)
        {
            if (string.IsNullOrEmpty(xml)) return null;

            var settings = new BootSettings();

            settings.AutoRun = ParseBool(xml, "AutoRun");
            settings.AutoLogon = ParseBool(xml, "AutoLogon");
            settings.LogonUserName = ParseString(xml, "LogonUserName");
            settings.LogonPassword = ParseString(xml, "LogonPassword");
            settings.BootFileEncryptionType = ParseString(xml, "BootFileEncryptionType");

            return settings;
        }

        private static bool ParseBool(string xml, string element)
        {
            string val = ParseString(xml, element);
            return string.Equals(val, "true", StringComparison.OrdinalIgnoreCase);
        }

        private static string ParseString(string xml, string element)
        {
            string open = $"<{element}>";
            string close = $"</{element}>";
            int start = xml.IndexOf(open, StringComparison.OrdinalIgnoreCase);
            if (start < 0) return "";
            start += open.Length;
            int end = xml.IndexOf(close, start, StringComparison.OrdinalIgnoreCase);
            if (end < 0) return "";
            return xml.Substring(start, end - start);
        }

        /// <summary>
        /// Encodes characters that are invalid in XML element content.
        /// </summary>
        private static string SecurityEncode(string value)
        {
            if (string.IsNullOrEmpty(value)) return "";
            return value
                .Replace("&", "&amp;")
                .Replace("<", "&lt;")
                .Replace(">", "&gt;")
                .Replace("\"", "&quot;")
                .Replace("'", "&apos;");
        }
    }
}