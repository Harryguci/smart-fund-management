import { redirect } from "next/navigation";
import { getSession } from "@/lib/auth/session";
import Link from "next/link";
import { ArrowRight, BarChart3, Shield, Brain, Zap, TrendingUp } from "lucide-react";
import type { UrlObject } from "url";

export const dynamic = "force-dynamic";

export default async function EntryPage() {
  const session = await getSession();
  const roles = (session?.user as { roles?: string[] } | undefined)?.roles ?? [];
  const hasFinanceRole = Array.isArray(roles)
    ? roles.some((role) => role === "FinanceSpecialist" || role === "Backoffice")
    : false;

  if (session?.user) {
    redirect(hasFinanceRole ? "/admin" : "/dashboard");
  }

  return (
    <div className="min-h-screen bg-gradient-to-b from-slate-50 to-white">
      {/* Hero Section */}
      <div className="container mx-auto px-4 pt-16 pb-24 text-center">
        <div className="max-w-4xl mx-auto">
          <h1 className="text-5xl md:text-6xl font-bold text-slate-900 mb-6">
            Smart Fund Management
            <span className="block text-blue-600 mt-2">Powered by AI</span>
          </h1>
          <p className="text-xl text-slate-600 mb-10 max-w-3xl mx-auto">
            A comprehensive platform for modern investors and fund managers. 
            Leverage artificial intelligence for market insights, automated NAV calculations, 
            and intelligent portfolio management.
          </p>
          <div className="flex flex-col sm:flex-row gap-4 justify-center mb-20">
            <Link 
              href="/auth/register" 
              className="inline-flex items-center justify-center px-8 py-3 text-lg font-medium text-white bg-blue-600 rounded-lg hover:bg-blue-700 transition-colors shadow-lg"
            >
              Start Investing Free
              <ArrowRight className="ml-2 h-5 w-5" />
            </Link>
            <Link 
              href="/auth/signin" 
              className="inline-flex items-center justify-center px-8 py-3 text-lg font-medium text-slate-700 bg-white border border-slate-300 rounded-lg hover:bg-slate-50 transition-colors shadow"
            >
              Sign In to Dashboard
            </Link>
          </div>
        </div>

        {/* Features Grid */}
        <div id="features" className="max-w-6xl mx-auto">
          <h2 className="text-3xl font-bold text-slate-900 mb-12">
            Why Choose SmartFund?
          </h2>
          <div className="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-3 gap-8 mb-20">
            <div className="bg-white p-8 rounded-xl shadow-md border border-slate-200 hover:shadow-lg transition-shadow">
              <div className="inline-flex items-center justify-center w-14 h-14 bg-blue-100 text-blue-600 rounded-lg mb-6">
                <Brain className="h-7 w-7" />
              </div>
              <h3 className="text-xl font-semibold text-slate-900 mb-4">AI-Powered Insights</h3>
              <p className="text-slate-600">
                Get predictive analytics for cash flow forecasting, sentiment analysis from financial news, 
                and intelligent answers from financial reports using our RAG system.
              </p>
            </div>
            
            <div className="bg-white p-8 rounded-xl shadow-md border border-slate-200 hover:shadow-lg transition-shadow">
              <div className="inline-flex items-center justify-center w-14 h-14 bg-green-100 text-green-600 rounded-lg mb-6">
                <BarChart3 className="h-7 w-7" />
              </div>
              <h3 className="text-xl font-semibold text-slate-900 mb-4">Real-Time Portfolio Management</h3>
              <p className="text-slate-600">
                Monitor stocks, bonds, and fund certificates with live market data integration. 
                Execute buy/sell orders and track performance in real-time.
              </p>
            </div>
            
            <div className="bg-white p-8 rounded-xl shadow-md border border-slate-200 hover:shadow-lg transition-shadow">
              <div className="inline-flex items-center justify-center w-14 h-14 bg-purple-100 text-purple-600 rounded-lg mb-6">
                <Shield className="h-7 w-7" />
              </div>
              <h3 className="text-xl font-semibold text-slate-900 mb-4">Secure & Compliant</h3>
              <p className="text-slate-600">
                Built with bank-grade security, automated eKYC verification, and compliance monitoring 
                that meets industry regulations and standards.
              </p>
            </div>
            
            <div className="bg-white p-8 rounded-xl shadow-md border border-slate-200 hover:shadow-lg transition-shadow">
              <div className="inline-flex items-center justify-center w-14 h-14 bg-amber-100 text-amber-600 rounded-lg mb-6">
                <TrendingUp className="h-7 w-7" />
              </div>
              <h3 className="text-xl font-semibold text-slate-900 mb-4">Automated NAV Calculation</h3>
              <p className="text-slate-600">
                Daily Net Asset Value calculations are fully automated, ensuring accurate fund valuation 
                and transparent accounting for all investors.
              </p>
            </div>
            
            <div className="bg-white p-8 rounded-xl shadow-md border border-slate-200 hover:shadow-lg transition-shadow">
              <div className="inline-flex items-center justify-center w-14 h-14 bg-red-100 text-red-600 rounded-lg mb-6">
                <Zap className="h-7 w-7" />
              </div>
              <h3 className="text-xl font-semibold text-slate-900 mb-4">Advanced Analytics</h3>
              <p className="text-slate-600">
                Access sophisticated charts, risk assessment tools, and performance metrics 
                to make data-driven investment decisions.
              </p>
            </div>
            
            <div className="bg-white p-8 rounded-xl shadow-md border border-slate-200 hover:shadow-lg transition-shadow">
              <div className="inline-flex items-center justify-center w-14 h-14 bg-indigo-100 text-indigo-600 rounded-lg mb-6">
                <BarChart3 className="h-7 w-7" />
              </div>
              <h3 className="text-xl font-semibold text-slate-900 mb-4">For All Investor Types</h3>
              <p className="text-slate-600">
                Whether you're an individual investor, institutional client, or fund manager, 
                our platform scales to meet your specific needs and requirements.
              </p>
            </div>
          </div>
          
          {/* CTA Section */}
          <div className="bg-gradient-to-r from-blue-600 to-indigo-700 rounded-2xl p-12 text-white text-center">
            <h2 className="text-3xl font-bold mb-6">Ready to Transform Your Investment Experience?</h2>
            <p className="text-xl mb-8 opacity-90 max-w-3xl mx-auto">
              Join thousands of investors who trust SmartFund for intelligent portfolio management 
              and AI-driven market insights.
            </p>
            <div className="flex flex-col sm:flex-row gap-4 justify-center">
              <Link 
                href="/auth/register" 
                className="inline-flex items-center justify-center px-8 py-3 text-lg font-medium text-blue-600 bg-white rounded-lg hover:bg-slate-100 transition-colors shadow-lg"
              >
                Get Started Free
                <ArrowRight className="ml-2 h-5 w-5" />
              </Link>
              <button 
                onClick={() => {
                  // Scroll to features section
                  document.getElementById('features')?.scrollIntoView({ behavior: 'smooth' });
                }}
                className="inline-flex items-center justify-center px-8 py-3 text-lg font-medium text-white bg-transparent border-2 border-white rounded-lg hover:bg-white/10 transition-colors cursor-pointer"
              >
                Learn More
              </button>
            </div>
            <p className="mt-8 text-sm opacity-80">
              No credit card required • 30-day free trial • Cancel anytime
            </p>
          </div>
        </div>
      </div>
      
      {/* Footer */}
      <footer className="border-t border-slate-200 py-8">
        <div className="container mx-auto px-4 text-center text-slate-600">
          <p className="mb-2">© {new Date().getFullYear()} Smart Fund Management System. All rights reserved.</p>
          <p className="text-sm">
            Built with cutting-edge technology: Next.js, .NET 10.0, Python FastAPI, PostgreSQL, and Redis.
          </p>
        </div>
      </footer>
    </div>
  );
}
