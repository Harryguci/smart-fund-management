/**
 * Normalize user-facing labels: product UI uses "Chatbot", not "RAG".
 */
export function formatChatbotDisplayText(text: string | null | undefined): string {
  if (!text) return "";
  return text
    .replace(/FinancialRAGService/gi, "Financial Chatbot")
    .replace(/Financial\s+RAG/gi, "Financial Chatbot")
    .replace(/\bRAG\b/g, "Chatbot")
    .replace(/\brag\b/g, "chatbot");
}
