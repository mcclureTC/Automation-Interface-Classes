// =============================================================================
// Iec61131Identifier.cs - IEC 61131-3 Identifier Validation
// =============================================================================
// SOLID PRINCIPLE: Single Responsibility Principle (SRP)
//
// This class has one job: validate that a string conforms to the IEC 61131-3
// identifier rules. It knows nothing about TwinCAT, COM, or PLCs — it only
// understands the naming standard.
//
// Keeping validation in its own class means:
//   - PlcManager stays focused on PLC tree operations
//   - The rules can be reused by PlcCodeManager, LibraryManager, etc.
//   - The rules can be tested independently without any TwinCAT connection
//
// IEC 61131-3 IDENTIFIER RULES (section 2.1.2):
//   1. Must not be null or empty
//   2. First character must be a letter (A-Z, a-z) or underscore (_)
//   3. Remaining characters must be letters, digits (0-9), or underscore (_)
//   4. No spaces or other special characters anywhere
//   5. Must not consist of only underscores
//
// ADDITIONAL TWINCAT CONSTRAINTS:
//   6. Consecutive underscores (__) are reserved — not allowed
//   7. Trailing underscore is not allowed
//   8. Must not be a reserved IEC 61131-3 keyword (e.g. PROGRAM, VAR, END_VAR)
// =============================================================================

using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace TcAutomationInterface.Core
{
    /// <summary>
    /// Validates strings against the IEC 61131-3 identifier naming rules.
    ///
    /// BEGINNER NOTE - Why a static class?
    /// A static class cannot be instantiated — you can never write
    /// new Iec61131Identifier(). All methods are called on the class itself:
    ///   Iec61131Identifier.Validate("MyPLC");
    ///
    /// Use static classes for pure utility functions that have no state
    /// and don't need to be passed around as objects.
    /// </summary>
    public static class Iec61131Identifier
    {
        // -----------------------------------------------------------------------
        // Regex pattern for a valid IEC 61131-3 identifier:
        //
        //   ^           = start of string
        //   [A-Za-z_]   = first character: letter or underscore
        //   [A-Za-z0-9_]* = remaining characters: letters, digits, underscores
        //   $           = end of string
        //
        // BEGINNER NOTE - What is Regex?
        // A regular expression (Regex) is a pattern that describes what a valid
        // string looks like. The pattern above reads as:
        //   "Start with one letter or underscore, followed by zero or more
        //    letters, digits, or underscores, then end."
        //
        // RegexOptions.Compiled tells .NET to compile the pattern to machine
        // code the first time it runs, making repeated calls faster.
        // -----------------------------------------------------------------------
        private static readonly Regex ValidPattern = new Regex(
            @"^[A-Za-z_][A-Za-z0-9_]*$",
            RegexOptions.Compiled);

        // -----------------------------------------------------------------------
        // Reserved IEC 61131-3 keywords that cannot be used as identifiers.
        // This list covers the most common ones. TwinCAT will reject them
        // at the API level too, but catching them here gives a clearer message.
        // -----------------------------------------------------------------------
        private static readonly HashSet<string> ReservedKeywords = new HashSet<string>(
            StringComparer.OrdinalIgnoreCase)
        {
            "PROGRAM", "END_PROGRAM",
            "FUNCTION", "END_FUNCTION",
            "FUNCTION_BLOCK", "END_FUNCTION_BLOCK",
            "VAR", "END_VAR",
            "VAR_INPUT", "VAR_OUTPUT", "VAR_IN_OUT",
            "VAR_GLOBAL", "VAR_EXTERNAL", "VAR_TEMP",
            "VAR_ACCESS", "VAR_CONFIG",
            "TYPE", "END_TYPE",
            "STRUCT", "END_STRUCT",
            "ARRAY", "OF",
            "IF", "THEN", "ELSIF", "ELSE", "END_IF",
            "CASE", "END_CASE",
            "FOR", "TO", "BY", "DO", "END_FOR",
            "WHILE", "END_WHILE",
            "REPEAT", "UNTIL", "END_REPEAT",
            "RETURN", "EXIT", "CONTINUE",
            "AND", "OR", "NOT", "XOR", "MOD",
            "TRUE", "FALSE",
            "BOOL", "BYTE", "WORD", "DWORD", "LWORD",
            "SINT", "INT", "DINT", "LINT",
            "USINT", "UINT", "UDINT", "ULINT",
            "REAL", "LREAL",
            "STRING", "WSTRING",
            "TIME", "DATE", "TOD", "DT",
            "AT", "RETAIN", "PERSISTENT",
            "CONSTANT", "OVERLAP", "WITH",
            "CONFIGURATION", "END_CONFIGURATION",
            "RESOURCE", "END_RESOURCE",
            "TASK", "NAMESPACE", "END_NAMESPACE",
            "INTERFACE", "END_INTERFACE",
            "METHOD", "END_METHOD",
            "PROPERTY", "END_PROPERTY",
            "ACTION", "END_ACTION",
            "TRANSITION", "END_TRANSITION",
            "INITIAL_STEP", "STEP", "END_STEP"
        };

        // -----------------------------------------------------------------------
        // Public API
        // -----------------------------------------------------------------------

        /// <summary>
        /// Validates that the given name is a legal IEC 61131-3 identifier.
        /// Throws <see cref="ArgumentException"/> with a descriptive message
        /// if any rule is violated.
        ///
        /// Rules enforced:
        ///   1. Not null or empty
        ///   2. First character is a letter or underscore
        ///   3. All characters are letters, digits, or underscores (no spaces)
        ///   4. Does not consist entirely of underscores
        ///   5. Does not end with an underscore
        ///   6. Does not contain consecutive underscores (__)
        ///   7. Is not a reserved IEC 61131-3 keyword
        /// </summary>
        /// <param name="name">The identifier to validate.</param>
        /// <param name="paramName">
        /// The C# parameter name to include in the exception, e.g. nameof(name).
        /// </param>
        /// <exception cref="ArgumentException">
        /// Thrown with a clear description of which rule was violated.
        /// </exception>
        public static void Validate(string name, string paramName = "name")
        {
            if (string.IsNullOrWhiteSpace(name))
                throw new ArgumentException(
                    "IEC 61131-3 identifier cannot be null or empty.",
                    paramName);

            // Rule 2 and 3: characters and first character
            if (!ValidPattern.IsMatch(name))
            {
                if (char.IsDigit(name[0]))
                    throw new ArgumentException(
                        $"IEC 61131-3 identifier '{name}' is invalid: " +
                        $"must not begin with a digit. " +
                        $"Start with a letter or underscore.",
                        paramName);

                // Find the first offending character for a targeted message.
                for (int i = 0; i < name.Length; i++)
                {
                    char c = name[i];
                    if (!char.IsLetterOrDigit(c) && c != '_')
                        throw new ArgumentException(
                            $"IEC 61131-3 identifier '{name}' is invalid: " +
                            $"character '{c}' at position {i + 1} is not allowed. " +
                            $"Only letters (A-Z, a-z), digits (0-9), and underscores (_) are permitted.",
                            paramName);
                }
            }

            // Rule 4: must not be only underscores
            if (name.Trim('_').Length == 0)
                throw new ArgumentException(
                    $"IEC 61131-3 identifier '{name}' is invalid: " +
                    $"must contain at least one letter or digit.",
                    paramName);

            // Rule 5: must not end with underscore
            if (name.EndsWith("_"))
                throw new ArgumentException(
                    $"IEC 61131-3 identifier '{name}' is invalid: " +
                    $"must not end with an underscore.",
                    paramName);

            // Rule 6: no consecutive underscores (TwinCAT reserved)
            if (name.Contains("__"))
                throw new ArgumentException(
                    $"IEC 61131-3 identifier '{name}' is invalid: " +
                    $"consecutive underscores (__) are reserved by TwinCAT.",
                    paramName);

            // Rule 7: not a reserved keyword
            if (ReservedKeywords.Contains(name))
                throw new ArgumentException(
                    $"IEC 61131-3 identifier '{name}' is invalid: " +
                    $"'{name.ToUpper()}' is a reserved keyword and cannot be used as an identifier.",
                    paramName);
        }

        /// <summary>
        /// Returns true if the name is a valid IEC 61131-3 identifier,
        /// false otherwise. Does not throw.
        ///
        /// Use this when you want to check validity without handling an exception,
        /// for example when validating user input in a UI before submission.
        ///
        /// Example:
        ///   if (!Iec61131Identifier.IsValid(userInput))
        ///       ShowError("Name contains invalid characters.");
        /// </summary>
        public static bool IsValid(string name)
        {
            try
            {
                Validate(name);
                return true;
            }
            catch (ArgumentException)
            {
                return false;
            }
        }

        /// <summary>
        /// Returns a descriptive message explaining why the name is invalid,
        /// or null if the name is valid.
        ///
        /// Useful for displaying validation feedback in a UI.
        /// </summary>
        public static string GetValidationError(string name)
        {
            try
            {
                Validate(name);
                return null;
            }
            catch (ArgumentException ex)
            {
                return ex.Message;
            }
        }
    }
}