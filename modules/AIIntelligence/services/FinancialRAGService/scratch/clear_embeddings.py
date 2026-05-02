import sys
import os
from sqlalchemy import create_engine, text
from sqlalchemy.exc import OperationalError

# Add the current directory to sys.path to import app
sys.path.append(os.getcwd())

from app.core.config import settings

def clear_table():
    db_url = settings.DATABASE_URL
    if not db_url:
        print("❌ Error: DATABASE_URL not found in settings.")
        return

    # Normalize for sync connection
    sync_url = db_url.replace("postgresql+asyncpg://", "postgresql://")
    
    urls_to_try = [sync_url]
    if "localhost" in sync_url:
        urls_to_try.append(sync_url.replace("localhost", "127.0.0.1"))

    success = False
    for url in urls_to_try:
        try:
            display_url = url.split('@')[-1]
            print(f"Attempting to connect to {display_url}...")
            engine = create_engine(url, connect_args={'connect_timeout': 5})
            
            with engine.connect() as connection:
                print("Connected! Clearing rag.rag_chunks table...")
                connection.execute(text("TRUNCATE TABLE rag.rag_chunks CASCADE;"))
                connection.commit()
                print("✅ Table rag.rag_chunks cleared successfully.")
                success = True
                break
        except OperationalError as e:
            print(f"⚠️  Connection failed for {url.split('@')[-1]}: {str(e).splitlines()[0]}")
        except Exception as e:
            print(f"❌ Unexpected error: {e}")

    if not success:
        print("\nTroubleshooting Tips:")
        print("1. Ensure 'sfms-postgres' container is RUNNING (check modules/InvestorManagement/docker-compose.yml).")
        print("2. Verify 'sfms_rag' database exists inside the container.")
        print("3. If using Docker Desktop, try 127.0.0.1 instead of localhost in your .env.")

if __name__ == "__main__":
    clear_table()
