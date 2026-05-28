// =============================================================================
// TreeExplorer.cs
// =============================================================================
// Provides structured inspection of TwinCAT project tree nodes.
//
// PURPOSE:
//   TwinCAT project trees contain many node types, each with different
//   ItemType values, child structures, and ProduceXml content. Before
//   writing code to read or modify a node, it is useful to understand
//   what is actually in it.
//
//   TreeExplorer walks a node (and optionally its children) and returns
//   a structured report: name, path, ItemType, child count, and a
//   summary of ProduceXml output.
//
// USAGE:
//   var explorer = new TreeExplorer(context);
//
//   // Inspect all top-level TwinCAT project nodes
//   var report = explorer.ExploreTopLevel();
//   Console.WriteLine(report.ToString());
//
//   // Inspect a specific node and its immediate children
//   var nodeReport = explorer.ExploreNode("TISM", depth: 1);
//   Console.WriteLine(nodeReport.ToString());
//
//   // Save a full report to disk for offline review
//   explorer.SaveReport(@"C:\Temp\TcTreeReport.txt");
// =============================================================================

using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using TCatSysManagerLib;

namespace TcAutomationInterface.Core
{
    /// <summary>
    /// Information captured about a single tree node.
    /// </summary>
    public class TreeNodeInfo
    {
        /// <summary>Display name of the node (ITcSmTreeItem.Name).</summary>
        public string Name { get; set; }

        /// <summary>Full tree path, e.g. "TISM^Tasks^PlcTask".</summary>
        public string Path { get; set; }

        /// <summary>ItemType value — identifies the kind of node.</summary>
        public int ItemType { get; set; }

        /// <summary>ItemSubType value.</summary>
        public int ItemSubType { get; set; }

        /// <summary>Number of direct children.</summary>
        public int ChildCount { get; set; }

        /// <summary>
        /// First 500 characters of ProduceXml(false) output.
        /// Null if ProduceXml threw an exception.
        /// </summary>
        public string XmlPreview { get; set; }

        /// <summary>
        /// Exception message if ProduceXml failed, otherwise null.
        /// </summary>
        public string XmlError { get; set; }

        /// <summary>Depth in the tree (0 = top-level node).</summary>
        public int Depth { get; set; }

        /// <summary>Child nodes, populated when depth > 0.</summary>
        public List<TreeNodeInfo> Children { get; } = new List<TreeNodeInfo>();

        public override string ToString()
        {
            var sb = new StringBuilder();
            AppendTo(sb, "");
            return sb.ToString();
        }

        internal void AppendTo(StringBuilder sb, string indent)
        {
            sb.AppendLine($"{indent}[{Path}]");
            sb.AppendLine($"{indent}  Name      : {Name}");
            sb.AppendLine($"{indent}  ItemType  : {ItemType}");
            sb.AppendLine($"{indent}  SubType   : {ItemSubType}");
            sb.AppendLine($"{indent}  Children  : {ChildCount}");

            if (XmlError != null)
                sb.AppendLine($"{indent}  XML Error : {XmlError}");
            else if (XmlPreview != null)
                sb.AppendLine($"{indent}  XML       : {XmlPreview}");

            foreach (var child in Children)
                child.AppendTo(sb, indent + "    ");
        }
    }

    /// <summary>
    /// Explores TwinCAT project tree nodes and returns structured information
    /// about their ItemType, child count, and XML content.
    ///
    /// Use this to discover what data is available in each node before
    /// writing code to read or modify it.
    /// </summary>
    public class TreeExplorer : TcManagerBase
    {
        private static readonly (string Path, string Label)[] TopLevelNodes =
        {
            ("TIRC",  "Real-Time Configuration"),       // verified — ItemType 0
            ("TIRS",  "Real-Time Settings"),            // verified — ItemType 31
            ("TIRR",  "Route Settings"),                // verified — ItemType 31
            ("TIRT",  "Additional Tasks"),              // verified — ItemType 16
            ("TIIC",  "I/O Configuration"),             // verified — ItemType 14
            ("TIID",  "I/O Devices"),                   // verified — ItemType 17
            ("TIPC",  "PLC Configuration"),             // verified — ItemType 14
            ("TINC",  "NC Configuration"),              // verified — ItemType 19
            ("TICC",  "CNC Configuration"),             // verified — alias for TINC
            ("TIAN",  "Analytics"),                     // verified — ItemType 100
            ("TISA",  "Safety"),   // not found on standard project — appears when safety configured
            ("TIVI",  "Vision"),   // not found on standard project — appears when vision configured
            // TIAC (CAM Configuration) excluded — legacy item
        };

        public TreeExplorer(TcContext context) : base(context) { }

        // -----------------------------------------------------------------------
        // Public API
        // -----------------------------------------------------------------------

        /// <summary>
        /// Inspects all known top-level TwinCAT project nodes and returns
        /// a combined report. Nodes that do not exist in the current project
        /// are noted as absent rather than throwing.
        /// </summary>
        /// <param name="childDepth">
        /// How many levels of children to explore under each top-level node.
        /// 0 = top-level node only (default).
        /// 1 = top-level node + its immediate children.
        /// </param>
        public string ExploreTopLevel(int childDepth = 0)
        {
            var sb = new StringBuilder();
            sb.AppendLine("=== TwinCAT Project Tree — Top-Level Nodes ===");
            sb.AppendLine($"Explored at depth: {childDepth}");
            sb.AppendLine();

            foreach (var (path, label) in TopLevelNodes)
            {
                sb.AppendLine($"--- {label} ({path}) ---");
                var item = TryLookup(path);
                if (item == null)
                {
                    bool needsActivation = path == "TIRC" || path == "TIRS" ||
                                          path == "TIRR" || path == "TIRT";
                    string reason = needsActivation
                        ? "[Not present — requires ActivateConfiguration]"
                        : "[Not present in this project]";
                    sb.AppendLine($"  {reason}");
                }
                else
                {
                    var info = CaptureNode(item, path, 0, childDepth);
                    info.AppendTo(sb, "  ");
                }
                sb.AppendLine();
            }

            return sb.ToString();
        }

        /// <summary>
        /// Inspects a single node by path, optionally including children.
        /// </summary>
        /// <param name="path">Tree path, e.g. "TISM" or "TISM^Tasks".</param>
        /// <param name="depth">How many child levels to explore (0 = node only).</param>
        public TreeNodeInfo ExploreNode(string path, int depth = 0)
        {
            var item = Lookup(path);
            return CaptureNode(item, path, 0, depth);
        }

        /// <summary>
        /// Inspects all immediate children of the given node.
        /// Useful for discovering what lives inside a specific container.
        /// </summary>
        public string ExploreChildren(string parentPath)
        {
            var item = Lookup(parentPath);
            var sb = new StringBuilder();

            sb.AppendLine($"=== Children of '{parentPath}' ({item.ChildCount} total) ===");
            sb.AppendLine();

            for (int i = 1; i <= item.ChildCount; i++)
            {
                try
                {
                    var child = item.Child[i];
                    var childPath = $"{parentPath}^{child.Name}";
                    var info = CaptureNode(child, childPath, 0, 0);
                    info.AppendTo(sb, "  ");
                    sb.AppendLine();
                }
                catch (Exception ex)
                {
                    sb.AppendLine($"  [Child {i} error: {ex.Message}]");
                    sb.AppendLine();
                }
            }

            return sb.ToString();
        }

        /// <summary>
        /// Saves a full top-level exploration report to a text file.
        /// </summary>
        public void SaveReport(string filePath, int childDepth = 1)
        {
            string report = ExploreTopLevel(childDepth);
            File.WriteAllText(filePath, report, Encoding.UTF8);
        }

        /// <summary>
        /// Returns all commands available on a node by reading its ProduceXml output.
        /// Command GUIDs are dynamically assigned each session — always read them
        /// fresh rather than hardcoding.
        /// </summary>
        public Dictionary<string, string> GetCommands(string path)
        {
            var commands = new Dictionary<string, string>(
                StringComparer.OrdinalIgnoreCase);

            var item = Lookup(path);
            string xml = item.ProduceXml(false);
            if (string.IsNullOrEmpty(xml)) return commands;

            // Parse all <Command> blocks
            int pos = 0;
            while (true)
            {
                int cmdStart = xml.IndexOf("<Command>", pos, StringComparison.OrdinalIgnoreCase);
                if (cmdStart < 0) break;
                int cmdEnd = xml.IndexOf("</Command>", cmdStart, StringComparison.OrdinalIgnoreCase);
                if (cmdEnd < 0) break;

                string block = xml.Substring(cmdStart, cmdEnd - cmdStart);
                string id = ParseXmlElement(block, "CommandId");
                string name = ParseXmlElement(block, "CommandName");

                if (!string.IsNullOrEmpty(name) && !string.IsNullOrEmpty(id))
                    commands[name] = id;

                pos = cmdEnd + 1;
            }

            return commands;
        }

        /// <summary>
        /// Invokes a named command on a node via ConsumeXml.
        /// The CommandId is read fresh from ProduceXml each time — GUIDs are
        /// dynamically assigned per session and must never be hardcoded.
        /// Throws InvalidOperationException if the command name is not found.
        /// </summary>
        public void InvokeCommand(string path, string commandName)
        {
            var commands = GetCommands(path);

            if (!commands.TryGetValue(commandName, out string commandId))
                throw new InvalidOperationException(
                    $"Command '{commandName}' not found on node '{path}'.\n" +
                    $"Available commands: {string.Join(", ", commands.Keys)}");

            var item = Lookup(path);
            string xml =
                "<TreeItem>" +
                "<ExecuteCommand>" +
                $"<CommandId>{commandId}</CommandId>" +
                "</ExecuteCommand>" +
                "</TreeItem>";

            item.ConsumeXml(xml);
        }

        // -----------------------------------------------------------------------
        // Private helpers
        // -----------------------------------------------------------------------

        private static string ParseXmlElement(string xml, string element)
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

        private TreeNodeInfo CaptureNode(
            ITcSmTreeItem item,
            string path,
            int currentDepth,
            int maxDepth)
        {
            var info = new TreeNodeInfo
            {
                Name = item.Name,
                Path = path,
                ItemType = item.ItemType,
                ItemSubType = item.ItemSubType,
                ChildCount = item.ChildCount,
                Depth = currentDepth,
            };

            // Attempt ProduceXml — some nodes are slow to respond or temporarily
            // busy. Retry up to 3 times with a short delay before giving up.
            int xmlAttempts = 0;
            bool xmlSuccess = false;
            while (!xmlSuccess && xmlAttempts < 3)
            {
                xmlAttempts++;
                try
                {
                    string xml = item.ProduceXml(false);

                    // Strip binary image data
                    if (xml != null)
                        xml = Regex.Replace(
                            xml,
                            @"<TreeImageData[^>]*>.*?</TreeImageData[^>]*>",
                            "<TreeImageData>[binary removed]</TreeImageData>",
                            RegexOptions.Singleline);

                    // Strip TLS certificate hex data from Routes XML —
                    // certificates are large hex blocks that obscure useful content
                    if (xml != null)
                        xml = Regex.Replace(
                            xml,
                            @"<Tls[^>]*>.*?</Tls>",
                            "<Tls>[certificate removed]</Tls>",
                            RegexOptions.Singleline);

                    info.XmlPreview = xml != null && xml.Length > 1000
                        ? xml.Substring(0, 1000) + "... [truncated]"
                        : xml;
                    xmlSuccess = true;
                }
                catch (System.Runtime.InteropServices.COMException ex)
                    when (ex.HResult == unchecked((int)0x8001010A) ||  // RPC_E_SERVERCALL_RETRYLATER
                          ex.HResult == unchecked((int)0x80010001))    // RPC_E_CALL_REJECTED
                {
                    if (xmlAttempts < 3)
                        System.Threading.Thread.Sleep(500);
                    else
                        info.XmlError = $"COM busy after {xmlAttempts} attempts: {ex.Message}";
                }
                catch (Exception ex)
                {
                    info.XmlError = ex.Message;
                    xmlSuccess = true; // don't retry non-COM errors
                }
            }

            // Recurse into children if depth allows
            if (currentDepth < maxDepth && item.ChildCount > 0)
            {
                for (int i = 1; i <= item.ChildCount; i++)
                {
                    int childAttempts = 0;
                    bool childSuccess = false;
                    while (!childSuccess && childAttempts < 3)
                    {
                        childAttempts++;
                        try
                        {
                            var child = item.Child[i];
                            var childPath = $"{path}^{child.Name}";
                            info.Children.Add(
                                CaptureNode(child, childPath, currentDepth + 1, maxDepth));
                            childSuccess = true;
                        }
                        catch (System.Runtime.InteropServices.COMException ex)
                            when (ex.HResult == unchecked((int)0x8001010A) ||
                                  ex.HResult == unchecked((int)0x80010001))
                        {
                            if (childAttempts < 3)
                                System.Threading.Thread.Sleep(500);
                            else
                                info.Children.Add(new TreeNodeInfo
                                {
                                    Name = $"[Child {i} COM busy]",
                                    Path = $"{path}^[{i}]",
                                    XmlError = $"COM busy after {childAttempts} attempts: {ex.Message}",
                                    Depth = currentDepth + 1,
                                });
                        }
                        catch (Exception ex)
                        {
                            info.Children.Add(new TreeNodeInfo
                            {
                                Name = $"[Child {i} error]",
                                Path = $"{path}^[{i}]",
                                XmlError = ex.Message,
                                Depth = currentDepth + 1,
                            });
                            childSuccess = true;
                        }
                    }
                }
            }

            return info;
        }
    }
}