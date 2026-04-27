"""initial rag schema with tenant and status

Revision ID: 20260426_0001
Revises:
Create Date: 2026-04-26
"""

from alembic import op
import sqlalchemy as sa
from pgvector.sqlalchemy import Vector


revision = "20260426_0001"
down_revision = None
branch_labels = None
depends_on = None


def upgrade() -> None:
    op.execute("CREATE SCHEMA IF NOT EXISTS rag")
    op.execute("CREATE EXTENSION IF NOT EXISTS vector")

    op.create_table(
        "rag_documents",
        sa.Column("id", sa.UUID(), nullable=False),
        sa.Column("fund_id", sa.String(length=64), nullable=False),
        sa.Column("tenant_id", sa.String(length=64), nullable=False),
        sa.Column("title", sa.String(length=512), nullable=False),
        sa.Column("storage_path", sa.String(length=1024), nullable=False),
        sa.Column("doc_type", sa.String(length=64), nullable=False, server_default="pdf"),
        sa.Column("uploaded_at", sa.DateTime(timezone=True), server_default=sa.func.now(), nullable=True),
        sa.Column("status", sa.String(length=32), nullable=False, server_default="processing"),
        sa.Column("processed_at", sa.DateTime(timezone=True), nullable=True),
        sa.Column("error_message", sa.Text(), nullable=True),
        sa.Column("uploaded_by", sa.String(length=128), nullable=True),
        sa.PrimaryKeyConstraint("id", name="pk_rag_documents"),
        schema="rag",
    )
    op.create_index("ix_rag_documents_fund_id", "rag_documents", ["fund_id"], unique=False, schema="rag")
    op.create_index("ix_rag_documents_tenant_id", "rag_documents", ["tenant_id"], unique=False, schema="rag")

    op.create_table(
        "rag_chunks",
        sa.Column("id", sa.UUID(), nullable=False),
        sa.Column("document_id", sa.UUID(), nullable=False),
        sa.Column("content", sa.Text(), nullable=False),
        sa.Column("page", sa.Integer(), nullable=False, server_default="1"),
        sa.Column("chunk_index", sa.Integer(), nullable=False, server_default="0"),
        sa.Column("embedding", Vector(1536), nullable=True),
        sa.ForeignKeyConstraint(
            ["document_id"],
            ["rag.rag_documents.id"],
            name="fk_rag_chunks_document_id_rag_documents",
            ondelete="CASCADE",
        ),
        sa.PrimaryKeyConstraint("id", name="pk_rag_chunks"),
        schema="rag",
    )
    op.execute(
        "CREATE INDEX IF NOT EXISTS ix_rag_chunks_embedding "
        "ON rag.rag_chunks USING hnsw (embedding vector_cosine_ops) "
        "WITH (m = 16, ef_construction = 64)"
    )


def downgrade() -> None:
    op.drop_table("rag_chunks", schema="rag")
    op.drop_index("ix_rag_documents_tenant_id", table_name="rag_documents", schema="rag")
    op.drop_index("ix_rag_documents_fund_id", table_name="rag_documents", schema="rag")
    op.drop_table("rag_documents", schema="rag")
