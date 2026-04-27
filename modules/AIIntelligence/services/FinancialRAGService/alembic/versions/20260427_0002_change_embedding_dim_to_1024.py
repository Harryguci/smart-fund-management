"""change embedding dimension from 1536 to 1024 for BGE model

Revision ID: 20260427_0002
Revises: 20260426_0001
Create Date: 2026-04-27

This migration changes the vector dimension from 1536 (text-embedding-3-small)
to 1024 (BAAI/bge-large-en-v1.5). Since the model changed, existing embeddings
are semantically incompatible. We add a new column and keep the old one for
rollback safety.

Strategy:
1. Add embedding_v2 column with 1024 dimensions
2. Existing data stays in the old column until re-ingested
3. After all documents are re-ingested, drop the old column
"""

from alembic import op
import sqlalchemy as sa
from pgvector.sqlalchemy import Vector

revision = "20260427_0002"
down_revision = "20260426_0001"
branch_labels = None
depends_on = None

NEW_DIM = 1024
OLD_DIM = 1536


def upgrade() -> None:
    # Add new 1024-dim column alongside the old one
    op.add_column(
        "rag_chunks",
        sa.Column("embedding_v2", Vector(NEW_DIM), nullable=True),
        schema="rag",
    )

    # Rebuild the HNSW index to include the new column
    # Note: We keep the old index on embedding for existing queries
    # New index on embedding_v2 will be used by LangChain PGVector
    op.execute(
        f"CREATE INDEX IF NOT EXISTS ix_rag_chunks_embedding_v2 "
        f"ON rag.rag_chunks USING hnsw (embedding_v2 vector_cosine_ops) "
        f"WITH (m = 16, ef_construction = 64)"
    )


def downgrade() -> None:
    op.drop_index("ix_rag_chunks_embedding_v2", table_name="rag_chunks", schema="rag")
    op.drop_column("rag_chunks", "embedding_v2", schema="rag")
