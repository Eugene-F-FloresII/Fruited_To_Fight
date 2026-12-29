import os
import sys
import json
import argparse
from google.oauth2.credentials import Credentials
from googleapiclient.discovery import build
from googleapiclient.http import MediaFileUpload

SCOPES = ["https://www.googleapis.com/auth/drive"]
TOKEN_PATH = r"C:\Users\MY PC\Gamessss\token.json"
CONFIG_PATH = os.path.join(os.path.dirname(__file__), "drive_config.json")

def upload_file(file_path, category):
    if not os.path.exists(TOKEN_PATH):
        print(f"Error: Token not found at {TOKEN_PATH}")
        return
        
    if not os.path.exists(CONFIG_PATH):
        print(f"Error: Run setup_drive.py first. {CONFIG_PATH} missing.")
        return

    with open(CONFIG_PATH, "r") as f:
        config = json.load(f)

    if category not in config:
        print(f"Error: Category '{category}' not found in config. Allowed: Assets, Documents")
        return
        
    folder_id = config[category]
    
    creds = Credentials.from_authorized_user_file(TOKEN_PATH, SCOPES)
    service = build("drive", "v3", credentials=creds)

    file_name = os.path.basename(file_path)
    file_metadata = {
        'name': file_name,
        'parents': [folder_id]
    }
    
    if args.convert:
        file_metadata['mimeType'] = 'application/vnd.google-apps.document'
    
    print(f"Uploading {file_name} to {category}...")
    # Basic mime type guessing
    mime_type = 'application/octet-stream'
    if file_name.endswith('.md'): mime_type = 'text/markdown'
    elif file_name.endswith('.png'): mime_type = 'image/png'
    elif file_name.endswith('.txt'): mime_type = 'text/plain'
    
    media = MediaFileUpload(file_path, mimetype=mime_type, resumable=True)
    
    file = service.files().create(body=file_metadata, media_body=media, fields='id, webViewLink').execute()
    print(f"Success! File ID: {file.get('id')}")
    print(f"Link: {file.get('webViewLink')}")

def update_file(file_path, file_id):
    if not os.path.exists(TOKEN_PATH):
        print(f"Error: Token not found at {TOKEN_PATH}")
        return
        
    creds = Credentials.from_authorized_user_file(TOKEN_PATH, SCOPES)
    service = build("drive", "v3", credentials=creds)

    file_name = os.path.basename(file_path)
    
    # Basic mime type guessing
    mime_type = 'application/octet-stream'
    if file_name.endswith('.md'): mime_type = 'text/markdown'
    elif file_name.endswith('.png'): mime_type = 'image/png'
    elif file_name.endswith('.txt'): mime_type = 'text/plain'
    elif file_name.endswith('.csv'): mime_type = 'text/csv'
    elif file_name.endswith('.html'): mime_type = 'text/html'
    
    media = MediaFileUpload(file_path, mimetype=mime_type, resumable=True)
    
    print(f"Updating file {file_id}...")
    print(f"Updating file {file_id}...")
    file = service.files().update(fileId=file_id, media_body=media, fields='id, webViewLink').execute()
    print(f"Success! File ID: {file.get('id')}")
    print(f"Link: {file.get('webViewLink')}")

def delete_file(file_id):
    if not os.path.exists(TOKEN_PATH):
        print(f"Error: Token not found at {TOKEN_PATH}")
        return
        
    creds = Credentials.from_authorized_user_file(TOKEN_PATH, SCOPES)
    service = build("drive", "v3", credentials=creds)

    print(f"Deleting file {file_id}...")
    try:
        service.files().delete(fileId=file_id).execute()
        print("Success! File deleted.")
    except Exception as e:
        print(f"Error deleting file: {e}")

if __name__ == "__main__":
    parser = argparse.ArgumentParser(description="Manage Google Drive files for Fruited To Fight")
    parser.add_argument("action", choices=["upload", "update", "delete"], help="Action to perform")
    parser.add_argument("--file", help="Absolute path to the file (required for upload/update)")
    parser.add_argument("--category", choices=["Assets", "Documents"], help="Target folder category (required for upload)")
    parser.add_argument("--file_id", help="Google Drive file ID (required for update/delete)")
    parser.add_argument("--convert", action="store_true", help="Convert uploaded file to Google Docs format")
    
    args = parser.parse_args()
    
    if args.action == "upload":
        if not args.file or not args.category:
            print("Error: --file and --category are required for upload")
            sys.exit(1)
        upload_file(args.file, args.category)
    elif args.action == "update":
        if not args.file or not args.file_id:
            print("Error: --file and --file_id are required for update")
            sys.exit(1)
        update_file(args.file, args.file_id)
    elif args.action == "delete":
        if not args.file_id:
            print("Error: --file_id is required for delete")
            sys.exit(1)
        delete_file(args.file_id)
