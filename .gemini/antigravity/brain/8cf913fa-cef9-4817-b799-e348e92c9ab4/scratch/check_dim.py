import asyncio
import httpx

async def check_embedding_dim():
    url = "http://localhost:8002/v1/embeddings"
    payload = {
        "input": "Test sentence",
        "model": "BAAI/bge-large-en-v1.5"
    }
    async with httpx.AsyncClient() as client:
        try:
            resp = await client.post(url, json=payload)
            resp.raise_for_status()
            data = resp.json()
            embedding = data['data'][0]['embedding']
            print(f"Embedding dimension: {len(embedding)}")
        except Exception as e:
            print(f"Error: {e}")
            if hasattr(e, 'response'):
                print(f"Response: {e.response.text}")

if __name__ == "__main__":
    asyncio.run(check_embedding_dim())
