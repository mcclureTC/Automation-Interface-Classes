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
    /// </summary>
    public static class PouSubType
    {
        // All values verified against live TwinCAT XAE data unless noted.
        public const int Folder = 601;  // verified — container, not a POU
        public const int Program = 602;  // verified
        public const int Function = 603;  // verified
        public const int FunctionBlock = 604;  // verified
        public const int Enum = 605;  // verified
        public const int Struct = 606;  // verified
        public const int Union = 607;  // verified
        public const int Action = 608;  // from documentation
        public const int Method = 609;  // verified
        public const int MethodOnInterface = 610;  // verified
        public const int Property = 611;  // verified
        public const int PropertyOnInterface = 612;  // verified
        public const int PropertyGet = 613;  // from documentation (child of Property)
        public const int PropertySet = 614;  // from documentation (child of Property)
        public const int Gvl = 615;  // verified
        public const int Transition = 616;  // from documentation
        public const int References = 617;  // verified — skip during tree search
        public const int Interface = 618;  // verified
        public const int Alias = 623;  // verified
        public const int ParameterList = 629;  // verified
        public const int ImportFile = 58;   // import a .TcPou / .TcGvl / .TcDut file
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
        /// <summary>PLC container - all PLC projects live here.</summary>
        public const string Plc = "TIPC";

        /// <summary>I/O devices container.</summary>
        public const string Io = "TIID";

        /// <summary>Routes / ADS settings.</summary>
        public const string Routes = "TIRR";

        /// <summary>System node (tasks, real-time settings).</summary>
        public const string System = "TISM";

        /// <summary>Motion / NC container.</summary>
        public const string Motion = "TINC";

        /// <summary>Safety container.</summary>
        public const string Safety = "TISA";
    }
}