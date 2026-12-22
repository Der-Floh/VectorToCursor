# <img src="https://raw.githubusercontent.com/Der-Floh/VectorToCursor/main/Assets/icon.svg" alt="" height="48"/> Vector To Cursor

[![Release](https://img.shields.io/github/v/release/Der-Floh/VectorToCursor)](https://github.com/Der-Floh/VectorToCursor/releases/latest)
[![Downloads](https://img.shields.io/github/downloads/Der-Floh/VectorToCursor/total)](https://github.com/Der-Floh/VectorToCursor/releases)
[![WinGet](https://img.shields.io/badge/WinGet-Available-0078D4?logo=windows)](https://winget.run/search?query=VectorToCursor)
[![CI](https://github.com/Der-Floh/VectorToCursor/actions/workflows/ci.yml/badge.svg)](https://github.com/Der-Floh/VectorToCursor/actions/workflows/ci.yml)

Vector To Cursor converts SVG files into Windows cursors (`.cur`), and animated SVGs into animated cursors (`.ani`). Click where a cursor points, see it in its actual sizes, and save a single cursor or a whole set at once. Every file holds one image per size, by default 32, 48, 64, 96, 128 and 256 px, each drawn directly from the vector data, so the pointer stays sharp at every size Windows shows it in.

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="https://raw.githubusercontent.com/Der-Floh/VectorToCursor/main/.github/previews/preview-dark.png">
  <img alt="Shows a preview of Vector To Cursor" src="https://raw.githubusercontent.com/Der-Floh/VectorToCursor/main/.github/previews/preview-light.png">
</picture>

### [Download Latest Release](https://github.com/Der-Floh/VectorToCursor/releases/latest)

### [Use Web Version](https://der-floh.github.io/VectorToCursor)

## Usage

1. Drop your SVG files onto the window, or pick them with **Choose files**.
2. Click where each cursor points. The hotspot snaps to the corners, edges and center of the artwork. Scroll to zoom in for more precision, nudge it with the arrow keys, or type its coordinates.
3. Open **Preview** to see a cursor in every size, and hover one to try it as your pointer.
4. Save the selected cursor, or choose **Save all** to save every cursor next to its SVG file, to a folder or as a ZIP archive.

To turn the saved cursors into a pointer scheme that others can install, use [Cursor Installer Creator](https://github.com/Der-Floh/Cursor-Installer-Creator).

## Features

- Convert several SVG files at once
- Drag and Drop SVG files
- Set the hotspot with the mouse, the keyboard or by typing it, and zoom in up to 32 times to place it exactly
- Preview every cursor in its actual sizes, on a light and a dark background, and try it as your pointer
- Animated cursors from CSS and SMIL animations
- Choose the sizes, the image format, the edge color and the frame rate
- Light and Dark Mode
- Windows app for x64, x86 and Arm64 that updates itself, and a web version that runs entirely in your browser

## Installation

Download the setup or the portable archive for your processor from the [latest release](https://github.com/Der-Floh/VectorToCursor/releases/latest): `win-x64` for most PCs, `win-arm64` for Windows on Arm, `win-x86` for 32-bit Windows.

- **Setup** (`VectorToCursor-win-x64-Setup.exe`): installs into `%LocalAppData%\VectorToCursor` without administrator rights. Uninstall it under *Settings > Apps > Installed apps*.
- **Portable** (`VectorToCursor-win-x64-Portable.zip`): extract it anywhere and run `Vector To Cursor.exe`.

Version 1 was a command-line tool, which this app replaces. Installing version 2 removes the commands `VectorToCursor` and `vtc` along with their `PATH` entry. If your scripts need them, [version 1.0.0](https://github.com/Der-Floh/VectorToCursor/releases/tag/v1.0.0) stays available.

## How it converts

### Hotspot

- **Coordinates:** they use the SVG's own coordinate system, the units of its `viewBox`, or pixels if it has none. You can read the point straight from your vector editor.
- **Scaling:** for each size the point is scaled like the artwork, then rounded down to the pixel that contains it. The Preview page shows that pixel for every size.

### Rendering

- **Sizes:** every size is drawn directly from the vector data, never downscaled from a larger image.
- **Non-square artwork:** scaled to fit and centered on whole pixels; the margins stay transparent.
- **Requirements:** the SVG needs a `viewBox` or an absolute `width`/`height`. A `transform` on the root `<svg>` element is not supported; wrap the content in a `<g>` instead.
- **External resources:** the Windows app loads files in the SVG's folder and `data:` URIs, the web version only `data:` URIs. Nothing is fetched from the network.
- **Text:** the Windows app uses the fonts installed on your PC. The web version has only one built-in font, so convert text to paths before you use it there.

### Animated cursors

- **Detection:** CSS animations (`@keyframes` with the `animation` properties) and SMIL elements such as `<animate>` and `<animateTransform>` make the output an `.ani` file.
- **Loop:** one loop lasts until every animation repeats exactly, the least common multiple of their lengths. Loops longer than 10 minutes are rejected.
- **Frames:** the loop is sampled evenly at the chosen frame rate, 30 per second by default. The rate must divide 60, because animated cursors count time in sixtieths of a second.
- **Identical frames:** a frame that looks exactly like the one before it, pixel for pixel in every size, isn't stored again; the frame before is shown longer instead. A frame that repeats an earlier one is stored once and shown again from there. So a pause or a held pose adds almost nothing to the file. A loop may have at most 1,800 distinct frames.
- **Hotspot:** every frame shares the same hotspot.
- **CSS support:** opacity, fill and stroke with their opacities, stroke width, dash array and dash offset, and the transforms rotate, translate, scale and skew, eased with linear, the `ease` keywords, `cubic-bezier()` without overshoot or single steps. Anything that can't be played back exactly is reported as an error instead of producing a different animation.

### Image format

- **One format per file:** every image of a cursor is stored the same way. Windows ignores the PNG images of a cursor that also holds BMP images and scales up a smaller BMP instead.
- **BMP:** 32-bit BMP, which every program that reads cursor files can load.
- **PNG:** a fraction of the size, and Windows draws it exactly like BMP at every size. Some programs that load cursor files themselves, such as WinForms, reject it.
- **64 KB limit of animated cursors:** every frame of an `.ani` file is a complete cursor file, and Windows refuses the whole animation when an image starts 64 KB (65,536 bytes) or more into its frame, however large or small the file is. Images are stored smallest first. As BMP they take:

  | Size | 32 px | 48 px | 64 px | 96 px | 128 px | 256 px |
  |---|---:|---:|---:|---:|---:|---:|
  | BMP image | 4.2 KB | 9.4 KB | 16.5 KB | 37.2 KB | 66.0 KB | 264.0 KB |

  So with the default sizes the 128 px image already starts at 67 KB. BMP frames fit with, for example, the sizes 32, 48, 64 and 96, or 48, 64, 96 and 128, but never with 128 and 256 px together. PNG frames are far smaller and only reach the limit with very noisy artwork.
- **Automatic:** BMP for `.cur` files, and for `.ani` files whose frames fit as BMP; otherwise PNG. With the default sizes, animated cursors use PNG.

### Transparent pixels

- **Why they get a color:** Windows scales a cursor whenever no image matches the requested size (for example 80 or 144 px), and it does so without premultiplying alpha. The color of fully transparent pixels then bleeds into the edges; left black, it shows up as a dark fringe.
- **Band:** within the **Edge color** percentage of the cursor size (default 5%, rounded up: 2 px at 32 px up to 13 px at 256 px), transparent pixels take the color of the nearest edge pixel.
- **Beyond the band:** all remaining transparent pixels share one color per image, the average of the band's outer edge. Windows never samples that far from an edge, and a flat area keeps PNG images small.
- **Noise filter:** pixels below alpha 16 don't pass on their color, because after un-premultiplying it is mostly rounding noise; they take the nearest reliable edge color instead. If the whole artwork is that faint, every visible pixel counts.
- **Unchanged look:** alpha is never changed, so at native sizes the cursor looks exactly as rendered.

## Privacy Policy

Vector To Cursor does not collect, store, or transmit any personal data.

- **Your files:** they are converted on your device. The web version runs entirely in your browser and never uploads them.
- **Update check:** the Windows app contacts the public GitHub Releases API (`https://api.github.com/repos/Der-Floh/VectorToCursor/releases/latest`) once at startup to compare your version against the latest release, and downloads a newer one from GitHub. Both can be turned off in the settings. The requests send only a generic `User-Agent` header with the app's version. The web version performs no update check.
- **Settings:** the Windows app keeps them in `%APPDATA%\Vector To Cursor\settings.json`, the web version in the browser's local storage.

### If you found an error or want to submit an idea feel free to create an [Issue](https://github.com/Der-Floh/VectorToCursor/issues/new) or view all [Issues](https://github.com/Der-Floh/VectorToCursor/issues)

## 📜 License

Licensed under the [MIT License](https://raw.githubusercontent.com/Der-Floh/VectorToCursor/main/LICENSE.txt).

<br>
<br>

[!["Buy me a coffee"](https://raw.githubusercontent.com/Der-Floh/Der-Floh/main/_meta/BuyMeACoffee/Buttons%20%26%20Icons/orange-button-x180.png)](https://www.buymeacoffee.com/der_floh)
