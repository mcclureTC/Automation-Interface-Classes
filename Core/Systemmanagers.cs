// =============================================================================
// SystemManager - TwinCAT System-Level Operations
// =============================================================================
using System;
using System.Runtime.InteropServices;
using TCatSysManagerLib;   // ITcSmTreeItem
using TcAutomationInterface.Core;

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
        /// Returns true if TwinCAT is currently running on the target system.
        /// </summary>
        public bool IsTwinCATRunning()
        {
            return Context.SysManager.IsTwinCATStarted();
        }

        /// <summary>
        /// Sets the AMS NetId of the target system.
        ///
        /// BEGINNER NOTE - What is an AMS NetId?
        /// Every TwinCAT system has a unique 6-part address, e.g. "192.168.1.10.1.1"
        /// The first 4 parts are usually the IP address. The last two are always "1.1".
        /// Use "" or "127.0.0.1.1.1" to target the local system.
        ///
        /// You must set this BEFORE ActivateConfiguration() when targeting
        /// a remote machine.
        /// </summary>
        public void SetTargetNetId(string netId)
        {
            Context.SysManager.SetTargetNetId(netId);
        }

        /// <summary>
        /// Returns the AMS NetId of the currently targeted system.
        /// </summary>
        public string GetTargetNetId()
        {
            return Context.SysManager.GetTargetNetId();
        }

        /// <summary>
        /// Waits until TwinCAT is running or a timeout is reached.
        /// Useful after RestartTwinCAT() when you need to wait for the
        /// system to come online before performing further operations.
        /// </summary>
        /// <param name="timeoutSeconds">How long to wait before giving up.</param>
        /// <returns>True if TwinCAT started within the timeout.</returns>
        public bool WaitForTwinCATRunning(int timeoutSeconds = 30)
        {
            var deadline = DateTime.Now.AddSeconds(timeoutSeconds);
            while (DateTime.Now < deadline)
            {
                if (IsTwinCATRunning()) return true;
                global::System.Threading.Thread.Sleep(1000); // wait 1 second between checks
            }
            return false;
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
            return ioNode.CreateChild(name, IoSubType.EtherCatMaster, null, null);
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
            return masterNode.CreateChild(terminalName, IoSubType.EtherCatDevice, "", productRevision);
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
}