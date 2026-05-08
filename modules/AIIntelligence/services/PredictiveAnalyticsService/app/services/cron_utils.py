"""
Cron expression matching utilities.

Provides functions to check if the current time matches a cron expression.
Supports standard 5-field cron expressions (minute hour day-of-month month day-of-week).
"""

import logging
from datetime import datetime
from typing import Optional

logger = logging.getLogger(__name__)


def is_cron_match(cron_expression: str, now: Optional[datetime] = None) -> bool:
    """
    Check if the current datetime matches the given cron expression.
    
    Supports standard 5-field cron: minute hour day-of-month month day-of-week
    Special characters: * (any), , (list), - (range), / (step)
    
    Args:
        cron_expression: Standard 5-field cron expression (e.g. "0 6 * * 1-5")
        now: Datetime to check against (defaults to utcnow)
        
    Returns:
        True if the current time matches the cron expression
    """
    if now is None:
        now = datetime.utcnow()
    
    fields = cron_expression.strip().split()
    if len(fields) != 5:
        logger.warning(f"Invalid cron expression: {cron_expression}")
        return False
    
    minute_expr, hour_expr, day_expr, month_expr, dow_expr = fields
    
    return (
        _field_matches(minute_expr, now.minute, 0, 59) and
        _field_matches(hour_expr, now.hour, 0, 23) and
        _field_matches(day_expr, now.day, 1, 31) and
        _field_matches(month_expr, now.month, 1, 12) and
        _field_matches(dow_expr, now.weekday(), 0, 6)
    )


def _field_matches(expression: str, value: int, min_val: int, max_val: int) -> bool:
    """
    Check if a value matches a single cron field expression.
    
    Supports *, comma-separated lists, ranges, and step values.
    """
    # Handle step values (e.g. */15, 1-10/2)
    if "/" in expression:
        base, step = expression.split("/", 1)
        step_val = int(step)
        
        if base == "*":
            return value % step_val == 0
        elif "-" in base:
            start, end = base.split("-", 1)
            start_val, end_val = int(start), int(end)
            return start_val <= value <= end_val and (value - start_val) % step_val == 0
        else:
            base_val = int(base)
            return (value - base_val) >= 0 and (value - base_val) % step_val == 0
    
    # Handle "*" (any value)
    if expression == "*":
        return True
    
    # Handle comma-separated list (e.g. "1,3,5")
    if "," in expression:
        parts = [p.strip() for p in expression.split(",")]
        return any(_field_matches(p, value, min_val, max_val) for p in parts)
    
    # Handle range (e.g. "1-5")
    if "-" in expression:
        start, end = expression.split("-", 1)
        return int(start) <= value <= int(end)
    
    # Plain number
    return int(expression) == value