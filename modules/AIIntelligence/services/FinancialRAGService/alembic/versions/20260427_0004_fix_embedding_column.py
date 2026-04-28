"""Fix embedding column: drop old 1536-dim column, rename embedding_v2 to embedding

This migration resolves the dimension mismatch where:
- Initial schema created `embedding` as Vector(1536) for text-embedding-3-small
- Migration 0002 added `embedding_v2` as Vector(1024) for BAAI/bge-large-en-v1.5
- But the ORM model still references `embedding`, causing DataError on insert

Changes:
1. Drop old HNSW index on `embedding`
2. Drop old `embedding` column (1536 dim)
3. Drop `embedding_v2` index (will recreate on renamed column)
4. Rename `embedding_v2` → `embedding`
5. Create new HNSW index on `embedding` (1024 dim)

Revision ID: 20260427_0004
Revises: 20260427_0003
Create Date: 2026-04-27
"""

from alembic import op
import sqlalchemy as sa
from pgvector.sqlalchemy import Vector

revision = "20260427_0004"
down_revision = "20260427_0003"
branch_labels = None
depends_on = None

NEW_DIM = 1024


def upgrade() -> None:
    # 1. Drop old HNSW index on the original 1536-dim embedding column
    op.execute(
        "DROP INDEX IF EXISTS rag.ix_rag_chunks_embedding"
    )

    # 2. Drop the old 1536-dim embedding column
    op.drop_column("rag_chunks", "embedding", schema="rag")

    # 3. Drop the index on embedding_v2 (we'll recreate it on the renamed column)
    op.execute(
        "DROP INDEX IF EXISTS rag.ix_rag_chunks_embedding_v2"
    )

    # 4. Rename embedding_v2 → embedding
    op.alter_column(
        "rag_chunks",
        "embedding_v2",
        new_column_name="embedding",
        schema="rag",
    )

    # 5. Create new HNSW index on the renamed embedding column (1024 dim)
    op.execute(
        "CREATE INDEX IF NOT EXISTS ix_rag_chunks_embedding "
        "ON rag.rag_chunks USING hnsw (embedding vector_cosine_ops) "
        "WITH (m = 16, ef_construction = 64)"
    )


def downgrade() -> None:
    # Reverse: rename embedding → embedding_v2, restore old embedding column
    op.execute(
        "DROP INDEX IF EXISTS rag.ix_rag_chunks_embedding"
    )

    op.alter_column(
        "rag_chunks",
        "embedding",
        new_column_name="embedding_v2",
        schema="rag",
    )

    op.add_column(
        "rag_chunks",
        sa.Column("embedding", Vector(1536), nullable=True),
        schema="rag",
    )

    op.execute(
        "CREATE INDEX IF NOT EXISTS ix_rag_chunks_embedding "
        "ON rag.rag_chunks USING hnsw (embedding vector_cosine_ops) "
        "WITH (m = 16, ef_construction = 64)"
    )
