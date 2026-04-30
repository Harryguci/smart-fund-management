from fastapi import APIRouter, HTTPException
from pydantic import BaseModel
from app.services.embedding_service import embed_text, embed_texts

router = APIRouter()

class EmbeddingRequest(BaseModel):
    text: str

class BatchEmbeddingRequest(BaseModel):
    texts: list[str]

@router.post("/", summary="Generate embedding for a single text")
async def create_embedding(request: EmbeddingRequest):
    try:
        vector = await embed_text(request.text)
        return {"embedding": vector}
    except Exception as e:
        raise HTTPException(status_code=500, detail=str(e))

@router.post("/batch", summary="Generate embeddings for multiple texts")
async def create_batch_embeddings(request: BatchEmbeddingRequest):
    try:
        vectors = await embed_texts(request.texts)
        return {"embeddings": vectors}
    except Exception as e:
        raise HTTPException(status_code=500, detail=str(e))
