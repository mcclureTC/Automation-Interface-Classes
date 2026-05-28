// =============================================================================
// PlcManager - PLC Node Management
// =============================================================================
// Handles adding PLC projects to a TwinCAT configuration and navigating
// to PLC nodes for further operations.
// =============================================================================

using System;
using TCatSysManagerLib;   // ITcSmTreeItem
using TcAutomationInterface.Core;

namespace TcAutomationInterface.PLC
{
    /// <summary>
    /// Adds and retrieves PLC project nodes within a TwinCAT configuration.
    ///
    /// Example usage:
    ///   var plc = new PlcManager(ctx);
    ///   plc.AddPlcProject("MyController", PlcTemplate.Standard);
    /// </summary>
    public class PlcManager : TcManagerBase, IPlcManager
    {
        public PlcManager(TcContext context) : base(context) { }

        /// <summary>
        /// Adds a new PLC project to the TwinCAT configuration.
        ///
        /// The name must comply with IEC 61131-3 identifier rules:
        ///   - Letters (A-Z, a-z), digits (0-9), and underscores only
        ///   - Must begin with a letter or underscore
        ///   - No spaces or special characters
        ///   - No consecutive underscores (__)
        ///   - Must not end with an underscore
        ///   - Must not be a reserved keyword
        /// </summary>
        /// <param name="name">
        /// Name of the new PLC project in the tree.
        /// Must be a valid IEC 61131-3 identifier.
        /// </param>
        /// <param name="templatePath">
        /// Either a full path to a .plcproj file, or a short template name
        /// recognised by TwinCAT (e.g. "Standard PLC Template.tsproj").
        /// Pass null or omit to use the standard Beckhoff template, resolved
        /// automatically from the highest installed version.
        /// File existence is only checked when the value contains a directory
        /// separator, indicating it is meant as a full path.
        /// </param>
        /// <returns>The tree item representing the newly created PLC root node.</returns>
        public ITcSmTreeItem AddPlcProject(
            string name,
            string templatePath = null)
        {
            // Validate the name against IEC 61131-3 rules before touching TwinCAT.
            Iec61131Identifier.Validate(name, nameof(name));

            // Resolve the template name/path.
            // If the caller passed null or omitted it, use the short template name.
            //
            // IMPORTANT: TwinCAT's CreateChild with PlcSubType.NewFromTemplate
            // expects the SHORT template name (e.g. "Standard PLC Template.plcproj"),
            // not the full ProgramData path. Passing a full path causes TwinCAT to
            // throw: "Value cannot be null. Parameter name: stText".
            //
            // The short name is resolved internally by TwinCAT from the installed
            // template repository. PlcTemplate.Standard is used for file-existence
            // validation only — the short name is what gets passed to CreateChild.
            string resolvedPath = string.IsNullOrWhiteSpace(templatePath)
                ? $"{PlcTemplate.StandardTemplateName}.plcproj"
                : templatePath;

            // Only check File.Exists when the caller passed a full file path
            // (contains a path separator). Short template names are not checked
            // on disk — TwinCAT resolves them internally.
            bool isFilePath = resolvedPath.Contains(System.IO.Path.DirectorySeparatorChar)
                           || resolvedPath.Contains(System.IO.Path.AltDirectorySeparatorChar);

            if (isFilePath && !System.IO.File.Exists(resolvedPath))
                throw new System.IO.FileNotFoundException(
                    $"PLC template not found: {resolvedPath}\n" +
                    $"Check that TwinCAT 3.1 is installed at the expected location.");

            ITcSmTreeItem plcContainer = Lookup(TreePath.Plc);

            ITcSmTreeItem plcNode = plcContainer.CreateChild(
                name,
                PlcSubType.NewFromTemplate,
                "",
                (object)resolvedPath);

            if (plcNode == null)
                throw new InvalidOperationException(
                    $"Failed to create PLC project '{name}' from template '{resolvedPath}'.\n" +
                    $"Last errors: {Context.GetLastErrors()}");

            return plcNode;
        }

        /// <summary>
        /// Gets the root tree item for a named PLC project.
        /// Path format: TIPC^{plcName}
        /// </summary>
        public ITcSmTreeItem GetPlcNode(string plcName)
            => Lookup(PlcPath(plcName));

        /// <summary>
        /// Gets the nested project node (contains POUs, GVLs, References, etc.)
        /// Path format: TIPC^{plcName}^{plcName} Project
        /// </summary>
        public ITcSmTreeItem GetPlcProjectNode(string plcName)
            => Lookup(PlcProjectPath(plcName));

        /// <summary>
        /// Gets the POUs folder of a PLC project.
        /// </summary>
        public ITcSmTreeItem GetPousFolder(string plcName)
            => Lookup(PlcPouPath(plcName));

        /// <summary>
        /// Gets the References folder of a PLC project.
        /// </summary>
        public ITcSmTreeItem GetReferencesFolder(string plcName)
            => Lookup(PlcReferencesPath(plcName));

        /// <summary>
        /// Returns true if a PLC project with the given name already exists.
        /// </summary>
        public bool PlcExists(string plcName)
            => TryLookup(PlcPath(plcName)) != null;

        /// <summary>
        /// Returns the ADS port number assigned to a PLC project.
        ///
        /// TwinCAT automatically assigns port numbers when a PLC project is added:
        /// the first PLC gets 851, the second gets 852, and so on. These are the
        /// default values — port numbers can be changed afterwards by reading the
        /// project XML via <c>ProduceXml()</c>, modifying the <c>&lt;AdsPort&gt;</c>
        /// element, and writing it back via <c>ConsumeXml()</c>.
        ///
        /// The port number is read from the <c>&lt;AdsPort&gt;</c> element inside
        /// <c>&lt;PlcProjectDef&gt;</c> on the PLC root node's XML.
        /// </summary>
        public int GetPlcPort(string plcName)
        {
            // The Port element lives on the PLC root node (TIPC^{name}),
            // not on the project node (TIPC^{name}^{name} Project).
            ITcSmTreeItem plcNode = GetPlcNode(plcName);
            string xml = plcNode.ProduceXml(false);

            // The port appears in the XML as <AdsPort>851</AdsPort>
            const string openTag = "<AdsPort>";
            const string closeTag = "</AdsPort>";
            int start = xml.IndexOf(openTag, StringComparison.OrdinalIgnoreCase);
            if (start < 0)
                throw new InvalidOperationException(
                    $"Could not find <AdsPort> element in XML for PLC '{plcName}'.\n" +
                    $"XML: {xml}");

            start += openTag.Length;
            int end = xml.IndexOf(closeTag, start, StringComparison.OrdinalIgnoreCase);
            if (end < 0)
                throw new InvalidOperationException(
                    $"Malformed XML — no closing </AdsPort> tag for PLC '{plcName}'.");

            string portStr = xml.Substring(start, end - start).Trim();
            if (!int.TryParse(portStr, out int port))
                throw new InvalidOperationException(
                    $"Could not parse port value '{portStr}' for PLC '{plcName}'.");

            return port;
        }
    }
}