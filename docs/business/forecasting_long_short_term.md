**Analysis of "2.2. Forecast short/medium-term price trajectories & confidence intervals"**

Within the Smart Fund Management System (SFMS), this sub-function represents the core execution engine of the AI's Predictive Analytics feature. Once historical time-series data and trading volumes are successfully ingested and cleaned (Sub-function 2.1), the system moves from understanding the _past_ to projecting the _future_.

In a traditional fund, an Investment Analyst would rely heavily on manual calculations using tools like Excel or VBA to estimate future prices based on financial reports and market trends. In the SFMS, this process is automated using machine learning models built on **Python and FastAPI**. The AI calculates both the most likely path the price will take (the trajectory) and the statistical probability of variations (the confidence interval), visually presenting this to the Fund Manager to optimize entry and exit points.

Here are the specific use-cases (UCs) detailing how this sub-function operates:

### Use-Cases for Sub-function 2.2

#### UC 2.2.1: Generation of Short/Medium-Term Price Trajectories

- **Goal:** To automatically project the future price movement of a specific asset (stock or bond) over a defined time horizon (e.g., 1 week to 1 month).
- **Flow:**
  - The machine learning model receives the pre-processed historical time-series and volume data from PostgreSQL.
  - The AI applies predictive algorithms to calculate the exact future price points for upcoming trading sessions.
  - Instead of relying on human intuition, the system generates a mathematically driven "baseline forecast" that predicts whether the asset will trend upwards, downwards, or sideways in the short to medium term.

#### UC 2.2.2: Calculation of Forecast Confidence Intervals (Risk Boundaries)

- **Goal:** To provide the Fund Manager with a probable range of price movements (best-case vs. worst-case scenarios) rather than just a single, absolute predicted number.
- **Flow:**
  - Alongside calculating the main price trajectory, the AI runs variance and statistical models to establish "Confidence Intervals" (e.g., an 80% or 95% probability range).
  - The system defines an Upper Bound (resistance/best-case) and a Lower Bound (support/worst-case).
  - This data is fed into the Portfolio Stress Testing module, allowing the Investment Analyst to assess exactly how much risk the fund is exposed to if the price hits the lower boundary of the forecast.

#### UC 2.2.3: Interactive Visual Output on the Dashboard

- **Goal:** To translate complex machine learning outputs into an intuitive, easily digestible visual format for the Fund Management Board.
- **Flow:**
  - The Python backend sends the forecast data arrays via APIs to the frontend.
  - The frontend, built with **React.js / Next.js** and using the **Ant Design Pro** library, plots an interactive line chart.
  - The UI displays the solid line of actual historical prices, smoothly transitioning into a dotted line representing the future trajectory, surrounded by a shaded "cloud" representing the confidence intervals.

#### UC 2.2.4: Dynamic Real-time Recalibration

- **Goal:** To continuously update and correct the short-term price trajectory as new market data emerges, ensuring forecasts never become stale.
- **Flow:**
  - As the trading day progresses, live market data continuously flows into the high-speed **Redis** cache.
  - The predictive model actively compares its previous forecast against the newly cached real-time prices.
  - If the actual price suddenly deviates from the expected trajectory (e.g., due to sudden market shocks), the Python backend instantly recalibrates the short-term trajectory and adjusts the confidence intervals to reflect the new market reality.
