using System;
using System.IO;
using System.Text;

namespace FakeMG.SaveLoad
{
    /// <summary>
    /// Writes JSON objects of whole numbers and text without allocating per value, for arrays too large for ES3's reflection.
    /// </summary>
    public sealed class SaveJsonWriter
    {
        private const int BUFFER_SIZE_BYTES = 64 * 1024;
        private const int MAXIMUM_NUMBER_LENGTH = 20;
        private const int MAXIMUM_CHARACTER_SIZE_BYTES = 4;
        private const char FIRST_NON_ASCII_CHARACTER = '\u0080';

        private readonly byte[] _buffer = new byte[BUFFER_SIZE_BYTES];
        private readonly byte[] _reversedDigits = new byte[MAXIMUM_NUMBER_LENGTH];
        private readonly byte[] _encodedCharacter = new byte[MAXIMUM_CHARACTER_SIZE_BYTES];
        private readonly Stream _destination;
        private int _bufferedByteCount;
        private bool _hasMember;

        internal SaveJsonWriter(Stream destination)
        {
            _destination = destination;
        }

        #region Public Methods

        /// <param name="name">Must be a plain C# field name, because it is written without escaping.</param>
        public void WriteMember(string name, long value)
        {
            WriteName(name);
            WriteNumber(value);
        }

        /// <inheritdoc cref="WriteMember(string, long)"/>
        public void WriteMember(string name, string value)
        {
            WriteName(name);
            if (value == null)
            {
                WriteNull();
            }
            else
            {
                WriteText(value);
            }
        }

        #endregion

        #region Internal Methods

        internal void StartObject()
        {
            WriteCharacter('{');
            _hasMember = false;
        }

        internal void EndObject()
        {
            WriteCharacter('}');
        }

        internal void WriteNull()
        {
            WriteAscii("null");
        }

        internal void WriteCharacter(char asciiCharacter)
        {
            if (_bufferedByteCount == _buffer.Length)
            {
                Flush();
            }

            _buffer[_bufferedByteCount++] = (byte)asciiCharacter;
        }

        internal void WriteEncoded(byte[] text, int startIndex, int length)
        {
            Flush();
            _destination.Write(text, startIndex, length);
        }

        internal void Flush()
        {
            _destination.Write(_buffer, 0, _bufferedByteCount);
            _bufferedByteCount = 0;
        }

        #endregion

        #region Private Methods

        private void WriteName(string name)
        {
            if (_hasMember)
            {
                WriteCharacter(',');
            }

            _hasMember = true;
            WriteCharacter('"');
            WriteAscii(name);
            WriteCharacter('"');
            WriteCharacter(':');
        }

        private void WriteAscii(string text)
        {
            foreach (char character in text)
            {
                WriteCharacter(character);
            }
        }

        // Escapes the same characters as ES3, which reads the text back.
        private void WriteText(string text)
        {
            WriteCharacter('"');
            int index = 0;
            while (index < text.Length)
            {
                int characterLength = char.IsSurrogatePair(text, index) ? 2 : 1;
                switch (text[index])
                {
                    case '"' or '\\' or '/' or '\u201C' or '\u201D':
                        WriteCharacter('\\');
                        WriteUtf8(text, index, characterLength);
                        break;
                    case '\b':
                        WriteAscii("\\b");
                        break;
                    case '\f':
                        WriteAscii("\\f");
                        break;
                    case '\n':
                        WriteAscii("\\n");
                        break;
                    case '\r':
                        WriteAscii("\\r");
                        break;
                    case '\t':
                        WriteAscii("\\t");
                        break;
                    default:
                        WriteUtf8(text, index, characterLength);
                        break;
                }

                index += characterLength;
            }

            WriteCharacter('"');
        }

        private void WriteUtf8(string text, int index, int characterLength)
        {
            if (text[index] < FIRST_NON_ASCII_CHARACTER)
            {
                WriteCharacter(text[index]);
                return;
            }

            int byteCount = Encoding.UTF8.GetBytes(text, index, characterLength, _encodedCharacter, 0);
            for (int byteIndex = 0; byteIndex < byteCount; byteIndex++)
            {
                WriteCharacter((char)_encodedCharacter[byteIndex]);
            }
        }

        private void WriteNumber(long value)
        {
            if (value < 0)
            {
                WriteCharacter('-');
            }

            // Negating through ulong also covers long.MinValue, which has no positive long.
            ulong remaining = value < 0 ? 0UL - (ulong)value : (ulong)value;
            int digitCount = 0;
            do
            {
                _reversedDigits[digitCount++] = (byte)('0' + remaining % 10);
                remaining /= 10;
            } while (remaining > 0);

            while (digitCount > 0)
            {
                WriteCharacter((char)_reversedDigits[--digitCount]);
            }
        }

        #endregion
    }
}
