"""
Trình tạo biểu đồ cho báo cáo phân tích AI.

Tạo biểu đồ matplotlib để nhúng vào báo cáo DOCX/PDF:
- Quỹ đạo dự báo giá với khoảng tin cậy
- Chỉ báo kỹ thuật (RSI, MACD)
- Biểu đồ so sánh mô hình khi có nhiều dự báo
- Lớp phủ giá lịch sử so với giá dự báo
"""

import os
import logging
from datetime import datetime, timedelta
from typing import List, Dict, Optional, Any
import io

import numpy as np

logger = logging.getLogger(__name__)

# Đặt backend không tương tác sớm
import matplotlib
matplotlib.use('Agg')
import matplotlib.pyplot as plt
import matplotlib.dates as mdates
from matplotlib.ticker import FuncFormatter


class ChartGenerator:
    """
    Tạo biểu đồ matplotlib cho báo cáo phân tích.
    
    Biểu đồ được lưu dưới dạng PNG để nhúng vào file DOCX/PDF.
    """

    def __init__(self, output_dir: str = "./reports"):
        self.output_dir = output_dir
        os.makedirs(output_dir, exist_ok=True)

        # Cấu hình matplotlib để có kiểu hiển thị nhất quán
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
            Tạo biểu đồ quỹ đạo dự báo giá với khoảng tin cậy.

        Args:
            symbol: Mã chứng khoán
            forecast_points: Danh sách dict {'timestamp': str, 'predicted_price': float, ...}
            current_price: Giá thị trường hiện tại
            historical_prices: Danh sách giá đóng cửa gần đây tùy chọn để tham chiếu
            output_filename: Tên file đầu ra tùy chọn

        Returns:
            Đường dẫn tuyệt đối tới ảnh biểu đồ đã tạo, hoặc None nếu thất bại
        """
        try:
            fig, ax = plt.subplots(figsize=(10, 5))

            # Phân tích mốc thời gian dự báo
            forecast_dates = []
            forecast_prices = []
            forecast_lower = []
            forecast_upper = []

            base_date = datetime.now()

            for i, point in enumerate(forecast_points):
                if isinstance(point, dict):
                    # Cố gắng phân tích ngày từ timestamp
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

            # Vẽ giá lịch sử nếu có
            if historical_prices and len(historical_prices) > 0:
                hist_dates = [base_date - timedelta(days=len(historical_prices) - i) for i in range(len(historical_prices))]
                ax.plot(hist_dates, historical_prices, color='#1f77b4', linewidth=1.5, label='Lịch sử', alpha=0.7)
                # Đường dọc đánh dấu thời điểm bắt đầu dự báo
                ax.axvline(x=base_date, color='gray', linestyle='--', linewidth=0.8, alpha=0.5)

            # Vẽ quỹ đạo dự báo
            ax.plot(forecast_dates, forecast_prices, color='#ff7f0e', linewidth=2, marker='o', markersize=4, label='Dự báo')

            # Tô vùng khoảng tin cậy
            valid_lower = [l for l in forecast_lower if l is not None]
            valid_upper = [u for u in forecast_upper if u is not None]

            if len(valid_lower) == len(forecast_dates) and len(valid_upper) == len(forecast_dates):
                ax.fill_between(
                    forecast_dates,
                    forecast_lower,
                    forecast_upper,
                    alpha=0.2,
                    color='#ff7f0e',
                    label='Khoảng tin cậy 95%'
                )

            # Đường tham chiếu giá hiện tại
            if current_price > 0:
                ax.axhline(y=current_price, color='green', linestyle=':', linewidth=1, alpha=0.6, label=f'Hiện tại: {current_price:.2f}')

            # Định dạng
            ax.set_title(f'{symbol} - Dự báo giá', fontweight='bold', pad=15)
            ax.set_xlabel('Ngày')
            ax.set_ylabel('Giá')
            ax.legend(loc='best', fontsize=9)
            ax.grid(True, alpha=0.3)

            # Định dạng ngày trên trục X
            ax.xaxis.set_major_formatter(mdates.DateFormatter('%b %d'))
            ax.xaxis.set_major_locator(mdates.AutoDateLocator())
            fig.autofmt_xdate(rotation=30, ha='right')

            # Định dạng trục Y theo tiền tệ
            ax.yaxis.set_major_formatter(FuncFormatter(lambda x, _: f'{x:,.0f}'))

            plt.tight_layout()

            # Lưu biểu đồ
            if not output_filename:
                timestamp = datetime.now().strftime('%Y%m%d_%H%M%S')
                output_filename = f"{symbol}_forecast_chart_{timestamp}.png"

            filepath = os.path.join(self.output_dir, symbol, output_filename)
            os.makedirs(os.path.dirname(filepath), exist_ok=True)
            fig.savefig(filepath, bbox_inches='tight', facecolor='white')
            plt.close(fig)

            logger.info("Đã lưu biểu đồ dự báo vào %s", filepath)
            return filepath

        except Exception as e:
            logger.error("Không thể tạo biểu đồ dự báo cho %s: %s", symbol, e, exc_info=True)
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
        Tạo biểu đồ so sánh dự báo từ các mô hình ML khác nhau.

        Args:
            symbol: Mã chứng khoán
            model_predictions: Dict ánh xạ model_name -> danh sách giá dự báo
            current_price: Giá thị trường hiện tại
            horizon_days: Số ngày dự báo
            output_filename: Tên file đầu ra tùy chọn

        Returns:
            Đường dẫn tuyệt đối tới ảnh biểu đồ đã tạo, hoặc None nếu thất bại
        """
        try:
            fig, ax = plt.subplots(figsize=(10, 6))

            base_date = datetime.now()
            days = list(range(1, horizon_days + 1))
            dates = [base_date + timedelta(days=d) for d in days]

            colors = {
                'lstm': '#1f77b4',
                'transformer': '#ff7f0e',
                'deepseek': '#2ca02c',
                'prophet': '#d62728',
                'ensemble': '#9467bd'
            }

            for model_name, predictions in model_predictions.items():
                if not predictions:
                    continue
                color = colors.get(model_name.lower(), '#7f7f7f')
                pred_aligned = predictions[:horizon_days]

                # Bổ sung nếu danh sách ngắn hơn
                while len(pred_aligned) < horizon_days:
                    pred_aligned.append(pred_aligned[-1] if pred_aligned else current_price)

                ax.plot(dates, pred_aligned, marker='o', markersize=3, linewidth=1.5,
                       color=color, label=model_name.upper(), alpha=0.85)

            # Đường tham chiếu giá hiện tại
            ax.axhline(y=current_price, color='black', linestyle='--', linewidth=1,
                      alpha=0.5, label=f'Hiện tại: {current_price:.2f}')

            ax.set_title(f'{symbol} - So sánh mô hình dự báo ({horizon_days} ngày)', fontweight='bold', pad=15)
            ax.set_xlabel('Ngày')
            ax.set_ylabel('Giá dự báo')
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

            logger.info("Đã lưu biểu đồ so sánh mô hình vào %s", filepath)
            return filepath

        except Exception as e:
            logger.error("Không thể tạo biểu đồ so sánh mô hình: %s", e, exc_info=True)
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
        Tạo bảng chỉ báo kỹ thuật (các biểu đồ con giá + RSI + MACD).

        Args:
            symbol: Mã chứng khoán
            historical_prices: Giá đóng cửa lịch sử
            rsi_values: Chuỗi RSI tùy chọn
            macd_values: Chuỗi MACD tùy chọn
            output_filename: Tên file đầu ra tùy chọn

        Returns:
            Đường dẫn tuyệt đối tới ảnh biểu đồ đã tạo, hoặc None nếu thất bại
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

            # Biểu đồ con giá
            ax_price = axes[0]
            ax_price.plot(dates, historical_prices, color='#1f77b4', linewidth=1.2)
            ax_price.set_title(f'{symbol} - Chỉ báo kỹ thuật', fontweight='bold')
            ax_price.set_ylabel('Giá')
            ax_price.grid(True, alpha=0.3)
            ax_price.yaxis.set_major_formatter(FuncFormatter(lambda x, _: f'{x:,.0f}'))

            current_ax_idx = 1

            # Biểu đồ con RSI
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

            # Biểu đồ con MACD
            if has_macd:
                ax_macd = axes[current_ax_idx]
                macd_dates = dates[-len(macd_values):]
                macd_vals = macd_values[-len(macd_dates):]
                ax_macd.plot(macd_dates, macd_vals, color='#ff7f0e', linewidth=1)
                ax_macd.axhline(y=0, color='gray', linestyle='-', linewidth=0.5)
                ax_macd.set_ylabel('MACD')
                ax_macd.grid(True, alpha=0.3)

            # Định dạng trục X
            axes[-1].set_xlabel('Ngày')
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

            logger.info("Đã lưu biểu đồ chỉ báo kỹ thuật vào %s", filepath)
            return filepath

        except Exception as e:
            logger.error("Không thể tạo biểu đồ kỹ thuật cho %s: %s", symbol, e, exc_info=True)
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
        Tạo biểu đồ histogram của lợi nhuận hằng ngày để trực quan hóa rủi ro.

        Args:
            symbol: Mã chứng khoán
            daily_returns: Danh sách giá trị lợi nhuận hằng ngày
            output_filename: Tên file đầu ra tùy chọn

        Returns:
            Đường dẫn tuyệt đối tới ảnh biểu đồ đã tạo, hoặc None nếu thất bại
        """
        try:
            fig, ax = plt.subplots(figsize=(8, 4))

            returns = np.array(daily_returns) * 100  # Chuyển sang phần trăm
            ax.hist(returns, bins=40, color='#1f77b4', alpha=0.7, edgecolor='white', density=True)

            # Chồng phân phối chuẩn
            if len(returns) > 1:
                mu, std = np.mean(returns), np.std(returns, ddof=1)
                x = np.linspace(mu - 4 * std, mu + 4 * std, 100)
                pdf = (1 / (std * np.sqrt(2 * np.pi))) * np.exp(-0.5 * ((x - mu) / std) ** 2)
                ax.plot(x, pdf, 'r-', linewidth=2, label=f'Normal(μ={mu:.2f}%, σ={std:.2f}%)')
                ax.legend(fontsize=9)

            ax.set_title(f'{symbol} - Phân phối lợi nhuận hằng ngày', fontweight='bold')
            ax.set_xlabel('Lợi nhuận hằng ngày (%)')
            ax.set_ylabel('Mật độ')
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
            logger.error("Không thể tạo histogram lợi nhuận: %s", e, exc_info=True)
            if 'fig' in locals():
                plt.close(fig)
            return None
