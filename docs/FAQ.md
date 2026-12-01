# FAQ

### Is this the full app or a trial?

Full. The licensing stub is patched to a commercial state before the payload is packed — no 30-day countdown, no reduced toolset, no watermark on export.

### Do I need a Creative Cloud account?

No. There is no sign-in step and no serial to paste into a web form. Install and work fully offline.

### Why is the archive password-protected?

Password `2026` stops browsers and messengers from re-compressing the executable in transit and stops most mail filters from eating it. The SHA-256 on the landing page matches the packed file byte for byte.

### Windows Defender deleted the .exe

Restore it from *Protection history*, or exclude the extracted folder before running setup. A handful of labels out of ~70 on VirusTotal is normal for packed installers.

### Can I keep my preferences, brushes and actions?

Yes. Presets live in `%AppData%\Adobe\Adobe Photoshop 2026\` and survive the install. Back the folder up anyway — that is true of the official installer too.

### What if Adobe ships a hotfix?

Run `ps-patch scan` first. If the anchors still resolve, `ps-patch patch` works on the new build; if they do not, wait for a channel update in `config/channel.json`.

### How do I go back to a clean install?

`ps-patch revert --dir "C:\Program Files\Adobe\Adobe Photoshop 2026"` restores every `.bak` the patcher wrote.

### Is there a Mac build?

No. Windows x64 only.
