# Project Overview: Smart Fund Management System (SFMS)

The **Smart Fund Management System (SFMS)** is a comprehensive web-based platform designed for fund management companies and individual/institutional investors. It aims to automate core financial operations while leveraging Artificial Intelligence to provide advanced market insights and operational efficiency.

---

## Core Functional Modules

The system is structured into several specialized modules to handle the complexities of fund management:

### Investor Management

Facilitates registration, electronic Know Your Customer (**eKYC**) procedures, account management, and tracking of fund certificate balances.

### Portfolio & Transaction Management

Monitors investment portfolios (stocks, bonds), manages buy/sell orders, and integrates real-time market data.

### NAV Calculation & Accounting

Automates the daily calculation of Net Asset Value (**NAV**) and manages fund revenues and expenditures.

### AI Intelligence

**Financial RAG:** Uses Retrieval-Augmented Generation to answer queries based on PDF financial reports.

**Sentiment Analysis:** Analyzes market sentiment derived from financial news using FinBERT models.

**Predictive Analytics:** Forecasts cash flows (subscriptions and redemptions) to assist in liquidity management.

**Price Forecasting:** ML models for predicting asset prices and market trends.

**Data Pipeline:** News Crawling and ETL processes to continuously feed data to AI models.

**Administration & Compliance:** Sets investment limits and triggers automated risk alerts in accordance with legal regulations.

## Technical Architecture

The system utilizes a modern, scalable tech stack designed for high-performance financial processing:

**Frontend:** Built with **Next.js 16 (React 19)** using **Tailwind CSS** and **Radix UI** for a professional dashboard experience.

**Backend Core:** A fully microservices-oriented backend powered by **.NET 10.0 (C#)** with **ABP Framework** and **Minimal APIs** for core business logic, financial calculations, and transaction management. Unified through a central API Gateway.

**AI Services:** Developed using **Python 3.11+ (FastAPI)** to deploy machine learning models, Natural Language Processing (NLP), and RAG systems.

### Database & Storage

**PostgreSQL** for relational data with **pgvector** extension for storing vector embeddings used by the RAG system.

**Redis** for caching real-time market data and session management.

**Infrastructure:** Designed using a **microservices** architecture, with inter-service communication handled via **RabbitMQ** and REST APIs.

## Current Development Status

### ✅ Operational Services

- Investor Management Microservices (Identity, Profile, eKYC, Compliance, Audit, VnStock Integration)
- Market Data Service with real-time integration
- Trading Service for order execution
- Unified API Gateway
- AI Intelligence Pipeline (ETL, News Crawler)
- Sentiment Analysis Service (Active)
- Predictive Analytics Service (Active)
- Price Forecasting Service (Active)
- Modern Public Website with AI Feature Highlights

### 🚧 In Development

- Financial RAG Service implementation
- Enhanced compliance monitoring dashboard
- Real-time trading analytics
- Advanced portfolio risk modeling
- Multi-tenancy adoption across the platform

### 📋 Planned Features

- Mobile application (React Native)
- Blockchain integration for transaction transparency
- Multi-language and internationalization support
- Advanced AI-driven investment recommendations

## Expected Outcomes

- A fully integrated fund management system with effective AI capabilities.

- High-performance NAV calculation and rapid AI query response times.

- An intuitive interface featuring complex financial analysis charts.

- Robust security for financial data and strict adherence to industry-standard business processes.

- A highly scalable system architecture supporting both individual and institutional investors.
