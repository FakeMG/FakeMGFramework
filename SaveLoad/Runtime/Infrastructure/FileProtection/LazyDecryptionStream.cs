using System.IO;
using System.Security.Cryptography;

namespace FakeMG.SaveLoad
{
    /// <summary>
    /// Decrypts a file that ES3 encrypted, but only as far as it is read. ES3's own stream decrypts the whole file first.
    /// </summary>
    internal sealed class LazyDecryptionStream : CryptoStream
    {
        private const int BLOCK_BYTES = SaveFileProtection.BLOCK_BYTES;

        private readonly Stream _encryptedFile;
        private readonly ICryptoTransform _decryptor;

        private LazyDecryptionStream(Stream encryptedFile, ICryptoTransform decryptor) : base(encryptedFile, decryptor, CryptoStreamMode.Read)
        {
            _encryptedFile = encryptedFile;
            _decryptor = decryptor;
        }

        /// <summary>Takes ownership of the file. Throws when the file is cut short or the password is wrong.</summary>
        public static LazyDecryptionStream Open(Stream encryptedFile, string password)
        {
            // The initialization vector and at least one block.
            if (encryptedFile.Length < 2 * BLOCK_BYTES || encryptedFile.Length % BLOCK_BYTES != 0)
            {
                throw new CryptographicException("The encrypted save file is incomplete.");
            }

            byte[] initializationVector = ReadBlock(encryptedFile, 0);
            using SymmetricAlgorithm algorithm = SaveFileProtection.CreateAlgorithm(password, initializationVector);
            ThrowIfEndIsInvalid(encryptedFile, algorithm);
            encryptedFile.Position = BLOCK_BYTES;
            return new LazyDecryptionStream(encryptedFile, algorithm.CreateDecryptor());
        }

        protected override void Dispose(bool disposing)
        {
            // Skips the base class, which decrypts a final block and throws if the file was not read to its end.
            if (disposing)
            {
                _decryptor.Dispose();
                _encryptedFile.Dispose();
            }
        }

        /// <summary>
        /// Decrypts only the last block, whose padding shows a file that was cut short. Decrypting all of it would detect no more.
        /// </summary>
        private static void ThrowIfEndIsInvalid(Stream encryptedFile, SymmetricAlgorithm algorithm)
        {
            byte[] precedingBlock = ReadBlock(encryptedFile, encryptedFile.Length - 2 * BLOCK_BYTES);
            byte[] lastBlock = ReadBlock(encryptedFile, encryptedFile.Length - BLOCK_BYTES);
            using ICryptoTransform decryptor = algorithm.CreateDecryptor(algorithm.Key, precedingBlock);
            decryptor.TransformFinalBlock(lastBlock, 0, BLOCK_BYTES);
        }

        private static byte[] ReadBlock(Stream file, long position)
        {
            var block = new byte[BLOCK_BYTES];
            file.Position = position;
            int readBytes = 0;
            while (readBytes < BLOCK_BYTES)
            {
                int count = file.Read(block, readBytes, BLOCK_BYTES - readBytes);
                if (count == 0)
                {
                    throw new EndOfStreamException("The encrypted save file ended early.");
                }

                readBytes += count;
            }

            return block;
        }
    }
}
