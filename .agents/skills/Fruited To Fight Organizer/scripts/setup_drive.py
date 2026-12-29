import os
import json
from google.oauth2.credentials import Credentials
from googleapiclient.discovery import build

SCOPES = ["https://www.googleapis.com/auth/drive"]
TOKEN_PATH = r"C:\Users\MY PC\Gamessss\token.json"
CONFIG_PATH = os.path.join(os.path.dirname(__file__), "drive_config.json")

def get_or_create_folder(service, folder_name, parent_id=None):
    query = f"name='{folder_name}' and mimeType='application/vnd.google-apps.folder' and trashed=false"
    if parent_id:
        query += f" and '{parent_id}' in parents"
        
    results = service.files().list(q=query, spaces='drive', fields='files(id, name)').execute()
    items = results.get('files', [])
    
    if not items:
        print(f"Folder '{folder_name}' not found. Creating...")
        file_metadata = {
            'name': folder_name,
            'mimeType': 'application/vnd.google-apps.folder'
        }
        if parent_id:
            file_metadata['parents'] = [parent_id]
            
        folder = service.files().create(body=file_metadata, fields='id').execute()
        return folder.get('id')
    else:
        print(f"Found folder '{folder_name}'")
        return items[0]['id']

def main():
    if not os.path.exists(TOKEN_PATH):
        print(f"Error: Token not found at {TOKEN_PATH}")
        return

    creds = Credentials.from_authorized_user_file(TOKEN_PATH, SCOPES)
    service = build("drive", "v3", credentials=creds)

    print("Searching for 'Fruited To Fight' root folder...")
    root_id = get_or_create_folder(service, "Fruited To Fight")
    
    print("Ensuring subfolders exist...")
    assets_id = get_or_create_folder(service, "Assets", root_id)
    documents_id = get_or_create_folder(service, "Documents", root_id)
    
    config = {
        "root_id": root_id,
        "Assets": assets_id,
        "Documents": documents_id
    }
    
    with open(CONFIG_PATH, "w") as f:
        json.dump(config, f, indent=4)
        
    print(f"Configuration saved to {CONFIG_PATH}")
    print("Setup complete!")

if __name__ == "__main__":
    main()
