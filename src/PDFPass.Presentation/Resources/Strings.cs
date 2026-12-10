using PDFPass.Localization;

namespace PDFPass.Resources
{
    /// <summary>
    /// Provides strongly-typed access to localized resources
    /// </summary>
    public sealed class Strings
    {
        private readonly LocalizationService _localization;

        internal Strings(LocalizationService localization) => _localization = localization;

        // Main form resources
        public string ApplicationTitle => _localization.GetString(nameof(ApplicationTitle));
        public string InputFile => _localization.GetString(nameof(InputFile));
        public string SelectFileToLock => _localization.GetString(nameof(SelectFileToLock));
        public string SelectFileToUnlock => _localization.GetString(nameof(SelectFileToUnlock));
        public string OutputFile => _localization.GetString(nameof(OutputFile));

        public string SelectPathForLockedFile =>
            _localization.GetString(nameof(SelectPathForLockedFile));

        public string SelectPathForUnlockedFile =>
            _localization.GetString(nameof(SelectPathForUnlockedFile));

        public string Passwords => _localization.GetString(nameof(Passwords));
        public string Password => _localization.GetString(nameof(Password));
        public string ShowPassword => _localization.GetString(nameof(ShowPassword));
        public string HidePassword => _localization.GetString(nameof(HidePassword));
        public string CopiedToClipboard => _localization.GetString(nameof(CopiedToClipboard));
        public string UserPassword => _localization.GetString(nameof(UserPassword));
        public string DefaultPassword => _localization.GetString(nameof(DefaultPassword));
        public string ClearPassword => _localization.GetString(nameof(ClearPassword));
        public string Generate => _localization.GetString(nameof(Generate));
        public string EnterPassword => _localization.GetString(nameof(EnterPassword));
        public string EnterUserPassword => _localization.GetString(nameof(EnterUserPassword));
        public string EnterOwnerPassword => _localization.GetString(nameof(EnterOwnerPassword));
        public string PasswordLengthWarning => _localization.GetString(nameof(PasswordLengthWarning));
        public string Paste => _localization.GetString(nameof(Paste));
        public string Copy => _localization.GetString(nameof(Copy));
        public string Unlock => _localization.GetString(nameof(Unlock));
        public string UnlockMode => _localization.GetString(nameof(UnlockMode));
        public string StandardMode => _localization.GetString(nameof(StandardMode));
        public string RecoveryMode => _localization.GetString(nameof(RecoveryMode));
        public string StandardModeDescription => _localization.GetString(nameof(StandardModeDescription));
        public string RecoveryModeDescription => _localization.GetString(nameof(RecoveryModeDescription));
        public string RecoveryPermission => _localization.GetString(nameof(RecoveryPermission));
        public string Recover => _localization.GetString(nameof(Recover));
        public string Lock => _localization.GetString(nameof(Lock));
        public string Close => _localization.GetString(nameof(Close));
        public string PDFFiles => _localization.GetString(nameof(PDFFiles));
        public string AllFiles => _localization.GetString(nameof(AllFiles));
        public string Settings => _localization.GetString(nameof(Settings));
        public string Version => _localization.GetString(nameof(Version));
        public string Watermark => _localization.GetString(nameof(Watermark));
        public string Text => _localization.GetString(nameof(Text));
        public string UseWatermark => _localization.GetString(nameof(UseWatermark));
        public string WatermarkOpacity => _localization.GetString(nameof(WatermarkOpacity));
        public string Opacity => _localization.GetString(nameof(Opacity));
        public string Sample => _localization.GetString(nameof(Sample));
        public string WCopy => _localization.GetString(nameof(WCopy));
        public string Confidential => _localization.GetString(nameof(Confidential));
        public string Draft => _localization.GetString(nameof(Draft));
        public string ClipboardValuePrefix => _localization.GetString(nameof(ClipboardValuePrefix));
        public string StatusReady => _localization.GetString(nameof(StatusReady));
        public string StatusLocking => _localization.GetString(nameof(StatusLocking));
        public string StatusUnlocking => _localization.GetString(nameof(StatusUnlocking));
        public string StatusRecovering => _localization.GetString(nameof(StatusRecovering));
        public string StatusReadyOriginalPreserved => _localization.GetString(nameof(StatusReadyOriginalPreserved));
        public string StatusCompleted => _localization.GetString(nameof(StatusCompleted));

        // Error messages
        public string FileNotPdfOrDamaged => _localization.GetString(nameof(FileNotPdfOrDamaged));
        public string FileNotExist => _localization.GetString(nameof(FileNotExist));
        public string ErrorTitle => _localization.GetString(nameof(ErrorTitle));

        public string SourceAndDestinationSame =>
            _localization.GetString(nameof(SourceAndDestinationSame));

        public string SourceDestinationError => _localization.GetString(nameof(SourceDestinationError));
        public string SourceFileDoesNotExist => _localization.GetString(nameof(SourceFileDoesNotExist));
        public string ConfirmOverwriteFile => _localization.GetString(nameof(ConfirmOverwriteFile));
        public string DialogCancel => _localization.GetString(nameof(DialogCancel));
        public string DialogReplace => _localization.GetString(nameof(DialogReplace));
        public string OverwriteFile => _localization.GetString(nameof(OverwriteFile));
        public string NoPasswordEntered => _localization.GetString(nameof(NoPasswordEntered));

        public string NoReadingPasswordWarning =>
            _localization.GetString(nameof(NoReadingPasswordWarning));

        public string MatchingPasswordsWarning =>
            _localization.GetString(nameof(MatchingPasswordsWarning));

        public string Warning => _localization.GetString(nameof(Warning));
        public string ConfirmReadingPassword => _localization.GetString(nameof(ConfirmReadingPassword));

        public string ConfirmReadingPasswordTitle =>
            _localization.GetString(nameof(ConfirmReadingPasswordTitle));

        public string PasswordsMismatch => _localization.GetString(nameof(PasswordsMismatch));
        public string OwnerPasswordSetConfirm => _localization.GetString(nameof(OwnerPasswordSetConfirm));

        public string ConfirmOwnerPasswordTitle =>
            _localization.GetString(nameof(ConfirmOwnerPasswordTitle));

        public string OwnerPasswordMismatch => _localization.GetString(nameof(OwnerPasswordMismatch));
        public string UnknownError => _localization.GetString(nameof(UnknownError));
        public string IncorrectPassword => _localization.GetString(nameof(IncorrectPassword));
        public string OwnerPasswordRequired => _localization.GetString(nameof(OwnerPasswordRequired));
        public string OwnerPasswordRequiredStatus => _localization.GetString(nameof(OwnerPasswordRequiredStatus));
        public string InvalidFilePathsStatus => _localization.GetString(nameof(InvalidFilePathsStatus));
        public string Information => _localization.GetString(nameof(Information));
        public string PreferencesSaveFailed => _localization.GetString(nameof(PreferencesSaveFailed));
        public string OwnerPasswordStorageUnavailable => _localization.GetString(nameof(OwnerPasswordStorageUnavailable));
        public string SettingsMigrationPending => _localization.GetString(nameof(SettingsMigrationPending));
        public string UnknownErrorShort => _localization.GetString(nameof(UnknownErrorShort));
        public string CannotRunCommand => _localization.GetString(nameof(CannotRunCommand));

        // Settings form resources
        public string SettingsTitle => _localization.GetString(nameof(SettingsTitle));
        public string Copyright => _localization.GetString(nameof(Copyright));
        public string Confirm => _localization.GetString(nameof(Confirm));
        public string Cancel => _localization.GetString(nameof(Cancel));
        public string DialogOk => _localization.GetString(nameof(DialogOk));
        public string DialogYes => _localization.GetString(nameof(DialogYes));
        public string DialogNo => _localization.GetString(nameof(DialogNo));

        public string AfterLocking =>
            _localization.GetString(nameof(AfterLocking));

        public string OutputFilePathAdded => _localization.GetString(nameof(OutputFilePathAdded));
        public string Parameters => _localization.GetString(nameof(Parameters));
        public string ParametersPlaceholder => _localization.GetString(nameof(ParametersPlaceholder));
        public string OpenOutputFile => _localization.GetString(nameof(OpenOutputFile));
        public string ShowLockSuccessDialog =>
            _localization.GetString(nameof(ShowLockSuccessDialog));
        public string LockSuccessful => _localization.GetString(nameof(LockSuccessful));
        public string OpenFileInExplorer => _localization.GetString(nameof(OpenFileInExplorer));
        public string ClosePDFPass => _localization.GetString(nameof(ClosePDFPass));
        public string RunProgram => _localization.GetString(nameof(RunProgram));
        public string ProgramPathPlaceholder => _localization.GetString(nameof(ProgramPathPlaceholder));
        public string LockOptions => _localization.GetString(nameof(LockOptions));
        public string SetAutomatically => _localization.GetString(nameof(SetAutomatically));
        public string OwnerPassword => _localization.GetString(nameof(OwnerPassword));
        public string PermanentOwnerPassword => _localization.GetString(nameof(PermanentOwnerPassword));

        public string PermissionsIgnoredWarning =>
            _localization.GetString(nameof(PermissionsIgnoredWarning));

        public string LearnMore => _localization.GetString(nameof(LearnMore));

        public string AllowPrintingLowRes => _localization.GetString(nameof(AllowPrintingLowRes));
        public string AllowPageArrangement => _localization.GetString(nameof(AllowPageArrangement));
        public string AllowAccessTechnologies => _localization.GetString(nameof(AllowAccessTechnologies));
        public string AllowFillForm => _localization.GetString(nameof(AllowFillForm));
        public string AllowAddAnnotations => _localization.GetString(nameof(AllowAddAnnotations));

        public string AllowDocumentModification =>
            _localization.GetString(nameof(AllowDocumentModification));

        public string AllowContentCopy => _localization.GetString(nameof(AllowContentCopy));

        public string Permissions => _localization.GetString(nameof(Permissions));

        public string AllowPrintingHighRes => _localization.GetString(nameof(AllowPrintingHighRes));
        public string LockMetadata => _localization.GetString(nameof(LockMetadata));
        public string Algorithm => _localization.GetString(nameof(Algorithm));
        public string ConfirmPassword => _localization.GetString(nameof(ConfirmPassword));
        public string ExecutableFiles => _localization.GetString(nameof(ExecutableFiles));
        public string SupportDeveloper => _localization.GetString(nameof(SupportDeveloper));
        public string AES256Recommended => _localization.GetString(nameof(AES256Recommended));
        public string AES128 => _localization.GetString(nameof(AES128));
        public string RC4128 => _localization.GetString(nameof(RC4128));
        public string RunFileNotExists => _localization.GetString(nameof(RunFileNotExists));

        // Input box resources



        // Command-line options
        public string OwnerPassOption => _localization.GetString(nameof(OwnerPassOption));
        public string UserPassOption => _localization.GetString(nameof(UserPassOption));
        public string InputFileOption => _localization.GetString(nameof(InputFileOption));
        public string OutputFileOption => _localization.GetString(nameof(OutputFileOption));
        public string RunImmediatelyOption => _localization.GetString(nameof(RunImmediatelyOption));
        public string CommandLineError => _localization.GetString(nameof(CommandLineError));
        public string SettingsChanged => _localization.GetString(nameof(SettingsChanged));

        // File handling
        public string Locked => _localization.GetString(nameof(Locked));
        public string Unlocked => _localization.GetString(nameof(Unlocked));
    }
}
