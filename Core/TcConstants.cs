// =============================================================================
// TcConstants - TwinCAT Automation Interface Constants
// =============================================================================
// Rather than scattering magic numbers throughout the codebase, we collect
// all known subtype values and other constants here.
//
// BEGINNER NOTE - Why avoid magic numbers?
// Compare these two lines:
//   plcContainer.CreateChild("MyPLC", 0, "", "Standard PLC Template");  // bad
//   plcContainer.CreateChild("MyPLC", PlcSubType.NewFromTemplate, "", PlcTemplate.Standard); // good
//
// The second version tells you WHAT the number means without needing a comment.
// =============================================================================

namespace TcAutomationInterface.Core
{
    /// <summary>
    /// SubType values for ITcSmTreeItem.CreateChild() when operating on the
    /// PLC container node (TIPC).
    /// </summary>
    public static class PlcSubType
    {
        /// <summary>Create a new PLC project from a template name or .plcproj path.
        /// Also copies an existing project to the solution directory.</summary>
        public const int NewFromTemplate = 0;

        /// <summary>Move an existing .plcproj to the solution directory.</summary>
        public const int MoveToSolution = 1;

        /// <summary>Use an existing .plcproj at its original location.
        /// Use empty string "" as the project name parameter.</summary>
        public const int UseOriginalLocation = 2;
    }

    /// <summary>
    /// ItemType values for PLC code objects as returned by ITcSmTreeItem.ItemType.
    /// Used with CreateChild() on PLC project nodes, and to identify node kinds
    /// during tree traversal.
    ///
    /// BEGINNER NOTE - ItemType vs ItemSubType:
    /// ItemType  = what kind of object this is (Program, FunctionBlock, Method...)
    ///             This is the field to check when identifying POUs.
    /// ItemSubType = a subcategory within a type. Always 0 for standard POUs.
    ///             Used for things like EtherCAT device variants, not POU kinds.
    ///
    /// SOURCE: Beckhoff TwinCAT 3 Automation Interface documentation
    /// https://infosys.beckhoff.com/content/1033/tc3_automationinterface/242732427.html
    /// </summary>
    public static class PouSubType
    {
        // -----------------------------------------------------------------------
        // Folder
        // -----------------------------------------------------------------------
        /// <summary>Container folder. vInfo: null (not required).</summary>
        public const int Folder = 601;  // verified

        // -----------------------------------------------------------------------
        // POU types (parent: POUs folder or another POU)
        // -----------------------------------------------------------------------

        /// <summary>PROGRAM. vInfo[0]=language (opt), [1]=Extends/Implements (opt), [2]=type name (opt), [3]=Implements (opt), [4]=interface name (opt).</summary>
        public const int Program = 602;  // verified

        /// <summary>FUNCTION. vInfo[0]=language, [1]=return type.</summary>
        public const int Function = 603;  // verified

        /// <summary>FUNCTION_BLOCK. vInfo[0]=language (opt), [1]=Extends/Implements (opt), [2]=type name (opt), [3]=Implements (opt), [4]=interface name (opt).</summary>
        public const int FunctionBlock = 604;  // verified

        /// <summary>ACTION. vInfo[0]=language (opt), [1]=PLCopen XML code (opt).</summary>
        public const int Action = 608;  // verified

        /// <summary>METHOD on a POU. vInfo[0]=language (opt), [1]=return type (opt), [2]=access specifier (opt), [3]=PLCopen XML code (opt).</summary>
        public const int Method = 609;  // verified

        /// <summary>PROPERTY on a POU. vInfo[0]=language, [1]=return type, [2]=access specifier (opt).</summary>
        public const int Property = 611;  // verified

        /// <summary>GET accessor (child of Property). vInfo[0]=language (opt), [1]=access specifier (opt), [2]=PLCopen XML code (opt).</summary>
        public const int PropertyGet = 613;  // verified

        /// <summary>SET accessor (child of Property). vInfo[0]=language (opt), [1]=access specifier (opt), [2]=PLCopen XML code (opt).</summary>
        public const int PropertySet = 614;  // verified

        /// <summary>TRANSITION (used in SFC). vInfo[0]=language (opt), [1]=PLCopen XML code (opt).</summary>
        public const int Transition = 616;  // verified

        /// <summary>UML class diagram. vInfo: null (not required).</summary>
        public const int UmlClassDiagram = 631;  // from documentation

        // -----------------------------------------------------------------------
        // DUT types (parent: DUTs folder)
        // -----------------------------------------------------------------------

        /// <summary>ENUM. vInfo[0]=declaration text (opt).</summary>
        public const int Enum = 605;  // verified

        /// <summary>STRUCT. vInfo[0]=declaration text (opt).</summary>
        public const int Struct = 606;  // verified

        /// <summary>UNION. vInfo[0]=declaration text (opt).</summary>
        public const int Union = 607;  // verified

        /// <summary>ALIAS. vInfo[0]=declaration text (opt).</summary>
        public const int Alias = 623;  // verified

        // -----------------------------------------------------------------------
        // GVL types (parent: GVLs folder)
        // -----------------------------------------------------------------------

        /// <summary>Global Variable List. vInfo[0]=declaration text (opt).</summary>
        public const int Gvl = 615;  // verified

        /// <summary>Parameter List. vInfo[0]=declaration text (opt).</summary>
        public const int ParameterList = 629;  // verified

        // -----------------------------------------------------------------------
        // Interface types (parent: project root or Interface node)
        // -----------------------------------------------------------------------

        /// <summary>INTERFACE. vInfo[0]=extend type (opt).</summary>
        public const int Interface = 618;  // verified

        /// <summary>METHOD on an Interface. vInfo[0]=return type.</summary>
        public const int MethodOnInterface = 610;  // verified

        /// <summary>PROPERTY on an Interface. vInfo[0]=return type.</summary>
        public const int PropertyOnInterface = 612;  // verified

        /// <summary>GET accessor on an Interface property (ItemType 654). vInfo: null (not required).</summary>
        public const int PropertyGetOnInterface = 654;  // verified

        /// <summary>SET accessor on an Interface property (ItemType 655). vInfo: null (not required).</summary>
        public const int PropertySetOnInterface = 655;  // verified

        /// <summary>
        /// PLC Project node — the .plcproj container inside TIPC.
        /// Verified: ItemType=56, ItemSubTypeName="Plc Project".
        /// Path pattern: TIPC^{PlcName}
        /// Children: 1 (the PLC project root)
        /// </summary>
        public const int PlcProject = 56;   // verified — child of TIPC

        /// <summary>
        /// Tasks container node (TIRT).
        /// Verified: ItemType=16, Name="Tasks", contains PlcTask children.
        /// </summary>
        public const int TasksContainer = 16;   // verified — TIRT node

        /// <summary>
        /// Task node — child of Tasks container (TIRT).
        /// Verified: ItemType=1, SubType=1 for PlcTask.
        /// XML contains TaskDef: Priority, AmsPort, CycleTime, AutoStart, CpuAffinity.
        /// </summary>
        public const int Task = 1;    // verified — PlcTask

        /// <summary>Visualization object. vInfo: null (not required).</summary>
        public const int Visualization = 619;  // from documentation

        // -----------------------------------------------------------------------
        // Special / internal
        // -----------------------------------------------------------------------

        /// <summary>References node — skip during recursive tree search (throws RPC_E_SERVERCALL_RETRYLATER).</summary>
        public const int References = 617;  // verified

        /// <summary>Used with CreateChild to import a .TcPOU, .TcGVL, or .TcDUT file.</summary>
        public const int ImportFile = 58;   // verified
    }

    /// <summary>
    /// SubType values for I/O devices.
    /// </summary>
    public static class IoSubType
    {
        public const int EtherCatMaster = 111;
        public const int EtherCatSlave = 130;
        public const int EtherCatDevice = 9099; // boxes and terminals
    }

    /// <summary>
    /// IEC 61131-3 programming language identifiers for use as vInfo[0]
    /// in POU CreateChild() calls.
    ///
    /// These are the IECLANGUAGETYPES integer values as defined in TCatSysManagerLib.
    /// They must be passed as strings in the vInfo array.
    /// Source: https://infosys.beckhoff.com/content/1033/tc3_automationinterface/242861707.html
    /// </summary>
    public static class IecLanguage
    {
        public const string None = "0";  // IECLANGUAGE_NONE
        public const string ST = "1";  // IECLANGUAGE_ST  — Structured Text (most common)
        public const string IL = "2";  // IECLANGUAGE_IL  — Instruction List
        public const string SFC = "3";  // IECLANGUAGE_SFC — Sequential Function Chart
        public const string FBD = "4";  // IECLANGUAGE_FBD — Function Block Diagram
        public const string CFC = "5";  // IECLANGUAGE_CFC — Continuous Function Chart
        public const string LD = "6";  // IECLANGUAGE_LD  — Ladder Diagram
    }

    /// <summary>
    /// Resolves paths to Beckhoff PLC project templates installed under
    /// C:\ProgramData\Beckhoff\TwinCAT\PlcEngineering\PlcTemplates\
    ///
    /// Templates are versioned folders (e.g. 1.1.0.1) and each contains
    /// a named subfolder with a .plcproj file of the same name:
    ///
    ///   PlcTemplates\
    ///     1.1.0.1\
    ///       Standard PLC Template\
    ///         Standard PLC Template.plcproj   ← this is what CreateChild needs
    ///       Empty PLC Template\
    ///         Empty PLC Template.plcproj
    ///
    /// The resolver enumerates version folders and picks the highest one,
    /// so the path remains correct after TwinCAT template updates.
    /// </summary>
    public static class PlcTemplate
    {
        // -----------------------------------------------------------------------
        // Well-known template names — these subfolder names are stable across
        // TwinCAT versions even though the version number in the path changes.
        // -----------------------------------------------------------------------

        public const string StandardTemplateName = "Standard PLC Template";
        public const string EmptyTemplateName = "Empty PLC Template";

        private const string TemplateRoot =
            @"C:\ProgramData\Beckhoff\TwinCAT\PlcEngineering\PlcTemplates";

        // -----------------------------------------------------------------------
        // Lazily resolved paths — computed on first access, then cached.
        //
        // BEGINNER NOTE - What is 'static readonly' vs 'const'?
        // 'const' is computed at compile time — the value must be a literal.
        // 'static readonly' is computed once at runtime when first accessed.
        // We use 'static readonly' here because the path depends on what is
        // installed on the machine, which is only known at runtime.
        //
        // BEGINNER NOTE - What is Lazy<T>?
        // Lazy<T> defers execution of a function until the value is first read.
        // The function runs exactly once and the result is cached for all future
        // accesses. This means the disk scan only happens when you first use
        // PlcTemplate.Standard, not when the application starts.
        // -----------------------------------------------------------------------

        private static readonly Lazy<string> _standard = new Lazy<string>(
            () => Resolve(StandardTemplateName));

        private static readonly Lazy<string> _empty = new Lazy<string>(
            () => Resolve(EmptyTemplateName));

        /// <summary>
        /// Full path to the Standard PLC Template .plcproj file.
        /// Resolved from the highest installed version under ProgramData.
        /// Example: C:\ProgramData\Beckhoff\TwinCAT\PlcEngineering\PlcTemplates\1.1.0.1\Standard PLC Template\Standard PLC Template.plcproj
        /// </summary>
        public static string Standard => _standard.Value;

        /// <summary>
        /// Full path to the Empty PLC Template .plcproj file.
        /// Resolved from the highest installed version under ProgramData.
        /// </summary>
        public static string Empty => _empty.Value;

        /// <summary>
        /// Returns the full path to the .plcproj file for the named template,
        /// using the highest installed version of the template.
        ///
        /// Throws <see cref="InvalidOperationException"/> if no version of the
        /// template can be found — indicating TwinCAT is not installed or the
        /// ProgramData templates have been removed.
        /// </summary>
        /// <param name="templateName">
        /// The template folder name, e.g. "Standard PLC Template"
        /// </param>
        public static string Resolve(string templateName)
        {
            if (!System.IO.Directory.Exists(TemplateRoot))
                throw new InvalidOperationException(
                    $"TwinCAT PLC template root not found: {TemplateRoot}\n" +
                    $"Check that TwinCAT XAE is installed.");

            // Enumerate version folders (e.g. 1.0.0.0, 1.1.0.1) and sort by
            // parsed Version descending to find the highest installed version.
            string latestPath = null;
            Version latestVersion = null;

            foreach (string versionDir in System.IO.Directory.GetDirectories(TemplateRoot))
            {
                string folderName = System.IO.Path.GetFileName(versionDir);

                // Skip any folder whose name is not a valid version number.
                if (!Version.TryParse(folderName, out Version version))
                    continue;

                string candidate = System.IO.Path.Combine(
                    versionDir, templateName, $"{templateName}.plcproj");

                // Only consider this version if the .plcproj actually exists.
                if (!System.IO.File.Exists(candidate))
                    continue;

                if (latestVersion == null || version > latestVersion)
                {
                    latestVersion = version;
                    latestPath = candidate;
                }
            }

            if (latestPath == null)
                throw new InvalidOperationException(
                    $"PLC template '{templateName}' not found under: {TemplateRoot}\n" +
                    $"Check that the TwinCAT PLC Engineering component is installed.");

            return latestPath;
        }
    }

    /// <summary>
    /// Common TwinCAT tree root path identifiers.
    /// </summary>
    public static class TreePath
    {
        // -----------------------------------------------------------------------
        // Source: Beckhoff TwinCAT 3 Automation Interface official documentation
        // These are the official shortcut paths for LookupTreeItem.
        // -----------------------------------------------------------------------

        /// <summary>
        /// PLC Configuration root.
        /// Official shortcut: "PLC Configuration"
        /// Verified: ItemType=14, Name="PLC"
        /// </summary>
        public const string Plc = "TIPC";  // verified

        /// <summary>
        /// I/O Configuration root.
        /// Official shortcut: "I/O Configuration"
        /// Verified: ItemType=14 (same as TIPC), Name="I/O"
        /// NOTE: ItemType=14 is shared with PLC Configuration (TIPC).
        /// </summary>
        public const string Io = "TIIC";  // verified — ItemType 14

        /// <summary>
        /// I/O Devices — child of I/O Configuration (TIIC).
        /// Official shortcut: "I/O Configuration^I/O Devices"
        /// Verified: ItemType=17, Name="Devices"
        /// </summary>
        public const string IoDevices = "TIID";  // verified — ItemType 17

        /// <summary>
        /// Real-Time Configuration root.
        /// Official shortcut: "Real-Time Configuration"
        /// Verified: ItemType=0, Name="SYSTEM"
        /// Contains: AmsAddress, BootSettings
        /// Only present after ActivateConfiguration.
        /// </summary>
        public const string RealTimeConfig = "TIRC";  // verified — ItemType 0

        /// <summary>Alias for RealTimeConfig — kept for compatibility.</summary>
        public const string System = "TIRC";

        /// <summary>
        /// Route Settings — child of Real-Time Configuration (TIRC).
        /// Official shortcut: "Real-Time Configuration^Route Settings"
        /// Verified: ItemType=31, Name="Routes"
        /// Contains: ActualRoutes, StaticRoutes (with TLS certificates)
        /// </summary>
        public const string Routes = "TIRR";  // verified — ItemType 31

        /// <summary>
        /// Additional Tasks — child of Real-Time Configuration (TIRC).
        /// Official shortcut: "Real-Time Configuration^Additional Tasks"
        /// Verified: ItemType=16, Name="Tasks", Children=1
        /// Child: PlcTask (ItemType=1, SubType=1) — contains TaskDef with
        /// Priority, AmsPort=350, CycleTime=100000, AutoStart, CpuAffinity.
        /// </summary>
        public const string Tasks = "TIRT";  // verified — ItemType 16

        /// <summary>
        /// Real-Time Settings — child of Real-Time Configuration (TIRC).
        /// Official shortcut: "Real-Time Configuration^Real-Time Settings"
        /// Verified: ItemType=31, Name="Real-Time"
        /// Contains: RTimeSetDef — CPU config, load limits, affinity
        /// </summary>
        public const string RealTime = "TIRS";  // verified — ItemType 31

        /// <summary>
        /// NC Configuration root.
        /// Official shortcut: "NC Configuration"
        /// Verified: ItemType=19, Name="MOTION"
        /// </summary>
        public const string Motion = "TINC";  // verified — ItemType 19

        /// <summary>
        /// CNC Configuration root.
        /// Official shortcut: "CNC Configuration"
        /// Verified: returns same data as TINC (PathName=TINC, Name=MOTION,
        /// ItemType=19) — TICC appears to be an alias for NC Configuration.
        /// </summary>
        public const string Cnc = "TICC";  // verified — alias for TINC

        /// <summary>
        /// CAM Configuration root.
        /// Official shortcut: "CAM Configuration"
        /// Verified: ItemType=200, Name="CAM", PathName="CAM"
        /// LEGACY: This is a legacy item — no further exploration needed.
        /// </summary>
        public const string Cam = "TIAC";  // verified — legacy, ItemType 200

        /// <summary>
        /// Safety container.
        /// Node is not returned by LookupTreeItem on a standard project —
        /// may require safety hardware or software to be configured before
        /// the node appears. Children will be discoverable once safety
        /// configuration is added.
        /// </summary>
        public const string Safety = "TISA";  // not found on standard project

        /// <summary>
        /// Vision container.
        /// Node is not returned by LookupTreeItem on a standard project —
        /// may require vision hardware or software to be configured before
        /// the node appears. Children will be discoverable once vision
        /// configuration is added.
        /// </summary>
        public const string Vision = "TIVI";  // not found on standard project

        /// <summary>
        /// Analytics container.
        /// Verified: ItemType=100, Name="ANALYTICS"
        /// Commands section contains dynamic GUIDs — never hardcode them.
        /// </summary>
        public const string Analytics = "TIAN";  // verified — ItemType 100
    }
}