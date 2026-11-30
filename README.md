# Amplitude Soundboard: Discord edition
![Amplitude Soundboard](Branding/Banner.png)

An unofficial fork of [dan0v/AmplitudeSoundboard](https://github.com/dan0v/AmplitudeSoundboard), reworked for one job: playing sounds into Discord from a Mac. Your microphone and the soundboard are mixed together into a virtual audio device, so Discord hears your voice and your sounds through a single input.

## What's different from upstream

- **Mic mixing.** Your mic and your sounds are mixed into [BlackHole](https://github.com/ExistentialAudio/BlackHole), and Discord uses BlackHole as its input. You can pick which input channel to use (Input 1, Input 2 or stereo), which helps with audio interfaces.
- **Live mixer.** Separate strips for Mic, Sounds → Discord, Discord master and Monitor, each with a level meter, volume and mute.
- **Single-window redesign.** One window with a pad grid, pad colors and sizes, search, in-place editing, a guided **Set up Discord** screen and a **Stop all** button. It replaces the old windows for the grid, sound list, settings, theme and output profiles.
- **No phoning home.** The automatic update checker is removed, so the app doesn't contact any server. The Avalonia build telemetry package is excluded, NuGet is limited to nuget.org, and the build scripts turn off .NET CLI telemetry.
- **macOS packaging fixes.** The macOS BASS add-ons are the official un4seen builds. `MacOS.sh` ad-hoc signs the app, so Apple Silicon builds open instead of being reported as "damaged".

Only macOS on Apple Silicon has been built and tested. The Windows and Linux code from upstream is still here and compiles, but this fork hasn't tested it.

## Build (macOS)

1. Install the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0).
2. Build and package the app:
   ```bash
   ./Publish/MacOS/MacOS.sh osx-arm64
   ```
   This puts `Amplitude Soundboard.app` in `Publish/MacOS/Output/` and a `.tar.gz` of it in `Publish/`. Use `osx-x64` instead for Intel Macs.
3. Copy `Amplitude Soundboard.app` to `/Applications`.

If you download the app instead of building it yourself, macOS may still call it "damaged", because it isn't signed with an Apple Developer ID. To clear the quarantine flag:
```bash
xattr -dr com.apple.quarantine "/Applications/Amplitude Soundboard.app"
```

macOS resets the app's microphone and Accessibility permissions each time you rebuild it, because the ad-hoc signature changes. Grant them again after each new build.

## Set up Discord

1. Install BlackHole, then restart your Mac:
   ```bash
   brew install --cask blackhole-2ch
   ```
2. Open Amplitude Soundboard and follow **Set up Discord**:
   - click **Use BlackHole 2ch**;
   - turn on **Mix into Discord**;
   - allow microphone access when macOS asks.
3. In Discord, open **Settings → Voice & Video**:
   - set **Input Device** to **BlackHole 2ch**;
   - turn off **Noise Suppression** and **Echo Cancellation**. They treat soundboard audio as noise and cut it out.
4. Use Discord's **Let's Check** mic test, then talk and play a pad. You should hear both.

You hear your sounds through the **Monitor** output (your headphones or speakers), set in the Mixer tab. Global hotkeys need Accessibility permission: **System Settings → Privacy & Security → Accessibility**.

## Credits

Amplitude Soundboard was created by [dan0v](https://github.com/dan0v) and its contributors. All of the original app's credit goes to them. For the official, cross-platform version, use the [upstream project](https://github.com/dan0v/AmplitudeSoundboard).

<!-- ALL-CONTRIBUTORS-LIST:START - Do not remove or modify this section -->
<!-- prettier-ignore-start -->
<!-- markdownlint-disable -->
<table>
  <tbody>
    <tr>
      <td align="center" valign="top" width="14.28%"><a href="https://github.com/dan0v"><img src="https://avatars.githubusercontent.com/u/7658521?v=4?s=100" width="100px;" alt="dan0v"/><br /><sub><b>dan0v</b></sub></a><br /><a href="https://github.com/dan0v/AmplitudeSoundboard/commits?author=dan0v" title="Code">💻</a> <a href="https://github.com/dan0v/AmplitudeSoundboard/issues?q=author%3Adan0v" title="Bug reports">🐛</a> <a href="#design-dan0v" title="Design">🎨</a> <a href="https://github.com/dan0v/AmplitudeSoundboard/commits?author=dan0v" title="Documentation">📖</a> <a href="#maintenance-dan0v" title="Maintenance">🚧</a> <a href="#platform-dan0v" title="Packaging/porting to new platform">📦</a> <a href="https://github.com/dan0v/AmplitudeSoundboard/pulls?q=is%3Apr+reviewed-by%3Adan0v" title="Reviewed Pull Requests">👀</a> <a href="#userTesting-dan0v" title="User Testing">📓</a></td>
      <td align="center" valign="top" width="14.28%"><a href="https://github.com/Taylor-Cozy"><img src="https://avatars.githubusercontent.com/u/19821121?v=4?s=100" width="100px;" alt="Taylor Hetherington"/><br /><sub><b>Taylor Hetherington</b></sub></a><br /><a href="https://github.com/dan0v/AmplitudeSoundboard/commits?author=Taylor-Cozy" title="Code">💻</a> <a href="#userTesting-Taylor-Cozy" title="User Testing">📓</a> <a href="https://github.com/dan0v/AmplitudeSoundboard/commits?author=Taylor-Cozy" title="Documentation">📖</a> <a href="#design-Taylor-Cozy" title="Design">🎨</a></td>
      <td align="center" valign="top" width="14.28%"><a href="https://github.com/John-Cozy"><img src="https://avatars.githubusercontent.com/u/36801893?v=4?s=100" width="100px;" alt="John"/><br /><sub><b>John</b></sub></a><br /><a href="https://github.com/dan0v/AmplitudeSoundboard/commits?author=John-Cozy" title="Code">💻</a> <a href="#userTesting-John-Cozy" title="User Testing">📓</a> <a href="https://github.com/dan0v/AmplitudeSoundboard/commits?author=John-Cozy" title="Documentation">📖</a> <a href="#design-John-Cozy" title="Design">🎨</a></td>
      <td align="center" valign="top" width="14.28%"><a href="https://github.com/scottajevans"><img src="https://avatars.githubusercontent.com/u/39980206?v=4?s=100" width="100px;" alt="scottajevans"/><br /><sub><b>scottajevans</b></sub></a><br /><a href="#translation-scottajevans" title="Translation">🌍</a></td>
      <td align="center" valign="top" width="14.28%"><a href="https://github.com/SonjaVredeveld"><img src="https://avatars.githubusercontent.com/u/10913197?v=4?s=100" width="100px;" alt="SVredeveld"/><br /><sub><b>SVredeveld</b></sub></a><br /><a href="#translation-SonjaVredeveld" title="Translation">🌍</a></td>
      <td align="center" valign="top" width="14.28%"><a href="https://github.com/GF1977"><img src="https://avatars.githubusercontent.com/u/13718260?v=4?s=100" width="100px;" alt="Ilia Opiakin"/><br /><sub><b>Ilia Opiakin</b></sub></a><br /><a href="#translation-GF1977" title="Translation">🌍</a></td>
      <td align="center" valign="top" width="14.28%"><a href="https://github.com/AntoSkate"><img src="https://avatars.githubusercontent.com/u/36473846?v=4?s=100" width="100px;" alt="Antonio Brugnolo"/><br /><sub><b>Antonio Brugnolo</b></sub></a><br /><a href="#translation-AntoSkate" title="Translation">🌍</a></td>
    </tr>
    <tr>
      <td align="center" valign="top" width="14.28%"><a href="https://ktos.info"><img src="https://avatars.githubusercontent.com/u/1633261?v=4?s=100" width="100px;" alt="Marcin Badurowicz"/><br /><sub><b>Marcin Badurowicz</b></sub></a><br /><a href="#translation-ktos" title="Translation">🌍</a> <a href="https://github.com/dan0v/AmplitudeSoundboard/commits?author=ktos" title="Code">💻</a></td>
      <td align="center" valign="top" width="14.28%"><a href="https://github.com/Swell61"><img src="https://avatars.githubusercontent.com/u/32226560?v=4?s=100" width="100px;" alt="Samuel"/><br /><sub><b>Samuel</b></sub></a><br /><a href="#userTesting-swell61" title="User Testing">📓</a></td>
      <td align="center" valign="top" width="14.28%"><a href="https://github.com/teacup775"><img src="https://avatars.githubusercontent.com/u/2474259?v=4?s=100" width="100px;" alt="teacup775"/><br /><sub><b>teacup775</b></sub></a><br /><a href="https://github.com/dan0v/AmplitudeSoundboard/issues?q=author%3Ateacup775" title="Bug reports">🐛</a></td>
      <td align="center" valign="top" width="14.28%"><a href="https://chapien.net/"><img src="https://avatars.githubusercontent.com/u/2068976?v=4?s=100" width="100px;" alt="Chapien"/><br /><sub><b>Chapien</b></sub></a><br /><a href="https://github.com/dan0v/AmplitudeSoundboard/issues?q=author%3AChapien" title="Bug reports">🐛</a></td>
      <td align="center" valign="top" width="14.28%"><a href="https://github.com/deadnamedimmer"><img src="https://avatars.githubusercontent.com/u/43499958?v=4?s=100" width="100px;" alt="Dimmer"/><br /><sub><b>Dimmer</b></sub></a><br /><a href="https://github.com/dan0v/AmplitudeSoundboard/commits?author=deadnamedimmer" title="Code">💻</a></td>
      <td align="center" valign="top" width="14.28%"><a href="https://jew.pizza/"><img src="https://avatars.githubusercontent.com/u/873944?v=4?s=100" width="100px;" alt="David Cooper"/><br /><sub><b>David Cooper</b></sub></a><br /><a href="#platform-dtcooper" title="Packaging/porting to new platform">📦</a></td>
      <td align="center" valign="top" width="14.28%"><a href="https://github.com/lucidboy1010"><img src="https://avatars.githubusercontent.com/u/98608811?v=4?s=100" width="100px;" alt="lucidboy1010"/><br /><sub><b>lucidboy1010</b></sub></a><br /><a href="https://github.com/dan0v/AmplitudeSoundboard/commits?author=lucidboy1010" title="Code">💻</a> <a href="#platform-lucidboy1010" title="Packaging/porting to new platform">📦</a></td>
    </tr>
    <tr>
      <td align="center" valign="top" width="14.28%"><a href="https://github.com/cD1rtX3"><img src="https://avatars.githubusercontent.com/u/113859223?v=4?s=100" width="100px;" alt="Coarse Rosinflower"/><br /><sub><b>Coarse Rosinflower</b></sub></a><br /><a href="https://github.com/dan0v/AmplitudeSoundboard/issues?q=author%3AcD1rtX3" title="Bug reports">🐛</a></td>
      <td align="center" valign="top" width="14.28%"><a href="https://github.com/Pocky-sketch"><img src="https://avatars.githubusercontent.com/u/292086838?v=4?s=100" width="100px;" alt="张嘉怡"/><br /><sub><b>张嘉怡</b></sub></a><br /><a href="#translation-Pocky-sketch" title="Translation">🌍</a></td>
    </tr>
  </tbody>
</table>
<!-- markdownlint-restore -->
<!-- prettier-ignore-end -->

<!-- ALL-CONTRIBUTORS-LIST:END -->

## License

Licensed under the GNU General Public License v3.0; see [LICENSE.txt](LICENSE.txt). This fork modifies the original work. The changes are listed above and in the git history, starting November 2026.

Third-party components are listed in [NOTICE.txt](NOTICE.txt). The bundled [BASS](https://www.un4seen.com/) audio libraries are free for non-commercial use only; commercial use needs a license from un4seen.
