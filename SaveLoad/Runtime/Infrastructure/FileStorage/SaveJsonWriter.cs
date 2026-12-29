using System;
using System.IO;

namespace FakeMG.SaveLoad
{
    /// <summary>
    /// Writes JSON objects of whole numbers without allocating per value, for arrays too large for ES3's reflection.
    /// </summary>
    public sealed class SaveJsonWriter
    {
        private const int BUFFER_SIZE_BYTES = 64 * 1024;
        private const int MAXIMUM_NUMBER_LENGTH = 20;

        private readonly byte[] _buffer = new byte[BUFFER_SIZE_BYTES];
        private readonly byte[] _reversedDigits = new byte[MAXIMUM_NUMBER_LENGTH];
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
            if (_hasMember)
            {
                WriteCharacter(',');
            }

            _hasMember = true;
            WriteCharacter('"');
            foreach (char character in name)
            {
                WriteCharacter(character);
            }

            WriteCharacter('"');
            WriteCharacter(':');
            WriteNumber(value);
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
