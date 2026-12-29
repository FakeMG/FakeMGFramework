using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;

namespace FakeMG.SaveLoad
{
    /// <summary>
    /// Reads one entry of a save file that ES3 wrote, but without ES3, so that any thread may do it.
    /// </summary>
    /// <remarks>
    /// Fills public fields that are strings, booleans, numbers, enums, <see cref="DateTime"/>, or arrays and objects of
    /// these. It skips saved members that the requested type does not declare. Text that is damaged or ends early causes a
    /// <see cref="FormatException"/>.
    /// </remarks>
    internal sealed class SaveJsonReader : IDisposable
    {
        private const int BUFFER_SIZE_CHARACTERS = 16 * 1024;
        // The names that ES3 gives to the content of an entry and to the content of a DateTime.
        private const string ENTRY_VALUE_NAME = "value";
        private const string DATE_TIME_TICKS_NAME = "ticks";

        private readonly char[] _buffer = new char[BUFFER_SIZE_CHARACTERS];
        private readonly StringBuilder _token = new();
        private readonly StreamReader _text;
        private int _bufferedCharacterCount;
        private int _bufferPosition;

        /// <summary>Takes ownership of the stream, which must be at the start of the save file's JSON.</summary>
        public SaveJsonReader(Stream json)
        {
            _text = new StreamReader(json);
        }

        #region Public Methods

        /// <summary>Returns false when the file has no such entry. Reads forward only, so call it once.</summary>
        public bool TryReadEntry<T>(string key, out T entry) where T : class
        {
            ReadExpected('{');
            while (TryReadMemberName(out string name))
            {
                if (name == key)
                {
                    entry = (T)ReadEntryValue(typeof(T));
                    return true;
                }

                SkipValue();
            }

            entry = null;
            return false;
        }

        public void Dispose()
        {
            _text.Dispose();
        }

        #endregion

        #region Private Methods

        private object ReadEntryValue(Type type)
        {
            ReadExpected('{');
            while (TryReadMemberName(out string name))
            {
                if (name == ENTRY_VALUE_NAME)
                {
                    object value = ReadValue(type);
                    ReadExpected('}');
                    return value;
                }

                SkipValue();
            }

            throw new FormatException("A save entry holds no value.");
        }

        private object ReadValue(Type type)
        {
            if (PeekToken() == 'n')
            {
                string scalar = ReadScalar();
                return scalar == "null" && !type.IsValueType
                    ? null
                    : throw new FormatException($"Found '{scalar}' where the save should hold a {type.Name}.");
            }

            if (type == typeof(string))
            {
                ReadExpected('"');
                return ReadStringContent();
            }

            if (type == typeof(DateTime))
            {
                return ReadDateTime();
            }

            if (type.IsArray)
            {
                return ReadArray(type.GetElementType());
            }

            if (type.IsEnum)
            {
                return Enum.ToObject(type, ReadPrimitive(Enum.GetUnderlyingType(type)));
            }

            return type.IsPrimitive ? ReadPrimitive(type) : ReadObject(type);
        }

        private object ReadObject(Type type)
        {
            object value = Activator.CreateInstance(type);
            ReadExpected('{');
            while (TryReadMemberName(out string name))
            {
                FieldInfo field = type.GetField(name, BindingFlags.Instance | BindingFlags.Public);
                if (field == null)
                {
                    SkipValue();
                }
                else
                {
                    field.SetValue(value, ReadValue(field.FieldType));
                }
            }

            return value;
        }

        private Array ReadArray(Type itemType)
        {
            var items = new List<object>();
            ReadExpected('[');
            while (PeekToken() != ']')
            {
                if (items.Count > 0)
                {
                    ReadExpected(',');
                }

                items.Add(ReadValue(itemType));
            }

            ReadExpected(']');
            Array array = Array.CreateInstance(itemType, items.Count);
            for (int itemIndex = 0; itemIndex < items.Count; itemIndex++)
            {
                array.SetValue(items[itemIndex], itemIndex);
            }

            return array;
        }

        private DateTime ReadDateTime()
        {
            long ticks = 0;
            ReadExpected('{');
            while (TryReadMemberName(out string name))
            {
                if (name == DATE_TIME_TICKS_NAME)
                {
                    ticks = (long)ReadPrimitive(typeof(long));
                }
                else
                {
                    SkipValue();
                }
            }

            return new DateTime(ticks);
        }

        private object ReadPrimitive(Type type)
        {
            // ES3 writes fractions in the invariant culture, but whole numbers in the current one.
            CultureInfo culture = type == typeof(float) || type == typeof(double)
                ? CultureInfo.InvariantCulture
                : CultureInfo.CurrentCulture;
            string scalar = ReadScalar();
            try
            {
                return Convert.ChangeType(scalar, type, culture);
            }
            catch (OverflowException exception)
            {
                throw new FormatException($"The saved number '{scalar}' does not fit a {type.Name}.", exception);
            }
        }

        /// <summary>Returns false after reading the end of the object.</summary>
        private bool TryReadMemberName(out string name)
        {
            name = null;
            char character = ReadToken();
            if (character == '}')
            {
                return false;
            }

            if (character == ',')
            {
                character = ReadToken();
            }

            ThrowIfUnexpected(character, '"');
            name = ReadStringContent();
            ReadExpected(':');
            return true;
        }

        private void SkipValue()
        {
            char character = PeekToken();
            if (character is not ('"' or '{' or '['))
            {
                ReadScalar();
                return;
            }

            int depth = 0;
            do
            {
                switch (ReadToken())
                {
                    case '"':
                        SkipStringContent();
                        break;
                    case '{':
                    case '[':
                        depth++;
                        break;
                    case '}':
                    case ']':
                        depth--;
                        break;
                }
            } while (depth > 0);
        }

        /// <summary>Reads a number, a boolean or null, which end at the next separator.</summary>
        private string ReadScalar()
        {
            _token.Clear();
            while (PeekToken() is not (',' or '}' or ']'))
            {
                _token.Append(ReadCharacter());
            }

            return _token.ToString();
        }

        private string ReadStringContent()
        {
            _token.Clear();
            while (true)
            {
                char character = ReadCharacter();
                switch (character)
                {
                    case '"':
                        return _token.ToString();
                    case '\\':
                        _token.Append(ReadEscapedCharacter());
                        break;
                    default:
                        _token.Append(character);
                        break;
                }
            }
        }

        private void SkipStringContent()
        {
            while (true)
            {
                char character = ReadCharacter();
                if (character == '"')
                {
                    return;
                }

                if (character == '\\')
                {
                    ReadCharacter();
                }
            }
        }

        private char ReadEscapedCharacter()
        {
            char character = ReadCharacter();
            return character switch
            {
                'b' => '\b',
                'f' => '\f',
                'n' => '\n',
                'r' => '\r',
                't' => '\t',
                _ => character,
            };
        }

        private void ReadExpected(char expected)
        {
            ThrowIfUnexpected(ReadToken(), expected);
        }

        private static void ThrowIfUnexpected(char character, char expected)
        {
            if (character != expected)
            {
                throw new FormatException($"Expected '{expected}' in the save file, but found '{character}'.");
            }
        }

        private char ReadToken()
        {
            char character = PeekToken();
            _bufferPosition++;
            return character;
        }

        /// <summary>Skips white space and returns the character after it, which stays unread.</summary>
        private char PeekToken()
        {
            while (true)
            {
                char character = PeekCharacter();
                if (!char.IsWhiteSpace(character))
                {
                    return character;
                }

                _bufferPosition++;
            }
        }

        private char ReadCharacter()
        {
            char character = PeekCharacter();
            _bufferPosition++;
            return character;
        }

        private char PeekCharacter()
        {
            if (_bufferPosition == _bufferedCharacterCount)
            {
                _bufferedCharacterCount = _text.Read(_buffer, 0, _buffer.Length);
                _bufferPosition = 0;
                if (_bufferedCharacterCount == 0)
                {
                    throw new FormatException("The save file ended early.");
                }
            }

            return _buffer[_bufferPosition];
        }

        #endregion
    }
}
