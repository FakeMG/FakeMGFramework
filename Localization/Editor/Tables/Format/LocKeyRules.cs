using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace FakeMG.Localization.Editor
{
    /// <summary>
    /// A key is either an accessor key, a C# identifier such as <c>ContinueFailed</c> that gets a typed method, or a lookup key
    /// with dots such as <c>brick.name</c>, which data such as an identity asset builds from its own id and looks up by name.
    /// </summary>
    public static class LocKeyRules
    {
        private static readonly Regex IDENTIFIER_PATTERN = new(@"^[A-Za-z_][A-Za-z0-9_]*$", RegexOptions.Compiled);
        private static readonly Regex LOOKUP_KEY_PATTERN = new(@"^[A-Za-z0-9_\-]+(\.[A-Za-z0-9_\-]+)+$", RegexOptions.Compiled);

        private static readonly HashSet<string> CSHARP_KEYWORDS = new()
        {
            "abstract", "as", "base", "bool", "break", "byte", "case", "catch", "char", "checked", "class", "const", "continue",
            "decimal", "default", "delegate", "do", "double", "else", "enum", "event", "explicit", "extern", "false", "finally",
            "fixed", "float", "for", "foreach", "goto", "if", "implicit", "in", "int", "interface", "internal", "is", "lock", "long",
            "namespace", "new", "null", "object", "operator", "out", "override", "params", "private", "protected", "public",
            "readonly", "ref", "return", "sbyte", "sealed", "short", "sizeof", "stackalloc", "static", "string", "struct", "switch",
            "this", "throw", "true", "try", "typeof", "uint", "ulong", "unchecked", "unsafe", "ushort", "using", "virtual", "void",
            "volatile", "while"
        };

        #region Public Methods

        public static bool IsValidKey(string key) => IsIdentifier(key) || LOOKUP_KEY_PATTERN.IsMatch(key);

        /// <remarks>An accessor key is exactly a C# identifier, because it becomes a method name.</remarks>
        public static bool IsIdentifier(string text) => IDENTIFIER_PATTERN.IsMatch(text) && !CSHARP_KEYWORDS.Contains(text);

        #endregion
    }
}
