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

        /// <summary>
        /// Adds a PROGRAM that EXTENDS another program.
        /// vInfo: [0]=language, [1]="Extends", [2]=program name to extend.
        /// </summary>
        public ITcSmTreeItem AddProgramExtends(
            string plcName, string pouName, string extendsType, string language = IecLanguage.ST)
        {
            ITcSmTreeItem pousFolder = Lookup(PlcPouPath(plcName));
            string[] childInfo = { language, "Extends", extendsType };
            return pousFolder.CreateChild(pouName, PouSubType.Program, "", (object)childInfo);
        }

        /// <summary>
        /// Adds a PROGRAM that IMPLEMENTS an interface.
        /// vInfo: [0]=language, [1]="Implements", [2]=interface name.
        /// </summary>
        public ITcSmTreeItem AddProgramImplements(
            string plcName, string pouName, string implementsInterface, string language = IecLanguage.ST)
        {
            ITcSmTreeItem pousFolder = Lookup(PlcPouPath(plcName));
            string[] childInfo = { language, "Implements", implementsInterface };
            return pousFolder.CreateChild(pouName, PouSubType.Program, "", (object)childInfo);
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
        ///
        /// The FB declaration will contain the IMPLEMENTS keyword referencing
        /// the interface. However, unlike the TcXaeShell IDE, the automation
        /// interface does NOT automatically generate stub methods and properties
        /// for the interface members — they must be added explicitly using
        /// <see cref="AddMethod"/> and <see cref="AddProperty"/> after creation.
        ///
        /// Example workflow:
        ///   1. AddInterface("MyPlc", "IDrive")
        ///   2. AddMethodOnInterface("MyPlc", "IDrive", "Enable", "BOOL")
        ///   3. AddFunctionBlockImplements("MyPlc", "FB_Drive", "IDrive")
        ///   4. AddMethod("MyPlc", "FB_Drive", "Enable", "BOOL")  // stub — manual
        ///   5. SetImplementation on the FB method
        /// </summary>
        public ITcSmTreeItem AddFunctionBlockImplements(
            string plcName, string functionBlockName, string implementsInterface, string language = IecLanguage.ST)
        {
            ITcSmTreeItem pousFolder = Lookup(PlcPouPath(plcName));
            string[] childInfo = { language, "Implements", implementsInterface };
            return pousFolder.CreateChild(functionBlockName, PouSubType.FunctionBlock, "", (object)childInfo);
        }

        /// <summary>
        /// Adds a Function Block that both EXTENDS a parent and IMPLEMENTS an interface.
        ///
        /// vInfo format (per documentation):
        ///   [0] = language
        ///   [1] = "Extends"
        ///   [2] = name of the FB to extend
        ///   [3] = "Implements"
        ///   [4] = name of the interface to implement
        /// </summary>
        public ITcSmTreeItem AddFunctionBlockExtendsAndImplements(
            string plcName,
            string functionBlockName,
            string extendsType,
            string implementsInterface,
            string language = IecLanguage.ST)
        {
            ITcSmTreeItem pousFolder = Lookup(PlcPouPath(plcName));
            string[] childInfo = { language, "Extends", extendsType, "Implements", implementsInterface };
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
            Iec61131Identifier.Validate(gvlName, nameof(gvlName));
            string fullPath = $"{PlcProjectPath(plcName)}^{folderPath}";
            ITcSmTreeItem targetFolder = Lookup(fullPath);

            string initialDecl = string.IsNullOrWhiteSpace(declarationText)
                ? "VAR_GLOBAL\nEND_VAR"
                : declarationText;

            return targetFolder.CreateChild(gvlName, PouSubType.Gvl, "",
                (object)initialDecl);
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
            Iec61131Identifier.Validate(interfaceName, nameof(interfaceName));
            ITcSmTreeItem projectNode = Lookup(PlcProjectPath(plcName));
            return projectNode.CreateChild(interfaceName, PouSubType.Interface, "", (object)null);
        }

        /// <summary>
        /// Adds an interface that extends another interface.
        /// </summary>
        public ITcSmTreeItem AddInterfaceExtends(
            string plcName, string interfaceName, string extendsInterface)
        {
            Iec61131Identifier.Validate(interfaceName, nameof(interfaceName));
            ITcSmTreeItem projectNode = Lookup(PlcProjectPath(plcName));
            return projectNode.CreateChild(interfaceName, PouSubType.Interface, "", (object)extendsInterface);
        }

        // -----------------------------------------------------------------------
        // Methods
        // -----------------------------------------------------------------------

        /// <summary>
        /// Adds a method declaration to an interface (ItemType 610).
        ///
        /// Interface methods define the contract — signature only, no body.
        /// Any function block that implements the interface must provide a
        /// matching method body.
        ///
        /// IMPORTANT: Unlike the TcXaeShell IDE, the automation interface does
        /// NOT automatically generate stub methods on function blocks when they
        /// implement an interface. Stubs must be added manually using AddMethod().
        ///
        /// NOTE: vInfo for interface methods (610) does not accept a string array
        /// like regular methods (609). Pass just the return type as a plain string.
        /// </summary>
        public ITcSmTreeItem AddMethodOnInterface(
            string plcName,
            string interfaceName,
            string methodName,
            string returnType = "",
            string accessModifier = "PUBLIC",
            string language = IecLanguage.ST)
        {
            // Interfaces are at project root level, not inside the POUs folder.
            // NOTE: Unlike regular methods (609), interface methods (610) do not
            // accept a string[] for vInfo. Pass just the return type as a plain
            // string — the same pattern that works for properties.
            string fullPath = $"{PlcProjectPath(plcName)}^{interfaceName}";
            ITcSmTreeItem ifaceNode = Lookup(fullPath);

            return ifaceNode.CreateChild(
                methodName, PouSubType.MethodOnInterface, "", (object)returnType);
        }

        /// <summary>
        /// Adds a property declaration to an interface (ItemType 612).
        ///
        /// Interface properties define the contract — GET and SET accessor stubs
        /// are created on any function block that implements the interface.
        /// </summary>
        public ITcSmTreeItem AddPropertyOnInterface(
            string plcName,
            string interfaceName,
            string propertyName,
            string returnType,
            string accessModifier = "PUBLIC",
            string language = IecLanguage.ST)
        {
            // Interfaces are at project root level, not inside the POUs folder.
            string fullPath = $"{PlcProjectPath(plcName)}^{interfaceName}";
            ITcSmTreeItem ifaceNode = Lookup(fullPath);

            ITcSmTreeItem propNode = ifaceNode.CreateChild(
                propertyName, PouSubType.PropertyOnInterface, "",
                (object)returnType);

            if (propNode == null)
                throw new InvalidOperationException(
                    $"Failed to create property '{propertyName}' on interface '{interfaceName}'.");

            // Interface property accessors use different ItemTypes than FB property accessors:
            //   PropertyGetOnInterface = 654  (Retrieve property on Interface)
            //   PropertySetOnInterface = 655  (Set property on Interface)
            // No vInfo parameter required — pass null.
            propNode.CreateChild("Get", PouSubType.PropertyGetOnInterface, "", (object)null);
            propNode.CreateChild("Set", PouSubType.PropertySetOnInterface, "", (object)null);

            return propNode;
        }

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
            Iec61131Identifier.Validate(actionName, nameof(actionName));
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
            Iec61131Identifier.Validate(structName, nameof(structName));
            string fullPath = $"{PlcProjectPath(plcName)}^{folderPath}";
            ITcSmTreeItem targetFolder = Lookup(fullPath);

            // When declarationText is empty, TwinCAT may create an Alias (623)
            // instead of a Struct (606). Providing the TYPE wrapper ensures the
            // correct node type is created.
            string initialDecl = string.IsNullOrWhiteSpace(declarationText)
                ? $"TYPE {structName} :\nSTRUCT\nEND_STRUCT\nEND_TYPE"
                : declarationText;

            return targetFolder.CreateChild(structName, PouSubType.Struct, "",
                (object)initialDecl);
        }

        /// <summary>
        /// Adds a STRUCT that extends (inherits from) another struct.
        ///
        /// The derived struct receives all members of the parent and can
        /// add its own. This is the struct equivalent of function block
        /// inheritance.
        ///
        /// Example: ST_PumpExtended EXTENDS ST_PumpBase
        /// </summary>
        /// <param name="extendsStruct">
        /// The name of the struct to extend, e.g. "ST_PumpBase".
        /// </param>
        public ITcSmTreeItem AddStructExtends(
            string plcName,
            string structName,
            string extendsStruct,
            string folderPath = "DUTs")
        {
            Iec61131Identifier.Validate(structName, nameof(structName));
            string fullPath = $"{PlcProjectPath(plcName)}^{folderPath}";
            ITcSmTreeItem targetFolder = Lookup(fullPath);

            string decl =
                $"TYPE {structName} EXTENDS {extendsStruct} :\n" +
                $"STRUCT\n" +
                $"END_STRUCT\n" +
                $"END_TYPE";

            return targetFolder.CreateChild(structName, PouSubType.Struct, "",
                (object)decl);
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
            Iec61131Identifier.Validate(enumName, nameof(enumName));
            string fullPath = $"{PlcProjectPath(plcName)}^{folderPath}";
            ITcSmTreeItem targetFolder = Lookup(fullPath);

            string initialDecl = string.IsNullOrWhiteSpace(declarationText)
                ? $"TYPE {enumName} :\n(\n    Undefined := 0\n);\nEND_TYPE"
                : declarationText;

            return targetFolder.CreateChild(enumName, PouSubType.Enum, "",
                (object)initialDecl);
        }

        /// <summary>
        /// Adds an ALIAS data type to a PLC project.
        ///
        /// An alias creates a new named type that is identical to an existing type.
        /// The <paramref name="baseType"/> can be:
        ///   - A standard data type: INT, WORD, REAL, BOOL, DATE, STRING, etc.
        ///   - Any structured type defined in the project or referenced libraries:
        ///     a STRUCT, ENUM, UNION, INTERFACE, or FUNCTION_BLOCK.
        ///
        /// Examples:
        ///   AddAlias("MyPlc", "T_Speed",      "REAL")          — primitive alias
        ///   AddAlias("MyPlc", "T_PumpConfig",  "ST_PumpConfig") — struct alias
        ///   AddAlias("MyPlc", "T_Motor",       "FB_Motor")      — FB alias
        ///
        /// By default places the alias in the standard DUTs folder.
        /// </summary>
        /// <param name="baseType">
        /// The type this alias refers to. Can be any standard data type
        /// (e.g. "REAL", "INT", "WORD", "DATE") or any structured type
        /// (e.g. "ST_PumpConfig", "FB_Motor", "IValve", "E_State").
        /// </param>
        public ITcSmTreeItem AddAlias(
            string plcName,
            string aliasName,
            string baseType = "BOOL",
            string folderPath = "DUTs")
        {
            Iec61131Identifier.Validate(aliasName, nameof(aliasName));
            string fullPath = $"{PlcProjectPath(plcName)}^{folderPath}";
            ITcSmTreeItem targetFolder = Lookup(fullPath);

            // The declaration defines the alias relationship.
            // TwinCAT uses the declaration content to determine the DUT type.
            string decl = $"TYPE {aliasName} : {baseType};\nEND_TYPE";

            return targetFolder.CreateChild(aliasName, PouSubType.Alias, "",
                (object)decl);
        }

        /// <summary>
        /// Adds a UNION data type to a PLC project.
        ///
        /// A union allows multiple variables to share the same memory location.
        /// All members of a union start at the same address — the size of the
        /// union is the size of its largest member.
        ///
        /// By default places the union in the standard DUTs folder.
        /// Use <paramref name="folderPath"/> to place it in a subfolder.
        /// </summary>
        public ITcSmTreeItem AddUnion(
            string plcName,
            string unionName,
            string declarationText = "",
            string folderPath = "DUTs")
        {
            Iec61131Identifier.Validate(unionName, nameof(unionName));
            string fullPath = $"{PlcProjectPath(plcName)}^{folderPath}";
            ITcSmTreeItem targetFolder = Lookup(fullPath);

            string initialDecl = string.IsNullOrWhiteSpace(declarationText)
                ? $"TYPE {unionName} :\nUNION\nEND_UNION\nEND_TYPE"
                : declarationText;

            return targetFolder.CreateChild(unionName, PouSubType.Union, "",
                (object)initialDecl);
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
            // parentPath is relative to the project root (not the POUs folder).
            // e.g. "GVLs", "DUTs", "POUs", "POUs^Drives"
            string fullPath = string.IsNullOrEmpty(parentPath)
                ? PlcProjectPath(plcName)
                : $"{PlcProjectPath(plcName)}^{parentPath}";

            ITcSmTreeItem parent = Lookup(fullPath);
            return parent.CreateChild(folderName, PouSubType.Folder, "", (object)null);
        }

        // -----------------------------------------------------------------------
        // Delete
        // -----------------------------------------------------------------------

        /// <summary>
        /// Deletes a child node from its parent using ITcSmTreeItem.DeleteChild.
        ///
        /// Common uses:
        ///   - Remove a SET accessor from an interface property to make it read-only
        ///   - Remove a GET accessor from an interface property to make it write-only
        ///   - Remove a method or property that is no longer needed
        ///
        /// NOTE: The child is identified by name. The parent must be a valid
        /// ITcSmTreeItem that supports DeleteChild (e.g. a property node,
        /// a POU node, or a folder node).
        /// </summary>
        /// <param name="parentPath">Full tree path to the parent node.</param>
        /// <param name="childName">Display name of the child to delete.</param>
        public void DeleteChild(string parentPath, string childName)
        {
            ValidateNotEmpty(parentPath, nameof(parentPath));
            ValidateNotEmpty(childName, nameof(childName));

            ITcSmTreeItem parent = Lookup(parentPath);
            parent.DeleteChild(childName);
        }

        /// <summary>
        /// Removes the SET accessor from an interface property, making it read-only.
        ///
        /// This is the standard pattern for defining a read-only property on a
        /// TwinCAT interface — the SET accessor (ItemType 655) is deleted, leaving
        /// only the GET accessor (ItemType 654).
        ///
        /// After removing SET from the interface, call ImplementInterfaces() on
        /// any FBs that implement the interface — the FB's SET accessor will be
        /// detected as an extra member (not on the interface) and reported.
        /// </summary>
        /// <param name="plcName">Name of the PLC project.</param>
        /// <param name="interfaceName">Name of the interface, e.g. "IDrive".</param>
        /// <param name="propertyName">Name of the property, e.g. "IsEnabled".</param>
        public void RemovePropertySetFromInterface(
            string plcName,
            string interfaceName,
            string propertyName)
        {
            ValidateNotEmpty(plcName, nameof(plcName));
            ValidateNotEmpty(interfaceName, nameof(interfaceName));
            ValidateNotEmpty(propertyName, nameof(propertyName));

            string propPath =
                $"TIPC^{plcName}^{plcName} Project^{interfaceName}^{propertyName}";
            ITcSmTreeItem prop = Lookup(propPath);
            prop.DeleteChild("Set");
        }

        /// <summary>
        /// Removes the GET accessor from an interface property, making it write-only.
        /// Write-only properties are uncommon but supported.
        /// </summary>
        public void RemovePropertyGetFromInterface(
            string plcName,
            string interfaceName,
            string propertyName)
        {
            ValidateNotEmpty(plcName, nameof(plcName));
            ValidateNotEmpty(interfaceName, nameof(interfaceName));
            ValidateNotEmpty(propertyName, nameof(propertyName));

            string propPath =
                $"TIPC^{plcName}^{plcName} Project^{interfaceName}^{propertyName}";
            ITcSmTreeItem prop = Lookup(propPath);
            prop.DeleteChild("Get");
        }



        /// <summary>
        /// Result of an ImplementInterfaces operation — lists what was added
        /// and what differences were found between existing stubs and the interface.
        /// </summary>
        public class ImplementInterfacesResult
        {
            /// <summary>Methods and properties added to the FB.</summary>
            public List<string> Added { get; } = new List<string>();

            /// <summary>
            /// Members that already existed on the FB but differed from the
            /// interface definition — these have been updated to match.
            /// e.g. return type changed on the interface after the FB was created.
            /// </summary>
            public List<string> Differences { get; } = new List<string>();

            /// <summary>Members that already existed and matched — skipped.</summary>
            public List<string> Skipped { get; } = new List<string>();

            public bool HasDifferences => Differences.Count > 0;

            public override string ToString()
            {
                var sb = new System.Text.StringBuilder();
                if (Added.Count > 0)
                {
                    sb.AppendLine($"  Added ({Added.Count}):");
                    foreach (var s in Added) sb.AppendLine($"    + {s}");
                }
                if (Differences.Count > 0)
                {
                    sb.AppendLine($"  Differences ({Differences.Count}):");
                    foreach (var s in Differences) sb.AppendLine($"    ! {s}");
                }
                if (Skipped.Count > 0)
                {
                    sb.AppendLine($"  Skipped — already exist ({Skipped.Count}):");
                    foreach (var s in Skipped) sb.AppendLine($"    = {s}");
                }
                return sb.ToString();
            }
        }

        /// <summary>
        /// Implements all interfaces declared in a Function Block's IMPLEMENTS
        /// clause by adding stub methods and properties for any members that
        /// do not already exist on the FB.
        ///
        /// This replicates the IDE's "Implement Interfaces" context menu command
        /// via pure automation — works in both IDE and Standalone System Manager.
        ///
        /// Behaviour:
        /// - Methods: added with correct return type; body left empty
        /// - Properties: GET and/or SET added based on what the interface defines
        /// - Existing members: skipped (not modified)
        /// - Differences: reported in the result but not modified
        ///
        /// The language for all stubs is Structured Text (ST).
        /// </summary>
        /// <param name="plcName">Name of the PLC project.</param>
        /// <param name="functionBlockName">Name of the FB.</param>
        /// <returns>
        /// An <see cref="ImplementInterfacesResult"/> describing what was added,
        /// skipped, and any differences found between existing stubs and the
        /// interface definition.
        /// </returns>
        public ImplementInterfacesResult ImplementInterfaces(
            string plcName,
            string functionBlockName)
        {
            ValidateNotEmpty(plcName, nameof(plcName));
            ValidateNotEmpty(functionBlockName, nameof(functionBlockName));

            var result = new ImplementInterfacesResult();

            // Step 1: Find the FB and read its IMPLEMENTS clause
            string fbPath = $"{PlcPouPath(plcName)}^{functionBlockName}";
            ITcSmTreeItem fbItem = Lookup(fbPath);

            string declaration = GetDeclaration(fbItem);
            var interfaceNames = ParseImplementsClause(declaration);

            if (interfaceNames.Count == 0)
                return result; // Nothing to implement

            // Step 2: Collect existing member names on the FB for quick lookup
            var existingMembers = GetExistingMemberNames(fbItem);

            // Step 3: For each interface, read its members and add stubs
            foreach (string interfaceName in interfaceNames)
            {
                string ifacePath = FindInterfacePath(plcName, interfaceName);
                if (ifacePath == null) continue;

                ITcSmTreeItem ifaceItem = TryLookup(ifacePath);
                if (ifaceItem == null) continue;

                ProcessInterfaceMembers(
                    ifaceItem, fbItem, plcName, functionBlockName,
                    existingMembers, result);
            }

            return result;
        }

        // -----------------------------------------------------------------------
        // Private helpers for ImplementInterfaces
        // -----------------------------------------------------------------------

        /// <summary>
        /// Parses the IMPLEMENTS clause from a FB declaration text and returns
        /// the list of interface names.
        /// e.g. "FUNCTION_BLOCK FB_Drive IMPLEMENTS IDrive, IMotor" → ["IDrive", "IMotor"]
        /// </summary>
        private static List<string> ParseImplementsClause(string declaration)
        {
            var names = new List<string>();
            if (string.IsNullOrEmpty(declaration)) return names;

            // Find IMPLEMENTS keyword (case-insensitive)
            int idx = declaration.IndexOf("IMPLEMENTS",
                StringComparison.OrdinalIgnoreCase);
            if (idx < 0) return names;

            // Extract everything after IMPLEMENTS until end of line or EXTENDS
            int start = idx + "IMPLEMENTS".Length;
            int end = declaration.IndexOfAny(new[] { '\n', '\r' }, start);
            string clause = end >= 0
                ? declaration.Substring(start, end - start)
                : declaration.Substring(start);

            // Split by comma, trim whitespace
            foreach (string part in clause.Split(','))
            {
                string name = part.Trim();
                if (!string.IsNullOrEmpty(name))
                    names.Add(name);
            }
            return names;
        }

        /// <summary>
        /// Returns the display names of all direct children of an FB node,
        /// used to check whether a stub already exists.
        /// </summary>
        private static HashSet<string> GetExistingMemberNames(ITcSmTreeItem fbItem)
        {
            var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int i = 1; i <= fbItem.ChildCount; i++)
            {
                try { names.Add(fbItem.Child[i].Name); }
                catch { }
            }
            return names;
        }

        /// <summary>
        /// Finds the full tree path of an interface by name within the PLC project.
        /// Interfaces live at the project root level, not under POUs.
        /// </summary>
        private string FindInterfacePath(string plcName, string interfaceName)
        {
            // Interfaces live directly under the PLC project root
            string path = $"TIPC^{plcName}^{plcName} Project^{interfaceName}";
            var item = TryLookup(path);
            return item != null ? path : null;
        }

        /// <summary>
        /// Iterates the members of an interface and adds stubs to the FB
        /// for any that don't already exist.
        /// </summary>
        private void ProcessInterfaceMembers(
            ITcSmTreeItem ifaceItem,
            ITcSmTreeItem fbItem,
            string plcName,
            string fbName,
            HashSet<string> existingMembers,
            ImplementInterfacesResult result)
        {
            for (int i = 1; i <= ifaceItem.ChildCount; i++)
            {
                ITcSmTreeItem member;
                try { member = ifaceItem.Child[i]; }
                catch { continue; }

                switch (member.ItemType)
                {
                    case PouSubType.MethodOnInterface:
                        ProcessMethodStub(member, plcName, fbName,
                            existingMembers, result);
                        break;

                    case PouSubType.PropertyOnInterface:
                        ProcessPropertyStub(member, plcName, fbName,
                            existingMembers, result);
                        break;
                }
            }
        }

        /// <summary>
        /// Adds a method stub to the FB if it doesn't already exist.
        /// Copies the full declaration (VAR_INPUT/VAR_OUTPUT blocks) from the
        /// interface method so the signature matches exactly.
        /// </summary>
        private void ProcessMethodStub(
            ITcSmTreeItem ifaceMethod,
            string plcName,
            string fbName,
            HashSet<string> existingMembers,
            ImplementInterfacesResult result)
        {
            string methodName = ifaceMethod.Name;

            // Read return type and full declaration from interface method
            string returnType = "";
            string ifaceDecl = "";
            try
            {
                var pou = ifaceMethod as ITcPlcPou;
                if (pou != null) returnType = pou.ReturnType ?? "";
                var decl = ifaceMethod as ITcPlcDeclaration;
                if (decl != null) ifaceDecl = decl.DeclarationText ?? "";
            }
            catch { }

            if (existingMembers.Contains(methodName))
            {
                CheckMethodDifference(plcName, fbName, methodName,
                    returnType, ifaceDecl, result);
                result.Skipped.Add($"Method {methodName}()");
                return;
            }

            // Add the stub with correct return type
            ITcSmTreeItem stub = AddMethod(plcName, fbName, methodName,
                returnType: returnType,
                language: IecLanguage.ST);

            // Copy the declaration from the interface method so that
            // VAR_INPUT / VAR_OUTPUT / VAR_IN_OUT blocks match exactly.
            // Replace "METHOD MethodName" with "METHOD MethodName" to keep
            // the FB method keyword while using the interface's parameter list.
            if (!string.IsNullOrEmpty(ifaceDecl) && stub != null)
            {
                try
                {
                    // Replace the interface method keyword with the FB method keyword
                    // The interface uses "METHOD" too — declaration is identical
                    var stubDecl = stub as ITcPlcDeclaration;
                    if (stubDecl != null)
                        stubDecl.DeclarationText = ifaceDecl;
                }
                catch { }
            }

            existingMembers.Add(methodName);
            result.Added.Add($"Method {methodName}() : {returnType}");
        }

        /// <summary>
        /// Adds property GET and/or SET stubs to the FB based on what the
        /// interface defines. Only adds accessors that exist on the interface.
        /// </summary>
        private void ProcessPropertyStub(
            ITcSmTreeItem ifaceProp,
            string plcName,
            string fbName,
            HashSet<string> existingMembers,
            ImplementInterfacesResult result)
        {
            string propName = ifaceProp.Name;

            // Determine return type and full declaration from interface property
            string returnType = "";
            string ifaceDecl = "";
            try
            {
                var decl = (ITcPlcDeclaration)ifaceProp;
                ifaceDecl = decl.DeclarationText ?? "";
                returnType = ParsePropertyReturnType(ifaceDecl);
            }
            catch { }

            // Check which accessors exist on the interface (654=GET, 655=SET)
            bool ifaceHasGet = false;
            bool ifaceHasSet = false;
            for (int i = 1; i <= ifaceProp.ChildCount; i++)
            {
                try
                {
                    int t = ifaceProp.Child[i].ItemType;
                    if (t == PouSubType.PropertyGetOnInterface) ifaceHasGet = true;
                    if (t == PouSubType.PropertySetOnInterface) ifaceHasSet = true;
                }
                catch { }
            }

            if (existingMembers.Contains(propName))
            {
                CheckPropertyDifference(plcName, fbName, propName,
                    returnType, ifaceDecl, result);

                // Also check if the FB has accessors the interface no longer has
                // e.g. interface had SET removed to make property read-only
                SyncPropertyAccessors(plcName, fbName, propName,
                    ifaceHasGet, ifaceHasSet, result);

                result.Skipped.Add($"Property {propName} : {returnType}");
                return;
            }

            // Add the property with correct return type
            ITcSmTreeItem propStub = AddProperty(plcName, fbName, propName,
                returnType: returnType,
                language: IecLanguage.ST);

            // Copy declaration from interface property to ensure exact match
            if (!string.IsNullOrEmpty(ifaceDecl) && propStub != null)
            {
                try
                {
                    var stubDecl = propStub as ITcPlcDeclaration;
                    if (stubDecl != null)
                        stubDecl.DeclarationText = ifaceDecl;
                }
                catch { }
            }

            existingMembers.Add(propName);

            // If interface only has GET, remove the SET that AddProperty created
            // and vice versa — by leaving the body empty with a note
            // (TwinCAT does not support removing accessors via automation,
            // so we leave both but note which ones the interface requires)
            string accessors = (ifaceHasGet ? "GET" : "") +
                               (ifaceHasGet && ifaceHasSet ? "+" : "") +
                               (ifaceHasSet ? "SET" : "");
            result.Added.Add($"Property {propName} : {returnType} [{accessors}]");
        }

        /// <summary>
        /// Checks whether the FB property has accessors that the interface no
        /// longer defines, and removes them to keep the FB in sync.
        ///
        /// Common case: SET was removed from the interface to make the property
        /// read-only. The FB stub still has SET — this method removes it.
        /// </summary>
        private void SyncPropertyAccessors(
            string plcName,
            string fbName,
            string propName,
            bool ifaceHasGet,
            bool ifaceHasSet,
            ImplementInterfacesResult result)
        {
            string propPath = $"{PlcPouPath(plcName)}^{fbName}^{propName}";
            ITcSmTreeItem fbProp = TryLookup(propPath);
            if (fbProp == null) return;

            bool fbHasGet = false;
            bool fbHasSet = false;
            for (int i = 1; i <= fbProp.ChildCount; i++)
            {
                try
                {
                    int t = fbProp.Child[i].ItemType;
                    if (t == PouSubType.PropertyGet) fbHasGet = true;
                    if (t == PouSubType.PropertySet) fbHasSet = true;
                }
                catch { }
            }

            // Remove FB accessors that no longer exist on the interface
            if (fbHasSet && !ifaceHasSet)
            {
                try
                {
                    fbProp.DeleteChild("Set");
                    result.Differences.Add(
                        $"Property {propName}: SET accessor removed " +
                        $"(no longer defined on interface — property is now read-only)");
                }
                catch (Exception ex)
                {
                    result.Differences.Add(
                        $"Property {propName}: SET should be removed " +
                        $"(interface is read-only) but deletion failed: {ex.Message}");
                }
            }

            if (fbHasGet && !ifaceHasGet)
            {
                try
                {
                    fbProp.DeleteChild("Get");
                    result.Differences.Add(
                        $"Property {propName}: GET accessor removed " +
                        $"(no longer defined on interface — property is now write-only)");
                }
                catch (Exception ex)
                {
                    result.Differences.Add(
                        $"Property {propName}: GET should be removed " +
                        $"(interface is write-only) but deletion failed: {ex.Message}");
                }
            }
        }


        /// If the declaration differs, updates it to match the interface.
        /// Return type is parsed from the declaration text since ITcPlcPou is not
        /// always available on all method node types.
        /// </summary>
        private void CheckMethodDifference(
            string plcName,
            string fbName,
            string methodName,
            string ifaceReturnType,
            string ifaceDecl,
            ImplementInterfacesResult result)
        {
            try
            {
                string path = $"{PlcPouPath(plcName)}^{fbName}^{methodName}";
                ITcSmTreeItem existing = TryLookup(path);
                if (existing == null) return;

                var decl = existing as ITcPlcDeclaration;
                if (decl == null) return;

                string currentDecl = decl.DeclarationText ?? "";

                // Compare declarations — if the interface declaration changed,
                // update the FB stub to match
                if (!string.IsNullOrEmpty(ifaceDecl) &&
                    !string.Equals(currentDecl.Trim(), ifaceDecl.Trim(),
                        StringComparison.OrdinalIgnoreCase))
                {
                    // Parse return types to give a meaningful message
                    string fbReturnType = ParseMethodReturnType(currentDecl);
                    if (!string.Equals(fbReturnType, ifaceReturnType,
                        StringComparison.OrdinalIgnoreCase))
                    {
                        result.Differences.Add(
                            $"Method {methodName}(): " +
                            $"return type '{fbReturnType}' → '{ifaceReturnType}' (updated)");
                    }
                    else
                    {
                        result.Differences.Add(
                            $"Method {methodName}(): declaration updated to match interface");
                    }
                    decl.DeclarationText = ifaceDecl;
                }
            }
            catch { }
        }

        /// <summary>
        /// Checks whether an existing FB property differs from the interface definition.
        /// If the return type differs, updates the declaration to match the interface.
        /// </summary>
        private void CheckPropertyDifference(
            string plcName,
            string fbName,
            string propName,
            string ifaceReturnType,
            string ifaceDecl,
            ImplementInterfacesResult result)
        {
            try
            {
                string path = $"{PlcPouPath(plcName)}^{fbName}^{propName}";
                ITcSmTreeItem existing = TryLookup(path);
                if (existing == null) return;

                var decl = existing as ITcPlcDeclaration;
                if (decl == null) return;

                string fbReturnType = ParsePropertyReturnType(
                    decl.DeclarationText ?? "");

                if (!string.Equals(fbReturnType, ifaceReturnType,
                    StringComparison.OrdinalIgnoreCase))
                {
                    result.Differences.Add(
                        $"Property {propName}: " +
                        $"return type '{fbReturnType}' → '{ifaceReturnType}' (updated)");

                    // Update declaration — replace the return type in the text
                    if (!string.IsNullOrEmpty(ifaceDecl))
                        decl.DeclarationText = ifaceDecl;
                }
            }
            catch { }
        }

        /// <summary>
        /// Parses the return type from a METHOD declaration text.
        /// e.g. "METHOD Enable : BOOL" → "BOOL"
        /// </summary>
        private static string ParseMethodReturnType(string declaration)
        {
            if (string.IsNullOrEmpty(declaration)) return "";

            // Find the first line — "METHOD MethodName : ReturnType"
            int end = declaration.IndexOfAny(new[] { '\n', '\r' });
            string firstLine = end >= 0
                ? declaration.Substring(0, end)
                : declaration;

            int colon = firstLine.IndexOf(':');
            if (colon < 0) return "";
            return firstLine.Substring(colon + 1).Trim();
        }

        /// <summary>
        /// Parses the return type from a PROPERTY declaration text.
        /// e.g. "PROPERTY IsEnabled : BOOL" → "BOOL"
        /// </summary>
        private static string ParsePropertyReturnType(string declaration)
        {
            if (string.IsNullOrEmpty(declaration)) return "";

            // Find the colon separator in "PROPERTY Name : Type"
            int colon = declaration.IndexOf(':');
            if (colon < 0) return "";

            int start = colon + 1;
            // Take until end of first line or end of string
            int end = declaration.IndexOfAny(new[] { '\n', '\r' }, start);
            string typePart = end >= 0
                ? declaration.Substring(start, end - start)
                : declaration.Substring(start);

            return typePart.Trim();
        }





        /// <summary>
        /// Imports an existing POU from a .TcPOU, .TcGVL, or .TcDUT file.
        /// Useful for applying a library of pre-built template files.
        /// </summary>
        /// <param name="filePath">Full path to the .TcPOU / .TcGVL / .TcDUT file.</param>
        public ITcSmTreeItem ImportPouFile(string plcName, string filePath)
        {
            if (!System.IO.File.Exists(filePath))
                throw new System.IO.FileNotFoundException(
                    $"POU file not found: {filePath}", filePath);

            ITcSmTreeItem projectNode = Lookup(PlcProjectPath(plcName));
            return projectNode.CreateChild("", PouSubType.ImportFile, null, (object)filePath);
        }

        /// <summary>
        /// Exports a POU to an XML file on disk.
        /// The output is the same TwinCAT XML format used by .TcPOU, .TcGVL,
        /// and .TcDUT files — suitable for version control or transferring
        /// POUs between projects.
        ///
        /// The exported file can later be re-imported with <see cref="ImportPouFile"/>.
        /// </summary>
        /// <param name="pouName">
        /// Name of the POU to export (e.g. "FB_Pump", "GVL_Machine", "ST_Config").
        /// Found by recursive search — throws if not found.
        /// </param>
        /// <param name="outputFilePath">
        /// Full path to the output file, e.g. @"C:\Export\FB_Pump.TcPOU".
        /// The directory must exist. Any existing file at this path is overwritten.
        /// </param>
        public void ExportPouFile(string plcName, string pouName, string outputFilePath)
        {
            if (string.IsNullOrWhiteSpace(outputFilePath))
                throw new ArgumentException(
                    "Output file path must not be empty.", nameof(outputFilePath));

            string dir = System.IO.Path.GetDirectoryName(outputFilePath);
            if (!string.IsNullOrEmpty(dir) && !System.IO.Directory.Exists(dir))
                throw new System.IO.DirectoryNotFoundException(
                    $"Output directory does not exist: {dir}");

            PouSearchResult result = GetPouByName(pouName);
            if (result == null)
                throw new InvalidOperationException(
                    $"POU '{pouName}' not found in PLC '{plcName}'.");

            // ProduceXml(recursive: true) captures the POU including all child
            // items (methods, properties, actions) in the TwinCAT XML format.
            string xml = result.Item.ProduceXml(true);
            System.IO.File.WriteAllText(outputFilePath, xml,
                System.Text.Encoding.UTF8);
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
                case PouSubType.PropertyGetOnInterface: // 654 — Retrieve property on Interface
                case PouSubType.PropertySetOnInterface: // 655 — Set property on Interface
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
            PouSubType.PropertyGetOnInterface => "Property Get (Interface)", // 654 documentation
            PouSubType.PropertySetOnInterface => "Property Set (Interface)", // 655 documentation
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