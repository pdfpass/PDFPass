# Desktop host integration

Compose one `MainPresenter` per main window with its own view, dialogs, model, and settings state. Load ordinary preferences into a `SettingsState` through `ISettingsStore` and load the owner password independently through `ISecretStore`. Share that state instance with the presenter and preferences UI. Apply the startup paths, passwords, and immediate-run flag before awaiting `InitializeAsync`. WinForms composes these dependencies in `Program` and starts the presenter from the form's Load event.

Pass the owning host's `SettingsState` to `MainPresenter` and to `PdfFileProcessor` when using the synchronous processor. Each processor reads lock options from its supplied state when locking starts. For local PDFs, construct `PdfUtils` with `PdfFileSystem` from `PDFPass.Infrastructure`. Wrap it in `DesktopPdfOperations` for the presenter and pass it directly to the synchronous processor. The CLI composes the same filesystem adapter.

Create a `LocalizationService` from the saved language when composing a desktop host. Inject that instance into the main form, dialogs, presenter, and any synchronous file processor used by that host. Use its `Strings` accessor for typed RESX lookups and `GetFormattedString` for culture-aware formatting. Pass its `Culture` explicitly when applying other culture-sensitive operations such as heading casing.

| Contract | Responsibility |
| --- | --- |
| `IMainView` | Read or update input fields and mode, show status, disable workflow controls while busy, and close the window when requested. |
| `IMainDialogs` | Show host-owned dialogs. Complete the task when the dialog closes. Warnings and overwrite prompts return true for Yes. Password prompts return null on cancellation and honor `allowPasswordReveal`. A saved settings dialog updates the shared settings instance before returning. |
| `IOutputShell` | Launch commands, open output, and reveal output in the host's file manager. In the three-argument `RunCommand` overload, preserve the configured argument string and append the supplied output path as one argument using the host's syntax. WinForms quotes the appended path. The default overload implementation preserves the previous raw concatenation for existing adapters. The presenter awaits `RevealFileAsync`; the default implementation calls the existing synchronous adapter method. WinForms resolves the shell item on a worker and asks Windows Explorer to select it on the UI thread. |
| `ISettingsStore` | Load and save ordinary preferences. `JsonSettingsStore` persists a versioned `SettingsPreferences` snapshot. The preferences dialog merges edited fields into the latest snapshot, and language changes remain a separate update. |
| `ISecretStore` | Read a host-protected owner password and support atomic read-modify-write. Return null for a missing password and surface access or protection errors to the caller. `PDFPass.Credentials` provides the native desktop adapters. |
| `IPdfOperations` | Provide synchronous local-path validation, inspection, password checks, and PDF writes. `DesktopPdfOperations` uses Core for PDF work and the injected filesystem adapter for path equivalence and publication. Tests can pass a fake adapter to control results, timing, and failures. |

## Persistence and migration

WinForms stores `settings.json` under `LocalApplicationData/PDFPass`. Its schema uses `schema_version` and a typed `preferences` object with the existing preference names. The JSON file contains ordinary preferences only. The store writes and flushes a temporary file in the same directory, then replaces the destination under a cross-process file lock. Missing, invalid, or inaccessible JSON loads defaults. An explicit save can repair invalid JSON. A file with an unsupported schema version is preserved.

The `lock_algorithm` and `lock_metadata` properties use the existing `encryption_type` and `encrypt_metadata` keys in JSON and during Registry migration. `PDFPass.Preferences.LockAlgorithm` defines the persisted algorithm values. RC4-128 is 1, AES-128 is 2, and AES-256 is 3.

The Windows secret adapter stores the owner password in `owner-password.bin` under the same directory, protected with current-user DPAPI. The adapter serializes password updates independently of preferences. A missing or empty password gets a generated default after migration. If secure storage is unavailable, the host can continue with ordinary preferences and credentials supplied for the current operation.

WinForms checks for the legacy `HKCU\Software\PDFPASS` key only until `settings.json.migrated` records migration completion. The initial check enumerates the parent key, so a fresh profile never opens or creates the application key. Migration imports and verifies ordinary preferences, then transfers and verifies the owner password in the secure store. If the initial Registry read fails, a retry imports the legacy values for fields the user has left untouched. If password transfer fails after preference import, a retry preserves the current JSON preferences and any password already stored in the destination. Legacy Registry values remain intact, including older plaintext Registry values. No Registry writes occur during migration.

New desktop hosts can compose `SecretStores.ForCurrentUser()` and await `SettingsState.TryLoadOwnerPasswordAsync` and `TrySaveOwnerPasswordAsync` on the UI thread. These methods run the store calls on a worker and preserve the in-memory value if the store is unavailable. The host can still load ordinary settings and accept a password for an individual operation.

On macOS, the adapter uses the default Keychain through Apple's Security.framework. On Linux, the adapter uses the persistent default collection of the session's Secret Service through Tmds.DBus.Protocol and requires an encrypted session. Both use a credential scoped to `com.pdfpass.PDFPass` and an empty per-user lock file to serialize updates across processes. They report a missing, locked, or inaccessible native store without requesting an unlock prompt or writing the password to a file. The JSON format is shared across hosts. Each operating system keeps its credentials in its own native store.

Run the [native credential checks](native-credential-checks.md) on each operating system.

## Threading and window lifetime

Call and await presenter methods on the owning UI thread with the host's UI synchronization context active. The presenter captures paths, passwords, watermark inputs, and settings before asynchronous decisions. It uses worker threads for filesystem checks, PDF inspection, password verification, locking, unlocking, and recovery. Worker adapters receive operation data and must avoid accessing the UI or live host settings. View, dialog, and shell callbacks resume on the calling UI context. Headless adapters can use the same workflows with thread-agnostic test doubles.

The presenter accepts one workflow at a time per window, from initialization, input inspection or validation through dialogs, writing, and post-processing. Calls made while busy complete without starting another workflow. The host should disable commands and path editing while busy and report input changes after a user selection, excluding presenter-driven text updates. `SetBusy` is an optional view callback for existing adapters. WinForms also rejects drag-and-drop and ordinary close requests while busy. Keep the view and its dispatcher alive until the workflow finishes. A configured close-after action runs after the final busy-state update, so the host can dispose the window in `Close`. PDF writes run to completion once started, allowing Infrastructure to publish or clean up the staged output.

Expected filesystem and PDF errors go through the existing dialogs and skip success actions. After a successful write, the presenter reports completion and runs the configured command, open, reveal, and close actions in order. A shell failure is reported and later configured actions still run. The caller should observe the returned task for any adapter failure that escapes workflow error handling. The busy flag is released in a finally block.

## Language switching

Each localization instance owns its selected culture. The service passes that culture to RESX lookup and formatting, including on background threads. It leaves the calling thread's culture and UI culture alone. Lookups can run concurrently, and a formatted lookup uses the same culture for the template and its arguments.

Call `SetLanguage` on the owning UI thread in WinForms. An actual language change synchronously raises that instance's `LanguageChanged` event. Views that subscribe refresh from the current strings and unsubscribe on disposal. A host that switches language off the UI thread must dispatch view updates to the owning thread. Future automatically suggested filenames use the selected language. Existing output field text is preserved when the language changes.

## Output safety

- The presenter carries the captured destination and its overwrite decision into Core. An output that appears after the absent-file check is preserved. Approval for an existing output applies to the destination path. Core checks path equivalence and validates the input before asking Infrastructure to create a sibling staging file. Infrastructure applies the destination's Windows ACL and EFS settings or Unix permission bits at staging creation and publishes only after the PDF closes successfully. Custom PDF adapters must enforce the same overwrite contract at write time. See the [output safety audit](engineering-hardening-audit.md).
- Desktop workflows use local filesystem paths and existing localized filename suggestions. Each accepted workflow captures the process working directory once. Relative input and output paths resolve against that directory, including during startup inspection followed by immediate locking. PDF adapters and output shell callbacks receive the resolved absolute paths. The view keeps its existing path text and localized suggestions. The presenter serializes each window's workflow, while the filesystem and Core govern separate windows or processes targeting the same path.

Presentation targets portable .NET and depends on Core. Toolkit controls, native dialogs, clipboard access, shell launching, and password protection live in host adapters.
