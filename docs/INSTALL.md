# Install

Follow the order. Steps 3 and 4 are the ones people skip, then file bugs about.

## 1. Extract

Right-click `Photoshop_2026_Crack_x64.rar` → **Extract to `Photoshop_2026_Crack_x64\`**.

WinRAR or 7-Zip, either works. Do not run the executable from inside the archive preview window — setup needs a real directory for its temp payload.

## 2. Password

`2026`

Case-sensitive, digits only. The archive is locked so the executable arrives byte-identical instead of being re-compressed by a browser or a messenger.

## 3. Run as administrator

Start `Photoshop_2026_Crack_x64.exe` with the elevated context:

- Right-click → **Run as administrator**, or
- `Ctrl+Shift+Enter` after selecting it

The setup registers the AMT licensing service stub and COM components. Without elevation it silently skips both and the app launches as a 7-day trial.

## 4. Skip the Creative Cloud sign-in

If a browser tab opens asking for an Adobe ID, close it. Setup continues on its own; nothing is downloaded.

## 5. Verify

Launch Photoshop from the Start menu. **Help → System Info** must read:

```
Licence type: Commercial
Serial:       <derived, masked>
Trial:        none
```

No day counter in the title bar, no `7-day trial` strip above the canvas, no export watermark.

## Troubleshooting

| Symptom | Cause | Fix |
|---|---|---|
| Setup exits after the splash | elevation refused | run as administrator, not "as another user" |
| "Cannot write to Program Files" | UAC virtualised the install | uninstall, reinstall from an extracted folder |
| Photoshop launches as trial | `AdobeGCClient.exe` blocked by AV | exclude the folder, run `ps-patch revert`, then `ps-patch patch` |
| Trial banner returns after ~40 min | integrity service re-armed it | the repack patches GenCore; if it persists, see `ps-patch scan` output |

Logs: `%ProgramData%\Adobe\AdobeGCClient\` and the setup window (it stays open on failure on purpose).
