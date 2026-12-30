<img src="assets/icon.png" width="96" alt="">

# Animation Review Player

A Windows video player for animators. Step through a shot frame by frame, press **Draw**, sketch on the frame and leave yourself notes. Everything stays on your computer: no account, no uploads.

## Install

1. Download [AnimationReviewPlayer-Setup-1.1.3.exe](../../raw/HEAD/AnimationReviewPlayer-Setup-1.1.3.exe).
2. Run it. It installs for you only and does not need administrator rights.
3. Start **Animation Review Player** from the Start menu. To play a video from Explorer, right-click it and choose **Open with**.

The installer is not code-signed, so Windows may say it protected your PC. If you downloaded it from this page, choose **More info**, then **Run anyway**.

Needs Windows 10 or 11 with Microsoft Edge (included with Windows) or Google Chrome.

## What it does

- **Play:** your opened videos listed beside the picture, frame stepping, mouse-wheel scrubbing, loop ranges, 0.1× to 4× speed, custom first frame number, image sequences.
- **Draw:** tapered brush and pen with adjustable smoothing, eraser, shapes, text, laser pointer, eyedropper, copy and paste between frames, ghosting, tracing paper.
- **Notes:** tied to frames, with a done tick and pasted pictures.
- **Compare:** side by side, A/B, wipe, overlay and difference.
- **Export:** MP4 with drawings, marked-up frames, an illustrated report, CSV, or a full backup.

Press **?** in the app for every keyboard shortcut.

## Formats

H.264 MP4 and MOV and most WebM files play. ProRes, DNx, and some HEVC and MKV files do not, because playback uses the browser's own decoders. Images: PNG, JPG, WebP, GIF, BMP, AVIF.

## Your data

Notes, drawings and a copy of each clip in your library (up to about 2 GB each) are kept in `%LOCALAPPDATA%\Animation Review Player\Data`. Uninstalling asks before deleting them. Use **Export > Back up all notes and drawings** to keep a copy elsewhere; backups do not include the videos.

The page's security policy blocks all network access. The launcher allows it to read local files so that it can open the video you choose.

**Portable use:** put `Animation Review Player.exe`, `index.html` and an empty folder named `data` together, and notes are kept in that folder.

**Moving from an older copy:** close it, then run the installer with the location of its `data` folder:

```powershell
& ".\AnimationReviewPlayer-Setup-1.1.3.exe" "/import=C:\path\to\old\data"
```

## Build

No tools to install; it uses the C# compiler included with Windows.

```powershell
powershell -ExecutionPolicy Bypass -File build.ps1
```

The installer is written to `dist\`. The version number is in `VERSION`.

| Path | What it is |
| --- | --- |
| `app/index.html` | The whole app |
| `src/Launcher.cs` | Opens the app in its own window |
| `src/Setup.cs` | Installer and uninstaller |
| `assets/` | Icon (`icon.png` is the full-size picture) and the script that draws it |

## License

[MIT](LICENSE)
