using iText.Kernel.Pdf;
using PDFPass.Preferences;

namespace PDFPass.Pdf;

internal static class DesktopEncryption
{
    internal static WriterProperties CreateWriterProperties(string userPassword, string? ownerPassword)
    {
        var options = GetOptions(Settings.DefaultState);
        return PdfUtils.CreateEncryptionWriterProperties(userPassword, ownerPassword, options.Permissions,
            options.EncryptionFlags);
    }

    internal static PdfEncryptionOptions GetOptions(SettingsState settings)
    {
        var encryptionProperties = (int)settings.encryption_type;
        if (!settings.encrypt_metadata)
        {
            encryptionProperties |= EncryptionConstants.DO_NOT_ENCRYPT_METADATA;
        }

        var documentOptions = 0;
        if (settings.allow_printing) documentOptions |= EncryptionConstants.ALLOW_PRINTING;
        if (settings.allow_degraded_printing) documentOptions |= EncryptionConstants.ALLOW_DEGRADED_PRINTING;
        if (settings.allow_modifying) documentOptions |= EncryptionConstants.ALLOW_MODIFY_CONTENTS;
        if (settings.allow_modifying_annotations) documentOptions |= EncryptionConstants.ALLOW_MODIFY_ANNOTATIONS;
        if (settings.allow_copying) documentOptions |= EncryptionConstants.ALLOW_COPY;
        if (settings.allow_form_fill) documentOptions |= EncryptionConstants.ALLOW_FILL_IN;
        if (settings.allow_assembly) documentOptions |= EncryptionConstants.ALLOW_ASSEMBLY;
        if (settings.allow_screenreaders) documentOptions |= EncryptionConstants.ALLOW_SCREENREADERS;

        return new PdfEncryptionOptions(documentOptions, encryptionProperties);
    }
}
