using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;

namespace FakeMG.SaveLoad
{
    /// <summary>
    /// Compresses and encrypts save files in the format of ES3, but without ES3, so that any thread may do it.
    /// </summary>
    internal static class SaveFileProtection
    {
        // These follow ES3's AESEncryptionAlgorithm: a random IV that is also the salt, then AES-CBC with PKCS7 padding.
        public const int BLOCK_BYTES = 16;
        private const int KEY_BYTES = 16;
        private const int PASSWORD_ITERATIONS = 100;

        #region Public Methods

        /// <summary>
        /// Takes ownership of the file and decodes it only as far as it is read. Throws when an encrypted file is cut
        /// short or the password is wrong.
        /// </summary>
        public static Stream OpenRead(Stream file, SaveFileProtectionSettings settings)
        {
            Stream stream = file;
            try
            {
                if (settings.IsEncryptionEnabled)
                {
                    stream = LazyDecryptionStream.Open(stream, settings.EncryptionPassword);
                }

                return settings.IsCompressionEnabled ? new GZipStream(stream, CompressionMode.Decompress) : stream;
            }
            catch
            {
                stream.Dispose();
                throw;
            }
        }

        /// <summary>Takes ownership of the file, which is complete only after the result is disposed.</summary>
        public static Stream OpenWrite(Stream file, SaveFileProtectionSettings settings)
        {
            Stream stream = file;
            try
            {
                if (settings.IsEncryptionEnabled)
                {
                    stream = Encrypt(stream, settings.EncryptionPassword);
                }

                return settings.IsCompressionEnabled ? new GZipStream(stream, CompressionMode.Compress) : stream;
            }
            catch
            {
                stream.Dispose();
                throw;
            }
        }

        public static SymmetricAlgorithm CreateAlgorithm(string password, byte[] initializationVector)
        {
            using var keyDerivation = new Rfc2898DeriveBytes(password, initializationVector, PASSWORD_ITERATIONS);
            var algorithm = Aes.Create();
            algorithm.Mode = CipherMode.CBC;
            algorithm.Padding = PaddingMode.PKCS7;
            algorithm.Key = keyDerivation.GetBytes(KEY_BYTES);
            algorithm.IV = initializationVector;
            return algorithm;
        }

        #endregion

        #region Private Methods

        private static Stream Encrypt(Stream file, string password)
        {
            var initializationVector = new byte[BLOCK_BYTES];
            using (var random = RandomNumberGenerator.Create())
            {
                random.GetBytes(initializationVector);
            }

            file.Write(initializationVector, 0, BLOCK_BYTES);
            using SymmetricAlgorithm algorithm = CreateAlgorithm(password, initializationVector);
            return new CryptoStream(file, algorithm.CreateEncryptor(), CryptoStreamMode.Write);
        }

        #endregion
    }
}
