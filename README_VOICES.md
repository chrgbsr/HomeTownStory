# Adding Real Human Hindi Voices to HomeTown Story

`HindiVoiceManager` (`Assets/Scripts/Core/HindiVoiceManager.cs`) automatically loads real recorded or AI-generated human Hindi audio clips **before** falling back to Android's native `hi-IN` voice.

## Folders (create under `Assets/Resources/`)
- `Assets/Resources/Voices/Male/` — civilian male Hindi greetings & reactions
- `Assets/Resources/Voices/Female/` — civilian female Hindi greetings & reactions
- `Assets/Resources/Voices/Police/` — police officer Hindi commands
- `Assets/Resources/Voices/Boss/` — boss villain Hindi lines
- `Assets/Resources/Voices/Zombie/` — zombie night voice effects

## Supported Formats
- `.mp3`, `.wav`, or `.ogg` (mono, 22–44.1 kHz recommended for small APK size)
- No code changes needed: drop your files into the matching folder, push to GitHub, and trigger a new Unity Cloud Build.

Until audio clips are added to those folders, the game uses Android's built-in `hi-IN` voice tuned separately by gender and role.
