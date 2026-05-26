// =============================================================================
// PlcCodeManager - PLC Code Object Management
// =============================================================================
// SOLID PRINCIPLE: Single Responsibility
// This class handles ONE concern: creating and editing PLC code objects
// (POUs, GVLs, interfaces, methods, properties, actions).
//
// It does NOT handle libraries (that's LibraryManager) or building
// (that's PlcBuildManager). Each concern gets its own class.
//
// BEGINNER NOTE - Why split into multiple manager classes?
// Imagine if one class handled everything about a PLC project. It would
// become hundreds of methods long. Finding anything would be painful, and
// changing one part would risk breaking another. Small, focused classes are
// easier to read, test, and maintain.
// =============================================================================

using System;
using TCatSysManagerLib;   // ITcSmTreeItem, ITcPlcDeclaration, ITcPlcImplementation
using TcAutomationInterface.Core;

namespace TcAutomationInterface.PLC
{
    /// <summary>
    /// Creates and edits PLC code objects: POUs, GVLs, interfaces, methods,
    /// properties, actions.
    ///
    /// All methods follow the same pattern:
    ///   1. Navigate to the correct parent node
    ///   2. Call CreateChild() with the right subtype and vInfo
    ///   3. Return the created item for further use
    /// </summary>
    public class PlcCodeManager : TcManagerBase, IPlcCodeManager
    {
        public PlcCodeManager(TcContext context) : base(context) { }

        // -----------------------------------------------------------------------
        // Programs
        // -----------------------------------------------------------------------

        /// <summary>
        /// Adds a PROGRAM POU to the POUs folder of a PLC project.
        ///
        /// BEGINNER NOTE - params and default values in C#:
        ///   string language = "ST"  means if you don't pass this argument,
        ///   "ST" is used automatically. You can call either:
        ///     AddProgram("MyPLC", "MAIN")        // uses ST
        ///     AddProgram("MyPLC", "MAIN", "LD")  // uses Ladder
        /// </summary>
        public ITcSmTreeItem AddProgram(string plcName, string pouName, string language = IecLanguage.ST)
        {
            ITcSmTreeItem pousFolder = Lookup(PlcPouPath(plcName));
            return pousFolder.CreateChild(pouName, PouSubType.Program, "", (object)language);
        }

        // -----------------------------------------------------------------------
        // Function Blocks
        // -----------------------------------------------------------------------

        /// <summary>
        /// Adds a FUNCTION_BLOCK POU. Function blocks retain state between calls,
        /// making them the most commonly used POU type in TwinCAT.
        /// </summary>
        public ITcSmTreeItem AddFunctionBlock(string plcName, string functionBlockName, string language = IecLanguage.ST)
        {
            ITcSmTreeItem pousFolder = Lookup(PlcPouPath(plcName));
            return pousFolder.CreateChild(functionBlockName, PouSubType.FunctionBlock, "", (object)language);
        }

        /// <summary>
        /// Adds a Function Block that EXTENDS another Function Block (inheritance).
        ///
        /// BEGINNER NOTE - PLC inheritance:
        /// FUNCTION_BLOCK ChildBlock EXTENDS ParentBlock
        /// The child inherits all variables and methods of the parent.
        /// </summary>
        public ITcSmTreeItem AddFunctionBlockExtends(
            string plcName, string functionBlockName, string extendsType, string language = IecLanguage.ST)
        {
            ITcSmTreeItem pousFolder = Lookup(PlcPouPath(plcName));

            // childInfo array for Extends:
            //   [0] = language
            //   [1] = keyword "Extends"
            //   [2] = the type to extend
            string[] childInfo = { language, "Extends", extendsType };
            return pousFolder.CreateChild(functionBlockName, PouSubType.FunctionBlock, "", (object)childInfo);
        }

        /// <summary>
        /// Adds a Function Block that IMPLEMENTS an interface.
        /// </summary>
        public ITcSmTreeItem AddFunctionBlockImplements(
            string plcName, string functionBlockName, string implementsInterface, string language = IecLanguage.ST)
        {
            ITcSmTreeItem pousFolder = Lookup(PlcPouPath(plcName));
            string[] childInfo = { language, "Implements", implementsInterface };
            return pousFolder.CreateChild(functionBlockName, PouSubType.FunctionBlock, "", (object)childInfo);
        }

        // -----------------------------------------------------------------------
        // Functions
        // -----------------------------------------------------------------------

        /// <summary>
        /// Adds a FUNCTION POU. Functions are stateless - they compute a value
        /// and return it without remembering anything between calls.
        /// </summary>
        /// <param name="returnType">The return data type, e.g. "BOOL", "INT", "DINT"</param>
        public ITcSmTreeItem AddFunction(
            string plcName, string fnName, string returnType, string language = IecLanguage.ST)
        {
            ITcSmTreeItem pousFolder = Lookup(PlcPouPath(plcName));

            // For Functions, childInfo MUST include the return type.
            // This is different from Function Blocks where the second element is optional.
            string[] childInfo = { language, returnType };
            return pousFolder.CreateChild(fnName, PouSubType.Function, "", (object)childInfo);
        }

        // -----------------------------------------------------------------------
        // Global Variable Lists (GVLs)
        // -----------------------------------------------------------------------

        /// <summary>
        /// Adds a Global Variable List to a PLC project.
        ///
        /// By default places the GVL in the standard GVLs folder.
        /// Use <paramref name="folderPath"/> to place it in a subfolder,
        /// e.g. "GVLs^IO" places it in a folder called IO inside GVLs.
        ///
        /// GVLs hold variables accessible from any POU in the project.
        /// Use them for machine-wide constants, inputs, or shared state.
        /// </summary>
        /// <param name="folderPath">
        /// Path within the project to the target folder, relative to the project root.
        /// Defaults to "GVLs" — the standard GVL folder.
        /// Example: "GVLs^Drives" places the GVL in a Drives subfolder.
        /// </param>
        /// <param name="declarationText">
        /// Optional initial variable declarations.
        /// Example: "VAR_GLOBAL\n  bStart : BOOL;\nEND_VAR"
        /// </param>
        public ITcSmTreeItem AddGvl(
            string plcName,
            string gvlName,
            string declarationText = "",
            string folderPath = "GVLs")
        {
            string fullPath = $"{PlcProjectPath(plcName)}^{folderPath}";
            ITcSmTreeItem targetFolder = Lookup(fullPath);
            return targetFolder.CreateChild(gvlName, PouSubType.Gvl, "", (object)declarationText);
        }

        // -----------------------------------------------------------------------
        // Interfaces
        // -----------------------------------------------------------------------

        /// <summary>
        /// Adds an INTERFACE definition to a PLC project.
        ///
        /// BEGINNER NOTE - What are interfaces in PLC?
        /// An interface defines a contract: "any Function Block that implements me MUST
        /// provide these methods". This lets you write code that works with
        /// any Function Block implementing the interface, without knowing which specific
        /// one it is. Very useful for swappable machine modules.
        ///
        /// Example:
        ///   INTERFACE IValve
        ///     METHOD Open : BOOL
        ///     METHOD Close : BOOL
        ///   END_INTERFACE
        /// </summary>
        public ITcSmTreeItem AddInterface(string plcName, string interfaceName)
        {
            ITcSmTreeItem projectNode = Lookup(PlcProjectPath(plcName));
            // vInfo = null means no extension of another interface
            return projectNode.CreateChild(interfaceName, PouSubType.Interface, "", (object)null);
        }

        /// <summary>
        /// Adds an interface that extends another interface.
        /// </summary>
        public ITcSmTreeItem AddInterfaceExtends(
            string plcName, string interfaceName, string extendsInterface)
        {
            ITcSmTreeItem projectNode = Lookup(PlcProjectPath(plcName));
            return projectNode.CreateChild(interfaceName, PouSubType.Interface, "", (object)extendsInterface);
        }

        // -----------------------------------------------------------------------
        // Methods
        // -----------------------------------------------------------------------

        /// <summary>
        /// Adds a METHOD to a Function Block or Interface.
        ///
        /// BEGINNER NOTE - What is 'pouPath'?
        /// pouPath is the path within the project tree to the parent Function Block or interface.
        /// For a Function Block named "Pump" in "MyPLC":
        ///   pouPath = "Pump"
        /// The full tree path becomes: TIPC^MyPLC^MyPLC Project^POUs^Pump
        ///
        /// For a Function Block nested in a folder "Drives":
        ///   pouPath = "Drives^Pump"
        /// </summary>
        /// <param name="returnType">Return type, e.g. "BOOL", "INT". Leave empty for no return value.</param>
        /// <param name="accessModifier">e.g. "PUBLIC", "PRIVATE", "PROTECTED". Defaults to PUBLIC.</param>
        public ITcSmTreeItem AddMethod(
            string plcName,
            string pouPath,
            string methodName,
            string returnType = "",
            string accessModifier = "PUBLIC",
            string language = IecLanguage.ST)
        {
            string fullPath = $"{PlcPouPath(plcName)}^{pouPath}";
            ITcSmTreeItem pouNode = Lookup(fullPath);

            // vInfo for Method (per Beckhoff documentation):
            //   [0] = IEC language integer string (e.g. "1" for ST)
            //   [1] = return type (e.g. "BOOL", "" for no return)
            //   [2] = access modifier (e.g. "PUBLIC")
            string[] vInfo = { language, returnType, accessModifier };
            return pouNode.CreateChild(methodName, PouSubType.Method, "", (object)vInfo);
        }

        // -----------------------------------------------------------------------
        // Properties
        // -----------------------------------------------------------------------

        /// <summary>
        /// Adds a PROPERTY to a Function Block.
        ///
        /// BEGINNER NOTE - What is a Property in PLC?
        /// A property provides controlled GET and SET access to a value,
        /// similar to a C# property. This lets you add validation, logging,
        /// or other logic when a value is read or written.
        ///
        /// TwinCAT creates both a GET and SET child automatically.
        /// You can then add code to each via SetImplementation().
        /// </summary>
        public ITcSmTreeItem AddProperty(
            string plcName,
            string pouPath,
            string propName,
            string returnType,
            string accessModifier = "PUBLIC",
            string language = IecLanguage.ST)
        {
            string fullPath = $"{PlcPouPath(plcName)}^{pouPath}";
            ITcSmTreeItem pouNode = Lookup(fullPath);

            // Create the property node.
            ITcSmTreeItem propNode = pouNode.CreateChild(
                propName, PouSubType.Property, "", (object)returnType);

            if (propNode == null)
                throw new InvalidOperationException(
                    $"Failed to create property '{propName}' on '{pouPath}'.");

            // Explicitly create the GET (613) and SET (614) accessor nodes.
            // TwinCAT does not auto-create these — they must be added as children.
            propNode.CreateChild("Get", PouSubType.PropertyGet, "", (object)null);
            propNode.CreateChild("Set", PouSubType.PropertySet, "", (object)null);

            return propNode;
        }

        // -----------------------------------------------------------------------
        // Actions
        // -----------------------------------------------------------------------

        /// <summary>
        /// Adds an ACTION to a Program or Function Block.
        /// Actions share the variable scope of their parent POU.
        /// </summary>
        public ITcSmTreeItem AddAction(
            string plcName, string pouPath, string actionName, string language = IecLanguage.ST)
        {
            string fullPath = $"{PlcPouPath(plcName)}^{pouPath}";
            ITcSmTreeItem pouNode = Lookup(fullPath);
            return pouNode.CreateChild(actionName, PouSubType.Action, "", (object)language);
        }

        // -----------------------------------------------------------------------
        // Structs and Enums (Data Unit Types / DUTs)
        // -----------------------------------------------------------------------

        /// <summary>
        /// Adds a STRUCT data type to a PLC project.
        ///
        /// By default places the struct in the standard DUTs folder.
        /// Use <paramref name="folderPath"/> to place it in a subfolder,
        /// e.g. "DUTs^Motion" places it in a Motion subfolder inside DUTs.
        /// </summary>
        /// <param name="folderPath">
        /// Path within the project to the target folder, relative to the project root.
        /// Defaults to "DUTs" — the standard data types folder.
        /// </param>
        public ITcSmTreeItem AddStruct(
            string plcName,
            string structName,
            string declarationText = "",
            string folderPath = "DUTs")
        {
            string fullPath = $"{PlcProjectPath(plcName)}^{folderPath}";
            ITcSmTreeItem targetFolder = Lookup(fullPath);
            return targetFolder.CreateChild(structName, PouSubType.Struct, "", (object)declarationText);
        }

        /// <summary>
        /// Adds an ENUM data type to a PLC project.
        ///
        /// By default places the enum in the standard DUTs folder.
        /// Use <paramref name="folderPath"/> to place it in a subfolder.
        /// </summary>
        /// <param name="folderPath">
        /// Path within the project to the target folder, relative to the project root.
        /// Defaults to "DUTs" — the standard data types folder.
        /// </param>
        public ITcSmTreeItem AddEnum(
            string plcName,
            string enumName,
            string declarationText = "",
            string folderPath = "DUTs")
        {
            string fullPath = $"{PlcProjectPath(plcName)}^{folderPath}";
            ITcSmTreeItem targetFolder = Lookup(fullPath);
            return targetFolder.CreateChild(enumName, PouSubType.Enum, "", (object)declarationText);
        }

        // -----------------------------------------------------------------------
        // Reading and writing code text
        // -----------------------------------------------------------------------

        /// <summary>
        /// Sets the declaration (VAR block) of a POU.
        ///
        /// BEGINNER NOTE - verbatim strings in C#:
        /// Use @"..." for strings with backslashes or newlines.
        /// Use """...""" (C# 11+) for multiline strings without escape sequences.
        ///
        /// Example declaration:
        ///   "VAR\n  enable : BOOL;\n  counter : INT;\nEND_VAR"
        /// </summary>
        public void SetDeclaration(ITcSmTreeItem item, string declarationText)
        {
            if (item == null) throw new ArgumentNullException(nameof(item));
            var decl = (ITcPlcDeclaration)item;
            decl.DeclarationText = declarationText;
        }

        /// <summary>
        /// Sets the declaration text using a <see cref="PouSearchResult"/>.
        /// Shorthand for: result.DeclarationText = text;
        /// </summary>
        public void SetDeclaration(PouSearchResult result, string declarationText)
        {
            if (result == null) throw new ArgumentNullException(nameof(result));
            result.DeclarationText = declarationText;
        }

        /// <summary>
        /// Sets the implementation (code body) of a POU.
        ///
        /// Example for an ST program body:
        ///   "counter := counter + 1;\nIF counter > 100 THEN\n  counter := 0;\nEND_IF"
        /// </summary>
        public void SetImplementation(ITcSmTreeItem item, string implementationText)
        {
            if (item == null) throw new ArgumentNullException(nameof(item));
            var impl = (ITcPlcImplementation)item;
            impl.ImplementationText = implementationText;
        }

        /// <summary>
        /// Sets the implementation text using a <see cref="PouSearchResult"/>.
        /// Shorthand for: result.ImplementationText = text;
        /// </summary>
        public void SetImplementation(PouSearchResult result, string implementationText)
        {
            if (result == null) throw new ArgumentNullException(nameof(result));
            result.ImplementationText = implementationText;
        }

        /// <summary>
        /// Reads the current declaration text from a POU.
        /// Useful for verifying or displaying existing code.
        /// </summary>
        public string GetDeclaration(ITcSmTreeItem item)
        {
            var decl = (ITcPlcDeclaration)item;
            return decl.DeclarationText;
        }

        /// <summary>
        /// Reads the declaration text using a <see cref="PouSearchResult"/>.
        /// Shorthand for: result.DeclarationText
        /// </summary>
        public string GetDeclaration(PouSearchResult result)
        {
            if (result == null) throw new ArgumentNullException(nameof(result));
            return result.DeclarationText;
        }

        /// <summary>
        /// Reads the current implementation text from a POU.
        /// </summary>
        public string GetImplementation(ITcSmTreeItem item)
        {
            var impl = (ITcPlcImplementation)item;
            return impl.ImplementationText;
        }

        /// <summary>
        /// Reads the implementation text using a <see cref="PouSearchResult"/>.
        /// Shorthand for: result.ImplementationText
        /// </summary>
        public string GetImplementation(PouSearchResult result)
        {
            if (result == null) throw new ArgumentNullException(nameof(result));
            return result.ImplementationText;
        }

        // -----------------------------------------------------------------------
        // Folder management
        // -----------------------------------------------------------------------

        /// <summary>
        /// Creates a folder inside the PLC project tree.
        /// Use folders to organize POUs, e.g. "Drives", "Safety", "HMI".
        /// </summary>
        public ITcSmTreeItem AddFolder(string plcName, string parentPath, string folderName)
        {
            string fullPath = string.IsNullOrEmpty(parentPath)
                ? PlcPouPath(plcName)
                : $"{PlcPouPath(plcName)}^{parentPath}";

            ITcSmTreeItem parent = Lookup(fullPath);
            return parent.CreateChild(folderName, PouSubType.Folder, "", (object)null);
        }

        // -----------------------------------------------------------------------
        // Import from file
        // -----------------------------------------------------------------------

        /// <summary>
        /// Imports an existing POU from a .TcPou, .TcGvl, or .TcDut file.
        /// Useful for applying a library of pre-built template files.
        /// </summary>
        public ITcSmTreeItem ImportPouFile(string plcName, string filePath)
        {
            ITcSmTreeItem projectNode = Lookup(PlcProjectPath(plcName));
            return projectNode.CreateChild("", PouSubType.ImportFile, null, (object)filePath);
        }

        // -----------------------------------------------------------------------
        // POU search
        // -----------------------------------------------------------------------

        /// <summary>
        /// Searches the entire PLC tree (TIPC and all children, recursively)
        /// for the first POU whose name matches pouName (case-insensitive).
        /// Returns null if no match is found.
        ///
        /// The returned <see cref="PouSearchResult"/> can be passed directly
        /// to GetDeclaration(), SetDeclaration(), GetImplementation(), and
        /// SetImplementation().
        ///
        /// BEGINNER NOTE - Why only one result?
        /// IEC 61131-3 does not allow duplicate POU names within a project.
        /// There can therefore only ever be one POU with a given name, making
        /// a single result the correct return type.
        ///
        /// Example:
        ///   var result = codeManager.GetPouByName("CycleHandler");
        ///   if (result != null)
        ///       codeManager.SetImplementation(result.Item, "// new code here");
        /// </summary>
        public PouSearchResult GetPouByName(string pouName)
        {
            if (string.IsNullOrWhiteSpace(pouName))
                throw new ArgumentException("POU name cannot be empty.", nameof(pouName));

            ITcSmTreeItem plcRoot = Lookup(TreePath.Plc);
            return SearchRecursive(plcRoot, pouName, TreePath.Plc);
        }

        // -----------------------------------------------------------------------
        // Private recursive search
        //
        // BEGINNER NOTE - What is recursion?
        // A recursive method calls itself. SearchRecursive() visits a node,
        // checks its children, and for each child that has children of its own,
        // calls itself again on that child. This continues until every node in
        // the tree has been visited or a match is found.
        //
        // Visualised for a small tree:
        //
        //   TIPC
        //   └── MyController
        //       └── MyController Project
        //           └── POUs
        //               ├── Main          ← name matches? check.
        //               ├── Drives        ← folder: recurse into it
        //               │   └── Pump      ← name matches? check.
        //               └── Safety        ← folder: recurse into it
        //                   └── EStop     ← name matches? check.
        //
        // As soon as a match is found it is returned immediately and bubbles
        // back up through all recursive calls without visiting further nodes.
        // -----------------------------------------------------------------------

        private PouSearchResult SearchRecursive(
            ITcSmTreeItem node,
            string targetName,
            string currentPath)
        {
            // Use a manual enumerator rather than foreach so we can retry
            // MoveNext() when the COM server returns RPC_E_SERVERCALL_RETRYLATER.
            // The foreach statement has no retry mechanism — a COMException from
            // MoveNext() breaks the loop and silently skips remaining siblings.
            //
            // BEGINNER NOTE - Why doesn't ComMessageFilter help here?
            // ComMessageFilter intercepts rejected calls made via the COM dispatch
            // mechanism. The IEnumVARIANT.Next() call used by the foreach enumerator
            // bypasses that mechanism and throws directly into managed code instead.
            // We must therefore handle the retry ourselves.
            System.Collections.IEnumerator enumerator;
            try
            {
                enumerator = ((System.Collections.IEnumerable)node).GetEnumerator();
            }
            catch (System.Runtime.InteropServices.COMException)
            {
                return null;
            }

            while (true)
            {
                // Advance the enumerator, retrying if the server is temporarily busy.
                bool hasNext;
                try
                {
                    hasNext = enumerator.MoveNext();
                }
                catch (System.Runtime.InteropServices.COMException ex)
                    when (ex.ErrorCode == unchecked((int)0x8001010A)) // RPC_E_SERVERCALL_RETRYLATER
                {
                    System.Threading.Thread.Sleep(250);
                    continue; // retry MoveNext() on the same position
                }
                catch (System.Runtime.InteropServices.COMException)
                {
                    break; // unrecoverable COM error — stop iterating this node
                }

                if (!hasNext)
                    break;

                ITcSmTreeItem child;
                try
                {
                    child = (ITcSmTreeItem)enumerator.Current;
                }
                catch (System.Runtime.InteropServices.COMException)
                {
                    continue; // can't access this child — skip to next sibling
                }

                // Guard against null — the COM enumerator can return null for
                // a node that exists in the count but whose COM object is not
                // yet initialised or has been removed since the count was read.
                if (child == null)
                    continue;

                string childPath;
                int itemType;
                string childName;

                // Read all properties we need in one guarded block.
                // Any of these can throw RPC_E_SERVERCALL_RETRYLATER on a busy node,
                // or NullReferenceException if the COM object is partially initialised.
                try
                {
                    childName = child.Name;
                    itemType = child.ItemType;
                    childPath = $"{currentPath}^{childName}";
                }
                catch (System.Runtime.InteropServices.COMException)
                {
                    continue; // can't read this child's properties — skip it
                }
                catch (NullReferenceException)
                {
                    continue; // COM object returned null internally — skip it
                }

                // Skip the References node entirely — its children are library
                // reference objects that throw during traversal and can never
                // contain POUs.
                if (itemType == PouSubType.References)
                    continue;

                // Check for a name and type match.
                // ItemType identifies the kind of node (Program, FunctionBlock etc).
                // ItemSubType is always 0 for standard POUs — it is used for
                // subtypes within a category (e.g. different EtherCAT variants)
                // and is not the correct discriminator for POU types.
                if (string.Equals(childName, targetName,
                        StringComparison.OrdinalIgnoreCase)
                    && IsPouItemType(itemType))
                {
                    return new PouSearchResult(child, childPath, itemType);
                }

                // Recurse into children of this node.
                int childCount;
                try { childCount = child.ChildCount; }
                catch (System.Runtime.InteropServices.COMException) { continue; }
                catch (NullReferenceException) { continue; }

                if (childCount > 0)
                {
                    PouSearchResult found = SearchRecursive(child, targetName, childPath);
                    if (found != null)
                        return found;
                }
            }

            return null;
        }

        /// <summary>
        /// Returns true if the given ItemType represents a searchable PLC code
        /// object — i.e. something that has declaration or implementation text
        /// and is meaningful to return from GetPouByName().
        ///
        /// All values verified against live TwinCAT XAE data.
        /// Folders (601) are excluded — they are containers, not code objects.
        /// </summary>
        private static bool IsPouItemType(int itemType)
        {
            switch (itemType)
            {
                case PouSubType.Program:              // 602 — verified
                case PouSubType.Function:             // 603 — verified
                case PouSubType.FunctionBlock:        // 604 — verified
                case PouSubType.Enum:                 // 605 — verified
                case PouSubType.Struct:               // 606 — verified
                case PouSubType.Union:                // 607 — verified
                case PouSubType.Action:               // 608 — from documentation
                case PouSubType.Method:               // 609 — verified
                case PouSubType.MethodOnInterface:    // 610 — verified
                case PouSubType.Property:             // 611 — verified
                case PouSubType.PropertyOnInterface:  // 612 — verified
                case PouSubType.PropertyGet:          // 613 — from documentation (child of Property)
                case PouSubType.PropertySet:          // 614 — from documentation (child of Property)
                case PouSubType.Gvl:                  // 615 — verified
                case PouSubType.Transition:           // 616 — from documentation
                case PouSubType.Interface:            // 618 — verified
                case PouSubType.Alias:                // 623 — verified
                case PouSubType.ParameterList:        // 629 — verified
                    return true;
                default:
                    return false;
            }
        }
    }


    // =========================================================================
    // PouSearchResult - Result model for POU searches
    // =========================================================================

    /// <summary>
    /// Holds the result of a POU search: the tree item, its full tree path,
    /// its subtype, and convenience accessors for the COM interfaces that
    /// expose declaration text, implementation text, and POU-specific data.
    ///
    /// BEGINNER NOTE - Why not just return ITcSmTreeItem?
    /// ITcSmTreeItem alone doesn't tell you WHERE in the tree the item was
    /// found. PouSearchResult carries the tree path alongside the item, which
    /// is useful for logging, debugging, and navigating back to the item.
    ///
    /// BEGINNER NOTE - Why multiple interface properties?
    /// The underlying COM object implements several interfaces simultaneously.
    /// Each interface exposes a different aspect of the POU:
    ///
    ///   ITcSmTreeItem       — tree navigation (Name, ItemSubType, CreateChild)
    ///   ITcPlcDeclaration   — the VAR block text (DeclarationText)
    ///   ITcPlcImplementation— the code body text (ImplementationText)
    ///   ITcPlcPou           — POU-level data (ReturnType, DocumentXml)
    ///
    /// PouSearchResult performs all four QueryInterface casts once at
    /// construction and exposes the results as typed properties, so callers
    /// never need to cast manually.
    /// </summary>
    public sealed class PouSearchResult
    {
        // -----------------------------------------------------------------------
        // Core interfaces — all obtained from the same underlying COM object
        // via QueryInterface at construction time.
        // -----------------------------------------------------------------------

        /// <summary>
        /// The raw tree item. Use this to navigate to children (methods,
        /// properties, actions) or to pass to ITcSysManager18.LookupTreeItem.
        /// </summary>
        public ITcSmTreeItem Item { get; }

        /// <summary>
        /// Provides access to the VAR block of the POU via DeclarationText.
        /// Null if this tree item does not support declaration editing
        /// (e.g. a folder node that was somehow matched).
        /// </summary>
        public ITcPlcDeclaration Declaration { get; }

        /// <summary>
        /// Provides access to the code body of the POU via ImplementationText.
        /// Null for items that have no implementation (e.g. Interfaces, GVLs).
        /// </summary>
        public ITcPlcImplementation Implementation { get; }

        /// <summary>
        /// Provides access to POU-level data:
        ///   ReturnType  — the return type of a Function (empty for FB/Program)
        ///   DocumentXml — the complete XML representation of this POU
        ///
        /// BEGINNER NOTE - What is DocumentXml useful for?
        /// DocumentXml gives you the full serialised POU as TwinCAT XML.
        /// You can read it to inspect structure, save it to a file as a
        /// backup, or write it back (via ITcXmlDocument.DocumentXml setter)
        /// to replace the entire POU in one operation.
        ///
        /// Null if this tree item does not implement ITcPlcPou.
        /// </summary>
        public ITcPlcPou Pou { get; }

        /// <summary>
        /// Full tree path from TIPC to this item, using '^' as separator.
        /// Example: "TIPC^MyController^MyController Project^POUs^Drives^Pump"
        /// </summary>
        public string TreePath { get; }

        /// <summary>
        /// The POU item type as a <see cref="PouSubType"/> constant.
        /// This is the value from <c>ITcSmTreeItem.ItemType</c>, not ItemSubType.
        /// Example: PouSubType.FunctionBlock (604), PouSubType.Program (602).
        /// </summary>
        public int SubType { get; }

        /// <summary>Human-readable description of the POU type, derived from ItemType.
        /// Values marked 'verified' were confirmed against live TwinCAT XAE data.
        /// </summary>
        public string SubTypeName => SubType switch
        {
            PouSubType.Program => "Program",             // 602 verified
            PouSubType.Function => "Function",            // 603 verified
            PouSubType.FunctionBlock => "FunctionBlock",       // 604 verified
            PouSubType.Enum => "Enum",                // 605 verified
            PouSubType.Struct => "Struct",              // 606 verified
            PouSubType.Union => "Union",               // 607 verified
            PouSubType.Action => "Action",              // 608 documentation
            PouSubType.Method => "Method",              // 609 verified
            PouSubType.MethodOnInterface => "Method (Interface)",  // 610 verified
            PouSubType.Property => "Property",            // 611 verified
            PouSubType.PropertyOnInterface => "Property (Interface)",// 612 verified
            PouSubType.PropertyGet => "Property Get",        // 613 documentation
            PouSubType.PropertySet => "Property Set",        // 614 documentation
            PouSubType.Gvl => "GlobalVariableList",  // 615 verified
            PouSubType.Transition => "Transition",          // 616 documentation
            PouSubType.References => "References",          // 617 verified
            PouSubType.Interface => "Interface",           // 618 verified
            PouSubType.Alias => "Alias",               // 623 verified
            PouSubType.ParameterList => "ParameterList",       // 629 verified
            PouSubType.Folder => "Folder",              // 601 verified
            PouSubType.ImportFile => "ImportFile",          // 58
            _ => $"Unknown ({SubType})"
        };

        // -----------------------------------------------------------------------
        // Convenience passthrough properties
        // These avoid the need to go through .Declaration or .Implementation
        // for the most common operations.
        // -----------------------------------------------------------------------

        /// <summary>
        /// The name of the POU, e.g. "Pump", "Main", "CycleHandler".
        /// Shorthand for Item.Name.
        /// </summary>
        public string Name => Item.Name;

        /// <summary>
        /// Gets or sets the declaration (VAR block) text of the POU.
        /// Shorthand for Declaration.DeclarationText.
        /// Throws if this POU does not support declaration editing.
        /// </summary>
        public string DeclarationText
        {
            get => Declaration?.DeclarationText
                ?? throw new InvalidOperationException(
                    $"'{Name}' does not support declaration text.");
            set
            {
                if (Declaration == null)
                    throw new InvalidOperationException(
                        $"'{Name}' does not support declaration text.");
                Declaration.DeclarationText = value;
            }
        }

        /// <summary>
        /// Gets or sets the implementation (code body) text of the POU.
        /// Shorthand for Implementation.ImplementationText.
        /// Throws if this POU has no implementation (e.g. Interface, GVL).
        /// </summary>
        public string ImplementationText
        {
            get => Implementation?.ImplementationText
                ?? throw new InvalidOperationException(
                    $"'{Name}' does not have an implementation body. " +
                    $"Interfaces and GVLs have declarations only.");
            set
            {
                if (Implementation == null)
                    throw new InvalidOperationException(
                        $"'{Name}' does not have an implementation body.");
                Implementation.ImplementationText = value;
            }
        }

        /// <summary>
        /// Gets or sets the return type of a Function.
        /// Empty string for Programs and Function Blocks.
        /// Shorthand for Pou.ReturnType.
        /// Throws if this item does not implement ITcPlcPou.
        /// </summary>
        public string ReturnType
        {
            get => Pou?.ReturnType
                ?? throw new InvalidOperationException(
                    $"'{Name}' does not implement ITcPlcPou.");
            set
            {
                if (Pou == null)
                    throw new InvalidOperationException(
                        $"'{Name}' does not implement ITcPlcPou.");
                Pou.ReturnType = value;
            }
        }

        // -----------------------------------------------------------------------
        // Constructor — performs all QueryInterface casts once.
        // Using 'as' rather than a hard cast means optional interfaces
        // (Implementation, Pou) are null instead of throwing when not supported.
        // -----------------------------------------------------------------------

        internal PouSearchResult(ITcSmTreeItem item, string treePath, int subType)
        {
            Item = item;
            TreePath = treePath;
            SubType = subType;

            // QueryInterface for each interface.
            // 'as' returns null if the COM object does not implement the interface
            // rather than throwing InvalidCastException.
            Declaration = item as ITcPlcDeclaration;
            Implementation = item as ITcPlcImplementation;
            Pou = item as ITcPlcPou;
        }

        /// <summary>
        /// Formats the result as a readable summary, e.g.:
        ///   [FunctionBlock] Pump  →  TIPC^MyController^MyController Project^POUs^Drives^Pump
        /// </summary>
        public override string ToString()
            => $"[{SubTypeName}] {Name}  →  {TreePath}";
    }
}