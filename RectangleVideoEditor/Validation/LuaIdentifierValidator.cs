using System;
using System.Collections.Generic;

namespace RectangleVideoEditor.Validation;

/// <summary>
/// Checks whether a Lua table index should be deemed invalid.
/// In Lua tables, using Lua keywords ("and", "break", etc.) in dot-format table paths
/// (`table.foo.and`) is invalid.
/// `table.foo["and"]` is valid. However, for the scripter's convenience,
/// I prefer to forbid such special indexes so any table path can be expressed
/// fully in dot notation.
/// </summary>
public static class LuaIdentifierValidator
{
    private static readonly HashSet<string> LuaKeywords = new(
        StringComparer.Ordinal)
    {
        "and", "break", "do", "else", "elseif",
        "end", "false", "for", "function", "if",
        "in", "local", "nil", "not", "or",
        "repeat", "return", "then", "true",
        "until", "while"
    };

    public static bool IsValid(string value)
    {
        if (string.IsNullOrEmpty(value))
            return false;

        if (LuaKeywords.Contains(value))
            return false;

        if (!IsLetterOrUnderscore(value[0]))
            return false;

        for (int i = 1; i < value.Length; i++)
        {
            char character = value[i];

            if (!IsLetterOrUnderscore(character) &&
                !char.IsDigit(character))
            {
                return false;
            }
        }

        return true;
    }

    private static bool IsLetterOrUnderscore(char character)
    {
        return character == '_' ||
               character is >= 'a' and <= 'z' ||
               character is >= 'A' and <= 'Z';
    }
}