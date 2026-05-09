import asyncio
import logging
import webbrowser
from datetime import datetime
from typing import List, Optional

import flet as ft
from sqlalchemy import desc, select
from sqlalchemy.ext.asyncio import AsyncSession
from sqlalchemy.orm import load_only

from app.core.config import settings
from app.db.models import CrawlJob, CrawledArticle
from app.db.session import get_session_factory, reset_db_engine

# Configure logging
logging.basicConfig(level=logging.INFO)
logger = logging.getLogger(__name__)

class NewsCrawlerUI:
    def __init__(self, page: ft.Page):
        self.page = page
        self.page.title = "SmartFund | News Crawler Dashboard"
        self.page.theme_mode = ft.ThemeMode.DARK
        self.page.window_width = 1200
        self.page.window_height = 800
        self.page.padding = 0
        self.page.spacing = 0
        
        self.session_factory = get_session_factory()
        
        # State
        self.current_tab = "progress"
        self.selected_article: Optional[CrawledArticle] = None
        self.history_page = 1
        self.page_size = 20
        
        self.setup_ui()

    async def initialize(self):
        """Async initialization to load the first view."""
        self.content_area.content = await self.get_progress_view()
        await self.page.update_async()
        
    def setup_ui(self):
        # Sidebar
        self.sidebar = ft.NavigationRail(
            selected_index=0,
            label_type=ft.NavigationRailLabelType.ALL,
            min_width=100,
            min_extended_width=200,
            leading=ft.Container(
                content=ft.Icon(ft.icons.REPLY_ALL_ROUNDED, color=ft.colors.BLUE_ACCENT, size=40),
                padding=ft.padding.only(top=20, bottom=20)
            ),
            group_alignment=-0.9,
            destinations=[
                ft.NavigationRailDestination(
                    icon=ft.icons.MONITOR_HEART_OUTLINED,
                    selected_icon=ft.icons.MONITOR_HEART,
                    label="Progress",
                ),
                ft.NavigationRailDestination(
                    icon=ft.icons.HISTORY_OUTLINED,
                    selected_icon=ft.icons.HISTORY,
                    label="History",
                ),
                ft.NavigationRailDestination(
                    icon=ft.icons.SETTINGS_OUTLINED,
                    selected_icon=ft.icons.SETTINGS,
                    label="Settings",
                ),
            ],
            on_change=self.handle_nav_change,
        )

        # Main Content Area
        self.content_area = ft.Container(
            expand=True,
            padding=20,
            content=ft.Column([
                ft.ProgressBar(width=400, color=ft.colors.BLUE_ACCENT),
                ft.Text("Initializing dashboard...", size=16, weight=ft.FontWeight.W_500)
            ], alignment=ft.MainAxisAlignment.CENTER, horizontal_alignment=ft.CrossAxisAlignment.CENTER)
        )

        self.page.add(
            ft.Row(
                [
                    self.sidebar,
                    ft.VerticalDivider(width=1),
                    self.content_area,
                ],
                expand=True,
            )
        )

    async def handle_nav_change(self, e):
        idx = e.control.selected_index
        if idx == 0:
            self.content_area.content = await self.get_progress_view()
        elif idx == 1:
            self.content_area.content = await self.get_history_view()
        elif idx == 2:
            self.content_area.content = self.get_settings_view()
        await self.page.update_async()

    async def get_db_session(self) -> AsyncSession:
        return self.session_factory()

    async def get_progress_view(self):
        async with await self.get_db_session() as session:
            stmt = select(CrawlJob).options(
                load_only(
                    CrawlJob.id,
                    CrawlJob.started_at,
                    CrawlJob.status,
                    CrawlJob.pages_crawled,
                    CrawlJob.articles_found,
                    CrawlJob.articles_new,
                    CrawlJob.articles_failed,
                    CrawlJob.trigger
                )
            ).order_by(desc(CrawlJob.started_at)).limit(10)
            result = await session.execute(stmt)
            jobs: List[CrawlJob] = result.scalars().all()

        job_cards = []
        for job in jobs:
            status_color = ft.colors.GREEN_ACCENT if job.status == "completed" else ft.colors.ORANGE_ACCENT if job.status == "running" else ft.colors.RED_ACCENT
            status_icon = ft.icons.CHECK_CIRCLE if job.status == "completed" else ft.icons.SYNC if job.status == "running" else ft.icons.ERROR
            
            job_cards.append(
                ft.Container(
                    content=ft.Column([
                        ft.Row([
                            ft.Icon(status_icon, color=status_color),
                            ft.Text(f"Job ID: {str(job.id)[:8]}...", weight=ft.FontWeight.BOLD),
                            ft.Text(f"({job.status})", color=status_color, size=12),
                            ft.VerticalDivider(),
                            ft.Text(f"Started: {job.started_at.strftime('%Y-%m-%d %H:%M:%S')}", size=12),
                        ]),
                        ft.Row([
                            ft.Text(f"Pages: {job.pages_crawled}", size=13),
                            ft.Text(f"Found: {job.articles_found}", size=13),
                            ft.Text(f"New: {job.articles_new}", size=13, weight=ft.FontWeight.W_600, color=ft.colors.BLUE_200),
                            ft.Text(f"Failed: {job.articles_failed}", size=13, color=ft.colors.RED_300),
                        ], spacing=20),
                        ft.Text(f"Trigger: {job.trigger}", size=11, italic=True, opacity=0.7)
                    ]),
                    padding=15,
                    border=ft.border.all(1, ft.colors.OUTLINE_VARIANT),
                    border_radius=10,
                    bgcolor=ft.colors.SURFACE_VARIANT,
                )
            )

        return ft.Column([
            ft.Text("Crawl Progress Monitoring", size=30, weight=ft.FontWeight.BOLD),
            ft.Text("Showing last 10 crawl cycles", opacity=0.7),
            ft.Divider(height=20),
            ft.ListView(
                controls=job_cards,
                expand=True,
                spacing=10,
            )
        ], expand=True)

    async def get_history_view(self):
        offset = (self.history_page - 1) * self.page_size
        
        async with await self.get_db_session() as session:
            # Get total count for pagination info
            from sqlalchemy import func
            count_stmt = select(func.count()).select_from(CrawledArticle)
            total_count = (await session.execute(count_stmt)).scalar() or 0
            
            # Optimize: Only load columns needed for the list (exclude large content/metadata)
            stmt = select(CrawledArticle).options(
                load_only(
                    CrawledArticle.id, 
                    CrawledArticle.source, 
                    CrawledArticle.title, 
                    CrawledArticle.crawled_at, 
                    CrawledArticle.url,
                    CrawledArticle.published_at
                )
            ).order_by(desc(CrawledArticle.crawled_at)).offset(offset).limit(self.page_size)
            result = await session.execute(stmt)
            articles: List[CrawledArticle] = result.scalars().all()

        article_rows = []
        for art in articles:
            article_rows.append(
                ft.DataRow(
                    cells=[
                        ft.DataCell(ft.Text(art.source, size=12)),
                        ft.DataCell(ft.Container(
                            content=ft.Text(art.title, weight=ft.FontWeight.W_500, overflow=ft.TextOverflow.ELLIPSIS, max_lines=1),
                            width=500
                        )),
                        ft.DataCell(ft.Text(art.crawled_at.strftime("%Y-%m-%d %H:%M"))),
                        ft.DataCell(
                            ft.IconButton(
                                icon=ft.icons.VISIBILITY,
                                on_click=lambda e, a=art: self.page.run_task(self.show_article_detail, a)
                            )
                        ),
                    ]
                )
            )

        return ft.Column([
            ft.Text("News History", size=30, weight=ft.FontWeight.BOLD),
            ft.Row([
                ft.TextField(label="Search articles...", expand=True, prefix_icon=ft.icons.SEARCH),
                ft.ElevatedButton("Refresh", icon=ft.icons.REFRESH, on_click=self.refresh_history)
            ]),
            ft.Divider(height=20),
            ft.Container(
                content=ft.DataTable(
                    columns=[
                        ft.DataColumn(ft.Text("Source")),
                        ft.DataColumn(ft.Text("Title")),
                        ft.DataColumn(ft.Text("Crawled At")),
                        ft.DataColumn(ft.Text("Action")),
                    ],
                    rows=article_rows,
                ),
                expand=True,
            ),
            ft.Row([
                ft.Text(f"Total: {total_count} articles", size=12, opacity=0.6),
                ft.Row([
                    ft.IconButton(
                        icon=ft.icons.CHEVRON_LEFT,
                        disabled=self.history_page <= 1,
                        on_click=self.prev_page
                    ),
                    ft.Text(f"Page {self.history_page}", weight=ft.FontWeight.BOLD),
                    ft.IconButton(
                        icon=ft.icons.CHEVRON_RIGHT,
                        disabled=len(articles) < self.page_size,
                        on_click=self.next_page
                    ),
                ], spacing=10),
            ], alignment=ft.MainAxisAlignment.SPACE_BETWEEN)
        ], expand=True)

    async def prev_page(self, e):
        self.history_page -= 1
        self.content_area.content = await self.get_history_view()
        await self.page.update_async()

    async def next_page(self, e):
        self.history_page += 1
        self.content_area.content = await self.get_history_view()
        await self.page.update_async()

    def get_settings_view(self):
        self.db_url_field = ft.TextField(
            label="Database Connection String (PostgreSQL asyncpg)",
            value=settings.DATABASE_URL or "",
            password=True,
            can_reveal_password=True,
            expand=True,
        )

        return ft.Column([
            ft.Text("Settings", size=30, weight=ft.FontWeight.BOLD),
            ft.Divider(),
            ft.Card(
                content=ft.Container(
                    padding=20,
                    content=ft.Column([
                        ft.Text("Database Configuration", size=18, weight=ft.FontWeight.BOLD),
                        ft.Text("Update the connection string to point to your PostgreSQL instance. Changes will be saved to .env.", size=12, opacity=0.7),
                        ft.Row([
                            self.db_url_field,
                            ft.ElevatedButton("Save & Reconnect", icon=ft.icons.SAVE, on_click=self.save_database_settings),
                        ]),
                        ft.Divider(),
                        ft.Text("Service Info", size=18, weight=ft.FontWeight.BOLD),
                        ft.Text(f"App Name: {settings.APP_NAME}"),
                        ft.Text(f"Version: {settings.APP_VERSION}"),
                        ft.Text(f"Environment: {settings.ENVIRONMENT}"),
                        ft.Text(f"Crawl Interval: {settings.CRAWL_INTERVAL_SECONDS}s"),
                    ], spacing=15)
                )
            )
        ], expand=True)

    async def save_database_settings(self, e):
        new_url = self.db_url_field.value
        if not new_url:
            self.page.open(ft.SnackBar(content=ft.Text("Connection string cannot be empty!")))
            return

        try:
            # Update in-memory settings
            settings.DATABASE_URL = new_url
            
            # Reset DB engine
            reset_db_engine()
            
            # Persist to .env
            import os
            from dotenv import set_key
            env_file = ".env"
            if os.path.exists(env_file):
                set_key(env_file, "DATABASE_URL", new_url)
                logger.info(f"Saved new DATABASE_URL to {env_file}")
            
            # Test connection
            self.page.open(ft.SnackBar(content=ft.Text("Connecting to new database...")))
            async with await self.get_db_session() as session:
                from sqlalchemy import text
                await session.execute(text("SELECT 1"))
            
            self.page.open(ft.SnackBar(content=ft.Text("Successfully connected and saved settings!"), bgcolor=ft.colors.GREEN_800))
            
            # Refresh current view if it was showing data
            if self.current_tab == "progress":
                self.content_area.content = await self.get_progress_view()
            elif self.current_tab == "history":
                self.content_area.content = await self.get_history_view()
            
            await self.page.update_async()
            
        except Exception as ex:
            logger.error(f"Failed to connect to new database: {ex}")
            self.page.open(ft.SnackBar(content=ft.Text(f"Connection failed: {str(ex)}"), bgcolor=ft.colors.RED_800))
            await self.page.update_async()

    async def show_article_detail(self, article: CrawledArticle):
        # Fetch full article details (including content) when viewing detail
        async with await self.get_db_session() as session:
            full_article = await session.get(CrawledArticle, article.id)
            if not full_article:
                return
        
        self.selected_article = full_article
        
        async def close_dlg(e):
            dlg.open = False
            await self.page.update_async()

        def open_url(e):
            webbrowser.open(full_article.url)

        dlg = ft.AlertDialog(
            title=ft.Text(full_article.title),
            content=ft.Container(
                width=800,
                height=600,
                content=ft.Column([
                    ft.Row([
                        ft.Chip(label=ft.Text(full_article.source)),
                        ft.Text(f"Published: {full_article.published_at.strftime('%Y-%m-%d %H:%M') if full_article.published_at else 'N/A'}", size=12),
                    ]),
                    ft.Divider(),
                    ft.Text("Content Preview:", weight=ft.FontWeight.BOLD),
                    ft.Column([
                        ft.Text(full_article.content or "No content available.", selectable=True)
                    ], expand=True, scroll=ft.ScrollMode.ALWAYS),
                ], scroll=ft.ScrollMode.AUTO)
            ),
            actions=[
                ft.TextButton("View Source", icon=ft.icons.OPEN_IN_NEW, on_click=open_url),
                ft.TextButton("Close", on_click=close_dlg),
            ],
            actions_alignment=ft.MainAxisAlignment.END,
        )

        self.page.dialog = dlg
        dlg.open = True
        await self.page.update_async()

    async def refresh_history(self, e):
        self.history_page = 1
        self.content_area.content = await self.get_history_view()
        await self.page.update_async()

async def main(page: ft.Page):
    ui = NewsCrawlerUI(page)
    await ui.initialize()

if __name__ == "__main__":
    # Ensure tables are created (optional, usually service does this)
    # But for UI we just want to read.
    ft.app(target=main)
