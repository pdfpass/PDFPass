using iText.Kernel.Pdf;
using PDFPass.Preferences;

namespace PDFPass.Pdf;

internal static class DesktopEncryption
{
    internal static WriterProperties CreateWriterProperties(string userPassword, string? ownerPassword)
    {
        var encryptionProperties = (int)Settings.encryption_type;
        if (!Settings.encrypt_metadata)
        {
            encryptionProperties |= EncryptionConstants.DO_NOT_ENCRYPT_METADATA;
        }

        var documentOptions = 0;
        if (Settings.allow_printing) documentOptions |= EncryptionConstants.ALLOW_PRINTING;
        if (Settings.allow_degraded_printing) documentOptions |= EncryptionConstants.ALLOW_DEGRADED_PRINTING;
        if (Settings.allow_modifying) documentOptions |= EncryptionConstants.ALLOW_MODIFY_CONTENTS;
        if (Settings.allow_modifying_annotations) documentOptions |= EncryptionConstants.ALLOW_MODIFY_ANNOTATIONS;
        if (Settings.allow_copying) documentOptions |= EncryptionConstants.ALLOW_COPY;
        if (Settings.allow_form_fill) documentOptions |= EncryptionConstants.ALLOW_FILL_IN;
        if (Settings.allow_assembly) documentOptions |= EncryptionConstants.ALLOW_ASSEMBLY;
        if (Settings.allow_screenreaders) documentOptions |= EncryptionConstants.ALLOW_SCREENREADERS;

        return PdfUtils.CreateEncryptionWriterProperties(userPassword, ownerPassword, documentOptions,
            encryptionProperties);
    }
}
