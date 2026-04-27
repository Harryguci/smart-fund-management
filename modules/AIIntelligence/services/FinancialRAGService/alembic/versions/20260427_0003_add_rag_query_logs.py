"""add rag query logs table

Revision ID: 20260427_0003
Revises: 20260427_0002
Create Date: 2026-04-27
"""

from alembic import op
import sqlalchemy as sa

revision = "20260427_0003"
down_revision = "20260427_0002"
branch_labels = None
depends_on = None


def upgrade() -> None:
    op.create_table(
        "rag_query_logs",
        sa.Column("id", sa.UUID(), nullable=False),
        sa.Column("fund_id", sa.String(length=64), nullable=False),
        sa.Column("tenant_id", sa.String(length=64), nullable=False),
        sa.Column("user_id", sa.String(length=128), nullable=True),
        sa.Column("conversation_id", sa.String(length=128), nullable=True),
        sa.Column("question", sa.Text(), nullable=False),
        sa.Column("answer", sa.Text(), nullable=False),
        sa.Column("confidence", sa.Float(), nullable=False, server_default="0"),
        sa.Column("latency_ms", sa.Float(), nullable=True),
        sa.Column("source_count", sa.Integer(), nullable=False, server_default="0"),
        sa.Column("sources", sa.JSON(), nullable=False),
        sa.Column("created_at", sa.DateTime(timezone=True), server_default=sa.func.now(), nullable=True),
        sa.PrimaryKeyConstraint("id", name="pk_rag_query_logs"),
        schema="rag",
    )
    op.create_index("ix_rag_query_logs_fund_id", "rag_query_logs", ["fund_id"], unique=False, schema="rag")
    op.create_index("ix_rag_query_logs_tenant_id", "rag_query_logs", ["tenant_id"], unique=False, schema="rag")


def downgrade() -> None:
    op.drop_index("ix_rag_query_logs_tenant_id", table_name="rag_query_logs", schema="rag")
    op.drop_index("ix_rag_query_logs_fund_id", table_name="rag_query_logs", schema="rag")
    op.drop_table("rag_query_logs", schema="rag")
