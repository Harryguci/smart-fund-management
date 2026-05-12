"""
Chart Generator for AI Analysis Reports.

Generates matplotlib charts for embedding in DOCX/PDF reports:
- Price forecast trajectory with confidence intervals
- Technical indicators (RSI, MACD)
- Model comparison chart (when multiple model predictions are available)
- Historical vs predicted price overlay
"""

import os
import logging
from datetime import datetime, timedelta
from typing import List, Dict, Optional, Any
import io

import numpy as np

logger = logging.getLogger(__name__)

# Set non-interactive backend early
import matplotlib
matplotlib.use('Agg')
import matplotlib.pyplot as plt
import matplotlib.dates as mdates
from matplotlib.ticker import FuncFormatter


class ChartGenerator:
    """
    Generates matplotlib charts for analysis reports.
    
    Charts are saved as PNG images for embedding in DOCX/PDF files.
    """

    def __init__(self, output_dir: str = "./reports"):
        self.output_dir = output_dir
        os.makedirs(output_dir, exist_ok=True)

        # Configure matplotlib for consistent styling
        plt.rcParams.update({
            'figure.dpi': 150,
            'savefig.dpi': 150,
            'figure.figsize': (10, 5),
            'font.family': 'sans-serif',
            'font.size': 10,
            'axes.titlesize': 12,
            'axes.labelsize': 10,
        })

    def generate_forecast_chart(
        self,
        symbol: str,
        forecast_points: List[Dict[str, Any]],
        current_price: float,
        historical_prices: Optional[List[float]] = None,
        output_filename: Optional[str] = None
    ) -> Optional[str]:
        """
        Generate a price forecast trajectory chart with confidence intervals.

        Args:
            symbol: Ticker symbol
            forecast_points: List of {'timestamp': str, 'predicted_price': float, ...} dicts
            current_price: Current market price
            historical_prices: Optional list of recent closing prices for context
            output_filename: Optional custom output filename

        Returns:
            Absolute path to the generated chart image, or None on failure
        """
        try:
            fig, ax = plt.subplots(figsize=(10, 5))

            # Parse forecast timelines
            forecast_dates = []
            forecast_prices = []
            forecast_lower = []
            forecast_upper = []

            base_date = datetime.now()

            for i, point in enumerate(forecast_points):
                if isinstance(point, dict):
                    # Try to parse date from timestamp
                    ts = point.get('timestamp', point.get('date', ''))
                    try:
                        if ts:
                            d = datetime.fromisoformat(ts.replace('Z', '+00:00').replace('T', ' ')[:19])
                            forecast_dates.append(d)
                        else:
                            forecast_dates.append(base_date + timedelta(days=i + 1))
                    except (ValueError, TypeError):
                        forecast_dates.append(base_date + timedelta(days=i + 1))

                    forecast_prices.append(point.get('predicted_price', 0))
                    forecast_lower.append(point.get('confidence_lower'))
                    forecast_upper.append(point.get('confidence_upper'))
                else:
                    forecast_dates.append(base_date + timedelta(days=i + 1))
                    forecast_prices.append(float(point))
                    forecast_lower.append(None)
                    forecast_upper.append(None)

            # Plot historical prices if available
            if historical_prices and len(historical_prices) > 0:
                hist_dates = [base_date - timedelta(days=len(historical_prices) - i) for i in range(len(historical_prices))]
                ax.plot(hist_dates, historical_prices, color='#1f77b4', linewidth=1.5, label='Historical', alpha=0.7)
                # Vertical line at forecast start
                ax.axvline(x=base_date, color='gray', linestyle='--', linewidth=0.8, alpha=0.5)

            # Plot forecast trajectory
            ax.plot(forecast_dates, forecast_prices, color='#ff7f0e', linewidth=2, marker='o', markersize=4, label='Forecast')

            # Confidence interval shading
            valid_lower = [l for l in forecast_lower if l is not None]
            valid_upper = [u for u in forecast_upper if u is not None]

            if len(valid_lower) == len(forecast_dates) and len(valid_upper) == len(forecast_dates):
                ax.fill_between(
                    forecast_dates,
                    forecast_lower,
                    forecast_upper,
                    alpha=0.2,
                    color='#ff7f0e',
                    label='95% Confidence Interval'
                )

            # Current price reference line
            if current_price > 0:
                ax.axhline(y=current_price, color='green', linestyle=':', linewidth=1, alpha=0.6, label=f'Current: {current_price:.2f}')

            # Formatting
            ax.set_title(f'{symbol} Price Forecast', fontweight='bold', pad=15)
            ax.set_xlabel('Date')
            ax.set_ylabel('Price')
            ax.legend(loc='best', fontsize=9)
            ax.grid(True, alpha=0.3)

            # Format x-axis dates
            ax.xaxis.set_major_formatter(mdates.DateFormatter('%b %d'))
            ax.xaxis.set_major_locator(mdates.AutoDateLocator())
            fig.autofmt_xdate(rotation=30, ha='right')

            # Format y-axis as currency
            ax.yaxis.set_major_formatter(FuncFormatter(lambda x, _: f'{x:,.0f}'))

            plt.tight_layout()

            # Save chart
            if not output_filename:
                timestamp = datetime.now().strftime('%Y%m%d_%H%M%S')
                output_filename = f"{symbol}_forecast_chart_{timestamp}.png"

            filepath = os.path.join(self.output_dir, symbol, output_filename)
            os.makedirs(os.path.dirname(filepath), exist_ok=True)
            fig.savefig(filepath, bbox_inches='tight', facecolor='white')
            plt.close(fig)

            logger.info("Forecast chart saved to %s", filepath)
            return filepath

        except Exception as e:
            logger.error("Failed to generate forecast chart for %s: %s", symbol, e, exc_info=True)
            if 'fig' in locals():
                plt.close(fig)
            return None

    def generate_model_comparison_chart(
        self,
        symbol: str,
        model_predictions: Dict[str, List[float]],
        current_price: float,
        horizon_days: int,
        output_filename: Optional[str] = None
    ) -> Optional[str]:
        """
        Generate a chart comparing predictions from different ML models.

        Args:
            symbol: Ticker symbol
            model_predictions: Dict mapping model_name -> list of predicted prices
            current_price: Current market price
            horizon_days: Forecast horizon in days
            output_filename: Optional custom output filename

        Returns:
            Absolute path to the generated chart image, or None on failure
        """
        try:
            fig, ax = plt.subplots(figsize=(10, 6))

            base_date = datetime.now()
            days = list(range(1, horizon_days + 1))
            dates = [base_date + timedelta(days=d) for d in days]

            colors = {
                'lstm': '#1f77b4',
                'transformer': '#ff7f0e',
                'vllm': '#2ca02c',
                'prophet': '#d62728',
                'ensemble': '#9467bd'
            }

            for model_name, predictions in model_predictions.items():
                if not predictions:
                    continue
                color = colors.get(model_name.lower(), '#7f7f7f')
                pred_aligned = predictions[:horizon_days]

                # Pad if shorter
                while len(pred_aligned) < horizon_days:
                    pred_aligned.append(pred_aligned[-1] if pred_aligned else current_price)

                ax.plot(dates, pred_aligned, marker='o', markersize=3, linewidth=1.5,
                       color=color, label=model_name.upper(), alpha=0.85)

            # Current price reference
            ax.axhline(y=current_price, color='black', linestyle='--', linewidth=1,
                      alpha=0.5, label=f'Current: {current_price:.2f}')

            ax.set_title(f'{symbol} — Model Comparison Forecast ({horizon_days} days)', fontweight='bold', pad=15)
            ax.set_xlabel('Date')
            ax.set_ylabel('Predicted Price')
            ax.legend(loc='best', fontsize=8)
            ax.grid(True, alpha=0.3)

            ax.xaxis.set_major_formatter(mdates.DateFormatter('%b %d'))
            fig.autofmt_xdate(rotation=30)
            ax.yaxis.set_major_formatter(FuncFormatter(lambda x, _: f'{x:,.0f}'))

            plt.tight_layout()

            if not output_filename:
                timestamp = datetime.now().strftime('%Y%m%d_%H%M%S')
                output_filename = f"{symbol}_model_comparison_{timestamp}.png"

            filepath = os.path.join(self.output_dir, symbol, output_filename)
            os.makedirs(os.path.dirname(filepath), exist_ok=True)
            fig.savefig(filepath, bbox_inches='tight', facecolor='white')
            plt.close(fig)

            logger.info("Model comparison chart saved to %s", filepath)
            return filepath

        except Exception as e:
            logger.error("Failed to generate model comparison chart: %s", e, exc_info=True)
            if 'fig' in locals():
                plt.close(fig)
            return None

    def generate_technical_indicators_chart(
        self,
        symbol: str,
        historical_prices: List[float],
        rsi_values: Optional[List[float]] = None,
        macd_values: Optional[List[float]] = None,
        output_filename: Optional[str] = None
    ) -> Optional[str]:
        """
        Generate a technical indicators panel (price + RSI + MACD subplots).

        Args:
            symbol: Ticker symbol
            historical_prices: Historical closing prices
            rsi_values: Optional RSI time series
            macd_values: Optional MACD time series
            output_filename: Optional custom output filename

        Returns:
            Absolute path to the generated chart image, or None on failure
        """
        try:
            has_rsi = rsi_values is not None and len(rsi_values) > 0
            has_macd = macd_values is not None and len(macd_values) > 0

            n_plots = 1 + (1 if has_rsi else 0) + (1 if has_macd else 0)
            fig, axes = plt.subplots(n_plots, 1, figsize=(10, 3 * n_plots), sharex=True)
            
            if n_plots == 1:
                axes = [axes]

            base_date = datetime.now()
            dates = [base_date - timedelta(days=len(historical_prices) - i) for i in range(len(historical_prices))]

            # Price subplot
            ax_price = axes[0]
            ax_price.plot(dates, historical_prices, color='#1f77b4', linewidth=1.2)
            ax_price.set_title(f'{symbol} — Technical Indicators', fontweight='bold')
            ax_price.set_ylabel('Price')
            ax_price.grid(True, alpha=0.3)
            ax_price.yaxis.set_major_formatter(FuncFormatter(lambda x, _: f'{x:,.0f}'))

            current_ax_idx = 1

            # RSI subplot
            if has_rsi:
                ax_rsi = axes[current_ax_idx]
                rsi_dates = dates[-len(rsi_values):]
                rsi_vals = rsi_values[-len(rsi_dates):]
                ax_rsi.plot(rsi_dates, rsi_vals, color='#9467bd', linewidth=1)
                ax_rsi.axhline(y=70, color='red', linestyle='--', linewidth=0.8, alpha=0.5)
                ax_rsi.axhline(y=30, color='green', linestyle='--', linewidth=0.8, alpha=0.5)
                ax_rsi.fill_between(rsi_dates, 70, rsi_vals, where=[v > 70 for v in rsi_vals],
                                   color='red', alpha=0.1)
                ax_rsi.fill_between(rsi_dates, rsi_vals, 30, where=[v < 30 for v in rsi_vals],
                                   color='green', alpha=0.1)
                ax_rsi.set_ylabel('RSI (14)')
                ax_rsi.set_ylim(0, 100)
                ax_rsi.grid(True, alpha=0.3)
                current_ax_idx += 1

            # MACD subplot
            if has_macd:
                ax_macd = axes[current_ax_idx]
                macd_dates = dates[-len(macd_values):]
                macd_vals = macd_values[-len(macd_dates):]
                ax_macd.plot(macd_dates, macd_vals, color='#ff7f0e', linewidth=1)
                ax_macd.axhline(y=0, color='gray', linestyle='-', linewidth=0.5)
                ax_macd.set_ylabel('MACD')
                ax_macd.grid(True, alpha=0.3)

            # Format x-axis
            axes[-1].set_xlabel('Date')
            for ax in axes:
                ax.xaxis.set_major_formatter(mdates.DateFormatter('%b %d'))
            fig.autofmt_xdate(rotation=30)

            plt.tight_layout()

            if not output_filename:
                timestamp = datetime.now().strftime('%Y%m%d_%H%M%S')
                output_filename = f"{symbol}_technical_{timestamp}.png"

            filepath = os.path.join(self.output_dir, symbol, output_filename)
            os.makedirs(os.path.dirname(filepath), exist_ok=True)
            fig.savefig(filepath, bbox_inches='tight', facecolor='white')
            plt.close(fig)

            logger.info("Technical indicators chart saved to %s", filepath)
            return filepath

        except Exception as e:
            logger.error("Failed to generate technical chart for %s: %s", symbol, e, exc_info=True)
            if 'fig' in locals():
                plt.close(fig)
            return None

    def generate_histogram_returns(
        self,
        symbol: str,
        daily_returns: List[float],
        output_filename: Optional[str] = None
    ) -> Optional[str]:
        """
        Generate a histogram of daily returns for risk visualization.

        Args:
            symbol: Ticker symbol
            daily_returns: List of daily return values
            output_filename: Optional custom output filename

        Returns:
            Absolute path to the generated chart image, or None on failure
        """
        try:
            fig, ax = plt.subplots(figsize=(8, 4))

            returns = np.array(daily_returns) * 100  # Convert to percentage
            ax.hist(returns, bins=40, color='#1f77b4', alpha=0.7, edgecolor='white', density=True)

            # Overlay normal distribution
            if len(returns) > 1:
                mu, std = np.mean(returns), np.std(returns, ddof=1)
                x = np.linspace(mu - 4 * std, mu + 4 * std, 100)
                pdf = (1 / (std * np.sqrt(2 * np.pi))) * np.exp(-0.5 * ((x - mu) / std) ** 2)
                ax.plot(x, pdf, 'r-', linewidth=2, label=f'Normal(μ={mu:.2f}%, σ={std:.2f}%)')
                ax.legend(fontsize=9)

            ax.set_title(f'{symbol} — Distribution of Daily Returns', fontweight='bold')
            ax.set_xlabel('Daily Return (%)')
            ax.set_ylabel('Density')
            ax.grid(True, alpha=0.3)

            plt.tight_layout()

            if not output_filename:
                timestamp = datetime.now().strftime('%Y%m%d_%H%M%S')
                output_filename = f"{symbol}_returns_hist_{timestamp}.png"

            filepath = os.path.join(self.output_dir, symbol, output_filename)
            os.makedirs(os.path.dirname(filepath), exist_ok=True)
            fig.savefig(filepath, bbox_inches='tight', facecolor='white')
            plt.close(fig)

            return filepath

        except Exception as e:
            logger.error("Failed to generate returns histogram: %s", e, exc_info=True)
            if 'fig' in locals():
                plt.close(fig)
            return None