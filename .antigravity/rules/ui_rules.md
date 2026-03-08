This dashboard is a prime example of **Modern Dark Glassmorphism**. It combines a sleek, professional "Pro" aesthetic with high-energy accents that make financial data feel dynamic rather than dry.

Here is a design guideline structured as a system prompt for an AI agent or a developer hand-off.

---

## **Design Identity: "Midnight Glass"**

### **1. Visual Philosophy**

The design focuses on **depth and hierarchy**. It uses subtle transparency, soft glows, and rounded corners to create a "layered" interface where the most important financial data sits closest to the user.

- **Style:** Dark Mode / Glassmorphism.
- **Vibe:** Premium, secure, futuristic, and data-dense.
- **Key Techniques:** Background blurs, inner borders (strokes), and vibrant neon accents.

### **2. Color Palette**

- **Background (Core):** `#0B0E14` (Deep Charcoal/Navy).
- **Surface (Cards):** `#161B26` with a `0.6` opacity and `20px` background blur.
- **Primary Accent:** Electric Blue Gradient (`#3D8BFF` to `#0055FF`).
- **Success/Growth:** Emerald Neon (`#26E5A5`).
- **Typography:**
- **Primary:** `#FFFFFF` (High contrast for balances).
- **Secondary:** `#8A92A6` (Muted for labels and timestamps).

### **3. Typography & Hierarchy**

- **Font Family:** Clean, geometric Sans-serif (e.g., **Inter**, **Montserrat**, or **Sora**).
- **Data Display:** Use **tabular-nums** (monospaced numbers) for currency to prevent layout shifting when values update.
- **Visual Weight:** \* Balances: `Bold` or `ExtraBold` (e.g., $254,596.04).
- Labels: `Medium`, uppercase or capitalized with low opacity.

### **4. Component Specifications**

| Component   | Design Rules                                                                                          |
| ----------- | ----------------------------------------------------------------------------------------------------- |
| **Cards**   | 24px border-radius; 1px solid border (`rgba(255,255,255,0.1)`); subtle outer shadow.                  |
| **Buttons** | **Primary:** Full gradient, white text, 12px radius. **Secondary:** Outline or muted grey background. |
| **Icons**   | Dual-tone or linear icons with a subtle glow matching the brand color.                                |
| **Charts**  | Glow-effect lines; candlesticks in neon green/red; x/y-axis labels muted and small.                   |

### **5. Data Visualization Rules**

- **The "Glow" Rule:** Any active data point (like the current price on a chart) should have a soft "bloom" or outer glow effect.
- **Micro-interactions:** Use smooth transitions (200ms) for hover states on crypto assets.
- **Negative Space:** Keep at least 16px-24px padding within cards to ensure data doesn't feel "cluttered" despite the high information density.

---

### **AI Agent Execution Prompt**

> "Generate a [Page Name] using the **Midnight Glass** system. Use a deep navy background (#0B0E14). All containers must be semi-transparent with a blur effect and 24px rounded corners. Use electric blue (#3D8BFF) for primary actions and neon green for positive financial trends. Ensure all currency values are bold and high-contrast."

**Would you like me to generate a specific layout for a "Portfolio Tracking" page or a "Budget Planner" based on these guidelines?**

# Testing

You can check the UI using Browser through: http://localhost:3000

With account:

- For Admin/ Specialist: admin / 1q2w3E\*
- For Investor: nguyenvana / 1q2w3E\*
