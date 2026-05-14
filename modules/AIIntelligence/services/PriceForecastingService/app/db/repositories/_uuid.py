from uuid import UUID

from app.core.config import settings


DEFAULT_TENANT_UUID = UUID(settings.DEFAULT_TENANT_ID)


def normalize_uuid(value, default: UUID = DEFAULT_TENANT_UUID) -> UUID:
    """Normalize string or UUID values into a UUID instance."""

    if value is None or value == "":
        return default
    if isinstance(value, UUID):
        return value
    return UUID(str(value))
