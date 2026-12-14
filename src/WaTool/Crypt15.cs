namespace WaTool;

/// <summary>
/// Decrypts a WhatsApp backup into msgstore.db. The decryption is still to come (DEC in docs\TODO.md); until then
/// this says so, and <c>wa build</c> still builds analysis.db from a msgstore.db decrypted some other way.
/// </summary>
static class Crypt15
{
    public static void Decrypt(byte[] rootKey, string inPath, string outPath)
    {
        if (!File.Exists(inPath))
            throw new UserError(S.Errors.BackupNotFound(inPath));
        throw new UserError(S.Errors.NoDecryptionYet);
    }
}
