---
name: Fruited To Fight Organizer
description: Guidelines and scripts for automatically organizing assets and documents for the Unity project "Fruited To Fight" into Google Drive.
---

# Fruited To Fight Organizer

When the USER asks to save, track, organize, or upload documents or assets related to the game "Fruited To Fight", follow these strict guidelines.

## 1. Google Drive Structure
All important game data must be backed up to the Google Drive folder "Fruited To Fight".
- **Assets**: Images, audio, generated concept art, or configuration data.
- **Documents**: Game Design Documents (GDD), lore, scripts, or task trackers.

## 2. Using the Scripts
This skill includes helper Python scripts located in the `scripts/` directory next to this SKILL.md file. 
These scripts use the OAuth credentials stored in `C:\Users\MY PC\Gamessss\token.json`.

Whenever you generate a new file (e.g., an image using your `generate_image` tool, or a Markdown artifact), you must upload it to Google Drive using the `drive_manager.py` script.

### `drive_manager.py` Usage:
To upload a new file, run the script from the `scripts` directory via the terminal:
```pwsh
python drive_manager.py upload --file "C:\path\to\your\file.md" --category "Documents"
```

To update an existing file (preventing duplicates), use the `update` action and provide the `file_id`:
```pwsh
python drive_manager.py update --file "C:\path\to\your\file.md" --file_id "YOUR_FILE_ID_HERE"
```

To delete a file, use the `delete` action and provide the `file_id`:
```pwsh
python drive_manager.py delete --file_id "YOUR_FILE_ID_HERE"
```

Categories:
- `Assets`
- `Documents`

## 3. General Rules
- Do not let the user lose data. Always push finalized plans and lore to the Drive.
- Do not store `token.json` or `GoogleDocs.json` inside the Unity project's `Assets` folder to prevent security risks. Keep them in `C:\Users\MY PC\Gamessss\`.
- Every file name must start with "FTF" and end with a build version (e.g., "-v0.1").
- The font on Google Docs must be Lexend medium, and headers will always be Bold.
